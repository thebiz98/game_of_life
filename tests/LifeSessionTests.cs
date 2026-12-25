using System;
using GameOfLife.Core;
using GameOfLife.Screensaver;
using Xunit;

namespace GameOfLife.Tests
{
    public class LifeSessionTests
    {
        [Fact]
        public void ConstructorRejectsMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => new LifeSession(null, new Random(1), 0.5, 1, 0.5));
            Assert.Throws<ArgumentNullException>(() => new LifeSession(new LifeGrid(5, 5), null, 0.5, 1, 0.5));
        }

        [Theory]
        [InlineData(-0.1, 1, 0.5)]
        [InlineData(1.1, 1, 0.5)]
        [InlineData(double.NaN, 1, 0.5)]
        [InlineData(0.5, 0, 0.5)]
        [InlineData(0.5, -1, 0.5)]
        [InlineData(0.5, 1, -0.1)]
        [InlineData(0.5, 1, 1.1)]
        [InlineData(0.5, 1, double.NaN)]
        public void ConstructorRejectsValuesOutOfRange(double density, int window, double minActivity)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new LifeSession(new LifeGrid(5, 5), new Random(1), density, window, minActivity));
        }

        [Fact]
        public void ConstructorRandomizesTheGrid()
        {
            var grid = new LifeGrid(20, 13);
            var session = new LifeSession(grid, new Random(7), 0.35, 5, 0.04);

            var expected = new LifeGrid(20, 13);
            expected.Randomize(new Random(7), 0.35);

            Assert.Same(grid, session.Grid);
            Assert.Equal(GridCells.Snapshot(expected), GridCells.Snapshot(grid));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(7)]
        [InlineData(30)]
        public void AnEmptyGridRestartsOnceTheWindowIsFull(int window)
        {
            var session = new LifeSession(new LifeGrid(5, 5), new Random(1), 0.0, window, 0.04);

            // Several rounds, to show that a restart forgets the recorded activity.
            for (int round = 0; round < 3; round++)
                Assert.Equal(window + 1, CallsUntilRestart(session, window + 1));
        }

        // A lone blinker changes exactly 4 cells every step.
        [Theory]
        [InlineData(5, 5)]
        [InlineData(7, 7)]
        [InlineData(10, 11)]
        [InlineData(13, 17)]
        [InlineData(50, 37)]
        [InlineData(256, 144)]
        public void ActivityAtTheMinimumContinuesAndJustBelowRestarts(int width, int height)
        {
            double activity = 4.0 / (width * height);
            double justAbove = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(activity) + 1);

            foreach (int window in new[] { 1, 2, 3, 7, 30, 49 })
            {
                var atMinimum = BlinkerSession(width, height, window, activity);
                for (int call = 1; call <= 3 * window + 3; call++)
                    Assert.False(atMinimum.Advance(), $"Restarted on call {call} with window {window}.");

                // The same activity, now the smallest possible amount below the minimum.
                var below = BlinkerSession(width, height, window, justAbove);
                Assert.Equal(window + 1, CallsUntilRestart(below, window + 1));
            }
        }

        [Fact]
        public void OneQuietStepInABusyWindowDoesNotRestart()
        {
            // The minimum is 3 changed cells a step; a window with one quiet step averages 3.2.
            var session = BlinkerSession(7, 7, 5, 3.0 / 49);
            for (int call = 0; call < 5; call++)
                Assert.False(session.Advance());

            SetBlinker(session.Grid, false);
            Assert.False(session.Advance());
            Assert.Equal(0, session.Grid.ChangedCount);

            SetBlinker(session.Grid, true);
            for (int call = 0; call < 10; call++)
                Assert.False(session.Advance());
        }

        [Fact]
        public void OldStepsLeaveTheWindow()
        {
            // The minimum is 10 changed cells in a window of 5.
            var session = BlinkerSession(7, 7, 5, 2.0 / 49);
            for (int call = 0; call < 13; call++)
                Assert.False(session.Advance());

            SetBlinker(session.Grid, false);

            // After three quiet steps the window holds 8 changes, so the fourth call restarts.
            Assert.Equal(4, CallsUntilRestart(session, 4));
        }

        [Fact]
        public void RestartGivesAFreshRandomGridWithoutSteppingIt()
        {
            // Activity is always below 1, so every full window restarts.
            var session = new LifeSession(new LifeGrid(20, 20), new Random(11), 0.35, 3, 1.0);
            var random = new Random(11);
            var expected = new LifeGrid(20, 20);
            expected.Randomize(random, 0.35);

            for (int call = 0; call < 3; call++)
            {
                Assert.False(session.Advance());
                expected.Step();
                Assert.Equal(GridCells.Snapshot(expected), GridCells.Snapshot(session.Grid));
            }
            Assert.NotEqual(0, session.Grid.ChangedCount);

            Assert.True(session.Advance());

            expected.Randomize(random, 0.35);
            Assert.Equal(GridCells.Snapshot(expected), GridCells.Snapshot(session.Grid));
            Assert.Equal(0, session.Grid.ChangedCount);
        }

        [Theory]
        [InlineData(256, 144, 1)]
        [InlineData(256, 144, 2)]
        [InlineData(50, 37, 1)]
        [InlineData(50, 37, 2)]
        public void RandomGamesRestartByThemselves(int width, int height, int seed)
        {
            var session = new LifeSession(
                new LifeGrid(width, height), new Random(seed),
                Settings.StartingDensity, Settings.ActivityWindow, Settings.MinActivity);

            for (int round = 0; round < 2; round++)
                Assert.InRange(CallsUntilRestart(session, 6000), Settings.ActivityWindow + 1, 6000);
        }

        private static LifeSession BlinkerSession(int width, int height, int window, double minActivity)
        {
            var session = new LifeSession(new LifeGrid(width, height), new Random(1), 0.0, window, minActivity);
            SetBlinker(session.Grid, true);
            return session;
        }

        // Places a blinker, or clears every cell it can occupy in either phase.
        private static void SetBlinker(LifeGrid grid, bool present)
        {
            for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++)
                    grid.SetAlive(x + 1, y + 1, present && y == 1);
        }

        // The number of the Advance call that restarts, counting from 1.
        private static int CallsUntilRestart(LifeSession session, int limit)
        {
            for (int call = 1; call <= limit; call++)
                if (session.Advance())
                    return call;

            throw new InvalidOperationException($"No restart in {limit} calls.");
        }
    }
}
