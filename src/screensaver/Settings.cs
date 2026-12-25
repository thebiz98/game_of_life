using System;
using System.Collections.Generic;
using System.Drawing;
using GameOfLife.Core;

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

        // Gun battle, fleet and seeds need a length because they never reach MinActivity.
        // A share of 0 turns a layout off.
        public static readonly IReadOnlyList<LayoutRule> Layouts = Array.AsReadOnly(new[]
        {
            //             layout,                share of games, generations to run (0 = until quiet)
            new LayoutRule(StartLayout.Random,    35,             0),
            new LayoutRule(StartLayout.Mirrored,  17,             0),
            new LayoutRule(StartLayout.GunBattle, 16,             60 * GenerationsPerSecond),
            new LayoutRule(StartLayout.Fleet,     16,             20 * GenerationsPerSecond),
            new LayoutRule(StartLayout.Seeds,     16,             40 * GenerationsPerSecond),
        });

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
