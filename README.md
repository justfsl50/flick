# Flick

Mouse gestures for Brave on Windows | 0.2.0 preview | MIT

Hold the right mouse button anywhere inside the active Brave window. Scroll to change tabs, drag up to open one or drag down to close it. Release the button to finish. You can leave the pointer where you are reading.

## Gestures

| While holding right | Action |
| --- | --- |
| Double-click left, then release right | Open a new tab |
| Triple-click left, then release right | Close the active tab |
| Scroll up or down | Previous or next tab |
| Drag up or down | Open or close a tab |
| Drag left or right | Back or forward |

Keep the pointer steady for clicks. For drags, move at least 56 logical pixels in one direction. Release inside Brave. Plain left-clicks still select text. A single right-click opens the usual menu on release. Sites that use right-drag, such as maps and 3D editors, may conflict with Flick. Turn off **Gestures anywhere in Brave** in the tray menu for those sites.

The narrow strip halfway down the right edge is turquoise when anywhere gestures are available and blue in strip-only mode. On the strip, double-click left to open, triple-click left to close, or scroll to switch. Right-click for options. On the strip you can also right-drag up, down or left to open, close or go back, and left-drag left to go forward.

Closing the last tab may close the window. Press **Ctrl+Shift+T** to reopen a closed tab. Test with a spare blank tab first.

## Get started

1. Quit any previous copy from its tray or strip menu.
2. For a portable build, extract the ZIP and run **Flick.exe** as a normal user. To build from [source](https://github.com/justfsl50/flick/archive/refs/heads/main.zip), extract and run **build.cmd** on 64-bit Windows 10 (1703 or newer) or Windows 11 with .NET Framework 4.8. Then launch **bin/Flick.exe**.
3. Focus Brave. Right-click the strip or tray icon for the guide, gesture controls, Pause or Quit. Double-click the tray icon to pause or resume. Settings reset on exit.

## Scope and privacy

Flick checks the foreground window and process. While an eligible Brave window is active, anywhere mode uses a Windows low-level mouse hook. It filters mouse input locally, ignores injected events, and sends keyboard shortcuts to Brave. It does not record input, read page contents, contact a server or add itself to startup. Pausing or disabling anywhere mode removes the hook.

The strip overlays a 13 by 208 logical pixel area and can overlap a scrollbar or tab. Commands act on the active tab. Full-screen and very small windows are excluded. Elevated sessions, multiple monitors, and nonstandard mouse drivers need more testing.

## Development

Run **build.cmd** to compile and test. Gesture rules live in Gestures.cs, mouse handling in Anywhere.cs and the tray and strip in Flick.cs. Manually verify ordinary right-click, triple-click, wheel switching and cancellation when switching to another app before releasing right.
