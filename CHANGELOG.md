# Flick 1.10.0

- **Quiet Precision design system:** Native Dark, Light, and System themes synced live with Windows `AppsUseLightTheme` and DWM chrome, restrained WCAG AA violet accents, `Segoe UI Variable` + `Cascadia Mono` typography, an adaptive charcoal/ceramic radial compass, and keyboard-first Settings navigation (`Ctrl+K`/`/`, `Ctrl+1`–`4`, `Ctrl+S`, `Esc`, arrow keys/`Enter`/`Delete`).
- **Per-app exclusions:** Disable or re-enable Flick for the active app directly from the tray menu (`Disable Flick in <App>`), and manage custom exclusions from **About & Utilities → Excluded applications**. Built-in safety exclusions for password managers, security/UAC prompts, and anti-cheat games remain always on.
- **Timed pause:** Pause gestures for **15 minutes**, **1 hour**, or **Until resumed** from the tray menu. Uses a distinct dimmed/amber paused tray icon, displays remaining time in the tray tooltip, and tracks UTC time accurately across sleep and wake with no extra timers.
- **Configurable QuickAssign shortcut:** Change, disable, or restore the global QuickAssign shortcut (default `Ctrl+Alt+F`) with conflict detection and fallback reminders for **Hold right-click + E** and the tray menu.
- **About & Utilities page:** Shows app version and distribution channel (`Microsoft Store` vs `Standalone GitHub`), standalone update check (compiled out in the Store build), Microsoft Store & Windows Startup Apps links (in the Store build), **Show Quick setup at launch** toggle, **Open settings folder**, **User guide**, **Privacy policy**, and **Report an issue**.
- **Backup, import & reset safety:** Validates imported settings before touching active settings, saves verified timestamped local backups (retaining the 5 most recent) before import or reset, aborts cleanly if backup or save fails without overwriting existing settings, and asks for confirmation before resetting to defaults.
- **DPI & first-launch polish:** Scales sidebar navigation and button fonts cleanly across 100%, 125%, 150%, and 200% DPI (clamped to the screen working area), fixes a slight checkbox/button spacing overlap on Preferences, and clarifies how to pause, configure, and quit Flick on first launch.

# Flick 1.9.2

- Fix launch flow so clicking **Launch** after install (or opening from Start Menu / Microsoft Store) brings **Quick setup** or **Settings** cleanly to the foreground instead of blinking behind other windows or staying hidden in the system tray.
- Add `--background` flag for Windows sign-in auto-start so startup stays silent in the tray while interactive launches always show a visible window (required for smooth Microsoft Store certification).
- Make **Open settings** the primary button on Quick setup.
- Add interactive **Compass Map** workbench inside Settings (`Studio`), owner-drawn `DarkCheck` / `DarkRadio`, rounded `Pocket` image previews, and responsive `1024×768+` keycap layout.
- Finalize Microsoft Store MSIX identity (`FaisalAnsari.FlickGestureControl` / `Flick Gesture Control`), add `app.manifest` (`asInvoker`, `PerMonitorV2`, Win10/11 compatibility) + full PE `VersionInfo`, replace legacy `keybd_event`/`mouse_event` with `SendInput`, and verify all Windows packages pass on-demand Microsoft Defender scans.

# Flick 1.9.1 preview

- Add Windows presets for Claude Desktop, Kiro, Antigravity and Antigravity IDE. Add a lower-right assistant gesture to Cursor, Windsurf and VS Code. Preserve custom profiles.
- Extend the experimental macOS and Linux helpers with selected agent app actions. See [AI shortcuts](docs/ai-apps.md) for platform coverage.

# Flick 1.9.0 preview

- Add 35 Windows process names for development, productivity, creative, communication and media apps. See the [gesture reference](docs/shortcuts.md).
- Add the command palette to VS Code and compatible editors and a filter gesture for recent Windows 11 Task Manager versions.
- Expand experimental macOS and Linux presets and test the Linux command fallback.
- Verify each Windows preset on build and document the release signing procedure. This preview is unsigned.

# Flick 1.8.2 Windows preview

- Keep wheel ownership while the same browser has focus, including over overlays and through resizes.
- Send default browser tab shortcuts in a single native input batch. Allow scrolling before the left tap is fully released.

# Flick 1.8.1 Windows preview

- Keep scrolling through tabs or windows when the pointer drifts or the wheel reports horizontal tilt.
- Keep the Windows switcher active during a pause while right is held. Release to select or press Escape to cancel.

# Flick 1.8.0 Windows preview

- Try one upward drag and return to the app. Open Quick start again from settings.
- Keep Up for creation, Down for supported close commands and Left and Right for navigation. Missing directions stay off.
- Read action names around the compass. Cancel a drag by returning to the start.
- Reset a customized, unfamiliar application to restore shortcut discovery.
- Preserve edited profiles on upgrade. Reset them manually to adopt new defaults.
- macOS and Linux remain experimental 1.7 helpers.

# Flick 1.7.0 preview

- Practice one movement in a browser, editor and terminal.
- Discover Windows menu and toolbar shortcuts in unfamiliar apps and provide window controls when commands are hidden.
- Test native menu actions on macOS and AT-SPI command discovery on Linux with the experimental helpers.

# Flick 1.6.0 Windows preview

- Learn the same upward gesture across a browser, ChatGPT and VS Code. The walkthrough simulates four gestures without sending keystrokes.
- See actions and shortcuts for the active app. Choose Directions, Diagonals or Scroll and click a row to edit it.
- Use Practice to test a movement. Choose Preferences for scroll order, display mode and updates.

# Flick 1.5.0 Windows preview

- Use the ChatGPT desktop app, Codex, Notion, Slack, Word, Excel, PowerPoint and Notepad with built-in gestures. See [ChatGPT commands](https://learn.chatgpt.com/docs/app/commands).
- Detect selected commands in standard Win32 menus or click any row to assign a keyboard shortcut.
- The compass is 21% smaller. Practice uses larger text and live examples.
- The Mac and X11 helpers remain at 1.4.0.

# Flick 1.4.0 preview

## Changes since the 1.1 public preview

- Switch apps and Flick shows the matching gestures automatically. Customize shortcuts only when needed.
- Pause for 300 ms to see the compass. Fast gestures stay out of view. Return a drag to its starting point to cancel.
- Practice switching windows and tabs, opening and closing in the four-step walkthrough.
- Use dedicated actions on the desktop and taskbar. Elevated windows may restrict input.
- Save up to four temporary items in Pocket. Occupied slots require an explicit replacement.
- Try the experimental macOS Swift and Linux X11 Python helpers. These have separate feature sets and require native testing.

Quit the previous version after saving Pocket items. Existing Windows settings migrate on launch. The Windows downloads are unsigned.
