# Flick for Linux

Flick can use the active application's exposed menu shortcuts on X11. On Wayland, bind Flick commands through your desktop or compositor when it supports a suitable shortcut. App menus, supported input and permissions vary across desktops.

## X11 mouse bindings

You need Python 3 and python-xlib. Install the optional PyGObject and AT-SPI introspection packages for discovery. On Debian or Ubuntu these packages are named `python3-xlib`, `python3-gi` and `gir1.2-atspi-2.0`. Use the distribution's Python when you install distribution packages.

    /usr/bin/python3 flick.py --side-tabs --no-windows

The back and forward thumb buttons (X11 buttons 8 and 9) switch tabs. Flick looks for enabled Previous Tab and Next Tab actions exposed through AT-SPI and uses the actual shortcut shown there. Preset keys cover recognized apps without a usable AT-SPI binding. When Flick cannot resolve the command, your normal side click goes through.

You can also map other app commands to the two side buttons. Flick first uses a shortcut reported by the active app's accessible menu. When discovery finds no shortcut, Flick can use a documented default for a recognized X11 window class.

    /usr/bin/python3 flick.py --side-actions new find --no-windows

| Option | Behavior |
| --- | --- |
| No options | Alt + wheel switches windows |
| `--tabs` | Ctrl + wheel switches tabs when a compatible shortcut is available |
| `--side-tabs` | Side buttons switch tabs |
| `--side-actions new find` | Side buttons run New and Find using menu discovery or a preset |
| `--no-windows` | Leave Alt + wheel to your window manager |
| `--no-discovery` | Use X11 app presets |

| App | Additional X11 presets |
| --- | --- |
| Firefox and Chrome/Chromium | New tab, close tab, back, forward and find. [Firefox shortcuts](https://support.mozilla.org/en-US/kb/keyboard-shortcuts-perform-firefox-tasks-quickly) · [Chrome shortcuts](https://support.google.com/chrome/answer/157179?hl=en) |
| Visual Studio Code | New file, close editor and find. [Visual Studio Code Linux shortcuts](https://code.visualstudio.com/shortcuts/keyboard-shortcuts-linux.pdf) |
| LibreOffice Writer, Calc and Impress | New document and find. [LibreOffice keyboard shortcuts](https://help.libreoffice.org/latest/en-GB/text/shared/04/01010000.html?DbPAR=&System=UNIX) |
| PyCharm and Rider | Previous and next editor tab with the side buttons. [PyCharm keymap](https://www.jetbrains.com/help/pycharm/keymap-reference.html) · [Rider editor tabs](https://www.jetbrains.com/help/rider/Managing_Editor_Tabs.html) |

Presets depend on each app's default keymap and the exact X11 window class. If a custom keymap differs and the app does not expose it, use its keyboard shortcut directly. LibreOffice presets do not include tab switching. PyCharm and Rider's Alt-based tab presets work with the side buttons because Ctrl remains held during Ctrl + wheel.

Press Ctrl+C to release all bindings. If another application owns a requested binding, Flick exits. Left, middle and right clicks remain unbound. The X11 helper targets the active window, which may differ from the window under your pointer. It uses the X11 session's existing Alt and Num Lock mapping assumptions.

## Wayland and desktop shortcuts

Bind one of the following commands through your desktop settings or compositor configuration. Use an absolute path to the extracted folder. These commands also work on X11.

    /usr/bin/python3 /path/to/flick.py --action next-tab
    /usr/bin/python3 /path/to/flick.py --action new
    /usr/bin/python3 /path/to/flick.py --action find

The focused app must expose a matching enabled menu item through AT-SPI. Flick invokes that menu action directly, including on apps that expose an action without a key combination. Supported commands are `new`, `close-tab`, `back`, `forward`, `find`, `previous-tab` and `next-tab`. Named accessibility commands can work across toolkits, while applications that hide menus or use unrecognized labels may require a desktop-specific binding. App matching currently uses English command names.

The compositor owns the input binding. Some desktops expose keyboard shortcuts only. Choose a mouse binding only if the compositor supports it. The X11 listener refuses Wayland and XWayland sessions. Flick does not capture arbitrary global mouse gestures on Wayland.

## Verification

Run `python3 -B test_routing.py` for offline routing and accessibility adapter checks. On a native desktop, first test exposed commands in a browser and editor with multiple tabs. Test a custom accelerator in an app without a preset, a tab action with focus switching, unchanged input in an unsupported app and release of all bindings on quit.

Reference APIs for [menu action accelerators](https://docs.gtk.org/atspi2/method.Action.get_key_binding.html), [action invocation](https://docs.gtk.org/atspi2/method.Action.do_action.html) and [desktop shortcut sessions](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.GlobalShortcuts.html).

For the supported AI apps, see the [platform gesture reference](https://github.com/justfsl50/flick/blob/main/docs/ai-apps.md).
