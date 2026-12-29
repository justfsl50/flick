# Flick Gesture Control

Flick turns right-button mouse gestures into shortcuts for the app in focus. Use the same upward drag to open a browser tab, create a file in an editor, or start a chat in a supported desktop app. Flick needs no account.

<a href="https://apps.microsoft.com/detail/9N0KDKG5RKD3">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://get.microsoft.com/images/en-us%20light.svg" />
    <img src="https://get.microsoft.com/images/en-us%20dark.svg" alt="Get it from Microsoft" width="200" />
  </picture>
</a>

## Download Flick

| Platform | Download | What you get |
| --- | --- | --- |
| Windows 10 and 11 x64 *(recommended)* | **[Microsoft Store](https://apps.microsoft.com/detail/9N0KDKG5RKD3)** | Windows 1.10.0, Microsoft-signed with automatic updates |
| Windows 10 and 11 x64 *(standalone)* | [Installer (MSI)](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.10.0-x64.msi) or [portable ZIP](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.10.0-Windows.zip) · [Store MSIX](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.10.0-x64.msix) | Windows 1.10.0, unsigned standalone builds (MSIX is the Partner Center archive) |
| macOS | [Swift source ZIP](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.10.0-macOS.zip) | Experimental command-line helper. [Build and run](ports/mac/README.md) |
| Linux X11 | [Python source ZIP](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.10.0-Linux-X11.zip) | Experimental wheel and side-button helper. [Setup](ports/linux/README.md) |

Microsoft Store builds are signed by Microsoft and update automatically. The Windows standalone downloads remain unsigned — keep Defender enabled. Standalone `.exe`/`.msi` and Store `.msix` builds are scanned by Microsoft Defender in CI. Previous release: [v1.9.2](https://github.com/justfsl50/flick/releases/tag/v1.9.2). The Mac and Linux downloads require local setup and native testing.

[Microsoft Store listing](https://apps.microsoft.com/detail/9N0KDKG5RKD3) · [What's new](CHANGELOG.md) · [User guide](docs/guide.md) · [Store packaging](docs/microsoft-store.md) · [Submission kit](docs/partner-center-submission-kit.md) · [Privacy policy](docs/privacy.md) · [Verify downloads](dist/SHA256SUMS.txt)

![Flick compass at rest, opening a tab and closing a tab](docs/compass.png)

## Quick start on Windows

1. Install **Flick Gesture Control** from the [Microsoft Store](https://apps.microsoft.com/detail/9N0KDKG5RKD3) (recommended). If upgrading a standalone copy, save your Pocket items and quit any older Flick instance from its tray icon first, or install the standalone MSI / extract the portable ZIP and run `Flick.exe`.
2. Open two disposable browser tabs. Start each gesture inside the page, away from the tab strip and address bar.

| Gesture | Expected result |
| --- | --- |
| Right-click without moving | The browser opens its normal context menu |
| Hold right for about half a second | Flick shows the compass in Dynamic mode |
| Hold right, drag up, then release | The browser opens a new tab |
| Hold right, drag down, then release | The browser closes the current tab |
| Drag down, return to the starting point, then release right | The current tab stays open |
| Hold right, tap left once, then scroll | Flick switches browser tabs |
| Hold right and scroll, then release right | Windows switches to the selected window |

The scroll gestures above use the default **Windows first** setting. To rehearse a drag, open **Practice** from Flick's tray settings. Practice leaves your tabs and windows alone.

![Learn how dragging up changes with the active app](docs/quick-start.png)

## What's new in 1.10.0

Flick 1.10.0 introduces the **Quiet Precision** design system (live Dark, Light, and System themes, restrained WCAG AA violet accents, `Segoe UI Variable` + `Cascadia Mono` typography, an adaptive charcoal/ceramic radial compass, and keyboard-first Settings navigation), along with one-click **Disable Flick in \<App\>** from the tray with a managed exclusion list, **timed pause** (15 minutes, 1 hour, or until resumed) with a distinct paused tray icon and remaining-time tooltip, a configurable **QuickAssign global shortcut** (default `Ctrl+Alt+F`), a compact **About & Utilities** page, validated imports with automatic local backups before import or reset, and improved 100%–200% DPI scaling.

[AI shortcuts and keymap notes](docs/ai-apps.md) · [All Windows shortcuts](docs/shortcuts.md)

## App shortcuts on Windows

| Hold right and move | Browser | VS Code | Obsidian | Discord |
| --- | --- | --- | --- | --- |
| Up | New tab | New file | New note | Create or join server |
| Upper right | Duplicate URL | Commands | Command palette | Quick switcher |
| Tap left, then scroll | Tabs | Editors | Off | Channels |

[Full gesture table](docs/shortcuts.md) · [Development tools](docs/dev-apps.md) · [Productivity and design](docs/work-apps.md) · [Chat, mail and media](docs/social-apps.md)

Desktop shortcuts assume the default keymap. A web app inside a browser uses browser gestures. Custom mappings take priority. Closing the last tab may close its window.

## Automatic gestures

Flick uses the active app to pick shortcuts. Double-click the tray icon to see its actions. Click a row and press the shortcut to change it. In unfamiliar Windows apps, Flick looks for recognized menu commands and toolbar shortcuts. Up creates, Down closes supported tabs or editors and Left and Right navigate. Missing commands stay off. [How command discovery works](docs/discovery.md)

![Automatic actions for File Explorer and the practice compass](docs/settings.png)

## Development

Run `build.cmd` on Windows to build Flick and run the Windows suite. Run `dotnet run --project portable/checks` for the portable gesture checks and `python verify_downloads.py` to verify the release files.

[Signing Windows releases](docs/signing.md) / [Build and test](docs/guide.md#build-and-test) / [Checksums](dist/SHA256SUMS.txt) / [Privacy](docs/privacy.md) / [MIT license](LICENSE)

## Check a download before you run it

On Windows, open PowerShell in your Downloads folder and run the command below. Compare the entire result to the installer entry in [SHA256SUMS.txt](dist/SHA256SUMS.txt).

    Get-FileHash .\Flick-1.10.0-x64.msi -Algorithm SHA256

If the values differ, discard the file. A matching checksum confirms the file matches this repository. It does not verify the publisher. The standalone Windows downloads are unsigned. Leave Defender enabled.

[Automated checks](https://github.com/justfsl50/flick/actions/workflows/gestures.yml) / [Manual test plan](docs/testing.md)
