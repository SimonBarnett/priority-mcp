// FR #668: per-user Desktop + Start Menu shortcuts for the shipped PriorityAgent.exe path.
using System.Runtime.InteropServices;

namespace PriorityAgent;

/// <summary>Creates, updates, and removes the per-user Desktop and Start Menu shortcuts.</summary>
static class DesktopShortcut
{
    public const string ShortcutFileName = "Priority Agent.lnk";
    public const string Description = "Priority ERP coding agent (Grok) with priority-mcp skills";

    /// <summary>Write a Windows .lnk. Tests inject a fake; production uses WScript.Shell.</summary>
    public interface IWriter
    {
        void Write(string linkPath, string targetExe, string workingDirectory, string iconLocation, string description);
    }

    public sealed record Result(string LinkPath, string TargetExe, string WorkingDirectory, string IconLocation);

    /// <summary>Embedded icon resource 0 inside the exe (not a sidecar .ico).</summary>
    public static string EmbeddedIconLocation(string targetExe)
    {
        if (string.IsNullOrWhiteSpace(targetExe))
            throw new ArgumentException("target exe is required", nameof(targetExe));
        return Path.GetFullPath(targetExe) + ",0";
    }

    public static string ResolveDesktopDirectory(string? desktopDir = null)
    {
        if (!string.IsNullOrWhiteSpace(desktopDir))
            return Path.GetFullPath(desktopDir);
        string path = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (string.IsNullOrWhiteSpace(path))
            throw new InvalidOperationException("Desktop directory is unavailable.");
        return path;
    }

    public static string ResolveStartMenuProgramsDirectory(string? programsDir = null)
    {
        if (!string.IsNullOrWhiteSpace(programsDir))
            return Path.GetFullPath(programsDir);
        string path = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        if (string.IsNullOrWhiteSpace(path))
            throw new InvalidOperationException("Start Menu Programs directory is unavailable.");
        return path;
    }

    public static string LinkPath(string? desktopDir = null)
        => Path.Combine(ResolveDesktopDirectory(desktopDir), ShortcutFileName);

    public static string StartMenuLinkPath(string? programsDir = null)
        => Path.Combine(ResolveStartMenuProgramsDirectory(programsDir), ShortcutFileName);

    /// <summary>Per-user Start Menu Programs\Bobiverse (overrides machine Bobiverse systray-icon link in UI).</summary>
    public const string BobiverseFolderName = "Bobiverse";
    public const string BobiverseShortcutFileName = "Priority.lnk";

    public static string BobiverseStartMenuLinkPath(string? programsDir = null)
        => Path.Combine(ResolveStartMenuProgramsDirectory(programsDir), BobiverseFolderName, BobiverseShortcutFileName);

    /// <summary>
    /// Create or overwrite the Desktop shortcut so a second install is idempotent.
    /// Icon is always the embedded resource in the target exe (<c>exe,0</c>).
    /// </summary>
    public static Result Ensure(string targetExe, string? desktopDir = null, IWriter? writer = null)
        => WriteOne(LinkPath(desktopDir), targetExe, writer);

    /// <summary>
    /// Create or overwrite the per-user Start Menu Programs shortcut with the exe embedded icon.
    /// </summary>
    public static Result EnsureStartMenu(string targetExe, string? programsDir = null, IWriter? writer = null)
        => WriteOne(StartMenuLinkPath(programsDir), targetExe, writer);

