# High-level design

This is the shared specification for the project. Code should match the names and behaviour given here; if one has to change, change this file too.

## Goals

- A Windows screensaver that runs Conway's Game of Life on a random starting grid.
- Lightweight: low CPU, stable memory, one small file, nothing to install.
- Simple code, with the game rules kept apart from Windows code.
- Room for a browser version later.

**Not goals for now:** a settings window, colour variations, drawing cells by hand, the browser version itself.

## Rules

Each cell is alive or dead and has 8 neighbours. All cells update at the same time.

- A live cell with 2 or 3 live neighbours stays alive; otherwise it dies.
- A dead cell with exactly 3 live neighbours becomes alive.
- Edges wrap: the left edge touches the right, and the top touches the bottom.

## Tools

| Choice | Why |
|---|---|
| .NET 10 SDK, to build and test | Current C# and standard tooling. Needed only on the PC that builds. |
| .NET Framework 4.8 (`net48`), to run | Built into Windows 10 and 11, so the screensaver is one small file. |
| WinForms | Simple windows, timer and drawing. |
| xUnit | Standard C# tests. |

## Components

```
 Windows screensaver (C#)              Browser version (later, JavaScript)

 Program -> LaunchOptions              index.html -> app.js (canvas, timing)
    |                                                  |
 ScreensaverForm -> GridRenderer                    life.js (rules)
    |                    |
    +--> LifeSession     |
           |             |
           +-> LifeGrid <+

              both tested with tests/patterns/*.txt
```

`src/core` never refers to Windows, forms or drawing.

## Folder structure

```
GameOfLife.sln
build.ps1                    tests, builds, copies the result to dist/
docs/HLD.md
src/core/                    LifeGrid, LifeSession
src/screensaver/             Screensaver.csproj and the Windows classes
tests/Tests.csproj           tests
tests/patterns/*.txt         shared test patterns
dist/GameOfLife.scr          build output, not committed
```

`src/core` has no project file. Both `.csproj` files compile its sources directly, so the screensaver stays a single file with no DLL beside it.

## Core classes (namespace `GameOfLife.Core`)

### `LifeGrid`

| Member | Behaviour |
|---|---|
| `LifeGrid(int width, int height)` | All cells dead. Throws `ArgumentOutOfRangeException` if either is below 3, because wrapping would count a neighbour twice. |
| `int Width`, `int Height` | Size in cells. |
| `bool IsAlive(int x, int y)` | `x` is the column, `y` the row, both from 0 at the top left. |
| `void SetAlive(int x, int y, bool alive)` | Sets one cell. Does not affect the changed list. |
| `void Randomize(Random random, double density)` | Replaces every cell; each is alive with probability `density` (0 to 1). |
| `void Step()` | Advances one generation. |
| `int ChangedCount` | How many cells the last `Step()` changed. Zero after construction and `Randomize`. |
| `int GetChangedIndex(int i)` | The i-th changed cell as `y * Width + x`. |

It keeps two `byte[]` buffers and swaps them. `Step()` allocates nothing.

### `LifeSession`

| Member | Behaviour |
|---|---|
| `LifeSession(LifeGrid grid, Random random, double density, int activityWindow, double minActivity)` | Randomizes the grid and starts. Throws `ArgumentOutOfRangeException` if `density` or `minActivity` is not from 0 to 1, or `activityWindow` is below 1. |
| `LifeGrid Grid` | The grid being run. |
| `bool Advance()` | Moves on one tick. Returns true if it restarted with a new random grid, meaning everything must be redrawn; false if it did a normal step. |

Restart logic:

1. *Activity* is the share of all cells changed by a step, averaged over the last `activityWindow` steps. The average stops one quiet step from causing a restart.
2. Once `activityWindow` steps have run, an `Advance()` that finds activity below `minActivity` restarts instead of stepping. Activity equal to the minimum continues.
3. A restart randomizes the grid and forgets the recorded activity. It does not also step.

The session keeps the last `activityWindow` values of `ChangedCount` and their running total, so the check costs almost nothing.

Most of the grid is empty and stays that way, so activity is low even in a lively game: about 28% on the first step, 7% after 10 seconds and 3% after a minute. That is why the minimum is only 4%.

