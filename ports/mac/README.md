# Flick for macOS

Experimental command-line build. Requires a Mac with the Swift toolchain. Run these from the repository root.

```sh
swiftc ports/mac/Flick.swift -o FlickMac
./FlickMac --self-test
./FlickMac --mouse
```

The self-test exercises gesture decisions without requesting input access. The live helper needs Accessibility permission. Quit with Ctrl+C. The release is unsigned and still needs native validation.

- Command + wheel switches applications.
- Add `--tabs` for Control + wheel to cycle tabs in recognized apps. This can override accessibility zoom.
- Add `--mouse` to try right-button gestures in Safari, Brave, Chrome, Edge, Firefox, Finder, Terminal, VS Code, Cursor and VSCodium. Right + wheel sends Control + Tab or Control + Shift + Tab.
- Drag up to create a tab or editor file. Down sends Command + W except in Terminal. This can close a window or document. Left and right navigate in browsers and Finder on a US keyboard.
- Return a drag to its start before releasing to cancel. A focus change to another process cancels a pending gesture. Wheel actions occur immediately.

The mouse mode delays a normal right press until release. It replaces native right-drag behavior in supported windows. Omit `--mouse` to preserve native drags. Shortcut behavior depends on the application and keyboard layout. The helper has no compass, preferences window or Pocket.

Before distributing, test in a disposable browser window with two tabs. Check right-click opens one menu, short movement leaves it intact, dragging back to the origin cancels, and scrolling then releasing never closes the tab. Check an unrecognized app retains its menu and right drag. Test switching to another app mid-drag and confirm no action occurs there.
