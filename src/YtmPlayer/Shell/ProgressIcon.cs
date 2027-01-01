using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using YtmPlayer.Player;

namespace YtmPlayer.Shell;

/// <summary>
/// The app's mark is a seek bar bent into a ring, so it can show the real thing: how far the song has got.
/// Draws it for the notification area and for the taskbar button. Same shape as build/icons.ps1.
/// </summary>
internal sealed class ProgressIcon(nint hwnd, Microsoft.UI.Windowing.AppWindow window, TrayIcon tray)
{
    private const int Steps = 72; // five degrees each: finer steps cannot be seen at icon size
    private nint _big, _small;
    private int _shown = -1;

    /// <summary>Puts the icon in step with the song; without one, or when switched off, the plain mark returns.</summary>
    public void Update(PlayerState s, bool enabled)
    {
        var step = enabled && s is { HasTrack: true, Ad: false, Duration: > 0 }
            ? (int)Math.Round(Math.Clamp(s.Position / s.Duration, 0, 1) * Steps)
            : -1;
        if (step == _shown) return;
        _shown = step;

        var dpi = Native.GetDpiForWindow(hwnd);
        int smallSize = Native.GetSystemMetricsForDpi(49, dpi), bigSize = Native.GetSystemMetricsForDpi(11, dpi);
        if (step < 0) tray.SetIcon(Native.LoadIcon("App.ico", dpi));
        else tray.SetIcon(Draw(smallSize, step));

        var (oldBig, oldSmall) = (_big, _small);
        _big = step < 0 ? Native.LoadIcon("App.ico", dpi, bigSize) : Draw(bigSize, step);
        _small = step < 0 ? Native.LoadIcon("App.ico", dpi) : Draw(smallSize, step);
        window.SetTaskbarIcon(Microsoft.UI.Win32Interop.GetIconIdFromIcon(_big));
        Native.SendMessageW(hwnd, Native.WM_SETICON, 1, _big);
        Native.SendMessageW(hwnd, Native.WM_SETICON, 0, _small);
        if (oldBig != 0) Native.DestroyIcon(oldBig);
        if (oldSmall != 0) Native.DestroyIcon(oldSmall);
    }

    private static nint Draw(int size, int step)
    {
        using var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.ScaleTransform(size / 256f, size / 256f);
            var small = size <= 24;
            float width = small ? 30 : 19, radius = small ? 90 : 95, sweep = 360f * step / Steps;

            using var disc = new LinearGradientBrush(new RectangleF(0, 0, 256, 256), Color.FromArgb(44, 44, 44), Color.FromArgb(13, 13, 13), 90f);
            g.FillEllipse(disc, 4, 4, 248, 248);
            var ring = new RectangleF(128 - radius, 128 - radius, 2 * radius, 2 * radius);
            using var rest = new Pen(Color.FromArgb(90, 90, 90), width);
            g.DrawEllipse(rest, ring);
            if (step > 0)
            {
                using var done = new Pen(Color.FromArgb(255, 0, 51), width) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawArc(done, ring, 270, sweep);
            }
            if (!small)
            {
                var a = (sweep - 90) * Math.PI / 180;
                g.FillEllipse(Brushes.White, (float)(128 + radius * Math.Cos(a)) - 18, (float)(128 + radius * Math.Sin(a)) - 18, 36, 36);
            }
            float left = small ? 100 : 106, right = small ? 176 : 170, half = small ? 46 : 40;
            PointF[] play = [new(left, 128 - half), new(right, 128), new(left, 128 + half)];
            using var edge = new Pen(Color.White, 12) { LineJoin = LineJoin.Round };
            g.FillPolygon(Brushes.White, play);
            g.DrawPolygon(edge, play);
        }
        return bitmap.GetHicon();
    }
}
