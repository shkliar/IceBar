![IceBar 2.0 Beta · Taskbar backgrounds for Windows 11](assets/banner.svg)

# IceBar

IceBar changes the Windows 11 taskbar background while keeping icons, indicators and controls at their normal opacity. Pick an appearance, close the window and switch modes later from the notification area.

**Windows 11 x64** · **2.0.0-beta.1** · **Portable** · [MIT license](LICENSE)

> [!WARNING]
> This unsigned Beta loads a native component into Windows Explorer. A failure can interrupt the desktop shell. Testing so far covers one PC running build **26300.10251**. Review [compatibility and test results](TESTS.md) before trying it.

## See the difference

| Normal | Clear | Clear, reversed | Blur | Acrylic |
|:---:|:---:|:---:|:---:|:---:|
| <img src="assets/NormalA.png" width="88" alt="Default dark Windows taskbar"> | <img src="assets/ClearA.png" width="88" alt="Orange behind Start and blue behind Search"> | <img src="assets/ClearB.png" width="88" alt="Blue behind Start and orange behind Search"> | <img src="assets/BlurA.png" width="88" alt="Blue and orange blend across the divider"> | <img src="assets/AcrylicA.png" width="88" alt="Darker tinted blur"> |

These are live captures of Start and Search on a vertical taskbar. A test window behind the taskbar swapped two colors. Both colors show through in Clear. Blur softens their boundary, and Acrylic adds a graphite tint. The app itself never draws a replacement taskbar or wallpaper.

## Get started

1. Open **Releases** on this repository and choose **IceBar 2.0 Beta 1**. Download **IceBar-2.0.0-beta.1-win-x64-portable.zip** for the app and recovery guide, or **IceBar.exe** on its own.
2. Extract the ZIP to a permanent folder. Run **IceBar.exe** as your usual Windows account. Keep Windows protections enabled. If the app is blocked, stop there.
3. Choose **Clear**, **Blur**, **Acrylic** or **Normal**. A first launch requests Clear. IceBar remembers successful selections.
4. Close with **X** to keep the effect. Click the notification icon or launch IceBar again to reopen the window. Right-click the icon for the mode list, Settings or Exit.

**Launch at Windows startup** is off by default. Enable it in Settings after choosing a permanent folder. Turn it off before moving the executable.

### Check a download

In PowerShell, run the following from the download folder and compare the result with the matching line in **SHA256SUMS.txt** on the release.

~~~powershell
Get-FileHash .\IceBar-2.0.0-beta.1-win-x64-portable.zip -Algorithm SHA256
~~~

The checksum helps check file integrity. The Beta has no publisher signature.

## Restore Windows styling

Choose **Normal** to remember the default Windows appearance. **Exit** restores the original brushes and closes IceBar while retaining your selected mode for next time. If the tray icon is inaccessible, reopen the executable or follow the [reset and removal guide](RECOVERY.md).

## How it works

The C# tray app uses the [Windows XAML diagnostics API](https://learn.microsoft.com/en-us/windows/win32/api/xamlom/nf-xamlom-initializexamldiagnosticsex) to load an embedded x64 C++ client into Explorer. It identifies the background and divider rectangles within the taskbar frame and saves their brushes. Clear replaces them with transparent brushes. Blur and Acrylic use Windows backdrop materials with different tint settings.

The adapter runs on the shell's XAML threads and can remain loaded until Explorer exits. Explorer's visual structure can change with Windows updates. Power, accessibility and transparency settings may affect materials. Avoid running multiple taskbar customization tools together.

The controller reacts to shell and display notifications and uses bounded recovery attempts. It makes no outbound requests and collects no telemetry. Its local state consists of a current-user appearance preference, an optional sign-in command and a native runtime cache. The separate diagnostic tools save taskbar captures locally when deliberately run.

## Project

[Build from source](docs/BUILD.md) · [Test results](TESTS.md) · [Changes](CHANGELOG.md) · [Roadmap](ROADMAP.md) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)

IceBar is an independent project. TranslucentTB was a compatibility reference. See the [implementation references](docs/BUILD.md#references) and [third-party notices](THIRD-PARTY-NOTICES.txt). Windows and the marks visible in the screenshots belong to their respective owners.
