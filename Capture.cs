using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace PlayniteScreenshots
{
    internal static class Capture
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Rect { public int Left, Top, Right, Bottom; }
        [DllImport("user32")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] internal static extern uint GetWindowThreadProcessId(IntPtr window, out int pid);
        [DllImport("user32")] private static extern bool GetClientRect(IntPtr window, out Rect rect);
        [DllImport("user32")] private static extern bool ClientToScreen(IntPtr window, ref Point point);
        [DllImport("user32")] private static extern bool IsIconic(IntPtr window);
        [DllImport("user32")] private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);

        private static Rectangle Bounds(IntPtr window)
        {
            var origin = new Point();
            if (window == IntPtr.Zero || window != GetForegroundWindow() || IsIconic(window)
                || !GetClientRect(window, out var r) || !ClientToScreen(window, ref origin))
                return Rectangle.Empty;
            return new Rectangle(origin.X, origin.Y, r.Right, r.Bottom);
        }

        public static Bitmap Read(IntPtr window)
        {
            // Use physical pixels even when Playnite and the game have different DPI settings.
            var previous = SetThreadDpiAwarenessContext(new IntPtr(-3));
            if (previous == IntPtr.Zero) throw new InvalidOperationException("DPI context unavailable");
            Bitmap frame = null;
            try
            {
                var area = Bounds(window);
                if (area.Width <= 0 || area.Height <= 0) return null;
                frame = new Bitmap(area.Width, area.Height, PixelFormat.Format24bppRgb);
                using (var graphics = Graphics.FromImage(frame))
                    graphics.CopyFromScreen(area.Location, Point.Empty, area.Size);
                if (area != Bounds(window)) return null;
                var result = frame;
                frame = null;
                return result;
            }
            finally
            {
                SetThreadDpiAwarenessContext(previous);
                frame?.Dispose();
            }
        }

        internal static string SafeName(string game)
        {
            var name = string.Join("_", game.Split(Path.GetInvalidFileNameChars())).Trim().TrimEnd('.');
            if (name.Length > 90) name = name.Substring(0, 90).TrimEnd(' ', '.');
            if (name.Length == 0 || Regex.IsMatch(name, @"^(CON|PRN|AUX|NUL|COM\d|LPT\d)(\.|$)", RegexOptions.IgnoreCase))
                name = "_" + name;
            return name;
        }

        public static string Save(Bitmap frame, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
                frame.Save(file, ImageFormat.Png);
            return path;
        }
    }
}
