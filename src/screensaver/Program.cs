using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace GameOfLife.Screensaver
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();

            LaunchOptions options = LaunchOptions.Parse(args);

            switch (options.Mode)
            {
                case LaunchMode.FullScreen:
                    RunFullScreen();
                    break;
                case LaunchMode.Preview:
                    RunPreview(options.PreviewHandle);
                    break;
                default:
                    ShowNoSettings();
                    break;
            }
        }

        private static void RunFullScreen()
        {
            foreach (Screen screen in Screen.AllScreens)
            {
                // Seeded from a GUID: clock seeds made this close together would be the same.
                var random = new Random(Guid.NewGuid().GetHashCode());
                new ScreensaverForm(screen.Bounds, random).Show();
            }

            // Runs until a window calls Application.ExitThread.
            Application.Run();
        }

        private static void RunPreview(IntPtr box)
        {
            if (!NativeMethods.IsWindow(box)) return;

            try
            {
                using (var form = new ScreensaverForm(box, new Random()))
                {
                    form.Show();

                    // Runs until the box closes.
                    Application.Run();
                }
            }
            catch (Win32Exception) when (!NativeMethods.IsWindow(box))
            {
                // The box closed while the window was being set up; there is nothing to show.
            }
        }

        private static void ShowNoSettings()
        {
            MessageBox.Show(
                "This screensaver has no settings yet.",
                "Game of Life",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }
}
