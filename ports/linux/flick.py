"""Flick for native X11. Register only the requested button combinations."""
import argparse
from concurrent.futures import ThreadPoolExecutor
from select import select
from time import monotonic
import os
import sys

from app_commands import INTENTS, invoke_intent, protected, shortcuts_for_pid

# Match exact WM_CLASS names for the foreground window.
PAGE_TABS = {"code", "code-insiders", "cursor", "windsurf", "codium",
             "gnome-terminal", "gnome-terminal-server", "org.gnome.nautilus", "nautilus"}
BROWSER_CLASSES = {"google-chrome", "chromium", "firefox", "firefox-esr"}
CTRL_TABS = BROWSER_CLASSES | {"brave-browser", "vivaldi-stable", "microsoft-edge", "thunar"}
ACTION_PRESETS = (
    ({"antigravity"}, {
        "new": ("ctrl", "n"), "find": ("ctrl", "k"),
        "previous-tab": ("alt", "up"), "next-tab": ("alt", "down"),
    }),
    ({"cursor", "kiro", "windsurf", "antigravity-ide"}, {
        "new": ("ctrl", "n"), "find": ("ctrl", "p"),
    }),
    (BROWSER_CLASSES, {
        "new": ("ctrl", "t"), "close-tab": ("ctrl", "w"), "find": ("ctrl", "f"),
        "back": ("alt", "left"), "forward": ("alt", "right"),
    }),
    ({"code", "code-insiders"}, {
        "new": ("ctrl", "n"), "close-tab": ("ctrl", "w"), "find": ("ctrl", "f"),
    }),
    ({"jetbrains-pycharm", "jetbrains-pycharm-ce", "jetbrains-rider"}, {
        "previous-tab": ("alt", "left"), "next-tab": ("alt", "right"),
    }),
    ({"libreoffice-writer", "libreoffice-calc", "libreoffice-impress"},
     {"new": ("ctrl", "n"), "find": ("ctrl", "f")}),
)


def tab_key(classes, reverse):
    names = {str(x).lower() for x in classes or ()}
    if names & PAGE_TABS:
        return "Page_Up" if reverse else "Page_Down"
    if names & CTRL_TABS:
        return "ISO_Left_Tab" if reverse else "Tab"
    return None


def preset_keys(intent, classes):
    names = {str(name).lower() for name in classes or ()}
    for app_names, shortcuts in ACTION_PRESETS:
        if names & app_names:
            shortcut = shortcuts.get(intent)
            if shortcut:
                return shortcut
    if intent in ("previous-tab", "next-tab"):
        action = tab_key(names, intent == "previous-tab")
        if action == "ISO_Left_Tab":
            return ("ctrl", "shift", "tab")
        if action:
            return ("ctrl", action.lower())
    return ()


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


def route(button, mods, classes, x, discovered=None,
          side_actions=("previous-tab", "next-tab")):
    """Return only keys Flick needs to press. An empty tuple replays the click."""
    if button in (4, 5) and mods == x.Mod1Mask:
        return ("shift", "tab") if button == 4 else ("tab",)
    side = button in (8, 9) and mods == 0
    if not side and not (button in (4, 5) and mods == x.ControlMask):
        return ()
    if protected(classes or ()):
        return ()
    reverse = button in (4, 8)
    intent = side_actions[0 if reverse else 1] if side else ("previous-tab" if reverse else "next-tab")
    keys = (discovered or {}).get(intent) or preset_keys(intent, classes)
    # The physical Ctrl key remains down during Ctrl + wheel.
    if not side and "ctrl" not in keys:
        return ()
    return keys if side else tuple(key for key in keys if key != "ctrl")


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


class ForegroundShortcuts:
    """Keep AT-SPI work outside the X11 pointer grab."""

    def __init__(self):
        self.executor = ThreadPoolExecutor(max_workers=1)
        self.query = None
        self.focus = None
        self.requested = None
        self.entries = {}
        self.refresh_at = 0.0

    def refresh(self, focus, pid):
        now = monotonic()
        identity = (focus, pid)
        if self.focus != identity:
            self.focus = identity
            self.entries = {}
            self.refresh_at = 0.0
        if self.query is not None and self.query.done():
            if self.requested == identity:
                self.entries = self.query.result()
                self.refresh_at = now + 5.0
            self.query = None
        if self.query is None and focus and pid and now >= self.refresh_at:
            self.requested = identity
            self.query = self.executor.submit(shortcuts_for_pid, pid)

    def for_window(self, window):
        if self.focus is None or self.focus[0] != window:
            return {}
        return self.entries

    def close(self):
        self.executor.shutdown(wait=False)


