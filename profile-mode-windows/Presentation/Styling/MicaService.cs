using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace profile_mode_windows.Presentation.Styling;

public static class MicaService
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins
    {
        public int Left, Right, Top, Bottom;
    }

    public static void Apply(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;
        if (HwndSource.FromHwnd(handle) is { CompositionTarget: { } target })
            target.BackgroundColor = Colors.Transparent;
        var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        DwmExtendFrameIntoClientArea(handle, ref margins);
        var dark = 1;
        DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
        var backdrop = 2;
        DwmSetWindowAttribute(handle, 38, ref backdrop, sizeof(int));
        var corner = 2;
        DwmSetWindowAttribute(handle, 33, ref corner, sizeof(int));
    }
}