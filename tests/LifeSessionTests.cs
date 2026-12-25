using System;
using GameOfLife.Core;
using Xunit;

namespace GameOfLife.Tests
{
    public class LifeSessionTests
    {
        [Fact]
        public void ConstructorRejectsMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => new LifeSession(null, new Random(1), 0.5, 1, 1));
            Assert.Throws<ArgumentNullException>(() => new LifeSession(new LifeGrid(5, 5), null, 0.5, 1, 1));
        }

        [Theory]
        [InlineData(-0.1, 1, 1)]
        [InlineData(1.1, 1, 1)]
        [InlineData(double.NaN, 1, 1)]
        [InlineData(0.5, -1, 1)]
        [InlineData(0.5, 1, 0)]
        public void ConstructorRejectsValuesOutOfRange(double density, int settled, int max)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new LifeSession(new LifeGrid(5, 5), new Random(1), density, settled, max));
        }

        [Fact]
        public void ConstructorRandomizesTheGrid()
        {
            var grid = new LifeGrid(20, 13);
            var session = new LifeSession(grid, new Random(7), 0.35, 5, 100);

            var expected = new LifeGrid(20, 13);
            expected.Randomize(new Random(7), 0.35);

            Assert.Same(grid, session.Grid);
            Assert.Equal(expected.ComputeHash(), grid.ComputeHash());
        }

        // An empty grid: step 1 is recorded, step 2 repeats it, then the settled steps run.
        [Theory]
        [InlineData(0, 3)]
        [InlineData(1, 4)]
        [InlineData(30, 33)]
        public void RestartsAfterTheSettledGenerations(int settled, int restartCall)
        {
            var session = EmptySession(5, 5, settled, 1000);

            // Three rounds, to show that a restart resets the detector and counters.
            for (int round = 0; round < 3; round++)
                Assert.Equal(restartCall, CallsUntilRestart(session));
        }

        [Fact]
        public void DetectsAPeriodTwoPattern()
        {
            var session = EmptySession(7, 7, 5, 1000);
            for (int x = 2; x <= 4; x++)
                session.Grid.SetAlive(x, 3, true);

            // Step 3 repeats step 1, five settled steps follow, and call 9 restarts.
            Assert.Equal(9, CallsUntilRestart(session));
        }

        [Theory]
        [InlineData(1, 2)]
        [InlineData(4, 5)]   // reached while settled, before the settled steps are done
        [InlineData(12, 13)] // one step before the settled steps are done
        [InlineData(13, 14)] // both limits together
        [InlineData(14, 14)] // settled limit first
        public void TheFirstLimitReachedWins(int max, int restartCall)
        {
            var session = EmptySession(5, 5, 11, max);

            Assert.Equal(restartCall, CallsUntilRestart(session));
            Assert.Equal(restartCall, CallsUntilRestart(session));
        }

        [Fact]
        public void RestartsALongCycleAtTheMaximum()
        {
            // A glider takes 4 x 20 = 80 steps to get round, longer than the history of 60.
            var session = EmptySession(20, 20, 0, 200);

            for (int round = 0; round < 2; round++)
            {
                AddGlider(session.Grid);
                Assert.Equal(201, CallsUntilRestart(session));
            }
        }

        [Fact]
        public void DetectsACycleThatJustFitsTheHistory()
        {
            // A glider takes 4 x 15 = 60 steps to get round, so step 61 repeats step 1.
            var session = EmptySession(15, 15, 0, 1000);
            AddGlider(session.Grid);

            Assert.Equal(62, CallsUntilRestart(session));
        }

        [Fact]
        public void RestartGivesAFreshRandomGridWithoutSteppingIt()
        {
            var session = new LifeSession(new LifeGrid(20, 20), new Random(11), 0.35, 30, 3);
            var random = new Random(11);
            var expected = new LifeGrid(20, 20);
            expected.Randomize(random, 0.35);

            for (int call = 0; call < 3; call++)
            {
                Assert.False(session.Advance());
                expected.Step();
                Assert.Equal(expected.ComputeHash(), session.Grid.ComputeHash());
            }
            Assert.NotEqual(0, session.Grid.ChangedCount);

            Assert.True(session.Advance());

            expected.Randomize(random, 0.35);
            Assert.Equal(expected.ComputeHash(), session.Grid.ComputeHash());
            Assert.Equal(0, session.Grid.ChangedCount);
        }

        private static LifeSession EmptySession(int width, int height, int settled, int max)
        {
            return new LifeSession(new LifeGrid(width, height), new Random(1), 0.0, settled, max);
        }

        // The number of the Advance call that restarts, counting from 1.
        private static int CallsUntilRestart(LifeSession session)
        {
            for (int call = 1; call <= 10000; call++)
                if (session.Advance())
                    return call;

            throw new InvalidOperationException("No restart.");
        }

        private static void AddGlider(LifeGrid grid)
        {
            grid.SetAlive(1, 0, true);
            grid.SetAlive(2, 1, true);
            grid.SetAlive(0, 2, true);
            grid.SetAlive(1, 2, true);
            grid.SetAlive(2, 2, true);
        }
    }
}
