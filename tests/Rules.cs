using GameOfLife.Core;

namespace GameOfLife.Tests
{
    internal static class Rules
    {
        // All five layouts with the given shares. Gun battle, fleet and seeds have fixed lengths.
        public static LayoutRule[] Shares(int random, int mirrored, int gunBattle, int fleet, int seeds) => new[]
        {
            new LayoutRule(StartLayout.Random, random, 0),
            new LayoutRule(StartLayout.Mirrored, mirrored, 0),
            new LayoutRule(StartLayout.GunBattle, gunBattle, 600),
            new LayoutRule(StartLayout.Fleet, fleet, 200),
            new LayoutRule(StartLayout.Seeds, seeds, 400),
        };

        // 35% random, with the designed layouts equal.
        public static LayoutRule[] Typical => Shares(28, 13, 13, 13, 13);

        public static LayoutRule[] DesignedOnly => Shares(0, 1, 1, 1, 1);
    }
}
