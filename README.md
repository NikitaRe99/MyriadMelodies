# MyriadMelodies — Genshin Impact rhythm game assistant

[Русский](README.ru.md) · **English**

[Project website](https://nikitare99.github.io/MyriadMelodies/)

![Example in-game result](docs/images/result-en.png)

A compact Windows assistant for Repertoire of Myriad Melodies, the rhythm game in Genshin Impact. It captures the game window or a display, detects note colors in six regions and presses your assigned keys. It does not read the game's memory.

![Compact window](docs/images/compact-en.png)

## Download

Two options are available in [Releases](https://github.com/NikitaRe99/MyriadMelodies/releases):

- **[Full version](https://github.com/NikitaRe99/MyriadMelodies/releases/latest/download/MyriadMelodies-standalone-win-x64.exe)** — works without installing .NET.
- **[Compact version](https://github.com/NikitaRe99/MyriadMelodies/releases/latest/download/MyriadMelodies-runtime-required-win-x64.exe)** — requires [.NET Desktop Runtime 10 x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0).

Both versions run on Windows x64: Windows 10 version 2004 or later, or Windows 11.

## Features

- Vertical and spread modes.
- Region layouts for 16:9, 21:9, 16:10 and 4:3.
- 25 built-in themes, custom theme creation/editing and reordering.
- Per-region key bindings with a reset to A/S/D/J/K/L.
- Live region, average color and key-state previews.
- English/Russian UI, adjustable opacity and an always-on-top window.
- Settings in LocalAppData or beside the EXE.

## Getting started

1. Run the game in windowed or borderless mode.
2. Wait for the app to select the Genshin window. Match the mode and theme to the game. If you previously chose a display, the app remembers it.
3. Click **Start** and return to the game. Key presses pause while the game is inactive; **Stop** ends capture.
4. Open **Zones** and click a region card to change its key binding.
5. Click **+** to add a theme and follow the instructions. The pencil in the list opens editing; drag themes to reorder them.

The first launch is compact, with settings and zones hidden. Click **…** to open settings. The initial UI language follows Windows: Russian for a Russian system UI and English for other languages.

Use the slider in settings or enter an opacity from 75% to 100%. Changes take effect immediately.

## If notes are missed

- **Waiting for game.** Start Genshin and restore its window. After a game restart, the app finds the new window. Click **Start** to resume capture.
- **Game inactive.** Return to the game. Display capture assumes the game fills the selected monitor. Use window capture for a smaller window.
- **Check colors.** Open **Settings → Interface Styles** in the game. Stop capture and select **… → Check colors** in the app. With default bindings, A, D, J and L should be white. S and K should match the theme. The check lists mismatched keys without changing settings or sending keystrokes.
- **Permission denied.** If the game runs with higher privileges, the app offers to save settings and restart as administrator. You can decline. Click **Start** after restarting.
- **Input error.** Windows rejected keyboard input. Check focus and both apps’ permissions. If it happens again, copy the details from the error dialog.
- **Capture error.** Restore the game window, select the source again and click **Start**.

## Settings and portability

**Storage** lets you choose **LocalAppData** (`%LOCALAPPDATA%\MyriadMelodies`) or **Beside EXE**. Switching copies your preferences, key bindings, themes and theme order. Previous copies are kept. To move a portable setup, copy the whole app folder, including its JSON files and the `MyriadMelodies.portable` marker.

## Screenshots

Settings and zone previews:

![Settings and zone previews](docs/images/settings-zones-en.png)

## Building from source

Use the .NET 10 SDK on Windows:

```powershell
dotnet build MyriadMelodies.sln -c Release
./tools/Test-Project.ps1
./tools/Publish.ps1
```

[Build and distribution](docs/DISTRIBUTION.md) · [Region geometry](docs/CAPTURE-RESOLUTIONS.md) · [MIT license](LICENSE)

MyriadMelodies is an independent tool. Genshin Impact and game assets belong to their respective owners.

## Thanks

If you'd like to say thanks in-game — **UID 731852725**.
