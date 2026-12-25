using System;
using System.Drawing;
using GameOfLife.Core;
using GameOfLife.Screensaver;
using Xunit;

namespace GameOfLife.Tests
{
    public class GridRendererTests
    {
        private static void AssertPixel(GridRenderer renderer, int x, int y, Color expected) =>
            Assert.Equal(expected.ToArgb(), renderer.Bitmap.GetPixel(x, y).ToArgb());

        private static void AssertSameBitmap(Bitmap expected, Bitmap actual)
        {
            Assert.Equal(expected.Size, actual.Size);
            for (int y = 0; y < expected.Height; y++)
                for (int x = 0; x < expected.Width; x++)
                    Assert.True(expected.GetPixel(x, y) == actual.GetPixel(x, y), $"Pixel {x},{y} differs.");
        }

        [Fact]
        public void GridSizeComesFromWindowAndCellSize()
        {
            using (var renderer = new GridRenderer(2560, 1440, 10))
            {
                Assert.Equal(256, renderer.Columns);
                Assert.Equal(144, renderer.Rows);
                Assert.Equal(new Size(2560, 1440), renderer.Bitmap.Size);
            }
        }

        [Fact]
        public void PixelColoursOfCellsGapsAndMargins()
        {
            // 4 x 3 cells of 10 px, with 6 px and 4 px left over: margins of 3 and 2.
            using (var renderer = new GridRenderer(46, 34, 10))
            {
                var grid = new LifeGrid(renderer.Columns, renderer.Rows);
                for (int y = 0; y < grid.Height; y++)
                    for (int x = 0; x < grid.Width; x++)
                        grid.SetAlive(x, y, true);
                grid.SetAlive(1, 1, false);

                renderer.DrawAll(grid);

                Color live = Settings.LiveColor;
                Color background = Settings.BackgroundColor;

                // The first and last live cells: 9 x 9 squares.
                AssertPixel(renderer, 3, 2, live);
                AssertPixel(renderer, 11, 10, live);
                AssertPixel(renderer, 33, 22, live);
                AssertPixel(renderer, 41, 30, live);

                // Gaps.
                AssertPixel(renderer, 12, 2, background);
                AssertPixel(renderer, 3, 11, background);
                AssertPixel(renderer, 42, 30, background);

                // The dead cell at (1, 1).
                AssertPixel(renderer, 13, 12, background);
                AssertPixel(renderer, 21, 20, background);

                // Margins.
                AssertPixel(renderer, 2, 2, background);
                AssertPixel(renderer, 3, 1, background);
                AssertPixel(renderer, 43, 30, background);
                AssertPixel(renderer, 41, 32, background);
                AssertPixel(renderer, 0, 0, background);
                AssertPixel(renderer, 45, 33, background);
            }
        }

        [Fact]
        public void DrawChangesMatchesDrawAll()
        {
            using (var incremental = new GridRenderer(125, 97, 5))
            {
                var grid = new LifeGrid(incremental.Columns, incremental.Rows);
                grid.Randomize(new Random(1), 0.3);
                incremental.DrawAll(grid);

                for (int generation = 0; generation < 8; generation++)
                {
                    grid.Step();
                    incremental.DrawChanges(grid);

                    using (var fresh = new GridRenderer(125, 97, 5))
                    {
                        fresh.DrawAll(grid);
                        AssertSameBitmap(fresh.Bitmap, incremental.Bitmap);
                    }
                }
            }
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(5, 40)]
        [InlineData(29, 29)]
        public void TinyWindowsStillHaveAUsableGrid(int width, int height)
        {
            using (var renderer = new GridRenderer(width, height, 10))
            {
                Assert.True(renderer.Columns >= 3);
                Assert.True(renderer.Rows >= 3);

                var grid = new LifeGrid(renderer.Columns, renderer.Rows);
                grid.Randomize(new Random(1), 0.5);
                renderer.DrawAll(grid);
                grid.Step();
                renderer.DrawChanges(grid);
            }
        }
    }
}
