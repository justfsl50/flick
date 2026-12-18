import unittest
from types import SimpleNamespace
from unittest.mock import Mock
from flick import tab_key, check_session, bindings, dispatch, route

X = SimpleNamespace(Mod1Mask=8, ControlMask=4, ReplayPointer=2, AsyncPointer=0,
                    KeyPress=2, KeyRelease=3)

class Routing(unittest.TestCase):
    def test_actions(self):
        for app in ("firefox", "Brave-browser", "Thunar"):
            self.assertEqual(tab_key((app,), False), "Tab")
            self.assertEqual(tab_key((app,), True), "ISO_Left_Tab")
        for app in ("Code", "Cursor", "Gnome-terminal-server", "Nautilus"):
            self.assertEqual(tab_key((app,), True), "Page_Up")
            self.assertEqual(tab_key((app,), False), "Page_Down")
        for app in (None, (), ("unknown",), ("keepassxc",)):
            self.assertIsNone(tab_key(app, True))

    def test_native_session(self):
        check_session({"DISPLAY": ":0"})
        for env in ({}, {"DISPLAY": ":1", "WAYLAND_DISPLAY": "wayland-0"},
                    {"DISPLAY": ":1", "XDG_SESSION_TYPE": "Wayland"},
                    {"DISPLAY": ":1", "WAYLAND_SOCKET": "5"}):
            with self.assertRaises(SystemExit):
                check_session(env)

    def test_bindings(self):
        args = SimpleNamespace(tabs=False, no_windows=False, side_tabs=False)
        self.assertEqual(list(bindings(args, X)), [((4, 5), 8)])
        args.side_tabs = args.no_windows = True
        self.assertEqual(list(bindings(args, X)), [((8, 9), 0)])
        for button in (1, 2, 3, 4, 5):
            self.assertEqual(route(button, 0, ("Firefox",), X), ())

    def test_mouse_only(self):
        self.assertEqual(route(8, 0, ("Firefox",), X), ("ctrl", "shift", "tab"))
        self.assertEqual(route(9, 0, ("Cursor",), X), ("ctrl", "page_down"))
        self.assertEqual(route(9, 0, ("unknown",), X), ())
        self.assertEqual(route(8, X.ControlMask, ("Firefox",), X), ())
        self.assertEqual(route(4, X.ControlMask, ("Cursor",), X), ("page_up",))
        self.assertEqual(route(4, X.Mod1Mask, None, X), ("shift", "tab"))

    def test_native_replay(self):
        for keys in ((), ("ctrl", "page_up")):
            d, fake = Mock(), Mock()
            dispatch(d, SimpleNamespace(time=5), X, fake, {"ctrl": 37}, keys)
            d.allow_events.assert_called_once_with(X.ReplayPointer, 5)
            fake.fake_input.assert_not_called()
            d.flush.assert_called_once()

    def test_cleanup_on_interrupt(self):
        d, fake = Mock(), Mock()
        fake.fake_input.side_effect = [None, KeyboardInterrupt(), None, None]
        with self.assertRaises(KeyboardInterrupt):
            dispatch(d, SimpleNamespace(time=5), X, fake, {"ctrl": 37, "tab": 23}, ("ctrl", "tab"))
        self.assertEqual([call[0][1:] for call in fake.fake_input.call_args_list],
                         [(2, 37), (2, 23), (3, 23), (3, 37)])
        d.flush.assert_called_once()

if __name__ == "__main__":
    unittest.main()
