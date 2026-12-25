# Flick 1.9 for Windows

## First minute

Quit the older copy from its tray icon after saving anything in Pocket. Install the x64 MSI or extract the portable ZIP and start Flick.exe. Keep Defender enabled. This build is unsigned. If Windows blocks it, wait for a signed build.

Start with a right-button drag up. The same motion opens a tab in a browser, a file in a supported editor or a tab in a supported terminal. Try one upward drag in Quick start. Practice leaves your tabs and windows alone. Choose Done to return to your app. Open Quick start again from settings at any time.

## Three gestures to remember

1. Hold right and scroll to switch windows. Release right to choose.
2. Hold right, tap left once and scroll to switch tabs in supported apps. Release right to finish.
3. Hold right and pause to see the compass. Drag toward an action and release. Once you know it, drag immediately.

The first scroll picks a mode until you release right. Click Windows first in Preferences to swap the scroll order. To cancel a drag, return to the starting point before releasing or press Escape while holding right. Completed scroll actions take effect immediately. For the usual context menu, click right without moving.

## What changes with the app

| App | Up | Down | Left and right |
| --- | --- | --- | --- |
| Browser | New tab | Close tab | Back and forward |
| File Explorer | New tab on supported Windows versions | Close tab or window | Back and forward |
| Cursor and VS Code | New file | Close editor | Back and forward |
| Windows Terminal | New tab | Off | Previous and next tab |
| Word and Excel | New document or workbook | Off | Off |
| Desktop and taskbar | Off | Off | Off |

Hold right and double-click left for Up or triple-click left for Down. In a browser, upper left reopens a tab and upper right opens the current address again. Browser Undo is available for 4.5 seconds when using the default shortcuts. Closing the last tab can close the window.

## AI shortcuts

Drag lower right for the assistant in Cursor, VS Code, Windsurf or Kiro. Selected code can be added as prompt context by the editor. In the Antigravity app, drag up to start a conversation. In Claude Desktop, ChatGPT and Codex, hold right, tap left once and scroll to switch chats. Browser tabs and terminal sessions retain their host app gestures.

## Desktop shortcuts

Flick matches desktop apps automatically. In VS Code, drag upper right for the command palette. In Obsidian, drag up for a note. In Discord, tap left once while holding right and scroll through channels. In Windows 11 Task Manager, drag lower left for the process filter where available. An elevated app can reject input. Sites in a browser use the browser gestures.

Defaults assume standard keyboard layouts and keymaps. A custom profile takes priority. For an app with multiple keymaps, check the displayed shortcut before trying it on a document. Close can dismiss a window when the last tab closes.

## Application shortcuts

Switch to an app and hold right to see its available actions. Flick checks classic menus and accessible menu or toolbar shortcuts in unfamiliar applications. Up uses a recognized New command. Down requires an explicit Close Tab shortcut in discovered apps. Left and right navigate where supported. A missing action never turns into a volume or window command. A blank direction does nothing.

To override an action, click its row, press the shortcut and choose Save & close. Delete clears a binding. Saving an edit makes the current set of shortcuts a fixed profile for that app. To restore discovery for an unfamiliar app, use Reset gestures, enable the app, then Save & close and return to the app. Existing customized profiles keep their old mappings until reset.

## Practice and preferences

Double-click the tray icon to see the last supported app. Practice previews a movement without sending its shortcut. Preferences controls the compass, scroll order and updates. Turn off Enabled to exclude the current app.

Dynamic shows the compass after a pause. Floating adds a draggable edge handle. Invisible hides Flick overlays. Right-click the tray icon to pause or quit.

## Pocket

Open Pocket from settings or the tray. Drop text, an image or file references into one of four temporary slots. Click an empty row or press Ctrl+V to save clipboard content. Click an item or press 1 to 4 to copy it back. Drag it to another app or choose Replace to overwrite it from the clipboard. Closing Pocket forgets its contents. Clearing Pocket leaves the Windows clipboard alone. File references still need the original files.

## Privacy and limits

Flick matches process names and window classes to preset shortcuts. For unrecognized apps, Flick checks standard menus and UI Automation for recognized English commands when focus changes. Custom controls and collapsed menus may hide shortcuts. Unsupported gestures stay off. It cannot discover arbitrary app commands. Windows Settings and elevated Task Manager sessions may restrict gestures. Games, maps, Explorer right-drag menus and 3D tools can conflict with gestures. Pause Flick or disable it for that app. Secure desktops and some password managers are excluded. Exclusions cannot cover every app or individual field.

Mouse gestures run locally. No analytics, automatic clipboard capture or input history. Settings are in %LOCALAPPDATA%/Flick/settings.xml. Optional update checks read VERSION from GitHub. Windows clipboard history has its own settings.


## Build and test

Run `build.cmd` on Windows with .NET Framework 4.8. Build the installer with `dotnet build installer/Flick.wixproj -c Release`, then run `python verify.py` and `python installer/verify-ui.py`. Run `dotnet run --project portable/checks` with .NET 8. Set `FLICK_BENCH=1` and run `bin/Smoke.exe` for a 30-second idle sample in the test process.

## Other platforms

See the [macOS](../ports/mac/README.md) and [Linux X11](../ports/linux/README.md) instructions. Both are experimental command-line helpers. Native testing is pending.


For preview downloads, run python package_downloads.py after verifying the MSI. Set FLICK_TEST_RENDER=1 before building to generate bin/shortcuts.md and the UI previews. For signed releases use [the signing instructions](signing.md).
