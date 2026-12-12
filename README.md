# Playnite Screenshots

[**Download the latest .pext**](https://github.com/Wanlinj1/playnite-screenshots/releases/latest)

Press **F12** while playing to save a PNG in **Pictures → Playnite → game title**. Each filename includes the date and time down to milliseconds.

## Take your first screenshot

1. Download the `.pext` file under **Assets** and drag it into Playnite Desktop on Windows.
2. Restart Playnite, then launch a game from your library.
3. With the game window active, press **F12** and check the game's folder under **Pictures → Playnite**.

## Customize the hotkey and folder

Open **Playnite Screenshots** in the add-on settings. Click the current hotkey and press your preferred combination. Press **Esc** to cancel.

Enter an absolute folder path or start with `{PlayniteDir}`. For example, `D:\Screenshots\{GameName}\{DatabaseId}` keeps games with identical titles in separate folders.

| Variable | Value |
| --- | --- |
| `{GameName}` | Game title |
| `{DatabaseId}` | Playnite database ID for this game |
| `{GameId}` | Game ID from the source library |
| `{PlayniteDir}` | Playnite installation folder |

Select a game under **Test configuration** and click **Test** to preview the full path and check whether the folder exists. Use **Libraries** to disable screenshots for individual libraries. Save your changes.

## Troubleshooting

- **No screenshot** — Check that the hotkey and the game's library are enabled. If Steam also uses F12, try another shortcut.
- **Black image** — Try borderless windowed mode. The plugin captures the visible game area, so other windows covering the game may appear in the image.

## Build

Run `.\build.ps1` in PowerShell on Windows with a recent .NET SDK and the .NET Framework 4.8 targeting pack. The package appears in the repository root.
