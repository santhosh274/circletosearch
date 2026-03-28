using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace Capture
{
    public static class ScreenCapture
    {
        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        public static byte[] CaptureRegion(Rectangle region)
        {
            if (region.Width <= 0 || region.Height <= 0)
                return Array.Empty<byte>();

            using var bitmap = new Bitmap(region.Width, region.Height, PixelFormat.Format32bppArgb);
            using var graphics = Graphics.FromImage(bitmap);

            graphics.CopyFromScreen(region.X, region.Y, 0, 0, region.Size, CopyPixelOperation.SourceCopy);

            using var ms = new MemoryStream();
            bitmap.Save(ms, ImageFormat.Png);
            return ms.ToArray();
        }

        public static Point GetCursorPosition()
        {
            GetCursorPos(out POINT point);
            return new Point(point.X, point.Y);
        }

        public static byte[] CaptureWithCursor(Rectangle region)
        {
            var cursorPos = GetCursorPosition();
            var offsetCursorX = cursorPos.X - region.X;
            var offsetCursorY = cursorPos.Y - region.Y;

            var result = CaptureRegion(region);

            return result;
        }
    }
}