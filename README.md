# Crimson Survey

A minimal, Nothing-inspired Windows 11 desktop: tiling windows, a quiet
crimson accent, no bars, no widgets. The wallpaper is the centre of attention.

![cursors](cursors/preview.png)

## Pieces

| Piece | What it does | Install |
| --- | --- | --- |
| [GlazeWM config](glazewm/) | Tiling, crimson focus border, Alt keybinds | copy `config.yaml` to `%USERPROFILE%\.glzr\glazewm\` |
| [DeskToggle](desktoggle/) | Double-click empty wallpaper to show / hide icons | `desktoggle\build.ps1`, then run the exe |
| [Crimson cursors](cursors/) | Thin crimson cursor scheme | `cursors\install.ps1` |

## Requirements

- Windows 11
- [GlazeWM](https://github.com/glzr-io/glazewm) 3.x
- Windows Terminal (for `Alt+Enter`)
- A Nerd Font, for the workspace icons
- Optional: [Lively Wallpaper](https://github.com/rocksdanister/lively) for a live wallpaper

## Quick start

```powershell
git clone https://github.com/exotic-namruth/crimson-survey
cd crimson-survey
Copy-Item glazewm\config.yaml "$env:USERPROFILE\.glzr\glazewm\config.yaml"
powershell -ExecutionPolicy Bypass -File desktoggle\build.ps1
powershell -ExecutionPolicy Bypass -File cursors\install.ps1
```

To run DeskToggle at sign-in, put a shortcut to `desktoggle\build\DeskToggle.exe`
in `shell:startup`.

## License

MIT
