using GameOfLife.Core;

namespace GameOfLife.Tests
{
    internal static class GridCells
    {
        // Every cell, row by row, for comparing grids.
        public static bool[] Snapshot(LifeGrid grid)
        {
            var cells = new bool[grid.Width * grid.Height];
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    cells[y * grid.Width + x] = grid.IsAlive(x, y);
            return cells;
        }
    }
}
