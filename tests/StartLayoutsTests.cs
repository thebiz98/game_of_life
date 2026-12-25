using System;
using System.Collections.Generic;
using System.Linq;
using GameOfLife.Core;
using GameOfLife.Screensaver;
using Xunit;

namespace GameOfLife.Tests
{
    public class StartLayoutsTests
    {
        private static readonly StartLayout[] All = (StartLayout[])Enum.GetValues(typeof(StartLayout));

        public static IEnumerable<object[]> LargeSizes => new[]
        {
            // width, height, number of seeds
            new object[] { 256, 144, 10 },
            new object[] { 144, 256, 10 },
            new object[] { 192, 108, 6 },
            new object[] { 183, 100, 5 },
            new object[] { 184, 100, 5 },
            new object[] { 100, 50, 3 },
            new object[] { 50, 100, 3 },
            new object[] { 384, 216, 22 },
            new object[] { 512, 288, 32 },
            new object[] { 344, 144, 13 },
        };

        [Fact]
        public void ConstructorRejectsBadArguments()
        {
            Assert.Throws<ArgumentNullException>(() => new StartLayouts(null, 0.5, Rules.Typical));
            Assert.Throws<ArgumentNullException>(() => new StartLayouts(new Random(1), 0.5, null));

            foreach (double bad in new[] { -0.1, 1.1, double.NaN })
                Assert.Throws<ArgumentOutOfRangeException>(() => new StartLayouts(new Random(1), bad, Rules.Typical));
        }

        [Fact]
        public void ConstructorRejectsBadRules()
        {
            var fleet = new LayoutRule(StartLayout.Fleet, 1, 0);
            var bad = new[]
            {
                new LayoutRule[] { fleet, null },
                new[] { fleet, new LayoutRule(StartLayout.Fleet, 2, 5) },
                new[] { fleet, new LayoutRule(StartLayout.Fleet, 0, 0) },
                new LayoutRule[0],
                Rules.Shares(0, 0, 0, 0, 0),
            };

            foreach (LayoutRule[] rules in bad)
                Assert.Throws<ArgumentException>(() => new StartLayouts(new Random(1), 0.5, rules));
        }

