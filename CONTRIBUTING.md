# Contributing to IceBar

Start with a small issue describing the behavior you want to change. Before opening a pull request, read the [build guide](docs/BUILD.md) and [test guide](TESTS.md).

Keep shell changes limited to the taskbar background. Preserve user input, restore prior brushes and avoid polling. Changes to the native protocol must account for DLLs still loaded in Explorer. Do not target other processes or bypass Windows policies.

Build on Windows x64. For visual changes, report the OS build, monitor layout, scale and taskbar edge. Label tests accurately and include the result of choosing Normal and exiting. Do not run live diagnostics on a shared or production desktop. If Explorer fails, stop the test and record the circumstances.

Contribute only work you can license under the project's [MIT license](LICENSE). Exclude generated binaries, private screenshots and local environment settings.
