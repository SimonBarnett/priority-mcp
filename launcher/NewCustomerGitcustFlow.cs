using System.Text.Json;

namespace PriorityAgent;

/// <summary>FR #813: new customer → Plan MCP + CredMan + OData connections + dual POST /gitcust.</summary>
public static class NewCustomerGitcustFlow
{
    public delegate string? AskLine(string prompt);
    public delegate void LogLine(string message);

    public sealed class RunContext
    {
        public required string PasswordsDir { get; init; }
        public required string Owner { get; init; }
        public required string Topic { get; init; }
        public required AskLine Ask { get; init; }
        public required LogLine Info { get; init; }
        public required LogLine Err { get; init; }
        public GitcustClient? Gitcust { get; init; }
        public Func<string, string, Task<string>>? FetchODataCustomerJson { get; init; }
        /// <summary>base, company, username, password. Password must not be logged.</summary>
        public Func<string, string, string, string, Task>? CheckOData { get; init; }
        public string? LastMedatechUsername { get; init; }
        public bool HasStoredMedatechPassword { get; init; }
        public string? PlanMcpUrl { get; init; }
        public bool PlanMode { get; init; }
        public IList<GitcustPostRecord>? PostAudit { get; init; }
    }

    public static int Run(RunContext ctx)
    {
        string planMcp = ctx.PlanMcpUrl ?? PlanSkillDagMcp.ResolvePlanMcpFromEnvironment();
        bool planMode = ctx.PlanMode || PlanSkillDagMcp.PlanModeFromEnvironment();
        if (!PlanSkillDagMcp.UsesPlanMcp(planMcp, planMode))
        {
            ctx.Err("New customer requires Plan mode with Plan skill DAG MCP at " + PlanSkillDagMcp.PlanMcpUrl);
            return 2;
        }
        ctx.Info("Plan MCP: " + planMcp + " skill: " + PlanSkillDagMcp.CustomerSetupSkillId);

        string? odataBase = ODataAllowlist.ResolveBase();
        if (odataBase is null)
        {
            ctx.Err("OData base is missing or not allowlisted.");
            return 2;
        }

        string custNo = "";
        bool promptPassword = false;
        bool passwordCollected = false;
        string? typedPassword = null;
        string boundUser = "";
        bool odataChecked = false;
        string company = ODataAllowlist.Company;
        string customerKey = "";
        string firstFolder = "";
        string folderTitle = "";
        int step = 0;
        while (step < 6)
        {
            if (step == 0)
            {
                string? raw = ctx.Ask("Medatech customer number: ");
                if (ConsoleQuestions.IsBack(raw))
                    return 4;
                custNo = raw?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(custNo))
                {
                    ctx.Err("Medatech customer number is required.");
                    return 2;
                }
                step = 1;
            }
            else if (step == 1)
            {
                string? usernamePrompt = MedatechCredManSession.FormatUsernamePrompt(ctx.LastMedatechUsername);
                string? typedUser = ctx.Ask(usernamePrompt)?.Trim();
                if (ConsoleQuestions.IsBack(typedUser))
                {
                    step = 0;
                    continue;
                }
                bool emptyEnter = string.IsNullOrEmpty(typedUser);
                var cred = MedatechCredManSession.Resolve(ctx.LastMedatechUsername, typedUser, emptyEnter, ctx.HasStoredMedatechPassword);
                if (!cred.Ok || string.IsNullOrWhiteSpace(cred.Username))
                {
                    ctx.Err(cred.Detail ?? "CredMan username unresolved.");
                    return 2;
                }
                boundUser = cred.Username!;
                promptPassword = cred.ShouldPromptPassword;
                step = promptPassword ? 2 : 3;
            }
            else if (step == 2)
            {
                string? secret = ctx.Ask(MedatechCredManSession.PasswordPromptMasked());
                if (ConsoleQuestions.IsBack(secret))
                {
                    step = 1;
                    continue;
                }
                typedPassword = secret;
                passwordCollected = true;
                step = 3;
            }
            else if (step == 3 && !odataChecked)
            {
                bool runLiveCheck = ctx.CheckOData is not null || ctx.FetchODataCustomerJson is null;
                if (runLiveCheck)
                {
                    string? odataPassword = passwordCollected ? typedPassword : CredManStore.ReadPassword();
                    if (string.IsNullOrEmpty(odataPassword))
                    {
                        ctx.Err("Medatech password is required for the OData check.");
                        return 2;
                    }
                    ctx.Info("OData " + ODataAllowlist.WebUrl);
                    ctx.Info("Priority company " + company);
                    try
                    {
                        if (ctx.CheckOData is not null)
                            ctx.CheckOData(odataBase, company, boundUser, odataPassword).GetAwaiter().GetResult();
                        else
                            new ODataCustomerFetcher().CheckAsync(odataBase, company, boundUser, odataPassword).GetAwaiter().GetResult();
                    }
                    catch (Exception ex)
                    {
                        ctx.Err("OData connection failed: " + ex.Message);
                        return 2;
                    }
                }
                odataChecked = true;
            }
            else if (step == 3)
            {
                string? keyRaw = ctx.Ask("Customer repo key (lowercase, e.g. rees): ");
                if (ConsoleQuestions.IsBack(keyRaw))
                {
                    odataChecked = false;
                    step = promptPassword ? 2 : 1;
                    continue;
                }
                customerKey = keyRaw?.Trim().ToLowerInvariant() ?? "";
                if (string.IsNullOrWhiteSpace(customerKey))
                {
                    ctx.Err("Customer key required.");
                    return 2;
                }
                step = 4;
            }
            else if (step == 4)
            {
                string? folderRaw = ctx.Ask("First subfolder (SC/SO id, e.g. SC263999): ");
                if (ConsoleQuestions.IsBack(folderRaw))
                {
                    step = 3;
                    continue;
                }
                firstFolder = folderRaw?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(firstFolder))
                {
                    ctx.Err("First subfolder required for dual POST.");
                    return 2;
                }
                step = 5;
            }
            else
            {
                string? titleRaw = ctx.Ask("Subfolder title (free text): ");
                if (ConsoleQuestions.IsBack(titleRaw))
                {
                    step = 4;
                    continue;
                }
                folderTitle = string.IsNullOrWhiteSpace(titleRaw) ? firstFolder : titleRaw.Trim();
                step = 6;
            }
        }
        if (passwordCollected)
            ctx.Info("Medatech password collected (not logged).");
        else if (!promptPassword)
            ctx.Info("Medatech CredMan: reusing stored password.");

        JsonElement payload;
        try
        {
            string? odataPassword = passwordCollected ? typedPassword : CredManStore.ReadPassword();
            string json = ctx.FetchODataCustomerJson is not null
                ? ctx.FetchODataCustomerJson(odataBase, custNo).GetAwaiter().GetResult()
                : new ODataCustomerFetcher().FetchCustomerJsonAsync(odataBase, company, custNo, boundUser, odataPassword).GetAwaiter().GetResult();
            using var doc = JsonDocument.Parse(json);
            payload = doc.RootElement.Clone();
        }
        catch (Exception ex)
        {
            ctx.Err("OData customer fetch failed: " + ex.Message);
            return 2;
        }

        var writer = new CustomerConnectionsPasswordFile(ctx.PasswordsDir, customerKey);
        CustomerConnectionsWriteResult writeResult = writer.WriteFromOData(payload);
        ctx.Info(writeResult.redactedLog);

        writer.AppendSessionRoute("airc", new Dictionary<string, string> { ["console"] = customerKey + "_console" });

        string repoFull = ctx.Owner + "/" + customerKey;
        ctx.Info("customer-setup (Plan): create repo " + repoFull + " company " + company + " with topic " + ctx.Topic);

        var client = ctx.Gitcust ?? new GitcustClient(log: msg => ctx.Info(msg));
        string taskKind = firstFolder.StartsWith("SO", StringComparison.OrdinalIgnoreCase) ? "so" : "sc";

        async Task PostBothAsync()
        {
            using var postCustomer = GitcustContracts.BuildPostCustomer(customerKey, repoFull, custNo);
            var r1 = await client.PostAsync(postCustomer).ConfigureAwait(false);
            r1.EnsureSuccessStatusCode();
            ctx.PostAudit?.Add(new GitcustPostRecord("customer", GitcustRedaction.RedactPostBodyForLog(postCustomer.RootElement.GetRawText()), 1));

            using var postTask = GitcustContracts.BuildPostFirstSubfolder(customerKey, taskKind, firstFolder, folderTitle);
            var r2 = await client.PostAsync(postTask).ConfigureAwait(false);
            r2.EnsureSuccessStatusCode();
            ctx.PostAudit?.Add(new GitcustPostRecord("subfolder", GitcustRedaction.RedactPostBodyForLog(postTask.RootElement.GetRawText()), 2));
        }

        try
        {
            PostBothAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            ctx.Err("gitcust POST failed: " + ex.Message);
            return 2;
        }

        ctx.Info("gitcust dual POST complete (customer then " + firstFolder + "). Run the launcher again when the repo exists.");
        return 0;
    }
}