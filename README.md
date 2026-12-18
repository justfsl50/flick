# Flick

**Mouse gestures for Brave on Windows** Â· 0.1.0 preview Â· MIT

Move your pointer halfway down Brave's right edge. Double-click the blue strip to open a tab. Drag down with the right mouse button to close the active tab. Triple-click to bring it back.

Flick draws its own narrow control over the active Brave window. It works with the vertical tab strip collapsed. Page text, links and the rest of the sidebar keep their usual click behavior.

## Get started

1. Download the [source ZIP](https://github.com/justfsl50/flick/archive/refs/heads/main.zip) and extract it.
2. Run **build.cmd** on 64-bit Windows 10 (1703 or newer) or Windows 11 with .NET Framework 4.8. The script uses the Windows C# compiler and runs the tests. No package downloads.
3. Run **bin/Flick.exe** as a normal user. Focus a Brave window and look for the blue strip. For a portable build, just run **Flick.exe**.
4. Right-click the strip or the blue lightning bolt tray icon for the guide, a wider target, gesture toggles, Pause or Quit. Double-click the tray icon to toggle Pause. Settings reset when you exit.

## Gestures

Start on the blue strip. For a drag, hold the indicated button, travel at least 56 logical pixels and release. A short or diagonal drag cancels.

| Gesture | Action | Brave shortcut |
| --- | --- | --- |
| Double left-click | Open a new tab | Ctrl+T |
| Triple left-click | Restore the last closed tab or window | Ctrl+Shift+T |
| Right drag up | Open immediately | Ctrl+T |
| Right drag down | Close the active tab | Ctrl+W |
| Right drag left | Back | Alt+Left |
| Left drag left | Forward | Alt+Right |
| Wheel up / down | Previous / next tab | Ctrl+PageUp / Ctrl+PageDown |

A double-click waits up to about 0.45 seconds for a possible third click. Use the upward drag for immediate opening. Closing the last tab can close the browser window. Test with a blank tab before using this on real work.

## Limits and privacy

- The strip occupies a 13 by 208 logical pixel area and intercepts clicks there. It can overlap a scrollbar or a tab. Pause from the tray to use that area normally.
- Commands go to the active tab, even if a different tab is underneath the strip. Double-clicking a tab label itself keeps Brave's normal behavior.
- Full-screen and very small windows are excluded. Wheel routing depends on Windows' inactive-window scrolling setting. Elevated browser sessions, popups and multiple displays need more testing.
- Flick checks the foreground window class and process name and sends ordinary shortcuts. It does not install global input hooks, read page contents, store browsing history, contact a server or add itself to startup.
- Preview build. The gesture logic and form lifecycle have automated coverage. Live Brave interaction still needs validation on a user desktop.

## Development

Edit **Gestures.cs** for timing and mappings, **Flick.cs** for the window, tray and input handling, and **Tests.cs** for regression tests. Run **build.cmd** before submitting changes. For a manual check, switch to another app during a pending double-click and confirm no command fires there. Check that Pause hides the strip and Quit removes the tray icon.

Contributions are welcome. Please include Windows and Brave versions, display scaling, and exact reproduction steps when reporting a bug.
