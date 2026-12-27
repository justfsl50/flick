# Microsoft Partner Center Submission Kit — Flick Gesture Control v1.10.0

Prepared for the first Microsoft Store submission (`1.10.0.0`, `x64`, Desktop Bridge MSIX). Review every field before clicking **Submit to the Store** in Partner Center.

## 1. App Identity & Package

| Field | Value |
| --- | --- |
| **Product / reserved name** | `Flick Gesture Control` |
| **Package/Identity/Name** | `FaisalAnsari.FlickGestureControl` |
| **Package/Identity/Publisher** | `CN=000657AC-E11D-41EC-88D2-DF61BA551E07` |
| **Package/Properties/PublisherDisplayName** | `Faisal Ansari` |
| **Package version** | `1.10.0.0` |
| **Architecture** | `x64` (`Windows.Desktop`, MinVersion `10.0.17763.0`, MaxVersionTested `10.0.26100.0`) |
| **Exact MSIX file to upload** | `dist/Flick-1.10.0-x64.msix` (unsigned; Microsoft signs automatically after certification) |
| **SHA-256** | `06d979f37af320170e5e9516a87ed7836957f49839c17a1b6876ec79b5c5b6f9` |

## 2. Store Listing Copy

### Short description
```text
Right-click mouse gestures and a transparent radial compass that trigger app-specific shortcuts across browsers, editors, terminals, and File Explorer.
```

### Full Store description
```text
Flick Gesture Control turns right-button mouse drags and scroll gestures into keyboard shortcuts tailored to the application you are using.

Hold the right mouse button and drag up to open a new tab in a browser, create a new file in VS Code, or open a new tab in Windows Terminal. Drag down to close, left or right to navigate, or hold right and scroll to switch windows and tabs. A normal right-click without dragging keeps opening the standard context menu.

Built-in presets cover popular browsers, File Explorer, code editors (VS Code, Cursor, Windsurf, Zed, Kiro), AI desktop apps (ChatGPT, Codex, Claude Desktop, Antigravity), terminals, Obsidian, Notion, Discord, Slack, Office apps, and media tools. For unfamiliar Windows applications, Flick checks standard menus and accessible commands locally to map supported actions without overwriting custom profiles.

Customize any direction from the interactive Compass Map in Settings, or press your QuickAssign shortcut right from the app you are working in (hold right-click and press E on the dial, use the tray menu, or press Ctrl+Alt+F).

Flick runs locally as a standard-user desktop utility with no account, no ads, no telemetry, and no background network activity in the Microsoft Store build.
```

### Feature highlights (bullet points for Partner Center **Product features**)
- Context-aware right-click mouse gestures for browsers, editors, AI apps, terminals, and File Explorer
- Normal right-click context menu preserved; return to the start point or press Escape to cancel a drag
- Interactive radial compass with Dynamic, Floating, and Invisible display modes
- Quiet Precision design system with live Dark, Light, and System themes synced with Windows plus keyboard-first Settings navigation
- Hold right and scroll to switch windows or tap left first to switch tabs, chats, or channels
- QuickAssign overlay to bind or clear any direction without leaving the current app
- Configurable global QuickAssign shortcut (default Ctrl+Alt+F) with conflict detection
- One-click Disable Flick in <App> from the tray plus a custom excluded applications list
- Built-in safety exclusions for password managers, security prompts, and anti-cheat games
- Timed pause (15 minutes, 1 hour, or until resumed) with a distinct paused tray icon and tooltip countdown
- Validated XML import/export and automatic local backups (up to 5 retained) before import or reset
- Four-slot in-memory Pocket for holding text, images, or file references while you work
- Opt-in startup managed through Windows Startup Apps (`windows.startupTask`), with zero network requests in the Store build

### Search keywords (Partner Center allows up to 7)
1. `mouse gestures`
2. `right click gestures`
3. `radial menu`
4. `keyboard shortcuts`
5. `window switcher`
6. `productivity utility`
7. `tab switcher`

### Category & Subcategory
- **Category:** `Utilities & tools`
- **Subcategory:** *(none / leave blank if optional, or `System utilities` if offered in your region)*

### URLs
- **Privacy policy URL (required for Desktop Bridge / `runFullTrust`):** `https://github.com/justfsl50/flick/blob/main/docs/privacy.md`
- **Support URL / Contact:** `https://github.com/justfsl50/flick/issues`
- **Website URL:** `https://github.com/justfsl50/flick`

### Copyright / Release notes (What's new)
- **Copyright:** `© 2026 Faisal Ansari`
- **Release notes (v1.10.0):**
  ```text
  Initial Microsoft Store release. Includes the Quiet Precision design system (Dark, Light, and System themes synced with Windows, adaptive charcoal/ceramic radial compass, keyboard-first Settings navigation), context-aware right-click mouse gestures, interactive Compass Map, QuickAssign, per-app exclusions, timed pause (15 min / 1 hr / manual), configurable global shortcut, About & Utilities page, and validated settings backup/reset safety.
  ```

## 3. Restricted Capability Justification (`runFullTrust`) & Certification Notes

Paste the following into **Submission options → Notes for certification**:

