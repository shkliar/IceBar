# Build IceBar on Windows x64

Use the Windows .NET Framework 4.x compiler and [Zig 0.14.1 for Windows x64](https://ziglang.org/download/). Extract Zig and put its directory on PATH or set the ZIG environment variable to the absolute path of zig.exe. The build uses Zig's C++ frontend and MinGW-w64 headers.

Exit the copy you are rebuilding. From PowerShell in the repository root run

~~~powershell
.\Build.cmd
~~~

The build generates the icon, compiles the C++ adapter and embeds it, its digest and the license notices in IceBar.exe. Intermediate files go into a temporary directory unless ICE_BUILD is set. No download or interactive shell test runs as part of Build.cmd.

To compile the optional tests and produce the distributable files, run

~~~powershell
.\Build.cmd tests
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
.\Package.ps1
~~~

Package.ps1 writes a standalone EXE, portable ZIP and SHA256SUMS.txt into dist. Use a new destination with -Destination for subsequent runs. Executable hashes can vary between compilations. Always publish checksums from the exact packaged files.

## Architecture

- Program.cs handles session-local single-instance coordination and current-user preferences.
- Window.cs and Theme.cs provide WinForms controls, tray actions and bounded retries on shell and desktop notifications.
- Explorer.cs verifies the desktop shell owner, checks the cached native component against the embedded digest and opens a XAML diagnostics session.
- Taskbar.cpp and Brush.h match rectangles under the taskbar frame, save brushes and dispatch changes on the XAML thread. They monitor the controller process for recovery.
- Icon.cs generates the multi-resolution icon and digest source. Build.cmd embeds the adapter and notices.

Explorer can keep a loaded client for the lifetime of the shell. Use a dedicated test PC and start a fresh shell before testing a replacement native build. The [live test guide](../TESTS.md) includes rollback and privacy considerations. CI only builds and packages.

## References

[Taskbar configuration policies](https://learn.microsoft.com/en-us/windows/configuration/taskbar/) and [DWM attributes](https://learn.microsoft.com/en-us/windows/win32/api/dwmapi/nf-dwmapi-dwmsetwindowattribute) do not expose an Explorer XAML fill setting. The [XAML diagnostics API](https://learn.microsoft.com/en-us/windows/win32/api/xamlom/nf-xamlom-initializexamldiagnosticsex) is documented, but Explorer's visual hierarchy can change.

Compatibility research included the [TranslucentTB tree watcher](https://github.com/TranslucentTB/TranslucentTB/blob/2026.4/ExplorerTAP/visualtreewatcher.cpp), [appearance service](https://github.com/TranslucentTB/TranslucentTB/blob/2026.4/ExplorerTAP/taskbarappearanceservice.cpp) and [26H2 reports](https://github.com/TranslucentTB/TranslucentTB/issues/1402). IceBar is independently implemented and requires neither TranslucentTB nor Windhawk.
