using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace FishPi.Desktop.Helpers;

/// <summary>任务栏按钮闪烁（窗口非前台时提示新消息）。</summary>
public static class TaskbarAttention
{
    private const uint FlashwStop = 0;
    private const uint FlashwTray = 0x00000002;
    private const uint FlashwTimerNoFg = 0x0000000C;

    [DllImport("user32.dll")]
    private static extern bool FlashWindow(nint hWnd, uint dwFlags);

    public static void StartFlash(Window window)
    {
        if (!window.IsVisible)
        {
            return;
        }

        var handle = new WindowInteropHelper(window).Handle;
        if (handle == nint.Zero)
        {
            return;
        }

        FlashWindow(handle, FlashwTray | FlashwTimerNoFg);
    }

    public static void StopFlash(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == nint.Zero)
        {
            return;
        }

        FlashWindow(handle, FlashwStop);
    }
}