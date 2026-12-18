# Requires a CA-issued code signing certificate in CurrentUser\My.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{40}$')][string]$Thumbprint,
    [Parameter(Mandatory)][uri]$TimestampUrl,
    [string]$SignTool = 'signtool.exe'
)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    if (!$TimestampUrl.IsAbsoluteUri -or $TimestampUrl.Scheme -notin 'http','https') {throw 'Specify an RFC 3161 timestamp service URL.'}
    $cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Where-Object Thumbprint -eq $Thumbprint
    if (!$cert -or !$cert.HasPrivateKey -or !$cert.Verify() -or $cert.Subject -eq $cert.Issuer) {
        throw 'A trusted, currently valid code signing certificate with a private key is required.'
    }
    $tool=(Get-Command $SignTool -CommandType Application).Source
    function Set-FlickSignature([string]$File) {
        & $tool sign /sha1 $Thumbprint /fd SHA256 /tr $TimestampUrl.AbsoluteUri /td SHA256 $File
        if ($LASTEXITCODE -ne 0) {throw "Signing failed for $File"}
        & $tool verify /pa /all /tw $File
        if ($LASTEXITCODE -ne 0) {throw "Verification failed for $File"}
        $signature=Get-AuthenticodeSignature -LiteralPath $File
        if ($signature.Status -ne 'Valid' -or !$signature.TimeStamperCertificate -or $signature.SignerCertificate.Thumbprint -ne $Thumbprint) {throw "Unexpected signature on $File"}
    }
    $v=(Get-Content VERSION -Raw).Trim()
    $out="bin/signed-$v"
    if (Test-Path $out) {throw 'Output exists. Review it before building another release.'}
    & .\build.cmd
    if ($LASTEXITCODE -ne 0) {throw 'Build failed'}
    if ((Get-Item bin/Flick.exe).VersionInfo.FileVersion -ne "$v.0") {throw 'Update the assembly version to match VERSION.'}
    Set-FlickSignature 'bin/Flick.exe'
    $msi="Flick-$v-x64.msi"
    if (Test-Path "bin/$msi") {throw 'Build the signed release from a clean tree with a fresh version.'}
    & python package.py
    if ($LASTEXITCODE -ne 0) {throw 'Packaging failed'}
    Set-FlickSignature "bin/$msi"
    & python verify.py
    if ($LASTEXITCODE -ne 0) {throw 'Installer payload did not match'}
    New-Item -ItemType Directory -Path $out | Out-Null
    Copy-Item "bin/$msi" $out
    Compress-Archive -Path bin/Flick.exe,Guide12.md,LICENSE -DestinationPath "$out/Flick-$v-Windows.zip"
    Get-ChildItem $out -File | ForEach-Object { (Get-FileHash $_.FullName).Hash.ToLowerInvariant()+'  '+$_.Name } | Set-Content "$out/SHA256SUMS.txt" -Encoding ASCII
} finally { Pop-Location }
