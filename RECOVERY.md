# Restore your Windows taskbar

**Normal** restores the brushes and remembers that choice. **Exit** restores the brushes and closes IceBar, keeping your selected appearance for next launch. Closing the window with X only hides it.

1. Click the IceBar tray icon or reopen IceBar.exe. Look in the notification overflow if the icon is hidden.
2. Choose **Normal**. If startup was enabled, open Settings and turn off **Launch at Windows startup**.
3. Choose **Exit**.

If you cannot access the tray, open PowerShell in the folder containing IceBar.exe and run the first command. Wait for the appearance to reset before using the second.

~~~powershell
.\IceBar.exe --reset
.\IceBar.exe --exit
~~~

Reset selects Normal and removes the startup entry when it matches the current copy. If another copy registered the entry, disable it in Windows Startup apps.

## If Explorer stops responding

Finish any file transfers first. Exit IceBar and use Task Manager to restart **Windows Explorer**, or sign out and back in. Disable IceBar in Startup apps before signing out if the problem repeats. Do not disable Windows protections or change system files.

## Remove IceBar

After disabling startup, exit IceBar and delete the portable files. The native DLL can remain loaded by Explorer until sign-out. After signing back in, you may remove the IceBar runtime cache at `%LOCALAPPDATA%\IceBar\Runtime` and the per-user preference at `HKCU\Software\IceBar`. No Windows system files need repair. A runtime mismatch after an update is a reason to exit, sign out, remove only the IceBar runtime cache and use a fresh verified download.
