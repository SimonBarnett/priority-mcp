namespace PriorityAgent;

/// <summary>Shared launcher helpers (command line, connections status, session files).</summary>
public static class LauncherSupport
{
    public const int MaxWindowsCommandLineLength = 32_000;

    /// <summary>Default hosted Priority MCP (FR #669). Interactive start must preserve this URL.</summary>
    public const string HostedMcpUrl = "https://priority-mcp.ntsa.uk/mcp";

    /// <summary>FR #669: true when PRIORITY_AGENT_MCP_LOCAL / --mcp-local opts into local stdio.</summary>
    public static bool PreferLocalMcpStdio(string? envOrFlag)
    {
        string v = (envOrFlag ?? "").Trim().ToLowerInvariant();
        return v is "1" or "true" or "yes" or "on" or "local" or "stdio";
    }

    /// <summary>FR #669: grok mcp list value looks like an HTTP(S) MCP registration.</summary>
    public static bool IsHostedMcpRegistration(string? current)
    {
        string t = (current ?? "").Trim();
        if (t.Length == 0) return false;
        if (t.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) return true;
        if (t.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return true;
        // grok mcp list may prefix transport, e.g. "http https://priority-mcp.ntsa.uk/mcp"
        if (t.Contains("https://", StringComparison.OrdinalIgnoreCase)) return true;
        if (t.Contains("http://", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>
    /// FR #669: what EnsureGrokMcp should do. Hosted URLs are never replaced unless local stdio is opted in.
    /// </summary>
    public static string DecideGrokMcpAction(string? current, string localWant, bool preferLocal)
    {
        string cur = (current ?? "").Trim();
        string want = (localWant ?? "").Trim();
        if (preferLocal)
        {
            if (cur.Equals(want, StringComparison.OrdinalIgnoreCase)) return "keep-local";
            return "register-local";
        }
        if (IsHostedMcpRegistration(cur)) return "keep-hosted";
        // A local stdio catalog is the priority-mcp clone. Default start replaces it with the hosted MCP.
        return "register-hosted";
    }

    /// <summary>Windows signed-in user as DOMAIN\user (for the launch brief / hours context).</summary>
    public static string WindowsLoggedInUser()
    {
        try
        {
            string domain = (Environment.UserDomainName ?? "").Trim();
            string user = (Environment.UserName ?? "").Trim();
            if (domain.Length > 0 && user.Length > 0
                && !domain.Equals(user, StringComparison.OrdinalIgnoreCase))
                return domain + "\\" + user;
            return user.Length > 0 ? user : "(unknown)";
        }
        catch
        {
            return "(unknown)";
        }
    }

    /// <summary>One line for the agent brief: who must be used when recording hours.</summary>
    public static string HoursRecordingUserBriefLine(string priorityUserLogin, string? windowsLoggedInUser = null)
    {
        string login = (priorityUserLogin ?? "").Trim();
        if (login.Length == 0) login = "(unknown)";
        string win = string.IsNullOrWhiteSpace(windowsLoggedInUser) ? WindowsLoggedInUser() : windowsLoggedInUser.Trim();
        return "Hours recording user: use on_behalf_of and username = " + login
            + " (this session's Medatech / Priority login; Windows signed-in user is " + win + ").";
    }

    public static bool ConnectionFileExists(string path) => File.Exists(path);

    public static string ConnectionFileStatus(string customer, string path, bool exists) =>
        $"connections file for {customer} {(exists ? "exists" : "MISSING - ask Haitch for it")}: {path} (contents not read)";

    public static void WriteSessionMetadata(string sessionDirectory, string rules, object launchMetadata)
    {
        Directory.CreateDirectory(sessionDirectory);
        File.WriteAllText(Path.Combine(sessionDirectory, "rules.md"), rules);
        File.WriteAllText(Path.Combine(sessionDirectory, "launch.json"),
            System.Text.Json.JsonSerializer.Serialize(launchMetadata, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>FR #1022: parse "priority-catalog: …" from grok mcp list output.</summary>
    public static string? ParseGrokMcpListValue(string listOutput, string mcpName)
    {
        string line = (listOutput ?? "").Split('\n').Select(l => l.Trim())
            .FirstOrDefault(l => l.StartsWith(mcpName + ":", StringComparison.OrdinalIgnoreCase)) ?? "";
        return line.Length == 0 ? null : line[(mcpName.Length + 1)..].Trim();
    }

    /// <summary>FR #1026: grok mcp add failed because ~/.grok/config.toml was locked (orphan grok).</summary>
    public static bool GrokMcpAddLooksLikeConfigLock(string? output)
    {
        string t = output ?? "";
        return t.Contains("Access is denied", StringComparison.OrdinalIgnoreCase)
               || t.Contains("access denied", StringComparison.OrdinalIgnoreCase)
               || t.Contains("os error 5", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>FR #1026: retry mcp add when config lock and priority-catalog is still missing from list.</summary>
    public static bool ShouldRetryGrokMcpAdd(int exitCode, string addOutput, string? listOutput, string mcpName, string ensureAction, string localWant)
    {
        if (exitCode == 0) return false;
        string listed = ParseGrokMcpListValue(listOutput ?? "", mcpName) ?? "";
        if (GrokMcpListShowsWantedRegistration(listed, ensureAction, localWant)) return false;
        return GrokMcpAddLooksLikeConfigLock(addOutput);
    }

    /// <summary>FR #1022: after mcp add fails (e.g. config lock), treat existing registration as success.</summary>
    public static bool GrokMcpListShowsWantedRegistration(string? current, string ensureAction, string localWant)
    {
        string cur = (current ?? "").Trim();
        if (cur.Length == 0) return false;
        return ensureAction switch
        {
            "register-hosted" => IsHostedMcpRegistration(cur) || cur.Contains(HostedMcpUrl, StringComparison.OrdinalIgnoreCase),
            "register-local" => cur.Equals((localWant ?? "").Trim(), StringComparison.OrdinalIgnoreCase),
            _ => false,
        };
    }

    /// <summary>True when mcp add stderr looks like a config.toml lock / ACL denial (os error 5).</summary>
    public static bool IsMcpAddAccessDenied(string? stderrOrMessage)
    {
        string t = (stderrOrMessage ?? "").Trim();
        if (t.Length == 0) return false;
        if (t.Contains("Access is denied", StringComparison.OrdinalIgnoreCase)) return true;
        if (t.Contains("os error 5", StringComparison.OrdinalIgnoreCase)) return true;
        if (t.Contains("error 5", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>
    /// Fallback when mcp list is empty under a lock: read ~/.grok/config.toml for [mcp_servers.&lt;name&gt;] url.
    /// Never logs file contents beyond the URL line value.
    /// </summary>
    public static string? ReadMcpUrlFromGrokConfigToml(string? configTomlText, string mcpName)
    {
        if (string.IsNullOrWhiteSpace(configTomlText) || string.IsNullOrWhiteSpace(mcpName)) return null;
        string needle = "[mcp_servers." + mcpName.Trim() + "]";
        string[] lines = configTomlText.Replace("\r\n", "\n").Split('\n');
        bool inSection = false;
        foreach (string raw in lines)
        {
            string line = raw.Trim();
            if (line.StartsWith("[", StringComparison.Ordinal))
            {
                inSection = line.Equals(needle, StringComparison.OrdinalIgnoreCase);
                continue;
            }
            if (!inSection) continue;
            if (!line.StartsWith("url", StringComparison.OrdinalIgnoreCase)) continue;
            int eq = line.IndexOf('=');
            if (eq < 0) continue;
            string val = line[(eq + 1)..].Trim().Trim('"').Trim('\'');
            return string.IsNullOrWhiteSpace(val) ? null : val;
        }
        return null;
    }

    public static string? TryReadGrokConfigToml(string? grokHome)
    {
        try
        {
            string home = string.IsNullOrWhiteSpace(grokHome)
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".grok")
                : grokHome.Trim();
            string path = Path.Combine(home, "config.toml");
            if (!File.Exists(path)) return null;
            return File.ReadAllText(path);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Doctor soft-ok when handshake fails but the wanted MCP is already registered (list or config).</summary>
    public static bool SoftOkMcpDoctor(bool doctorHandshakeOk, string? listedOrConfigUrl, string ensureAction, string localWant) =>
        doctorHandshakeOk || GrokMcpListShowsWantedRegistration(listedOrConfigUrl, ensureAction, localWant);

    /// <summary>Child grok inherits tray TERM=dumb / empty; force a usable terminal type.</summary>
    public static void SanitizeGrokChildEnvironment(System.Diagnostics.ProcessStartInfo psi)
    {
        if (psi?.Environment == null) return;
        try
        {
            string term = "";
            if (psi.Environment.ContainsKey("TERM")) term = psi.Environment["TERM"] ?? "";
            if (string.IsNullOrWhiteSpace(term) || term.Equals("dumb", StringComparison.OrdinalIgnoreCase))
                psi.Environment["TERM"] = "xterm-256color";
        }
        catch { /* Environment block may be locked on some hosts */ }
    }

    /// <summary>True when grok died before a real session (typical Access-denied / bad console race).</summary>
    public static bool IsImmediateGrokFailure(int exitCode, long elapsedMs) =>
        exitCode != 0 && elapsedMs >= 0 && elapsedMs < 4000;

    /// <summary>FR #1022: grok --debug-file under the session dir (after --trust).</summary>
    public static void InsertGrokDebugFile(List<string> grokArgs, string debugLogPath)
    {
        if (string.IsNullOrWhiteSpace(debugLogPath)) return;
        int trust = grokArgs.FindIndex(a => a.Equals("--trust", StringComparison.OrdinalIgnoreCase));
        int insertAt = trust >= 0 ? trust + 1 : grokArgs.Count;
        grokArgs.Insert(insertAt, debugLogPath);
        grokArgs.Insert(insertAt, "--debug-file");
    }

    public static string ReadGrokDebugTail(string debugLogPath, int maxChars = 8000)
    {
        if (string.IsNullOrWhiteSpace(debugLogPath) || !File.Exists(debugLogPath)) return "";
        try
        {
            string text = File.ReadAllText(debugLogPath);
            if (text.Length <= maxChars) return text.Trim();
            return text[^maxChars..].Trim();
        }
        catch
        {
            return "";
        }
    }

    public static List<string> BuildGrokArguments(string workDir, string sessionId, string rules, string brief, bool smoke, string model = "", string effort = "")
    {
        var args = new List<string> { "--cwd", workDir, "--session-id", sessionId, "--trust", "--rules", rules };
        model = (model ?? "").Trim();
        effort = (effort ?? "").Trim().ToLowerInvariant();
        if (model.Length > 0)
        {
            args.Add("--model");
            args.Add(model);
        }
        if (effort == "low" || effort == "medium" || effort == "high")
        {
            args.Add("--reasoning-effort");
            args.Add(effort);
        }
        if (smoke) args.AddRange(new[] { "--max-turns", "4", "-p" });
        args.Add(brief);
        return args;
    }

    public static int WindowsCommandLineLength(string executable, IEnumerable<string> arguments) =>
        string.Join(' ', new[] { QuoteWindowsArgument(executable) }.Concat(arguments.Select(QuoteWindowsArgument))).Length + 1;

    public static int ValidateWindowsCommandLine(string executable, IEnumerable<string> arguments, string operation)
    {
        int length = WindowsCommandLineLength(executable, arguments);
        if (length > MaxWindowsCommandLineLength)
            throw new InvalidOperationException($"{operation} command line is {length} characters; Windows limit guard is {MaxWindowsCommandLineLength}. Reduce the prompt or rules content.");
        return length;
    }

    static string QuoteWindowsArgument(string value)
    {
        if (value.Length > 0 && !value.Any(char.IsWhiteSpace) && !value.Contains('"')) return value;
        var result = new System.Text.StringBuilder("\"");
        int slashes = 0;
        foreach (char c in value)
        {
            if (c == '\\') { slashes++; continue; }
            if (c == '"')
            {
                result.Append('\\', slashes * 2 + 1).Append('"');
                slashes = 0;
                continue;
            }
            result.Append('\\', slashes).Append(c);
            slashes = 0;
        }
        result.Append('\\', slashes * 2).Append('"');
        return result.ToString();
    }
}