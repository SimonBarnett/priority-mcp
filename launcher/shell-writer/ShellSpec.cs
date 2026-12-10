using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace PriorityShell.Writer;

public sealed class ShellSpec
{
    public string UpgradeId { get; set; } = "";
    public string Title { get; set; } = "";
    public string? Note { get; set; }
    public ShellStep[] Steps { get; set; } = [];

    public static ShellSpec ParseJson(string json)
    {
        var spec = JsonSerializer.Deserialize<ShellSpec>(json, JsonOptions)
            ?? throw new ShellSpecException("spec JSON is empty");
        spec.Validate();
        return spec;
    }

    static readonly Regex SafeUpgradeId =
        new(@"^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static bool IsSafeUpgradeId(string? upgradeId)
    {
        if (string.IsNullOrWhiteSpace(upgradeId))
            return false;
        string t = upgradeId.Trim();
        if (t.Contains('/') || t.Contains('\\') || t.Contains(':'))
            return false;
        if (t.Contains("..", StringComparison.Ordinal))
            return false;
        return SafeUpgradeId.IsMatch(t);
    }

    public void Validate()
    {
        if (!IsSafeUpgradeId(UpgradeId))
            throw new ShellSpecException("upgrade_id_unsafe");
        if (string.IsNullOrWhiteSpace(Title))
            throw new ShellSpecException("title is required");
        if (Steps is null || Steps.Length < 1)
            throw new ShellSpecException("at least one step is required");
        foreach (var step in Steps)
            step.Validate();
    }

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };
}

public sealed class ShellStep
{
    public string Kind { get; set; } = "";
    public string Body { get; set; } = "";

    [JsonIgnore]
    public bool IsDbi => Kind.Equals("dbi", StringComparison.OrdinalIgnoreCase);

    [JsonIgnore]
    public bool IsBring => Kind.Equals("bring", StringComparison.OrdinalIgnoreCase);

    public void Validate()
    {
        if (!IsDbi && !IsBring)
            throw new ShellSpecException("step kind must be dbi or bring");
        if (string.IsNullOrWhiteSpace(Body))
            throw new ShellSpecException("step body is required");
    }
}

public sealed class ShellSpecException : Exception
{
    public ShellSpecException(string message) : base(message) { }
}