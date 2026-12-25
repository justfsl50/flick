<#
.SYNOPSIS
  Build a Microsoft Store-ready x64 MSIX package for Flick on Windows.

.DESCRIPTION
  Compiles Flick.exe with /define:FLICK_STORE (disables GitHub self-update checks
  per Microsoft Store Policy 10.2.5 and defers auto-start to MSIX windows.startupTask),
  stages AppxManifest.xml and Assets, optionally generates resources.pri, and packs
  bin\store\Flick-<version>-x64.msix with makeappx.exe from the Windows SDK.

.PARAMETER IdentityName
  Package/Identity/Name from Partner Center -> Product identity.

.PARAMETER Publisher
  Package/Identity/Publisher from Partner Center -> Product identity (e.g. CN=XXXXXXXX-...).

.PARAMETER PublisherDisplayName
  Package/Properties/PublisherDisplayName from Partner Center -> Product identity.

.PARAMETER CertThumbprint
  Optional local test code-signing certificate thumbprint for sideload testing.
  Microsoft re-signs the MSIX automatically after Store certification.
#>
param(
    [string]$IdentityName = "",
    [string]$Publisher = "",
    [string]$PublisherDisplayName = "",
    [string]$CertThumbprint = ""
)

$ErrorActionPreference = "Stop"
$Root = Split-Path -Parent $PSScriptRoot
Push-Location $Root

try {
    $Version = (Get-Content -Raw "VERSION").Trim()
    $MsixVersion = "$Version.0"
    $Csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    $Wpf = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319\WPF"
    if (-not (Test-Path $Csc)) { throw "Missing .NET Framework 4.0 csc.exe at $Csc" }

    $OutDir = Join-Path $Root "bin\store"
    $Stage = Join-Path $OutDir "stage"
    if (Test-Path $OutDir) { Remove-Item -Recurse -Force $OutDir }
    New-Item -ItemType Directory -Force -Path (Join-Path $Stage "Assets") | Out-Null

    Write-Host "Compiling Flick.exe (FLICK_STORE build)..."
    $StageExe = Join-Path $Stage "Flick.exe"
    & $Csc /nologo /warnaserror /optimize+ /define:FLICK_STORE /target:winexe `
        /win32icon:flick.ico /win32manifest:app.manifest "/out:$StageExe" `
        Flick.cs Anywhere.cs Gestures.cs WindowsKeys.cs Desktop.cs Pocket.cs Universal.cs Visuals.cs Glass.cs Controls.cs Profiles.cs Shortcuts.cs DevApps.cs WorkApps.cs SocialApps.cs `
        "/lib:$Wpf" /r:UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll `
        Discovery.cs InstalledApps.cs KeymapSync.cs Studio.cs QuickAssign.cs Guide.cs
    if ($LASTEXITCODE -ne 0) { throw "Flick.exe Store build failed." }

    Copy-Item "store\Assets\*.png" (Join-Path $Stage "Assets") -Exclude "StoreListing-*.png"
    Copy-Item "LICENSE" (Join-Path $Stage "LICENSE.txt")

    $ManifestPath = Join-Path $Stage "AppxManifest.xml"
    $Manifest = Get-Content -Raw "store\AppxManifest.xml"
    $Manifest = [regex]::Replace($Manifest, '(<Identity\b[^>]*\bVersion=")[^"]+"', "`${1}$MsixVersion`"")
    if ($IdentityName) {
        $Esc = [System.Security.SecurityElement]::Escape($IdentityName)
        $Manifest = [regex]::Replace($Manifest, '(<Identity\b[^>]*\bName=")[^"]+"', "`${1}$Esc`"")
    }
    if ($Publisher) {
        $Esc = [System.Security.SecurityElement]::Escape($Publisher)
        $Manifest = [regex]::Replace($Manifest, '(<Identity\b[^>]*\bPublisher=")[^"]+"', "`${1}$Esc`"")
    }
    if ($PublisherDisplayName) {
        $Esc = [System.Security.SecurityElement]::Escape($PublisherDisplayName)
        $Manifest = $Manifest -creplace '<PublisherDisplayName>[^<]+</PublisherDisplayName>', "<PublisherDisplayName>$Esc</PublisherDisplayName>"
    }
    [System.IO.File]::WriteAllText($ManifestPath, $Manifest, (New-Object System.Text.UTF8Encoding($false)))

    $SdkBin = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin" -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^\d+\.\d+\.\d+\.\d+$' } |
        Sort-Object Name -Descending |
        Select-Object -First 1
    if (-not $SdkBin) { throw "Windows 10/11 SDK not found. Install Windows SDK for makeappx.exe." }

    $MakeAppx = Join-Path $SdkBin.FullName "x64\makeappx.exe"
    $MsixPath = Join-Path $OutDir "Flick-$Version-x64.msix"
    Write-Host "Packing $MsixPath..."
    & $MakeAppx pack /o /d $Stage /p $MsixPath
    if ($LASTEXITCODE -ne 0) { throw "makeappx pack failed." }

    if ($CertThumbprint) {
        $SignTool = Join-Path $SdkBin.FullName "x64\signtool.exe"
        Write-Host "Signing MSIX with certificate $CertThumbprint..."
        & $SignTool sign /fd SHA256 /sha1 $CertThumbprint /tr http://timestamp.digicert.com /td SHA256 $MsixPath
        if ($LASTEXITCODE -ne 0) { throw "signtool failed." }
    }

    Write-Host "Created $MsixPath"
    if ($Manifest -match 'REPLACE-WITH-') {
        throw "Placeholder Partner Center Identity values remain in AppxManifest.xml."
    }
}
finally {
    Pop-Location
}