```text
Flick Gesture Control is a standard-user (`asInvoker`) Win32 desktop mouse-gesture utility built with .NET Framework 4.0 WinForms (runs natively on Windows 10/11 via .NET Framework 4.8). It does not require administrator privileges, an account, or internet access.

Why `runFullTrust` is required:
1. Installs a local low-level mouse hook (`WH_MOUSE_LL`) only while the pointer is over enabled desktop apps (password managers, Windows Security/UAC prompts, anti-cheat games, and user-excluded apps are excluded and receive unmodified input).
2. Dispatches user-initiated keyboard shortcuts and normal right-click replay using `SendInput`.
3. Reads the active window's process name, class name, and UI Automation menu shortcuts locally in memory to choose matching preset actions.
4. Renders a per-pixel alpha layered radial compass (`UpdateLayeredWindow`) and DWM thumbnail tab preview.

Store policy compliance:
- The Microsoft Store package is compiled with `/define:FLICK_STORE`, which removes the GitHub update checker and `System.Net.WebClient` code path entirely. Updates are delivered exclusively through the Microsoft Store.
- Auto-start is opt-in and declared via `windows.startupTask` (`TaskId="FlickStartup"`, `Enabled="false"`). No raw `HKCU\...\Run` registry entries are written.
- Reads `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme` read-only when Appearance is set to System; never modified or transmitted.
- No telemetry, analytics, ads, cloud sync, or background network traffic.

How to test:
1. Launch Flick Gesture Control from Start or the Store Open button. On first launch, Quick setup appears in the foreground with a safe practice pad and explains how to pause, configure, and exit from the system tray icon.
2. Click "Hide to tray" (or complete an upward right-click drag in the pad, then click "Done").
3. Open a browser with two tabs (e.g., Edge or Chrome):
   - Single right-click without moving: normal context menu opens.
   - Hold right-click for ~0.5s: the radial compass appears.
   - Hold right-click, drag up, and release: opens a new tab.
   - Hold right-click, drag down, and release: closes the current tab.
4. Right-click the Flick tray icon to test:
   - "Disable Flick in <App>" (re-enable anytime from the same menu or Settings → About → Excluded applications).
   - "Pause for" (15 minutes, 1 hour, Until resumed, Resume now) — tray icon switches to a dimmed icon with amber pause bars and shows remaining time in the tooltip.
   - "Gesture settings" to open Settings (Gestures / Practice / Preferences / About). In Preferences, switch Appearance between Dark, Light, and System to confirm the UI and radial compass update cleanly (System follows Windows app mode).
   - "Quit Flick" to exit cleanly.
```

## 4. Screenshots & Store Listing Assets

All screenshots are real Windows renders framed on clean `1920×1080` PNG canvases (meeting Microsoft's `>= 1366×768`, PNG-only, `< 50 MB` requirement). Recommended upload order:

1. `store/Assets/StoreListing-1-Studio.png` — *Caption:* `Automatic gesture presets for browsers, editors, AI apps, and File Explorer.`
2. `store/Assets/StoreListing-2-Compass.png` — *Caption:* `Transparent radial compass readable over dark editors and light web pages.`
3. `store/Assets/StoreListing-3-QuickAssign.png` — *Caption:* `Practice safely and assign custom shortcuts without leaving the active app.`
4. `store/Assets/StoreListing-4-Preferences.png` — *Caption:* `Quiet Precision Light theme with System, Dark, and Light appearance switching, display mode, scroll order, drag distance, and timing controls.`
5. `store/Assets/StoreListing-5-About.png` — *Caption:* `Manage excluded apps, QuickAssign shortcut, backups, and settings reset.`
6. Optional Store tile icon (`1:1`, `300×300` PNG): `store/Assets/StoreListing-300x300.png`

Note: `store/build-msix.ps1` automatically excludes `StoreListing-*.png` from the `.msix` package.

## 5. Remaining Partner Center Configuration Steps (Manual)

These actions require your Microsoft Partner Center session and cannot be automated from this environment:

1. **Create a new submission** under your reserved app **Flick Gesture Control**.
2. **Pricing and availability:** Choose markets (e.g., all markets), visibility (Public), pricing (`Free`), and schedule.
3. **Properties:** Select category (`Utilities & tools`), enter the Privacy Policy URL, Support URL, and Website URL from Section 2.
4. **Age ratings:** Complete the IARC questionnaire (no UGC, no ads, no purchases, no mature content, no data sharing).
5. **Packages:** Upload `dist/Flick-1.10.0-x64.msix` (confirm Partner Center accepts `FaisalAnsari.FlickGestureControl`, `1.10.0.0`, `x64`, `runFullTrust`).
6. **Store listings (English):** Paste the short description, full description, product features, keywords, copyright, and release notes from Section 2; upload the 5 `StoreListing-*.png` screenshots and optionally `StoreListing-300x300.png`.
7. **Submission options:** Paste the `runFullTrust` justification and testing steps from Section 3 into **Notes for certification**.
8. **Run local Windows checks before clicking Submit:**
   - Install and test the exact RC installer/portable build and (if you have a local dev cert) sideload-test the `.msix`.
   - Run **Windows App Certification Kit (`appcert.exe`)** against the installed package on your Windows PC.
   - Review the final Partner Center summary and click **Submit to the Store**.
