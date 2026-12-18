# Flick

Switch windows and browser tabs without moving your mouse to the tab bar.

**[Download Flick for Windows (.zip)](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.1.0-Windows.zip)**

1.1 preview · Windows 10 or 11 · Portable · Free and open source

## Get started

1. Quit any older copy of Flick from the system tray.
2. Right-click the downloaded ZIP, choose **Extract All**, then open **Flick.exe** in the extracted folder.
3. Try the gestures in **Quick start**. The practice box leaves your real windows and tabs alone. Choose **Finish**, then **Save & close**.

Flick stays in the system tray. Look for the lightning bolt near the clock, under the hidden icons arrow. Double-click it for settings or right-click to pause or quit.

> **Unsigned preview** — If Windows blocks the download or launch, stop and wait for a signed build. Keep Defender on and leave its protections in place.

## Try it in your browser

Hold the **right mouse button** throughout each gesture. Release it when you're done.

| What you want | What to do while holding right |
| --- | --- |
| Switch windows | Scroll to highlight a window, then release right to select it. |
| Switch tabs | Click left **once**, then scroll. |
| Open a tab | Double-click left or drag up. |
| Close a tab | Triple-click left or drag down. |
| Reopen the last closed tab | Drag diagonally up and left. |
| Go back or forward | Drag left or right. |

The first scroll chooses windows or tabs for the rest of the gesture. To change modes, release right and start again. Prefer scrolling through tabs first? Click **Windows first** in settings to swap the two gestures.

![Flick Quick start showing how to hold right, scroll and release to switch windows](docs/quick-start.png)

## Make it yours

Hold right without moving to see the compass. Drag toward an action and release. A quick right-click still opens the usual menu.

Flick has profiles for browsers, File Explorer, VS Code and Spotify. Window switching uses Alt+Tab. You can switch tabs in File Explorer on Windows 11. Windows Settings has no tabs, so use the window gesture there. Select a profile to see its shortcuts.

<details>
<summary>See the settings and practice area</summary>

![Flick settings with the practice compass and editable Brave shortcuts](docs/settings.png)

</details>

[Customize shortcuts, use Pocket and troubleshoot gestures](docs/guide.md)

## Downloads and compatibility

The **portable ZIP** above is the easiest way to try Flick. It requires .NET Framework 4.8. The green **Code** button downloads source files.

- [Experimental x64 installer (.msi)](https://github.com/justfsl50/flick/raw/main/dist/Flick-1.1.0-x64.msi) adds Flick to Start for your account. Installation and removal still need testing on a clean PC.
- [SHA-256 checksums](dist/SHA256SUMS.txt) for both Windows downloads.
- [Build from source](docs/guide.md#build-and-test) or [report a bug](https://github.com/justfsl50/flick/issues/new). Include your Windows version, app and gesture.
- There are no macOS or Linux downloads yet. The shared gesture recognizer is the first step toward those versions.

Flick processes mouse gestures locally. No account or analytics. Optional update checks contact GitHub. [Privacy and limitations](docs/guide.md#privacy-and-limits) · [MIT license](LICENSE)
