"""Run only under a dedicated disposable Xvfb instance in CI."""
import os
import subprocess
import sys
import time

if os.environ.get("FLICK_TEST_DISPLAY") != "isolated-xvfb" or not os.environ.get("CI"):
    sys.exit("Use a dedicated Xvfb test display in CI.")

from Xlib import X, XK, Xatom, display
from Xlib.ext import xtest

d = display.Display()
root = d.screen().root
window = root.create_window(0, 0, 320, 240, 0, X.CopyFromParent,
                            event_mask=X.KeyPressMask | X.KeyReleaseMask | X.ButtonPressMask)
window.map()
window.set_input_focus(X.RevertToParent, X.CurrentTime)
root.change_property(d.intern_atom("_NET_ACTIVE_WINDOW"), Xatom.WINDOW, 32, [window.id])
window.warp_pointer(80, 80)
d.sync()

def button(app, number, wanted, mods=0):
    window.set_wm_class(app, app)
    d.sync()
    while d.pending_events():
        d.next_event()
    xtest.fake_input(d, X.ButtonPress, number)
    xtest.fake_input(d, X.ButtonRelease, number)
    d.flush()
    until = time.monotonic() + 3
    seen = []
    while time.monotonic() < until:
        while d.pending_events():
            event = d.next_event()
            if event.type not in (X.ButtonPress, X.KeyPress, X.ButtonRelease, X.KeyRelease):
                seen.append((event.type, None, None))
                continue
            seen.append((event.type, event.detail, event.state))
            if wanted == "native":
                if event.type == X.ButtonPress and event.detail == number:
                    return
            elif event.type == X.KeyPress and event.detail == d.keysym_to_keycode(wanted):
                if event.state & (X.ControlMask | X.ShiftMask) == mods:
                    return
        time.sleep(.01)
    raise AssertionError((app, number, wanted, seen))

proc = subprocess.Popen([sys.executable, "-u", "ports/linux/flick.py", "--side-tabs", "--no-windows"],
                        stdout=subprocess.PIPE, text=True)
try:
    for line in proc.stdout:
        if "Ctrl+C" in line:
            break
    else:
        raise RuntimeError("X11 helper failed to start")
    button("firefox", 9, XK.XK_Tab, X.ControlMask)
    button("firefox", 8, XK.XK_Tab, X.ControlMask | X.ShiftMask)
    button("Code", 9, XK.XK_Next, X.ControlMask)
    button("unknown", 8, "native")
    button("firefox", 3, "native")
    if root.query_pointer().mask & (X.ControlMask | X.ShiftMask):
        raise AssertionError("Stuck modifier")
    print("X11 input checks passed")
finally:
    proc.terminate()
    proc.wait(timeout=5)
    d.close()
