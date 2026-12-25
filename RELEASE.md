# IceBar 2.0 Beta 1

Change the Windows 11 taskbar background without fading icons. Choose Clear for a transparent background, Blur for a softer backdrop, Acrylic for a graphite tint or Normal to restore Windows styling.

**Windows 11 x64 only.** This is an unsigned prerelease tested on one PC running build 26300.10251. The app loads a native XAML diagnostics component into Explorer. If it fails, Explorer can restart. An experimental implementation caused a shell failure during development and was removed. Read TESTS.md in the repository for the remaining coverage gaps.

## Download

- **IceBar-2.0.0-beta.1-win-x64-portable.zip** includes the app, recovery guide and license notices. Recommended.
- **IceBar.exe** is the standalone executable. Run it as your normal user.
- **SHA256SUMS.txt** lists the hashes for both downloads.

## Changes since 1.1

- Replaced whole-window fading and color-key removal with taskbar background brushes.
- Added tray controls, saved preferences, optional startup and single-instance activation.
- Added automatic recovery after Explorer restarts and a guard against repeated shell restarts.

**X keeps IceBar running.** Choose Normal to retain Windows styling or Exit to restore it for the current session. To reset the preference and matching startup entry, run `.\IceBar.exe --reset` from PowerShell in the app folder.

Please report your Windows build, display setup and selected mode when reporting a problem. Avoid posting private screenshots or crash dumps.
