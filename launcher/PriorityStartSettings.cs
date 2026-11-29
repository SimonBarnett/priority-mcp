using System;

namespace PriorityAgent
{
    /// <summary>PRI-01: model, context, and effort flags for the Priority exe.</summary>
    static class PriorityStartSettings
    {
        internal static string Model = "";
        internal static string Context = "";
        internal static string Effort = "";

        internal static bool TrySet(string which, string value, out string error)
        {
            error = "";
            if (string.IsNullOrWhiteSpace(value) || value.IndexOfAny(new[] { ' ', '\t', '"', '\'', ';', '|', '&', '<', '>' }) >= 0)
            {
                error = which + " value is empty or has a shell metacharacter";
                return false;
            }
            if (which == "model") Model = value;
            else if (which == "context") Context = value;
            else if (which == "effort") Effort = value;
            else
            {
                error = "unknown setting " + which;
                return false;
            }
            return true;
        }

        internal static string DryRunLine()
        {
            return "settings model=" + Model + " context=" + Context + " effort=" + Effort + " source=models-webhook";
        }

        internal static void FillFromWebhookIfMissing()
        {
            if (Model.Length > 0 && Context.Length > 0 && Effort.Length > 0) return;
            string url = (Environment.GetEnvironmentVariable("BOB_MODELS_URL") ?? "").Trim();
            if (url.Length == 0)
            {
                string digest = (Environment.GetEnvironmentVariable("BOB_DIGEST_URL") ?? "").Trim();
                if (digest.Length == 0)
                    digest = (Environment.GetEnvironmentVariable("BOB_DIGEST_REPORT_URL") ?? "").Trim();
                if (digest.Length == 0) url = "https://bob.ntsa.uk/bob/v1/models";
                else
                {
                    try { url = new Uri(digest).GetLeftPart(UriPartial.Authority).TrimEnd('/') + "/bob/v1/models"; }
                    catch { url = "https://bob.ntsa.uk/bob/v1/models"; }
                }
            }
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            string body = http.GetStringAsync(url).GetAwaiter().GetResult();
            using var doc = System.Text.Json.JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("agents", out var agents)) return;
            foreach (var row in agents.EnumerateArray())
            {
                string name = row.TryGetProperty("agent", out var a) && a.ValueKind == System.Text.Json.JsonValueKind.String
                    ? (a.GetString() ?? "") : "";
                if (!string.Equals(name, "Priority", StringComparison.OrdinalIgnoreCase)) continue;
                if (Model.Length == 0 && row.TryGetProperty("model", out var m) && m.ValueKind == System.Text.Json.JsonValueKind.String)
                    Model = (m.GetString() ?? "").Trim();
                if (Context.Length == 0 && row.TryGetProperty("context", out var c) && c.ValueKind == System.Text.Json.JsonValueKind.String)
                    Context = (c.GetString() ?? "").Trim();
                if (Effort.Length == 0 && row.TryGetProperty("effort", out var e) && e.ValueKind == System.Text.Json.JsonValueKind.String)
                    Effort = (e.GetString() ?? "").Trim();
                return;
            }
        }

        internal const string HelpText =
            "  --model <id>          models-webhook model (PRI-01)\r\n" +
            "  --context <n>         models-webhook context (PRI-01)\r\n" +
            "  --effort <level>      models-webhook effort (PRI-01)\r\n";
    }
}
