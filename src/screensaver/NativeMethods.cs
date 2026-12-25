using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;

namespace GameOfLife.Screensaver
{
    /// <summary>Windows API calls needed by the preview box.</summary>
    internal static class NativeMethods
    {
        public const int WS_CHILD = 0x40000000;
        public const int WS_POPUP = unchecked((int)0x80000000);
        public const int WM_MOUSEACTIVATE = 0x0021;
        public const int MA_NOACTIVATE = 3;

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindow(IntPtr window);

        /// <summary>The window's client area, from 0,0. Throws Win32Exception if the window is gone.</summary>
        public static Rectangle GetClientArea(IntPtr window)
        {
            if (!GetClientRect(window, out RECT rect)) throw new Win32Exception();
            return Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetClientRect(IntPtr window, out RECT rect);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
    }
}
