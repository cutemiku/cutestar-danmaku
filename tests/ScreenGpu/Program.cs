using System.Diagnostics;
using Cutestar.Screen.Models;
using Cutestar.Screen.Rendering;

// 需要可见的 Windows 桌面。直接使用 GPU 类，避免软件回退掩盖回归。
internal static class Program
{
    [STAThread]
    private static int Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        var screen = Screen.AllScreens[0].Bounds;
        var area = new Rectangle(screen.Right - 440, screen.Top, 440, 75);
        using var panel = new Form
        {
            FormBorderStyle = FormBorderStyle.None,
            StartPosition = FormStartPosition.Manual,
            Bounds = area,
            ShowInTaskbar = false,
            BackColor = Color.Black,
            TopMost = true
        };
        panel.Show();
        Application.DoEvents();

        using var buffer = new Bitmap(area.Width, area.Height);
        using var graphics = Graphics.FromImage(buffer);
        int LeftEdge()
        {
            graphics.CopyFromScreen(area.Location, Point.Empty, area.Size);
            for (int x = 0; x < area.Width; x += 2)
            for (int y = 0; y < area.Height; y += 2)
            {
                var c = buffer.GetPixel(x, y);
                if (c.G > 160 && c.R < 40 && c.B < 40) return x;
            }
            return area.Width;
        }

        try
        {
            using var renderer = new GpuDanmakuRenderer(new OverlayConfig
            {
                LaneHeight = screen.Height, FontSize = 24, DanmakuSpeed = 160, MaxOpacity = 1
            });
            renderer.Start();
            renderer.Push("", "GPU TEST 123456", "#00FF00");
            int first = area.Width, last = area.Width, visible = 0;
            for (int i = 0; i < 9; i++)
            {
                WaitForFrames();
                int x = LeftEdge();
                if (x == area.Width) continue;
                if (visible++ == 0) first = x;
                last = x;
            }
            renderer.Clear();
            WaitForFrames();
            bool cleared = LeftEdge() == area.Width;
            Console.WriteLine($"GPU visible {visible}/9, left edge {first} -> {last}, cleared={cleared}");
            return visible >= 4 && first - last > 40 && cleared ? 0 : 1;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static void WaitForFrames()
    {
        var timer = Stopwatch.StartNew();
        while (timer.ElapsedMilliseconds < 250)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }
}
