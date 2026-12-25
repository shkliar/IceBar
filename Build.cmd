@echo off
setlocal
cd /d "%~dp0"
if not defined ZIG set "ZIG=zig.exe"
if not defined ICE_BUILD set "ICE_BUILD=%TEMP%\IceBar-build-%RANDOM%-%RANDOM%"
if not exist "%ICE_BUILD%" mkdir "%ICE_BUILD%" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "DLL=%ICE_BUILD%\IceBar.Xaml.dll"
"%ZIG%" cc -target x86_64-windows-gnu -x c++ -Wno-dll-attribute-on-redeclaration -std=c++17 -O2 -s -fno-exceptions -fno-rtti -shared -o "%DLL%" Taskbar.cpp -luser32 -loleaut32 -luuid -lapi-ms-win-core-winrt-l1-1-0 -lapi-ms-win-core-winrt-string-l1-1-0 || exit /b 1
"%CSC%" /nologo /out:"%ICE_BUILD%\IconMaker.exe" Icon.cs || exit /b 1
"%ICE_BUILD%\IconMaker.exe" IceBar.ico "%DLL%" "%ICE_BUILD%\Build.cs" || exit /b 1
set common=/nologo /platform:x64 /optimize+ /reference:System.Windows.Forms.dll /reference:System.Drawing.dll
"%CSC%" %common% /target:winexe /win32manifest:IceBar.manifest /win32icon:IceBar.ico /out:IceBar.exe /resource:LICENSE,LICENSE /resource:THIRD-PARTY-NOTICES.txt,THIRD-PARTY-NOTICES.txt /resource:"%DLL%",IceBar.Xaml.dll "%ICE_BUILD%\Build.cs" Explorer.cs Program.cs Theme.cs Window.cs || exit /b 1
if /i "%~1"=="tests" (
  "%CSC%" %common% /target:exe /win32manifest:LiveCheck.manifest /out:"%ICE_BUILD%\LiveCheck.exe" /resource:"%DLL%",IceBar.Xaml.dll "%ICE_BUILD%\Build.cs" Explorer.cs LiveCheck.cs || exit /b 1
  "%CSC%" %common% /target:exe /win32manifest:IceBar.manifest /out:"%ICE_BUILD%\TrayCheck.exe" TrayCheck.cs || exit /b 1
  "%CSC%" %common% /target:exe /out:"%ICE_BUILD%\Compare.exe" Compare.cs || exit /b 1
)
echo Built IceBar.exe. Intermediate files in "%ICE_BUILD%".
exit /b 0
