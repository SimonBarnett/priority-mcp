// Priority Agent launcher - starts a Grok coding agent for Priority ERP work.
// Always fast-forwards SimonBarnett/priority-mcp and loads its MCP + skills,
// then lets you pick general / customer / project context and optional WCF instances.
// It never creates customer repos or project folders (Haitch does) and never reads credential files.
using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PriorityAgent;

static class Program
{
    const string Owner = "SimonBarnett";
    const string FomprepRepo = "priority-mcp";
    /// <summary>FR #597 compatibility: pre-rename AI-root folder / origin leaf (agentic_fomprep).</summary>
    const string FomprepRepoAlias = "agentic_fomprep";
    const string FomprepFullName = Owner + "/" + FomprepRepo;
    const string Topic = "priority-customer";
    const string McpName = "priority-catalog";
    const string FuelUrl = "https://bob.ntsa.uk/bob/v1/report";

    static bool DryRun, ListOnly, Smoke, General, NoPause, NoFuel, PreferLocalMcp, RefreshCustomers, ForcePull;
    /// <summary>FR #928: store CredMan credentials and start agent; no launcher OData/gitcust.</summary>
    static bool CredentialHandoffOnly;
    static string? CustomerArg, ProjectArg, CheckHoursDir, SessionArg;
    static string? HoursUserArg, HoursEntryIdArg;
    /// <summary>FR #570 / FR-004: --cli grok|cursor|opencode; when unset, MSI-style chooser (issue #569).</summary>
    static string? CliArg;
    static bool CliExplicit;
    static CliKind ChosenCli = CliKind.Grok;
    static string? ChosenExe;
    static string? ChosenHelpText;
    static List<FoundCli> DiscoveredClis = new();
    /// <summary>Explicit --root / PRIORITY_AGENT_ROOT; null means auto-resolve X:\AI.</summary>
    static string? CloneRootOverride = Environment.GetEnvironmentVariable("PRIORITY_AGENT_ROOT");
    static string CloneRoot = "";
    static string PasswordsDir = Environment.GetEnvironmentVariable("PRIORITY_AGENT_PASSWORDS") ?? @"C:\passwords";
    /// <summary>FR #792: also probe Network/UNC mapped drives (default: fixed local only).</summary>
    static bool SearchRemote =
        string.Equals(Environment.GetEnvironmentVariable("PRIORITY_AGENT_SEARCH_REMOTE"), "1", StringComparison.Ordinal)
        || string.Equals(Environment.GetEnvironmentVariable("PRIORITY_AGENT_SEARCH_REMOTE"), "true", StringComparison.OrdinalIgnoreCase);
    /// <summary>FR #792: per-root git remote/status probe timeout (ms). Env PRIORITY_AGENT_GIT_PROBE_MS.</summary>
    static int GitProbeTimeoutMs = ParsePositiveMs(
        Environment.GetEnvironmentVariable("PRIORITY_AGENT_GIT_PROBE_MS"),
        10_000);
    static string[] SearchRoots = Array.Empty<string>();
    static string LogFile = "";
    static int Fails;

    static int ParsePositiveMs(string? raw, int fallback)
    {
        if (int.TryParse((raw ?? "").Trim(), out int ms) && ms > 0 && ms <= 120_000)
            return ms;
        return fallback;
    }

