using Bobiverse.AgentBase;

namespace PriorityAgent
{
    /// <summary>PRI-01: model, context, and effort flags for the Priority exe.</summary>
    static class PriorityStartSettings
    {
        internal static string Model = "";
        internal static string Context = "";
        internal static string Effort = "";
        /// <summary>Null when the weights row has no mcps object; otherwise enabled MCP ids.</summary>
        internal static IReadOnlyList<string>? WeightsEnabledMcps;
        internal static IReadOnlyDictionary<string, string>? WeightsMcpInfoUrls;
        static bool _weightsLoaded;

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

        internal static void LoadWeightsRowIfNeeded()
        {
            if (_weightsLoaded) return;
            _weightsLoaded = true;
            BaseAgent? row = ConsoleWait.WithWait("models", () => BaseAgent.Load("Priority"));
            if (row == null) return;
            if (Model.Length == 0) Model = row.Model;
            if (Context.Length == 0) Context = row.Context;
            if (Effort.Length == 0) Effort = row.Effort;
            WeightsEnabledMcps = row.EnabledMcps;
            WeightsMcpInfoUrls = row.McpInfoUrls;
        }

        internal static void FillFromWebhookIfMissing() => LoadWeightsRowIfNeeded();

        internal const string HelpText =
            "  --model <id>          models-webhook model (PRI-01)\r\n" +
            "  --context <n>         models-webhook context (PRI-01)\r\n" +
            "  --effort <level>      models-webhook effort (PRI-01)\r\n";
    }
}