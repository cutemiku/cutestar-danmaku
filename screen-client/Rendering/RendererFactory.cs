using Cutestar.Screen.Models;

namespace Cutestar.Screen.Rendering;

/// <summary>
/// 按 RendererMode 创建渲染器。
/// Auto 模式下优先尝试 GPU 渲染，失败自动降级到软件渲染。
/// </summary>
public static class RendererFactory
{
    public static IDanmakuRenderer Create(OverlayConfig config, System.Windows.Controls.Panel host, Func<double> getPixelsPerDip)
    {
        var mode = config.RendererMode.ToLowerInvariant();

        if (mode == "auto")
        {
            try
            {
                var gpu = new GpuDanmakuRenderer(config);
                gpu.Start();
                return gpu;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[RendererFactory] GPU 初始化失败，降级到软件渲染: {ex.Message}");
            }
            return CreateSoftware(config, host, getPixelsPerDip);
        }

        if (mode == "gpu")
        {
            try
            {
                var gpu = new GpuDanmakuRenderer(config);
                gpu.Start();
                return gpu;
            }
            catch (Exception ex)
            {
                // 显式选择 Gpu 时也不能让初始化异常冒到 UI 线程（否则主窗口卡死）。
                // 记录到运行日志并回退软件渲染，保证任何配置下程序都能启动。
                System.Diagnostics.Debug.WriteLine($"[RendererFactory] GPU 初始化失败，降级到软件渲染: {ex.Message}");
                Cutestar.Screen.Services.ScreenLog.Write($"[RendererFactory] GPU 渲染不可用，已回退软件渲染: {ex.Message}");
                return CreateSoftware(config, host, getPixelsPerDip);
            }
        }

        // software 或其他值
        return CreateSoftware(config, host, getPixelsPerDip);
    }

    private static IDanmakuRenderer CreateSoftware(OverlayConfig config, System.Windows.Controls.Panel host, Func<double> getPixelsPerDip)
    {
        var renderer = new SoftwareDanmakuRenderer(host, getPixelsPerDip);
        renderer.SetConfig(config);
        return renderer;
    }
}
