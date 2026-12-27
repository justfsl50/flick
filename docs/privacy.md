# Flick Gesture Control Privacy Policy

**Effective date:** December 27, 2026

Flick Gesture Control ("Flick") is a local desktop mouse-gesture utility for Windows published by Faisal Ansari. Flick is designed to work entirely on your device and does not collect, store, sell, or transmit personal data to the developer or any third party.

## Data Flick does not collect
- No account, login, email address, or personal identifiers.
- No telemetry, analytics, crash reports, or usage tracking.
- No cloud sync or remote storage of your shortcuts, clips, or window titles.
- No keylogging or background recording of typed text.

## Local data stored on your device
Flick reads and stores the following data strictly on your own computer:
- **Gesture settings (`%LOCALAPPDATA%\Flick\settings.xml`):** Your display mode, appearance theme (`System` / `Dark` / `Light`), drag distance, timing, scroll order, custom app gesture mappings, user-excluded process names, QuickAssign shortcut, and Quick setup launch preference.
- **Windows theme preference (read-only):** When **Appearance** is set to **System**, Flick reads `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize\AppsUseLightTheme` locally to match your Windows dark or light mode. It is never modified or transmitted.
- **Local settings backups (`%LOCALAPPDATA%\Flick\settings.backup-*.xml`):** Before importing or resetting settings, Flick saves a local copy of your existing `settings.xml` and retains up to the 5 most recent backups.
- **Installed app list (read-only, in memory):** When you open Settings or click *Scan apps*, Flick reads Windows `App Paths` and `Uninstall` registry keys locally to help show installed apps in the profile picker. This list is never uploaded.
- **Local editor keymaps (read-only):** For supported editors (such as VS Code, Cursor, Windsurf, Zed, and Windows Terminal), Flick may read local `keybindings.json` / `keymap.json` / `settings.json` files to mirror your existing shortcuts. It never modifies those files.
- **Active window accessibility menus (in memory):** Flick inspects the active window's class name, process name, and menu shortcuts to suggest relevant actions for that app.
- **Pocket clipboard slots (in memory until copied):** Items placed into Pocket's 4 slots stay in memory while Flick is running and are cleared when Flick exits. However, when you explicitly click a slot or press `1–4` to copy an item to the Windows clipboard, Flick sets the clipboard with persistence enabled (`Clipboard.SetDataObject(..., copy: true)`) so that copied item **remains on your Windows clipboard (and in Windows Clipboard History, if enabled) after Flick exits** until overwritten or cleared by you or Windows.

## Network access
- **Microsoft Store build:** Makes **no network requests**. Updates are delivered exclusively through the Microsoft Store.
- **Standalone GitHub build:** Only connects to `raw.githubusercontent.com` to compare the latest version number if you manually click *Check for updates* or enable the optional *Check GitHub for updates on launch* setting (off by default).

## Uninstalling and deleting local data
You can uninstall Flick at any time via Windows Settings. To remove saved preferences and backups, delete the `%LOCALAPPDATA%\Flick` folder.

## Contact
Questions or privacy concerns can be submitted through the public GitHub repository issue tracker:
https://github.com/justfsl50/flick/issues
