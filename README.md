# Flick. Your mouse can do more.

Hold the right mouse button and scroll to switch windows. Tap left before scrolling to move between tabs. Pause with right held and a small compass shows what you can do in the current app.

## Download Flick 1.4.0

| Platform | Download | What you get |
| --- | --- | --- |
| Windows 10 and 11 x64 | **[Installer](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.4.0-x64.msi)** or [portable ZIP](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.4.0-Windows.zip) | Desktop preview with gestures, compass, practice and Pocket |
| macOS | [Swift source ZIP](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.4.0-macOS.zip) | Experimental command-line helper. [Build and run](ports/mac/README.md) |
| Linux X11 | [Python source ZIP](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.4.0-Linux-X11.zip) | Experimental wheel and side-button helper. [Setup](ports/linux/README.md) |

The Windows preview is unsigned. Keep Defender enabled. If Windows blocks the download, wait for a signed version. The Mac and Linux downloads require local setup and native testing. Wayland is unsupported.

[What's new](CHANGELOG.md) / [User guide](docs/guide.md) / [Verify downloads](dist/SHA256SUMS.txt)

![Flick compass at rest, opening a tab and closing a tab](docs/compass.png)

## Quick start on Windows

1. Save your Pocket items and quit any older copy. Install the MSI or extract the ZIP and run Flick.exe.
2. Practice switching windows, switching tabs, opening and closing in the walkthrough.
3. Try a right-button drag up in your browser for a new tab, or in Cursor for a new file. Return to the start before releasing to cancel.

![Interactive practice for switching windows](docs/quick-start.png)

## Automatic gestures

Flick uses the active app to pick shortcuts. Double-click the tray icon to see its actions. Choose Customize to change one. Unknown apps start with Windows controls.

![Automatic actions for Brave and the practice compass](docs/settings.png)

## Development

Experimental source builds are available for [macOS](ports/mac/README.md) and [Linux X11](ports/linux/README.md). Both need native testing and have fewer features than Windows. Wayland is unsupported.

[Signing Windows releases](docs/signing.md) / [Build and test](docs/guide.md#build-and-test) / [Checksums](dist/SHA256SUMS.txt) / [Privacy](docs/guide.md#privacy-and-limits) / [MIT license](LICENSE)

## Check a download before you run it

On Windows, open PowerShell in your Downloads folder and run the command below. Compare the entire result to the installer entry in [SHA256SUMS.txt](dist/SHA256SUMS.txt).

    Get-FileHash .\Flick-1.4.0-x64.msi -Algorithm SHA256

If the values differ, discard the file. A matching checksum confirms the file matches this repository. It does not verify the publisher. The Windows preview is unsigned. Leave Defender enabled.

[Automated checks](https://github.com/justfsl50/flick/actions/workflows/gestures.yml) / [Manual test plan](docs/testing.md)
