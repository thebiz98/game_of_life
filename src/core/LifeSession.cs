using System;

namespace GameOfLife.Core
{
    /// <summary>Runs a random game and starts a new one when it settles or has run long enough.</summary>
    public class LifeSession
    {
        private const int CycleHistory = 60;
        private const int NotSettled = -1;

        private readonly Random _random;
        private readonly double _density;
        private readonly int _settledGenerations;
        private readonly int _maxGenerations;
        private readonly CycleDetector _detector = new CycleDetector(CycleHistory);

        private int _generation;  // steps since the last restart
        private int _settledLeft; // steps still to show once a cycle is found, or NotSettled

        public LifeSession(LifeGrid grid, Random random, double density, int settledGenerations, int maxGenerations)
        {
            if (grid == null) throw new ArgumentNullException(nameof(grid));
            if (random == null) throw new ArgumentNullException(nameof(random));
            // Written this way round so that NaN is rejected too.
            if (!(density >= 0 && density <= 1)) throw new ArgumentOutOfRangeException(nameof(density));
            if (settledGenerations < 0) throw new ArgumentOutOfRangeException(nameof(settledGenerations));
            if (maxGenerations < 1) throw new ArgumentOutOfRangeException(nameof(maxGenerations));

            Grid = grid;
            _random = random;
            _density = density;
            _settledGenerations = settledGenerations;
            _maxGenerations = maxGenerations;

            Restart();
        }

        public LifeGrid Grid { get; }

        /// <summary>Moves on one tick. True means a new random grid, so everything must be redrawn.</summary>
        public bool Advance()
        {
            if (_settledLeft == 0 || _generation >= _maxGenerations)
            {
                Restart();
                return true;
            }

            Grid.Step();
            _generation++;

            if (_settledLeft != NotSettled)
                _settledLeft--;
            else if (_detector.Record(Grid.ComputeHash()))
                _settledLeft = _settledGenerations;

            return false;
        }

        private void Restart()
        {
            Grid.Randomize(_random, _density);
            _detector.Reset();
            _generation = 0;
            _settledLeft = NotSettled;
        }
    }
}
