# High-level design

This is the shared specification for the project. Code should match the names and behaviour given here; if one has to change, change this file too.

## Goals

- A Windows screensaver that runs Conway's Game of Life from random and designed starting layouts.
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
           |      ^
           +-> StartLayouts -> Patterns, LayoutRule

              both tested with tests/patterns/*.txt
```

`src/core` never refers to Windows, forms or drawing.

## Folder structure

```
GameOfLife.sln
build.ps1                    tests, builds, copies the result to dist/
docs/HLD.md
src/core/                    LifeGrid, Patterns, LayoutRule, StartLayouts, LifeSession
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
| `void Clear()` | Makes every cell dead. |
| `void Randomize(Random random, double density)` | Replaces every cell; each is alive with probability `density` (0 to 1). |
| `void Step()` | Advances one generation. |
| `int ChangedCount` | How many cells the last `Step()` changed. Zero after construction, `Clear` and `Randomize`. |
| `int GetChangedIndex(int i)` | The i-th changed cell as `y * Width + x`. |

It keeps two `byte[]` buffers and swaps them. `Step()` allocates nothing.

### `Patterns`

Named shapes as small text drawings, `#` alive and `.` dead, one string per row: `GliderGun` (Gosper gun, 36 x 9, fires down and right), `LightShip`, `MediumShip`, `HeavyShip` (all heading left), `RPentomino` and `Acorn`. `StartLayouts` flips and turns them as needed.

### `LayoutRule`

One row of the layout table: `LayoutRule(StartLayout layout, int share, int generations)`, with read-only properties `Layout`, `Share` and `Generations`. `Share` is how often the layout is used relative to the others; 0 turns it off. `Generations` is the fixed length of its games, or 0 to run until quiet. Throws `ArgumentOutOfRangeException` if either number is negative.

The table itself is in the screensaver's `Settings` and is passed in, so the core holds no shares or lengths.

### `StartLayouts`

`enum StartLayout { Random, Mirrored, GunBattle, Fleet, Seeds }`. All but `Random` are *designed* layouts.

| Member | Behaviour |
|---|---|
| `StartLayouts(Random random, double density, IReadOnlyList<LayoutRule> rules)` | Throws `ArgumentOutOfRangeException` if `density` is not from 0 to 1, and `ArgumentException` if a layout is listed twice or the shares add up to 0. A layout that is not listed is never chosen. |
| `StartLayout Choose(int width, int height)` | Picks the layout for the next game. |
| `void Place(LifeGrid grid, StartLayout layout)` | Replaces the whole grid with that layout. `ChangedCount` becomes 0. Throws `ArgumentException` if the layout does not fit the grid. |
| `int RunGenerations(StartLayout layout)` | The layout's `Generations` from the rules, or 0 if it is not listed. |

Choosing:

1. `Random` is chosen with probability (its share / total of all shares), whatever the grid size.
2. Otherwise one of the designed layouts is chosen, weighted by share. Only those that fit the grid and have a share above 0 take part. The designed layout chosen last is left out if there is another. This makes the designed shares approximate: one with a very large share comes up less often than its share says.
3. If no designed layout can take part, `Random` is used, even if its share is 0.

`GunBattle`, `Fleet` and `Seeds` fit when the long side is at least 100 cells and the short side at least 50. On smaller grids, including the preview box, only `Random` and `Mirrored` are used.

| Layout | Start |
|---|---|
| `Random` | `Randomize` with `density`. |
| `Mirrored` | Random cells at `density`, mirrored left-right, or both left-right and top-bottom, with equal chance. The rules keep the symmetry. |
| `GunBattle` | Guns along the top and bottom edges, all firing inwards. |
| `Fleet` | Rows of ships in both halves, heading for each other. |
| `Seeds` | Scattered R-pentominoes and acorns that burst into chaos. |

`GunBattle`, `Fleet` and `Seeds` are planned in landscape, with W the long side and H the short side. If the grid is taller than wide, x and y are swapped when cells are set. A *shift* is a new random number of cells for each pattern and axis. The spacing guarantees that patterns never overlap.

- **Gun battle:** a gun in each corner, 4 cells plus a shift of 0-5 from both edges, firing towards the centre. If W is at least 184, four more guns stand on both sides of the middle, along the top and bottom, firing down or up and away from the middle. Measured from W/2, the left one starts at -44 and the right one at +4, plus a shift of 0-5, with the same distance from the edges as the corner guns.
- **Fleet:** slots start at x = 2, 18, 34... while x + 12 <= W/2, and y = 2, 11, 20... while y + 8 < H. Each slot holds a ship heading right, at x plus a shift of 0-4 and y plus a shift of 0-2. The mirror slot in the right half holds one heading left, with its own shift. Each ship's type is random.
- **Seeds:** W x H / 3700 seeds, rounded, at least 3 and at most W / 16. The width is split into that many equal strips. Each seed is centred in its strip with a shift of -4 to 4, with its y anywhere in the middle half of the height. Type and flips are random.

### `LifeSession`

| Member | Behaviour |
|---|---|
| `LifeSession(LifeGrid grid, StartLayouts layouts, int activityWindow, double minActivity)` | Chooses and places a layout and starts. Throws `ArgumentOutOfRangeException` if `minActivity` is not from 0 to 1, or `activityWindow` is below 1. |
| `LifeGrid Grid` | The grid being run. |
| `StartLayout Layout` | The layout this game started from. |
| `bool Advance()` | Moves on one tick. Returns true if it restarted with a new layout, meaning everything must be redrawn; false if it did a normal step. |

Restart logic:

1. *Activity* is the share of all cells changed by a step, averaged over the last `activityWindow` steps. The average stops one quiet step from causing a restart.
2. For a layout that runs until quiet: once `activityWindow` steps have run, an `Advance()` that finds activity below `minActivity` restarts instead of stepping. Activity equal to the minimum continues.
3. For a layout with a fixed length: after that many steps, the next `Advance()` restarts. Activity is ignored, because these layouts start sparse and never reach the minimum.
4. A restart chooses and places a layout and forgets the recorded steps. It does not also step.

The session keeps the last `activityWindow` values of `ChangedCount` and their running total, so the check costs almost nothing.

Most of the grid is empty and stays that way, so activity is low even in a lively game: about 28% on the first step, 7% after 10 seconds and 3% after a minute. That is why the minimum is only 4%.

Random and mirrored games have no time limit, because they go quiet by themselves. In 3,420 simulated random games on five grid sizes, from the preview box to 384 x 216, all fell below 4%. Full-screen sizes took a median of about 35 seconds and at most 79. A grid of only a few cells could stay above the minimum forever, but no real window is that small.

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

`Settings.Layouts` is the table of layout rules:

| Layout | Share | Length |
|---|---|---|
| `Random` | 35 | until quiet |
| `Mirrored` | 17 | until quiet |
| `GunBattle` | 16 | 60 seconds |
| `Fleet` | 16 | 20 seconds |
| `Seeds` | 16 | 40 seconds |

Lengths are written as seconds times `GenerationsPerSecond`, so they stay right if the speed changes. The last three need a fixed length: they never reach the minimum activity, so running until quiet would end them after 3 seconds.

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
