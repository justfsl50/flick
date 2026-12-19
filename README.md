# Flick. Your mouse can do more.

Use the same mouse movements to create, close and navigate across desktop apps. Flick picks shortcuts for the focused window. No account or app picker.

Hold the right mouse button and scroll to switch windows. Tap left before scrolling to move between tabs. Pause with right held and a small compass shows what you can do in the current app.

## Download Flick

| Platform | Download | What you get |
| --- | --- | --- |
| Windows 10 and 11 x64 | **[Installer](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.9.1-x64.msi)** or [portable ZIP](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.9.1-Windows.zip) | Windows 1.9 preview, unsigned |
| macOS | [Swift source ZIP](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.9.1-macOS.zip) | Experimental command-line helper. [Build and run](ports/mac/README.md) |
| Linux X11 | [Python source ZIP](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.9.1-Linux-X11.zip) | Experimental wheel and side-button helper. [Setup](ports/linux/README.md) |

The Windows preview is unsigned. Keep Defender enabled. If Windows blocks the download, wait for a signed version. The Mac and Linux downloads require local setup and native testing. Wayland requires desktop bindings for individual actions.

[What's new](CHANGELOG.md) / [User guide](docs/guide.md) / [Verify downloads](dist/SHA256SUMS.txt)

![Flick compass at rest, opening a tab and closing a tab](docs/compass.png)

## Quick start on Windows

1. Save your Pocket items and quit any older copy. Install the MSI or extract the ZIP and run Flick.exe.
2. Try one upward drag in the practice window. It never sends a shortcut.
3. Try a right-button drag up in your browser for a new tab, or in a supported editor for a new file. Return to the start before releasing to cancel.

![Learn how dragging up changes with the active app](docs/quick-start.png)

## AI apps on Windows

Hold the right button and drag toward the lower right to reach the assistant in Cursor, VS Code, Windsurf or Kiro. In the Antigravity app, drag up for a new conversation or lower left to find an existing one. In ChatGPT, Codex and Claude Desktop, tap left once while holding right and scroll through chats.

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

Flick uses the active app to pick shortcuts. Double-click the tray icon to see its actions. Click a row and press the shortcut to change it. In unfamiliar Windows apps, Flick looks for recognized menu commands and toolbar shortcuts. Up creates, Down closes supported tabs or editors and Left and Right navigate. Missing commands stay off. Hold right and scroll to switch windows. [How command discovery works](docs/discovery.md)

![Automatic actions for File Explorer and the practice compass](docs/settings.png)

## Development

Experimental source builds are available for [macOS](ports/mac/README.md) and [Linux X11](ports/linux/README.md). Both need native testing and have fewer features than Windows. Wayland requires desktop bindings for individual actions.

[Signing Windows releases](docs/signing.md) / [Build and test](docs/guide.md#build-and-test) / [Checksums](dist/SHA256SUMS.txt) / [Privacy](docs/guide.md#privacy-and-limits) / [MIT license](LICENSE)

## Check a download before you run it

On Windows, open PowerShell in your Downloads folder and run the command below. Compare the entire result to the installer entry in [SHA256SUMS.txt](dist/SHA256SUMS.txt).

    Get-FileHash .\Flick-1.9.1-x64.msi -Algorithm SHA256

If the values differ, discard the file. A matching checksum confirms the file matches this repository. It does not verify the publisher. The Windows preview is unsigned. Leave Defender enabled.

[Automated checks](https://github.com/justfsl50/flick/actions/workflows/gestures.yml) / [Manual test plan](docs/testing.md)
