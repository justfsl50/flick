# Flick 0.5

Mouse gestures across Windows. Hold the right button where you are reading. Flick immediately or wait roughly a quarter second for the compass. Release inside the same window. A stationary right-click opens the usual menu.

## Start

Quit the previous instance from the tray or strip menu. Extract the Windows ZIP and run Flick.exe as a normal user. To build from source, run build.cmd with .NET Framework 4.8 on x64 Windows 10 (1703+) or 11, then launch bin/Flick.exe. No package downloads.

Gesture settings open on launch. Select a shortcut field and press a Ctrl or Alt combination or a function key to record it. Backspace clears a field. Click Save & close to apply. Try the compass in the playground. Use the right button over the center and move at least 56 pixels before releasing. The translucent compass uses vector icons and shows the selected action in the center. Red marks the default close gesture. The playground reports the detected shortcut without sending it. Save or close settings to activate live gestures. Reopen it from the tray icon. Double-click the icon to pause or resume.

## Universal controls

Hold right, tap left once, then scroll to preview eligible open windows. Release right over the original app to switch. Invisible mode skips the visual preview. Windows focus restrictions and protected or minimized content can limit previews or activation.

- Brave has its own settings. Other browsers covers recognized processes including Chrome, Edge, Firefox, Opera and Vivaldi.
- Other applications handles unmatched desktop windows. Scroll while holding right to switch windows. Up opens Task View, down shows the desktop, left/right change volume, upper diagonals move between virtual desktops, lower left toggles mute and lower right opens screen snipping. Two and three left clicks while holding right map to up and down.
- VS Code, File Explorer and Spotify have dedicated profiles. Media keys can affect the current Windows media session.
- Choose Add application and select an executable to customize it. The executable is not launched. Matching uses its name across all paths. Choose the browser preset for unrecognized browsers. Disable a specific profile to exclude that app. Right-click any shortcut field to choose a system action.
- Some password managers, games, shell windows, dialogs, remote desktop clients and non-browser fullscreen windows are excluded. Detection is partial. Flick cannot identify sensitive fields inside an app. Pause before using any app that needs native right-drag behavior. Apps running as administrator may ignore shortcuts.
- The down/triple-click toggle blocks that gesture in every profile, regardless of the assigned action.

## Brave controls

| While holding right | Action |
| --- | --- |
| Up or two left clicks | New tab |
| Down or three left clicks | Close active tab |
| Left or right | Back or forward |
| Upper left | Restore last closed tab |
| Upper right | Open the current address in another tab |
| Lower left | History |
| Lower right | Toggle fullscreen |
| Wheel up or down | Switch to previous or next tab |

Release right after completing all left clicks. Short and ambiguous drags cancel. Opening the current URL again does not copy form state or history. Closing the last tab can close the window. Undo sends Ctrl+Shift+T for 4.5 seconds in the same active browser window with default close and restore bindings. It restores the latest closure, which may differ if you close another tab. Flick cannot verify whether Brave accepted a shortcut.

## Display

- Dynamic is the default. Hold right to see the compass. Move to see a fading trail.
- Floating adds a pill. Drag it with the left button to snap to any window edge. Double-click to open, triple-click to close, scroll to switch or right-click for options.
- Invisible hides all overlays, including Undo. Use the tray icon for settings.
- While holding right and scrolling, the selected tab changes immediately. Flick shows a live Windows DWM thumbnail of the active browser window with its title. If thumbnails are unavailable, only the title may appear. Release right to dismiss. This is not a gallery of inactive tabs.

The tray menu controls trails, previews, Undo, closing and wheel gestures. Disabling gestures anywhere switches to the floating pill. Consider this for maps and 3D editors that need right-drag.

## Profiles and shortcuts

New installations enable all six profiles. Existing profile preferences are preserved. Explorer tab commands require a tab-capable Windows version. Shortcuts depend on the active app and its keybindings. Set Ctrl, Alt or Shift combinations with letters, digits, arrows, Tab, Enter, PageUp, PageDown, Home, End, Delete, Insert, Esc or Backspace. F1 through F16 also work alone. Clear an entry to disable it. The close toggle controls the down/triple gesture only. Custom shortcuts can perform other actions. Test in the playground first.

Settings are stored under %LOCALAPPDATA%\Flick\settings.xml. Flick uses a low-level mouse hook while eligible windows are active and ignores injected events. It sends local shortcuts. No network, input logs, saved previews or automatic startup. Small windows, elevated apps, mixed DPI and custom mouse drivers may have limitations.

## Verification

build.cmd runs gesture, shortcut and profile serialization tests and a form lifecycle smoke test. For manual verification, start with three blank tabs. Test all compass directions, normal right-click, triple-click, scrolling, Undo, disabling the close gesture, dragging the pill to each edge and switching focus mid-gesture. Check settings after restarting.

MIT license.
