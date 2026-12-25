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

            // Full screen and preview are not built yet, so every mode shows the message.
            ShowNoSettings();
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
