# DeskToggle

Keeps the desktop clean: icons stay hidden, and **double-clicking an empty
spot on the wallpaper** shows or hides them. Double-clicking an icon still
opens it as normal.

A tiny (~10 KB) background app with no window. It uses a low-level mouse hook,
then checks via `LVM_GETHOTITEM` / UI Automation that the click landed on empty
desktop, not on an icon.

## Build

No SDK needed. It uses the C# compiler that ships with Windows:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

## Usage

| Command | Effect |
| --- | --- |
| `DeskToggle.exe` | run in background (single instance) |
| `DeskToggle.exe --toggle` | toggle icons once and exit (bind to a hotkey) |
| `DeskToggle.exe --quit` | stop the background instance |

Debug logging: set `DESKTOGGLE_DEBUG=1` or create `%USERPROFILE%\.desktop-toggle\debug.log`.
