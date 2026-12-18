"""Flick for native X11. Register only the requested button combinations."""
import argparse
import os
import sys

# Match the active top-level window only. Avoid inferring capabilities from titles.
def tab_key(classes, reverse):
    names = {str(x).lower() for x in classes or ()}
    if names & {"code", "code-insiders", "cursor", "windsurf", "codium", "gnome-terminal", "gnome-terminal-server",
                "org.gnome.nautilus", "nautilus"}:
        return "Page_Up" if reverse else "Page_Down"
    if names & {"brave-browser", "google-chrome", "chromium", "firefox", "firefox-esr",
                "vivaldi-stable", "microsoft-edge", "thunar"}:
        return "ISO_Left_Tab" if reverse else "Tab"
    return None

def check_session(env):
    if env.get("XDG_SESSION_TYPE", "").lower() == "wayland" or env.get("WAYLAND_DISPLAY") or env.get("WAYLAND_SOCKET"):
        sys.exit("Flick needs a native X11 session. Wayland and XWayland are unsupported.")
    if not env.get("DISPLAY"):
        sys.exit("No display. Start Flick inside your X11 desktop.")


def bindings(args, x):
    if not args.no_windows:
        yield (4, 5), x.Mod1Mask
    if args.tabs:
        yield (4, 5), x.ControlMask
    if args.side_tabs:
        yield (8, 9), 0


def route(button, mods, classes, x):
    """Return only keys Flick needs to press. An empty tuple replays the click."""
    if button in (4, 5) and mods == x.Mod1Mask:
        return ("shift", "tab") if button == 4 else ("tab",)
    side = button in (8, 9) and mods == 0
    if not side and not (button in (4, 5) and mods == x.ControlMask):
        return ()
    action = tab_key(classes, button in (4, 8))
    if not action:
        return ()
    prefix = ("ctrl",) if side else ()
    if action == "ISO_Left_Tab":
        return prefix + ("shift", "tab")
    return prefix + (action.lower(),)


def dispatch(d, event, x, xtest, codes, keys):
    if not keys or not all(codes.get(k) for k in keys):
        d.allow_events(x.ReplayPointer, event.time)
        d.flush()
        return
    d.allow_events(x.AsyncPointer, event.time)
    pressed = []
    try:
        for name in keys:
            pressed.append(codes[name])
            xtest.fake_input(d, x.KeyPress, codes[name])
    finally:
        for code in reversed(pressed):
            xtest.fake_input(d, x.KeyRelease, code)
        d.flush()


def main():
    parser = argparse.ArgumentParser(description="Flick mouse wheel gestures for X11")
    parser.add_argument("--tabs", action="store_true", help="Adapt Ctrl+wheel in supported apps only")
    parser.add_argument("--side-tabs", action="store_true", help="Side buttons 8 and 9 switch tabs in supported apps")
    parser.add_argument("--no-windows", action="store_true", help="Leave Alt+wheel to your window manager")
    args = parser.parse_args()
    if args.no_windows and not (args.side_tabs or args.tabs):
        parser.error("Enable --side-tabs or --tabs when using --no-windows")
    check_session(os.environ)
    try:
        from Xlib import X, XK, display, error
        from Xlib.ext import xtest
    except ImportError:
        sys.exit("Install python-xlib in your Python environment to use Flick.")
    try:
        d = display.Display()
    except (error.DisplayError, OSError) as exc:
        sys.exit(f"Cannot connect to the X11 display. {exc}")
    try:
        if not d.has_extension("XTEST"):
            sys.exit("This X server does not provide XTEST.")
        root = d.screen().root
        codes = {name: d.keysym_to_keycode(sym) for name, sym in {
            "ctrl": XK.XK_Control_L, "shift": XK.XK_Shift_L, "tab": XK.XK_Tab,
            "page_up": XK.XK_Prior, "page_down": XK.XK_Next}.items()}
        active = d.intern_atom("_NET_ACTIVE_WINDOW")
        def focused():
            try:
                prop = root.get_full_property(active, X.AnyPropertyType)
                if prop is not None and len(prop.value) and prop.value[0]:
                    return int(prop.value[0])
            except error.XError:
                pass
            return None
        conflicts = []
        def busy(error, request):
            conflicts.append(error)
            return 1
        for buttons, mod in bindings(args, X):
            for lock in (0, X.LockMask, X.Mod2Mask, X.LockMask | X.Mod2Mask):
                for button in buttons:
                    root.grab_button(button, mod | lock, False, X.ButtonPressMask,
                                     X.GrabModeSync, X.GrabModeAsync, X.NONE, X.NONE, onerror=busy)
        d.sync()
        if conflicts:
            sys.exit("A binding is busy. Try --no-windows --side-tabs or disable conflicting bindings.")
        if not args.no_windows:
            print("Alt + wheel switches windows.")
        if args.tabs:
            print("Ctrl + wheel switches tabs in supported apps.")
        if args.side_tabs:
            print("Side buttons switch tabs in supported apps.")
        print("Press Ctrl+C to quit.")
        while True:
            event = d.next_event()
            if event.type != X.ButtonPress:
                continue
            mods = event.state & ~(X.LockMask | X.Mod2Mask)
            classes = None
            if mods != X.Mod1Mask:
                window = focused()
                if window:
                    try:
                        classes = d.create_resource_object("window", window).get_wm_class()
                        if focused() != window:
                            classes = None
                    except error.XError:
                        classes = None
            dispatch(d, event, X, xtest, codes, route(event.detail, mods, classes, X))
    except KeyboardInterrupt:
        pass
    finally:
        d.close()

if __name__ == "__main__":
    main()
