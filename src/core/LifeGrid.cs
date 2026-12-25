using System;

namespace GameOfLife.Core
{
    /// <summary>Conway's Game of Life on a grid whose edges wrap.</summary>
    public class LifeGrid
    {
        // Cells are stored row by row, 1 for alive and 0 for dead.
        private byte[] _cells;
        private byte[] _next;

        private readonly int[] _changed;
        private readonly int[] _left;   // column to the left of each column, wrapped
        private readonly int[] _right;  // column to the right of each column, wrapped

        public LifeGrid(int width, int height)
        {
            // Below 3, wrapping would count a neighbour twice.
            if (width < 3) throw new ArgumentOutOfRangeException(nameof(width));
            if (height < 3) throw new ArgumentOutOfRangeException(nameof(height));

            Width = width;
            Height = height;

            int count = checked(width * height);
            _cells = new byte[count];
            _next = new byte[count];
            _changed = new int[count];

            _left = new int[width];
            _right = new int[width];
            for (int x = 0; x < width; x++)
            {
                _left[x] = x == 0 ? width - 1 : x - 1;
                _right[x] = x == width - 1 ? 0 : x + 1;
            }
        }

        public int Width { get; }

        public int Height { get; }

        /// <summary>How many cells the last Step changed.</summary>
        public int ChangedCount { get; private set; }

        public bool IsAlive(int x, int y) => _cells[y * Width + x] != 0;

        public void SetAlive(int x, int y, bool alive) => _cells[y * Width + x] = alive ? (byte)1 : (byte)0;

        /// <summary>Replaces every cell; each is alive with probability density (0 to 1).</summary>
        public void Randomize(Random random, double density)
        {
            for (int i = 0; i < _cells.Length; i++)
                _cells[i] = random.NextDouble() < density ? (byte)1 : (byte)0;

            ChangedCount = 0;
        }

        /// <summary>Advances one generation.</summary>
        public void Step()
        {
            byte[] cells = _cells;
            byte[] next = _next;
            int width = Width;
            int length = cells.Length;
            int changed = 0;

            for (int row = 0; row < length; row += width)
            {
                // Start of the rows above and below, wrapped.
                int up = row == 0 ? length - width : row - width;
                int down = row == length - width ? 0 : row + width;

                for (int x = 0; x < width; x++)
                {
                    int l = _left[x];
                    int r = _right[x];
                    int neighbours =
                        cells[up + l] + cells[up + x] + cells[up + r] +
                        cells[row + l] + cells[row + r] +
                        cells[down + l] + cells[down + x] + cells[down + r];

                    int i = row + x;
                    byte state = neighbours == 3 || (neighbours == 2 && cells[i] != 0) ? (byte)1 : (byte)0;
                    next[i] = state;

                    if (state != cells[i])
                        _changed[changed++] = i;
                }
            }

            _cells = next;
            _next = cells;
            ChangedCount = changed;
        }

        /// <summary>The i-th cell changed by the last Step, as y * Width + x.</summary>
        public int GetChangedIndex(int i)
        {
            if (i < 0 || i >= ChangedCount) throw new ArgumentOutOfRangeException(nameof(i));
            return _changed[i];
        }

        /// <summary>64-bit FNV-1a hash of all cells.</summary>
        public ulong ComputeHash()
        {
            ulong hash = 14695981039346656037UL;
            foreach (byte cell in _cells)
            {
                hash ^= cell;
                hash = unchecked(hash * 1099511628211UL);
            }
            return hash;
        }
    }
}
