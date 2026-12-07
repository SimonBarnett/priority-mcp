namespace PriorityAgent;

/// <summary>
/// FR #1016: avoid writing under <c>config\systemprofile</c> when the process is elevated
/// or special-folder resolution points at the default system profile (access denied without admin).
/// </summary>
public static class UserProfilePaths
{
    public const string UserProfileOverrideEnv = "PRIORITY_AGENT_USERPROFILE";
    public const string LocalAppDataOverrideEnv = "PRIORITY_AGENT_LOCALAPPDATA";

    public static string ResolveUserProfile()
    {
        string? o = Environment.GetEnvironmentVariable(UserProfileOverrideEnv);
        if (IsUsableUserProfile(o))
            return Path.GetFullPath(o!.Trim());

        o = Environment.GetEnvironmentVariable("USERPROFILE");
        if (IsUsableUserProfile(o))
            return Path.GetFullPath(o!.Trim());

        string? home = CombineHomePath(
            Environment.GetEnvironmentVariable("HOMEDRIVE"),
            Environment.GetEnvironmentVariable("HOMEPATH"));
        if (IsUsableUserProfile(home))
            return Path.GetFullPath(home!);

        string special = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (IsUsableUserProfile(special))
            return Path.GetFullPath(special);

        throw new InvalidOperationException(
            "Cannot resolve a writable user profile folder. "
            + "Do not run Priority Agent elevated as the default system account; "
            + "use a normal user session or set PRIORITY_AGENT_USERPROFILE.");
    }

    public static string ResolveLocalAppData()
    {
        string? o = Environment.GetEnvironmentVariable(LocalAppDataOverrideEnv);
        if (IsUsableLocalAppData(o))
            return Path.GetFullPath(o!.Trim());

        o = Environment.GetEnvironmentVariable("LOCALAPPDATA");
        if (IsUsableLocalAppData(o))
            return Path.GetFullPath(o!.Trim());

        string underProfile = Path.Combine(ResolveUserProfile(), "AppData", "Local");
        if (IsUsableLocalAppData(underProfile))
            return Path.GetFullPath(underProfile);

        string special = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (IsUsableLocalAppData(special))
            return Path.GetFullPath(special);

        return Path.Combine(Path.GetTempPath(), "PriorityAgent", "localappdata");
    }

    /// <summary>Create <paramref name="dir"/>; on access denied try a temp fallback once.</summary>
    public static string EnsureWritableDirectory(string dir, string fallbackLeaf)
    {
        try
        {
            Directory.CreateDirectory(dir);
            return dir;
        }
        catch (UnauthorizedAccessException)
        {
            string alt = Path.Combine(Path.GetTempPath(), "PriorityAgent", fallbackLeaf);
            Directory.CreateDirectory(alt);
            return alt;
        }
        catch (IOException ex) when (ex.Message.Contains("denied", StringComparison.OrdinalIgnoreCase))
        {
            string alt = Path.Combine(Path.GetTempPath(), "PriorityAgent", fallbackLeaf);
            Directory.CreateDirectory(alt);
            return alt;
        }
    }

    internal static bool IsBlockedProfileRoot(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return true;
        string full = Path.GetFullPath(path.Trim());
        return full.Contains($"{Path.DirectorySeparatorChar}config{Path.DirectorySeparatorChar}systemprofile", StringComparison.OrdinalIgnoreCase)
            || full.EndsWith($"{Path.DirectorySeparatorChar}systemprofile", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsUsableUserProfile(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;
        return !IsBlockedProfileRoot(path);
    }

    static bool IsUsableLocalAppData(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;
        return !IsBlockedProfileRoot(path);
    }

    static string? CombineHomePath(string? drive, string? homePath)
    {
        drive = (drive ?? "").Trim();
        homePath = (homePath ?? "").Trim();
        if (drive.Length == 0 || homePath.Length == 0)
            return null;
        if (!homePath.StartsWith(Path.DirectorySeparatorChar) && !homePath.StartsWith('/'))
            homePath = Path.DirectorySeparatorChar + homePath;
        return drive.TrimEnd(':') + ":" + homePath;
    }
}