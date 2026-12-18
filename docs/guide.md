# Flick 1.4 for Windows

## First minute

Quit the older copy from its tray icon after saving anything in Pocket. Install the x64 MSI or extract the portable ZIP and start Flick.exe. Keep Defender enabled. This build is unsigned. If Windows blocks it, wait for a signed build.

Try the four Quick start exercises inside the preview. They leave your tabs and windows alone. Open Quick start again from settings at any time.

## Three gestures to remember

1. Hold right and scroll to switch windows. Release right to choose.
2. Hold right, tap left once and scroll to switch tabs in supported apps. Release right to finish.
3. Hold right and pause to see the compass. Drag toward an action and release. Once you know it, drag immediately.

The first scroll picks a mode until you release right. Choose Windows first in settings to swap the scroll order. To cancel a drag, return to the starting point before releasing or press Escape while holding right. Completed scroll actions take effect immediately. For the usual context menu, click right without moving.

## What changes with the app

| App | Up | Down | Left and right |
| --- | --- | --- | --- |
| Browser | New tab | Close tab | Back and forward |
| File Explorer | New tab on supported Windows versions | Close tab or window | Back and forward |
| Cursor and VS Code | New file | Close editor | Back and forward |
| Windows Terminal | New tab | Off | Previous and next tab |
| Desktop and taskbar | Task View | Show desktop | Volume |

Hold right and double-click left for Up or triple-click left for Down. In a browser, upper left reopens a tab and upper right opens the current address again. Browser Undo is available for 4.5 seconds when using the default shortcuts. Closing the last tab can close the window.

## Make it yours

Double-click the tray icon. Flick follows the last supported window. Switch to another app and return to Flick to see its actions. Check the Automatic heading, choose Customize, then press a shortcut in a field or right-click for presets. Turn off Enabled to exclude that app. Save & close keeps edits. Cancel discards unsaved changes.

Dynamic shows the compass after a pause. Floating adds a draggable edge handle. Invisible hides Flick overlays. Right-click the tray icon to pause or quit.

## Pocket

Open Pocket from settings or the tray. Drop text, an image or file references into one of four temporary slots. Click an empty row or press Ctrl+V to save clipboard content. Click an item or press 1 to 4 to copy it back. Drag it to another app or choose Replace to overwrite it from the clipboard. Closing Pocket forgets its contents. Clearing Pocket leaves the Windows clipboard alone. File references still need the original files.

## Privacy and limits

Flick matches process names and window classes to preset shortcuts. Unknown apps get Windows controls. It cannot discover arbitrary app commands. Windows Settings and elevated Task Manager sessions may restrict gestures. Games, maps, Explorer right-drag menus and 3D tools can conflict with gestures. Pause Flick or disable it for that app. Secure desktops and some password managers are excluded. Exclusions cannot cover every app or individual field.

Mouse gestures run locally. No analytics, automatic clipboard capture or input history. Settings are in %LOCALAPPDATA%/Flick/settings.xml. Optional update checks read VERSION from GitHub. Windows clipboard history has its own settings.

## Build and test

Run build.cmd on Windows with .NET Framework 4.8. Use Python 3.12 x64 to run package.py and verify.py after building. Run dotnet run --project portable/checks with .NET 8. Set FLICK_BENCH=1 and run bin/Smoke.exe for a 30-second idle sample in the test process.

## Other platforms

See the [macOS](../ports/mac/README.md) and [Linux X11](../ports/linux/README.md) instructions. Both are experimental command-line helpers. Native testing is pending.
