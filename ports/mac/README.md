# Flick for macOS

The command-line helper discovers actions in the foreground app's native menu bar. It uses macOS Accessibility to invoke the menu item, so custom shortcuts and keyboard layouts do not need to match a preset. Run these commands from the repository root.

```sh
swiftc ports/mac/Flick.swift -o FlickMac
./FlickMac --self-test
./FlickMac --mouse
```

The self-test covers gesture classification, command matching and representative app shortcuts without requesting permissions. For live gestures, grant Flick Accessibility access in System Settings under Privacy & Security. Quit with Ctrl+C.

| Input | Action when available |
| --- | --- |
| Hold right and drag up | New tab, file, document, note or window |
| Hold right and drag down | Close Tab |
| Hold right and drag left or right | Back or Forward |
| Hold right and drag down-left | Find |
| Hold right and scroll | Previous or next tab |
| Command and scroll | Switch applications |

An ordinary right-click still opens one context menu. Return a drag to its start before releasing to cancel. Windows with recognized actions intercept right-drag, so omit `--mouse` for apps that rely on native right-drag. Add `--tabs` if you also want Control and scroll to switch tabs in supported apps.

Flick matches a small set of English command names in accessible menus. Apps that use custom controls or other menu languages may expose fewer actions. Known apps can use keyboard defaults when a matching menu action is unavailable. Customized keyboard shortcuts and layouts can affect these defaults. Closing a tab requires an explicit Close Tab menu item. The helper skips password and authentication app identifiers and uses focused-window checks before dispatch.

| App | Examples of keyboard defaults |
| --- | --- |
| Safari, Chrome and Edge | New tab, history and find |
| Chrome and Firefox | Select the tab immediately to the left or right |
| Finder | New tab, folder history and find |
| Terminal | New tab, tab switching and find |
| VS Code | New file, editor history and find |
| Notes and TextEdit | New note or document |

## Verify on a Mac

Open TextEdit and a browser with two disposable tabs. Compare the same upward motion in both windows. Verify that right-click produces a single menu, that returning to the starting point cancels, and that dragging down only closes an explicit tab. Try Back, Forward, Find and right-scroll where those entries exist. Switch focus during a drag and confirm that the newly active window receives no command. Repeat after moving the window to another display. The helper is an unsigned source build and needs native integration testing.

[Safari](https://support.apple.com/guide/safari/keyboard-shortcuts-and-gestures-cpsh003/mac) | [Chrome](https://support.google.com/chrome/answer/157179) | [Edge](https://support.microsoft.com/en-us/edge/keyboard-shortcuts-in-microsoft-edge) | [Firefox](https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly) | [Finder](https://support.apple.com/en-us/102650) | [Terminal](https://support.apple.com/guide/terminal/keyboard-shortcuts-trmlshtcts/mac) | [VS Code](https://code.visualstudio.com/docs/reference/default-keybindings) | [Notes](https://support.apple.com/guide/notes/keyboard-shortcuts-apd46c25187e/mac)

[Apple menu bar attribute](https://developer.apple.com/documentation/applicationservices/kaxmenubarattribute) | [Apple accessibility actions](https://developer.apple.com/documentation/applicationservices/1462091-axuielementperformaction)

For the supported AI apps, see the [platform gesture reference](https://github.com/justfsl50/flick/blob/main/docs/ai-apps.md).
