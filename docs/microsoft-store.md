# Publishing Flick to the Microsoft Store (Individual Developer)

Flick is packaged as a **Win32 Desktop Bridge MSIX** (`.NET Framework 4.0`, `x64`).

## 1. Account & onboarding (2026)
- Register as an **Individual developer** in [Microsoft Partner Center](https://partner.microsoft.com/dashboard) — individual developer registration is free ($0 onboarding fee).
- Complete identity verification using your personal Microsoft Account, government-issued photo ID, and selfie check.
- Reserve the app name (e.g., **Flick**) in Partner Center.

## 2. Store policy compliance already built into Flick
When built with `store/build-msix.ps1` (`/define:FLICK_STORE`) or running with MSIX package identity (`GetCurrentPackageFullName`):
- **No self-updater (Store Policy 10.2.5):** The *Check for updates* tray item, launch-time GitHub update check, and Settings checkbox are disabled so updates come exclusively from the Microsoft Store.
- **Clean startup handling:** Raw `HKCU\...\Run` registry writes are disabled for packaged/Store builds. Auto-start is declared via `uap5:StartupTask` (`TaskId="FlickStartup"`, `Enabled="false"`) in [store/AppxManifest.xml](../store/AppxManifest.xml) so uninstall leaves zero orphaned registry entries.
- **Zero telemetry & offline-first:** No analytics, no ads, no accounts, and no network traffic in the Store build.

## 3. Build the MSIX on Windows
1. Copy your exact Partner Center values from **Product management → Product identity**:
   - `Package/Identity/Name`
   - `Package/Identity/Publisher`
   - `Package/Properties/PublisherDisplayName`
2. Ensure `VERSION` (3-part, e.g., `1.9.1`) maps to a newer 4-part MSIX version (`1.9.1.0`, `1.9.2.0`, etc.).
3. Run:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\store\build-msix.ps1 `
     -IdentityName "YOUR-PACKAGE-IDENTITY-NAME" `
     -Publisher "CN=YOUR-PUBLISHER-GUID" `
     -PublisherDisplayName "YOUR DISPLAY NAME"
   ```
4. For local sideload testing before upload, pass `-CertThumbprint <thumbprint>` with a trusted dev certificate matching `-Publisher`, then install via `Add-AppxPackage`. Do **not** commit private keys.
5. Run **Windows App Certification Kit (WACK)** locally against the generated `.msix`.
   - Upload the **unsigned** (or dev-signed) `.msix` to Partner Center — Microsoft re-signs the package after certification.

## 4. Partner Center checklist
- **Privacy Policy URL (mandatory for `runFullTrust` apps even with zero data collection):**
  `https://github.com/justfsl50/flick/blob/main/docs/privacy.md` (or your hosted copy).
- **Restricted capability justification (`runFullTrust`)** — paste this in **Submission options → Notes for certification**:
  > Flick is a Win32 desktop mouse-gesture utility that helps users trigger standard keyboard shortcuts (e.g., new tab, close tab, back/forward, command palette) with right-click drag and scroll gestures. It requires `runFullTrust` solely to:
  > 1. Install a local low-level mouse hook (`WH_MOUSE_LL`) while the pointer is over enabled desktop apps,
  > 2. Dispatch user-initiated keyboard shortcuts via `SendInput` / `keybd_event`,
  > 3. Read active window class/process names and UI Automation menu shortcuts locally in memory, and
  > 4. Render a per-pixel alpha layered overlay wheel (`UpdateLayeredWindow`) and DWM thumbnail tab preview.
  > The Store build makes zero network requests, collects no personal data, includes no ads or self-updater, and keeps startup opt-in via `windows.startupTask`.
- **Packaging note:** Flick targets `.NET Framework 4.0` (`SystemRoot\Microsoft.NET\Framework64\v4.0.30319`), which ships with Windows 10/11 when enabled (note: clean Windows 11 machines have .NET Framework 4.8 preinstalled, which runs 4.0 assemblies natively).
- **Age ratings:** Complete the IARC questionnaire (no user-generated content, no ads, no purchases, no mature content).
- **Logos & screenshots:**
  - Package logos live in `store/Assets/` (regenerable via `python store/generate-assets.py`).
  - Upload at least 1 desktop screenshot (`1366×768` or larger; `1920×1080` recommended). Refresh `docs/*.png` from a real Windows Release build using `FLICK_TEST_RENDER=1` before uploading.
- **Categories & pricing:** Utilities & tools, Free (or your preferred price/markets).
