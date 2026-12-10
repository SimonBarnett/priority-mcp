using System.Text.Json.Serialization;

namespace PriorityShell.Grammar;

public sealed class ShellSpec
{
    [JsonPropertyName("upgradeId")]
    public string? UpgradeId { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("note")]
    public string? Note { get; set; }

    [JsonPropertyName("steps")]
    public List<ShellStep>? Steps { get; set; }
}

public sealed class ShellStep
{
    [JsonPropertyName("kind")]
    public string? Kind { get; set; }

    [JsonPropertyName("body")]
    public string? Body { get; set; }
}