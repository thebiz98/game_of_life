using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using GameOfLife.Core;

namespace GameOfLife.Screensaver
{
    /// <summary>
    /// A borderless window running its own game. It either covers one monitor, where input closes them all,
    /// or fills the preview box, where input is ignored.
    /// </summary>
    internal sealed class ScreensaverForm : Form
    {
        // Shared by every window, so moving between monitors counts as movement.
        private static Point? _firstMouse;
        private static bool _exiting;

        private readonly Random _random;
        private readonly Timer _timer = new Timer();

        private readonly IntPtr _previewParent; // zero in full screen
        private readonly int _cellSize;

        private LifeSession _session;
        private GridRenderer _renderer;
        private bool _cursorHidden;

        /// <summary>bounds is the monitor to cover, in screen pixels.</summary>
        public ScreensaverForm(Rectangle bounds, Random random)
            : this(bounds, random, Settings.CellSize)
        {
            TopMost = true;
            ShowInTaskbar = false;
        }

        /// <summary>Fills the client area of the preview box, as its child window.</summary>
        public ScreensaverForm(IntPtr previewParent, Random random)
            : this(NativeMethods.GetClientArea(previewParent), random, Settings.PreviewCellSize)
        {
            _previewParent = previewParent;
            TopLevel = false; // otherwise WinForms gives the window an owner, replacing the parent
            SetStyle(ControlStyles.Selectable, false); // a click must not take the focus
        }

        private ScreensaverForm(Rectangle bounds, Random random, int cellSize)
        {
            _random = random;
            _cellSize = cellSize;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            BackColor = Settings.BackgroundColor;

            // OnPaint covers every pixel, so clearing the background first would only flicker.
            SetStyle(
                ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque,
                true);

            _timer.Interval = 1000 / Settings.GenerationsPerSecond;
            _timer.Tick += (sender, e) => Tick();
        }

        private bool IsPreview => _previewParent != IntPtr.Zero;

        // Creating the window as a child from the start avoids moving it into the box afterwards.
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams parameters = base.CreateParams;
                if (IsPreview)
                {
                    parameters.Parent = _previewParent;
                    parameters.Style |= NativeMethods.WS_CHILD;
                    parameters.Style &= ~NativeMethods.WS_POPUP;
                }
                return parameters;
            }
        }

        protected override bool ShowWithoutActivation => IsPreview;

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            _renderer = new GridRenderer(ClientSize.Width, ClientSize.Height, _cellSize);
            _session = new LifeSession(
                new LifeGrid(_renderer.Columns, _renderer.Rows),
                new StartLayouts(_random, Settings.StartingDensity, Settings.RandomShare),
                Settings.ActivityWindow,
                Settings.MinActivity);
            _renderer.DrawAll(_session.Grid);

            if (!IsPreview)
            {
                Cursor.Hide();
                _cursorHidden = true;
            }
            _timer.Start();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!IsPreview) Activate(); // so that key presses arrive here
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
            if (!IsPreview) ExitAll();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!IsPreview) ExitAll();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!IsPreview) ExitAll();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (IsPreview) return;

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

        // The preview box destroys its child when it closes, without closing the form first.
        protected override void OnHandleDestroyed(EventArgs e)
        {
            base.OnHandleDestroyed(e);
            if (IsPreview && !RecreatingHandle) ExitPreview();
        }

        protected override void WndProc(ref Message m)
        {
            if (IsPreview && m.Msg == NativeMethods.WM_MOUSEACTIVATE)
            {
                m.Result = new IntPtr(NativeMethods.MA_NOACTIVATE);
                return;
            }
            base.WndProc(ref m);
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
            // In case the box vanished without this window hearing about it.
            if (IsPreview && !NativeMethods.IsWindow(_previewParent))
            {
                ExitPreview();
                return;
            }

            if (_session.Advance())
                _renderer.DrawAll(_session.Grid);
            else
                _renderer.DrawChanges(_session.Grid);

            Invalidate();
        }

        private void ExitPreview()
        {
            _timer.Stop();
            Application.ExitThread();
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