        [Fact]
        public void ALayoutRuleKeepsItsValuesAndRejectsNegativeOnes()
        {
            var rule = new LayoutRule(StartLayout.Seeds, 3, 7);
            Assert.Equal((StartLayout.Seeds, 3, 7), (rule.Layout, rule.Share, rule.Generations));
            new LayoutRule(StartLayout.Random, 0, 0);

            Assert.Throws<ArgumentOutOfRangeException>(() => new LayoutRule(StartLayout.Random, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new LayoutRule(StartLayout.Random, 0, -1));
        }

        // Shares and lengths are there to be tuned, so no values are checked.
        [Fact]
        public void TheSettingsTableListsEveryLayoutOnce()
        {
            Assert.Equal(All, Settings.Layouts.Select(r => r.Layout).OrderBy(l => l));
            new StartLayouts(new Random(1), Settings.StartingDensity, Settings.Layouts);
            Assert.Throws<NotSupportedException>(
                () => ((IList<LayoutRule>)Settings.Layouts)[0] = new LayoutRule(StartLayout.Random, 1, 0));
        }

        [Fact]
        public void RunGenerationsComesFromTheRules()
        {
            var layouts = new StartLayouts(new Random(1), 0.25, new[]
            {
                new LayoutRule(StartLayout.Random, 1, 11),
                new LayoutRule(StartLayout.Fleet, 0, 22),
                new LayoutRule(StartLayout.Seeds, 1, 0),
            });

            Assert.Equal(11, layouts.RunGenerations(StartLayout.Random));
            Assert.Equal(22, layouts.RunGenerations(StartLayout.Fleet));
            Assert.Equal(0, layouts.RunGenerations(StartLayout.Seeds));
            Assert.Equal(0, layouts.RunGenerations(StartLayout.GunBattle)); // not listed
        }

        [Fact]
        public void ChangingTheListAfterwardsHasNoEffect()
        {
            var rules = new List<LayoutRule> { new LayoutRule(StartLayout.Fleet, 1, 5) };
            var layouts = new StartLayouts(new Random(1), 0.25, rules);

            rules[0] = new LayoutRule(StartLayout.Seeds, 1, 9);
            rules.Add(new LayoutRule(StartLayout.Random, 1000, 0));

            Assert.All(Picks(layouts, 256, 144, 100), p => Assert.Equal(StartLayout.Fleet, p));
            Assert.Equal(5, layouts.RunGenerations(StartLayout.Fleet));
        }

        [Theory]
        [InlineData(256, 144, 35, 65)]
        [InlineData(256, 144, 3, 4)]
        [InlineData(256, 144, 500, 200)]
        [InlineData(50, 37, 35, 65)]
        [InlineData(50, 37, 3, 4)]
        public void RandomGetsItsShareOfGames(int width, int height, int random, int others)
        {
            // Mirrored takes a quarter of the rest, or all of it on a small grid.
            var rules = Rules.Shares(random, others - 3 * (others / 4), others / 4, others / 4, others / 4);
            var picks = Picks(new StartLayouts(new Random(1), 0.25, rules), width, height, 20000);

            double expected = random / (double)(random + others);
            Assert.InRange(picks.Count(p => p == StartLayout.Random) / 20000.0, expected - 0.015, expected + 0.015);
        }

        [Fact]
        public void SharesTooLargeToAddAsIntsStillWork()
        {
            int max = int.MaxValue;
            var layouts = new StartLayouts(new Random(1), 0.25, Rules.Shares(max, max, max, max, max));
            var picks = Picks(layouts, 256, 144, 20000);

            foreach (StartLayout layout in All)
                Assert.InRange(picks.Count(p => p == layout) / 20000.0, 0.18, 0.22);
        }

        [Fact]
        public void UnlistedAndZeroShareLayoutsAreNeverChosen()
        {
            var rules = new[]
            {
                new LayoutRule(StartLayout.Mirrored, 1, 0),
                new LayoutRule(StartLayout.GunBattle, 0, 0),
                new LayoutRule(StartLayout.Seeds, 1, 0),
            };
            var picks = Picks(new StartLayouts(new Random(2), 0.25, rules), 256, 144, 1000);

            Assert.Equal(new[] { StartLayout.Mirrored, StartLayout.Seeds }, picks.Distinct().OrderBy(p => p));
        }

        [Fact]
        public void RandomWithAllTheShareIsTheOnlyPick()
        {
            Assert.All(Picks(new StartLayouts(new Random(3), 0.25, Rules.Shares(1, 0, 0, 0, 0)), 256, 144, 500),
                p => Assert.Equal(StartLayout.Random, p));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(28)]
        public void DesignedLayoutsNeverRepeatAndAppearEquallyOften(int randomShare)
        {
            var rules = Rules.Shares(randomShare, 13, 13, 13, 13);
            var designed = Picks(new StartLayouts(new Random(4), 0.25, rules), 256, 144, 20000)
                .Where(p => p != StartLayout.Random).ToList();

            for (int i = 1; i < designed.Count; i++)
                Assert.NotEqual(designed[i - 1], designed[i]);

            foreach (StartLayout layout in All.Where(l => l != StartLayout.Random))
                Assert.InRange(designed.Count(p => p == layout) / (double)designed.Count, 0.23, 0.27);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void ALargerShareComesUpMoreOften(int randomShare)
        {
            var rules = Rules.Shares(randomShare, 1, 2, 3, 6);
            var designed = Picks(new StartLayouts(new Random(11), 0.25, rules), 256, 144, 60000)
                .Where(p => p != StartLayout.Random).ToList();

            for (int i = 1; i < designed.Count; i++)
                Assert.NotEqual(designed[i - 1], designed[i]);

            // Without repeats, the long-run frequency goes as share x (total - share): 11, 20, 27 and 36.
            var expected = new[] { 11, 20, 27, 36 };
            for (int i = 0; i < 4; i++)
            {
                double frequency = designed.Count(p => p == All[i + 1]) / (double)designed.Count;
                Assert.InRange(frequency, expected[i] / 94.0 - 0.015, expected[i] / 94.0 + 0.015);
            }
        }

        [Fact]
        public void TheFirstPickFollowsTheSharesExactly()
        {
            var random = new Random(12);
            var shares = new[] { 1, 2, 3, 4, 10 };
            var rules = Rules.Shares(shares[0], shares[1], shares[2], shares[3], shares[4]);
            var picks = Enumerable.Range(0, 20000)
                .Select(_ => new StartLayouts(random, 0.25, rules).Choose(256, 144)).ToList();

            foreach (StartLayout layout in All)
            {
                double expected = shares[(int)layout] / 20.0;
                Assert.InRange(picks.Count(p => p == layout) / 20000.0, expected - 0.012, expected + 0.012);
            }
        }

        [Fact]
        public void ASingleDesignedLayoutRepeats()
        {
            var alone = Rules.Shares(0, 0, 0, 1, 0);
            Assert.All(Picks(new StartLayouts(new Random(13), 0.25, alone), 256, 144, 500),
                p => Assert.Equal(StartLayout.Fleet, p));

            var withRandom = Rules.Shares(1, 0, 0, 1, 0);
            var picks = Picks(new StartLayouts(new Random(13), 0.25, withRandom), 256, 144, 500);
            Assert.Contains(Enumerable.Range(1, picks.Count - 1),
                i => picks[i] == StartLayout.Fleet && picks[i - 1] == StartLayout.Fleet);
        }

        [Fact]
        public void TwoDesignedLayoutsAlternate()
        {
            var rules = Rules.Shares(0, 0, 9, 0, 1);
            var picks = Picks(new StartLayouts(new Random(14), 0.25, rules), 256, 144, 500);

            Assert.Equal(new[] { StartLayout.GunBattle, StartLayout.Seeds }, picks.Distinct().OrderBy(p => p));
            for (int i = 1; i < picks.Count; i++)
                Assert.NotEqual(picks[i - 1], picks[i]);
        }

        [Fact]
        public void RandomIsUsedWhenNoDesignedLayoutCanTakePart()
        {
            var rules = Rules.Shares(0, 0, 1, 0, 0);

            Assert.All(Picks(new StartLayouts(new Random(15), 0.25, rules), 50, 37, 100),
                p => Assert.Equal(StartLayout.Random, p));
            Assert.All(Picks(new StartLayouts(new Random(15), 0.25, rules), 256, 144, 100),
                p => Assert.Equal(StartLayout.GunBattle, p));
        }

        [Theory]
        [InlineData(99, 50)]
        [InlineData(100, 49)]
        [InlineData(49, 100)]
        [InlineData(50, 37)]
        public void SmallGridsOnlyGetRandomAndMirrored(int width, int height)
        {
            var picks = Picks(new StartLayouts(new Random(5), 0.25, Rules.Typical), width, height, 500);

            Assert.Equal(new[] { StartLayout.Random, StartLayout.Mirrored }, picks.Distinct().OrderBy(p => p));
            Assert.Contains(Enumerable.Range(1, picks.Count - 1),
                i => picks[i] == StartLayout.Mirrored && picks[i - 1] == StartLayout.Mirrored);
        }

        [Theory]
        [InlineData(100, 50)]
        [InlineData(50, 100)]
        public void TheSmallestLargeGridGetsEveryLayout(int width, int height)
        {
            var picks = Picks(new StartLayouts(new Random(6), 0.25, Rules.Typical), width, height, 500);

            Assert.Equal(All, picks.Distinct().OrderBy(p => p));
        }

        [Theory]
        [InlineData(40, 24)]
        [InlineData(41, 25)]
        public void MirroredGridsStaySymmetric(int width, int height)
        {
            int both = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var grid = new LifeGrid(width, height);
                new StartLayouts(new Random(seed), 0.25, Rules.DesignedOnly).Place(grid, StartLayout.Mirrored);
                Assert.True(IsLeftRightSymmetric(grid));
                bool topBottom = IsTopBottomSymmetric(grid);
                if (topBottom) both++;

                for (int step = 0; step < 50; step++)
                    grid.Step();

                Assert.True(IsLeftRightSymmetric(grid));
                if (topBottom) Assert.True(IsTopBottomSymmetric(grid));
            }
            Assert.InRange(both, 8, 32);
        }

        [Theory]
        [MemberData(nameof(LargeSizes))]
        public void EveryLayoutReplacesTheGrid(int width, int height, int seeds)
        {
            var grid = new LifeGrid(width, height);
            for (int seed = 0; seed < 8; seed++)
            {
                var layouts = new StartLayouts(new Random(seed), 0.25, Rules.Typical);
                foreach (StartLayout layout in All)
                {
                    FillAndStep(grid);
                    layouts.Place(grid, layout);

                    Assert.Equal(0, grid.ChangedCount);
                    // Not empty, and far fewer than the full grid left behind, so the old cells went.
                    Assert.InRange(GridCells.Snapshot(grid).Count(alive => alive), 1, width * height / 2);
                }

                CheckGunBattle(layouts, grid, seed < 2);
                CheckFleet(layouts, grid);
                CheckSeeds(layouts, grid, seeds);
            }
        }

        [Fact]
        public void DesignedLayoutsFitRandomSizes()
        {
            var sizes = new Random(8);
            for (int round = 0; round < 100; round++)
            {
                int longSide = sizes.Next(100, 500);
                int shortSide = sizes.Next(50, Math.Min(longSide, 300) + 1);
                bool portrait = sizes.Next(2) == 0;
                var grid = new LifeGrid(portrait ? shortSide : longSide, portrait ? longSide : shortSide);
                var layouts = new StartLayouts(sizes, 0.25, Rules.Typical);

                CheckGunBattle(layouts, grid, round % 5 == 0);
                CheckFleet(layouts, grid);
                CheckSeeds(layouts, grid, Math.Min(Math.Max((int)Math.Round(longSide * shortSide / 3700.0), 3), longSide / 16));
            }
        }

        [Fact]
        public void TheSameSeedGivesTheSameGridAndChoices()
        {
            Assert.Equal(
                Picks(new StartLayouts(new Random(9), 0.25, Rules.Typical), 256, 144, 100),
                Picks(new StartLayouts(new Random(9), 0.25, Rules.Typical), 256, 144, 100));

            foreach (StartLayout layout in All)
            {
                var a = new LifeGrid(200, 120);
                var b = new LifeGrid(200, 120);
                new StartLayouts(new Random(10), 0.25, Rules.Typical).Place(a, layout);
                new StartLayouts(new Random(10), 0.25, Rules.Typical).Place(b, layout);
                Assert.Equal(GridCells.Snapshot(a), GridCells.Snapshot(b));
            }
        }

        [Fact]
        public void TheSmallestGridTakesRandomAndMirrored()
        {
            var grid = new LifeGrid(3, 3);
            var layouts = new StartLayouts(new Random(1), 1.0, Rules.DesignedOnly);

            foreach (StartLayout layout in new[] { StartLayout.Random, StartLayout.Mirrored })
            {
                grid.Clear();
                layouts.Place(grid, layout);
                Assert.All(GridCells.Snapshot(grid), Assert.True);
            }
            Assert.Throws<ArgumentException>(() => layouts.Place(grid, StartLayout.Fleet));
        }

        private static List<StartLayout> Picks(StartLayouts layouts, int width, int height, int count) =>
            Enumerable.Range(0, count).Select(_ => layouts.Choose(width, height)).ToList();

        // Leaves a full grid with a non-zero changed count.
        private static void FillAndStep(LifeGrid grid)
        {
            grid.Randomize(new Random(1), 0.5);
            grid.Step();
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    grid.SetAlive(x, y, true);
        }

        private static void CheckGunBattle(StartLayouts layouts, LifeGrid grid, bool run)
        {
            layouts.Place(grid, StartLayout.GunBattle);
            var cells = Landscape(grid);
            int w = Math.Max(grid.Width, grid.Height);
            int h = Math.Min(grid.Width, grid.Height);
            int guns = w >= 184 ? 8 : 4;
            int perGun = Patterns.GliderGun.Sum(row => row.Count(c => c == '#'));
            Assert.Equal(guns * perGun, cells.Count);

            // Each zone along the long side holds one gun, turned the right way.
            var zones = new List<(int From, int To, bool FlipX)>
            {
                (0, 45, false),
                (w - 45, w, true),
            };
            if (guns == 8)
            {
                zones.Add((w / 2 - 44, w / 2 - 3, true));
                zones.Add((w / 2 + 4, w / 2 + 45, false));
            }

            foreach (var zone in zones)
            {
                foreach (bool bottom in new[] { false, true })
                {
                    var gun = cells.Where(c => c.Item1 >= zone.From && c.Item1 < zone.To && c.Item2 >= h / 2 == bottom)
                        .ToList();
                    Assert.Equal(perGun, gun.Count);
                    AssertShape(Patterns.GliderGun, gun, zone.FlipX, bottom);

                    int fromEdge = bottom ? h - 1 - gun.Max(c => c.Item2) : gun.Min(c => c.Item2);
                    Assert.InRange(fromEdge, 4, 9);
                }
            }
            Assert.InRange(cells.Min(c => c.Item1), 4, 9);
            Assert.InRange(w - 1 - cells.Max(c => c.Item1), 4, 9);

            if (!run) return; // stepping the big grids is slow

            // After one period every gun is whole and has let one glider go.
            var start = GridCells.Snapshot(grid);
            for (int step = 0; step < 30; step++)
                grid.Step();
            var after = GridCells.Snapshot(grid);
            Assert.DoesNotContain(Enumerable.Range(0, start.Length), i => start[i] && !after[i]);
            Assert.Equal(guns * (perGun + 5), after.Count(alive => alive));
        }

        private static void CheckFleet(StartLayouts layouts, LifeGrid grid)
        {
            layouts.Place(grid, StartLayout.Fleet);
            var cells = Landscape(grid);
            int w = Math.Max(grid.Width, grid.Height);
            int h = Math.Min(grid.Width, grid.Height);
            var ships = new[] { Patterns.LightShip, Patterns.MediumShip, Patterns.HeavyShip };
            int counted = 0;
            // By 16 x 9 block, counted from the nearer end; each block holds at most one slot.
            var blocks = cells.ToLookup(c =>
                (c.Item1 >= w / 2, ((c.Item1 >= w / 2 ? w - 1 - c.Item1 : c.Item1) - 2) / 16, (c.Item2 - 2) / 9));

            for (int y = 2; y + 8 < h; y += 9)
            {
                for (int x = 2; x + 12 <= w / 2; x += 16)
                {
                    foreach (bool rightHalf in new[] { false, true })
                    {
                        int from = rightHalf ? w - x - 12 : x;
                        var slot = blocks[(rightHalf, (x - 2) / 16, (y - 2) / 9)].ToList();
                        Assert.All(slot, c => Assert.InRange(c.Item1, from, from + 11));
                        counted += slot.Count;

                        // Heading right in the left half, and left in the right half.
                        var ship = ships.Single(s => s.Sum(row => row.Count(c => c == '#')) == slot.Count);
                        AssertShape(ship, slot, !rightHalf, false);
                    }
                }
            }
            Assert.Equal(cells.Count, counted);
        }

        private static void CheckSeeds(StartLayouts layouts, LifeGrid grid, int seeds)
        {
            layouts.Place(grid, StartLayout.Seeds);
            var cells = Landscape(grid);
            int w = Math.Max(grid.Width, grid.Height);
            int h = Math.Min(grid.Width, grid.Height);

            Assert.All(cells, c => Assert.InRange(c.Item2, h / 4, h / 4 + h / 2 + 2));
            for (int i = 0; i < seeds; i++)
            {
                int inStrip = cells.Count(c => c.Item1 >= i * w / seeds && c.Item1 < (i + 1) * w / seeds);
                Assert.True(inStrip == 5 || inStrip == 7, $"{inStrip} cells in strip {i} of {w}x{h}.");
            }
        }

        // The live cells, with x along the long side.
        private static List<(int, int)> Landscape(LifeGrid grid)
        {
            bool portrait = grid.Height > grid.Width;
            var cells = new List<(int, int)>();
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    if (grid.IsAlive(x, y))
                        cells.Add(portrait ? (y, x) : (x, y));
            return cells;
        }

        private static void AssertShape(IReadOnlyList<string> pattern, List<(int, int)> cells, bool flipX, bool flipY)
        {
            int left = cells.Min(c => c.Item1);
            int top = cells.Min(c => c.Item2);
            var actual = new HashSet<(int, int)>(cells.Select(c => (c.Item1 - left, c.Item2 - top)));

            var expected = new HashSet<(int, int)>();
            for (int y = 0; y < pattern.Count; y++)
                for (int x = 0; x < pattern[y].Length; x++)
                    if (pattern[y][x] == '#')
                        expected.Add((flipX ? pattern[y].Length - 1 - x : x, flipY ? pattern.Count - 1 - y : y));

            Assert.True(expected.SetEquals(actual), "Unexpected shape.");
        }

        private static bool IsLeftRightSymmetric(LifeGrid grid) =>
            Enumerable.Range(0, grid.Height).All(y =>
                Enumerable.Range(0, grid.Width).All(x => grid.IsAlive(x, y) == grid.IsAlive(grid.Width - 1 - x, y)));

        private static bool IsTopBottomSymmetric(LifeGrid grid) =>
            Enumerable.Range(0, grid.Height).All(y =>
                Enumerable.Range(0, grid.Width).All(x => grid.IsAlive(x, y) == grid.IsAlive(x, grid.Height - 1 - y)));
    }
}
