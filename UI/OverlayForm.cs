using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Drawing.Imaging;

namespace UI
{
    public class OverlayForm : Form
    {
        private Point _startPoint;
        private Rectangle _selectionRect;
        private bool _isSelecting;
        private bool _isDragging;
        private Point _dragOffset;
        
        private Bitmap _magnifierBitmap;
        private Graphics _magnifierGraphics;
        private Point _lastMousePos;
        
        private const int MagnifierSize = 150;
        private const int MagnifierZoom = 6;
        
        private readonly Pen _selectionPen;
        private readonly Pen _shadowPen;
        private readonly SolidBrush _dimBrush;
        private readonly SolidBrush _instructionBrush;
        private readonly Font _instructionFont;
        private readonly StringFormat _stringFormat;
        
        private string _instructionText = "Click and drag to select area • Press ESC to cancel";
        private long _startTime;
        private float _animationProgress;

        public Rectangle SelectedRegion { get; private set; }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(IntPtr hdcDest, int xDest, int yDest, int wDest, int hDest,
            IntPtr hdcSource, int xSrc, int ySrc, int rop);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        private const int SRCCOPY = 0x00CC0020;

        public OverlayForm()
        {
            InitializeComponent();
            
            _selectionPen = new Pen(Color.FromArgb(0, 132, 255), 2);
            _shadowPen = new Pen(Color.FromArgb(100, 0, 0, 0), 3);
            _dimBrush = new SolidBrush(Color.FromArgb(100, 0, 0, 0));
            _instructionBrush = new SolidBrush(Color.White);
            _instructionFont = new Font("Segoe UI", 12, FontStyle.Regular);
            _stringFormat = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };

            _magnifierBitmap = new Bitmap(MagnifierSize, MagnifierSize);
            _magnifierGraphics = Graphics.FromImage(_magnifierBitmap);
            _magnifierGraphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            _magnifierGraphics.SmoothingMode = SmoothingMode.HighQuality;
            _magnifierGraphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            this.Shown += (s, e) =>
            {
                _startTime = Environment.TickCount;
                animationTimer.Start();
            };
        }

