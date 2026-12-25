using System.Collections.Generic;

namespace GameOfLife.Core
{
    /// <summary>Named shapes as text drawings, # alive and . dead, one string per row.</summary>
    public static class Patterns
    {
        // Gosper's gun. Fires a glider down and right every 30 generations.
        public static IReadOnlyList<string> GliderGun { get; } = new[]
        {
            "........................#...........",
            "......................#.#...........",
            "............##......##............##",
            "...........#...#....##............##",
            "##........#.....#...##..............",
            "##........#...#.##....#.#...........",
            "..........#.....#.......#...........",
            "...........#...#....................",
            "............##......................",
        };

        // The three ships head left.
        public static IReadOnlyList<string> LightShip { get; } = new[]
        {
            ".#..#",
            "#....",
            "#...#",
            "####.",
        };

        public static IReadOnlyList<string> MediumShip { get; } = new[]
        {
            "...#..",
            ".#...#",
            "#.....",
            "#....#",
            "#####.",
        };

        public static IReadOnlyList<string> HeavyShip { get; } = new[]
        {
            "...##..",
            ".#....#",
            "#......",
            "#.....#",
            "######.",
        };

        public static IReadOnlyList<string> RPentomino { get; } = new[]
        {
            ".##",
            "##.",
            ".#.",
        };

        public static IReadOnlyList<string> Acorn { get; } = new[]
        {
            ".#.....",
            "...#...",
            "##..###",
        };
    }
}
