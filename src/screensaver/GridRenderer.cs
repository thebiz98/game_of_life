using System;
using System.Drawing;
using System.Drawing.Imaging;
using GameOfLife.Core;

namespace GameOfLife.Screensaver
{
    /// <summary>Draws a LifeGrid into an off-screen bitmap the size of the window.</summary>
    public sealed class GridRenderer : IDisposable
    {
        private readonly Graphics _graphics;
        private readonly SolidBrush _live = new SolidBrush(Settings.LiveColor);
        private readonly SolidBrush _dead = new SolidBrush(Settings.BackgroundColor);

        private readonly int _cellSize;
        private readonly int _marginX;
        private readonly int _marginY;

        /// <summary>Sizes are in pixels; cellSize includes the 1 px gap.</summary>
        public GridRenderer(int width, int height, int cellSize)
        {
            if (cellSize < 2) throw new ArgumentOutOfRangeException(nameof(cellSize));

            _cellSize = cellSize;

            // A grid needs at least 3 each way; in a tiny window the extra cells are clipped.
            Columns = Math.Max(3, width / cellSize);
            Rows = Math.Max(3, height / cellSize);

            // A bitmap cannot be empty.
            width = Math.Max(1, width);
            height = Math.Max(1, height);

            _marginX = Math.Max(0, (width - Columns * cellSize) / 2);
            _marginY = Math.Max(0, (height - Rows * cellSize) / 2);

            Bitmap = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
            _graphics = Graphics.FromImage(Bitmap);
            _graphics.Clear(Settings.BackgroundColor);
        }

        public int Columns { get; }

        public int Rows { get; }

        public Bitmap Bitmap { get; }

        /// <summary>Redraws everything. The grid must be Columns by Rows.</summary>
        public void DrawAll(LifeGrid grid)
        {
            _graphics.Clear(Settings.BackgroundColor);

            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    if (grid.IsAlive(x, y))
                        DrawCell(x, y, _live);
                }
            }
        }

        /// <summary>Redraws only the cells changed by the grid's last Step.</summary>
        public void DrawChanges(LifeGrid grid)
        {
            for (int i = 0; i < grid.ChangedCount; i++)
            {
                int index = grid.GetChangedIndex(i);
                int x = index % Columns;
                int y = index / Columns;
                DrawCell(x, y, grid.IsAlive(x, y) ? _live : _dead);
            }
        }

        public void Dispose()
        {
            _graphics.Dispose();
            _live.Dispose();
            _dead.Dispose();
            Bitmap.Dispose();
        }

        private void DrawCell(int x, int y, Brush brush)
        {
            int size = _cellSize - 1; // leaves the gap
            _graphics.FillRectangle(brush, _marginX + x * _cellSize, _marginY + y * _cellSize, size, size);
        }
    }
}