    // FR #267: banner is X.Y.Z (InformationalVersion), not Assembly 4-part FileVersion.
    internal static string LauncherBannerVersion()
    {
        var info = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info))
        {
            var core = info.Split('+')[0].Trim();
            if (Regex.IsMatch(core, @"^\d+\.\d+\.\d+"))
                return core;
        }
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        return v is null ? "0.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
    }

    /// <summary>Title + version lines drawn after Ask's clear, so they stay on the login screen.</summary>
    static string[] LoginScreenHeaderLines()
        => new[] { "Priority Agent", LauncherBannerVersion() };

    /// <summary>Ask that keeps title + version on the same cleared screen as the Medatech login prompts.</summary>
    static string? AskLogin(string prompt) => Ask(prompt, LoginScreenHeaderLines());

    static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception ex) { Err("FATAL: " + ex.Message); Log(ex.ToString()); Pause(); return 1; }
    }

    static int Run(string[] args)
    {
        // FR #635: /airc slash command — live airc host PickList (selection only; use is FR #636).
        if (args.Length > 0 && args[0].Equals("/airc", StringComparison.OrdinalIgnoreCase))
            return AircSlashCommand.Run();

        // FR #668: shipped bare-exe path creates/removes the per-user Desktop shortcut.
        if (args.Length > 0 && args[0].Equals("--install", StringComparison.OrdinalIgnoreCase))
        {
            if (args.Length != 1)
            {
                Err("--install must be the only argument (FR #668).");
                Help();
                return 2;
            }
            return RunDesktopInstall();
        }
        if (args.Length > 0 && args[0].Equals("--uninstall", StringComparison.OrdinalIgnoreCase))
        {
            if (args.Length != 1)
            {
                Err("--uninstall must be the only argument (FR #668).");
                Help();
                return 2;
            }
            return RunDesktopUninstall();
        }
        if (args.Length > 0 && args[0].Equals("--print-newest-install", StringComparison.OrdinalIgnoreCase))
        {
            if (args.Length != 1)
            {
                Err("--print-newest-install must be the only argument (FR #1026).");
                Help();
                return 2;
            }
            return RunPrintNewestInstall();
        }

        // FR #930: deterministic agent tools (not the interactive launcher).
        if (args.Length > 1 && args[0].Equals("--tool", StringComparison.OrdinalIgnoreCase))
        {
            string tool = args[1];
            if (tool.Equals("new-customer-repo", StringComparison.OrdinalIgnoreCase))
                return CustomerRepoToolCli.Run(args[2..]);
            if (tool.Equals("read-sales-order", StringComparison.OrdinalIgnoreCase))
                return MedatechWorkToolCli.Run(args[2..]);
            Err("unknown --tool " + tool);
            return 2;
        }

        // MCP stdio server mode: stdout carries JSON-RPC only - nothing else may print.
        int mi = Array.FindIndex(args, a => a.Equals("--mcp-catalog", StringComparison.OrdinalIgnoreCase));
        if (mi >= 0)
        {
            // FR #613 / S5: never print wait spinner on MCP JSON-RPC stdout.
            ConsoleWait.Quiet = true;
            string? dir = mi + 1 < args.Length && !args[mi + 1].StartsWith("--") ? args[mi + 1] : null;
            return CatalogMcp.Serve(dir ?? Environment.GetEnvironmentVariable("PRIORITY_CATALOG_DIR") ?? FindCatalogDir());
        }
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i].ToLowerInvariant();
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{a} needs a value");
            switch (a)
            {
                case "--dry-run": DryRun = true; break;
                case "--force-pull": ForcePull = true; break;
                case "--list": ListOnly = true; break;
                case "--refresh-customers": RefreshCustomers = true; break;
                case "--smoke": Smoke = true; break;
                case "--general": General = true; break;
                case "--credential-handoff":
                    CredentialHandoffOnly = true;
                    General = true;
                    break;
                case "--customer": CustomerArg = Next(); break;
                case "--project": ProjectArg = Next(); break;
                case "--root": CloneRootOverride = Next(); break;
                case "--search-remote": SearchRemote = true; break;
                case "--no-pause": NoPause = true; break;
                case "--no-fuel-check": NoFuel = true; break;
                case "--install":
                case "--uninstall":
                    Err($"{args[i]} must be the only argument (FR #668).");
                    Help();
                    return 2;
                case "--airc":
                case "--no-airc":
                    Err($"--airc / --no-airc {WcfSupport.RemovedAircMessage}");
                    return 2;
                case "--airc-console":
                    if (i + 1 < args.Length && !args[i + 1].StartsWith("-", StringComparison.Ordinal))
                        i++;
                    Err($"--airc-console {WcfSupport.RemovedAircMessage}");
                    return 2;
                case "--passwords-dir": PasswordsDir = Next(); break;
                case "--check-hours": CheckHoursDir = Next(); break;
                case "--session": SessionArg = Next(); break;
                case "--hours-user": HoursUserArg = Next(); break;
                case "--hours-entry-id": HoursEntryIdArg = Next(); break;
                case "--cli": CliArg = Next(); break;
                case "--model":
                    if (!PriorityStartSettings.TrySet("model", Next(), out string modelErr))
                    {
                        Err(modelErr);
                        return 2;
                    }
                    break;
                case "--context":
                    if (!PriorityStartSettings.TrySet("context", Next(), out string contextErr))
                    {
                        Err(contextErr);
                        return 2;
                    }
                    break;
                case "--effort":
                    if (!PriorityStartSettings.TrySet("effort", Next(), out string effortErr))
                    {
                        Err(effortErr);
                        return 2;
                    }
                    break;
                case "--mcp-local": PreferLocalMcp = true; break;
                case "-h": case "--help": case "/?": Help(); return 0;
                default: Err($"Unknown argument: {args[i]}"); Help(); return 2;
            }
        }
        if (ListOnly || DryRun || Smoke || CustomerArg != null || General) NoPause |= Console.IsInputRedirected;
        string? cliRaw = CliArg ?? Environment.GetEnvironmentVariable("PRIORITY_AGENT_CLI");
        CliExplicit = !string.IsNullOrWhiteSpace(cliRaw);
        if (CliExplicit)
        {
            if (!CliLaunch.TryParseKind(cliRaw, out ChosenCli))
            {
                Err($"Unknown --cli '{cliRaw}' (want grok, cursor, or opencode).");
                return 2;
            }
        }

        string localAppData = UserProfilePaths.ResolveLocalAppData();
        string logDir = UserProfilePaths.EnsureWritableDirectory(
            Path.Combine(localAppData, "PriorityAgent", "logs"),
            "logs");
        LogFile = Path.Combine(logDir, $"launcher-{DateTime.Now:yyyyMMdd}.log");
        string bannerVer = LauncherBannerVersion();
        try { Console.Title = "Priority Agent " + bannerVer; } catch { }
        ConsoleWindowIcon.TryApplyFromExe(Environment.ProcessPath);

        Header($"Priority Agent launcher {bannerVer}  " +
               (DryRun ? "[DRY RUN] " : "") + (ListOnly ? "[LIST] " : "") + (Smoke ? "[SMOKE] " : ""));
        string logArgs = string.Join(' ', args);
        Log($"=== start args: {logArgs}");

        // AI workspace root: --root / PRIORITY_AGENT_ROOT, else find or create X:\AI (C→D→E…Z).
        // FR #794: phase timing lines are additive alongside existing Info/PASS.
        var swPhase = Stopwatch.StartNew();
        if (!string.IsNullOrWhiteSpace(CloneRootOverride))
        {
            CloneRoot = Path.GetFullPath(CloneRootOverride.Trim());
            if (!Directory.Exists(CloneRoot))
            {
                Info($"creating clone root {CloneRoot}");
                Directory.CreateDirectory(CloneRoot);
            }
        }
        else
        {
            bool created = false;
            CloneRoot = AiRoot.Resolve(create: p =>
            {
                Info($"creating AI root {p}");
                Directory.CreateDirectory(p);
                created = true;
            });
            if (!created) Info($"AI root: {CloneRoot}");
        }
        Phase("airoot_resolve", swPhase.ElapsedMilliseconds, root: CloneRoot);

        swPhase.Restart();
        SearchRoots = AiRoot.BuildSearchRoots(CloneRoot, includeRemote: SearchRemote);
        Phase("search_roots", swPhase.ElapsedMilliseconds, root: CloneRoot, extra: $"count={SearchRoots.Length}");
        Log($"clone root: {CloneRoot}; search-remote={SearchRemote}; git-probe-ms={GitProbeTimeoutMs}; search: {string.Join(", ", SearchRoots)}");

        swPhase.Restart();
        string? git = Which("git.exe", Environment.GetEnvironmentVariable("PRIORITY_AGENT_TEST_GIT"),
            @"C:\Program Files\Git\cmd\git.exe", @"D:\Program Files\Git\cmd\git.exe");
        string? gh = Which("gh.exe", Environment.GetEnvironmentVariable("PRIORITY_AGENT_TEST_GH"),
            @"C:\Program Files\GitHub CLI\gh.exe", @"D:\Program Files\GitHub CLI\gh.exe");
        string? grok = Which("grok.exe", Environment.GetEnvironmentVariable("PRIORITY_AGENT_TEST_GROK"),
            Path.Combine(Home, ".grok", "bin", "grok.exe"));
        string? cursorBin = CliChooser.ResolveCursorAgent(localAppData, new[]
        {
            Environment.GetEnvironmentVariable("PRIORITY_AGENT_TEST_CURSOR"),
        });
        string? opencodeBin = Which("opencode.exe",
            Environment.GetEnvironmentVariable("PRIORITY_AGENT_TEST_OPENCODE"),
            Path.Combine(Home, ".opencode", "bin", "opencode.exe"),
            Path.Combine(localAppData, "opencode", "opencode.exe"));
        DiscoveredClis = new List<FoundCli>();
        if (grok != null) DiscoveredClis.Add(new FoundCli(AgentCliKind.Grok, grok));
        if (cursorBin != null) DiscoveredClis.Add(new FoundCli(AgentCliKind.Cursor, cursorBin));
        if (opencodeBin != null) DiscoveredClis.Add(new FoundCli(AgentCliKind.OpenCode, opencodeBin));
        Phase("cli_discover", swPhase.ElapsedMilliseconds, extra: $"count={DiscoveredClis.Count}");
        if (CliExplicit)
        {
            ChosenExe = CliLaunch.ResolveExecutable(ChosenCli, Home, new[]
            {
                Environment.GetEnvironmentVariable("PRIORITY_AGENT_TEST_CLI"),
                ChosenCli == CliKind.Grok ? Environment.GetEnvironmentVariable("PRIORITY_AGENT_TEST_GROK") : null,
                ChosenCli == CliKind.Grok ? grok : null,
            });
            Info($"git : {git ?? "MISSING"}\ngh  : {gh ?? "MISSING"}\ncli : {CliLaunch.KindName(ChosenCli)} = {ChosenExe ?? "MISSING"}");
        }
        else
        {
            Info($"git : {git ?? "MISSING"}\ngh  : {gh ?? "MISSING"}\ngrok: {grok ?? "MISSING"}\ncursor: {cursorBin ?? "MISSING"}\nopencode: {opencodeBin ?? "MISSING"}");
        }
        if (git == null || gh == null) { Err("git and gh are required."); Pause(); return 1; }
        Git = git; Gh = gh;

        if (CheckHoursDir != null)
        {
            if (string.IsNullOrWhiteSpace(SessionArg)) { Err("--check-hours needs --session <full uuid>"); return 2; }
            string checkSessionDir = Path.Combine(localAppData, "PriorityAgent", "sessions", SessionArg);
            Header("Hours check session " + SessionArg);
            Info("hours check uses the webhook list, not " + CheckHoursDir);
            bool ok = RunHoursGate(SessionArg, checkSessionDir, CustomerArg ?? "", ProjectArg ?? "", out string det);
            Check(ok, det); Summary(); Pause(); return ok ? 0 : 1;
        }

        // ---- 1. skills: hosted MCP only (no priority-mcp git clone) --------------
        Header("[1] Priority skills: " + LauncherSupport.HostedMcpUrl);
        swPhase.Restart();
        Phase("skills_count", swPhase.ElapsedMilliseconds, extra: "source=priority-mcp.ntsa.uk");
        Check(true, "skills from hosted MCP " + LauncherSupport.HostedMcpUrl + " (no priority-mcp git clone)");
        string? fomprep = null;

        // FR #810: Medatech ERP login is the first interactive question. Bind it before
        // Pick customer, including when --hours-user or redirected stdin skip the prompt.
        string? savedLogin = LastUserFile.ReadUserLogin(MedatechErpLogin.InstanceId);
        string? whoamiLogin = Environment.GetEnvironmentVariable("PRIORITY_AGENT_TEST_WHOAMI");
        if (string.IsNullOrWhiteSpace(whoamiLogin))
            whoamiLogin = savedLogin;
        var flagWhoami = LastUserFile.CheckFlagAgainstWhoami(HoursUserArg, whoamiLogin);
        if (!flagWhoami.Ok)
        {
            Err(flagWhoami.Detail + " Agent not started.");
            Pause();
            return flagWhoami.ExitCode;
        }
        string escTarget = "quit";
        MedatechErpLogin.BindResult medatechBind;
        askLogin:
        // Ask() clears (FR #687); AskLogin reprints title + version on that same cleared screen.
        medatechBind = MedatechErpLogin.Bind(HoursUserArg, Console.IsInputRedirected, AskLogin);
        if (medatechBind.Detail == "esc-back")
        {
            Pause();
            return 0;
        }
        if (medatechBind.PromptedUser || medatechBind.PromptedPassword)
            escTarget = "login";
        if (!medatechBind.Ok || string.IsNullOrEmpty(medatechBind.UserLogin))
        {
            Err(medatechBind.Detail + " Pass --hours-user for this launch. No default login is used.");
            Pause();
            return 2;
        }
        if (CredentialHandoffOnly)
            Info("credential-handoff: OData login precheck skipped (agent owns OData)");
        if (!CredentialHandoffGuards.SkipODataLoginPrecheck(CredentialHandoffOnly)
            && !Console.IsInputRedirected && string.IsNullOrWhiteSpace(HoursUserArg))
        {
            string? odataBase = ODataAllowlist.ResolveBase();
            string? odataPassword = CredManStore.ReadPassword();
            if (odataBase is null)
            {
                Err("OData base is missing or not allowlisted.");
                Pause();
                return 2;
            }
            if (string.IsNullOrEmpty(odataPassword))
            {
                Err("Medatech password is required for the OData check.");
                Pause();
                return 2;
            }
            Info("OData " + ODataAllowlist.WebUrl);
            Info("Priority company " + ODataAllowlist.Company);
            // FR #953: one overwriting status line (spinner on that line). Retry/Cancel after 12 x 5s.
            // HttpClient timeout only — an extra CancellationTokenSource canceled healthy ~1s logins.
            const int loginTimeoutSeconds = 5;
            const int loginAttemptsBeforeChoose = 12;
            int odataFails = 0;
            string odataCheckUrl = ODataCustomerFetcher.CompanyServiceUrl(odataBase, ODataAllowlist.Company);
            string odataShown = "";
            odataPrecheck:
            int odataAttempt = odataFails + 1;
            string odataLine = "OData " + ODataAllowlist.Company
                + " user " + medatechBind.UserLogin
                + " " + odataCheckUrl
                + " attempt " + odataAttempt + "/" + loginAttemptsBeforeChoose;
            Log(odataLine + " timeout_s " + loginTimeoutSeconds);
            var odataSw = Stopwatch.StartNew();
            var odataSpinStop = new CancellationTokenSource();
            Task? odataSpin = null;
            if (!ConsoleWait.Quiet && !Console.IsOutputRedirected)
            {
                odataSpin = Task.Run(() =>
                {
                    int frame = 0;
                    while (!odataSpinStop.IsCancellationRequested)
                    {
                        WriteODataStatus(odataLine + " " + ConsoleWait.Glyphs[frame % ConsoleWait.Glyphs.Length], ref odataShown);
                        frame++;
                        Thread.Sleep(120);
                    }
                });
            }
            else
                WriteODataStatus(odataLine, ref odataShown);
            try
            {
                var loginFetcher = new ODataCustomerFetcher(timeout: TimeSpan.FromSeconds(loginTimeoutSeconds));
                loginFetcher.CheckAsync(
                    odataBase, ODataAllowlist.Company, medatechBind.UserLogin, odataPassword).GetAwaiter().GetResult();
                odataSw.Stop();
                StopODataSpin(odataSpinStop, odataSpin);
                string connected = "OData connected HTTP 200 elapsed_ms " + odataSw.ElapsedMilliseconds
                    + " fails " + odataFails;
                WriteODataStatus(connected, ref odataShown);
                Console.WriteLine();
                Log(connected);
            }
            catch (Exception ex)
            {
                odataSw.Stop();
                StopODataSpin(odataSpinStop, odataSpin);
                if (!ODataCustomerFetcher.IsTimeoutFailure(ex))
                {
                    Console.WriteLine();
                    Err("OData connection failed: elapsed_ms " + odataSw.ElapsedMilliseconds
                        + " url " + odataCheckUrl
                        + " " + ex.Message);
                    Pause();
                    return 2;
                }
                Log("OData timed out: elapsed_ms " + odataSw.ElapsedMilliseconds
                    + " url " + odataCheckUrl
                    + " " + ex.Message);
                odataFails++;
                if (odataFails < loginAttemptsBeforeChoose)
                    goto odataPrecheck;
                Console.WriteLine();
                var retryPick = ConsolePick.PickListWithDismiss(new[] { "Retry", "Cancel" }, "OData timed out:");
                if (retryPick.Dismiss == PickDismiss.Back || retryPick.Index is null or 1)
                {
                    Pause();
                    return 0;
                }
                odataFails = 0;
                goto odataPrecheck;
            }
        }

        // ---- 2. customers from GitHub topic ------------------------------------------
        // FR #793: --general skips the gh topic scan; otherwise prefer short-TTL disk cache.
        Header("[2] Customers from /bob/v1/gitcust");
        swPhase.Restart();
        List<Customer> customers;
        if (General && !ListOnly)
        {
            customers = new();
            Info("skip ListCustomers (--general)");
            Check(true, "customer list deferred (--general)");
        }
        else
        {
            customers = ListCustomers(ListOnly || RefreshCustomers);
            Check(customers.Count > 0, $"{customers.Count} customer(s) from /gitcust");
        }
        Phase("list_customers", swPhase.ElapsedMilliseconds, extra: $"count={customers.Count}");
        // FR #675: do not dump the numbered list then show Pick customer again.
        // Interactive path goes straight to PickList; --list keeps the dump.
        if (ListOnly)
        {
            for (int i = 0; i < customers.Count; i++)
            {
                var loc = FindClone(customers[i].Name, customers[i].FullName);
                Console.WriteLine($"  {i + 1,2}. {customers[i].Name,-16} {(loc ?? "(not cloned yet)"),-28} {Trunc(customers[i].Description, 50)}");
            }
        }

        Customer? cust = null;
        int customerPickInitial = 0;
        List<string>? folders = null;
        int projectPickInitial = 0;
        string? custDir = null, project = null, projectDir = null;
        bool planMode = false;
        string? planKind = null;
        string? planTitle = null;
        // FR #821: label is in this block so project Esc can goto it (not a nested block).
        pickCustomer:
        if (General) cust = null;
        else if (CustomerArg != null)
        {
            cust = customers.FirstOrDefault(c => c.Name.Equals(CustomerArg, StringComparison.OrdinalIgnoreCase) || c.FullName.Equals(CustomerArg, StringComparison.OrdinalIgnoreCase));
            if (cust == null) { Err($"'{CustomerArg}' is not a repo tagged {Topic}."); return Haitch($"new customer repo for {CustomerArg} (topic {Topic})"); }
        }
        else if (!ListOnly)
        {
            cust = null;
            // FR #610: shared PickList (TTY arrows + highlight + Enter; redirected 1-based rows).
            // Esc returns to the login question when that question was shown. Otherwise it quits.
            var names = customers.Select(c => c.Name).ToList();
            var pickItems = CustomerPick.BuildItems(names);
            var customerPick = ConsolePick.PickListWithDismiss(pickItems, "Pick customer:", initialIndex: customerPickInitial);
            if (customerPick.Dismiss == PickDismiss.Back)
            {
                if (escTarget == "login")
                {
                    cust = null;
                    goto askLogin;
                }
                Pause();
                return 0;
            }
            if (!CustomerPick.TryResolve(names, customerPick.Index, out int customerIndex, out bool haitchNew))
            {
                Err("Invalid choice.");
                Pause();
                return 2;
            }
            if (customerPick.Index is int pickedCustomerRow)
                customerPickInitial = pickedCustomerRow;
            if (haitchNew)
            {
                if (!CredentialHandoffGuards.AllowNewCustomerGitcust(CredentialHandoffOnly))
                {
                    Err("credential-handoff: new customer gitcust is not available; use the agent repo-create tool.");
                    Pause();
                    return 2;
                }
                // FR #813: Plan + CredMan + OData connections + dual POST /gitcust (replaces clipboard Haitch handoff).
                Header("New customer (Bob /gitcust)");
                var newCust = new NewCustomerGitcustFlow.RunContext
                {
                    PasswordsDir = PasswordsDir,
                    Owner = Owner,
                    Topic = Topic,
                    Ask = Ask,
                    Info = Info,
                    Err = Err,
                    LastMedatechUsername = medatechBind.UserLogin,
                    HasStoredMedatechPassword = true,
                    PlanMode = true,
                };
                int gitcustRc = NewCustomerGitcustFlow.Run(newCust);
                if (gitcustRc == 4)
                    goto pickCustomer;
                if (gitcustRc != 0)
                {
                    Pause();
                    return gitcustRc;
                }
                cust = new Customer(
                    newCust.CreatedCustomerKey ?? "",
                    newCust.CreatedRepoFull ?? (Owner + "/" + newCust.CreatedCustomerKey),
                    "main",
                    "");
                project = newCust.CreatedFolder;
                planMode = true;
                CustomerArg = null;
                ProjectArg = null;
            }
            escTarget = "customer";
            if (customerIndex >= 0)
                cust = customers[customerIndex];
        }
        if (ListOnly && cust == null) { Summary(); Pause(); return Fails == 0 ? 0 : 1; }

        // ---- 3. project / service-call folder ----------------------------------------
        pickProject:
        if (cust != null)
        {
            Header($"[3] Customer {cust.FullName}: project / service-call folders");
            if (GitcustSnap != null)
            {
                folders = GitcustCatalog.Folders(GitcustSnap, cust.Name);
                if (folders.Count > 0)
                    Check(true, $"{folders.Count} folder(s) from /gitcust");
            }
            if (folders == null || folders.Count == 0)
            {
                custDir = EnsureClone(cust.Name, cust.FullName, cust.DefaultBranch, alwaysPull: !DryRun, preferClean: false);
                if (custDir == null) { Err("Customer clone unavailable."); Pause(); return 1; }
                folders = Directory.GetDirectories(custDir).Select(Path.GetFileName).Where(n => n != null && !n.StartsWith('.'))
                                   .Cast<string>().OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
                Check(true, $"{folders.Count} folder(s) in {custDir} (dot-folders skipped)");
            }

            if (ProjectArg != null)
            {
                project = folders.FirstOrDefault(f => f.Equals(ProjectArg, StringComparison.OrdinalIgnoreCase));
                if (project == null)
                {
                    Err($"No folder '{ProjectArg}' in {cust.Name}.");
                    int planRc = BeginNewSubfolder(cust.FullName, ProjectArg, out planKind, out planTitle);
                    if (planRc == 4)
                    {
                        project = null;
                        planMode = false;
                        planKind = null;
                        planTitle = null;
                        if (escTarget == "customer") goto pickCustomer;
                        if (escTarget == "login") goto askLogin;
                        Pause();
                        return 0;
                    }
                    if (planRc != 0) return planRc;
                    planMode = true;
                }
            }
            else if (project == null && !ListOnly && CustomerArg == null)
            {
                // FR #611: shared PickList (TTY arrows + highlight + Enter; redirected 1-based rows).
                // FR #821: Esc returns to customer pick with prior row still highlighted.
                var pickItems = ProjectFolderPick.BuildItems(folders);
                var projectPick = ConsolePick.PickListWithDismiss(pickItems, "Pick project:", initialIndex: projectPickInitial);
                if (projectPick.Dismiss == PickDismiss.Back)
                {
                    project = null;
                    projectDir = null;
                    custDir = null;
                    planMode = false;
                    planKind = null;
                    planTitle = null;
                    goto pickCustomer;
                }
                if (!ProjectFolderPick.TryResolve(folders, projectPick.Index, out project, out bool haitchNew))
                {
                    Err("Invalid choice.");
                    Pause();
                    return 2;
                }
                if (projectPick.Index is int pickedProjectRow)
                    projectPickInitial = pickedProjectRow;
                if (haitchNew)
                {
                    // FR #812: new subfolder starts Plan mode, not a Haitch clipboard handoff.
                    int planRc = BeginNewSubfolder(cust.FullName, null, out planKind, out planTitle);
                    if (planRc == 4)
                        goto pickProject;
                    if (planRc != 0) return planRc;
                    planMode = true;
                }
                escTarget = "project";
            }
            // Folder names came from /gitcust. Clone only when this launch needs the tree.
            if (project != null && custDir == null && !ListOnly)
            {
                custDir = EnsureClone(cust.Name, cust.FullName, cust.DefaultBranch, alwaysPull: !DryRun, preferClean: false);
                if (custDir == null) { Err("Customer clone unavailable."); Pause(); return 1; }
            }
            if (project != null && custDir != null) projectDir = Path.Combine(custDir, project);
            if (project != null && !BobHours.IsAuthoritativeProjectFolder(project))
                Warn("project folder '" + project + "' is not an SCxxxxxx or SOxxxxxx id. Left unchanged. Hours for this folder stay unresolved until an authoritative id is evidenced.");
        }
        BobHours.CustomerHoursConfig? hoursConfig = null;
        if (cust != null && project != null && projectDir != null && BobHours.IsAuthoritativeProjectFolder(project))
        {
            string? hoursText = null;
            string? projectText = null;
            string hoursPath = Path.Combine(custDir!, "hours.json");
            string projectPath = Path.Combine(projectDir, "project.md");
            if (File.Exists(hoursPath)) hoursText = File.ReadAllText(hoursPath);
            if (File.Exists(projectPath)) projectText = File.ReadAllText(projectPath);
            var loaded = BobHours.ReadCustomerHoursConfig(cust.Name, project, hoursText, projectText);
            if (!loaded.Ok) { Err(loaded.Detail); Pause(); return 2; }
            hoursConfig = loaded;
            Info("hours routing customer " + loaded.Customer + " project " + loaded.Project
                + " booking " + (loaded.PriorityProject.Length == 0 ? "(none)" : loaded.PriorityProject)
                + " wbs " + loaded.WbsStatus + " (not sent on the hours report)");
        }
        if (ListOnly) { Summary(); Pause(); return Fails == 0 ? 0 : 1; }

        // Customer-level sessions still work in the clone. /gitcust only replaced the listing.
        if (cust != null && custDir == null)
        {
            custDir = EnsureClone(cust.Name, cust.FullName, cust.DefaultBranch, alwaysPull: !DryRun, preferClean: false);
            if (custDir == null) { Err("Customer clone unavailable."); Pause(); return 1; }
            if (project != null) projectDir = Path.Combine(custDir, project);
        }

        // ---- 3b. WCF instance config (FR #348; replaces airc remote-shell) -------------
        WcfConfig wcfConfig = WcfSupport.LoadConfig(projectDir, custDir);
        foreach (string warning in wcfConfig.LegacyAircWarnings)
            Warn(warning);
        if (wcfConfig.Instances.Count == 0)
            Info("wcf: no SaaS allowlist instances (default %USERPROFILE%/.priority-saas-wcf/instances.json or .priority-agent.json); agent will ask Simon if Priority work needs one");
        else
        {
            Info($"wcf: {wcfConfig.Instances.Count} instance(s) from {wcfConfig.SourcePath}");
            foreach (var inst in wcfConfig.Instances)
                Console.WriteLine($"  - {inst.Id}  host={inst.Host} tenant={inst.Tenant} allowLive={inst.AllowLive}");
        }
        Log($"wcf instances: {wcfConfig.Instances.Count} from {wcfConfig.SourcePath ?? "(none)"}");

        // ---- 4. agent CLI chooser (issue #569) or explicit --cli, then launch ----------
        cliPick:
        if (!CliExplicit)
        {
            Header("[4] Agent CLI");
            var chosen = ChooseAgentCli(DiscoveredClis);
            if (chosen.ExitCode == 4)
            {
                if (escTarget == "project") goto pickProject;
                if (escTarget == "customer") goto pickCustomer;
                if (escTarget == "login") goto askLogin;
                Pause();
                return 0;
            }
            if (chosen.Action == CliChooserAction.Refuse || chosen.Launch == null)
            {
                Err(chosen.Message);
                Pause();
                return chosen.ExitCode == 0 ? 1 : chosen.ExitCode;
            }
            ChosenCli = ToCliKind(chosen.Launch.Kind);
            ChosenExe = CliChooser.HoursRelaunchExe(chosen.Launch);
            Info($"chosen: {CliLaunch.KindName(ChosenCli)} = {ChosenExe}");
        }
        else
            Header("[4] Agent (" + CliLaunch.KindName(ChosenCli) + ")");

        if (ChosenExe == null)
        {
            Err(ChosenCli == CliKind.Grok
                ? "grok CLI not found (expected %USERPROFILE%\\.grok\\bin\\grok.exe)."
                : ChosenCli == CliKind.Cursor
                    ? "Cursor agent not found (expected %LOCALAPPDATA%\\cursor-agent\\agent.cmd)."
                    : "OpenCode CLI not found (expected a standalone opencode.exe under LocalAppData\\opencode).");
            Pause();
            return 1;
        }
        if (ChosenCli == CliKind.Grok)
        {
            swPhase.Restart();
            EnsureGrokMcp(ChosenExe, localClone: null);
            Phase("mcp_register", swPhase.ElapsedMilliseconds);
            swPhase.Restart();
            RemoveCloneSkillPaths();
            Phase("skills_path", swPhase.ElapsedMilliseconds, extra: "source=priority-mcp.ntsa.uk");
            if (!NoFuel)
            {
                try { FuelCheck(); }
                catch (Exception ex) when (ex.Message == "esc-back")
                {
                    if (CliExplicit) { Pause(); return 0; }
                    goto cliPick;
                }
            }
        }
        else
        {
            Info("FR #570: skipping Grok MCP registration for " + CliLaunch.KindName(ChosenCli));
            ChosenHelpText = CaptureCliHelp(ChosenExe);
        }
        if (planMode && ChosenCli == CliKind.Grok && !DryRun)
        {
            int parc = ConsoleWait.WithWait("plan mcp", () =>
                RunTo(ChosenExe, null, NewSubfolderPlan.GrokAddPlanMcpArgs()));
            Check(parc == 0, "registered Plan MCP '" + NewSubfolderPlan.PlanMcpName + "' -> " + NewSubfolderPlan.PlanMcpUrl);
        }
        else if (planMode)
            Info("Plan mode MCP " + NewSubfolderPlan.PlanMcpName + " " + NewSubfolderPlan.PlanMcpUrl + " (Plan skill DAG, not a worker seat)");

        string level = projectDir != null ? "project" : cust != null ? "customer" : "general";
        string workDir = projectDir ?? custDir ?? Path.Combine(localAppData, "PriorityAgent", "general");
        if (projectDir == null && custDir == null) Directory.CreateDirectory(workDir);
        string sessionId = Guid.NewGuid().ToString();
        string sessShort = Short(sessionId);
        DateTime launchedAt = DateTime.Now;
        string hoursRepo = cust?.FullName ?? $"{Owner}/{FomprepRepo}";
        string pwFile = cust != null ? Path.Combine(PasswordsDir, $"{cust.Name.ToLowerInvariant()}-connections.txt") : Path.Combine(PasswordsDir, "<repo>-connections.txt");
        string sessDirEarly = Path.Combine(Path.GetDirectoryName(logDir)!, "sessions");
        string sessionDirEarly = Path.Combine(sessDirEarly, sessionId);
        string hoursEntryFile = Path.Combine(sessionDirEarly, "hours-entry.json");
        var vars = new Dictionary<string, string>
        {
            ["LEVEL"] = level, ["FOMPREP_DIR"] = LauncherSupport.HostedMcpUrl, ["WORK_DIR"] = workDir,
            ["CUSTOMER"] = cust?.Name ?? "(none - general Priority)", ["CUSTOMER_REPO"] = cust?.FullName ?? "(none)",
            ["CUSTOMER_DIR"] = custDir ?? "(none)", ["PROJECT"] = project ?? "(none)", ["PROJECT_DIR"] = projectDir ?? "(none - ask Simon)",
            ["PASSWORDS_FILE"] = pwFile, ["SESSION"] = sessionId, ["SESSION_SHORT"] = sessShort,
            ["HOURS_REPO"] = hoursRepo, ["HOURS_REPO_DIR"] = custDir ?? workDir, ["HOURS_ENTRY_FILE"] = hoursEntryFile,
            ["TODAY"] = launchedAt.ToString("yyyy-MM-dd"),
        };
        string rules = LoadRules(out string rulesSrc);
        string sessionDir = sessionDirEarly;
        Directory.CreateDirectory(sessionDir);
        // FR #814: session file uses the Medatech login bound before Pick customer (FR #810).
        var sessionOwner = BobHours.BindSessionOwner(ReadSessionOwner(sessionDir), medatechBind.UserLogin);
        if (!medatechBind.Ok || !sessionOwner.Ok || string.IsNullOrEmpty(sessionOwner.UserLogin))
        {
            Err((medatechBind.Detail.Length > 0 ? medatechBind.Detail : sessionOwner.Detail)
                + " Pass --hours-user for this launch. No default login is used.");
            Pause();
            return 2;
        }
        if (ReadSessionOwner(sessionDir) == null)
            SessionLoginMeta.WriteIdentity(
                sessionDir,
                sessionOwner.UserLogin,
                medatechBind.Source,
                medatechBind.CredmanUserLogin);
        if (hoursConfig is { } routing)
            SessionLoginMeta.WriteHoursRoutingLogin(sessionDir, sessionOwner.UserLogin, routing);
        vars["PRIORITY_USER"] = sessionOwner.UserLogin;
        string? wcfInstancesFile = null;
        if (wcfConfig.Instances.Count > 0)
            wcfInstancesFile = WcfSupport.WriteSessionInstancesFile(sessionDir, wcfConfig.Instances);
        rules = WcfSupport.RenderSessionRules(rules, wcfConfig.Instances, wcfInstancesFile);
        foreach (var kv in vars) rules = rules.Replace("{{" + kv.Key + "}}", kv.Value);
        Info($"rules: {rulesSrc} ({rules.Length} chars)");
        if (cust != null)
        {
            bool connectionsExist = LauncherSupport.ConnectionFileExists(pwFile);
            Check(connectionsExist, LauncherSupport.ConnectionFileStatus(cust.Name, pwFile, connectionsExist));
        }
        Info($"hours: session owner {sessionOwner.UserLogin}; idempotency_key priority-agent-{sessionId}; persist the returned id at {hoursEntryFile}");

        var brief = new StringBuilder();
        brief.AppendLine($"Priority agent session {sessionId} (launched {DateTime.Now:yyyy-MM-dd HH:mm} on {Environment.MachineName}).");
        brief.AppendLine($"Context level: {level}. Working directory: {workDir}.");
        brief.AppendLine($"Priority skills come only from the Weights MCP list: {WeightMcpSentence()}. Do not clone SimonBarnett/priority-mcp and do not read a local .grok/skills checkout.");
        if (wcfConfig.Instances.Count > 0)
        {
            brief.AppendLine("Priority WCF client (fom-prep priority-wcf.mjs / priority-saas-wcf): use allowlist instances; never airc shell, WINRUN, raw web SDK, OData, or bobiverse priority_wcf.py (#6026).");
            foreach (var inst in wcfConfig.Instances)
                brief.AppendLine($"  WCF {inst.Id}: host={inst.Host} tenant={inst.Tenant} allowLive={inst.AllowLive}");
        }
        if (cust != null) brief.AppendLine($"Customer: {cust.Name} = {cust.FullName}, clone {custDir}. Connection secrets (never commit/echo): {pwFile}.");
        if (project != null) brief.AppendLine($"Project / service call: {project} at {projectDir}.");
        string windowsUser = LauncherSupport.WindowsLoggedInUser();
        if (!planMode && !Smoke)
            brief.AppendLine(LauncherSupport.HoursRecordingUserBriefLine(sessionOwner.UserLogin, windowsUser));
        if (planMode)
            brief.Clear().Append(NewSubfolderPlan.BuildPlanBrief(cust!.FullName, planKind!, planTitle!));
        else
        {
        var readFirst = new List<string>();
        if (custDir != null) readFirst.AddRange(new[] { Path.Combine(custDir, "AGENTS.md"), Path.Combine(custDir, "README.md") });
        if (projectDir != null) readFirst.AddRange(new[] { Path.Combine(projectDir, "README.md"), Path.Combine(projectDir, "log.md") });
        brief.AppendLine("Read first (those that exist): " + string.Join("; ", readFirst));
        brief.Append(Smoke
            ? "SMOKE TEST: do not read or change any file and do not contact any customer system. You may call the priority-catalog tool list_catalog once (read-only, local). Reply in at most 8 lines: the context level, customer, project; the priority-catalog tools you have and whether that server is connected (with the skill count list_catalog returned); whether Priority skills are visible; and what your launcher rules say about connecting to this customer's systems. Then stop."
            : $"Follow the launcher rules (harvest rule, secrets, WCF client, MANDATORY hours webhook idempotency_key priority-agent-{sessionId}; record hours as on_behalf_of={sessionOwner.UserLogin}). Then briefly confirm the context and ask Simon what to work on.");
        }

        string rulesFile = Path.Combine(sessionDir, "rules.md");
        var wcfMeta = wcfConfig.Instances.Select(i => new { id = i.Id, host = i.Host, tenant = i.Tenant, company = i.Company, allowLive = i.AllowLive }).ToArray();
        LauncherSupport.WriteSessionMetadata(sessionDir, rules, new
        {
            sessionId,
            level,
            customer = cust?.FullName,
            project,
            priorityUserLogin = sessionOwner.UserLogin,
            workDir,
            fomprep,
            cli = CliLaunch.KindName(ChosenCli),
            cliExe = ChosenExe,
            grok = ChosenCli == CliKind.Grok ? ChosenExe : null,
            wcf = wcfMeta,
            dryRun = DryRun,
            smoke = Smoke,
            at = DateTime.Now,
        });

        string routeCustomer = hoursConfig?.Customer ?? cust?.Name ?? "";
        string routeProject = hoursConfig?.Project ?? project ?? "";
        string hoursCustomer = routeCustomer.Length == 0 ? "Leave customer empty. " : "customer " + routeCustomer + ". ";
        string hoursProject = routeProject.Length == 0 ? "Leave project empty. " : "project " + routeProject + " (the folder name). ";
        string hoursPrompt = "HOURS NOT REPORTED. Priority agents MUST report their hours on https://bob.ntsa.uk/bob/v1/hours. "
            + "Reuse idempotency_key priority-agent-" + sessionId + ". "
            + "Recording hours user: on_behalf_of and username must be " + sessionOwner.UserLogin
            + " (Windows signed-in user " + windowsUser + ") for this session only. " + hoursCustomer + hoursProject
            + "Do not send priority_project or wbs. Booking stays in project.md. "
            + "Persist that same login with the returned id in " + hoursEntryFile + ". "
            + "Do not invent start, end, or duration. Do not book Priority. Then stop.";
        if (string.IsNullOrWhiteSpace(PriorityStartSettings.Model)
            || string.IsNullOrWhiteSpace(PriorityStartSettings.Context)
            || string.IsNullOrWhiteSpace(PriorityStartSettings.Effort))
        {
            try { PriorityStartSettings.FillFromWebhookIfMissing(); }
            catch (Exception ex) { Warn("models webhook: " + ex.Message); }
        }
        if (!Smoke && string.IsNullOrWhiteSpace(PriorityStartSettings.Model))
        {
            Err("Weights has no Priority model (GET /bob/v1/models). Save Weights, then try again.");
            return 3;
        }
        int contextTokens = CliLaunch.ContextTokens(PriorityStartSettings.Context);
        if (contextTokens > 0 && ChosenCli == CliKind.Grok)
            Info("context-passed: context_window=" + contextTokens + " via=GROK_CONFIG");
        else if (contextTokens > 0 && ChosenCli == CliKind.Cursor)
            Info("context-passed: context=" + CliLaunch.ContextCursorOverride(contextTokens) + " via=cursor-model");
        else if (contextTokens > 0)
            Info("context-not-passed: cli=" + CliLaunch.KindName(ChosenCli) + " context=" + PriorityStartSettings.Context);
        // FR #1022: pass session rules.md path, not inline rules content (file written above).
        var gargs = CliLaunch.BuildArguments(
            ChosenCli, workDir, sessionId, rulesFile, brief.ToString(), Smoke, ChosenHelpText,
            model: PriorityStartSettings.Model, effort: PriorityStartSettings.Effort,
            context: PriorityStartSettings.Context);
        var resumeArgs = CliLaunch.BuildArguments(
            ChosenCli, workDir, sessionId, rulesFile, brief.ToString(), false, ChosenHelpText,
            hoursRelaunch: true, hoursPrompt: hoursPrompt);
        string grokDebugLog = Path.Combine(sessionDir, "grok-debug.log");
        if (ChosenCli == CliKind.Grok)
        {
            LauncherSupport.InsertGrokDebugFile(gargs, grokDebugLog);
            LauncherSupport.InsertGrokDebugFile(resumeArgs, grokDebugLog);
        }
        EnsureCommandLineSize(ChosenExe!, gargs, CliLaunch.KindName(ChosenCli) + " launch");
        EnsureCommandLineSize(ChosenExe!, resumeArgs, CliLaunch.KindName(ChosenCli) + " hours relaunch");
        string display = Quote(ChosenExe!) + " " + string.Join(' ', gargs.Select(a => a == rulesFile ? $"<rules: {rulesFile}>" : Quote(a)));
        Console.WriteLine(PriorityStartSettings.DryRunLine());
        Console.WriteLine("\nLaunch command:\n  " + display.Replace("\r\n", "\\n").Replace("\n", "\\n"));
        Log("launch: " + display);
        Check(Directory.Exists(workDir), $"working directory exists: {workDir}");
        Console.WriteLine("Hours relaunch command (only if hours are missing on exit):\n  " + Quote(ChosenExe!) + " " +
            string.Join(' ', resumeArgs.Select(a => a == rulesFile ? $"<rules: {rulesFile}>" : Quote(a))));

        if (DryRun) { Info("Dry run: agent not started."); Summary(); Pause(); return Fails == 0 ? 0 : 1; }

        if (Smoke && ChosenCli == CliKind.Grok) GrokInspect(ChosenExe!, workDir);
        Header(Smoke
            ? $"Starting {CliLaunch.KindName(ChosenCli)} (single-turn smoke)..."
            : $"Starting {CliLaunch.KindName(ChosenCli)}...");
        int code = RunChosenCli(ChosenExe!, workDir, gargs, sessionDir);
        if (Smoke)
        {
            Check(code == 0, "smoke launch exit code 0");
            bool ok = RunHoursGate(sessionId, sessionDir, hoursConfig?.Customer ?? cust?.Name ?? "", hoursConfig?.Project ?? project ?? "", out string det);
            Info($"hours enforcement probe (smoke writes no hours, so a missing id is expected and no live POST is made): {det}");
            Info(ok ? "hours present" : "-> a real session would now be relaunched with the hours prompt (--resume " + sessionId + ")");
            Summary(); Pause(); return code;
        }

        // ---- 5. mandatory hours ---------------------------------------------------------
        for (int attempt = 1; ; attempt++)
        {
            Header("[5] Hours check (mandatory)");
            if (RunHoursGate(sessionId, sessionDir, hoursConfig?.Customer ?? cust?.Name ?? "", hoursConfig?.Project ?? project ?? "", out string det)) { Check(true, det); break; }
            Color(ConsoleColor.Red, "\n  ################################################################");
            Color(ConsoleColor.Red, "  ##  HOURS NOT REPORTED - Priority agents MUST report their hours ##");
            Color(ConsoleColor.Red, "  ################################################################");
            Color(ConsoleColor.Red, "  " + det);
            try { Console.Beep(); } catch { }
            if (Console.IsInputRedirected) { Fails++; Err("non-interactive: cannot relaunch for hours."); break; }
            string ans = Ask($"Relaunching the agent to report hours (attempt {attempt}). Press Enter to continue (type SKIP to override, it gets logged): ");
            if (ConsoleQuestions.IsBack(ans)) { Err("hours relaunch cancelled."); Fails++; break; }
            if (ans == "SKIP") { Log($"HOURS OVERRIDE: session {sessionId} closed without hours by user"); Warn("hours skipped by override; logged."); Fails++; break; }
            // FR #570: hours loop relaunches the chosen CLI, never a hardcoded grok.exe.
            code = RunChosenCli(ChosenExe!, workDir, resumeArgs, sessionDir);
        }
        Pause();
        return code;
    }

    // grok has no context argv; model.<id>.context_window in GROK_CONFIG is the per-process window.
    static void ApplyGrokContext(ProcessStartInfo psi, string model, string context, string effort)
    {
        int tokens = CliLaunch.ContextTokens(context);
        string mid = (model ?? "").Trim().Replace("\\", "").Replace("\"", "");
        string eff = (effort ?? "").Trim().ToLowerInvariant();
        var servers = new StringBuilder();
        var enabled = PriorityStartSettings.WeightsEnabledMcps;
        if (enabled != null)
        {
            foreach (string id in enabled)
            {
                if (!Bobiverse.AgentBase.BaseAgent.TryGrokRegistration(id, PriorityStartSettings.WeightsMcpInfoUrls, out string name, out string url))
                    continue;
                if (servers.Length > 0) servers.Append(',');
                servers.Append('"').Append(name.Replace("\"", "")).Append("\":{\"url\":\"")
                    .Append(url.Replace("\"", "")).Append("\"}");
            }
        }
        if ((mid.Length == 0 || tokens <= 0) && servers.Length == 0) return;
        var json = new StringBuilder();
        json.Append('{');
        bool wrote = false;
        if (mid.Length > 0 && tokens > 0)
        {
            json.Append("\"model\":{\"");
            json.Append(mid);
            json.Append("\":{\"context_window\":");
            json.Append(tokens);
            json.Append("}},\"models\":{\"default\":\"");
            json.Append(mid);
            json.Append('"');
            if (eff is "low" or "medium" or "high")
            {
                json.Append(",\"default_reasoning_effort\":\"");
                json.Append(eff);
                json.Append('"');
            }
            json.Append('}');
            wrote = true;
        }
        if (servers.Length > 0)
        {
            if (wrote) json.Append(',');
            json.Append("\"mcp_servers\":{").Append(servers).Append('}');
        }
        json.Append('}');
        psi.Environment["GROK_CONFIG"] = json.ToString();
    }

    static int RunChosenCli(string exe, string workDir, List<string> cliArgs, string? sessionDir = null)
    {
        int code = RunChosenCliOnce(exe, workDir, cliArgs, sessionDir, out long elapsedMs);
        // Immediate grok death (config lock / dumb TERM race): one retry after a short pause.
        if (ChosenCli == CliKind.Grok && LauncherSupport.IsImmediateGrokFailure(code, elapsedMs))
        {
            Warn($"grok exited {code} in {elapsedMs}ms; retrying once after brief pause");
            Thread.Sleep(700);
            code = RunChosenCliOnce(exe, workDir, cliArgs, sessionDir, out _);
        }
        return code;
    }

    static int RunChosenCliOnce(string exe, string workDir, List<string> cliArgs, string? sessionDir, out long elapsedMs)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        ProcessStartInfo psi;
        // Cursor ships as agent.cmd; ArgumentList on a .cmd file needs cmd.exe /c.
        if (exe.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase)
            || exe.EndsWith(".bat", StringComparison.OrdinalIgnoreCase))
        {
            psi = new ProcessStartInfo("cmd.exe") { UseShellExecute = false, WorkingDirectory = workDir };
            psi.ArgumentList.Add("/c");
            psi.ArgumentList.Add(exe);
        }
        else
        {
            psi = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = workDir };
        }
        foreach (var a in cliArgs) psi.ArgumentList.Add(a);
        if (ChosenCli == CliKind.Grok)
        {
            LauncherSupport.SanitizeGrokChildEnvironment(psi);
            ApplyGrokContext(psi, PriorityStartSettings.Model, PriorityStartSettings.Context, PriorityStartSettings.Effort);
            LastUserFile.NoteGrokStart();
            // Do not redirect stderr. Grok's TUI draws on this same console; a redirected
            // handle leaves the window stopped with no Grok screen and no new window.
        }
        string kind = CliLaunch.KindName(ChosenCli);
        Log($"{kind} start exe={exe} cwd={workDir}");
        Info(kind + " is starting in this console");
        using var p = Process.Start(psi)!;
        Log($"{kind} started pid={p.Id}");
        p.WaitForExit();
        sw.Stop();
        elapsedMs = sw.ElapsedMilliseconds;
        Log($"{kind} exit {p.ExitCode} ({elapsedMs}ms)");
        if (p.ExitCode != 0)
        {
            if (ChosenCli == CliKind.Grok && !string.IsNullOrEmpty(sessionDir))
            {
                string debugLog = Path.Combine(sessionDir, "grok-debug.log");
                string tail = LauncherSupport.ReadGrokDebugTail(debugLog);
                if (tail.Length > 0)
                {
                    Log("grok debug log (" + debugLog + "):\n" + tail);
                    Warn(Trunc(Regex.Replace(tail, @"\s+", " "), 500));
                }
                else
                    Warn($"grok exit {p.ExitCode}; no diagnostics in {debugLog}");
            }
            else
                Warn($"{kind} exit {p.ExitCode} (no captured stderr; interactive CLI).");
        }
        Info($"{CliLaunch.KindName(ChosenCli)} exited ({p.ExitCode}).");
        return p.ExitCode;
    }

    /// <summary>FR #570: keep RunGrok name for Grok-only callers; forwards to RunChosenCli.</summary>
    static int RunGrok(string grok, string workDir, List<string> gargs) => RunChosenCli(grok, workDir, gargs);

    static string CaptureCliHelp(string exe)
    {
        try
        {
            var psi = new ProcessStartInfo(exe)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add("--help");
            using var p = Process.Start(psi);
            if (p == null) return "";
            string stdout = p.StandardOutput.ReadToEnd();
            string stderr = p.StandardError.ReadToEnd();
            p.WaitForExit(15_000);
            return stdout + "\n" + stderr;
        }
        catch (Exception ex)
        {
            Warn("FR #570: could not read " + exe + " --help (" + ex.GetType().Name + "); starting with work directory only.");
            return "";
        }
    }

    static string Short(string session) => session.Replace("-", "")[..Math.Min(8, session.Replace("-", "").Length)].ToLowerInvariant();

    // Issue #278: one closed webhook entry. Fixture env never contacts the network.
    // A live GET is a single attempt with no retry. Non-success is delivery unverified.
    static bool RunHoursGate(string sessionId, string? sessionDir, string expectedCustomer, string expectedProject, out string detail)
    {
        ReadPersistedHours(sessionDir, out string fileId, out string fileStart, out string fileOwner);
        var onBehalf = BobHours.ResolveOnBehalfOf(sessionDir);
        if (!onBehalf.Ok)
        {
            detail = onBehalf.Detail + " No request sent.";
            return false;
        }
        string user = onBehalf.UserLogin;
        if (fileOwner.Length > 0 && !string.Equals(fileOwner, user, StringComparison.Ordinal))
        {
            detail = "hours entry owner does not match session CredMan user. No request sent.";
            return false;
        }
        ReadHoursRouting(sessionDir, out string routedCustomer, out string routedProject, out string routedOwner);
        if (routedOwner.Length > 0 && !string.Equals(routedOwner, user, StringComparison.Ordinal))
        {
            detail = "hours routing owner does not match session owner. No request sent.";
            return false;
        }
        string entryId = (HoursEntryIdArg ?? Environment.GetEnvironmentVariable("PRIORITY_AGENT_HOURS_ENTRY_ID") ?? "").Trim();
        if (entryId.Length == 0) entryId = fileId;
        var expect = new BobHoursExpect(
            BobHours.IdempotencyKeyForSession(sessionId),
            entryId,
            user,
            routedCustomer.Length > 0 ? routedCustomer : expectedCustomer ?? "",
            routedProject.Length > 0 ? routedProject : expectedProject ?? "");
        var pre = BobHours.Precheck(expect);
        if (!pre.Ok) { detail = pre.Detail + " No request sent."; return false; }

        string? fixture = Environment.GetEnvironmentVariable("PRIORITY_AGENT_HOURS_JSON");
        string json;
        if (!string.IsNullOrWhiteSpace(fixture))
        {
            if (!File.Exists(fixture)) { detail = "hours fixture missing. No request sent."; return false; }
            json = File.ReadAllText(fixture);
        }
        else
        {
            DateTimeOffset? started = BobHours.TryParseInstant(fileStart, out var parsedStart) ? parsedStart : null;
            var window = BobHours.WindowForStart(started, DateTimeOffset.UtcNow);
            string query = BobHours.BuildListQuery(user, window.FromDay, window.ToDay);
            if (!TryFetchHoursList(query, out json, out detail)) return false;
        }
        var result = BobHours.Evaluate(json, expect);
        detail = result.Detail;
        return result.Ok;
    }

    static void ReadPersistedHours(string? sessionDir, out string id, out string start, out string owner)
    {
        id = "";
        start = "";
        owner = "";
        if (string.IsNullOrEmpty(sessionDir)) return;
        string path = Path.Combine(sessionDir, "hours-entry.json");
        if (!File.Exists(path)) return;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String)
                id = (idEl.GetString() ?? "").Trim();
            if (doc.RootElement.TryGetProperty("start", out var startEl) && startEl.ValueKind == JsonValueKind.String)
                start = (startEl.GetString() ?? "").Trim();
            if (doc.RootElement.TryGetProperty("on_behalf_of", out var ownerEl) && ownerEl.ValueKind == JsonValueKind.String)
                owner = (ownerEl.GetString() ?? "").Trim();
        }
        catch { }
    }

    static string? ReadSessionOwner(string sessionDir)
    {
        string path = Path.Combine(sessionDir, "identity.json");
        if (!File.Exists(path)) return null;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.TryGetProperty("priorityUserLogin", out var user) && user.ValueKind == JsonValueKind.String)
                return (user.GetString() ?? "").Trim();
        }
        catch { }
        return null;
    }

    static void ReadHoursRouting(string? sessionDir, out string customer, out string project, out string owner)
    {
        customer = "";
        project = "";
        owner = "";
        if (string.IsNullOrEmpty(sessionDir)) return;
        string path = Path.Combine(sessionDir, "hours-routing.json");
        if (!File.Exists(path)) return;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return;
            customer = RoutingString(doc.RootElement, "customer");
            project = RoutingString(doc.RootElement, "project");
            owner = RoutingString(doc.RootElement, "on_behalf_of");
        }
        catch { }
    }

    static string RoutingString(JsonElement obj, string name)
    {
        if (!obj.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
            return "";
        return (value.GetString() ?? "").Trim();
    }

    static bool TryFetchHoursList(string query, out string json, out string detail)
    {
        // FR #619: spinner on the blocking hours list GET. Relaunch and SKIP stay in the caller.
        var result = HoursListFetch.Run(() => FetchHoursListOnce(query));
        json = result.Json;
        detail = result.Detail;
        return result.Ok;
    }

    static HoursFetchResult FetchHoursListOnce(string query)
    {
        string url = "https://bob.ntsa.uk/bob/v1/hours?" + query;
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            using var resp = http.GetAsync(url).GetAwaiter().GetResult();
            if (!resp.IsSuccessStatusCode)
            {
                string fail = "hours GET HTTP " + (int)resp.StatusCode + "; delivery unverified; no retry";
                return new HoursFetchResult(false, "", fail);
            }
            string body = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HoursFetchResult(true, body, "");
        }
        catch (Exception ex)
        {
            string fail = "hours GET unavailable; delivery unverified; no retry (" + ex.GetType().Name + ")";
            return new HoursFetchResult(false, "", fail);
        }
    }

    // ------------------------------------------------------------------ git / gh
    static string Git = "git", Gh = "gh";
    static string Home => UserProfilePaths.ResolveUserProfile();

    static string? FindClone(string name, string fullName)
    {
        foreach (var root in SearchRoots.Prepend(CloneRoot).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            string d = Path.Combine(root, name);
            CloneSighting hit = ProbeClonePath(d, fullName);
            if (CloneResolve.IsUsable(hit.Kind)) return hit.Path;
        }
        return null;
    }

    /// <summary>FR #597: accept SimonBarnett/priority-mcp and legacy SimonBarnett/agentic_fomprep origins.</summary>
    static bool OriginMatchesRepo(string url, string fullName)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        if (url.Contains(fullName, StringComparison.OrdinalIgnoreCase)) return true;
        bool priorityAgent = fullName.Equals(FomprepFullName, StringComparison.OrdinalIgnoreCase)
            || fullName.Equals(Owner + "/" + FomprepRepoAlias, StringComparison.OrdinalIgnoreCase);
        if (!priorityAgent) return false;
        return url.Contains(FomprepFullName, StringComparison.OrdinalIgnoreCase)
            || url.Contains(Owner + "/" + FomprepRepoAlias, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>FR #792: one search-root probe with bounded git remote/status.</summary>
    static CloneSighting ProbeClonePath(string d, string fullName)
    {
        if (!Directory.Exists(d))
            return new CloneSighting(d, CloneKind.Missing);
        if (!Directory.Exists(Path.Combine(d, ".git")))
        {
            Warn($"{d} exists but is not a git clone (no .git) - empty stub skipped");
            return new CloneSighting(d, CloneKind.Stub);
        }
        string? url = GitOutTimed(d, GitProbeTimeoutMs, "remote", "get-url", "origin");
        if (url == null)
        {
            Warn($"{d}: git remote get-url timed out after {GitProbeTimeoutMs}ms - skipped (FR #792)");
            return new CloneSighting(d, CloneKind.TimedOut);
        }
        if (!OriginMatchesRepo(url, fullName))
            return new CloneSighting(d, CloneKind.WrongOrigin);
        string? porcelain = GitOutTimed(d, GitProbeTimeoutMs, "status", "--porcelain");
        if (porcelain == null)
        {
            Warn($"{d}: git status timed out after {GitProbeTimeoutMs}ms - skipped (FR #792)");
            return new CloneSighting(d, CloneKind.TimedOut);
        }
        bool dirty = porcelain.Length > 0;
        return new CloneSighting(d, dirty ? CloneKind.Dirty : CloneKind.Clean);
    }

    static string? EnsureClone(string name, string fullName, string branch, bool alwaysPull, bool preferClean)
    {
        // FR #240: a valid clone with uncommitted changes is usable (warn, skip pull).
        // preferClean is unused for selection: dirty must never be skipped.
        _ = preferClean;
        // FR #792: ordered roots; timed git probes; short-circuit when preferred root is usable.
        // FR #794: sightings probe wall time.
        var swSight = Stopwatch.StartNew();
        IEnumerable<string> orderedRoots = SearchRoots.Prepend(CloneRoot).Distinct(StringComparer.OrdinalIgnoreCase);
        var sightings = CloneResolve.CollectSightings(
            orderedRoots,
            CloneRoot,
            name,
            d => ProbeClonePath(d, fullName),
            shortCircuitPreferredUsable: true);
        swSight.Stop();
        Phase("ensureclone_sightings", swSight.ElapsedMilliseconds, root: CloneRoot, extra: $"repo={name} count={sightings.Count}");
        string? dir = CloneResolve.SelectUsable(sightings, out string? pickReason);
        if (dir == null)
        {
            string preferred = Path.Combine(CloneRoot, name);
            bool preferredVacant = !Directory.Exists(preferred) || !Directory.EnumerateFileSystemEntries(preferred).Any();
            if (preferredVacant)
            {
                if (DryRun && !alwaysPull) { Info($"would clone {fullName} -> {preferred}"); return null; }
                Info($"cloning {fullName} -> {preferred}");
                Directory.CreateDirectory(CloneRoot);
                int rc;
                while (true)
                {
                    var swClone = Stopwatch.StartNew();
                    rc = ConsoleWait.WithWait("clone", () => RunTo(Gh, CloneRoot, "repo", "clone", fullName, preferred));
                    swClone.Stop();
                    Phase("ensureclone_clone", swClone.ElapsedMilliseconds, path: preferred);
                    if (rc == 0)
                        break;
                    var retryPick = ConsolePick.PickListWithDismiss(new[] { "Retry", "Cancel" }, "Clone failed:");
                    if (retryPick.Dismiss == PickDismiss.Back || retryPick.Index is null or 1)
                        break;
                    try
                    {
                        if (Directory.Exists(preferred))
                            Directory.Delete(preferred, true);
                    }
                    catch { }
                }
                Check(rc == 0, $"cloned {fullName}");
                return rc == 0 ? preferred : null;
            }
            Err(CloneResolve.FatalUnavailable(fullName, sightings));
            return null;
        }
        if (pickReason != null && pickReason.Contains("dirty", StringComparison.OrdinalIgnoreCase))
            Warn($"{dir} has uncommitted changes: using it and skipping pull");
        Info($"clone: {dir}");
        string beforeFull = GitOut(dir, "rev-parse", "HEAD");
        string before = GitOut(dir, "rev-parse", "--short", "HEAD");
        string cur = GitOut(dir, "rev-parse", "--abbrev-ref", "HEAD");
        // FR #791: skip network fetch when a recent successful pull left HEAD==origin/branch.
        // --force-pull / ForcePull always fetches. Dirty clones still skip merge (FR #240).
        TimeSpan pullTtl = ClonePullTtl.ResolveTtl(Environment.GetEnvironmentVariable("PRIORITY_AGENT_CLONE_PULL_TTL_MIN"));
        string? stampJson = null;
        try
        {
            string stampPath = ClonePullTtl.StampPath(dir);
            if (File.Exists(stampPath)) stampJson = File.ReadAllText(stampPath);
        }
        catch { }
        if (ClonePullTtl.ShouldSkipFetch(beforeFull, branch, ForcePull, DateTime.UtcNow, pullTtl, stampJson))
        {
            Info($"skip fetch (TTL {((int)pullTtl.TotalMinutes)}m): tip {before} still current from last pull");
            return dir;
        }
        var swFetch = Stopwatch.StartNew();
        int frc = ConsoleWait.WithWait("fetch", () => RunTo(Git, dir, "fetch", "--prune", "--quiet", "origin"));
        swFetch.Stop();
        Phase("ensureclone_fetch", swFetch.ElapsedMilliseconds, path: dir);
        if (frc != 0) { Warn("git fetch failed (offline?) - using local copy"); return dir; }
        string behind = GitOut(dir, "rev-list", "--count", $"HEAD..origin/{branch}");
        bool dirtyNow = GitOut(dir, "status", "--porcelain").Length > 0;
        if (cur != branch || dirtyNow)
        {
            Warn($"on '{cur}'{(dirtyNow ? ", uncommitted changes" : "")}: not fast-forwarding ({behind} commit(s) behind origin/{branch}).");
            return dir;
        }
        if (!alwaysPull) { Info($"{behind} commit(s) behind origin/{branch}; dry run - not fast-forwarding."); return dir; }
        var swFf = Stopwatch.StartNew();
        int mrc = ConsoleWait.WithWait("fast-forward", () => RunTo(Git, dir, "merge", "--ff-only", "--quiet", $"origin/{branch}"));
        swFf.Stop();
        Phase("ensureclone_ff", swFf.ElapsedMilliseconds, path: dir);
        string after = GitOut(dir, "rev-parse", "--short", "HEAD");
        string afterFull = GitOut(dir, "rev-parse", "HEAD");
        string remote = GitOut(dir, "rev-parse", "--short", $"origin/{branch}");
        string remoteFull = GitOut(dir, "rev-parse", $"origin/{branch}");
        Check(mrc == 0 && after == remote, $"fast-forward {name}: {before} -> {after} (origin/{branch} {remote}, was {behind} behind)");
        // Stamp only when HEAD matches origin/branch after a successful pull path.
        if (mrc == 0 && string.Equals(afterFull, remoteFull, StringComparison.OrdinalIgnoreCase))
            TryWriteClonePullStamp(dir, afterFull, remoteFull, branch);
        return dir;
    }

    static void TryWriteClonePullStamp(string cloneDir, string head, string origin, string branch)
    {
        try
        {
            string path = ClonePullTtl.StampPath(cloneDir);
            string? parent = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent)) Directory.CreateDirectory(parent);
            File.WriteAllText(path, ClonePullTtl.BuildStampJson(head, origin, branch, DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            Warn("could not write clone pull stamp: " + ex.Message);
        }
    }

    static GitcustCatalog.Snapshot? GitcustSnap;

    static List<Customer> ListCustomers(bool forceRefresh = false)
    {
        _ = forceRefresh;
        GitcustCatalog.Snapshot? snap;
        try
        {
            snap = ConsoleWait.WithWait("customers", () =>
            {
                GitcustCatalog.Snapshot? loaded = GitcustCatalog.TryLoad();
                if (loaded == null)
                {
                    Err("gitcust failed");
                    throw new InvalidOperationException("gitcust failed");
                }
                return loaded;
            });
        }
        catch (InvalidOperationException)
        {
            return new();
        }
        GitcustSnap = snap;
        Info($"customers from /gitcust ({snap!.Customers.Count}, tasks {snap.Tasks.Count})");
        return snap.Customers.ToList();
    }

    static void TryWriteCustomerCache(string path, List<Customer> customers)
    {
        try
        {
            string? parent = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent)) Directory.CreateDirectory(parent);
            var rows = customers
                .Select(c => new CustomerCacheRow(c.Name, c.FullName, c.DefaultBranch, c.Description))
                .ToList();
            File.WriteAllText(path, CustomerListCache.BuildJson(Topic, DateTime.UtcNow, rows));
        }
        catch (Exception ex)
        {
            Warn("could not write customer cache: " + ex.Message);
        }
    }

    /// <summary>FR #1026: retry mcp add when ~/.grok/config.toml is locked by another grok process.</summary>
    static (int rc, string stdout, string stderr) GrokMcpAddWithConfigLockRetry(string grok, string action, string localWant, params string[] addArgs)
    {
        int[] delaysMs = { 0, 400, 800, 1200 };
        int lastRc = 1;
        string lastSo = "";
        string lastSe = "";
        string lastOut = "";
        for (int attempt = 0; attempt < delaysMs.Length; attempt++)
        {
            if (delaysMs[attempt] > 0)
                Warn($"mcp add config lock; retry in {delaysMs[attempt]}ms (another grok may hold ~/.grok/config.toml)");
            if (delaysMs[attempt] > 0) Thread.Sleep(delaysMs[attempt]);
            var (rc, so, se) = Capture(grok, null, addArgs);
            lastRc = rc;
            lastSo = so;
            lastSe = se;
            lastOut = (so + Environment.NewLine + se).Trim();
            if (rc == 0) return (0, so, se);
            var (_, listOut, _) = Capture(grok, null, "mcp", "list");
            if (!LauncherSupport.ShouldRetryGrokMcpAdd(rc, lastOut, listOut, McpName, action, localWant))
                return (rc, so, se);
        }
        if (LauncherSupport.GrokMcpAddLooksLikeConfigLock(lastOut))
            Warn("mcp add still blocked: close other grok sessions, then retry (orphan grok locks ~/.grok/config.toml)");
        return (lastRc, lastSo, lastSe);
    }

    /// <summary>FR #1022 / follow-up: mcp add can fail with config lock while the server is already registered.</summary>
    static void CheckGrokMcpAdd(int addExitCode, string? addStderr, string grok, string action, string localWant, string successMessage)
    {
        if (addExitCode == 0)
        {
            Check(true, successMessage);
            return;
        }
        string addErr = (addStderr ?? "").Trim();
        bool accessDenied = LauncherSupport.IsMcpAddAccessDenied(addErr);
        // Re-list; on Access denied wait briefly and try again (config.toml lock race).
        if (accessDenied) Thread.Sleep(400);
        var (_, outp, listErr) = Capture(grok, null, "mcp", "list");
        string listed = LauncherSupport.ParseGrokMcpListValue(outp, McpName) ?? "";
        if (listed.Length == 0)
        {
            Thread.Sleep(400);
            (_, outp, listErr) = Capture(grok, null, "mcp", "list");
            listed = LauncherSupport.ParseGrokMcpListValue(outp, McpName) ?? "";
        }
        string? cfgUrl = LauncherSupport.ReadMcpUrlFromGrokConfigToml(
            LauncherSupport.TryReadGrokConfigToml(null), McpName);
        if (listed.Length == 0 && !string.IsNullOrWhiteSpace(cfgUrl))
            listed = cfgUrl!;
        else if (accessDenied && !LauncherSupport.GrokMcpListShowsWantedRegistration(listed, action, localWant)
                 && !string.IsNullOrWhiteSpace(cfgUrl))
            listed = cfgUrl!;
        if (LauncherSupport.GrokMcpListShowsWantedRegistration(listed, action, localWant))
        {
            string detail = accessDenied && addErr.Length > 0
                ? Trunc(addErr, 200)
                : string.IsNullOrWhiteSpace(listErr) ? $"mcp add exit {addExitCode}" : Trunc(listErr.Trim(), 200);
            Warn($"mcp add failed ({detail}) but {McpName} is already registered: {listed}");
            Check(true, $"MCP '{McpName}' present after add failure (soft-ok): {listed}");
            return;
        }
        string failMsg = accessDenied && addErr.Length > 0 ? addErr : listErr.Trim();
        if (!string.IsNullOrWhiteSpace(failMsg))
        {
            Log(failMsg);
            Warn(Trunc(failMsg, 300));
        }
        Check(false, successMessage + $" (mcp add exit {addExitCode})");
    }

    // ------------------------------------------------------------------ grok config
    // PR #1140 / FR weights row: register only MCP ids enabled in Weights (no default priority-catalog).

    static string WeightMcpSentence()
    {
        PriorityStartSettings.LoadWeightsRowIfNeeded();
        var enabled = PriorityStartSettings.WeightsEnabledMcps;
        if (enabled == null || enabled.Count == 0) return "none";
        var parts = new System.Collections.Generic.List<string>();
        foreach (string id in enabled)
        {
            if (Bobiverse.AgentBase.BaseAgent.TryGrokRegistration(id, PriorityStartSettings.WeightsMcpInfoUrls, out string name, out string url))
                parts.Add(name + " at " + url);
        }
        return parts.Count == 0 ? "none" : string.Join(", ", parts);
    }

    static void EnsureGrokMcp(string grok, string? localClone)
    {
        _ = localClone;
        PriorityStartSettings.LoadWeightsRowIfNeeded();
        var enabled = PriorityStartSettings.WeightsEnabledMcps ?? System.Array.Empty<string>();
        Header("Priority Agent " + LauncherBannerVersion());
        if (enabled.Count == 0) Info("MCP none");
        EnsureWeightsHostedMcps(grok, enabled);
    }

    static void EnsureWeightsHostedMcps(string grok, IReadOnlyList<string> enabledIds)
    {
        foreach (string weightsId in enabledIds)
        {
            if (!Bobiverse.AgentBase.BaseAgent.TryGrokRegistration(weightsId, PriorityStartSettings.WeightsMcpInfoUrls, out string grokName, out string url))
                continue;
            Info("MCP " + grokName + " " + url);
            string? configured = LauncherSupport.ReadMcpUrlFromGrokConfigToml(
                LauncherSupport.TryReadGrokConfigToml(null), grokName);
            if (!string.IsNullOrEmpty(configured) && configured.Contains(url, StringComparison.OrdinalIgnoreCase))
            {
                Check(true, $"MCP '{grokName}' kept (config.toml): {configured}");
                continue;
            }
            var (rc, outp, _) = ConsoleWait.WithWait("mcp " + grokName, () => Capture(grok, null, "mcp", "list"));
            string current = LauncherSupport.ParseGrokMcpListValue(outp, grokName) ?? "";
            if (current.Contains(url, StringComparison.OrdinalIgnoreCase))
            {
                Check(true, $"MCP '{grokName}' kept (weights): {current}");
                continue;
            }
            if (DryRun)
            {
                Info($"would run: grok mcp add --transport http {grokName} {url}   (weights {weightsId})");
                continue;
            }
            var (arc, _, addErr) = ConsoleWait.WithWait("mcp " + grokName, () =>
                GrokMcpAddWithConfigLockRetry(grok, "register-hosted", "", "mcp", "add", "--transport", "http", grokName, url));
            CheckGrokMcpAdd(arc, addErr, grok, "register-hosted", "", $"registered MCP '{grokName}' (weights {weightsId}) -> {url}");
        }
    }

    // stdio.mjs needs Node 18+ (ES modules, node: imports). MarchHare's PATH node is v8, so check versions.
    static string? FindNode(out string seen)
    {
        var cands = new List<string>();
        string? env = Environment.GetEnvironmentVariable("PRIORITY_AGENT_NODE");
        if (!string.IsNullOrEmpty(env)) cands.Add(env);
        foreach (var root in new[] { @"D:\tools\node", @"C:\tools\node" })
            try { if (Directory.Exists(root)) cands.AddRange(Directory.EnumerateFiles(root, "node.exe", new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 2 })); } catch { }
        foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            try { string f = Path.Combine(d.Trim('"'), "node.exe"); if (File.Exists(f)) cands.Add(f); } catch { }
        cands.Add(@"C:\Program Files\nodejs\node.exe"); cands.Add(@"D:\Program Files\nodejs\node.exe");
        var notes = new List<string>();
        foreach (var c in cands.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!File.Exists(c)) continue;
            string v = "";
            try { v = Capture(c, null, "--version").Item2.Trim(); } catch { }
            notes.Add($"{c} {v}");
            if (v.StartsWith("v") && int.TryParse(v[1..].Split('.')[0], out int major) && major >= 18) { seen = string.Join("; ", notes); return c; }
        }
        seen = notes.Count == 0 ? "none" : string.Join("; ", notes);
        return null;
    }

    static string FindCatalogDir()
    {
        foreach (var root in SearchRoots.Prepend(CloneRoot).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var leaf in new[] { FomprepRepo, FomprepRepoAlias })
            {
                string c = Path.Combine(root, leaf, "v2", "apps", "mcp-catalog", "catalog");
                if (Directory.Exists(c)) return c;
            }
        }
        return Path.Combine(CloneRoot, FomprepRepo, "v2", "apps", "mcp-catalog", "catalog");
    }

    /// <summary>Drop a cloned priority-mcp / agentic_fomprep skill path. Skills are the hosted MCP only.</summary>
    static void RemoveCloneSkillPaths()
    {
        string cfg = Path.Combine(Home, ".grok", "config.toml");
        if (!File.Exists(cfg)) { Check(true, "no grok config.toml skill path to remove"); return; }
        string text = File.ReadAllText(cfg);
        string nl = text.Contains("\r\n") ? "\r\n" : "\n";
        var kept = new List<string>();
        bool changed = false;
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            bool drop = line.Contains("priority-mcp/.grok/skills", StringComparison.OrdinalIgnoreCase)
                || line.Contains("priority-mcp\\.grok\\skills", StringComparison.OrdinalIgnoreCase)
                || line.Contains("agentic_fomprep/.grok/skills", StringComparison.OrdinalIgnoreCase)
                || line.Contains("agentic_fomprep\\.grok\\skills", StringComparison.OrdinalIgnoreCase);
            if (drop) { changed = true; continue; }
            kept.Add(line);
        }
        if (!changed) { Check(true, "grok skills paths do not point at a priority-mcp clone"); return; }
        if (DryRun) { Info("would remove priority-mcp clone skill paths from " + cfg); return; }
        File.Copy(cfg, cfg + $".bak-priorityagent-{DateTime.Now:yyyyMMddHHmmss}");
        File.WriteAllText(cfg, string.Join(nl, kept) + (text.EndsWith('\n') ? nl : ""));
        Check(true, "removed priority-mcp clone skill paths from " + cfg);
    }

    static void EnsureGrokSkillsPath(string skillsDir)
    {
        string cfg = Path.Combine(Home, ".grok", "config.toml");
        string want = skillsDir.Replace('\\', '/');
        string text = File.Exists(cfg) ? File.ReadAllText(cfg) : "";
        if (text.Replace('\\', '/').Replace("//", "/").Contains(want, StringComparison.OrdinalIgnoreCase))
        { Check(true, $"skills path in {cfg}: {want}"); return; }

        string nl = text.Contains("\r\n") ? "\r\n" : "\n";
        string? updated = null;
        var hdr = Regex.Match(text, @"^[ \t]*\[skills\][ \t]*\r?$", RegexOptions.Multiline);
        if (!hdr.Success)
            updated = text.TrimEnd() + nl + nl + "[skills]" + nl + $"paths = [\"{want}\"]" + nl;
        else
        {
            int start = hdr.Index + hdr.Length;
            var nextHdr = Regex.Match(text[start..], @"^[ \t]*\[", RegexOptions.Multiline);
            int end = nextHdr.Success ? start + nextHdr.Index : text.Length;
            string section = text[start..end];
            var pl = Regex.Match(section, @"^([ \t]*paths[ \t]*=[ \t]*\[)(.*)\][ \t]*\r?$", RegexOptions.Multiline);
            if (pl.Success)
            {
                string inner = pl.Groups[2].Value.Trim();
                string newLine = pl.Groups[1].Value + (inner.Length > 0 ? inner.TrimEnd(',') + ", " : "") + $"\"{want}\"]";
                updated = text[..(start + pl.Index)] + newLine + text[(start + pl.Index + pl.Length)..];
            }
            else if (!Regex.IsMatch(section, @"^[ \t]*paths[ \t]*=", RegexOptions.Multiline))
                updated = text[..start] + nl + $"paths = [\"{want}\"]" + text[start..];
        }
        if (updated == null)
        { Warn($"{cfg} has a multi-line [skills] paths; add \"{want}\" to it by hand."); Fails++; return; }
        if (DryRun) { Info($"would add skills path \"{want}\" to {cfg} (backup first)"); return; }
        if (File.Exists(cfg)) File.Copy(cfg, cfg + $".bak-priorityagent-{DateTime.Now:yyyyMMddHHmmss}");
        File.WriteAllText(cfg, updated);
        Check(true, $"added skills path \"{want}\" to {cfg} (backup kept)");
    }

    static void GrokInspect(string grok, string workDir)
    {
        // FR #618: skills registration check is a grok process wait; spinner on the console only.
        var sw = Stopwatch.StartNew();
        var (rc, outp, _) = ConsoleWait.WithWait("skills", () => Capture(grok, workDir, "inspect"));
        sw.Stop();
        Phase("grok_inspect", sw.ElapsedMilliseconds, path: workDir);
        Check(rc == 0 && outp.Contains("priority-", StringComparison.OrdinalIgnoreCase), "grok inspect sees priority-* skills");
        Check(rc == 0 && outp.Contains(McpName, StringComparison.OrdinalIgnoreCase), $"grok inspect sees MCP '{McpName}'");
    }

    static void FuelCheck()
    {
        // FR #616: spinner on the blocking fuel report GET. Continue-anyway prompt stays outside WithWait.
        // FR #677: read pcent.grok-build / weekly (xAI remaining); grok-chat is Cursor Sand only.
        var sw = Stopwatch.StartNew();
        var fetched = FuelReportFetch.Run(FetchFuelReportOnce);
        sw.Stop();
        Phase("fuel_report", sw.ElapsedMilliseconds);
        if (fetched.Ok)
        {
            try
            {
                using var doc = JsonDocument.Parse(fetched.Json);
                string m = Environment.MachineName.ToLowerInvariant();
                if (FuelMeter.TryGetMachine(doc.RootElement, m, out var me)
                    && FuelMeter.TryRead(me, out var reading))
                {
                    if (reading.Percent > 0)
                    {
                        Check(true, $"fuel: {reading.Key} {reading.Percent}% on {m} -> pool");
                        return;
                    }
                    Warn($"fuel: {reading.Key} is 0% on {m} (pool empty).");
                    // PRI-02: no tokens left on this box. Dialog, then quit. Do not start.
                    if (!DryRun && !Smoke)
                        NoTokenGate.ShowDialog();
                    throw new Exception("stopped: no tokens");
                }
                else Warn($"fuel: no grok-build/weekly figure for {m} in the Bob report (unknown).");
            }
            catch (Exception ex)
            {
                // PRI-02: do not swallow the no-token quit (or other stopped: gates).
                if (ex.Message != null && ex.Message.StartsWith("stopped:", StringComparison.Ordinal))
                    throw;
                Warn("fuel: Bob report unavailable (" + ex.Message + ")");
            }
        }
        else Warn("fuel: Bob report unavailable (" + fetched.Detail + ")");
        if (!DryRun && !Smoke && !Console.IsInputRedirected)
        {
            // Ask clears the screen. The reason must be reprinted after that clear.
            string fuelWhy = fetched.Ok
                ? "fuel: no grok-build/weekly figure for this machine in the Bob report (unknown)."
                : "fuel: Bob report unavailable (" + fetched.Detail + ")";
            string fuelAns = Ask("Continue anyway? [y/N]: ", new[] { fuelWhy });
            if (ConsoleQuestions.IsBack(fuelAns))
                throw new Exception("esc-back");
            if (!fuelAns.StartsWith("y", StringComparison.OrdinalIgnoreCase))
                throw new Exception("stopped: no grok fuel");
        }
    }

    static FuelFetchResult FetchFuelReportOnce()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            string body = http.GetStringAsync(FuelUrl).GetAwaiter().GetResult();
            return new FuelFetchResult(true, body, "");
        }
        catch (Exception ex)
        {
            return new FuelFetchResult(false, "", ex.Message);
        }
    }

    static int RulesVersion(string text)
    {
        var m = Regex.Match(text, @"rules-version:\s*(\d+)");
        return m.Success ? int.Parse(m.Groups[1].Value) : 1;
    }

    // Embedded rules only. Do not read launcher/agent-rules.md from a git clone.
    static string LoadRules(out string src)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("agent-rules.md")!;
        string embedded = new StreamReader(s).ReadToEnd();
        src = $"embedded agent-rules.md (v{RulesVersion(embedded)})";
        return embedded;
    }

    /// <summary>FR #812: ask kind + title, POST /gitcust, then the caller launches Plan mode.</summary>
    static int BeginNewSubfolder(string customerRepo, string? presetTitle, out string kind, out string title)
    {
        kind = "";
        title = "";
        Header("[3b] New subfolder — Plan mode");
        Info("Plan MCP " + NewSubfolderPlan.PlanMcpUrl + " (Plan skill DAG, not a worker seat)");
        while (true)
        {
        var kindPick = ConsolePick.PickListWithDismiss(NewSubfolderPlan.Kinds, "Kind:");
        if (kindPick.Dismiss == PickDismiss.Back)
            return 4;
        if (kindPick.Index is not int pickedKind
            || !NewSubfolderPlan.TryParseKind(NewSubfolderPlan.Kinds[pickedKind], out kind))
        {
            Err("Kind must be SC, SO, or WBS.");
            Pause();
            return 2;
        }
        title = string.IsNullOrWhiteSpace(presetTitle) ? Ask("Title: ") : presetTitle.Trim();
        if (ConsoleQuestions.IsBack(title))
            continue;
        if (string.IsNullOrWhiteSpace(title))
        {
            Err("Title is required.");
            Pause();
            return 2;
        }
        break;
        }
        string repoFull = customerRepo.Trim();
        string owner = repoFull.Contains('/') ? repoFull[..repoFull.IndexOf('/')] : Owner;
        string key = repoFull.Contains('/') ? repoFull[(repoFull.LastIndexOf('/') + 1)..] : repoFull;
        string folder = title.Trim();
        using var taskDoc = GitcustContracts.BuildPostFirstSubfolder(key, kind.ToLowerInvariant(), folder, title.Trim());
        string payload = taskDoc.RootElement.GetRawText();
        if (DryRun)
        {
            Info("dry-run: would POST " + NewSubfolderPlan.GitcustPath + " " + payload);
            Info("dry-run: would add folder " + folder + " to " + repoFull);
            return 0;
        }
        NewSubfolderPlan.GitcustPostResult posted;
        try
        {
            posted = NewSubfolderPlan.Post(NewSubfolderPlan.DefaultBobOrigin, payload);
        }
        catch (Exception ex)
        {
            Err("gitcust POST failed: " + ex.Message);
            Pause();
            return 1;
        }
        if (!posted.Ok)
        {
            Err("gitcust POST " + posted.Status + " " + Trunc(posted.Body, 200));
            Pause();
            return 1;
        }
        Check(true, "POST " + NewSubfolderPlan.GitcustPath + " " + posted.Status);
        int folderRc = CustomerRepoSeed.AddFolder(
            new CustomerRepoSeed.Request(owner, key, Topic, folder, title.Trim(), "", ODataAllowlist.Company),
            Info, Err);
        if (folderRc != 0)
        {
            Err("subfolder was catalogued but not added to " + repoFull);
            Pause();
            return folderRc;
        }
        return 0;
    }

    // ------------------------------------------------------------------ Haitch handoff
    static int Haitch(string what)
    {
        string msg = "Ask Haitch: " + what;
        Header("Needs Haitch");
        Console.WriteLine("  " + msg);
        Console.WriteLine("  The launcher does not create customer repos or project folders. Haitch does.");
        Console.WriteLine("  Customer setup template: launcher/customer-setup (SC/SO folder, project.md, webhook hours).");
        Console.WriteLine("  Run the launcher again once it exists.");
        try
        {
            var psi = new ProcessStartInfo("clip.exe") { RedirectStandardInput = true, UseShellExecute = false, CreateNoWindow = true };
            using var p = Process.Start(psi)!; p.StandardInput.Write(msg); p.StandardInput.Close(); p.WaitForExit(3000);
            Console.WriteLine("  (copied to clipboard)");
        }
        catch { }
        Log(msg);
        Pause();
        return 3;
    }

    // ------------------------------------------------------------------ helpers
    static string? Which(string exe, string? testOverride, params string[] known)
    {
        if (!string.IsNullOrWhiteSpace(testOverride) && File.Exists(testOverride)) return testOverride;
        foreach (var k in known) if (File.Exists(k)) return k;
        foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            try { string f = Path.Combine(d.Trim('"'), exe); if (File.Exists(f)) return f; } catch { }
        }
        return null;
    }

    static (int, string, string) Capture(string exe, string? cwd, params string[] args)
    {
        string label = Path.GetFileNameWithoutExtension(exe) + (args.Length > 0 ? " " + args[0] : "");
        return ConsoleWait.WithWait(label, () =>
        {
            var (rc, o, e, _) = CaptureTimed(exe, cwd, timeoutMs: 0, args);
            return (rc, o, e);
        });
    }

    /// <summary>FR #792: optional WaitForExit timeout; timedOut=true when killed.</summary>
    static (int ExitCode, string StdOut, string StdErr, bool TimedOut) CaptureTimed(
        string exe,
        string? cwd,
        int timeoutMs,
        params string[] args)
    {
        var psi = new ProcessStartInfo(exe) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        if (cwd != null) psi.WorkingDirectory = cwd;
        foreach (var a in args) psi.ArgumentList.Add(a);
        psi.Environment["GIT_TERMINAL_PROMPT"] = "0";
        using var p = Process.Start(psi)!;
        var so = p.StandardOutput.ReadToEndAsync(); var se = p.StandardError.ReadToEndAsync();
        bool timedOut = false;
        if (timeoutMs > 0)
        {
            if (!p.WaitForExit(timeoutMs))
            {
                timedOut = true;
                try { p.Kill(entireProcessTree: true); } catch { try { p.Kill(); } catch { } }
                try { p.WaitForExit(3_000); } catch { }
            }
        }
        else
        {
            p.WaitForExit();
        }
        string outText = "";
        string errText = "";
        try { outText = so.Result; } catch { }
        try { errText = se.Result; } catch { }
        int code = timedOut ? -1 : p.ExitCode;
        Log($"$ {Path.GetFileName(exe)} {string.Join(' ', args.Select(Quote))} -> {(timedOut ? "timeout" : code.ToString())}");
        return (code, outText, errText, timedOut);
    }

    static int RunTo(string exe, string? cwd, params string[] args)
    {
        var (rc, o, e) = Capture(exe, cwd, args);
        if (!string.IsNullOrWhiteSpace(o)) Log(o.Trim());
        if (rc != 0)
        {
            if (!string.IsNullOrWhiteSpace(e))
            {
                Log(e.Trim());
                Warn(Trunc(e.Trim(), 300));
            }
            if (!string.IsNullOrWhiteSpace(o))
                Log("stdout on failure: " + Trunc(o.Trim(), 500));
        }
        return rc;
    }

    static string GitOut(string dir, params string[] args)
        => ConsoleWait.WithWait("git " + (args.Length > 0 ? args[0] : "git"), () => Capture(Git, dir, args).Item2.Trim());

    /// <summary>FR #792: null when the probe hits the timeout (caller marks TimedOut).</summary>
    static string? GitOutTimed(string dir, int timeoutMs, params string[] args)
    {
        var (rc, o, _, timedOut) = ConsoleWait.WithWait(
            "git " + (args.Length > 0 ? args[0] : "git"),
            () => CaptureTimed(Git, dir, timeoutMs, args));
        if (timedOut) return null;
        _ = rc;
        return o.Trim();
    }

    static string Quote(string a) => a.Length > 0 && !a.Any(c => char.IsWhiteSpace(c) || c == '"') ? a : "\"" + a.Replace("\"", "\\\"") + "\"";
    static string Trunc(string s, int n) => s.Length <= n ? s : s[..(n - 1)] + "…";

    static void EnsureCommandLineSize(string executable, IEnumerable<string> args, string operation)
    {
        LauncherSupport.ValidateWindowsCommandLine(executable, args, operation);
    }

    /// <summary>Issue #569 / FR-004 / FR #674: MSI-style none / one / many / refuse chooser (no download).
    /// Many with Grok installed launches Grok without asking.</summary>
    static CliChooserResult ChooseAgentCli(IReadOnlyList<FoundCli> installed)
    {
        AgentCliKind? pick = null;
        bool? installNow = null;
        for (int i = 0; i < 8; i++)
        {
            var result = CliChooser.Decide(installed, Console.IsInputRedirected, pick, installNow);
            switch (result.Action)
            {
                case CliChooserAction.Launch:
                case CliChooserAction.Refuse:
                    return result;
                case CliChooserAction.OfferZeroMenu:
                    Info(result.Message);
                    string zero = Ask("Grok / Cursor / OpenCode / refuse: ");
                    if (ConsoleQuestions.IsBack(zero))
                        return new CliChooserResult(CliChooserAction.Refuse, null, null, "back", false, 4);
                    pick = CliChooser.ParsePick(zero);
                    break;
                case CliChooserAction.OfferWhich:
                    Info(result.Message);
                    string which = Ask("Which CLI to launch? ");
                    if (ConsoleQuestions.IsBack(which))
                        return new CliChooserResult(CliChooserAction.Refuse, null, null, "back", false, 4);
                    pick = CliChooser.ParsePick(which);
                    break;
                case CliChooserAction.AskInstallNow:
                    Info(result.Message);
                    string ans = Ask(CliChooser.InstallNowPrompt + " [y/N]: ");
                    if (ConsoleQuestions.IsBack(ans))
                    {
                        installNow = null;
                        pick = null;
                        break;
                    }
                    installNow = ans.StartsWith("y", StringComparison.OrdinalIgnoreCase);
                    break;
            }
        }
        return CliChooser.Decide(installed, true, AgentCliKind.Refuse, false);
    }

    static CliKind ToCliKind(AgentCliKind kind) => kind switch
    {
        AgentCliKind.Cursor => CliKind.Cursor,
        AgentCliKind.OpenCode => CliKind.OpenCode,
        _ => CliKind.Grok,
    };

    // Overload without header so method-group conversion matches AskLine / Func<string,string?>.
    static string Ask(string prompt) => AskCore(prompt, null);

    static string Ask(string prompt, IReadOnlyList<string> screenHeader) => AskCore(prompt, screenHeader);

    static string AskCore(string prompt, IReadOnlyList<string>? screenHeader)
    {
        // FR #687: clear between questions on interactive TTY (not redirected).
        if (!Console.IsInputRedirected && !Console.IsOutputRedirected)
        {
            try { Console.Clear(); }
            catch (Exception ex) when (ex is IOException or PlatformNotSupportedException or ArgumentOutOfRangeException) { }
        }
        // Header lines (e.g. title + version) must be printed AFTER clear so they share the login screen.
        if (screenHeader != null)
        {
            foreach (string line in screenHeader)
            {
                if (string.IsNullOrEmpty(line)) continue;
                Color(ConsoleColor.Cyan, line);
            }
            if (screenHeader.Count > 0) Console.WriteLine();
        }
        Console.WriteLine(prompt);
        new SystemConsolePickIO().DrawScreenFooter(ConsoleQuestions.EscBackNote);
        bool mask = prompt.Contains("password", StringComparison.OrdinalIgnoreCase);
        if (Console.IsInputRedirected)
            return (Console.ReadLine() ?? "").Trim();
        return ReadKeyedLine(mask);
    }

    /// <summary>Interactive line. Escape returns <see cref="ConsoleQuestions.EscSentinel"/> and is not logged.
    /// Password characters print as *.</summary>
    static string ReadKeyedLine(bool mask)
    {
        var sb = new StringBuilder();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Escape)
                return ConsoleQuestions.EscSentinel;
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return mask ? sb.ToString() : sb.ToString().Trim();
            }
            if (key.Key == ConsoleKey.Backspace)
            {
                if (sb.Length == 0) continue;
                sb.Length--;
                Console.Write("\b \b");
                continue;
            }
            if (char.IsControl(key.KeyChar)) continue;
            sb.Append(key.KeyChar);
            if (mask) Console.Write('*');
            else Console.Write(key.KeyChar);
        }
    }

    static void Pause()
    {
        if (NoPause || Console.IsInputRedirected) return;
        Console.Write("\nPress Enter to close...");
        Console.ReadLine();
    }

    static void Check(bool ok, string what)
    {
        if (!ok) Fails++;
        Color(ok ? ConsoleColor.Green : ConsoleColor.Red, $"  [{(ok ? "PASS" : "FAIL")}] {what}");
    }

    static void Summary() => Color(Fails == 0 ? ConsoleColor.Green : ConsoleColor.Red, $"\nRESULT: {(Fails == 0 ? "PASS" : $"{Fails} FAIL(S)")}  (log: {LogFile})");
    static void Header(string s) => Color(ConsoleColor.Cyan, "\n" + s);
    static readonly object ODataStatusGate = new();

    static void WriteODataStatus(string line, ref string shown)
    {
        lock (ODataStatusGate)
        {
            string text = "  " + line;
            int pad = Math.Max(0, shown.Length - text.Length);
            Console.Write("\r" + text + new string(' ', pad));
            shown = text;
        }
    }

    static void StopODataSpin(CancellationTokenSource stop, Task? spin)
    {
        try { stop.Cancel(); } catch { }
        try { spin?.Wait(500); } catch { }
        try { stop.Dispose(); } catch { }
    }

    static void Info(string s) { Console.WriteLine("  " + s.Replace("\n", "\n  ")); Log(s); }
    /// <summary>FR #794: additive phase timing line (console + launcher log).</summary>
    static void Phase(string name, long durationMs, string? path = null, string? root = null, string? extra = null)
        => Info(PhaseTiming.Format(name, durationMs, path, root, extra));
    static void Warn(string s) => Color(ConsoleColor.Yellow, "  WARN " + s);
    static void Err(string s) => Color(ConsoleColor.Red, "  ERROR " + s);

    static void Color(ConsoleColor c, string s)
    {
        var old = Console.ForegroundColor; Console.ForegroundColor = c; Console.WriteLine(s); Console.ForegroundColor = old; Log(s.Trim());
    }

    static void Log(string s)
    {
        if (LogFile == "") return;
        try { File.AppendAllText(LogFile, $"{DateTime.Now:HH:mm:ss} {s}{Environment.NewLine}"); } catch { }
    }

    static int RunDesktopInstall()
    {
        string exe = Environment.ProcessPath
            ?? Path.Combine(AppContext.BaseDirectory, "PriorityAgent.exe");
        // Prefer newest tools install when this process is a stale vendor copy (FR #1026).
        try
        {
            string? newest = InstallPathDiscovery.PickNewestExistingExe(InstallPathDiscovery.CollectInstallCandidates());
            if (!string.IsNullOrWhiteSpace(newest) && File.Exists(newest))
                exe = newest!;
        }
        catch { /* keep ProcessPath */ }
        var (desktop, startMenu, bobiverse) = DesktopShortcut.EnsureAll(exe);
        DesktopShortcut.TryRewriteCommonBobiverse(exe);
        Console.WriteLine("Desktop shortcut: " + desktop.LinkPath);
        Console.WriteLine("Start Menu shortcut: " + startMenu.LinkPath);
        Console.WriteLine("Bobiverse Start Menu: " + bobiverse.LinkPath);
        Console.WriteLine("Target: " + desktop.TargetExe);
        Console.WriteLine("Icon: " + desktop.IconLocation + " (embedded exe icon)");
        return 0;
    }

    static int RunDesktopUninstall()
    {
        var (deskRemoved, menuRemoved, bobRemoved) = DesktopShortcut.RemoveAll();
        if (deskRemoved)
            Console.WriteLine("Removed desktop shortcut: " + DesktopShortcut.LinkPath());
        else
            Console.WriteLine("No desktop shortcut to remove (" + DesktopShortcut.LinkPath() + ")");
        if (menuRemoved)
            Console.WriteLine("Removed Start Menu shortcut: " + DesktopShortcut.StartMenuLinkPath());
        else
            Console.WriteLine("No Start Menu shortcut to remove (" + DesktopShortcut.StartMenuLinkPath() + ")");
        if (bobRemoved)
            Console.WriteLine("Removed Bobiverse Start Menu: " + DesktopShortcut.BobiverseStartMenuLinkPath());
        else
            Console.WriteLine("No Bobiverse Start Menu to remove (" + DesktopShortcut.BobiverseStartMenuLinkPath() + ")");
        return 0;
    }

    static int RunPrintNewestInstall()
    {
        var candidates = InstallPathDiscovery.CollectInstallCandidates();
        string? pick = InstallPathDiscovery.PickNewestExistingExe(candidates);
        if (pick is null)
        {
            Err("no PriorityAgent.exe found (set " + InstallPathDiscovery.OverrideExeEnv + " or run launcher\\build.ps1 -Install)");
            return 2;
        }
        Console.WriteLine(pick);
        return 0;
    }

    static void Help() => Console.WriteLine(@"
PriorityAgent.exe [options]

  (no options)          interactive: pick customer/project, then MSI-style CLI chooser
  /airc                 PickList of airc hosts connected on IRC (records choice only; FR #635)
  --install             create/update Desktop + Start Menu 'Priority Agent' shortcuts (embedded exe icon; FR #668)
  --print-newest-install
                        print the newest PriorityAgent.exe path (FR #1026; for tray/vendor pin)
  --uninstall           remove those Desktop + Start Menu shortcuts (FR #668)
  --list                list customer repos (topic priority-customer); with --customer, also list its folders
                        (forces a live gh customer scan; FR #793)
  --refresh-customers   ignore the FR #793 customer-topic disk cache and re-list from gh
  --general             general Priority context (no customer); skips the gh customer scan (FR #793)
  --credential-handoff  prompt for login, store CredMan CE/Priority/Medatech, start agent (FR #928; no OData/gitcust)
  --customer <repo>     pick customer non-interactively (e.g. rees)
  --project <folder>    pick project / service-call folder (needs --customer)
  --model <id>          models-webhook model (PRI-01)
  --context <n>         models-webhook context (PRI-01)
  --effort <level>      models-webhook effort (PRI-01)
  --dry-run             do everything except change grok config / customer clones and start the agent;
                        prints the exact grok command line
  --force-pull          always git fetch + ff-only (ignore FR #791 clone-pull TTL skip)
  --smoke               real setup + one brief single-turn Grok launch that makes no changes
  --root <dir>          clone root for repos new to this machine (default: first existing X:\AI on C->D->E..Z,
                        else create \AI on the first ready drive in that order; env PRIORITY_AGENT_ROOT)
  --search-remote       also probe Network/UNC mapped X:\AI and X:\repos (FR #792; default: fixed local
                        disks only). Env PRIORITY_AGENT_SEARCH_REMOTE=1. Git probes use
                        PRIORITY_AGENT_GIT_PROBE_MS (default 10000) and short-circuit when the
                        preferred clone root already has a usable Clean|Dirty clone.
  --no-fuel-check       skip the Bob fuel report check
  --no-pause            don't wait for Enter before closing
  --passwords-dir <dir> where <repo>-connections.txt lives (<repo> = GitHub repo name, lowercase) (default C:\passwords, env PRIORITY_AGENT_PASSWORDS);
                        the launcher only checks the file exists, never reads it
  --check-hours <ignored-repo-dir> --session <full uuid>
                        webhook hours gate for that session (not a git hours ref)
  --hours-user <USERLOGIN>
                        Priority USERLOGIN for this launch only. When stdin is redirected,
                        a saved last-user row for the selected WCF instance is used if this
                        flag is omitted; otherwise exit 2 (Priority USERLOGIN unavailable).
                        Not read from the OS user. An existing session keeps identity.json.
  --hours-entry-id <h_...>
                        persisted receiver id (else hours-entry.json or PRIORITY_AGENT_HOURS_ENTRY_ID)
  --cli grok|cursor|opencode
                        which agent CLI to start (env PRIORITY_AGENT_CLI). When
                        omitted, issue #569 chooser: none/one/many/refuse; redirected
                        stdin never prompts or downloads. Grok keeps RunGrok + MCP.
                        Cursor uses %LOCALAPPDATA%\cursor-agent\agent.cmd (never
                        Cursor.exe GUI or .grok\bin\agent.exe). OpenCode uses a
                        standalone opencode.exe. Cursor/OpenCode never get Grok
                        MCP flags; --help is read first, else work-dir only.
                        Hours relaunch always uses the same chosen CLI.
  --mcp-local           opt into local stdio priority-catalog (node stdio.mjs or
                        PriorityAgent.exe --mcp-catalog). Default is the hosted MCP
                        at https://priority-mcp.ntsa.uk/mcp (FR #669). Env PRIORITY_AGENT_MCP_LOCAL=1
                        is the same opt-in. An existing hosted URL is never replaced
                        unless this flag/env is set.
  PRIORITY_AGENT_HOURS_JSON
                        fixture file for the list body; when set, no HTTP request is made
");
}
