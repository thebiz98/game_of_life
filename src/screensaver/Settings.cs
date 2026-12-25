using System.Drawing;

namespace GameOfLife.Screensaver
{
    /// <summary>Fixed settings; there is no settings window yet.</summary>
    public static class Settings
    {
        // Cell sizes in pixels, including a 1 px gap.
        public const int CellSize = 10;
        public const int PreviewCellSize = 3;

        public const int GenerationsPerSecond = 10;

        public static readonly Color LiveColor = Color.FromArgb(0xE8, 0xE2, 0xC8);
        public static readonly Color BackgroundColor = Color.FromArgb(0x0A, 0x0A, 0x0A);

        /// <summary>Chance that each cell starts alive.</summary>
        public const double StartingDensity = 0.25;

        /// <summary>Share of games that start from plain random cells; the rest use a designed layout.</summary>
        public const double RandomShare = 0.35;

        /// <summary>Generations over which activity is averaged.</summary>
        public const int ActivityWindow = 30;

        /// <summary>
        /// A game restarts when the share of cells changing per generation averages below this.
        /// Higher restarts sooner: at full screen, 0.05 gives a median of about 23 s rather than 35 s.
        /// </summary>
        public const double MinActivity = 0.04;

        /// <summary>The mouse must move further than this, in pixels, to exit.</summary>
        public const int MouseExitDistance = 10;
    }
}
