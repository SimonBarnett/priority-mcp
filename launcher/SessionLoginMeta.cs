using System.Text.Json;

namespace PriorityAgent;

/// <summary>
/// FR #388 / FR-006: session identity records priorityUserLogin and userLoginSource.
/// </summary>
public static class SessionLoginMeta
{
    public const string SourceClient = "client";
    public const string SourceSaved = "saved";
    public const string SourceFlag = "flag";
    public const string SourceCredman = "credman";

    public static string ClassifySource(string? hoursUserArg, string? typedAnswer, string? savedLogin)
    {
        if (!string.IsNullOrWhiteSpace(hoursUserArg))
            return SourceFlag;
        if (!string.IsNullOrWhiteSpace(typedAnswer))
            return SourceClient;
        string saved = (savedLogin ?? "").Trim();
        if (saved.Length > 0 && BobHours.IsPriorityUserLogin(saved))
            return SourceSaved;
        return SourceClient;
    }

    public static void WriteIdentity(string sessionDir, string userLogin, string source, string? credmanUserLogin = null)
    {
        Directory.CreateDirectory(sessionDir);
        string path = Path.Combine(sessionDir, "identity.json");
        if (File.Exists(path))
            return;
        var payload = new Dictionary<string, string>
        {
            ["priorityUserLogin"] = userLogin,
            ["userLoginSource"] = source,
        };
        string credman = (credmanUserLogin ?? userLogin).Trim();
        if (credman.Length > 0)
            payload["credmanUserLogin"] = credman;
        File.WriteAllText(path, JsonSerializer.Serialize(payload));
    }

    public static bool TryReadCredmanUser(string sessionDir, out string credmanUser, out string priorityUser, out string source)
    {
        credmanUser = "";
        priorityUser = "";
        source = "";
        string path = Path.Combine(sessionDir, "identity.json");
        if (!File.Exists(path))
            return false;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.TryGetProperty("priorityUserLogin", out var pri) && pri.ValueKind == JsonValueKind.String)
                priorityUser = (pri.GetString() ?? "").Trim();
            if (doc.RootElement.TryGetProperty("userLoginSource", out var src) && src.ValueKind == JsonValueKind.String)
                source = (src.GetString() ?? "").Trim();
            if (doc.RootElement.TryGetProperty("credmanUserLogin", out var cred) && cred.ValueKind == JsonValueKind.String)
                credmanUser = (cred.GetString() ?? "").Trim();
            else
                credmanUser = priorityUser;
            return priorityUser.Length > 0;
        }
        catch
        {
            return false;
        }
    }

    public static void WriteHoursRoutingLogin(string sessionDir, string userLogin, BobHours.CustomerHoursConfig routing)
    {
        Directory.CreateDirectory(sessionDir);
        string path = Path.Combine(sessionDir, "hours-routing.json");
        if (File.Exists(path))
            return;
        File.WriteAllText(path, JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["on_behalf_of"] = userLogin,
            ["customer"] = routing.Customer,
            ["project"] = routing.Project,
            ["priority_project"] = routing.PriorityProject,
            ["wbs_status"] = routing.WbsStatus,
        }));
    }
}
