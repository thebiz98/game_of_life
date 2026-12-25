using System;
using System.Globalization;

namespace GameOfLife.Screensaver
{
    public enum LaunchMode
    {
        FullScreen,
        Preview,
        Configure
    }

    /// <summary>What Windows asked for on the command line.</summary>
    public class LaunchOptions
    {
        private LaunchOptions(LaunchMode mode, IntPtr previewHandle)
        {
            Mode = mode;
            PreviewHandle = previewHandle;
        }

        public LaunchMode Mode { get; }

        /// <summary>The preview box to draw in; zero unless Mode is Preview.</summary>
        public IntPtr PreviewHandle { get; }

        /// <summary>Never throws; anything not understood means Configure.</summary>
        public static LaunchOptions Parse(string[] args)
        {
            var configure = new LaunchOptions(LaunchMode.Configure, IntPtr.Zero);

            if (args == null || args.Length == 0 || string.IsNullOrEmpty(args[0]))
                return configure;

            string first = args[0];
            if (first[0] != '/' && first[0] != '-')
                return configure;

            string name = first.Substring(1).ToLowerInvariant();
            if (name == "s")
                return new LaunchOptions(LaunchMode.FullScreen, IntPtr.Zero);

            // The handle follows a colon or is the next argument.
            string handle = null;
            if (name.StartsWith("p:", StringComparison.Ordinal))
                handle = name.Substring(2);
            else if (name == "p" && args.Length > 1)
                handle = args[1];

            return TryParseHandle(handle, out IntPtr window)
                ? new LaunchOptions(LaunchMode.Preview, window)
                : configure;
        }

        private static bool TryParseHandle(string text, out IntPtr handle)
        {
            handle = IntPtr.Zero;

            // NumberStyles.None allows digits only.
            if (!long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out long value) || value == 0)
                return false;

            if (IntPtr.Size == 4)
            {
                if (value > uint.MaxValue) return false;
                handle = new IntPtr(unchecked((int)value));
            }
            else
            {
                handle = new IntPtr(value);
            }
            return true;
        }
    }
}
