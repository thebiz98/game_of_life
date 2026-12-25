# Game of Life screensaver

A lightweight Windows screensaver that runs [Conway's Game of Life](https://en.wikipedia.org/wiki/Conway%27s_Game_of_Life). It fills the screen with cells, lets them evolve, and regularly starts again with a new layout. Each monitor runs its own game.

The design is described in [docs/HLD.md](docs/HLD.md).

## Starting layouts

Each game starts from one of these, picked at random:

| Layout | Share of games | What you see | How long it runs |
|---|---|---|---|
| Random | 35% | Cells scattered everywhere | Until little is moving, usually about 35 seconds |
| Mirrored | about 16% | Random cells in a mirror pattern, like a kaleidoscope | Until little is moving, usually about 25 seconds |
| Gun battle | about 16% | Glider guns firing at each other's gliders | 60 seconds |
| Fleet | about 16% | Two fleets of spaceships meeting head-on | 20 seconds |
| Seeds | about 16% | A few tiny shapes that burst into chaos | 40 seconds |

The small preview in Windows only shows the first two, because the others don't fit.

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

Speed, cell size, colours and restart timing are in `src/screensaver/Settings.cs`. Edit, then build again. The `Layouts` table there sets how often each starting layout is used and how long it runs; a share of 0 turns a layout off. To restart random and mirrored games sooner, raise `MinActivity`; to let them run longer, lower it. If you copied the file to `System32`, copy the new one there too.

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
