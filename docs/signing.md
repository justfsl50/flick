# Signing a Windows release

The 1.4.0 preview is unsigned. Use a new patch version for the first signed build so existing MSI installations can upgrade.

1. Obtain a publicly trusted code signing certificate from a certificate authority. Use its supported token or key provider with the Windows current-user personal store. Keep private keys and credentials out of the repository.
2. Install the Windows SDK SignTool, .NET Framework 4.8 and Python 3.12 x64. Use a clean checkout. Update VERSION and the assembly and display versions.
3. Run the following in a Developer PowerShell with the certificate thumbprint and the RFC 3161 endpoint supplied by the provider.

    .\sign-release.ps1 -Thumbprint $thumbprint -TimestampUrl $timestampUrl

The script builds and tests Flick, signs Flick.exe before packaging, signs the MSI, verifies both signatures and timestamps, and compares the embedded files. Find the ZIP, MSI and checksums in bin/signed-VERSION. Local trust verification cannot prove universal trust. Test a downloaded copy on a separate clean Windows machine before publishing.

A signature identifies the publisher. Windows may still warn on a new download. Keep Defender enabled and report suspected false positives to Microsoft for review.

[Microsoft signing documentation](https://learn.microsoft.com/windows/win32/seccrypto/signtool) / [SmartScreen reputation](https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation)