    /// <summary>
    /// All-users Start Menu Bobiverse\Priority.lnk when it exists. Same embedded exe icon.
    /// Skips quietly when the folder is missing or not writable.
    /// </summary>
    public static bool TryRewriteCommonBobiverse(string targetExe)
    {
        string common = Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms);
        if (string.IsNullOrWhiteSpace(common)) return false;
        string link = Path.Combine(common, BobiverseFolderName, BobiverseShortcutFileName);
        if (!File.Exists(link)) return false;
        try
        {
            WriteOne(link, targetExe, null);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Per-user Bobiverse\Priority.lnk with embedded exe icon (not bob-systray.ico).</summary>
    public static Result EnsureBobiverseStartMenu(string targetExe, string? programsDir = null, IWriter? writer = null)
        => WriteOne(BobiverseStartMenuLinkPath(programsDir), targetExe, writer);

    /// <summary>Desktop + Start Menu + Bobiverse Start Menu; all use embedded exe icon.</summary>
    public static (Result Desktop, Result StartMenu, Result Bobiverse) EnsureAll(
        string targetExe,
        string? desktopDir = null,
        string? programsDir = null,
        IWriter? writer = null)
    {
        var desktop = Ensure(targetExe, desktopDir, writer);
        var startMenu = EnsureStartMenu(targetExe, programsDir, writer);
        var bobiverse = EnsureBobiverseStartMenu(targetExe, programsDir, writer);
        return (desktop, startMenu, bobiverse);
    }

    static Result WriteOne(string link, string targetExe, IWriter? writer)
    {
        if (string.IsNullOrWhiteSpace(targetExe))
            throw new ArgumentException("target exe is required", nameof(targetExe));
        string full = Path.GetFullPath(targetExe);
        string work = Path.GetDirectoryName(full) ?? full;
        // Taskbar and Start Menu read the icon embedded in the exe (resource 0).
        string icon = EmbeddedIconLocation(full);
        Directory.CreateDirectory(Path.GetDirectoryName(link)!);
        (writer ?? ComWriter.Instance).Write(link, full, work, icon, Description);
        return new Result(link, full, work, icon);
    }

    /// <summary>Remove the Desktop shortcut if present. Returns true when a file was deleted.</summary>
    public static bool Remove(string? desktopDir = null)
    {
        string link = LinkPath(desktopDir);
        if (!File.Exists(link))
            return false;
        File.Delete(link);
        return true;
    }

    /// <summary>Remove the Start Menu shortcut if present.</summary>
    public static bool RemoveStartMenu(string? programsDir = null)
    {
        string link = StartMenuLinkPath(programsDir);
        if (!File.Exists(link))
            return false;
        File.Delete(link);
        return true;
    }

    public static bool RemoveBobiverseStartMenu(string? programsDir = null)
    {
        string link = BobiverseStartMenuLinkPath(programsDir);
        if (!File.Exists(link))
            return false;
        File.Delete(link);
        return true;
    }

    public static (bool DesktopRemoved, bool StartMenuRemoved, bool BobiverseRemoved) RemoveAll(
        string? desktopDir = null,
        string? programsDir = null)
        => (Remove(desktopDir), RemoveStartMenu(programsDir), RemoveBobiverseStartMenu(programsDir));

    sealed class ComWriter : IWriter
    {
        const int ShcneAssocChanged = 0x08000000;
        const int ShcneUpdateItem = 0x00002000;
        const uint ShcnfPathW = 0x0005;
        const uint ShcnfFlush = 0x1000;

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern void SHChangeNotify(int wEventId, uint uFlags, string? dwItem1, IntPtr dwItem2);

        public static readonly ComWriter Instance = new();

        static void NotifyShell(string linkPath, string targetExe)
        {
            try
            {
                SHChangeNotify(ShcneUpdateItem, ShcnfPathW | ShcnfFlush, linkPath, IntPtr.Zero);
                SHChangeNotify(ShcneUpdateItem, ShcnfPathW | ShcnfFlush, targetExe, IntPtr.Zero);
                SHChangeNotify(ShcneAssocChanged, ShcnfFlush, null, IntPtr.Zero);
            }
            catch { }
        }

        public void Write(string linkPath, string targetExe, string workingDirectory, string iconLocation, string description)
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                throw new PlatformNotSupportedException("Desktop shortcuts require Windows.");
            Type? shellType = Type.GetTypeFromProgID("WScript.Shell")
                ?? throw new InvalidOperationException("WScript.Shell COM progid is unavailable.");
            object shell = Activator.CreateInstance(shellType)
                ?? throw new InvalidOperationException("WScript.Shell could not be created.");
            try
            {
                object shortcut = shellType.InvokeMember(
                    "CreateShortcut",
                    System.Reflection.BindingFlags.InvokeMethod,
                    null,
                    shell,
                    new object[] { linkPath })
                    ?? throw new InvalidOperationException("CreateShortcut returned null.");
                Type shortcutType = shortcut.GetType();
                void Set(string name, object value) =>
                    shortcutType.InvokeMember(name, System.Reflection.BindingFlags.SetProperty, null, shortcut, new[] { value });
                Set("TargetPath", targetExe);
                Set("WorkingDirectory", workingDirectory);
                Set("IconLocation", iconLocation);
                Set("Description", description);
                shortcutType.InvokeMember(
                    "Save",
                    System.Reflection.BindingFlags.InvokeMethod,
                    null,
                    shortcut,
                    null);
                NotifyShell(linkPath, targetExe);
            }
            finally
            {
                if (Marshal.IsComObject(shell))
                    Marshal.FinalReleaseComObject(shell);
            }
        }
    }
}
