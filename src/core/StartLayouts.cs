using System;
using System.Collections.Generic;

namespace GameOfLife.Core
{
    /// <summary>How a game starts. All but Random are designed layouts.</summary>
    public enum StartLayout { Random, Mirrored, GunBattle, Fleet, Seeds }

    /// <summary>Chooses start layouts and places them on a grid.</summary>
    public class StartLayouts
    {
        // The smallest grid, as long and short side, that holds every layout.
        private const int MinLongSide = 100;
        private const int MinShortSide = 50;

        private static readonly StartLayout[] LargeGrid =
            { StartLayout.Mirrored, StartLayout.GunBattle, StartLayout.Fleet, StartLayout.Seeds };
        private static readonly StartLayout[] SmallGrid = { StartLayout.Mirrored };

        private readonly Random _random;
        private readonly double _density;
        private readonly double _randomShare;
        private StartLayout _lastDesigned = StartLayout.Random; // Random until there is one

        public StartLayouts(Random random, double density, double randomShare)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            // Written this way round so that NaN is rejected too.
            if (!(density >= 0 && density <= 1)) throw new ArgumentOutOfRangeException(nameof(density));
            if (!(randomShare >= 0 && randomShare <= 1)) throw new ArgumentOutOfRangeException(nameof(randomShare));

            _random = random;
            _density = density;
            _randomShare = randomShare;
        }

        /// <summary>Picks the layout for the next game.</summary>
        public StartLayout Choose(int width, int height)
        {
            if (_random.NextDouble() < _randomShare) return StartLayout.Random;

            StartLayout[] fitting = Fits(width, height) ? LargeGrid : SmallGrid;
            int last = Array.IndexOf(fitting, _lastDesigned);
            int pick;
            if (last < 0 || fitting.Length == 1)
            {
                pick = _random.Next(fitting.Length);
            }
            else
            {
                // Pick from the others, skipping over the last one.
                pick = _random.Next(fitting.Length - 1);
                if (pick >= last) pick++;
            }

            _lastDesigned = fitting[pick];
            return _lastDesigned;
        }

