using System.Diagnostics;

namespace PriorityAgent;

/// <summary>FR #1026: help consumers (bob-ear tray) pick a newer tools install over a stale vendor copy.</summary>
public static class InstallPathDiscovery
{
    public const string OverrideExeEnv = "PRIORITY_AGENT_EXE";
    public const string ToolsRootEnv = "PRIORITY_AGENT_TOOLS_ROOT";

    /// <summary>Collect candidate PriorityAgent.exe paths (newest-first probe order for tray).</summary>
    public static IReadOnlyList<string> CollectInstallCandidates(string? toolsRootOverride = null)
    {
        var list = new List<string>();
        void add(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            string full = Path.GetFullPath(path.Trim());
            if (list.Any(p => p.Equals(full, StringComparison.OrdinalIgnoreCase))) return;
            list.Add(full);
        }

        add(Environment.GetEnvironmentVariable(OverrideExeEnv));
        string toolsRoot = (toolsRootOverride ?? Environment.GetEnvironmentVariable(ToolsRootEnv) ?? @"D:\tools").Trim();
        add(Path.Combine(toolsRoot, "PriorityAgent", "PriorityAgent.exe"));
        try
        {
            if (Directory.Exists(toolsRoot))
            {
                foreach (var dir in Directory.EnumerateDirectories(toolsRoot, "PriorityAgent*", SearchOption.TopDirectoryOnly))
                    add(Path.Combine(dir, "PriorityAgent.exe"));
            }
        }
        catch { }
        add(Path.Combine(@"C:\tools", "PriorityAgent", "PriorityAgent.exe"));
        try
        {
            string cTools = @"C:\tools";
            if (Directory.Exists(cTools))
            {
                foreach (var dir in Directory.EnumerateDirectories(cTools, "PriorityAgent*", SearchOption.TopDirectoryOnly))
                    add(Path.Combine(dir, "PriorityAgent.exe"));
            }
        }
        catch { }
        add(Environment.ProcessPath);
        string baseDir = Path.Combine(AppContext.BaseDirectory, "PriorityAgent.exe");
        add(baseDir);
        return list;
    }

    /// <summary>Return X.Y.Z from ProductVersion / InformationalVersion when present.</summary>
    public static Version? TryReadProductVersion(string exePath)
    {
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath)) return null;
        try
        {
            var fvi = FileVersionInfo.GetVersionInfo(exePath);
            string raw = (fvi.ProductVersion ?? fvi.FileVersion ?? "").Trim();
            if (raw.Length == 0) return null;
            raw = raw.Split('+')[0].Trim();
            var parts = raw.Split('.', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) return null;
            int major = int.Parse(parts[0]);
            int minor = int.Parse(parts[1]);
            int build = parts.Length > 2 && int.TryParse(parts[2], out int b) ? b : 0;
            int rev = parts.Length > 3 && int.TryParse(parts[3], out int r) ? r : 0;
            return new Version(major, minor, build, rev);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Pick the highest version among existing files; ties prefer the first candidate in the list.</summary>
    public static string? PickNewestExistingExe(IEnumerable<string> candidates)
    {
        string? bestPath = null;
        Version? bestVer = null;
        foreach (string path in candidates)
        {
            if (!File.Exists(path)) continue;
            var ver = TryReadProductVersion(path);
            if (ver is null)
            {
                if (bestPath is null) bestPath = path;
                continue;
            }
            if (bestVer is null || ver > bestVer)
            {
                bestVer = ver;
                bestPath = path;
            }
        }
        return bestPath;
    }
}