def main():
    parser = argparse.ArgumentParser(description="Flick mouse wheel gestures for X11")
    parser.add_argument("--tabs", action="store_true", help="Adapt Ctrl+wheel in supported apps only")
    parser.add_argument("--side-tabs", action="store_true", help="Side buttons 8 and 9 switch tabs in supported apps")
    parser.add_argument("--no-windows", action="store_true", help="Leave Alt+wheel to your window manager")
    parser.add_argument("--side-actions", choices=INTENTS, nargs=2,
                        metavar=("BACK_BUTTON", "FORWARD_BUTTON"),
                        help="Bind two app commands to side buttons")
    parser.add_argument("--no-discovery", action="store_true",
                        help="Use preset app bindings only")
    parser.add_argument("--action", choices=INTENTS,
                        help="Invoke an exposed command from a desktop shortcut, on X11 or Wayland")
    args = parser.parse_args()
    if args.action:
        if not invoke_intent(args.action):
            sys.exit("The active application did not expose that command in its accessible menu.")
        return
    if args.side_actions:
        args.side_tabs = True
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
    discovery = None
    try:
        if not d.has_extension("XTEST"):
            sys.exit("This X server does not provide XTEST.")
        root = d.screen().root
        codes = {name: d.keysym_to_keycode(sym) for name, sym in {
            "ctrl": XK.XK_Control_L, "shift": XK.XK_Shift_L, "tab": XK.XK_Tab,
            "page_up": XK.XK_Prior, "page_down": XK.XK_Next}.items()}
        for name in ("left", "right", "up", "down", *(chr(i) for i in range(97, 123)),
                     *map(str, range(10)), *("f" + str(i) for i in range(1, 13))):
            codes[name] = d.keysym_to_keycode(XK.string_to_keysym(name if len(name) == 1 else name.title()))
        codes["alt"] = d.keysym_to_keycode(XK.XK_Alt_L)
        active = d.intern_atom("_NET_ACTIVE_WINDOW")
        pid_atom = d.intern_atom("_NET_WM_PID")
        from Xlib import Xatom

        def window_pid(window):
            if window is None:
                return None
            try:
                prop = d.create_resource_object("window", window).get_full_property(pid_atom, Xatom.CARDINAL)
                if prop is not None and len(prop.value) == 1 and prop.value[0]:
                    return int(prop.value[0])
            except error.XError:
                pass
            return None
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
        if not args.no_discovery and (args.side_tabs or args.tabs):
            discovery = ForegroundShortcuts()
        next_refresh = 0.0
        if not args.no_windows:
            print("Alt + wheel switches windows.")
        if args.tabs:
            print("Ctrl + wheel switches tabs in supported apps.")
        if args.side_tabs:
            print("Side buttons: "+", ".join(args.side_actions or ("previous-tab", "next-tab"))+".")
        print("Press Ctrl+C to quit.")
        while True:
            if discovery is not None and not d.pending_events():
                now = monotonic()
                if now >= next_refresh:
                    window = focused()
                    discovery.refresh(window, window_pid(window))
                    next_refresh = now + 0.2
                if not d.pending_events() and not select([d.fileno()], [], [], 0.15)[0]:
                    continue
            event = d.next_event()
            if event.type != X.ButtonPress:
                continue
            mods = event.state & ~(X.LockMask | X.Mod2Mask)
            classes = None
            learned = None
            if mods != X.Mod1Mask:
                window = focused()
                if window:
                    try:
                        target = d.create_resource_object("window", window)
                        classes = target.get_wm_class()
                        if target.get_wm_transient_for() or focused() != window:
                            classes = None
                        elif discovery is not None:
                            learned = discovery.for_window(window)
                    except error.XError:
                        classes = None
            keys = route(event.detail, mods, classes, X, learned,
                         args.side_actions or ("previous-tab", "next-tab"))
            dispatch(d, event, X, xtest, codes, keys)
    except KeyboardInterrupt:
        pass
    finally:
        if discovery is not None:
            discovery.close()
        d.close()

if __name__ == "__main__":
    main()
