using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GameOfLife.Core;
using Xunit;

namespace GameOfLife.Tests
{
    public class PatternTests
    {
        private static string Folder => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "patterns");

        public static IEnumerable<object[]> PatternFiles() =>
            Directory.GetFiles(Folder, "*.txt")
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(path => new object[] { Path.GetFileName(path) });

        [Fact]
        public void PatternFilesAreFound() => Assert.NotEmpty(PatternFiles());

        [Theory]
        [MemberData(nameof(PatternFiles))]
        public void PatternEvolvesAsExpected(string file)
        {
            Read(Path.Combine(Folder, file), out int generations, out List<string> start, out List<string> expected);

            var grid = new LifeGrid(start[0].Length, start.Count);
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    grid.SetAlive(x, y, start[y][x] == '#');

            for (int i = 0; i < generations; i++)
                grid.Step();

            var actual = Enumerable.Range(0, grid.Height)
                .Select(y => new string(Enumerable.Range(0, grid.Width)
                    .Select(x => grid.IsAlive(x, y) ? '#' : '.')
                    .ToArray()));

            Assert.Equal(string.Join("\n", expected), string.Join("\n", actual));
        }

        private static void Read(string path, out int generations, out List<string> start, out List<string> expected)
        {
            var lines = File.ReadAllLines(path)
                .SkipWhile(line => line.StartsWith("#"))
                .ToList();
            // Ignore blank lines at the end of the file.
            while (lines.Count > 0 && lines[lines.Count - 1].Length == 0)
                lines.RemoveAt(lines.Count - 1);

            const string prefix = "generations:";
            Assert.True(lines.Count > 0 && lines[0].StartsWith(prefix), "Missing 'generations:' line.");
            generations = int.Parse(lines[0].Substring(prefix.Length).Trim());
            Assert.True(generations > 0, "Generations must be positive.");

            int startAt = lines.IndexOf("start:");
            int expectedAt = lines.IndexOf("expected:");
            Assert.True(startAt == 1 && expectedAt > startAt, "Missing or misplaced 'start:' or 'expected:'.");

            start = lines.GetRange(startAt + 1, expectedAt - startAt - 1);
            expected = lines.GetRange(expectedAt + 1, lines.Count - expectedAt - 1);

            Assert.NotEmpty(start);
            Assert.Equal(start.Count, expected.Count);
            int width = start[0].Length;
            Assert.All(start.Concat(expected), row =>
            {
                Assert.Equal(width, row.Length);
                Assert.All(row, c => Assert.True(c == '#' || c == '.', "Unexpected character '" + c + "'."));
            });
        }
    }
}
