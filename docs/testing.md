# Flick 1.9 Windows acceptance checks

These checks require a real desktop. The automated suite uses simulated app identities and test windows.

Use a disposable document and two test windows. Save any Pocket items before closing Flick.

| Check | Expected behavior |
| --- | --- |
| Right-click in a browser, Explorer and on the taskbar | Exactly one native menu appears |
| Drag up quickly with right held in a browser | One new tab opens without a compass flash |
| Pause for 300 ms with right held | The compass appears |
| Drag down, return to the start and release | The test tab stays open |
| Hold right and scroll, then release | Windows change, the tab stays the same |
| Hold right, tap left once and scroll | Only tabs change in supported apps |
| Switch focus during a drag | No shortcut reaches the next window |
| Use the desktop and taskbar with a browser behind them | Windows actions never close a browser tab |
| Drag Down in Word or Excel with default settings | No save or close action |
| Switch between the desktop, Settings and a browser | Left and Right never change volume |
| Hold right, tap left three times in a browser with two tabs | One tab closes. Use Undo to reopen it |
| Reset a custom app and return to it | Menu discovery resumes |
| Drop a fifth clip into a full Pocket | The four existing clips stay intact |

Record the OS, app, gesture and expected and actual results. Keep clipboard content and private screenshots out of bug reports.

## Platform checks

Run python verify_downloads.py from the checkout. CI checks Windows packaging, compiles the Mac helper with its offline self-test, and exercises the Linux helper against disposable X11 windows under Xvfb. An offline pass cannot verify physical input, permissions or desktop integration. Follow the native steps in each platform README before treating the helpers as desktop releases.
