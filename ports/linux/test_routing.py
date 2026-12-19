import unittest
from enum import Enum
from time import monotonic
from types import SimpleNamespace
from unittest.mock import Mock
from flick import tab_key, check_session, bindings, dispatch, route
from app_commands import accelerator, discover, intent_for, invoke_intent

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

    def test_agent_app(self):
        self.assertEqual(route(8, 0, ("Antigravity",), X), ("alt", "up"))
        self.assertEqual(route(9, 0, ("Antigravity",), X), ("alt", "down"))
        self.assertEqual(route(4, 4, ("Antigravity",), X), ())
        self.assertEqual(route(8, 0, ("Kiro",), X, side_actions=("find", "new")), ("ctrl", "p"))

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

    def test_app_command_presets(self):
        for classes, actions, expected in (
            (("Navigator", "Firefox"), ("back", "forward"), (("alt", "left"), ("alt", "right"))),
            (("Google-chrome",), ("new", "close-tab"), (("ctrl", "t"), ("ctrl", "w"))),
            (("Code",), ("new", "close-tab"), (("ctrl", "n"), ("ctrl", "w"))),
            (("libreoffice", "libreoffice-writer"), ("new", "find"), (("ctrl", "n"), ("ctrl", "f"))),
            (("jetbrains-pycharm",), ("previous-tab", "next-tab"), (("alt", "left"), ("alt", "right"))),
        ):
            with self.subTest(app=classes):
                self.assertEqual(tuple(route(button, 0, classes, X, side_actions=actions)
                                       for button in (8, 9)), expected)
        self.assertEqual(route(5, X.ControlMask, ("jetbrains-pycharm",), X), ())
        self.assertEqual(route(9, 0, ("libreoffice-writer",), X), ())
        self.assertEqual(route(8, 0, ("firefox-preview",), X, side_actions=("new", "find")), ())
        self.assertEqual(route(8, 0, ("Firefox", "Bitwarden"), X, side_actions=("new", "find")), ())
        self.assertEqual(route(8, 0, ("Code",), X, {"new": ("ctrl", "shift", "n")},
                               ("new", "find")), ("ctrl", "shift", "n"))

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

class Discovery(unittest.TestCase):
    def test_accelerators(self):
        self.assertEqual(accelerator("x;<Alt>f:x;<Control>Page Down"), ("ctrl", "page_down"))
        self.assertEqual(accelerator(";;Ctrl+Shift+Tab"), ("ctrl", "shift", "tab"))
        self.assertEqual(accelerator(";;Ctrl+Alt+Right"), ("ctrl", "alt", "right"))
        for unsupported in ("f", "f;<Alt>f", "f;;f", "f;;Shift+F", ";;Ctrl+Ctrl+Tab",
                            ";;Super+F4", ";;Ctrl+K Ctrl+N", ";;Ctrl+?"):
            self.assertEqual(accelerator(unsupported), ())
        self.assertEqual(intent_for("_Find…"), "find")
        self.assertEqual(intent_for("Close Active &Editor"), "close-tab")
        self.assertEqual(intent_for("Next Editor Tab"), "next-tab")
        self.assertIsNone(intent_for("Find and replace"))
        self.assertIsNone(intent_for("Close window"))

    def test_learned_shortcut_precedence_and_native_replay(self):
        learned = {"next-tab": ("ctrl", "alt", "right"), "new": ("ctrl", "shift", "n")}
        self.assertEqual(route(9, 0, ("unknown",), X, learned), ("ctrl", "alt", "right"))
        self.assertEqual(route(5, X.ControlMask, ("unknown",), X, learned), ("alt", "right"))
        self.assertEqual(route(9, 0, ("Firefox",), X, learned), ("ctrl", "alt", "right"))
        self.assertEqual(route(9, 0, ("unknown",), X, learned, ("find", "new")), ("ctrl", "shift", "n"))
        self.assertEqual(route(8, 0, ("unknown",), X, learned, ("find", "new")), ())
        self.assertEqual(route(9, 0, ("KeePassXC",), X, learned), ())
        self.assertEqual(route(5, X.ControlMask, ("unknown",), X, {"next-tab": ("alt", "right")}), ())

    def test_selects_active_menu_and_keeps_focus_guard(self):
        R = Enum("Role", "FRAME WINDOW MENU_BAR MENU POPUP_MENU MENU_ITEM CHECK_MENU_ITEM RADIO_MENU_ITEM PANEL FILLER ROOT_PANE LAYERED_PANE GLASS_PANE TOOL_BAR DOCUMENT")
        S = Enum("StateType", "ACTIVE ENABLED SENSITIVE DEFUNCT")

        def accessible(role, name="", states=(), children=(), pid=5):
            item = Mock()
            item.get_role.return_value = role
            item.get_name.return_value = name
            item.get_process_id.return_value = pid
            item.get_state_set.return_value.contains.side_effect = lambda state: state in states
            item.get_child_count.return_value = len(children)
            item.get_child_at_index.side_effect = lambda i: children[i]
            return item

        def menu_item(name, binding, enabled=True):
            states = (S.ENABLED, S.SENSITIVE) if enabled else ()
            item = accessible(R.MENU_ITEM, name, states)
            action = item.get_action_iface.return_value
            action.get_n_actions.return_value = 1
            action.get_action_name.return_value = "click"
            action.get_key_binding.return_value = binding
            action.do_action.return_value = True
            return item

        find = menu_item("_Find...", ";;Ctrl+F")
        prev = menu_item("Previous tab", ";;Ctrl+Page Up", enabled=False)
        decoy = menu_item("Next tab", ";;Ctrl+Page Down")
        file_menu = accessible(R.MENU, children=[find, prev])
        menubar = accessible(R.MENU_BAR, children=[file_menu])
        doc = accessible(R.DOCUMENT, children=[decoy])
        window = accessible(R.FRAME, states=[S.ACTIVE], children=[doc, menubar])
        app = accessible(R.PANEL, "Editor", children=[window])
        desktop = accessible(R.PANEL, children=[app])
        atspi = SimpleNamespace(StateType=S, Role=R, get_desktop=lambda i: desktop)
        focus, actions = discover(atspi, monotonic()+1.0, 5)
        self.assertIs(focus, window)
        self.assertEqual(set(actions), {"find"})
        self.assertEqual(actions["find"][3], ("ctrl", "f"))
        doc.get_child_count.assert_not_called()
        decoy.get_name.assert_not_called()
        self.assertEqual(discover(atspi, monotonic()+1.0, 8), (None, {}))
        self.assertTrue(invoke_intent("find", lambda: atspi))
        find.get_action_iface.return_value.do_action.assert_called_once_with(0)
        find.get_action_iface.return_value.do_action.reset_mock()
        window.get_state_set.return_value.contains.side_effect = [True, False]
        self.assertFalse(invoke_intent("find", lambda: atspi))
        find.get_action_iface.return_value.do_action.assert_not_called()
        window.get_state_set.return_value.contains.side_effect = lambda state: state == S.ACTIVE
        duplicate = menu_item("Find", ";;Ctrl+P")
        file_menu.get_child_count.return_value = 2
        file_menu.get_child_at_index.side_effect = lambda i: [find, duplicate][i]
        self.assertEqual(discover(atspi, monotonic()+1.0, 5)[1], {})
        app.get_name.return_value = "KeePassXC"
        self.assertEqual(discover(atspi, monotonic()+1.0, 5), (None, {}))


if __name__ == "__main__":
    unittest.main()
