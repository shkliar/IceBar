# IceBar 2.0 Beta 1

- Replaced Fade, color-key Clear, the simulated preview and the hover timer with background-only XAML brush changes.
- Added Clear, Blur, Acrylic and Normal to the main window and tray menu. The icon now includes nine sizes.
- Added a dark keyboard-accessible interface, tray restore, single-instance activation, remembered appearance and optional current-user startup.
- Added event-driven recovery for shell, display and power changes, bounded retry, explicit exit restoration and controller-process monitoring.
- Added a portable embedded adapter, live two-color taskbar checks, pixel comparisons and notification-area integration tests.
- Removed an experimental markup-based Acrylic path after an Explorer crash during development. The release constructs brushes through typed interfaces.

## 1.1

The previous release used whole-window opacity and exact color-key removal. Its preview tests used temporary windows.
