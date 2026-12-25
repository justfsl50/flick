# Signing a Windows release

Use a clean checkout on a Windows signing machine with the .NET Framework 4.8 build prerequisites, .NET 8 SDK (for WiX v5), Python 3.10+, and SignTool from the Windows SDK. Update `VERSION`, the assembly file version, `app.manifest`, `store/AppxManifest.xml`, and `installer/Flick.wixproj` before building. Use a new version when replacing a published preview so Windows Installer and the Microsoft Store can upgrade existing installations.

Obtain a code-signing certificate from a publicly trusted certificate authority. Make the certificate available under `Cert:\CurrentUser\My` on the signing machine using the certificate provider’s supported hardware token or key provider. Keep private keys, PINs, and provider credentials out of the repository and release artifacts.

Confirm the expected publisher and thumbprint against the certificate provider’s records. Inspect the certificates available to PowerShell with this command.

```powershell
Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Select-Object Subject, Thumbprint, NotAfter
```

In a Developer PowerShell, set `$thumbprint` to the chosen certificate’s 40-digit thumbprint and `$timestampUrl` to the provider’s RFC 3161 service URL. Run the release script from the repository root.

```powershell
.\sign-release.ps1 -Thumbprint $thumbprint -TimestampUrl $timestampUrl
```

Use `-SignTool` or `-Python` with the full path to the corresponding executable if it is missing from `PATH` or multiple versions are installed.

The script runs the build and tests, signs and verifies `Flick.exe`, packages that executable into the MSI, and signs and verifies the MSI. Both signatures use SHA-256 and an RFC 3161 timestamp. SignTool uses the thumbprint to select the certificate. The script also checks that both embedded signatures match that thumbprint and extracts the MSI cabinet to compare its files byte for byte without installing.

Use the MSI, Windows ZIP, and `SHA256SUMS.txt` from `bin\signed-VERSION` after the script reports success. If signing or verification fails, check the reported error and repeat from a clean checkout. Validate the exact artifacts on a separate clean Windows machine with its normal trust configuration before publishing. Verify the MSI and the extracted ZIP executable with `signtool verify /pa /all /tw /v <file>` and check the publisher and timestamp.

Authenticode identifies the publisher and detects changes to the signed files. SmartScreen may still warn on a newly published download. [Microsoft SignTool reference](https://learn.microsoft.com/windows/win32/seccrypto/signtool) · [Microsoft SmartScreen guidance](https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation)
