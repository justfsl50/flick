# Requires a code-signing certificate in CurrentUser\My.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{40}$')][string]$Thumbprint,
    [Parameter(Mandatory)][uri]$TimestampUrl,
    [string]$SignTool = 'signtool.exe',
    [string]$Python = 'python.exe'
)

$ErrorActionPreference = 'Stop'
if (!$TimestampUrl.IsAbsoluteUri -or $TimestampUrl.Scheme -notin 'http', 'https' -or $TimestampUrl.UserInfo) {
    throw 'Specify an HTTP or HTTPS RFC 3161 timestamp service without URL credentials.'
}

$cert = Get-Item -LiteralPath "Cert:\CurrentUser\My\$Thumbprint"
if ($cert -isnot [System.Security.Cryptography.X509Certificates.X509Certificate2] -or
    !$cert.HasPrivateKey -or !$cert.Verify() -or $cert.Subject -eq $cert.Issuer) {
    throw 'A trusted, currently valid, CA-issued code-signing certificate with its private key is required.'
}
$usages = @($cert.EnhancedKeyUsageList | ForEach-Object { $_.ObjectId.Value })
if ('1.3.6.1.5.5.7.3.3' -notin $usages) {
    throw 'The selected certificate is missing the Code Signing extended key usage.'
}

$signToolPath = (Get-Command -Name $SignTool -CommandType Application -TotalCount 1).Source
$pythonPath = (Get-Command -Name $Python -CommandType Application -TotalCount 1).Source
& $pythonPath -I -c 'import sys; sys.exit(0 if sys.version_info >= (3, 10) else 1)'
if ($LASTEXITCODE -ne 0) { throw 'Use Python 3.10+ on Windows (set -Python to its full path).' }

function Set-FlickSignature([string]$File) {
    & $signToolPath sign /s My /sha1 $Thumbprint /fd SHA256 /tr $TimestampUrl.AbsoluteUri /td SHA256 $File
    if ($LASTEXITCODE -ne 0) { throw "SignTool signing failed or warned for $File (exit $LASTEXITCODE)." }

    & $signToolPath verify /pa /all /tw /v $File
    if ($LASTEXITCODE -ne 0) { throw "SignTool verification failed or warned for $File (exit $LASTEXITCODE)." }

    $signature = Get-AuthenticodeSignature -LiteralPath $File
    if ($signature.Status -ne 'Valid' -or $signature.SignatureType -ne 'Authenticode' -or
        !$signature.TimeStamperCertificate -or $signature.SignerCertificate.Thumbprint -ne $Thumbprint) {
        throw "Expected a valid embedded, timestamped signature from $($cert.Subject) on $File."
    }
}

$releaseLock = $null
$staging = $null
$cleanupMsi = $false
Push-Location -LiteralPath $PSScriptRoot
try {
    $version = (Get-Content -LiteralPath VERSION -Raw).Trim()
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'VERSION must contain a three-part release version.' }

    $bin = Join-Path $PSScriptRoot 'bin'
    [void][System.IO.Directory]::CreateDirectory($bin)
    $releaseLock = [System.IO.File]::Open((Join-Path $bin 'sign-release.lock'), 'OpenOrCreate', 'Write', 'None')
    $output = Join-Path $bin "signed-$version"
    $msiName = "Flick-$version-x64.msi"
    $msi = Join-Path $bin $msiName
    if ((Test-Path -LiteralPath $output) -or (Test-Path -LiteralPath $msi)) {
        throw 'A release output or input MSI already exists for this version. Use a clean checkout.'
    }

    & .\build.cmd
    if ($LASTEXITCODE -ne 0) { throw 'Build or tests failed.' }
    $exe = Join-Path $bin 'Flick.exe'
    if ((Get-Item -LiteralPath $exe).VersionInfo.FileVersion -ne "$version.0") {
        throw 'Update the assembly file version to match VERSION.'
    }
    Set-FlickSignature $exe

    $cleanupMsi = $true
    dotnet build installer\Flick.wixproj -c Release "-p:Version=$version"
    if ($LASTEXITCODE -ne 0) { throw 'WiX MSI packaging failed.' }
    if (-not (Test-Path -LiteralPath $msi)) {
        $found = Get-ChildItem -Path $bin -Filter $msiName -Recurse | Select-Object -First 1
        if (-not $found) { throw "Built MSI not found under bin/." }
        Copy-Item -LiteralPath $found.FullName -Destination $msi -Force
    }
    Set-FlickSignature $msi

    & $pythonPath -I verify.py
    if ($LASTEXITCODE -ne 0) { throw 'MSI payload verification failed.' }
    & $pythonPath -I installer\verify-ui.py
    if ($LASTEXITCODE -ne 0) { throw 'MSI UI verification failed.' }

    $staging = Join-Path $bin ('.sign-release-' + [guid]::NewGuid().ToString('N'))
    [void][System.IO.Directory]::CreateDirectory($staging)
    $stagedMsi = Join-Path $staging $msiName
    Copy-Item -LiteralPath $msi -Destination $stagedMsi
    $zip = Join-Path $staging "Flick-$version-Windows.zip"
    Compress-Archive -LiteralPath $exe, 'Guide12.md', 'LICENSE' -DestinationPath $zip
    Get-FileHash -LiteralPath $stagedMsi, $zip -Algorithm SHA256 | ForEach-Object {
        $_.Hash.ToLowerInvariant() + '  ' + [System.IO.Path]::GetFileName($_.Path)
    } | Set-Content -LiteralPath (Join-Path $staging 'SHA256SUMS.txt') -Encoding ASCII

    [System.IO.Directory]::Move($staging, $output)
    $staging = $null
    $cleanupMsi = $false
    Write-Output "Verified release artifacts: $output"
} finally {
    try {
        if ($staging -and (Test-Path -LiteralPath $staging)) {
            Remove-Item -LiteralPath (Join-Path $staging 'SHA256SUMS.txt'), (Join-Path $staging $msiName),
                (Join-Path $staging "Flick-$version-Windows.zip") -ErrorAction SilentlyContinue
            [System.IO.Directory]::Delete($staging)
        }
        if ($cleanupMsi -and (Test-Path -LiteralPath $msi)) {
            Remove-Item -LiteralPath $msi
        }
    } finally {
        if ($releaseLock) { $releaseLock.Dispose() }
        Pop-Location
    }
}
