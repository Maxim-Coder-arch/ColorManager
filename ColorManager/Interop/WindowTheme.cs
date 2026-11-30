using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ColorManager.Interop;

public static class WindowTheme
{
    private const int ImmersiveDarkModeAttribute = 20;
    private const int LegacyImmersiveDarkModeAttribute = 19;

    public static void ApplyDarkTitleBar(Window window)
    {
        var handle = new WindowInteropHelper(window).Handle;

        if (handle == IntPtr.Zero)
        {
            return;
        }

        var enabled = 1;

        if (DwmSetWindowAttribute(handle, ImmersiveDarkModeAttribute, ref enabled, sizeof(int)) != 0)
        {
            DwmSetWindowAttribute(handle, LegacyImmersiveDarkModeAttribute, ref enabled, sizeof(int));
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr windowHandle, int attribute, ref int attributeValue, int attributeSize);
}