        /// <summary>Replaces the whole grid with the layout.</summary>
        public void Place(LifeGrid grid, StartLayout layout)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));

            switch (layout)
            {
                case StartLayout.Random:
                    grid.Randomize(_random, _density);
                    return;
                case StartLayout.Mirrored:
                    PlaceMirrored(grid);
                    return;
                case StartLayout.GunBattle:
                case StartLayout.Fleet:
                case StartLayout.Seeds:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(layout));
            }

            if (!Fits(grid.Width, grid.Height))
                throw new ArgumentException("The grid is too small for this layout.", nameof(grid));

            grid.Clear();
            if (layout == StartLayout.GunBattle) PlaceGunBattle(grid);
            else if (layout == StartLayout.Fleet) PlaceFleet(grid);
            else PlaceSeeds(grid);
        }

        /// <summary>Fixed length of the game, or 0 to run until it goes quiet.</summary>
        public static int RunGenerations(StartLayout layout)
        {
            switch (layout)
            {
                case StartLayout.GunBattle: return 600;
                case StartLayout.Fleet: return 200;
                case StartLayout.Seeds: return 400;
                default: return 0;
            }
        }

        private static bool Fits(int width, int height) =>
            Math.Max(width, height) >= MinLongSide && Math.Min(width, height) >= MinShortSide;

        private void PlaceMirrored(LifeGrid grid)
        {
            grid.Clear(); // SetAlive alone would leave the changed list as it was
            bool topBottom = _random.Next(2) == 0;
            int width = grid.Width;
            int height = grid.Height;

            // Fill one half or quarter, including any middle line, and copy it across.
            int rows = topBottom ? (height + 1) / 2 : height;
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < (width + 1) / 2; x++)
                {
                    bool alive = _random.NextDouble() < _density;
                    grid.SetAlive(x, y, alive);
                    grid.SetAlive(width - 1 - x, y, alive);
                    if (topBottom)
                    {
                        grid.SetAlive(x, height - 1 - y, alive);
                        grid.SetAlive(width - 1 - x, height - 1 - y, alive);
                    }
                }
            }
        }

        // The layouts below are planned in landscape; Stamp turns them for a tall grid.

        private void PlaceGunBattle(LifeGrid grid)
        {
            int w = Math.Max(grid.Width, grid.Height);
            int h = Math.Min(grid.Width, grid.Height);
            IReadOnlyList<string> gun = Patterns.GliderGun;
            int length = gun[0].Length;

            // Corner guns, all firing towards the centre.
            Stamp(grid, gun, Margin(), Margin(), false, false);
            Stamp(grid, gun, w - length - Margin(), Margin(), true, false);
            Stamp(grid, gun, Margin(), h - gun.Count - Margin(), false, true);
            Stamp(grid, gun, w - length - Margin(), h - gun.Count - Margin(), true, true);

            if (w < 184) return;

            // Guns either side of the middle, firing away from it.
            Stamp(grid, gun, w / 2 - 44 + Shift(5), Margin(), true, false);
            Stamp(grid, gun, w / 2 + 4 + Shift(5), Margin(), false, false);
            Stamp(grid, gun, w / 2 - 44 + Shift(5), h - gun.Count - Margin(), true, true);
            Stamp(grid, gun, w / 2 + 4 + Shift(5), h - gun.Count - Margin(), false, true);
        }

        // A gun's distance from the edge.
        private int Margin() => 4 + Shift(5);

        // From 0 to max, both included.
        private int Shift(int max) => _random.Next(max + 1);

        private void PlaceFleet(LifeGrid grid)
        {
            int w = Math.Max(grid.Width, grid.Height);
            int h = Math.Min(grid.Width, grid.Height);

            for (int y = 2; y + 8 < h; y += 9)
            {
                for (int x = 2; x + 12 <= w / 2; x += 16)
                {
                    // Flipped, a ship heads right.
                    IReadOnlyList<string> ship = RandomShip();
                    Stamp(grid, ship, x + Shift(4), y + Shift(2), true, false);

                    ship = RandomShip();
                    Stamp(grid, ship, w - x - ship[0].Length - Shift(4), y + Shift(2), false, false);
                }
            }
        }

        private IReadOnlyList<string> RandomShip()
        {
            switch (_random.Next(3))
            {
                case 0: return Patterns.LightShip;
                case 1: return Patterns.MediumShip;
                default: return Patterns.HeavyShip;
            }
        }

        private void PlaceSeeds(LifeGrid grid)
        {
            int w = Math.Max(grid.Width, grid.Height);
            int h = Math.Min(grid.Width, grid.Height);
            int count = Math.Min(Math.Max((w * h + 1850) / 3700, 3), w / 16);

            for (int i = 0; i < count; i++)
            {
                IReadOnlyList<string> seed = _random.Next(2) == 0 ? Patterns.RPentomino : Patterns.Acorn;
                int centre = (2 * i + 1) * w / (2 * count); // of the i-th strip
                int left = centre - seed[0].Length / 2 + Shift(8) - 4;
                int top = h / 4 + _random.Next(h / 2);
                Stamp(grid, seed, left, top, _random.Next(2) == 0, _random.Next(2) == 0);
            }
        }

        // Draws the pattern with its top left at (left, top) in landscape coordinates.
        private static void Stamp(
            LifeGrid grid, IReadOnlyList<string> pattern, int left, int top, bool flipX, bool flipY)
        {
            bool portrait = grid.Height > grid.Width;
            for (int row = 0; row < pattern.Count; row++)
            {
                for (int column = 0; column < pattern[row].Length; column++)
                {
                    if (pattern[row][column] != '#') continue;

                    int x = left + (flipX ? pattern[row].Length - 1 - column : column);
                    int y = top + (flipY ? pattern.Count - 1 - row : row);
                    grid.SetAlive(portrait ? y : x, portrait ? x : y, true);
                }
            }
        }
    }
}
