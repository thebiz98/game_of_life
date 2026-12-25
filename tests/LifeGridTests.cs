using System;
using GameOfLife.Core;
using Xunit;

namespace GameOfLife.Tests
{
    public class LifeGridTests
    {
        [Theory]
        [InlineData(2, 3)]
        [InlineData(3, 2)]
        [InlineData(0, 10)]
        [InlineData(10, -1)]
        public void ConstructorRejectsSmallSizes(int width, int height)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LifeGrid(width, height));
        }

        [Fact]
        public void NewGridIsDeadAndUnchanged()
        {
            var grid = new LifeGrid(3, 3);

            Assert.Equal(3, grid.Width);
            Assert.Equal(3, grid.Height);
            Assert.Equal(0, grid.ChangedCount);
            Assert.Equal(0, CountAlive(grid));
        }

        [Fact]
        public void SetAliveSetsOneCellWithoutMarkingItChanged()
        {
            var grid = new LifeGrid(7, 4);

            grid.SetAlive(6, 2, true);

            Assert.True(grid.IsAlive(6, 2));
            Assert.Equal(1, CountAlive(grid));
            Assert.Equal(0, grid.ChangedCount);

            grid.SetAlive(6, 2, false);

            Assert.Equal(0, CountAlive(grid));
        }

        [Theory]
        [InlineData(0.0, 0)]
        [InlineData(1.0, 11 * 6)]
        public void RandomizeHonoursExtremeDensities(double density, int alive)
        {
            var grid = new LifeGrid(11, 6);
            grid.Randomize(new Random(1), 0.5);

            grid.Randomize(new Random(2), density);

            Assert.Equal(alive, CountAlive(grid));
        }

        [Fact]
        public void RandomizeWithTheSameSeedGivesTheSameGrid()
        {
            var a = RandomGrid(20, 13, 42);
            var b = RandomGrid(20, 13, 42);

            Assert.Equal(Snapshot(a), Snapshot(b));
        }

        [Fact]
        public void RandomizeClearsTheChangedList()
        {
            var grid = RandomGrid(20, 13, 3);
            grid.Step();
            Assert.NotEqual(0, grid.ChangedCount);

            grid.Randomize(new Random(4), 0.3);

            Assert.Equal(0, grid.ChangedCount);
        }

        [Fact]
        public void ChangedCellsMatchTheDifferenceMadeByStep()
        {
            var grid = RandomGrid(31, 17, 5);

            for (int generation = 0; generation < 10; generation++)
            {
                bool[] before = Snapshot(grid);
                grid.Step();
                bool[] after = Snapshot(grid);

                var reported = new bool[before.Length];
                for (int i = 0; i < grid.ChangedCount; i++)
                {
                    int index = grid.GetChangedIndex(i);
                    Assert.False(reported[index], "Cell reported twice.");
                    reported[index] = true;
                }

                for (int i = 0; i < before.Length; i++)
                    Assert.Equal(before[i] != after[i], reported[i]);
            }
        }

        [Fact]
        public void EqualGridsHaveEqualHashes()
        {
            Assert.Equal(RandomGrid(15, 9, 8).ComputeHash(), RandomGrid(15, 9, 8).ComputeHash());
        }

        [Fact]
        public void ChangingACellChangesTheHash()
        {
            var grid = RandomGrid(15, 9, 8);
            ulong original = grid.ComputeHash();

            grid.SetAlive(14, 8, !grid.IsAlive(14, 8));

            Assert.NotEqual(original, grid.ComputeHash());
        }

        [Theory]
        [InlineData(3, 3, 1)]
        [InlineData(3, 11, 2)]
        [InlineData(13, 3, 3)]
        [InlineData(19, 8, 4)]
        [InlineData(24, 37, 5)]
        public void StepMatchesASimpleReference(int width, int height, int seed)
        {
            var grid = RandomGrid(width, height, seed);
            bool[] reference = Snapshot(grid);

            for (int generation = 0; generation < 12; generation++)
            {
                grid.Step();
                reference = ReferenceStep(reference, width, height);

                Assert.Equal(reference, Snapshot(grid));
            }
        }

        private static LifeGrid RandomGrid(int width, int height, int seed)
        {
            var grid = new LifeGrid(width, height);
            grid.Randomize(new Random(seed), 0.35);
            return grid;
        }

        // The rules written as plainly as possible, to check the faster version against.
        private static bool[] ReferenceStep(bool[] cells, int width, int height)
        {
            var next = new bool[cells.Length];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int neighbours = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if ((dx != 0 || dy != 0) && cells[(y + dy + height) % height * width + (x + dx + width) % width])
                                neighbours++;

                    next[y * width + x] = neighbours == 3 || (neighbours == 2 && cells[y * width + x]);
                }
            }
            return next;
        }

        private static bool[] Snapshot(LifeGrid grid)
        {
            var cells = new bool[grid.Width * grid.Height];
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    cells[y * grid.Width + x] = grid.IsAlive(x, y);
            return cells;
        }

        private static int CountAlive(LifeGrid grid)
        {
            int count = 0;
            foreach (bool alive in Snapshot(grid))
                if (alive) count++;
            return count;
        }
    }
}
