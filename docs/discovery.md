# Flick 1.10.0 | One movement, many apps

A movement expresses an intent. The focused window supplies the command. For example, dragging up can create a tab or a document. A universal input convention is possible. Complete shortcut discovery depends on what each app publishes.

## What the operating systems expose

| Platform | Evidence | Decision in this preview |
| --- | --- | --- |
| Windows | [GetMenu](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getmenu) returns a traditional window menu. [UI Automation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.automation.automationelement.automationelementinformation.acceleratorkey) exposes accelerator metadata on participating controls. | Read enabled native menu entries and accessible menus or toolbar buttons. Match recognized command names and allowed key combinations. |
| macOS | [AXMenuBar](https://developer.apple.com/documentation/applicationservices/kaxmenubarattribute) exposes an app menu. [AXUIElementPerformAction](https://developer.apple.com/documentation/applicationservices/1462091-axuielementperformaction) can execute an action. | Prefer pressing the matching enabled menu item. A customized keyboard shortcut can still work because the menu action is the target. |
| Linux | [AT-SPI key bindings](https://docs.gtk.org/atspi2/method.Action.get_key_binding.html) distinguish a mnemonic, menu traversal sequence and accelerator. [Action invocation](https://docs.gtk.org/atspi2/method.Action.do_action.html) can run a command. | Use the accelerator on X11. Expose a command-line action for desktop shortcuts on X11 and Wayland. |
| Wayland | [Global Shortcuts portal](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.GlobalShortcuts.html) offers negotiated shortcuts. The desktop controls bindings. | Configure actions in the compositor. This release has no portal client or global Wayland mouse listener. |

## What happens on Windows

1. Check the foreground window, exclusions, disabled profiles and shell. An existing profile wins, including user changes and the browser family. A site inside a browser uses browser gestures.
2. For an unfamiliar app, walk up to 256 classic menu entries. A single [background worker](https://learn.microsoft.com/en-us/windows/win32/winauto/uiauto-threading) also checks up to 180 accessibility elements, with a 450 ms traversal budget. An individual provider call can run longer. The worker keeps only the latest queued request.
3. Pair a recognized English label with an allowed shortcut. For example, New File with Ctrl+Shift+K is accepted. Delete with Ctrl+S, generic Close Window and Alt+F4 are rejected. The first valid match for a direction wins. Some apps expose commands only after opening a menu. Flick does not open menus to force discovery.
4. Leave missing directions off. Window switching has its own wheel gesture. Missing New or Close stays off. Existing presets can have different behavior, including closing the last tab or window.
5. Discard late discovery results when focus changes. A user edit saves the displayed mapping as a fixed app profile. Discovery itself runs locally and does not save a menu dump, record typed text or send screenshots.

## Where the model breaks

Custom canvases, non-English menus, elevated apps, remote desktops and games may hide commands or reject input. A shortcut can change meaning inside the same window. Explicit menu labels reduce mistakes but cannot guarantee safety. Confirm the compass before trying Close on disposable tabs. The Windows preview skips some full-screen windows and dialogs.

## Validation

Windows passed native nested-menu and disabled-command checks, an offscreen UI Automation menu fixture, gesture checks, profile isolation, rendering and installer payload verification. Linux passed nine offline tests including custom bindings, ambiguous commands and focus changes. Native macOS compilation and native Linux desktop input remain unverified.

Before a stable release, test an editor with a remapped New command, a browser with disposable tabs and a custom-drawn app on each OS. Change focus during a drag, close a menu, open a protected dialog and test normal right-click. Verify no command reaches the newly focused app. On Linux separately test the compositor binding and X11 replay. On macOS test Accessibility denied and granted.
