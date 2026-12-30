using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace FishPi.Desktop.Helpers;

/// <summary>任务栏按钮闪烁（窗口非前台时提示新消息）。</summary>
public static class TaskbarAttention
{
    private const uint FlashwStop = 0;
    private const uint FlashwAll = 0x00000003;
    private const uint FlashwTimerNoFg = 0x0000000C;

    [StructLayout(LayoutKind.Sequential)]
    private struct FlashWindowInfo
    {
        public uint Size;
        public nint Hwnd;
        public uint Flags;
        public uint Count;
        public uint Timeout;
    }

    [DllImport("user32.dll")]
    private static extern bool FlashWindowEx(ref FlashWindowInfo info);

    public static void StartFlash(Window window)
    {
        var handle = TryGetHandle(window);
        if (handle == nint.Zero)
        {
            return;
        }

        var info = new FlashWindowInfo
        {
            Size = (uint)Marshal.SizeOf<FlashWindowInfo>(),
            Hwnd = handle,
            Flags = FlashwAll | FlashwTimerNoFg,
            Count = uint.MaxValue,
            Timeout = 0,
        };
        FlashWindowEx(ref info);
    }

    public static void StopFlash(Window window)
    {
        var handle = TryGetHandle(window);
        if (handle == nint.Zero)
        {
            return;
        }

        var info = new FlashWindowInfo
        {
            Size = (uint)Marshal.SizeOf<FlashWindowInfo>(),
            Hwnd = handle,
            Flags = FlashwStop,
            Count = 0,
            Timeout = 0,
        };
        FlashWindowEx(ref info);
    }

    private static nint TryGetHandle(Window window)
    {
        try
        {
            return new WindowInteropHelper(window).Handle;
        }
        catch (InvalidOperationException)
        {
            return nint.Zero;
        }
    }
}