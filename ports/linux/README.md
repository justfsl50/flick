# Flick for X11

This experimental helper runs in a terminal on a native X11 desktop with XTEST. It needs Python 3 and python-xlib. On Debian or Ubuntu the distro package is python3-xlib. Run as your regular user. Wayland and XWayland sessions are unsupported.

## Try it

For mouse-only tab navigation, run the following from this folder.

    python3 flick.py --side-tabs --no-windows

Press the back thumb button (8) to move to the previous tab or the forward button (9) to move to the next. In recognized apps this replaces the two thumb buttons' usual actions. Apps without a recognized active window keep the original click. Left, middle and right clicks remain unbound.

| Command | Behavior |
| --- | --- |
| python3 flick.py | Alt + wheel switches windows |
| python3 flick.py --tabs | Also use Ctrl + wheel for tabs in recognized apps, replacing zoom there |
| python3 flick.py --side-tabs | Alt + wheel plus mouse-only tab switching |
| python3 flick.py --side-tabs --no-windows | Only use the two thumb buttons, useful when Alt + wheel is already assigned |

Press Ctrl+C to quit and release the bindings. If another application owns one of the requested bindings, Flick exits.

## Limits and checks

Tab actions target the active window, even when the pointer is over another app. Flick reads the window class, without reading page content. Firefox, Chromium, Brave and Thunar use Ctrl + Tab or Ctrl + Shift + Tab. Code, Cursor, GNOME Terminal and Nautilus use Ctrl + Page Up or Page Down. Custom keymaps may differ. This helper assumes Alt on Mod1 and Num Lock on Mod2. The Windows compass, Pocket, right-drag gestures and settings remain Windows-only in this package.

Run python3 -B test_routing.py for offline tests. Before daily use on X11, verify both directions in a browser and editor with multiple tabs. Check native side buttons in an unsupported app, normal right-click, window switching and release of all bindings on quit.
