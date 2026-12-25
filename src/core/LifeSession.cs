using System;

namespace GameOfLife.Core
{
    /// <summary>Runs a random game and starts a new one when too few cells are changing.</summary>
    public class LifeSession
    {
        private readonly Random _random;
        private readonly double _density;
        private readonly double _minActivity;

        // Ring buffer of the last ChangedCount values, with their total.
        private readonly int[] _window;
        private long _total;
        private int _recorded; // steps in the window
        private int _next;     // slot for the next step, the oldest once full

        public LifeSession(LifeGrid grid, Random random, double density, int activityWindow, double minActivity)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (random == null) throw new ArgumentNullException(nameof(random));
            // Written this way round so that NaN is rejected too.
            if (!(density >= 0 && density <= 1)) throw new ArgumentOutOfRangeException(nameof(density));
            if (activityWindow < 1) throw new ArgumentOutOfRangeException(nameof(activityWindow));
            if (!(minActivity >= 0 && minActivity <= 1)) throw new ArgumentOutOfRangeException(nameof(minActivity));

            Grid = grid;
            _random = random;
            _density = density;
            _window = new int[activityWindow];
            _minActivity = minActivity;

            Restart();
        }

        public LifeGrid Grid { get; }

        /// <summary>Moves on one tick. True means a new random grid, so everything must be redrawn.</summary>
        public bool Advance()
        {
            if (_recorded == _window.Length && Activity() < _minActivity)
            {
                Restart();
                return true;
            }

            Grid.Step();
            Record(Grid.ChangedCount);
            return false;
        }

        // The share of cells changed per step, over a full window. Dividing once, rather than
        // multiplying the minimum up, keeps rounding from pushing an exact match below it.
        private double Activity() => _total / ((double)_window.Length * Grid.Width * Grid.Height);

        private void Record(int changed)
        {
            _total += changed - _window[_next]; // the slot is zero until the window is full
            _window[_next] = changed;
            _next = _next == _window.Length - 1 ? 0 : _next + 1;
            if (_recorded < _window.Length) _recorded++;
        }

        private void Restart()
        {
            Grid.Randomize(_random, _density);
            Array.Clear(_window, 0, _window.Length);
            _total = 0;
            _recorded = 0;
            _next = 0;
        }
    }
}