        private void InitializeComponent()
        {
            this.ShowInTaskbar = false;
            this.DoubleBuffered = true;
            this.BackColor = Color.Black;
            this.Opacity = 0.7;
            this.WindowState = FormWindowState.Maximized;
            this.FormBorderStyle = FormBorderStyle.None;
            this.TopMost = true;
            this.Cursor = Cursors.Cross;
            this.KeyPreview = true;
            this.Load += (s, e) => this.BringToFront();
            
            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    SelectedRegion = Rectangle.Empty;
                    this.Close();
                }
            };

            animationTimer = new System.Windows.Forms.Timer();
            animationTimer.Interval = 16;
            animationTimer.Tick += (s, e) =>
            {
                _animationProgress = Math.Min(1.0f, (Environment.TickCount - _startTime) / 300f);
                Invalidate();
            };
        }

        private System.Windows.Forms.Timer animationTimer;

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            
            if (e.Button == MouseButtons.Left)
            {
                _isSelecting = true;
                _startPoint = e.Location;
                _selectionRect = Rectangle.Empty;
                _instructionText = "Release to search • Drag to adjust";
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            _lastMousePos = e.Location;

            if (_isSelecting)
            {
                var x = Math.Min(_startPoint.X, e.X);
                var y = Math.Min(_startPoint.Y, e.Y);
                var width = Math.Abs(e.X - _startPoint.X);
                var height = Math.Abs(e.Y - _startPoint.Y);
                _selectionRect = new Rectangle(x, y, width, height);
                
                UpdateMagnifier(e.Location);
            }
            
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            
            if (e.Button == MouseButtons.Left && _isSelecting)
            {
                _isSelecting = false;
                SelectedRegion = _selectionRect;
                
                if (SelectedRegion.Width > 10 && SelectedRegion.Height > 10)
                {
                    this.Close();
                }
                else
                {
                    _selectionRect = Rectangle.Empty;
                    _instructionText = "Selection too small • Try again";
                }
            }
        }

        private void UpdateMagnifier(Point mousePos)
        {
            var screenPos = PointToScreen(mousePos);
            
            var srcX = Math.Max(0, screenPos.X - MagnifierSize / (2 * MagnifierZoom));
            var srcY = Math.Max(0, screenPos.Y - MagnifierSize / (2 * MagnifierZoom));
            
            try
            {
                IntPtr desktopDC = GetDC(IntPtr.Zero);
                IntPtr memDC = _magnifierGraphics.GetHdc();
                
                BitBlt(memDC, 0, 0, MagnifierSize / MagnifierZoom, MagnifierSize / MagnifierZoom,
                    desktopDC, srcX, srcY, SRCCOPY);
                
                _magnifierGraphics.ReleaseHdc(memDC);
                ReleaseDC(IntPtr.Zero, desktopDC);
            }
            catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            var fadeIn = (byte)(180 * EaseOutCubic(_animationProgress));
            using var fadeBrush = new SolidBrush(Color.FromArgb(fadeIn, 0, 0, 0));
            g.FillRectangle(fadeBrush, ClientRectangle);

            if (_selectionRect.Width > 0 && _selectionRect.Height > 0)
            {
                g.SetClip(_selectionRect, CombineMode.Exclude);
                using var dimRegionBrush = new SolidBrush(Color.FromArgb(fadeIn, 0, 0, 0));
                g.FillRectangle(dimRegionBrush, ClientRectangle);
                g.ResetClip();

                var shadowRect = Rectangle.Inflate(_selectionRect, 3, 3);
                for (int i = 0; i < 3; i++)
                {
                    using var shadowPenInner = new Pen(Color.FromArgb(50 - i * 15, 0, 0, 0), 1);
                    g.DrawRectangle(shadowPenInner, shadowRect.X - i, shadowRect.Y - i, shadowRect.Width + i * 2, shadowRect.Height + i * 2);
                }

                var animatedWidth = _selectionPen.Width * EaseOutCubic(_animationProgress);
                using var animPen = new Pen(Color.FromArgb(0, 132, 255), animatedWidth);
                animPen.DashStyle = DashStyle.Solid;
                g.DrawRectangle(animPen, _selectionRect);

                using var cornerPen = new Pen(Color.FromArgb(255, 0, 132, 255), 3);
                var cornerSize = 8;
                
                g.DrawLine(cornerPen, _selectionRect.X, _selectionRect.Y, _selectionRect.X + cornerSize, _selectionRect.Y);
                g.DrawLine(cornerPen, _selectionRect.X, _selectionRect.Y, _selectionRect.X, _selectionRect.Y + cornerSize);
                
                g.DrawLine(cornerPen, _selectionRect.Right, _selectionRect.Y, _selectionRect.Right - cornerSize, _selectionRect.Y);
                g.DrawLine(cornerPen, _selectionRect.Right, _selectionRect.Y, _selectionRect.Right, _selectionRect.Y + cornerSize);
                
                g.DrawLine(cornerPen, _selectionRect.X, _selectionRect.Bottom, _selectionRect.X + cornerSize, _selectionRect.Bottom);
                g.DrawLine(cornerPen, _selectionRect.X, _selectionRect.Bottom, _selectionRect.X, _selectionRect.Bottom - cornerSize);
                
                g.DrawLine(cornerPen, _selectionRect.Right, _selectionRect.Bottom, _selectionRect.Right - cornerSize, _selectionRect.Bottom);
                g.DrawLine(cornerPen, _selectionRect.Right, _selectionRect.Bottom, _selectionRect.Right, _selectionRect.Bottom - cornerSize);

                if (_selectionRect.Width > 50 && _selectionRect.Height > 30)
                {
                    var sizeText = $"{_selectionRect.Width} × {_selectionRect.Height}";
                    using var sizeFont = new Font("Segoe UI", 9, FontStyle.Regular);
                    using var sizeBrush = new SolidBrush(Color.FromArgb(220, 255, 255, 255));
                    var textSize = g.MeasureString(sizeText, sizeFont);
                    var textBgRect = new Rectangle(
                        _selectionRect.Right - (int)textSize.Width - 10,
                        _selectionRect.Bottom + 5,
                        (int)textSize.Width + 10,
                        (int)textSize.Height + 6
                    );
                    using var textBgBrush = new SolidBrush(Color.FromArgb(200, 0, 0, 0));
                    g.FillRectangle(textBgBrush, textBgRect);
                    g.DrawString(sizeText, sizeFont, sizeBrush, textBgRect, _stringFormat);
                }

                DrawMagnifier(g);
            }

            DrawInstructions(g);
            
            DrawGoogleStyleHint(g);
        }

        private void DrawMagnifier(Graphics g)
        {
            var magnifierRect = new Rectangle(
                _lastMousePos.X + 20,
                _lastMousePos.Y + 20,
                MagnifierSize,
                MagnifierSize
            );

            if (magnifierRect.Right > ClientRectangle.Right)
                magnifierRect.X = _lastMousePos.X - MagnifierSize - 20;
            
            if (magnifierRect.Bottom > ClientRectangle.Bottom)
                magnifierRect.Y = _lastMousePos.Y - MagnifierSize - 20;

            magnifierRect.X = Math.Max(0, magnifierRect.X);
            magnifierRect.Y = Math.Max(0, magnifierRect.Y);

            using var magnifierBgBrush = new SolidBrush(Color.FromArgb(255, 45, 45, 45));
            g.FillRectangle(magnifierBgBrush, magnifierRect);
            
            using var borderPen = new Pen(Color.FromArgb(255, 0, 132, 255), 3);
            g.DrawRectangle(borderPen, magnifierRect);

            var innerRect = new Rectangle(magnifierRect.X + 4, magnifierRect.Y + 4, MagnifierSize - 8, MagnifierSize - 8);
            
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(_magnifierBitmap, innerRect, 0, 0, MagnifierSize, MagnifierSize, GraphicsUnit.Pixel);

            var crossX = innerRect.X + innerRect.Width / 2;
            var crossY = innerRect.Y + innerRect.Height / 2;
            using var crossPen = new Pen(Color.FromArgb(200, 255, 0, 0), 1);
            g.DrawLine(crossPen, crossX - 10, crossY, crossX + 10, crossY);
            g.DrawLine(crossPen, crossX, crossY - 10, crossX, crossY + 10);
        }

        private void DrawInstructions(Graphics g)
        {
            var instructionY = ClientRectangle.Height - 60;
            
            using var instructionBg = new SolidBrush(Color.FromArgb(180, 30, 30, 30));
            var bgRect = new Rectangle(0, instructionY - 15, ClientRectangle.Width, 45);
            g.FillRectangle(instructionBg, bgRect);

            var textColor = Color.FromArgb(255, 255, 255, 255);
            using var textBrush = new SolidBrush(textColor);
            
            g.DrawString(_instructionText, _instructionFont, textBrush, 
                ClientRectangle.Width / 2, instructionY + 5, _stringFormat);
        }

        private void DrawGoogleStyleHint(Graphics g)
        {
            if (!_isSelecting && _selectionRect.Width == 0)
            {
                var hintText = "Circle to Search";
                using var hintFont = new Font("Segoe UI", 28, FontStyle.Regular);
                using var hintBrush = new SolidBrush(Color.FromArgb(200, 255, 255, 255));
                
                var hintSize = g.MeasureString(hintText, hintFont);
                var hintX = (ClientRectangle.Width - hintSize.Width) / 2;
                var hintY = ClientRectangle.Height / 3;
                
                g.DrawString(hintText, hintFont, hintBrush, hintX, hintY);
            }
        }

        private float EaseOutCubic(float t)
        {
            return (float)(1 - Math.Pow(1 - t, 3));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            animationTimer?.Stop();
            animationTimer?.Dispose();
            
            _magnifierGraphics?.Dispose();
            _magnifierBitmap?.Dispose();
            _selectionPen?.Dispose();
            _shadowPen?.Dispose();
            _dimBrush?.Dispose();
            _instructionBrush?.Dispose();
            _instructionFont?.Dispose();
            _stringFormat?.Dispose();
            
            base.OnFormClosing(e);
        }
    }
}