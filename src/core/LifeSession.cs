using System;

namespace GameOfLife.Core
{
    /// <summary>Runs one game after another, each from a start layout chosen for it.</summary>
    public class LifeSession
    {
        private readonly StartLayouts _layouts;
        private readonly double _minActivity;

        // Ring buffer of the last ChangedCount values, with their total.
        private readonly int[] _window;
        private long _total;
        private int _recorded; // steps in the window
        private int _next;     // slot for the next step, the oldest once full

        private int _steps;  // steps in this game
        private int _length; // fixed length of this game, or 0

        public LifeSession(LifeGrid grid, StartLayouts layouts, int activityWindow, double minActivity)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (layouts == null) throw new ArgumentNullException(nameof(layouts));
            if (activityWindow < 1) throw new ArgumentOutOfRangeException(nameof(activityWindow));
            // Written this way round so that NaN is rejected too.
            if (!(minActivity >= 0 && minActivity <= 1)) throw new ArgumentOutOfRangeException(nameof(minActivity));

            Grid = grid;
            _layouts = layouts;
            _window = new int[activityWindow];
            _minActivity = minActivity;

            Restart();
        }

        public LifeGrid Grid { get; }

        /// <summary>The layout this game started from.</summary>
        public StartLayout Layout { get; private set; }

        /// <summary>Moves on one tick. True means a new game, so everything must be redrawn.</summary>
        public bool Advance()
        {
            // A game of fixed length ignores activity; the others run until they go quiet.
            bool over = _length > 0
                ? _steps >= _length
                : _recorded == _window.Length && Activity() < _minActivity;
            if (over)
            {
                Restart();
                return true;
            }

            Grid.Step();
            Record(Grid.ChangedCount);
            _steps++;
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
            Layout = _layouts.Choose(Grid.Width, Grid.Height);
            _layouts.Place(Grid, Layout);
            _length = _layouts.RunGenerations(Layout);
            Array.Clear(_window, 0, _window.Length);
            _total = 0;
            _recorded = 0;
            _next = 0;
            _steps = 0;
        }
    }
}
