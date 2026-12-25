using System;
using GameOfLife.Screensaver;
using Xunit;

namespace GameOfLife.Tests
{
    public class LaunchOptionsTests
    {
        private static void AssertParses(LaunchMode mode, long handle, params string[] args)
        {
            LaunchOptions options = LaunchOptions.Parse(args);

            Assert.Equal(mode, options.Mode);
            Assert.Equal(new IntPtr(handle), options.PreviewHandle);
        }

        [Fact]
        public void NoArgumentsMeansConfigure()
        {
            AssertParses(LaunchMode.Configure, 0, (string[])null);
            AssertParses(LaunchMode.Configure, 0);
            AssertParses(LaunchMode.Configure, 0, "");
            AssertParses(LaunchMode.Configure, 0, new string[] { null });
        }

        [Theory]
        [InlineData("/s")]
        [InlineData("/S")]
        [InlineData("-s")]
        [InlineData("-S")]
        public void FullScreen(string arg) => AssertParses(LaunchMode.FullScreen, 0, arg);

        [Theory]
        [InlineData("/p", "123")]
        [InlineData("/P", "123")]
        [InlineData("-p", "123")]
        [InlineData("/p:123")]
        [InlineData("-P:123")]
        public void Preview(params string[] args) => AssertParses(LaunchMode.Preview, 123, args);

        [Fact]
        public void PreviewHandleMayBeAboveTheIntRange()
        {
            // Only a 64-bit process can hold a handle this large.
            if (IntPtr.Size == 8)
                AssertParses(LaunchMode.Preview, 0x1234567890L, "/p", "78187493520");
            else
                AssertParses(LaunchMode.Configure, 0, "/p", "78187493520");
        }

        [Theory]
        [InlineData("/p")]
        [InlineData("/p:")]
        [InlineData("/p", null)]
        [InlineData("/p", "")]
        [InlineData("/p", "0")]
        [InlineData("/p:0")]
        [InlineData("/p", "abc")]
        [InlineData("/p:abc")]
        [InlineData("/p", "-5")]
        [InlineData("/p", "99999999999999999999")]
        public void PreviewWithoutAValidHandleMeansConfigure(params string[] args) =>
            AssertParses(LaunchMode.Configure, 0, args);

        [Theory]
        [InlineData("/c")]
        [InlineData("/C")]
        [InlineData("-c")]
        [InlineData("/c:123")]
        [InlineData("/x")]
        [InlineData("/")]
        [InlineData("-")]
        [InlineData("s")]
        [InlineData("/screen")]
        public void OtherArgumentsMeanConfigure(string arg) => AssertParses(LaunchMode.Configure, 0, arg);
    }
}
