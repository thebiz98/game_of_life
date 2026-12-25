using System;
using GameOfLife.Core;
using Xunit;

namespace GameOfLife.Tests
{
    public class CycleDetectorTests
    {
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void ConstructorRejectsAnEmptyHistory(int historyLength)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new CycleDetector(historyLength));
        }

        [Fact]
        public void ZeroIsNotFoundUntilItHasBeenRecorded()
        {
            var detector = new CycleDetector(4);

            Assert.False(detector.Record(0));
            Assert.True(detector.Record(0));
        }

        [Fact]
        public void RemembersExactlyTheHistoryLength()
        {
            var detector = new CycleDetector(3);
            Assert.False(detector.Record(1));
            Assert.False(detector.Record(2));
            Assert.False(detector.Record(3));

            Assert.True(detector.Record(1)); // the oldest of three is still there
        }

        [Fact]
        public void DropsTheOldestWhenFull()
        {
            var detector = new CycleDetector(3);
            detector.Record(1);
            detector.Record(2);
            detector.Record(3);
            detector.Record(4); // drops 1

            Assert.False(detector.Record(1)); // drops 2
            Assert.False(detector.Record(2)); // drops 3
            Assert.True(detector.Record(4));
        }

        [Fact]
        public void HistoryOfOneRemembersOnlyTheLastHash()
        {
            var detector = new CycleDetector(1);

            Assert.False(detector.Record(5));
            Assert.True(detector.Record(5));
            Assert.False(detector.Record(6));
            Assert.False(detector.Record(5));
        }

        [Fact]
        public void ResetForgetsEverything()
        {
            var detector = new CycleDetector(3);
            for (ulong hash = 0; hash < 5; hash++)
                detector.Record(hash);

            detector.Reset();

            Assert.False(detector.Record(4));
            Assert.False(detector.Record(3));
            Assert.False(detector.Record(2));
            Assert.True(detector.Record(4));
        }
    }
}
