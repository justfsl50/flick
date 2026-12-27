# Flick 1.10.0 Windows acceptance checks

These checks require a real desktop. The automated suite uses simulated app identities and test windows.

Use a disposable document and two test windows. Save any Pocket items before closing Flick.

| Check | Expected behavior |
| --- | --- |
| Click **Launch** after MSI install, then re-open from Start Menu | First launch brings **Quick setup** to the front; subsequent launches bring **Settings** to the front |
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
| Tray → **Disable Flick in \<App\>** | Normal right-click returns in that app; tray shows **Re-enable Flick in \<App\>** |
| Tray → **Pause for → 15 minutes** (and test sleep/wake) | Tray icon dims with amber bars and tooltip shows remaining time; resumes accurately after expiry |
| **About & Utilities → QuickAssign global shortcut** | Change, conflict warning, disable, and restore default (`Ctrl+Alt+F`) all work; **Hold right-click + E** still works |
| **Preferences → Appearance** (`System` / `Dark` / `Light`) | UI, dialogs, and radial compass switch cleanly between Dark and Light; `System` follows Windows `AppsUseLightTheme` changes live and persists across restart |
| Settings keyboard navigation | `Ctrl+K` or `/` opens app picker, `Ctrl+1`–`4` switches pages, `Up`/`Down` moves rows, `Enter`/`Space` edits, `Esc` cancels edit, `Delete`/`Backspace` clears, and `Ctrl+S` saves and closes |
| Import invalid XML / cancel reset / confirm reset | Invalid XML is rejected cleanly; confirmed reset backs up `settings.xml` into `%LOCALAPPDATA%\Flick\settings.backup-*.xml` first |
| Upgrade from `v1.9.2` with custom mappings | Existing mappings, scroll order, and preferences are preserved |
| Multi-monitor, mixed DPI (125%–200%), elevated app, RDP, mouse unplug | No off-screen UI, no stuck right-button state, and normal mouse behavior preserved |
| Drop a fifth clip into a full Pocket | The four existing clips stay intact |

Record the OS, app, gesture and expected and actual results. Keep clipboard content and private screenshots out of bug reports.

## Platform checks

Run `python verify_downloads.py` from the checkout. CI checks Windows packaging (plus mandatory Microsoft Defender scan), compiles the Mac helper with its offline self-test, and exercises the Linux helper against disposable X11 windows under Xvfb. Trigger the `workflow_dispatch` workflow with `soak_minutes=30` for a 30-minute Windows resource stability soak test. An offline pass cannot verify physical input, permissions or desktop integration. Follow the native steps in each platform README before treating the helpers as desktop releases.
