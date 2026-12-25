using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using GameOfLife.Core;

namespace GameOfLife.Screensaver
{
    /// <summary>A borderless window covering one monitor, running its own game. Input closes them all.</summary>
    internal sealed class ScreensaverForm : Form
    {
        // Shared by every window, so moving between monitors counts as movement.
        private static Point? _firstMouse;
        private static bool _exiting;

        private readonly Random _random;
        private readonly Timer _timer = new Timer();

        private LifeSession _session;
        private GridRenderer _renderer;
        private bool _cursorHidden;

        /// <summary>bounds is the monitor to cover, in screen pixels.</summary>
        public ScreensaverForm(Rectangle bounds, Random random)
        {
            _random = random;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Settings.BackgroundColor;

            // OnPaint covers every pixel, so clearing the background first would only flicker.
            SetStyle(
                ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque,
                true);

            _timer.Interval = 1000 / Settings.GenerationsPerSecond;
            _timer.Tick += (sender, e) => Tick();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            _renderer = new GridRenderer(ClientSize.Width, ClientSize.Height, Settings.CellSize);
            _session = new LifeSession(
                new LifeGrid(_renderer.Columns, _renderer.Rows),
                _random,
                Settings.StartingDensity,
                Settings.SettledGenerations,
                Settings.MaxGenerations);
            _renderer.DrawAll(_session.Grid);

            Cursor.Hide();
            _cursorHidden = true;
            _timer.Start();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate(); // so that key presses arrive here
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (_renderer == null) return;

            // Explicit pixel rectangles, so the bitmap's DPI cannot scale the picture.
            e.Graphics.CompositingMode = CompositingMode.SourceCopy;
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            e.Graphics.DrawImage(_renderer.Bitmap, e.ClipRectangle, e.ClipRectangle, GraphicsUnit.Pixel);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            ExitAll();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            ExitAll();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            ExitAll();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            Point position = PointToScreen(e.Location);
            if (_firstMouse == null)
            {
                _firstMouse = position;
                return;
            }

            long dx = position.X - _firstMouse.Value.X;
            long dy = position.Y - _firstMouse.Value.Y;
            if (dx * dx + dy * dy > Settings.MouseExitDistance * Settings.MouseExitDistance)
                ExitAll();
        }

        // Closing one window by any other route (Alt+F4, for instance) closes the rest too.
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            _timer.Stop();
            ExitAll();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _renderer?.Dispose();
                _renderer = null;

                if (_cursorHidden)
                {
                    Cursor.Show();
                    _cursorHidden = false;
                }
            }
            base.Dispose(disposing);
        }

        private void Tick()
        {
            if (_session.Advance())
                _renderer.DrawAll(_session.Grid);
            else
                _renderer.DrawChanges(_session.Grid);

            Invalidate();
        }

        /// <summary>Closes every window and ends the message loop. Only the first call does anything.</summary>
        private static void ExitAll()
        {
            if (_exiting) return;
            _exiting = true;

            // Close() disposes each window, which Application.Exit() would not.
            foreach (ScreensaverForm form in Application.OpenForms.OfType<ScreensaverForm>().ToArray())
                form.Close();

            Application.ExitThread();
        }
    }
}
