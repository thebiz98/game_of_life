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

        /// <summary>Generations a settled pattern stays visible before restarting.</summary>
        public const int SettledGenerations = 30;

        /// <summary>Generations after which a game restarts regardless.</summary>
        public const int MaxGenerations = 6000;

        /// <summary>The mouse must move further than this, in pixels, to exit.</summary>
        public const int MouseExitDistance = 10;
    }
}
