using System;
using System.Windows.Forms;

namespace GameOfLife.Screensaver
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();

            switch (LaunchOptions.Parse(args).Mode)
            {
                case LaunchMode.FullScreen:
                    RunFullScreen();
                    break;
                case LaunchMode.Preview:
                    // Not built yet; the preview box stays empty.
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
