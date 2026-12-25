using System;
using System.Collections.Generic;
using System.Linq;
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
            Assert.Throws<ArgumentNullException>(() => new LifeSession(null, RandomOnly(1, 0.5), 1, 0.5));
            Assert.Throws<ArgumentNullException>(() => new LifeSession(new LifeGrid(5, 5), null, 1, 0.5));
        }

        [Theory]
        [InlineData(0, 0.5)]
        [InlineData(-1, 0.5)]
        [InlineData(1, -0.1)]
        [InlineData(1, 1.1)]
        [InlineData(1, double.NaN)]
        public void ConstructorRejectsValuesOutOfRange(int window, double minActivity)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new LifeSession(new LifeGrid(5, 5), RandomOnly(1, 0.5), window, minActivity));
        }

        [Fact]
        public void ConstructorRandomizesTheGrid()
        {
            var grid = new LifeGrid(20, 13);
            var session = new LifeSession(grid, RandomOnly(7, 0.35), 5, 0.04);

            var expected = new LifeGrid(20, 13);
            PlaceNext(RandomOnly(7, 0.35), expected);

            Assert.Same(grid, session.Grid);
            Assert.Equal(StartLayout.Random, session.Layout);
            Assert.Equal(GridCells.Snapshot(expected), GridCells.Snapshot(grid));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(7)]
        [InlineData(30)]
        public void AnEmptyGridRestartsOnceTheWindowIsFull(int window)
        {
            var session = new LifeSession(new LifeGrid(5, 5), RandomOnly(1, 0.0), window, 0.04);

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
            var session = new LifeSession(new LifeGrid(20, 20), RandomOnly(11, 0.35), 3, 1.0);
            var layouts = RandomOnly(11, 0.35);
            var expected = new LifeGrid(20, 20);
            PlaceNext(layouts, expected);

            for (int call = 0; call < 3; call++)
            {
                Assert.False(session.Advance());
                expected.Step();
                Assert.Equal(GridCells.Snapshot(expected), GridCells.Snapshot(session.Grid));
            }
            Assert.NotEqual(0, session.Grid.ChangedCount);

            Assert.True(session.Advance());

            PlaceNext(layouts, expected);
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
                new LifeGrid(width, height), RandomOnly(seed, Settings.StartingDensity),
                Settings.ActivityWindow, Settings.MinActivity);

            for (int round = 0; round < 2; round++)
                Assert.InRange(CallsUntilRestart(session, 6000), Settings.ActivityWindow + 1, 6000);
        }

        [Theory]
        [InlineData(100, 50)]
        [InlineData(50, 100)]
        public void TimedLayoutsRunTheirFullLengthAndMirroredFollowsActivity(int width, int height)
        {
            const int window = 5;
            // Activity is always below 1, so only the fixed length can keep a game going.
            var session = new LifeSession(new LifeGrid(width, height), DesignedOnly(1), window, 1.0);
            var seen = new HashSet<StartLayout>();
            bool timedAfterMirrored = false;
            bool timedAfterTimed = false;
            var previous = StartLayout.Random;

            for (int game = 0; game < 24; game++)
            {
                StartLayout layout = session.Layout;
                int length = StartLayouts.RunGenerations(layout);
                int calls = (length > 0 ? length : window) + 1;
                Assert.Equal(calls, CallsUntilRestart(session, calls));

                seen.Add(layout);
                timedAfterMirrored |= length > 0 && previous == StartLayout.Mirrored;
                timedAfterTimed |= length > 0 && StartLayouts.RunGenerations(previous) > 0;
                previous = layout;
            }

            Assert.Equal(
                new[] { StartLayout.Mirrored, StartLayout.GunBattle, StartLayout.Fleet, StartLayout.Seeds },
                seen.OrderBy(l => l));
            // The step count was tested after both kinds of game.
            Assert.True(timedAfterMirrored && timedAfterTimed);
        }

        [Fact]
        public void MirroredContinuesWhileActivityIsAtOrAboveTheMinimum()
        {
            // With no minimum, nothing can fall below it.
            var session = new LifeSession(new LifeGrid(40, 24), DesignedOnly(1), 5, 0.0);

            Assert.Equal(StartLayout.Mirrored, session.Layout);
            for (int call = 0; call < 1000; call++)
                Assert.False(session.Advance());
        }

        [Fact]
        public void LayoutAndGridMatchWhatWasPlaced()
        {
            var session = new LifeSession(
                new LifeGrid(120, 60), new StartLayouts(new Random(3), 0.25, 0.35), 5, 1.0);
            var layouts = new StartLayouts(new Random(3), 0.25, 0.35);
            var expected = new LifeGrid(120, 60);
            var seen = new HashSet<StartLayout>();

            for (int game = 0; game < 20; game++)
            {
                StartLayout layout = PlaceNext(layouts, expected);
                seen.Add(layout);

                Assert.Equal(layout, session.Layout);
                Assert.Equal(GridCells.Snapshot(expected), GridCells.Snapshot(session.Grid));
                Assert.Equal(0, session.Grid.ChangedCount);

                CallsUntilRestart(session, 601);
            }
            Assert.Equal(5, seen.Count);
        }

        [Fact]
        public void AQuietGameAfterATimedOneForgetsItsActivity()
        {
            const int window = 30;
            // Just above what a lone blinker changes.
            double minActivity = 4.0 / (100 * 50) * 1.001;
            var session = new LifeSession(new LifeGrid(100, 50), DesignedOnly(2), window, minActivity);
            int followed = 0;
            bool afterTimed = false;

            for (int game = 0; game < 16; game++)
            {
                int length = StartLayouts.RunGenerations(session.Layout);
                if (length > 0)
                {
                    Assert.Equal(length + 1, CallsUntilRestart(session, length + 1));
                }
                else
                {
                    // Swap the mirrored cells for a blinker, whose activity is known exactly.
                    session.Grid.Clear();
                    SetBlinker(session.Grid, true);
                    Assert.Equal(window + 1, CallsUntilRestart(session, window + 1));
                    if (afterTimed) followed++;
                }
                afterTimed = length > 0;
            }
            Assert.NotEqual(0, followed);
        }

        [Theory]
        [InlineData(256, 144)]
        [InlineData(144, 256)]
        [InlineData(50, 37)]
        public void GamesWithTheRealSettingsKeepRestarting(int width, int height)
        {
            var session = new LifeSession(
                new LifeGrid(width, height),
                new StartLayouts(new Random(4), Settings.StartingDensity, Settings.RandomShare),
                Settings.ActivityWindow, Settings.MinActivity);
            var seen = new HashSet<StartLayout>();

            for (int game = 0; game < 8; game++)
            {
                seen.Add(session.Layout);
                Assert.InRange(CallsUntilRestart(session, 6000), Settings.ActivityWindow + 1, 6000);
            }

            if (width == 50)
                Assert.Equal(new[] { StartLayout.Random, StartLayout.Mirrored }, seen.OrderBy(l => l));
            else
                Assert.Contains(seen, l => StartLayouts.RunGenerations(l) > 0);
        }

        // Layouts that only ever give plain random grids.
        private static StartLayouts RandomOnly(int seed, double density) =>
            new StartLayouts(new Random(seed), density, 1);

        private static StartLayouts DesignedOnly(int seed) => new StartLayouts(new Random(seed), 0.25, 0);

        // Does what a session does to start a game.
        private static StartLayout PlaceNext(StartLayouts layouts, LifeGrid grid)
        {
            StartLayout layout = layouts.Choose(grid.Width, grid.Height);
            layouts.Place(grid, layout);
            return layout;
        }

        private static LifeSession BlinkerSession(int width, int height, int window, double minActivity)
        {
            var session = new LifeSession(new LifeGrid(width, height), RandomOnly(1, 0.0), window, minActivity);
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
