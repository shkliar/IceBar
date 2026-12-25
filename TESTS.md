# IceBar 2.0 Beta verification

Windows 11 26H2 x64, build 26300.10251. Explorer hosted a 60 × 1080 pixel vertical taskbar on the left. One XAML background and one border were found. The release adapter was loaded from its per-user cache after a controlled Explorer restart.

These measurements cover the original 2.0 build on a single PC. The Beta adds version labeling and distribution files. The shell adapter and appearance behavior are unchanged.

## Beta 1 release checks

A clean build produced the same SHA-256 digest for the native adapter as the tested 2.0 build. TrayCheck passed against the Beta executable. A separate live run cycled Normal, Clear, Blur and Acrylic on the same Windows build and restored the original brushes. The public capture variant used 64-pixel blocks and saved only 55 × 114 pixel Start and Search samples. Clear passed both background colors through exactly at 44,923 interior positions in that run. The README shows these narrow captures. The full measurements below are from the earlier, different 128-pixel pattern.

## Live desktop

- The test displayed a real, changing two-color window **behind Explorer**. Only the test program creates this window. Clear showed sharp blue and orange blocks. Blur smoothed the boundaries. Acrylic darkened the blurred result. Normal restored the original material. Start, pinned icons, running indicators, language, sound, power, clock and tray remained visible.
- In the final four-mode pass the comparison excluded four outer pixels on each side to avoid capture borders. Of 55,744 interior pixels, 28,066 matched both supplied background colors exactly as they swapped. 44,175 were within eight channel levels, including exact matches. Some pixels near the screen-facing edge differed slightly. Other pixels contain controls, text, separators and indicators. The brush has zero alpha. These measurements cannot certify every composited background pixel.
- All 6,298 interior pixels that stayed fixed as the Clear pattern reversed matched both Normal captures and the sampled Blur and Acrylic frames exactly. This supports preserved opaque foreground colors. It does not classify every glyph or antialiased edge. Antialiased pixels naturally blend with a different background.
- After the mode cycle all 55,744 interior pixels matched the baseline on restoration. A separate explicit exit removed the controller and changed the taskbar from showing the pattern to the normal Windows material.
- X hid the main window with Clear retained. A second launch reopened the same PID. Blur survived exit and relaunch. The startup argument launched directly to the tray without enabling startup.
- With no Explorer folder windows or file transfer activity, one approved restart replaced the Explorer process. IceBar remained hidden, loaded its embedded adapter into the new shell and reapplied Clear. The live pattern and icons were visible together afterwards.
- A hover check detected the pointer over Explorer and captured the taskbar with Clear intact. The pointer left before the full three-sample sequence completed. Sustained hover is only partially verified.
- Idle CPU time measured 0 ms over 12.08 seconds after UI interaction, with a 59.3 MiB working set and 40.0 MiB private memory. A fresh hidden launch measured 0 ms over 6.12 seconds, with 32.7 MiB working set and 22.8 MiB private memory. These short samples measure the controller only. They exclude shared Explorer costs and do not guarantee zero CPU.

## Automated integration

TrayCheck loaded the built application and verified the real notification registration and removal with Shell_NotifyIconGetRect. It exercised window close, the left-click callback, menu visibility, Open, all four appearance actions, Settings and Exit. Physical clicks in the hidden-icons flyout were not tested. The build, live mode cycle, pixel comparison and tray checks passed. The first capture method could put the test window above the taskbar. Those results were discarded. The current test positions the window behind Explorer and checks for a stable foreground.

## Known limits

An earlier experimental Acrylic test coincided with an Explorer access violation in Windows.UI.Xaml.dll. Windows restarted Explorer automatically. That experimental XAML markup loader was removed. The precise fault was not isolated. Repeated typed-brush cycles and restoration worked on the recovered shell, including the subsequent deliberate restart. In-process shell customization still carries stability risk.

Sleep and resume, hardware display changes, extra monitors, actual sign-in startup, interruption during a shell update, all individual icon interactions, animation timing and Windows context menus were not fully exercised. Do not infer compatibility on other builds.

## Reproduce

Run from the source folder in PowerShell with IceBar closed. Use an empty writable test directory. This exercises your actual shell, changes the mode temporarily and saves taskbar-only PNGs that may contain private icons. Do not share the images without reviewing them.

~~~powershell
$env:ICE_BUILD = Join-Path $env:TEMP ("IceBarTest-" + [guid]::NewGuid())
.\Build.cmd tests
$exe = (Resolve-Path .\IceBar.exe).Path
Push-Location $env:ICE_BUILD
.\TrayCheck.exe $exe
.\LiveCheck.exe
.\Compare.exe
Pop-Location
~~~

The checks are separate from the shipped executable. LiveCheck observe records two frames without switching modes. LiveCheck hover presents a small Test button above the taskbar. Click it and leave the pointer in place for three seconds. Compare reports counts, with minimum thresholds to reject gross failures. Review the images as well. A changing clock, notifications, shell highlights, overlays and display color management may change the counts.
