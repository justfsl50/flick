# Flick

Switch windows and tabs with your mouse. For Windows 10 and 11.

## Download

[Download Flick 1.0.0 for Windows](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.0.0-Windows.zip) · [Source](https://github.com/justfsl50/flick/archive/refs/heads/main.zip) · MIT

Extract the ZIP and run **Flick.exe** as a normal user. The portable app is unsigned and uses .NET Framework 4.8. If you already have Flick 0.5 running, quit it from the tray. The new version waits for it to exit. Open Flick again to bring up settings, or double-click its tray icon.

## Learn two gestures

| To do this | Hold the right mouse button and… |
| --- | --- |
| Switch windows | Scroll. Release right on the window you want. |
| Switch tabs | Tap left once, then scroll. Release right when done. |
| Open a tab | Flick up or click left twice. |
| Close a tab | Flick down or click left three times. |
| Go back or forward | Flick left or right. |
| Restore a closed tab | Flick up and left. |

The first scroll locks the action until you release right. Use **Windows first** in settings to reverse the two scroll gestures. The window gesture uses Windows Alt+Tab. The app gesture uses the selected profile. Windows Settings has no tabs, so its default app gesture does nothing. Browser and File Explorer tab actions require tab support.

Hold still for the compass. Release in a direction to act. A stationary right-click opens the context menu. Practice inside Flick before trying a real tab. The practice surface reports gestures without sending shortcuts.

## Set up once

- Select an app and press a shortcut in a field. Right-click for system actions or clear the field to disable it. The scrolling preference applies across profiles.
- Use **Add application** for a browser or app Flick does not recognize. The executable name identifies the app. Disable its profile to exclude it. Existing profile choices carry over except conflicting window actions in app scroll slots.
- Choose Dynamic for an on-demand compass, Floating for a draggable handle, or Invisible to hide Flick overlays. Windows still shows its own task switcher.
- Right-click the tray icon for Pause, wheel controls, Close controls, trails, browser previews and Undo. Undo sends Ctrl+Shift+T to the same browser window for 4.5 seconds. It restores the latest closure. Closing the last tab can close the window.
- Pocket holds four temporary items. Drop plain text, bitmaps or file references onto slots, or choose Paste here. Click to copy or drag out to a compatible app. Closing Pocket clears its slots. It does not clear the Windows clipboard.

## Privacy and limits

Flick uses a Windows mouse hook and sends local shortcuts. It ignores simulated mouse events. No account, analytics or input history. Settings live in %LOCALAPPDATA%\Flick\settings.xml. Optional update checks read VERSION from GitHub. You choose whether to download and install a new build.

Right-drag can conflict with games, maps, 3D tools and Explorer drag menus. Pause Flick to restore native behavior. Small windows, elevated apps, some full-screen programs, password managers and protected desktops may not work. App exclusions are partial. Browser fields cannot be identified individually. Alt+Tab follows your Windows preferences, including any Edge tabs Windows includes. A six-second idle timeout cancels a stuck window switch.

## Build and test

Run **build.cmd** on x64 Windows. It compiles the executable and runs gesture, profile, Pocket and rendering tests. The resulting app is in bin. No packages are downloaded.

Manual release check: try the window gesture in File Explorer, Windows Settings and a browser. Check the active tab stays put. Then switch tabs inside Explorer and the browser, reverse the preference and verify both gestures. Check ordinary right-click, high-resolution wheels, rapid releases and switching focus mid-gesture.

The ZIP includes the license and this guide. The SHA-256 of the packaged Flick.exe is `074320E2BC1F1667038D666AA373B8829C8557AD278D4C321F576B3366E6E16F`.

