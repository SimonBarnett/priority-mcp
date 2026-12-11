// Set the console window / taskbar icon from the running PriorityAgent.exe (not the parent tray icon).
using System.Runtime.InteropServices;

namespace PriorityAgent;

static class ConsoleWindowIcon
{
    const uint WmSetIcon = 0x0080;
    const int IconSmall = 0;
    const int IconBig = 1;

    [DllImport("kernel32.dll")]
    static extern IntPtr GetConsoleWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr ExtractIcon(IntPtr hInst, string lpszExe, int nIconIndex);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr LoadImage(IntPtr hInst, string name, uint type, int cx, int cy, uint load);

    /// <summary>
    /// Apply embedded icon index 0 from <paramref name="exePath"/> to the console window.
    /// No-op when redirected, non-Windows, or the console HWND is missing.
    /// </summary>
    public static bool TryApplyFromExe(string? exePath)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return false;
        if (Console.IsOutputRedirected) return false;
        string path = string.IsNullOrWhiteSpace(exePath)
            ? (Environment.ProcessPath ?? "")
            : exePath.Trim();
        if (path.Length == 0 || !File.Exists(path)) return false;
        try
        {
            IntPtr hwnd = GetConsoleWindow();
            if (hwnd == IntPtr.Zero) return false;
            string ico = Path.Combine(Path.GetDirectoryName(path) ?? "", "priority.ico");
            IntPtr hIcon = File.Exists(ico)
                ? LoadImage(IntPtr.Zero, ico, 1, 0, 0, 0x00000010)
                : IntPtr.Zero;
            if (hIcon == IntPtr.Zero)
                hIcon = ExtractIcon(IntPtr.Zero, path, 0);
            if (hIcon == IntPtr.Zero) return false;
            // Keep hIcon for process lifetime (DestroyIcon would blank the window icon).
            SendMessage(hwnd, WmSetIcon, (IntPtr)IconSmall, hIcon);
            SendMessage(hwnd, WmSetIcon, (IntPtr)IconBig, hIcon);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
