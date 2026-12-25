using System;

namespace GameOfLife.Core
{
    /// <summary>Spots a repeat among the most recent grid hashes.</summary>
    public class CycleDetector
    {
        // Ring buffer of hashes. Only the first _count slots hold real entries.
        private readonly ulong[] _history;
        private int _count;
        private int _next; // slot for the next hash, the oldest once full

        public CycleDetector(int historyLength)
        {
            if (historyLength < 1) throw new ArgumentOutOfRangeException(nameof(historyLength));

            _history = new ulong[historyLength];
        }

        /// <summary>True if the hash is among those remembered; then remembers it, dropping the oldest when full.</summary>
        public bool Record(ulong hash)
        {
            bool seen = false;
            for (int i = 0; i < _count && !seen; i++)
                seen = _history[i] == hash;

            _history[_next] = hash;
            _next = _next == _history.Length - 1 ? 0 : _next + 1;
            if (_count < _history.Length) _count++;

            return seen;
        }

        /// <summary>Forgets everything.</summary>
        public void Reset()
        {
            _count = 0;
            _next = 0;
        }
    }
}
