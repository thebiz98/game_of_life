# Game of Life screensaver

A lightweight Windows screensaver that runs [Conway's Game of Life](https://en.wikipedia.org/wiki/Conway%27s_Game_of_Life). It fills the screen with random cells, lets them evolve, and starts again when too little is moving. Each monitor runs its own game.

The design is described in [docs/HLD.md](docs/HLD.md).

## Build

You need Windows 10 or 11 and the .NET 10 SDK:

```powershell
winget install --id Microsoft.DotNet.SDK.10 --exact --source winget
```

Then, from this folder:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

This runs the tests and creates `dist\GameOfLife.scr`. That one file is the whole screensaver, and it runs on other Windows 10 and 11 PCs without the SDK. (Windows 10 needs version 1903 or later, or .NET Framework 4.8 installed.)

## Try it

```powershell
.\dist\GameOfLife.scr /s
```

Press a key, click or move the mouse to exit.

## Set it as your screensaver

**Without admin rights:** right-click `dist\GameOfLife.scr` and choose **Install** (on Windows 11 it may be under **Show more options**). Windows uses the file from where it is, so don't move or delete it afterwards.

**To keep it in the screensaver list:** copy it to `C:\Windows\System32` from an administrator PowerShell:

```powershell
Copy-Item .\dist\GameOfLife.scr C:\Windows\System32\
```

Then:

1. Press `Win+R` and run `control desk.cpl,,@screensaver`.
2. Choose **GameOfLife**, set the wait time, and click **Apply**.

The display must stay on longer than the wait time, or you won't see the screensaver. Check this under **Settings > System > Power**.

**To remove it:** choose another screensaver first, then delete the file.

## Change how it looks

Speed, cell size, colours and restart timing are in `src/screensaver/Settings.cs`. Edit, then build again. To restart sooner, raise `MinActivity`; to let games run longer, lower it. If you copied the file to `System32`, copy the new one there too.

## Run the tests

```powershell
dotnet test
```

## Folders

| Path | Contents |
|---|---|
| `src/core` | The game rules, with no Windows code |
| `src/screensaver` | The Windows screensaver |
| `tests` | Tests and shared test patterns |
| `docs` | Design |

A browser version is planned; see the design document.

## Problems

Running on several monitors, or with display scaling other than 100%, has not been tested yet.

- **It never starts:** check that a screensaver is selected and the display-off time is longer than the wait time. Video players and some other apps also hold it off.
- **The build says a file is in use:** close the screensaver and its settings window, then build again.
- **`dotnet` is not found:** open a new terminal after installing the SDK.
