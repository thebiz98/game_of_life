using System;

namespace GameOfLife.Core
{
    /// <summary>One row of the layout table.</summary>
    public class LayoutRule
    {
        public LayoutRule(StartLayout layout, int share, int generations)
        {
            if (share < 0) throw new ArgumentOutOfRangeException(nameof(share));
            if (generations < 0) throw new ArgumentOutOfRangeException(nameof(generations));

            Layout = layout;
            Share = share;
            Generations = generations;
        }

        public StartLayout Layout { get; }

        /// <summary>How often the layout is used relative to the others; 0 turns it off.</summary>
        public int Share { get; }

        /// <summary>Fixed length of its games, or 0 to run until quiet.</summary>
        public int Generations { get; }
    }
}
