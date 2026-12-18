# Customize Flick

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

For a manual release check, try the window gesture in File Explorer, Windows Settings and a browser. Check the active tab stays put. Then switch tabs inside Explorer and the browser, reverse the preference and verify both gestures. Check ordinary right-click, high-resolution wheels, rapid releases and switching focus mid-gesture.

## Distribution and platform work

Run python package.py with Windows x64 Python 3.12 after build.cmd to generate an unsigned per-user MSI. Test installation, repair and uninstall on a clean Windows account before public release. Sign the executable before packaging, then sign the MSI and verify both signatures for direct distribution. For the Store, build a separate MSIX using the publisher identity assigned in Partner Center.

Run dotnet run --project portable/checks with .NET 8 to test the shared gesture recognizer. A native adapter begins a Chord on right down, passes left taps and normalized wheel deltas, then calls Finish on release. A full wheel detent is 120 units. Cancel on focus loss or lost capture. Keep ordinary clicks native, release any held modifiers on cancellation and suppress only recognized actions.

The current desktop app runs on Windows. macOS needs a permission-aware mouse event adapter and native application switching. Linux needs separate desktop integration for X11 and Wayland compositors. Neither native port is included. The CI matrix tests recognition only on those systems.
