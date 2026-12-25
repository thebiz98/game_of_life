using System.Collections.Generic;
using System.Linq;
using GameOfLife.Core;
using Xunit;

namespace GameOfLife.Tests
{
    public class PatternsTests
    {
        [Fact]
        public void TheGunReleasesOneGliderDownAndRight()
        {
            var grid = new LifeGrid(100, 100);
            var gun = Draw(grid, Patterns.GliderGun, 5, 5);

            Run(grid, 30);
            var first = Alive(grid);
            Assert.Subset(first, gun);
            Assert.Equal(gun.Count + 5, first.Count);
            first.ExceptWith(gun);

            // A glider moves one cell diagonally every 4 generations.
            Run(grid, 60);
            Assert.Subset(Alive(grid), new HashSet<(int, int)>(first.Select(c => (c.Item1 + 15, c.Item2 + 15))));
        }

        [Theory]
        [InlineData(nameof(Patterns.LightShip), 9)]
        [InlineData(nameof(Patterns.MediumShip), 11)]
        [InlineData(nameof(Patterns.HeavyShip), 13)]
        public void ShipsMoveTwoCellsLeftEveryFourGenerations(string name, int cells)
        {
            var ship = (IReadOnlyList<string>)typeof(Patterns).GetProperty(name).GetValue(null);
            var grid = new LifeGrid(30, 20);
            var start = Draw(grid, ship, 15, 8);
            Assert.Equal(cells, start.Count);

            Run(grid, 4);

            Assert.True(Alive(grid).SetEquals(start.Select(c => (c.Item1 - 2, c.Item2))));
        }

        [Fact]
        public void SeedPatternsHaveTheirCellCounts()
        {
            Assert.Equal(5, Draw(new LifeGrid(10, 10), Patterns.RPentomino, 1, 1).Count);
            Assert.Equal(7, Draw(new LifeGrid(10, 10), Patterns.Acorn, 1, 1).Count);
        }

        private static HashSet<(int, int)> Draw(LifeGrid grid, IReadOnlyList<string> pattern, int left, int top)
        {
            for (int y = 0; y < pattern.Count; y++)
                for (int x = 0; x < pattern[y].Length; x++)
                    if (pattern[y][x] == '#')
                        grid.SetAlive(left + x, top + y, true);
            return Alive(grid);
        }

        private static HashSet<(int, int)> Alive(LifeGrid grid)
        {
            bool[] cells = GridCells.Snapshot(grid);
            return new HashSet<(int, int)>(
                Enumerable.Range(0, cells.Length).Where(i => cells[i]).Select(i => (i % grid.Width, i / grid.Width)));
        }

        private static void Run(LifeGrid grid, int generations)
        {
            for (int i = 0; i < generations; i++)
                grid.Step();
        }
    }
}
