using System;
using System.Collections.Generic;
using System.Linq;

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

        private readonly Random _random;
        private readonly double _density;
        private readonly LayoutRule[] _rules;
        private readonly long _totalShare;
        private StartLayout _lastDesigned = StartLayout.Random; // Random until there is one

        public StartLayouts(Random random, double density, IReadOnlyList<LayoutRule> rules)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            // Written this way round so that NaN is rejected too.
            if (!(density >= 0 && density <= 1)) throw new ArgumentOutOfRangeException(nameof(density));
            if (rules == null) throw new ArgumentNullException(nameof(rules));

            _random = random;
            _density = density;
            _rules = rules.ToArray(); // a copy, so later changes to the list have no effect

            var listed = new HashSet<StartLayout>();
            foreach (LayoutRule rule in _rules)
            {
                if (rule == null) throw new ArgumentException("A rule is null.", nameof(rules));
                if (!listed.Add(rule.Layout))
                    throw new ArgumentException("A layout is listed twice.", nameof(rules));
                _totalShare += rule.Share;
            }
            if (_totalShare == 0) throw new ArgumentException("The shares add up to 0.", nameof(rules));
        }

        /// <summary>Picks the layout for the next game.</summary>
        public StartLayout Choose(int width, int height)
        {
            // Random has exactly its share of all games, whatever the grid size.
            if (_random.NextDouble() * _totalShare < Find(StartLayout.Random)?.Share) return StartLayout.Random;

            bool large = Fits(width, height);
            List<LayoutRule> designed = _rules
                .Where(r => r.Layout != StartLayout.Random && r.Share > 0 &&
                    (large || r.Layout == StartLayout.Mirrored))
                .ToList();
            if (designed.Count == 0) return StartLayout.Random;
            if (designed.Count > 1) designed.RemoveAll(r => r.Layout == _lastDesigned);

            // Each takes a stretch as long as its share; see which one the ticket lands in.
            double ticket = _random.NextDouble() * designed.Sum(r => (long)r.Share);
            _lastDesigned = designed.First(r => (ticket -= r.Share) < 0).Layout;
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
        public int RunGenerations(StartLayout layout) => Find(layout)?.Generations ?? 0;

        // Null if the layout is not listed.
        private LayoutRule Find(StartLayout layout) => Array.Find(_rules, r => r.Layout == layout);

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