There is no time limit, because games go quiet by themselves. In 3,420 simulated games on five grid sizes, from the preview box to 384 x 216, all fell below 4%. Full-screen sizes took a median of about 35 seconds and at most 79. A grid of only a few cells could stay above the minimum forever, but no real window is that small.

## Screensaver classes (namespace `GameOfLife.Screensaver`)

| Class | Responsibility |
|---|---|
| `Program` | `[STAThread] Main(string[] args)`. Opens the windows for the chosen mode. |
| `LaunchOptions` | `static LaunchOptions Parse(string[] args)`, with `LaunchMode Mode` (`FullScreen`, `Preview`, `Configure`) and `IntPtr PreviewHandle`. No UI, so it can be tested. |
| `ScreensaverForm` | One borderless window for a monitor or the preview box. Owns the timer, session, renderer and exit handling. |
| `GridRenderer` | Works out the grid size and margins from the window size and cell size. Draws to an off-screen bitmap: `DrawAll(grid)` and `DrawChanges(grid)`. Disposable. |
| `Settings` | Constants for everything in the table below. |
| `NativeMethods` | Windows API calls needed by the preview box. |

### Settings

| Setting | Value |
|---|---|
| Cell size | 10 px full screen, 3 px in the preview; both include a 1 px gap |
| Speed | 10 generations per second |
| Live colour | `#E8E2C8`, a warm off-white |
| Background colour | `#0A0A0A` |
| Starting density | 0.25 |
| Activity window | 30 generations (3 seconds) |
| Minimum activity | 0.04 (4% of cells) |
| Mouse movement to exit | more than 10 px |

These are constants in the code, not a config file. The screensaver is one file that may sit in `System32`, where a config beside it could get separated and would need admin rights to edit. If settings should change without a rebuild, the settings window under "Ideas for later" is the better fit, with values saved per user.

### Tick

```
Timer -> LifeSession.Advance() -> true:  GridRenderer.DrawAll
                                  false: GridRenderer.DrawChanges
      -> repaint the window from the bitmap
```

### Grid size

Columns are `width / cell size` and rows are `height / cell size`, with a minimum of 3 each. Leftover pixels become an even margin. A 2560x1440 screen gives 256 x 144 cells.

### Launch modes

| Argument | Action |
|---|---|
| `/s` | Full screen on every monitor, on top, cursor hidden. Each monitor has its own game and its own random seed. |
| `/p <handle>` | Draws inside the preview box that Windows provides. The process ends when that box closes. |
| `/c`, `/c:<handle>`, or none | Shows a short message saying there are no settings yet. |

Arguments ignore case, may start with `/` or `-`, and accept `/p 123` and `/p:123`. A preview without a valid handle, or an unknown argument, is treated as `Configure`.

In full screen any key, click, wheel or mouse movement beyond the limit closes every window. Movement is measured from the first position seen, because Windows sends a mouse-move event when the window opens. The preview ignores input.

The preview is created as a child window of the box, so Windows destroys the two together. Each tick also checks that the box still exists. A handle that is no longer a window makes the process exit quietly.

`app.manifest` declares per-monitor DPI awareness, so sizes are true pixels.

### Not yet tested

More than one monitor, and display scaling other than 100%.

## Performance

- 36,864 cells at 10 steps per second is a small load for any PC.
- Only changed cells are redrawn into the bitmap.
- Buffers, brushes and the bitmap are reused; nothing is allocated per cell or per tick.
- A plain timer is used, not a continuous loop.
- Target in full screen: under 5% of total CPU, with stable memory.

## Shared test patterns

Each file in `tests/patterns` describes one case:

```
# Comment lines start with a hash
generations: 2
start:
.....
.###.
.....
expected:
.....
.###.
.....
```

`#` is alive and `.` is dead inside the two grids, which have equal sizes. Comments are only allowed above `generations:`.

The rules are written separately in C# and JavaScript, because a shared core would need a browser engine inside the screensaver. Running both against these files keeps them in agreement.

## Browser version (later)

Lives in `src/web/`:

- `life.js`: the rules, with the same operations as `LifeGrid`.
- `app.js`: sizes the canvas to the window and draws, using `requestAnimationFrame` limited to 10 generations per second.
- `index.html`: the page. Opens directly, with no build step.

## Ideas for later

- Colour by cell age, or fading as cells die.
- A settings window for speed, cell size and colours.
- Starting from well-known patterns.
