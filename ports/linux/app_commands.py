"""Discover shortcuts exposed by the foreground application's AT-SPI menu."""

from collections import deque
from time import monotonic
import re

INTENTS = {
    "new": ("new", "new file", "new text file", "new document", "new tab", "new window", "new chat"),
    "close-tab": ("close tab", "close current tab", "close editor", "close active editor"),
    "back": ("back", "go back"),
    "forward": ("forward", "go forward"),
    "find": ("find", "find in page", "find in document"),
    "previous-tab": ("previous tab", "previous page tab", "previous editor tab", "select previous tab"),
    "next-tab": ("next tab", "next page tab", "next editor tab", "select next tab"),
}
LABELS = {label: intent for intent, labels in INTENTS.items() for label in labels}
PROTECTED = ("keepass", "bitwarden", "password", "1password", "kwallet", "seahorse",
             "pinentry", "polkit", "authentication", "keyring")
MODIFIERS = {"ctrl": "ctrl", "control": "ctrl", "shift": "shift", "alt": "alt"}
KEYS = {"tab": "tab", "pageup": "page_up", "pagedown": "page_down",
        "left": "left", "right": "right", "up": "up", "down": "down"}
NODE_BUDGET = 180
TIME_BUDGET = 0.8


def protected(names):
    return any(word in str(name).lower() for name in names if name for word in PROTECTED)


def intent_for(label):
    # Menu underscores mark access keys. Some toolkits add an ellipsis.
    plain = label.replace("_", "").replace("&", "").strip().rstrip(".…").strip().lower()
    return LABELS.get(plain)


def accelerator(binding):
    """Read the accelerator, excluding the mnemonic and menu traversal sequence."""
    parts = binding.split(";")
    if len(parts) != 3:
        return ()
    shortcut = parts[-1].strip().lower()
    shortcut = re.sub(r"<([^<>]+)>", r"\1+", shortcut)
    shortcut = shortcut.replace(" ", "")
    *modifiers, key = shortcut.split("+")
    if any(name not in MODIFIERS for name in modifiers):
        return ()
    mods = tuple(MODIFIERS[name] for name in modifiers)
    if len(set(mods)) != len(mods):
        return ()
    key = KEYS.get(key, key)
    if not (key in KEYS.values() or re.fullmatch(r"[a-z0-9]|f(?:[1-9]|1[0-2])", key)):
        return ()
    # Unmodified letters and single-modifier text entry are unsafe to infer.
    if re.fullmatch(r"[a-z0-9]", key) and "ctrl" not in mods and "alt" not in mods:
        return ()
    return mods + (key,)


def load_atspi():
    import gi
    gi.require_version("Atspi", "2.0")
    from gi.repository import Atspi
    Atspi.set_timeout(100, 100)
    Atspi.init()
    return Atspi


def children(node, deadline):
    for index in range(min(max(node.get_child_count(), 0), 48)):
        if monotonic() > deadline:
            return
        child = node.get_child_at_index(index)
        if child is not None:
            yield child


def active_frame(atspi, deadline, pid=None):
    matches = []
    desktop = atspi.get_desktop(0)
    if desktop is None:
        return None
    for application in children(desktop, deadline):
        if monotonic() > deadline:
            return None
        if pid is not None and application.get_process_id() != pid:
            continue
        if protected((application.get_name(),)):
            continue
        for window in children(application, deadline):
            states = window.get_state_set()
            if states is None or not states.contains(atspi.StateType.ACTIVE):
                continue
            # Dialogs are deliberately out of scope, including password prompts.
            if window.get_role() not in (atspi.Role.FRAME, atspi.Role.WINDOW):
                return None
            matches.append(window)
            if len(matches) > 1:
                return None
    return matches[0] if matches and monotonic() <= deadline else None


def discover(atspi, deadline, pid=None):
    window = active_frame(atspi, deadline, pid)
    if window is None:
        return None, {}
    # Other application content is never queried for labels or actions.
    queue = deque((child, 0, False) for child in children(window, deadline))
    containers = (atspi.Role.PANEL, atspi.Role.FILLER, atspi.Role.ROOT_PANE,
                  atspi.Role.LAYERED_PANE, atspi.Role.GLASS_PANE, atspi.Role.TOOL_BAR)
    menu_roles = (atspi.Role.MENU_BAR, atspi.Role.MENU, atspi.Role.POPUP_MENU)
    menu_items = (atspi.Role.MENU_ITEM, atspi.Role.CHECK_MENU_ITEM, atspi.Role.RADIO_MENU_ITEM)
    entries = {}
    duplicates = set()
    remaining = NODE_BUDGET
    while queue:
        if monotonic() > deadline or remaining <= 0:
            # Partial scans cannot establish that matched labels are unique.
            return window, {}
        remaining -= 1
        node, depth, in_menu = queue.popleft()
        role = node.get_role()
        if in_menu and role in menu_items:
            intent = intent_for(node.get_name() or "")
            states = node.get_state_set()
            if intent and states is not None and states.contains(atspi.StateType.ENABLED) and states.contains(atspi.StateType.SENSITIVE):
                action = node.get_action_iface()
                if action is not None:
                    for index in range(min(max(action.get_n_actions(), 0), 4)):
                        if (action.get_action_name(index) or "").lower() not in ("click", "activate", "press"):
                            continue
                        shortcut = accelerator(action.get_key_binding(index) or "")
                        if intent in entries:
                            duplicates.add(intent)
                        else:
                            entries[intent] = (node, action, index, shortcut)
                        break
        is_menu = role in menu_roles or (in_menu and role in menu_items)
        if depth < 5 and (is_menu or (not in_menu and depth < 3 and role in containers)):
            queue.extend((child, depth + 1, is_menu or in_menu) for child in children(node, deadline))
    if monotonic() > deadline:
        return window, {}
    return window, {intent: item for intent, item in entries.items() if intent not in duplicates}


def shortcuts_for_pid(pid, load=load_atspi):
    """Run outside the grabbed mouse event. Return no matches on accessibility failure."""
    if not pid:
        return {}
    try:
        atspi = load()
        _, items = discover(atspi, monotonic() + TIME_BUDGET, pid)
        return {intent: fields[3] for intent, fields in items.items() if fields[3]}
    except Exception:
        # GLib.Error is only importable on hosts where PyGObject is installed.
        return {}


def invoke_intent(intent, load=load_atspi):
    """Entry point for a compositor-owned shortcut on X11 or Wayland."""
    try:
        atspi = load()
    except (ImportError, ValueError) as exc:
        raise SystemExit("Install PyGObject and its AT-SPI introspection package.") from exc
    try:
        deadline = monotonic() + TIME_BUDGET
        window, items = discover(atspi, deadline)
        item = items.get(intent)
        if item and monotonic() < deadline and active_frame(atspi, deadline) == window:
            node, action, index, _ = item
            states = node.get_state_set()
            frame = window.get_state_set()
            if (states.contains(atspi.StateType.ENABLED) and states.contains(atspi.StateType.SENSITIVE)
                    and frame.contains(atspi.StateType.ACTIVE)
                    and not frame.contains(atspi.StateType.DEFUNCT)):
                return bool(action.do_action(index))
    except Exception:
        return False
    return False
