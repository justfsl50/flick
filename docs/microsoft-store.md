# Publishing Flick to the Microsoft Store (Individual Developer)

Flick is packaged as a **Win32 Desktop Bridge MSIX** (`.NET Framework 4.0`, `x64`).

## 1. Verified Partner Center identity
- **Account:** Individual developer (`Faisal Ansari`) — verified.
- **Reserved app name:** `Flick Gesture Control`
- **`Package/Identity/Name`:** `FaisalAnsari.FlickGestureControl`
- **`Package/Identity/Publisher`:** `CN=000657AC-E11D-41EC-88D2-DF61BA551E07`
- **`Package/Properties/PublisherDisplayName`:** `Faisal Ansari`
- **Status:** Live on Microsoft Store (Submission 1 certified December 28, 2026)
- **Store Product ID:** `9N0KDKG5RKD3`
- **Microsoft Store URL:** `https://apps.microsoft.com/detail/9N0KDKG5RKD3`

These exact values are configured in [store/AppxManifest.xml](../store/AppxManifest.xml) and [app.manifest](../app.manifest).

## 2. Store policy & security compliance already built in
When built with `store/build-msix.ps1` (`/define:FLICK_STORE`) or running with MSIX package identity (`GetCurrentPackageFullName`):
- **No self-updater (Store Policy 10.2.5):** The *Check for updates* tray item, launch-time GitHub update check, Settings checkbox, and `System.Net.WebClient` code path are compiled out so updates come exclusively from the Microsoft Store.
- **Clean startup handling:** Raw `HKCU\...\Run` and `Software\Flick` registry writes/reads are disabled for packaged/Store builds (only a read-only lookup of `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme` is used when **Appearance** is set to **System**). Auto-start is declared via `uap5:StartupTask` (`TaskId="FlickStartup"`, `Enabled="false"`, `DisplayName="Flick Gesture Control"`) in [store/AppxManifest.xml](../store/AppxManifest.xml) so uninstall leaves zero orphaned registry entries.
- **Zero telemetry & offline-first:** No analytics, no ads, no accounts, and no network traffic in the Store build.
- **Defender & AV compatibility (without disabling protections):**
  - Full PE `VersionInfo` metadata (`AssemblyTitle`, `AssemblyProduct`, `AssemblyCompany`, `AssemblyDescription`, `AssemblyCopyright`, `AssemblyFileVersion`).
  - Embedded `app.manifest` declaring non-elevated `asInvoker` execution level, Windows 10/11 compatibility, and `PerMonitorV2` DPI awareness.
  - All input injection uses modern `SendInput` (legacy `keybd_event` and `mouse_event` imports removed).
  - Password managers, UAC/security prompts, Windows Security, and anti-cheat games are explicitly blocked in `BlockedSet`.
  - GitHub Actions runs an on-demand **Microsoft Defender** scan (`MpCmdRun.exe -Scan -ScanType 3`) on `Flick.exe`, `Flick-Store.exe`, `.msi`, and `.msix` on every build.
  - Note: Unsigned standalone `.exe`/`.msi` builds downloaded from GitHub can still trigger Windows **SmartScreen** reputation warnings until code-signed with a trusted certificate. Microsoft Store builds are signed by Microsoft, eliminating SmartScreen warnings.

## 3. Build the MSIX on Windows
1. Ensure `VERSION` (3-part, e.g., `1.10.0`) maps to a newer 4-part MSIX version (`1.10.0.0`, `1.10.1.0`, etc., with the 4th segment set to `0` per Microsoft Store rules) on each Store upload.
2. Run:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\store\build-msix.ps1
   ```
   (Optional overrides `-IdentityName`, `-Publisher`, `-PublisherDisplayName`, and `-CertThumbprint` are supported if needed.)
3. For local sideload testing before upload, pass `-CertThumbprint <thumbprint>` with a trusted dev certificate matching `CN=000657AC-E11D-41EC-88D2-DF61BA551E07`, then install via `Add-AppxPackage`. Do **not** commit private keys.
4. Run **Windows App Certification Kit (WACK)** locally against the generated `.msix`.
5. For future releases, click **Start update** in Partner Center and upload the unsigned `bin\store\Flick-<version>-x64.msix` (or `dist/Flick-<version>-x64.msix`) — Microsoft signs each updated package upon certification.

## 4. Partner Center checklist
See the full copy-paste kit in [partner-center-submission-kit.md](partner-center-submission-kit.md).

- **Privacy Policy URL (mandatory for `runFullTrust` / Desktop Bridge apps even with zero data collection):**
  `https://github.com/justfsl50/flick/blob/main/docs/privacy.md`
- **Restricted capability justification (`runFullTrust`)** — paste this in **Submission options → Notes for certification**:
  > Flick Gesture Control is a Win32 desktop mouse-gesture utility that helps users trigger standard keyboard shortcuts (e.g., new tab, close tab, back/forward, command palette) with right-click drag and scroll gestures. It requires `runFullTrust` solely to:
  > 1. Install a local low-level mouse hook (`WH_MOUSE_LL`) while the pointer is over enabled desktop apps (excluding password managers, security/UAC prompts, anti-cheat games, and any apps excluded by the user),
  > 2. Dispatch user-initiated keyboard shortcuts and right-click replay via `SendInput`,
  > 3. Read active window class/process names and UI Automation menu shortcuts locally in memory, and
  > 4. Render a per-pixel alpha layered overlay wheel (`UpdateLayeredWindow`) and DWM thumbnail tab preview.
  > The Store build makes zero network requests, collects no personal data, includes no ads or self-updater, runs as `asInvoker`, and keeps startup opt-in via `windows.startupTask`.
- **Packaging note:** Flick targets `.NET Framework 4.0` (`SystemRoot\Microsoft.NET\Framework64\v4.0.30319`), which runs natively on Windows 10/11 via .NET Framework 4.8.
- **Age ratings:** Complete the IARC questionnaire (no user-generated content, no ads, no purchases, no mature content).
- **Logos & screenshots:**
  - Package logos live in `store/Assets/` (regenerable via `python store/generate-assets.py`).
  - Upload the 5 `1920×1080` Store screenshots from `store/Assets/StoreListing-*.png` (excluded automatically from `.msix` by `store/build-msix.ps1`) and optionally `store/Assets/StoreListing-300x300.png` as the Store tile icon.
- **Categories & pricing:** Utilities & tools, Free (or your preferred price/markets).
