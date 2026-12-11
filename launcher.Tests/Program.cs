using Bobiverse.AgentBase;
using PriorityAgent;
using PriorityShell.Writer;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

var checks = new List<(string Name, Action Run)>
{
    ("project wcf overrides customer; legacy airc warns", TestWcfConfigPrecedenceAndLegacy),
    ("saas allowlist loads and renders priority-wcf.mjs rules", TestSaasAllowlistAndRules),
    ("FR-045: rules example uses whoami and --request; empty USERLOGIN accepts saved; no 'No default login is used'", TestFr045RulesWhoamiAndSavedPrompt),
    ("session instances file has no secrets", TestSessionInstancesNoSecrets),
    ("airc source files and template are gone", TestAircFilesGone),
    ("README documents WCF client only", TestReadmeWcfOnly),
    ("FR-620: README documents Up/Down/Enter and wait glyphs", TestFr620ReadmeInteractiveUx),
    ("FR-636: selection routes relay to the chosen host channel", TestFr636RoutesToSelectedChannel),
    ("FR-636: new session has no selection and leaves default relay", TestFr636NewSessionUnselected),
    ("FR-636: missing host errors and does not fall back", TestFr636GoneDoesNotFallback),
    ("FR-636: re-select switches the target channel", TestFr636ReselectSwitches),
    ("agent-rules use WCF_SECTION not AIRC_SECTION", TestAgentRulesWcfPlaceholder),
    ("command line size guard still works", TestCommandLineSize),
    ("dirty clone plus stub uses the dirty clone", TestDirtyClonePreferredOverStub),
    ("dirty clone only is usable", TestDirtyCloneOnly),
    ("no real clone lists every rejected candidate", TestNoRealCloneFatalListsCandidates),
    ("AI root prefers existing C:\\AI over later drives", TestAiRootPrefersExistingC),
    ("AI root skips missing D: and creates on first ready drive", TestAiRootCreatesOnFirstReady),
    ("AI root search lists AI and repos across ready drives", TestAiRootBuildSearchRoots),
    ("FR-792: default search skips non-local drives", TestFr792SearchSkipsRemoteByDefault),
    ("FR-792: includeRemote keeps network-mapped roots", TestFr792SearchRemoteOptIn),
    ("FR-792: short-circuit preferred usable stops further probes", TestFr792ShortCircuitPreferredUsable),
    ("FR-792: preferred missing still probes later roots", TestFr792PreferredMissingContinues),
    ("FR-792: TimedOut described and not selectable", TestFr792TimedOutNotUsable),
    ("saved MEDATECH empty answer binds MEDATECH; prompt has [MEDATECH] not OS user", TestSavedLoginEmptyAnswer),
    ("FR-681: saved last-used login skips Ask; source is saved", TestFr681SavedSkipsAsk),
    ("Medatech username offers the last login and saves only when retyped", TestMedatechOffersSavedAndSavesOnRetype),
    ("FR-681: no saved login still asks interactively", TestFr681NoSavedStillAsks),
    ("--hours-user OTHER wins over saved MEDATECH", TestHoursUserWinsOverSaved),
    ("MRB-434: space login and access_token row are not suggested", TestInvalidSavedLoginIgnored),
    ("session metadata userLoginSource saved on empty Enter", TestSessionSourceSaved),
    ("--hours-user matching whoami records flag", TestSessionSourceFlagMatchesWhoami),
    ("MRB-439 hostile: typed login is client even when equals saved", TestSessionSourceTypedIsClient),
    ("MRB-439 hostile: identity has no token keys", TestSessionIdentityNoSecrets),
    ("MRB-444 hostile: hours-routing has on_behalf_of not user and no token keys", TestHoursRoutingNoSecrets),
    ("FR-387: --hours-user OTHERUSER vs whoami MEDATECH exits 2 and does not start grok", TestHoursUserDisagreesWithWhoami),
    ("MRB-438: matching --hours-user continues; missing whoami does not block", TestHoursUserMatchesOrAbsentWhoami),
    ("FR-004 redirected stdin plus saved login binds that login", TestRedirectedSavedLoginBinds),
    ("FR-004 redirected stdin and no saved login exits unavailable", TestRedirectedNoSavedUnavailable),
    ("FR-568 grok.exe under .grok\\bin is present", TestFr568GrokDetect),
    ("FR-568 agent.exe under .grok\\bin is not Cursor", TestFr568CursorRejectsGrokAgent),
    ("FR-568 fake installer is interactive user not LocalSystem", TestFr568InstallerInteractiveUser),
    ("FR-568 OpenCode URL from fixture html no live network", TestFr568OpenCodeParseFixture),
    ("MRB-575 OpenCode plan uses $env:USERPROFILE and creates .opencode\\bin", TestMrb575OpenCodePlanPath),
    ("FR-570: resolve exe path matches grok/cursor/opencode choice", TestFr570ResolveExeMatchesChoice),
    ("FR-570: Cursor/OpenCode argv omit Grok MCP flags", TestFr570CursorOpenCodeOmitGrokFlags),
    ("FR-570: unknown help starts with empty argv (work dir only)", TestFr570UnknownHelpWorkDirOnly),
    ("FR-570: hours relaunch uses chosen CLI argv shape not hardcoded grok", TestFr570HoursRelaunchChosenCli),
    ("FR #1169: Cursor gets Weights context via --model bracket overrides", TestFr1169CursorWeightsContext),
    ("FR-569: zero CLIs interactive offers Grok Cursor OpenCode refuse", TestFr569ZeroInteractiveOffersMenu),
    ("FR-569: refuse prints not-found and does not download", TestFr569RefuseNoDownload),
    ("FR-569: exactly one installed launches it", TestFr569ExactlyOneLaunches),
    ("FR-569/674: two or more with grok prefer grok; fuel not used", TestFr569ManyAskWhichNotFuel),
    ("FR-674: two or more without grok still ask which", TestFr674ManyWithoutGrokAskWhich),
    ("FR-569: missing pick asks Install it now before download", TestFr569MissingAsksInstall),
    ("FR-569: redirected stdin does not prompt or download", TestFr569RedirectedNoPromptNoDownload),
    ("FR-569: missing grok.exe is not the only error path", TestFr569CursorOnlyLaunches),
    ("MRB-577 hostile: Cursor probe is agent.cmd not Cursor.exe GUI", TestMrb577CursorAgentNotGui),
    ("MRB-577 hostile: .grok\\bin\\agent.exe is rejected as Cursor", TestMrb577RejectGrokAgentAsCursor),
    ("MRB-577 hostile: which-prompt forbids token fuel (exact)", TestMrb577WhichForbidsFuelExact),
    ("MRB-577 hostile: hours relaunch exe is the chosen CLI", TestMrb577HoursRelaunchChosenExe),
    ("FR-609: TTY Down Down Enter selects index 2", TestFr609PickListDownDownEnter),
    ("FR-609: redirected stdin 1 selects index 0", TestFr609PickListRedirectedOne),
    ("FR-609: redirected stdin 2 selects index 1", TestFr609PickListRedirectedTwo),
    ("FR-609: Esc cancels with null", TestFr609PickListEscCancels),
    ("FR-821: Esc Back; customer then project Esc keeps customer row", TestFr821EscapeBackToCustomerPicker),
    ("FR-821: Program wires Esc back from project to customer pick", TestFr821ProgramWiresEscBack),
    ("FR-687: TTY PickList clears screen before prompt", TestFr687PickListClearsOnTty),
    ("FR-687: redirected PickList does not clear", TestFr687PickListNoClearWhenRedirected),
    ("FR-687: Ask clears on TTY; README documents clear between questions", TestFr687AskAndReadme),
    ("FR-661: navigation redraws only the two changed rows with highlight", TestFr661PickListInPlace),
    ("FR-661: unsupported or redirected consoles use one numbered list", TestFr661PickListFallback),
    ("FR-661: unchanged selection does not redraw; long rows cannot wrap", TestFr661PickListNoOpAndWidth),
    ("FR-668: desktop shortcut create idempotent and remove", TestFr668DesktopShortcut),
    ("FR-668: README documents --install and Desktop shortcut", TestFr668ReadmeDesktopShortcut),
    ("install: Start Menu uses embedded exe icon; hours brief names login", TestStartMenuIconAndHoursBrief),
    ("login: banner shows title + version before Bind", TestLoginScreenBannerWired),
    ("FR-613: wait spinner preview has >=2 distinct glyphs", TestFr613WaitSpinnerGlyphs),
    ("FR-613: redirected / Quiet WithWait writes nothing", TestFr613WaitQuietNoWrites),
    ("FR-613: Program sets Quiet before --mcp-catalog serve", TestFr613McpCatalogSetsQuiet),
    ("FR-614: EnsureClone wraps clone, fetch and ff-only merge waits", TestFr614CloneWaitsWired),
    ("FR-614: EnsureClone preserves dirty, offline and dry-run guards", TestFr614CloneGuardsPreserved),
    ("FR-791: TTL skips fetch when stamp head==origin within window", TestFr791TtlSkipsWhenCurrent),
    ("FR-791: TTL does not skip when force-pull, stale, or head moved", TestFr791TtlDoesNotSkipWhenForcedOrStale),
    ("FR-791: EnsureClone wires TTL skip + --force-pull + stamp write", TestFr791EnsureCloneTtlWired),
    ("FR-794: PhaseTiming format includes duration_ms and optional path", TestFr794PhaseTimingFormat),
    ("FR-794: startup and EnsureClone emit phase timing lines", TestFr794PhaseTimingWired),
    ("FR-619: hours fetch TTY spinner settles done on success", TestFr619HoursFetchTtyDone),
    ("FR-619: hours fetch failure keeps detail and does not print done", TestFr619HoursFetchFailNoDone),
    ("FR-619: hours fetch source wraps the GET; relaunch SKIP stays", TestFr619HoursFetchWired),
    ("FR-618: weights MCP register wraps grok list/add in WithWait", TestFr618McpRegisterDoctorWired),
    ("FR-618: grok inspect skills check uses WithWait", TestFr618SkillsInspectWired),
    ("FR-669: hosted MCP URL is kept; local stdio only when opted in", TestFr669HostedMcpPreserved),
    ("PR-1140: EnsureGrokMcp registers only Weights-enabled MCP ids", TestPr1140EnsureGrokMcpWeightsOnly),
    ("FR-1022: mcp add soft-ok when list already shows wanted registration", TestFr1022McpAddSoftOkHelpers),
    ("FR-1022: grok argv uses rules.md path and --debug-file", TestFr1022RulesPathAndDebugFile),
    ("FR-1022: launcher wires CheckGrokMcpAdd, rulesFile, grok-debug.log", TestFr1022EnsureGrokMcpSource),
    ("PR-1140: session brief cites Weights MCP list", TestPr1140WeightMcpBrief),
    ("FR-1026: mcp add config-lock detection and retry gate", TestFr1026McpAddConfigLockRetry),
    ("FR-1026: install path discovery picks newest version", TestFr1026InstallPathDiscovery),
    ("FR-1026: EnsureGrokMcp uses config-lock retry helper", TestFr1026EnsureGrokMcpSource),
    ("launch: Access denied + config.toml soft-ok helpers", TestMcpAccessDeniedConfigSoftOk),
    ("launch: sanitize TERM + immediate grok failure retry gate", TestGrokLaunchRetryHelpers),
    ("FR-616: fuel report TTY spinner settles done on success", TestFr616FuelReportTtyDone),
    ("FR-616: fuel report failure keeps detail and does not print done", TestFr616FuelReportFailNoDone),
    ("FR-616: fuel report source wraps GET; --no-fuel-check and Continue stay", TestFr616FuelReportWired),
    ("FR-677: pcent.grok-build 81% is fuel (flamingo-shaped)", TestFr677GrokBuildPreferred),
    ("FR-677: weekly fallback when pcent has no grok-build", TestFr677WeeklyFallback),
    ("FR-677: legacy grok-chat still reads when no grok-build", TestFr677LegacyGrokChat),
    ("FR-677: missing machine / missing figures is unknown", TestFr677UnknownWhenMissing),
    ("FR-677: FuelCheck uses FuelMeter not grok-chat-only", TestFr677FuelCheckWired),
    ("MRB-633 hostile: WithWait on throw clears line and does not print done", TestMrb633WaitThrowNoDone),
    ("MRB-633 hostile: WithWait TTY emits glyphs then settle done", TestMrb633WaitTtyGlyphsAndSettle),
    ("FR-611: project PickList Down Enter selects first folder", TestFr611ProjectPickListFirstFolder),
    ("FR-611: project resolve customer-level / folder / New / cancel", TestFr611ProjectResolveRows),
    ("FR-812: new subfolder is Plan MCP not a worker seat", TestFr812PlanSeat),
    ("FR-812: kind is SC SO or WBS and title is in the gitcust body", TestFr812KindAndPayload),
    ("FR-812: POST /gitcust mock HTTP OK", TestFr812PostGitcustMock),
    ("FR-611: redirected project pick 2 selects first folder", TestFr611ProjectRedirectedFirstFolder),
    ("FR-610: customer PickList Down Enter selects first customer", TestFr610CustomerPickListFirstCustomer),
    ("FR-610: customer resolve General / customer / New / cancel", TestFr610CustomerResolveRows),
    ("FR-610: redirected customer pick 2 selects first customer", TestFr610CustomerRedirectedFirst),
    ("FR-675: interactive pick skips numbered customer dump (no duplicate list)", TestFr675NoDuplicateCustomerList),
    ("FR-615: ListCustomers wraps gh api with ConsoleWait.WithWait", TestFr615ListCustomersUsesWithWait),
    ("FR-615: ListCustomers failure path still Err + empty list", TestFr615ListCustomersFailurePathPin),
    ("FR-642: ListCustomers gh failure throws inside WithWait (no done settle)", TestFr642ListCustomersFailThrowsForSettle),
    ("FR-793: customer cache loads within TTL and rejects stale/wrong topic", TestFr793CustomerCacheTtl),
    ("FR-793: --general skips ListCustomers; --list/--refresh force live", TestFr793DeferAndRefreshWired),
    ("FR-810: /gitcust parse maps customers and SC/SO/WBS folders", TestFr810GitcustParse),
    ("FR-1164: gitcust repos[0] is clone FullName; Name stays display label", TestFr1164GitcustReposFullName),
    ("FR-810: Medatech login bind is before Pick customer", TestFr810LoginBeforeCustomerPick),
    ("FR-635: digest fixture maps several hosts including domain", TestFr635ParseSeveralHosts),
    ("FR-635: empty roster message without PickList", TestFr635EmptyRosterMessage),
    ("FR-635: unreachable roster errors with retry hint", TestFr635UnreachableRoster),
    ("FR-635: PickList Down Enter selects first host and saves", TestFr635PickListSelectsAndSaves),
    ("FR-635: redirected numeric pick; Esc cancels", TestFr635RedirectedAndEsc),
    ("FR-635: Program wires /airc to AircSlashCommand", TestFr635ProgramWiresSlash),
    ("FR-813: Plan MCP URL is plan-mcp.ntsa.uk", TestFr813PlanMcpPath),
    ("FR-813: CredMan Enter reuses stored password", TestFr813CredManEnterReuse),
    ("FR-813: CredMan typed username forces password prompt", TestFr813CredManTypedPassword),
    ("FR-813: OData writes only active connection rows", TestFr813ODataActiveRowsOnly),
    ("FR-813: connections file creates missing passwords dir", TestFr813ConnectionsCreateDir),
    ("FR-813: session append airc block", TestFr813SessionAircAppend),
    ("FR-813: dual POST customer then subfolder", TestFr813DualPostOrder),
    ("FR-813: gitcust log redaction hides secrets", TestFr813GitcustLogRedaction),
    ("FR-813: Program wires New customer to NewCustomerGitcustFlow", TestFr813ProgramWiresGitcust),
    ("FR-815: priority-customer-setup CAST IRON POST /gitcust", TestFr815CustomerSetupCastIronPost),
    ("FR-815: catalog skill matches .grok skill", TestFr815CustomerSetupCatalogSync),
    ("FR-814: session identity stores credmanUserLogin", TestFr814SessionStoresCredman),
    ("FR-814: hours POST on_behalf_of equals session CredMan user", TestFr814HoursPayloadUsesCredman),
    ("FR-814: mismatched payload on_behalf_of rejected", TestFr814HoursPayloadRejectsMismatch),
    ("FR-814: redirected bind uses PRIORITY_AGENT_TEST_CREDMAN_USERNAME", TestFr814RedirectedCredmanBind),
    ("FR-816: launcher README documents /gitcust client + parents", TestFr816ReadmeGitcustDocs),
    ("FR-816: UAT-LOG lists /gitcust consumption rows", TestFr816UatLogGitcust),
    ("FR-928: credential-handoff guards skip OData and block gitcust", TestFr928CredentialHandoffGuards),
    ("FR-928: Program wires --credential-handoff and OData gate", TestFr928ProgramWiresCredentialHandoff),
    ("FR-928: login path sources do not log fixture password literal", TestFr928NoFixturePasswordInLoginSources),
    ("FR-929: agent-rules OData via Get-MedatechWork only", TestFr929AgentRulesMedatechWorkPath),
    ("FR-930: customer repo tool records one create then no-op", TestFr930CustomerRepoToolStub),
    ("FR-930: new-customer flow creates the GitHub repo after gitcust", TestFr930LauncherCreatesCustomerRepo),
    ("FR-931: sales-order tool rejects non-SO id", TestFr931SalesOrderRequiresSoPrefix),
    ("FR-931: missing order is not exit zero", TestFr931MissingOrderNotSuccess),
    ("FR-931: read-sales-order tool wired in Program", TestFr931ProgramExposesReadSalesOrderTool),
    ("FR-953: OData HttpClient default timeout is 60s", TestFr953ODataDefaultTimeout),
    ("FR-953: IsTimeoutFailure detects HttpClient.Timeout cancel", TestFr953ODataTimeoutDetection),
    ("FR-953: Program offers Retry/Cancel after OData timeout", TestFr953ProgramODataRetryPick),
    ("FR-1016: systemprofile USERPROFILE falls back to HOMEDRIVE+HOMEPATH", TestFr1016SystemProfileFallback),
    ("FR-1016: systemprofile LOCALAPPDATA uses profile AppData\\Local", TestFr1016LocalAppDataNotSystemProfile),
    ("ShellFixtures: golden shell-writer texts match SHA256SUMS", TestShellFixturesSha256),
    ("ShellGrammar: DBI and BRING specs emit FF FE envelope text", TestShellGrammar),
    ("ShellWriterCli: priority-shell.exe writes golden and prints JSON", TestShellWriterCli),
    ("ShellWriterRefuse: bad specs exit non-zero and leave no --out file", TestShellWriterRefuse),
    ("PR-1136: BaseAgent parse fills settings and mcps", TestPr1136BaseAgentParse),
    ("PR-1136: weights MCP ids map to grok registration names", TestPr1136GrokRegistrationMap),
    ("PR-1136: launcher loads weights before MCP register", TestPr1136LauncherWeightsMcpWired),
    ("PR-1168: ContextTokens scales Weights 256/512 to token window", TestPr1168ContextTokensScale),
    ("PR-1168: RunChosenCliOnce Grok path sets GROK_CONFIG via ApplyGrokContext", TestPr1168ApplyGrokContextGrokPath),
    ("PR-1168: launch logs context-passed when Grok and context set", TestPr1168ContextPassedLog),
    ("Grok start logs pid and tees stderr into the session", TestGrokStartCapturesStderr),
};
int failures = 0;
foreach (var (name, run) in checks)
{
    try { run(); Console.WriteLine($"PASS {name}"); }
    catch (Exception ex) { failures++; Console.Error.WriteLine($"FAIL {name}: {ex.Message}"); }
}
return failures == 0 ? 0 : 1;

static void TestWcfConfigPrecedenceAndLegacy()
{
    string root = NewTemp();
    try
    {
        string customer = Path.Combine(root, "customer"), project = Path.Combine(customer, "project");
        Directory.CreateDirectory(project);
        File.WriteAllText(Path.Combine(customer, ".priority-agent.json"),
            """{"airc":true,"airc_console":"flamingo_console","wcf":[{"id":"cust","host":"cust.example.invalid","tenant":"tcust","company":"CCUST","user":"u@c","tokenFile":"C:\\\\passwords\\\\cust.json","allowLive":false}]}""");
        File.WriteAllText(Path.Combine(project, ".priority-agent.json"),
            """{"airc":false,"wcf":[{"id":"proj","host":"proj.example.invalid","tenant":"tproj","company":"CPROJ","user":"u@p","tokenFile":"C:\\\\passwords\\\\proj.json","allowLive":false}]}""");
        WcfConfig config = WcfSupport.LoadConfig(project, customer);
        Assert(config.Instances.Count == 1 && config.Instances[0].Id == "proj", "project wcf must replace customer");
        Assert(config.Instances[0].Host == "proj.example.invalid" && config.Instances[0].Tenant == "tproj", "project saas fields lost");
        Assert(config.LegacyAircWarnings.Count >= 1, "legacy airc fields must warn");
        Assert(config.LegacyAircWarnings.Any(w => w.Contains("ignored", StringComparison.OrdinalIgnoreCase)),
            "legacy warning must say ignored");

        WcfConfig customerOnly = WcfSupport.LoadConfig(null, customer);
        Assert(customerOnly.Instances.Count == 1 && customerOnly.Instances[0].Id == "cust", "customer wcf lost");
        Assert(customerOnly.LegacyAircWarnings.Count >= 1, "customer legacy airc must warn");
    }
    finally { DeleteTempDirectory(root); }
}

static void TestSaasAllowlistAndRules()
{
    string root = NewTemp();
    try
    {
        string dir = Path.Combine(root, "cust");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, ".priority-agent.json"), """
            {
              "wcf": [
                { "id": "saas", "host": "p.priority-connect.online", "tenant": "ten", "company": "CO", "user": "u@e", "tokenFile": "C:\\\\passwords\\\\t.json", "allowLive": false },
                { "id": "legacy", "serverUrl": "https://prioritydev.example.invalid/", "mode": "direct" },
                { "id": "bad", "host": "", "tenant": "x" }
              ]
            }
            """);
        WcfConfig config = WcfSupport.LoadConfig(null, dir);
        Assert(config.Instances.Count == 1 && config.Instances[0].Id == "saas", $"expected 1 saas instance, got {config.Instances.Count}");
        Assert(config.LegacyAircWarnings.Any(w => w.Contains("#6026", StringComparison.Ordinal) || w.Contains("ignored", StringComparison.OrdinalIgnoreCase)),
            "legacy serverUrl row must warn");

        string file = WcfSupport.WriteSessionInstancesFile(root, config.Instances);
        string rules = WcfSupport.RenderSessionRules("before{{WCF_SECTION}}after", config.Instances, file);
        Assert(rules.Contains("priority-wcf.mjs", StringComparison.Ordinal)
            && rules.Contains("priority-saas-wcf", StringComparison.Ordinal)
            && rules.Contains("bob.ntsa.uk/bob/v1/intake", StringComparison.Ordinal)
            && rules.Contains("Report-FomprepIntakeIssue", StringComparison.Ordinal)
            && rules.Contains("Invoke-FomprepHarvest", StringComparison.Ordinal)
            && rules.Contains("priority-mcp", StringComparison.Ordinal)
            && rules.Contains("SO/SC", StringComparison.Ordinal)
            && rules.Contains("gh issue create", StringComparison.Ordinal)
            && rules.Contains("Never", StringComparison.Ordinal)
            && rules.Contains("WINRUN", StringComparison.Ordinal)
            && rules.Contains("#6026", StringComparison.Ordinal)
            && !rules.Contains("DCCLISTEN", StringComparison.Ordinal)
            && !rules.Contains("{{WCF_SECTION}}", StringComparison.Ordinal)
            && !rules.Contains("{{AIRC_SECTION}}", StringComparison.Ordinal),
            "rules must name fom-prep client + harvest destinations and forbid old paths");
        Assert(rules.StartsWith("before", StringComparison.Ordinal) && rules.EndsWith("after", StringComparison.Ordinal),
            "template bookends lost");
        Assert(rules.Contains("whoami", StringComparison.Ordinal)
            && rules.Contains("--request", StringComparison.Ordinal),
            "FR-045: RenderSessionRules example must use whoami and --request");
        Assert(!rules.Contains("No default login is used", StringComparison.Ordinal),
            "FR-045: rules must not say No default login is used");
    }
    finally { DeleteTempDirectory(root); }
}

static void TestFr045RulesWhoamiAndSavedPrompt()
{
    string rules = WcfSupport.RenderSessionRules(
        "{{WCF_SECTION}}",
        new[] { new WcfInstance("dev", "p.priority-connect.online", "ten", "CO", "u@e", "C:\\tok\\t.json", 3, false, "") },
        null);
    Assert(rules.Contains("whoami", StringComparison.Ordinal), "rendered section must mention whoami");
    Assert(rules.Contains("--request", StringComparison.Ordinal), "rendered section must mention --request");
    Assert(
        rules.Contains("Priority USERLOGIN", StringComparison.Ordinal)
        && (rules.Contains("empty", StringComparison.OrdinalIgnoreCase) || rules.Contains("Enter", StringComparison.Ordinal))
        && rules.Contains("saved", StringComparison.OrdinalIgnoreCase),
        "section must state an empty Priority USERLOGIN answer accepts the saved login");
    Assert(!rules.Contains("No default login is used", StringComparison.Ordinal),
        "rendered section must not contain the sentence No default login is used");
}

static void TestSessionInstancesNoSecrets()
{
    string root = NewTemp();
    try
    {
        var instances = new[]
        {
            new WcfInstance("dev", "p.priority-connect.online", "ten", "CO", "u@e", "C:\\\\passwords\\\\t.json", 3, false, ""),
        };
        string path = WcfSupport.WriteSessionInstancesFile(root, instances);
        string text = File.ReadAllText(path);
        Assert(!Regex.IsMatch(text, @"\bpassword\b|credentialTarget|Bearer\s+[A-Za-z0-9_-]{20,}|access_token|\bsecret\b",
            RegexOptions.IgnoreCase), "session wcf file must not look like secrets");
        using var doc = JsonDocument.Parse(text);
        Assert(doc.RootElement.GetProperty("client").GetString()!.Contains("priority-wcf.mjs", StringComparison.Ordinal),
            "session file must name priority-wcf.mjs");
        Assert(doc.RootElement.GetProperty("instances")[0].GetProperty("host").GetString()
            == "p.priority-connect.online", "host missing from session file");
        Assert(doc.RootElement.GetProperty("instances")[0].GetProperty("tenant").GetString() == "ten",
            "tenant missing from session file");
        Assert(!doc.RootElement.GetProperty("instances")[0].TryGetProperty("serverUrl", out _),
            "session file must not use serverUrl schema");
    }
    finally { DeleteTempDirectory(root); }
}

static void TestAircFilesGone()
{
    string launcherDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "launcher"));
    if (!Directory.Exists(launcherDir))
        launcherDir = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "launcher"));
    Assert(Directory.Exists(launcherDir), $"launcher dir not found near tests ({launcherDir})");
    Assert(WcfSupport.AircSourceFilesGone(launcherDir),
        "AircSupport.cs / AircConsoleDiscovery.cs / airc-dcc.md must be removed from launcher/");
    Assert(!File.Exists(Path.Combine(launcherDir, "AircSupport.cs")), "AircSupport.cs still present");
    Assert(File.Exists(Path.Combine(launcherDir, "WcfSupport.cs")), "WcfSupport.cs missing");
}

static void TestReadmeWcfOnly()
{
    string readme = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "launcher-README.md"));
    Assert(readme.Contains("priority-wcf.mjs", StringComparison.Ordinal)
        && readme.Contains("priority-saas-wcf", StringComparison.Ordinal)
        && readme.Contains("tokenFile", StringComparison.Ordinal),
        "README must document fom-prep priority-wcf.mjs allowlist");
    Assert(!Regex.IsMatch(readme, "[\\x00-\\x08\\x0B\\x0C\\x0E-\\x1F]"),
        "README must not contain C0 control characters (BEL/BS/VT)");
    Assert(readme.Contains("host, tenant, company", StringComparison.Ordinal)
        && readme.Contains("bin/priority-wcf.mjs", StringComparison.Ordinal)
        && readme.Contains("v2/apps/priority-saas-wcf", StringComparison.Ordinal),
        "README SaaS field names / client path must be intact");
    Assert(!readme.Contains("\"mode\": \"direct\"", StringComparison.Ordinal)
        && !readme.Contains("\"mode\": \"relay\"", StringComparison.Ordinal),
        "README must not show bobiverse direct/relay as the client route");
    Assert(!readme.Contains("airc_consoles", StringComparison.Ordinal)
        && !readme.Contains("Does this session need airc", StringComparison.Ordinal)
        && !readme.Contains("bobiverse-airc-commands", StringComparison.Ordinal),
        "README must not document the old airc discovery / session skills path");
    Assert(readme.Contains("removed", StringComparison.OrdinalIgnoreCase)
        || readme.Contains("ignored", StringComparison.OrdinalIgnoreCase),
        "README should mention legacy airc ignore / removed flags");
}

static void TestFr620ReadmeInteractiveUx()
{
    string launcherDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "launcher"));
    string readmePath = Path.Combine(launcherDir, "README.md");
    if (!File.Exists(readmePath))
        readmePath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "launcher", "README.md"));
    Assert(File.Exists(readmePath), "launcher/README.md not found");
    string readme = File.ReadAllText(readmePath);
    Assert(readme.Contains("## Interactive console UX", StringComparison.Ordinal), "README needs an interactive UX section");
    Assert(readme.Contains("Up/Down/Enter", StringComparison.Ordinal), "README must name Up/Down/Enter");
    Assert(readme.Contains("`|` `/` `-` `\\`", StringComparison.Ordinal), "README must name the wait glyphs");
    Assert(readme.Contains("Non-interactive flags are unchanged", StringComparison.Ordinal)
        && readme.Contains("--customer", StringComparison.Ordinal)
        && readme.Contains("--no-fuel-check", StringComparison.Ordinal),
        "README must say non-interactive flags stay");
    Assert(readme.Contains("--mcp-catalog", StringComparison.Ordinal), "README must keep MCP stdout out of the spinner");
}

static void TestFr636RoutesToSelectedChannel()
{
    var session = new AircSession();
    session.Select("host-a");
    var irc = new FixtureAircTransport();
    irc.Connected.Add("host-a");
    string channel = session.Relay(irc, "prepare");
    Assert(channel == "#host-a" && irc.Sent.Count == 1 && irc.Sent[0].Operation == "prepare", "relay must use the selected host channel");
    Assert(irc.UnselectedCalls == 0, "selected relay must not use the default path");
    Assert(session.StatusSuffix.Contains("host-a", StringComparison.Ordinal), "status shows the selection");
}

static void TestFr636NewSessionUnselected()
{
    var session = new AircSession();
    Assert(session.SelectedHost is null && session.StatusSuffix.Length == 0, "new session has no selection");
    var irc = new FixtureAircTransport();
    irc.Connected.Add("host-a");
    string result = session.Relay(irc, "query");
    Assert(result == "default:query" && irc.Sent.Count == 0 && irc.UnselectedCalls == 1, "no selection keeps today's relay");
}

static void TestFr636GoneDoesNotFallback()
{
    var session = new AircSession();
    session.Select("host-a");
    var irc = new FixtureAircTransport();
    irc.Connected.Add("host-b");
    bool threw = false;
    try { session.Relay(irc, "prepare"); }
    catch (AircHostUnavailableException ex)
    {
        threw = true;
        Assert(ex.Message.Contains("host-a", StringComparison.Ordinal) && ex.Message.Contains("/airc", StringComparison.Ordinal),
            "error names the host and offers /airc");
    }
    Assert(threw && irc.Sent.Count == 0 && irc.UnselectedCalls == 0, "gone host must not fall back");
}

static void TestFr636ReselectSwitches()
{
    var session = new AircSession();
    var irc = new FixtureAircTransport();
    irc.Connected.Add("host-a");
    irc.Connected.Add("host-b");
    session.Select("host-a");
    session.Relay(irc, "one");
    session.Select("host-b");
    session.Relay(irc, "two");
    Assert(irc.Sent.Count == 2 && irc.Sent[0].Channel == "#host-a" && irc.Sent[1].Channel == "#host-b", "re-select switches channel");
}

static void TestAgentRulesWcfPlaceholder()
{
    string rules = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "agent-rules.md"));
    Assert(rules.Contains("{{WCF_SECTION}}", StringComparison.Ordinal), "agent-rules need {{WCF_SECTION}}");
    Assert(!rules.Contains("{{AIRC_SECTION}}", StringComparison.Ordinal), "agent-rules must drop {{AIRC_SECTION}}");
    Assert(Regex.IsMatch(rules, @"rules-version:\s*(\d+)")
        && int.Parse(Regex.Match(rules, @"rules-version:\s*(\d+)").Groups[1].Value) >= 7,
        "rules-version must bump with WCF section");
}

static void TestCommandLineSize()
{
    string root = NewTemp();
    try
    {
        string rules = WcfSupport.RenderSessionRules("{{WCF_SECTION}}",
            new[] { new WcfInstance("dev", "p.priority-connect.online", "ten", "CO", "u@e", "C:\\tok\\t.json", 3, false, "") },
            Path.Combine(root, "wcf-instances.json"));
        var args = LauncherSupport.BuildGrokArguments(root, Guid.NewGuid().ToString(), rules,
            "Priority session " + new string('x', 500), false);
        int length = LauncherSupport.WindowsCommandLineLength("C:\\Program Files\\Grok\\grok.exe", args);
        Assert(length < LauncherSupport.MaxWindowsCommandLineLength, "WCF rules blew the argv budget");
        try { LauncherSupport.ValidateWindowsCommandLine("grok.exe", new[] { new string('x', 32_001) }, "test launch"); Assert(false, "expected throw"); }
        catch (InvalidOperationException) { /* expected */ }
    }
    finally { DeleteTempDirectory(root); }
}

static void TestDirtyClonePreferredOverStub()
{
    var sightings = new[]
    {
        new CloneSighting(@"D:\ai\priority-mcp", CloneKind.Stub),
        new CloneSighting(@"C:\ai\priority-mcp", CloneKind.Dirty),
    };
    string? chosen = CloneResolve.SelectUsable(sightings, out string? reason);
    Assert(chosen == @"C:\ai\priority-mcp", "dirty real clone should win over an empty stub");
    Assert(reason != null && reason.Contains("dirty", StringComparison.OrdinalIgnoreCase), "reason should say dirty / skip pull");
}

static void TestDirtyCloneOnly()
{
    var sightings = new[] { new CloneSighting(@"C:\ai\priority-mcp", CloneKind.Dirty) };
    string? chosen = CloneResolve.SelectUsable(sightings, out string? reason);
    Assert(chosen == @"C:\ai\priority-mcp", "lone dirty clone must be usable");
    Assert(reason != null && reason.Contains("skip pull", StringComparison.OrdinalIgnoreCase), "dirty clone must skip pull");
}

static void TestNoRealCloneFatalListsCandidates()
{
    var sightings = new[]
    {
        new CloneSighting(@"D:\ai\priority-mcp", CloneKind.Stub),
        new CloneSighting(@"C:\ai\priority-mcp", CloneKind.Missing),
        new CloneSighting(@"D:\repos\priority-mcp", CloneKind.WrongOrigin),
    };
    Assert(CloneResolve.SelectUsable(sightings, out _) == null, "no usable clone should be selected");
    string fatal = CloneResolve.FatalUnavailable("SimonBarnett/priority-mcp", sightings);
    Assert(fatal.Contains("empty stub", StringComparison.OrdinalIgnoreCase)
        && fatal.Contains("missing", StringComparison.OrdinalIgnoreCase)
        && fatal.Contains("origin is not this repo", StringComparison.OrdinalIgnoreCase)
        && fatal.Contains("D:\\ai\\priority-mcp", StringComparison.Ordinal)
        && fatal.Contains("C:\\ai\\priority-mcp", StringComparison.Ordinal),
        "FATAL must name every candidate and why it was rejected");
}

static void TestAiRootPrefersExistingC()
{
    var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { @"C:\AI" };
    string created = "";
    string root = AiRoot.Resolve(
        driveReady: c => c is 'C' or 'E',
        exists: p => existing.Contains(p),
        create: p => created = p);
    Assert(string.Equals(root, Path.GetFullPath(@"C:\AI"), StringComparison.OrdinalIgnoreCase),
        "should prefer existing C:\\AI when C and E are ready and D is missing");
    Assert(created == "", "must not create when an AI root already exists");
}

static void TestAiRootCreatesOnFirstReady()
{
    string created = "";
    string root = AiRoot.Resolve(
        driveReady: c => c is 'C' or 'E',
        exists: _ => false,
        create: p => created = p);
    Assert(string.Equals(created, @"C:\AI", StringComparison.OrdinalIgnoreCase),
        "with no existing AI folder, create on first ready drive (C) even when E also exists");
    Assert(string.Equals(root, Path.GetFullPath(@"C:\AI"), StringComparison.OrdinalIgnoreCase),
        "resolved root should be C:\\AI");
}

static void TestAiRootBuildSearchRoots()
{
    string[] roots = AiRoot.BuildSearchRoots(
        @"C:\AI",
        driveReady: c => c is 'C' or 'E',
        exists: p => p.Equals(@"C:\AI", StringComparison.OrdinalIgnoreCase)
            || p.Equals(@"E:\AI", StringComparison.OrdinalIgnoreCase)
            || p.Equals(@"E:\repos", StringComparison.OrdinalIgnoreCase),
        includeRemote: true);
    Assert(roots.Length >= 3, "expected preferred + E:\\AI + E:\\repos");
    Assert(string.Equals(roots[0], Path.GetFullPath(@"C:\AI"), StringComparison.OrdinalIgnoreCase),
        "preferred clone root must be first");
    Assert(roots.Any(r => r.Equals(Path.GetFullPath(@"E:\AI"), StringComparison.OrdinalIgnoreCase)),
        "must include other ready AI roots");
    Assert(roots.Any(r => r.Equals(Path.GetFullPath(@"E:\repos"), StringComparison.OrdinalIgnoreCase)),
        "must include existing repos roots");
    Assert(!roots.Any(r => r.StartsWith(@"D:\", StringComparison.OrdinalIgnoreCase)),
        "must not invent paths on drives that are not ready");
}

static void TestFr792SearchSkipsRemoteByDefault()
{
    string[] roots = AiRoot.BuildSearchRoots(
        @"C:\AI",
        driveReady: c => c is 'C' or 'Z',
        exists: p => p.Equals(@"C:\AI", StringComparison.OrdinalIgnoreCase)
            || p.Equals(@"Z:\AI", StringComparison.OrdinalIgnoreCase),
        includeRemote: false,
        driveSearchable: c => c == 'C');
    Assert(roots.Any(r => r.Equals(Path.GetFullPath(@"C:\AI"), StringComparison.OrdinalIgnoreCase)),
        "preferred / local C:\\AI must remain");
    Assert(!roots.Any(r => r.StartsWith(@"Z:\", StringComparison.OrdinalIgnoreCase)),
        "network-mapped Z:\\AI must be skipped without --search-remote");
}

static void TestFr792SearchRemoteOptIn()
{
    string[] roots = AiRoot.BuildSearchRoots(
        @"C:\AI",
        driveReady: c => c is 'C' or 'Z',
        exists: p => p.Equals(@"C:\AI", StringComparison.OrdinalIgnoreCase)
            || p.Equals(@"Z:\AI", StringComparison.OrdinalIgnoreCase),
        includeRemote: true);
    Assert(roots.Any(r => r.Equals(Path.GetFullPath(@"Z:\AI"), StringComparison.OrdinalIgnoreCase)),
        "--search-remote / includeRemote must keep Z:\\AI");
}

static void TestFr792ShortCircuitPreferredUsable()
{
    int probes = 0;
    var roots = new[] { @"C:\AI", @"Z:\AI", @"M:\AI" };
    var sightings = CloneResolve.CollectSightings(
        roots,
        @"C:\AI",
        "priority-mcp",
        d =>
        {
            probes++;
            if (d.StartsWith(@"C:\", StringComparison.OrdinalIgnoreCase))
                return new CloneSighting(Path.GetFullPath(d), CloneKind.Dirty);
            return new CloneSighting(Path.GetFullPath(d), CloneKind.Clean);
        },
        shortCircuitPreferredUsable: true);
    Assert(probes == 1, $"preferred usable must stop after one probe, got {probes}");
    Assert(sightings.Count == 1 && sightings[0].Kind == CloneKind.Dirty, "only preferred sighting");
    Assert(CloneResolve.SelectUsable(sightings, out _) != null, "preferred dirty must be usable");
}

static void TestFr792PreferredMissingContinues()
{
    int probes = 0;
    var roots = new[] { @"C:\AI", @"D:\AI" };
    var sightings = CloneResolve.CollectSightings(
        roots,
        @"C:\AI",
        "priority-mcp",
        d =>
        {
            probes++;
            if (d.StartsWith(@"C:\", StringComparison.OrdinalIgnoreCase))
                return new CloneSighting(Path.GetFullPath(d), CloneKind.Missing);
            return new CloneSighting(Path.GetFullPath(d), CloneKind.Clean);
        },
        shortCircuitPreferredUsable: true);
    Assert(probes == 2, $"preferred missing must continue; probes={probes}");
    Assert(sightings.Count == 2, "both roots probed");
    string? chosen = CloneResolve.SelectUsable(sightings, out _);
    Assert(chosen != null && chosen.StartsWith(@"D:\", StringComparison.OrdinalIgnoreCase),
        "later clean clone must still win");
}

static void TestFr792TimedOutNotUsable()
{
    var sightings = new[]
    {
        new CloneSighting(@"Z:\AI\priority-mcp", CloneKind.TimedOut),
        new CloneSighting(@"C:\AI\priority-mcp", CloneKind.Clean),
    };
    Assert(CloneResolve.Describe(sightings[0]).Contains("timed out", StringComparison.OrdinalIgnoreCase),
        "TimedOut must be described");
    Assert(!CloneResolve.IsUsable(CloneKind.TimedOut), "TimedOut must not be usable");
    string? chosen = CloneResolve.SelectUsable(sightings, out _);
    Assert(chosen == @"C:\AI\priority-mcp", "Clean after TimedOut must still be selected");
}

static void TestSavedLoginEmptyAnswer()
{
    string root = NewTemp();
    string? previous = Environment.GetEnvironmentVariable(LastUserFile.EnvPath);
    try
    {
        string path = Path.Combine(root, "last-user.json");
        File.WriteAllText(path,
            """{"saas1":{"userLogin":"MEDATECH","company":"CO","identifiedAt":"2026-11-12T00:00:00Z","source":"whoami"}}""");
        Environment.SetEnvironmentVariable(LastUserFile.EnvPath, path);
        string? saved = LastUserFile.ReadUserLogin("saas1");
        Assert(saved == "MEDATECH", "saved login must be MEDATECH");
        string prompt = LastUserFile.FormatPrompt(saved);
        Assert(prompt.Contains("[MEDATECH]", StringComparison.Ordinal), prompt);
        string os = Environment.UserName ?? "";
        if (!os.Equals("MEDATECH", StringComparison.OrdinalIgnoreCase))
            Assert(!prompt.Contains(os, StringComparison.OrdinalIgnoreCase), "prompt must not contain OS user " + os);
        string? requested = LastUserFile.ChooseRequestedUser(null, "", saved);
        var bound = BobHours.BindSessionOwner(null, requested);
        Assert(bound.Ok && bound.UserLogin == "MEDATECH", bound.Detail + "/" + bound.UserLogin);
    }
    finally
    {
        Environment.SetEnvironmentVariable(LastUserFile.EnvPath, previous);
        DeleteTempDirectory(root);
    }
}

static void TestFr681SavedSkipsAsk()
{
    string root = NewTemp();
    string? previous = Environment.GetEnvironmentVariable(LastUserFile.EnvPath);
    try
    {
        string path = Path.Combine(root, "last-user.json");
        File.WriteAllText(path,
            """{"saas1":{"userLogin":"MEDATECH","company":"CO","identifiedAt":"2026-11-12T00:00:00Z","source":"whoami"}}""");
        Environment.SetEnvironmentVariable(LastUserFile.EnvPath, path);
        string? saved = LastUserFile.ReadUserLogin("saas1");
        Assert(saved == "MEDATECH", "saved login");
        Assert(!LastUserFile.ShouldAskForUserLogin(null, saved, inputRedirected: false),
            "must not ask when last-used exists");
        Assert(!LastUserFile.ShouldAskForUserLogin("OTHER", saved, inputRedirected: false),
            "must not ask when --hours-user set");
        Assert(!LastUserFile.ShouldAskForUserLogin(null, saved, inputRedirected: true),
            "must not ask when redirected");
        // Interactive with saved: ResolveLaunchUser binds without needing a typed answer.
        string? requested = LastUserFile.ResolveLaunchUser(null, inputRedirected: false, saved, typedAnswer: null);
        Assert(requested == "MEDATECH", "bind last-used without Ask, got " + requested);
        Assert(SessionLoginMeta.ClassifySource(null, null, saved) == SessionLoginMeta.SourceSaved,
            "source must be saved when Ask was skipped");
        Assert(MedatechErpLogin.ShouldAsk(null, saved, hasStoredPassword: true, inputRedirected: false),
            "Medatech bind offers the saved username on the next login");
        Assert(MedatechCredManSession.FormatUsernamePrompt(saved) == "Medatech username [MEDATECH]: ",
            "default username is the last one");
        string src = ReadLauncherProgram();
        Assert(src.Contains("MedatechErpLogin.Bind", StringComparison.Ordinal),
            "Program must bind Medatech ERP session user");
        Assert(src.Contains("FR #814", StringComparison.Ordinal) || src.Contains("credmanUserLogin", StringComparison.Ordinal),
            "Program must wire session CredMan user for hours");
    }
    finally
    {
        Environment.SetEnvironmentVariable(LastUserFile.EnvPath, previous);
        DeleteTempDirectory(root);
    }
}

static void TestMedatechOffersSavedAndSavesOnRetype()
{
    string root = NewTemp();
    string? previous = Environment.GetEnvironmentVariable(LastUserFile.EnvPath);
    string? sinkPrev = Environment.GetEnvironmentVariable("PRIORITY_AGENT_TEST_CREDMAN_SINK");
    string? passPrev = Environment.GetEnvironmentVariable("PRIORITY_AGENT_TEST_MEDATECH_PASSWORD");
    string? userPrev = Environment.GetEnvironmentVariable(CredManStore.TestUsernameEnv);
    try
    {
        string path = Path.Combine(root, "last-user.json");
        string sink = Path.Combine(root, "credman-wrote.txt");
        File.WriteAllText(path,
            """{"medatech":{"userLogin":"MEDATECH","company":"","identifiedAt":"2026-11-12T00:00:00Z","source":"medatech"}}""");
        Environment.SetEnvironmentVariable(LastUserFile.EnvPath, path);
        Environment.SetEnvironmentVariable("PRIORITY_AGENT_TEST_CREDMAN_SINK", sink);
        Environment.SetEnvironmentVariable("PRIORITY_AGENT_TEST_MEDATECH_PASSWORD", "stored");
        Environment.SetEnvironmentVariable(CredManStore.TestUsernameEnv, "MEDATECH");
        var kept = MedatechErpLogin.Bind(null, false, prompt =>
        {
            Assert(prompt.StartsWith("Medatech username [MEDATECH]", StringComparison.Ordinal), prompt);
            return "";
        });
        Assert(kept.Ok && kept.UserLogin == "MEDATECH", kept.Detail);
        Assert(!File.Exists(sink), "Enter on the offered username must not save credentials again");

        var changed = MedatechErpLogin.Bind(null, false, prompt =>
            prompt.Contains("password", StringComparison.OrdinalIgnoreCase) ? "secret" : "OTHERUSER");
        Assert(changed.Ok && changed.UserLogin == "OTHERUSER", changed.Detail + "/" + changed.UserLogin);
        Assert(File.ReadAllText(sink) == "OTHERUSER", "retyped username is saved");
        Assert(LastUserFile.ReadUserLogin("medatech") == "OTHERUSER", "last username updated only after retype");
    }
    finally
    {
        Environment.SetEnvironmentVariable(LastUserFile.EnvPath, previous);
        Environment.SetEnvironmentVariable("PRIORITY_AGENT_TEST_CREDMAN_SINK", sinkPrev);
        Environment.SetEnvironmentVariable("PRIORITY_AGENT_TEST_MEDATECH_PASSWORD", passPrev);
        Environment.SetEnvironmentVariable(CredManStore.TestUsernameEnv, userPrev);
        DeleteTempDirectory(root);
    }
}

static void TestFr681NoSavedStillAsks()
{
    Assert(LastUserFile.ShouldAskForUserLogin(null, null, inputRedirected: false),
        "no saved login must still ask interactively");
    Assert(LastUserFile.ShouldAskForUserLogin(null, "   ", inputRedirected: false),
        "blank saved must still ask");
    Assert(LastUserFile.ShouldAskForUserLogin(null, "bad login!", inputRedirected: false),
        "invalid saved must still ask");
    string prompt = LastUserFile.FormatPrompt(null);
    Assert(prompt == "Priority USERLOGIN for this session: ", "bare prompt, got: " + prompt);
}

static void TestHoursUserWinsOverSaved()
{
    string? requested = LastUserFile.ChooseRequestedUser("OTHER", "", "MEDATECH");
    Assert(requested == "OTHER", "flag must win, got " + requested);
    var bound = BobHours.BindSessionOwner(null, requested);
    Assert(bound.Ok && bound.UserLogin == "OTHER", bound.Detail);
}

static void TestInvalidSavedLoginIgnored()
{
    string root = NewTemp();
    string? previous = Environment.GetEnvironmentVariable(LastUserFile.EnvPath);
    try
    {
        string path = Path.Combine(root, "last-user.json");
        File.WriteAllText(path,
            """{"saas1":{"userLogin":"bad login","access_token":"nope"},"saas2":{"userLogin":"OKUSER"}}""");
        Environment.SetEnvironmentVariable(LastUserFile.EnvPath, path);
        Assert(LastUserFile.ReadUserLogin("saas1") == null, "space login must not be suggested");
        string prompt = LastUserFile.FormatPrompt(LastUserFile.ReadUserLogin("saas1"));
        Assert(!prompt.Contains("[", StringComparison.Ordinal), prompt);
        Assert(LastUserFile.ReadUserLogin("saas2") == "OKUSER", "valid sibling key must still read");
        Assert(LastUserFile.ChooseRequestedUser(null, "", LastUserFile.ReadUserLogin("saas1")) == null,
            "empty Enter must not bind a refused login");
    }
    finally
    {
        Environment.SetEnvironmentVariable(LastUserFile.EnvPath, previous);
        DeleteTempDirectory(root);
    }
}

static void TestSessionSourceSaved()
{
    string root = NewTemp();
    try
    {
        Assert(SessionLoginMeta.ClassifySource(null, "", "MEDATECH") == SessionLoginMeta.SourceSaved,
            "empty Enter must classify saved");
        SessionLoginMeta.WriteIdentity(root, "MEDATECH", SessionLoginMeta.SourceSaved);
        using var id = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "identity.json")));
        Assert(id.RootElement.GetProperty("priorityUserLogin").GetString() == "MEDATECH", "login");
        Assert(id.RootElement.GetProperty("userLoginSource").GetString() == "saved", "source");
        var routing = new BobHours.CustomerHoursConfig(true, "", "cust", "SC1", "", "", "ok");
        SessionLoginMeta.WriteHoursRoutingLogin(root, "MEDATECH", routing);
        using var hours = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "hours-routing.json")));
        Assert(hours.RootElement.GetProperty("on_behalf_of").GetString() == "MEDATECH", "hours login");
        Assert(!hours.RootElement.TryGetProperty("user", out _), "must not rename webhook user field");
    }
    finally { DeleteTempDirectory(root); }
}

static void TestSessionSourceFlagMatchesWhoami()
{
    Assert(SessionLoginMeta.ClassifySource("MEDATECH", "", "MEDATECH") == SessionLoginMeta.SourceFlag,
        "matching --hours-user must still be flag");
}

static void TestSessionSourceTypedIsClient()
{
    Assert(SessionLoginMeta.ClassifySource(null, "MEDATECH", "MEDATECH") == SessionLoginMeta.SourceClient,
        "typed answer must be client even when it matches saved");
    Assert(SessionLoginMeta.ClassifySource(null, "OTHER", "MEDATECH") == SessionLoginMeta.SourceClient,
        "typed OTHER must be client");
}

static void TestSessionIdentityNoSecrets()
{
    string root = NewTemp();
    try
    {
        SessionLoginMeta.WriteIdentity(root, "MEDATECH", SessionLoginMeta.SourceFlag);
        string text = File.ReadAllText(Path.Combine(root, "identity.json"));
        Assert(!text.Contains("access_token", StringComparison.Ordinal)
            && !text.Contains("refresh_token", StringComparison.Ordinal)
            && !text.Contains("password", StringComparison.OrdinalIgnoreCase),
            "identity must not look like secrets: " + text);
        Assert(text.Contains("\"userLoginSource\":\"flag\"", StringComparison.Ordinal)
            || text.Contains("\"userLoginSource\": \"flag\"", StringComparison.Ordinal),
            "source flag missing: " + text);
    }
    finally { DeleteTempDirectory(root); }
}

static void TestHoursRoutingNoSecrets()
{
    string root = NewTemp();
    try
    {
        var routing = new BobHours.CustomerHoursConfig(true, "", "cust", "SC1", "", "", "ok");
        SessionLoginMeta.WriteHoursRoutingLogin(root, "MEDATECH", routing);
        string text = File.ReadAllText(Path.Combine(root, "hours-routing.json"));
        Assert(text.Contains("on_behalf_of", StringComparison.Ordinal), text);
        Assert(!text.Contains("\"user\"", StringComparison.Ordinal), "must not rename webhook user field: " + text);
        Assert(!text.Contains("access_token", StringComparison.Ordinal)
            && !text.Contains("password", StringComparison.OrdinalIgnoreCase),
            "hours-routing must not look like secrets: " + text);
    }
    finally { DeleteTempDirectory(root); }
}

static void TestHoursUserDisagreesWithWhoami()
{
    string root = NewTemp();
    string? previous = Environment.GetEnvironmentVariable(LastUserFile.EnvPath);
    try
    {
        string path = Path.Combine(root, "last-user.json");
        string original = """{"saas1":{"userLogin":"MEDATECH","company":"CO","identifiedAt":"2026-11-12T00:00:00Z","source":"whoami"}}""";
        File.WriteAllText(path, original);
        Environment.SetEnvironmentVariable(LastUserFile.EnvPath, path);
        string? whoami = LastUserFile.ReadUserLogin("saas1");
        Assert(whoami == "MEDATECH", "whoami fixture must be MEDATECH");
        LastUserFile.GrokStartCount = 0;
        var check = LastUserFile.CheckFlagAgainstWhoami("OTHERUSER", whoami);
        Assert(!check.Ok && check.ExitCode == 2, check.Detail);
        Assert(check.Detail.Contains("OTHERUSER", StringComparison.Ordinal)
            && check.Detail.Contains("MEDATECH", StringComparison.Ordinal), check.Detail);
        if (check.Ok)
            LastUserFile.NoteGrokStart();
        Assert(LastUserFile.GrokStartCount == 0, "grok start count must stay 0");
        Assert(File.ReadAllText(path) == original, "last-user.json must still contain MEDATECH");
        Assert(File.ReadAllText(path).Contains("MEDATECH", StringComparison.Ordinal), "MEDATECH must remain");
        Assert(!File.ReadAllText(path).Contains("OTHERUSER", StringComparison.Ordinal), "flag must not be written");
    }
    finally
    {
        Environment.SetEnvironmentVariable(LastUserFile.EnvPath, previous);
        DeleteTempDirectory(root);
    }
}

static void TestHoursUserMatchesOrAbsentWhoami()
{
    var match = LastUserFile.CheckFlagAgainstWhoami("MEDATECH", "MEDATECH");
    Assert(match.Ok && match.ExitCode == 0, match.Detail);
    var absent = LastUserFile.CheckFlagAgainstWhoami("OTHERUSER", null);
    Assert(absent.Ok && absent.ExitCode == 0, "no whoami pair must not exit 2: " + absent.Detail);
    var noFlag = LastUserFile.CheckFlagAgainstWhoami(null, "MEDATECH");
    Assert(noFlag.Ok, noFlag.Detail);
}

static void TestRedirectedSavedLoginBinds()
{
    string root = NewTemp();
    string? previous = Environment.GetEnvironmentVariable(LastUserFile.EnvPath);
    try
    {
        string path = Path.Combine(root, "last-user.json");
        File.WriteAllText(path,
            """{"saas1":{"userLogin":"MEDATECH","company":"CO","identifiedAt":"2026-11-12T00:00:00Z","source":"whoami"}}""");
        Environment.SetEnvironmentVariable(LastUserFile.EnvPath, path);
        string? saved = LastUserFile.ReadUserLogin("saas1");
        Assert(saved == "MEDATECH", "saved login must be MEDATECH");
        // Redirected stdin: never Ask/ReadLine; bind saved via ResolveLaunchUser.
        string? requested = LastUserFile.ResolveLaunchUser(null, inputRedirected: true, saved, typedAnswer: null);
        Assert(requested == "MEDATECH", "redirected+saved must exit prompt step with MEDATECH, got " + requested);
        var bound = BobHours.BindSessionOwner(null, requested);
        Assert(bound.Ok && bound.UserLogin == "MEDATECH", bound.Detail + "/" + bound.UserLogin);
        string? flagWins = LastUserFile.ResolveLaunchUser("OTHER", inputRedirected: true, saved, null);
        Assert(flagWins == "OTHER", "--hours-user must still win when redirected");
    }
    finally
    {
        Environment.SetEnvironmentVariable(LastUserFile.EnvPath, previous);
        DeleteTempDirectory(root);
    }
}

static void TestRedirectedNoSavedUnavailable()
{
    string? requested = LastUserFile.ResolveLaunchUser(null, inputRedirected: true, savedLogin: null, typedAnswer: null);
    Assert(requested == null, "redirected with no saved and no --hours-user must not invent a login");
    var bound = BobHours.BindSessionOwner(null, requested);
    Assert(!bound.Ok, "must fail BindSessionOwner");
    Assert(bound.Detail.Contains("Priority USERLOGIN unavailable", StringComparison.Ordinal),
        "exit-2 detail must say Priority USERLOGIN unavailable, got " + bound.Detail);
    // Simulated launcher exit code when bind fails (Program returns 2).
    int exitCode = (!bound.Ok || string.IsNullOrEmpty(bound.UserLogin)) ? 2 : 0;
    Assert(exitCode == 2, "launcher must exit 2");
}

static void TestFr568GrokDetect()
{
    string root = NewTemp();
    try
    {
        string bin = Path.Combine(root, ".grok", "bin");
        Directory.CreateDirectory(bin);
        File.WriteAllText(Path.Combine(bin, "grok.exe"), "MZ");
        var r = CliDetect.DetectGrok(root);
        Assert(r.Present && r.Path != null && r.Path.EndsWith("grok.exe", StringComparison.OrdinalIgnoreCase), "grok.exe must count");
    }
    finally { DeleteTempDirectory(root); }
}

static void TestFr570ResolveExeMatchesChoice()
{
    string root = NewTemp();
    try
    {
        string home = Path.Combine(root, "home");
        string local = Path.Combine(root, "local");
        Directory.CreateDirectory(Path.Combine(home, ".grok", "bin"));
        Directory.CreateDirectory(Path.Combine(local, "cursor-agent"));
        Directory.CreateDirectory(Path.Combine(local, "opencode"));
        string grokExe = Path.Combine(home, ".grok", "bin", "grok.exe");
        string cursorCmd = Path.Combine(local, "cursor-agent", "agent.cmd");
        string openExe = Path.Combine(local, "opencode", "opencode.exe");
        string grokAgentTrap = Path.Combine(home, ".grok", "bin", "agent.exe");
        File.WriteAllText(grokExe, "fake");
        File.WriteAllText(cursorCmd, "@echo off");
        File.WriteAllText(openExe, "fake");
        File.WriteAllText(grokAgentTrap, "trap");

        Assert(CliLaunch.TryParseKind("grok", out CliKind gk) && gk == CliKind.Grok, "parse grok");
        Assert(CliLaunch.TryParseKind("cursor", out CliKind ck) && ck == CliKind.Cursor, "parse cursor");
        Assert(CliLaunch.TryParseKind("opencode", out CliKind ok) && ok == CliKind.OpenCode, "parse opencode");
        Assert(!CliLaunch.TryParseKind("claude", out _), "unknown kind must fail");

        string? resolvedGrok = CliLaunch.ResolveExecutable(CliKind.Grok, home, new[] { grokExe });
        Assert(resolvedGrok != null && resolvedGrok.Equals(Path.GetFullPath(grokExe), StringComparison.OrdinalIgnoreCase),
            "grok choice must resolve to grok.exe override");
        string? resolvedCursor = CliLaunch.ResolveExecutable(CliKind.Cursor, home, new[] { cursorCmd });
        Assert(resolvedCursor != null && resolvedCursor.Equals(Path.GetFullPath(cursorCmd), StringComparison.OrdinalIgnoreCase),
            "cursor choice must resolve to cursor-agent\\agent.cmd, got " + resolvedCursor);
        Assert(!resolvedCursor!.Contains(".grok", StringComparison.OrdinalIgnoreCase),
            "cursor must never pick %USERPROFILE%\\.grok\\bin\\agent.exe");
        string? resolvedOpen = CliLaunch.ResolveExecutable(CliKind.OpenCode, home, new[] { openExe });
        Assert(resolvedOpen != null && resolvedOpen.Equals(Path.GetFullPath(openExe), StringComparison.OrdinalIgnoreCase),
            "opencode choice must resolve to opencode.exe");
    }
    finally { DeleteTempDirectory(root); }
}

static void TestFr568CursorRejectsGrokAgent()
{
    string root = NewTemp();
    try
    {
        string bin = Path.Combine(root, ".grok", "bin");
        Directory.CreateDirectory(bin);
        File.WriteAllText(Path.Combine(bin, "agent.exe"), "MZ");
        var r = CliDetect.DetectCursor(root, Path.Combine(root, "AppData", "Local"));
        Assert(!r.Present, "Cursor must be missing when only Grok agent.exe exists");
        Assert(r.Reason.Contains("reject", StringComparison.OrdinalIgnoreCase), r.Reason);
    }
    finally { DeleteTempDirectory(root); }
}

static void TestFr568InstallerInteractiveUser()
{
    var seen = new List<CliInstallPlan>();
    var sys = CliInstall.Run(CliKind.Grok, p => { seen.Add(p); return 0; }, localSystem: true, user: "SYSTEM");
    Assert(!sys.Ran && sys.LocalSystem, "LocalSystem must not run installer");
    Assert(seen.Count == 0, "SYSTEM must not invoke runner");
    var user = CliInstall.Run(CliKind.Cursor, p => { seen.Add(p); return 0; }, localSystem: false, user: "simon");
    Assert(user.Ran && !user.LocalSystem && user.User == "simon", "interactive user must run");
    // FR #779: keep assert detail free of invoke-verb tokens (see Test-Fr571 offline guard).
    Assert(seen.Count == 1 && seen[0].Arguments.Contains("cursor.com/install", StringComparison.Ordinal), "cursor official install url");
    Assert(!seen[0].Arguments.Contains("scoop", StringComparison.OrdinalIgnoreCase), "no Scoop");
}

static void TestFr568OpenCodeParseFixture()
{
    string html = """
        <html><a href="https://github.example.invalid/sst/opencode/releases/download/v1.0.0/opencode-windows-x64.exe">win</a></html>
        """;
    string? url = CliInstall.ParseOpenCodeWindowsBinaryUrl(html);
    Assert(url != null && url.Contains("opencode-windows", StringComparison.OrdinalIgnoreCase), "parse windows binary from page fixture");
    int net = 0;
    var r = CliInstall.Run(
        CliKind.OpenCode,
        p => { net++; Assert(p.Arguments.Contains(url!, StringComparison.Ordinal), "plan must use parsed url"); return 0; },
        localSystem: false,
        user: "simon",
        openCodeBinaryUrl: url);
    Assert(r.Ran && net == 1, "fake runner only");
}

static void TestMrb575OpenCodePlanPath()
{
    var plan = CliInstall.Plan(CliKind.OpenCode, "https://github.example.invalid/opencode-windows-x64.exe");
    Assert(plan.Arguments.Contains("$env:USERPROFILE", StringComparison.Ordinal), "PowerShell profile expansion");
    Assert(!plan.Arguments.Contains("%USERPROFILE%", StringComparison.Ordinal), "cmd %USERPROFILE% is literal in PowerShell");
    Assert(plan.Arguments.Contains("New-Item", StringComparison.OrdinalIgnoreCase) &&
           plan.Arguments.Contains("$env:USERPROFILE\\.opencode\\bin", StringComparison.Ordinal),
        "must create .opencode\\bin, not Split-Path parent only");
    Assert(!plan.Arguments.Contains("Split-Path", StringComparison.OrdinalIgnoreCase), "Split-Path of bin only creates .opencode");
}

static void TestFr570CursorOpenCodeOmitGrokFlags()
{
    string work = @"C:\work\project";
    string helpCursor = "Usage: agent --workspace <dir> --trust --print --resume";
    string helpOpen = "Usage: opencode --dir <path> [prompt]";
    var cursorArgs = CliLaunch.BuildArguments(CliKind.Cursor, work, "sess", "rules", "brief", false, helpCursor);
    var openArgs = CliLaunch.BuildArguments(CliKind.OpenCode, work, "sess", "rules", "brief", false, helpOpen);
    Assert(!CliLaunch.ArgsContainGrokOnlyFlag(cursorArgs), "cursor argv has Grok flag: " + string.Join(' ', cursorArgs));
    Assert(!CliLaunch.ArgsContainGrokOnlyFlag(openArgs), "opencode argv has Grok flag: " + string.Join(' ', openArgs));
    Assert(cursorArgs.Contains("--workspace") && cursorArgs.Contains(work), "cursor should use --workspace when help lists it");
    Assert(openArgs.Contains("--dir") && openArgs.Contains(work), "opencode should use --dir when help lists it");
    Assert(!cursorArgs.Contains("--cwd") && !cursorArgs.Contains("--session-id") && !cursorArgs.Contains("--rules"),
        "cursor must omit Grok MCP launch flags");
    Assert(!openArgs.Contains("--cwd") && !openArgs.Contains("--session-id") && !openArgs.Contains("--rules"),
        "opencode must omit Grok MCP launch flags");
    CliLaunch.AssertNoGrokOnlyFlags(cursorArgs);
    CliLaunch.AssertNoGrokOnlyFlags(openArgs);
}

static void TestFr1169CursorWeightsContext()
{
    string work = @"C:\work\ctx";
    string help = "Usage: agent --workspace <dir> --trust --model <id> --print";
    var args256 = CliLaunch.BuildArguments(CliKind.Cursor, work, "s", "r", "brief", false, help,
        model: "claude-opus-4.8", effort: "high", context: "256");
    int mi = args256.IndexOf("--model");
    Assert(mi >= 0, "cursor launch must pass --model when help lists it");
    Assert(args256[mi + 1] == "claude-opus-4.8[context=256k,effort=high]",
        "256 weights => context=256k on model, got " + args256[mi + 1]);
    var args512 = CliLaunch.BuildArguments(CliKind.Cursor, work, "s", "r", "brief", false, help,
        model: "gpt-5.2", effort: "medium", context: "512");
    mi = args512.IndexOf("--model");
    Assert(args512[mi + 1] == "gpt-5.2[context=512k,effort=medium]", "512 weights => context=512k");
    Assert(CliLaunch.ContextTokens("256") == 256_000 && CliLaunch.ContextCursorOverride(256_000) == "256k",
        "token scale matches Weights");
    string prog = ReadLauncherProgram();
    Assert(prog.Contains("via=cursor-model", StringComparison.Ordinal), "Program logs context-passed for Cursor");
    Assert(prog.Contains("context: PriorityStartSettings.Context", StringComparison.Ordinal),
        "BuildArguments receives weights context");
}

static void TestFr570UnknownHelpWorkDirOnly()
{
    string work = @"C:\work\only";
    var cursorEmpty = CliLaunch.BuildArguments(CliKind.Cursor, work, "s", "r", "brief", false, helpText: "");
    var openEmpty = CliLaunch.BuildArguments(CliKind.OpenCode, work, "s", "r", "brief", false, helpText: null);
    var openUnknown = CliLaunch.BuildArguments(CliKind.OpenCode, work, "s", "r", "brief", false, helpText: "no flags documented");
    Assert(cursorEmpty.Count == 0, "empty cursor help => argv empty (PSI.WorkingDirectory only), got " + cursorEmpty.Count);
    Assert(openEmpty.Count == 0, "null opencode help => argv empty");
    Assert(!openUnknown.Contains("--dir") && !openUnknown.Contains("--cwd"),
        "unknown opencode help must not invent workspace flags");
    Assert(!CliLaunch.ArgsContainGrokOnlyFlag(cursorEmpty) && !CliLaunch.ArgsContainGrokOnlyFlag(openUnknown),
        "unknown-help argv must stay free of Grok flags");
}

static void TestFr570HoursRelaunchChosenCli()
{
    string work = @"C:\work\hours";
    string session = Guid.NewGuid().ToString();
    string rules = "rules-body";
    string hoursPrompt = "report your hours now";
    string helpCursor = "Usage: agent --workspace <dir> --trust --resume";
    var grokResume = CliLaunch.BuildArguments(CliKind.Grok, work, session, rules, "brief", false, null,
        hoursRelaunch: true, hoursPrompt: hoursPrompt);
    var cursorResume = CliLaunch.BuildArguments(CliKind.Cursor, work, session, rules, "brief", false, helpCursor,
        hoursRelaunch: true, hoursPrompt: hoursPrompt);
    var openResume = CliLaunch.BuildArguments(CliKind.OpenCode, work, session, rules, "brief", false, "",
        hoursRelaunch: true, hoursPrompt: hoursPrompt);

    Assert(grokResume.Contains("--resume") && grokResume.Contains(session) && grokResume.Contains("--cwd"),
        "Grok hours relaunch keeps RunGrok resume shape");
    Assert(cursorResume.Contains("--resume") || cursorResume.Contains(hoursPrompt),
        "cursor hours relaunch must use cursor argv, not grok.exe");
    Assert(!CliLaunch.ArgsContainGrokOnlyFlag(cursorResume), "cursor hours argv must omit Grok flags");
    Assert(openResume.Count == 0 || !CliLaunch.ArgsContainGrokOnlyFlag(openResume),
        "opencode hours relaunch with empty help is work-dir-only / no Grok flags");
    // Hardcoded grok.exe must not appear in non-Grok argv (FR #570 hours loop uses ChosenExe).
    Assert(!cursorResume.Any(a => a.Contains("grok.exe", StringComparison.OrdinalIgnoreCase)),
        "cursor hours argv must not hardcode grok.exe");
    Assert(!openResume.Any(a => a.Contains("grok.exe", StringComparison.OrdinalIgnoreCase)),
        "opencode hours argv must not hardcode grok.exe");
}


static FoundCli Fake(AgentCliKind kind, string name) =>
    new(kind, Path.Combine(Path.GetTempPath(), "fake-cli", name));

static void TestFr569ZeroInteractiveOffersMenu()
{
    var r = CliChooser.Decide(Array.Empty<FoundCli>(), stdinRedirected: false, pick: null, installNow: null);
    Assert(r.Action == CliChooserAction.OfferZeroMenu, "zero interactive must offer the four choices");
    Assert(r.Message.Contains("Grok", StringComparison.Ordinal)
        && r.Message.Contains("Cursor", StringComparison.Ordinal)
        && r.Message.Contains("OpenCode", StringComparison.Ordinal)
        && r.Message.Contains("refuse", StringComparison.OrdinalIgnoreCase),
        "menu must name Grok, Cursor, OpenCode, and refuse");
    Assert(!r.Download && r.ExitCode == 0, "offer is not a download and not an exit yet");
}

static void TestFr569RefuseNoDownload()
{
    var r = CliChooser.Decide(Array.Empty<FoundCli>(), stdinRedirected: false, pick: AgentCliKind.Refuse, installNow: null);
    Assert(r.Action == CliChooserAction.Refuse, "refuse must refuse");
    Assert(r.Message == CliChooser.NotFoundLine, "refuse must print the not-found line");
    Assert(r.ExitCode == 1 && !r.Download, "refuse exits 1 and never downloads");
}

static void TestFr569ExactlyOneLaunches()
{
    var only = Fake(AgentCliKind.OpenCode, "opencode.exe");
    var r = CliChooser.Decide(new[] { only }, stdinRedirected: true, pick: null, installNow: null);
    Assert(r.Action == CliChooserAction.Launch && r.Launch == only, "exactly one must launch that CLI");
    Assert(!r.Download, "launch is not a download");
}

static void TestFr569ManyAskWhichNotFuel()
{
    // FR #674: Priority Agent always prefers Grok when it is among several CLIs.
    var grok = Fake(AgentCliKind.Grok, "grok.exe");
    var cursor = Fake(AgentCliKind.Cursor, "agent.cmd");
    var r = CliChooser.Decide(new[] { grok, cursor }, stdinRedirected: false, pick: null, installNow: null);
    Assert(r.Action == CliChooserAction.Launch && r.Launch?.Kind == AgentCliKind.Grok,
        "two+ with grok must launch grok without asking, got: " + r.Action);
    Assert(!r.Download, "prefer-grok must not download");
    var picked = CliChooser.Decide(new[] { grok, cursor }, stdinRedirected: false, pick: AgentCliKind.Cursor, installNow: null);
    Assert(picked.Launch?.Kind == AgentCliKind.Cursor, "explicit --cli/pick still wins; fuel does not");
}

static void TestFr674ManyWithoutGrokAskWhich()
{
    var cursor = Fake(AgentCliKind.Cursor, "agent.cmd");
    var open = Fake(AgentCliKind.OpenCode, "opencode.exe");
    var r = CliChooser.Decide(new[] { cursor, open }, stdinRedirected: false, pick: null, installNow: null);
    Assert(r.Action == CliChooserAction.OfferWhich, "two+ without grok still ask which");
    Assert(r.Message.Contains("Do not pick by token fuel", StringComparison.Ordinal),
        "which-prompt must forbid token fuel, got: " + r.Message);
    Assert(r.Launch == null && !r.Download, "which-prompt must not auto-launch or download");
}

static void TestFr569MissingAsksInstall()
{
    var r = CliChooser.Decide(Array.Empty<FoundCli>(), stdinRedirected: false, pick: AgentCliKind.Grok, installNow: null);
    Assert(r.Action == CliChooserAction.AskInstallNow, "missing pick must ask before download");
    Assert(r.Message == CliChooser.InstallNowPrompt, "prompt must be Install it now?");
    Assert(!r.Download, "the ask must happen before any download");
    var no = CliChooser.Decide(Array.Empty<FoundCli>(), stdinRedirected: false, pick: AgentCliKind.Grok, installNow: false);
    Assert(no.Action == CliChooserAction.Refuse && !no.Download && no.ExitCode == 1, "No must not download");
    var yes = CliChooser.Decide(Array.Empty<FoundCli>(), stdinRedirected: false, pick: AgentCliKind.Grok, installNow: true);
    Assert(!yes.Download, "yes still must not download (installer is FR-003)");
}

static void TestFr569RedirectedNoPromptNoDownload()
{
    var none = CliChooser.Decide(Array.Empty<FoundCli>(), stdinRedirected: true, pick: null, installNow: null);
    Assert(none.Action == CliChooserAction.Refuse && none.ExitCode == 1 && !none.Download,
        "redirected zero must not prompt or download");
    var grok = Fake(AgentCliKind.Grok, "grok.exe");
    var cursor = Fake(AgentCliKind.Cursor, "cursor.exe");
    // FR #674: redirected many that include grok launch grok (no prompt).
    var many = CliChooser.Decide(new[] { grok, cursor }, stdinRedirected: true, pick: null, installNow: null);
    Assert(many.Action == CliChooserAction.Launch && many.Launch?.Kind == AgentCliKind.Grok && !many.Download,
        "redirected many with grok must launch grok without prompt or download");
    var noGrok = CliChooser.Decide(new[] { cursor, Fake(AgentCliKind.OpenCode, "opencode.exe") },
        stdinRedirected: true, pick: null, installNow: null);
    Assert(noGrok.Action == CliChooserAction.Refuse && !noGrok.Download,
        "redirected many without grok must refuse (no prompt / no fuel pick)");
}

static void TestFr569CursorOnlyLaunches()
{
    var cursor = Fake(AgentCliKind.Cursor, "agent.cmd");
    var r = CliChooser.Decide(new[] { cursor }, stdinRedirected: false, pick: null, installNow: null);
    Assert(r.Action == CliChooserAction.Launch && r.Launch?.Kind == AgentCliKind.Cursor,
        "a missing grok.exe must not be the only success path");
}

static void TestMrb577CursorAgentNotGui()
{
    string root = NewTemp();
    string local = Path.Combine(root, "Local");
    try
    {
        var paths = CliChooser.CursorAgentCandidatePaths(local);
        Assert(paths.All(p => p.Contains("cursor-agent", StringComparison.OrdinalIgnoreCase)),
            "Cursor candidates must live under cursor-agent");
        Assert(paths.Any(p => p.EndsWith("agent.cmd", StringComparison.OrdinalIgnoreCase)),
            "must include agent.cmd");
        Assert(!paths.Any(p => p.EndsWith("Cursor.exe", StringComparison.OrdinalIgnoreCase)),
            "must not probe Cursor.exe GUI");
        Assert(CliChooser.IsRejectedCursorPath(Path.Combine(local, "Programs", "cursor", "Cursor.exe")),
            "Cursor.exe GUI must be rejected");
        Directory.CreateDirectory(Path.Combine(local, "Programs", "cursor"));
        File.WriteAllText(Path.Combine(local, "Programs", "cursor", "Cursor.exe"), "gui");
        Assert(CliChooser.ResolveCursorAgent(local) == null,
            "GUI-only install must not resolve as Cursor agent");
        Directory.CreateDirectory(Path.Combine(local, "cursor-agent"));
        string cmd = Path.Combine(local, "cursor-agent", "agent.cmd");
        File.WriteAllText(cmd, "@echo off");
        string? resolved = CliChooser.ResolveCursorAgent(local);
        Assert(resolved != null && resolved.Equals(Path.GetFullPath(cmd), StringComparison.OrdinalIgnoreCase),
            "agent.cmd must resolve, got " + resolved);
    }
    finally { DeleteTempDirectory(root); }
}

static void TestMrb577RejectGrokAgentAsCursor()
{
    string root = NewTemp();
    try
    {
        string trap = Path.Combine(root, ".grok", "bin", "agent.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(trap)!);
        File.WriteAllText(trap, "trap");
        Assert(CliChooser.IsRejectedCursorPath(trap), ".grok\\bin\\agent.exe must be rejected");
        string? resolved = CliChooser.ResolveCursorAgent(Path.Combine(root, "Local"), new[] { trap });
        Assert(resolved == null, "override that is the grok agent trap must not resolve as Cursor");
    }
    finally { DeleteTempDirectory(root); }
}

static void TestMrb577WhichForbidsFuelExact()
{
    Assert(CliChooser.WhichPrompt.Contains("Do not pick by token fuel", StringComparison.Ordinal),
        CliChooser.WhichPrompt);
}

static void TestMrb577HoursRelaunchChosenExe()
{
    var cursor = Fake(AgentCliKind.Cursor, "agent.cmd");
    var grok = Fake(AgentCliKind.Grok, "grok.exe");
    Assert(CliChooser.HoursRelaunchExe(cursor) == cursor.Path, "cursor hours must relaunch cursor path");
    Assert(CliChooser.HoursRelaunchExe(grok) == grok.Path, "grok hours must relaunch grok path");
    Assert(CliChooser.HoursRelaunchExe(cursor) != grok.Path, "cursor hours must not hardcode grok.exe");
}

static void TestFr609PickListDownDownEnter()
{
    var items = new[] { "alpha", "bravo", "charlie", "delta" };
    var io = new ScriptedPickIO(
        redirected: false,
        keys: new[]
        {
            new ConsoleKeyInfo('\0', ConsoleKey.DownArrow, false, false, false),
            new ConsoleKeyInfo('\0', ConsoleKey.DownArrow, false, false, false),
            new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false),
        });
    int? picked = ConsolePick.PickList(items, "Pick one:", io);
    Assert(picked == 2, $"expected index 2, got {picked}");
    Assert(io.Writes.Any(w => w.Contains(">  3. charlie", StringComparison.Ordinal)
            || w.Contains("> 3. charlie", StringComparison.Ordinal)),
        "highlight row for charlie should be written");
}

static void TestFr609PickListRedirectedOne()
{
    var items = new[] { "alpha", "bravo", "charlie" };
    var io = new ScriptedPickIO(redirected: true, lines: new[] { "1" });
    int? picked = ConsolePick.PickList(items, "Pick one:", io);
    Assert(picked == 0, $"expected index 0 for input 1, got {picked}");
}

static void TestFr609PickListRedirectedTwo()
{
    var items = new[] { "alpha", "bravo", "charlie" };
    var io = new ScriptedPickIO(redirected: true, lines: new[] { "2" });
    int? picked = ConsolePick.PickList(items, "Pick one:", io);
    Assert(picked == 1, $"expected index 1 for input 2, got {picked}");
}

static void TestFr609PickListEscCancels()
{
    var items = new[] { "alpha", "bravo" };
    var io = new ScriptedPickIO(
        redirected: false,
        keys: new[] { new ConsoleKeyInfo('\0', ConsoleKey.Escape, false, false, false) });
    var dismissed = ConsolePick.PickListWithDismiss(items, "Pick one:", io);
    Assert(dismissed.Dismiss == PickDismiss.Back, "TTY Esc must yield Back (FR #821)");
    Assert(dismissed.Index is null, "Back leaves index unset");
    Assert(ConsolePick.PickList(items, "Pick one:", new ScriptedPickIO(
        redirected: false,
        keys: new[] { new ConsoleKeyInfo('\0', ConsoleKey.Escape, false, false, false) })) is null,
        "PickList wrapper still returns null on Esc");
}

static void TestFr821EscapeBackToCustomerPicker()
{
    var names = new[] { "acme", "beta", "gamma" };
    var custItems = CustomerPick.BuildItems(names);
    int customerPickInitial = 0;
    var customerIo = new ScriptedPickIO(
        redirected: false,
        keys: new[]
        {
            new ConsoleKeyInfo('\0', ConsoleKey.DownArrow, false, false, false),
            new ConsoleKeyInfo('\0', ConsoleKey.DownArrow, false, false, false),
            new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false),
        });
    var customerPick = ConsolePick.PickListWithDismiss(custItems, "Pick customer:", customerIo, customerPickInitial);
    Assert(customerPick.Dismiss == PickDismiss.None && customerPick.Index == 2, "Down twice then Enter -> beta (index 2)");
    customerPickInitial = customerPick.Index!.Value;

    var folders = new[] { "SC100" };
    var projectIo = new ScriptedPickIO(
        redirected: false,
        keys: new[] { new ConsoleKeyInfo('\0', ConsoleKey.Escape, false, false, false) });
    var projectPick = ConsolePick.PickListWithDismiss(
        ProjectFolderPick.BuildItems(folders), "Pick project:", projectIo);
    Assert(projectPick.Dismiss == PickDismiss.Back, "project Esc must go back");

    var customerAgainIo = new ScriptedPickIO(
        redirected: false,
        keys: new[] { new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false) });
    var customerAgain = ConsolePick.PickListWithDismiss(
        custItems, "Pick customer:", customerAgainIo, initialIndex: customerPickInitial);
    Assert(customerAgain.Index == 2, "re-opened customer pick must start on prior beta row");
    Assert(customerAgainIo.Rows.Any(r => r.Highlighted && r.Text.Contains("beta", StringComparison.OrdinalIgnoreCase)),
        "beta row should be highlighted on re-entry");
}

static void TestFr821ProgramWiresEscBack()
{
    string src = ReadLauncherProgram();
    Assert(src.Contains("PickListWithDismiss", StringComparison.Ordinal), "uses PickListWithDismiss");
    Assert(src.Contains("goto pickCustomer", StringComparison.Ordinal), "project Esc returns to customer");
    Assert(src.Contains("customerPickInitial", StringComparison.Ordinal), "preserves customer row");
    int backQuit = src.IndexOf("customerPick.Dismiss == PickDismiss.Back", StringComparison.Ordinal);
    Assert(backQuit >= 0, "customer Esc is handled");
    string backWindow = src.Substring(backQuit, Math.Min(400, src.Length - backQuit));
    Assert(backWindow.Contains("goto askLogin", StringComparison.Ordinal),
        "customer Esc returns to the login question");
    Assert(backWindow.Contains("return 0", StringComparison.Ordinal),
        "customer Esc quits when login was not asked");
}

static void TestFr687PickListClearsOnTty()
{
    // FR #687: interactive PickList clears once before drawing so prior answers do not scroll.
    var items = new[] { "alpha", "bravo" };
    var io = new ScriptedPickIO(
        redirected: false,
        keys: new[] { new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false) });
    Assert(ConsolePick.PickList(items, "Pick one:", io) == 0, "Enter selects index 0");
    Assert(io.ClearCount == 1, $"TTY PickList must ClearScreen once, got {io.ClearCount}");
}

static void TestFr687PickListNoClearWhenRedirected()
{
    var io = new ScriptedPickIO(redirected: true, lines: new[] { "1" });
    Assert(ConsolePick.PickList(new[] { "alpha", "bravo" }, "Pick one:", io) == 0, "redirected pick");
    Assert(io.ClearCount == 0, "redirected stdin must not ClearScreen");
}

static void TestFr687AskAndReadme()
{
    string src = ReadLauncherProgram();
    int ask = src.IndexOf("static string AskCore(string prompt", StringComparison.Ordinal);
    if (ask < 0) ask = src.IndexOf("static string Ask(string prompt)", StringComparison.Ordinal);
    Assert(ask >= 0, "Ask helper missing");
    string window = src.Substring(ask, Math.Min(1400, src.Length - ask));
    Assert(window.Contains("Console.Clear()", StringComparison.Ordinal),
        "Ask must Console.Clear between questions on TTY");
    Assert(src.Contains("screenHeader", StringComparison.Ordinal),
        "Ask may draw optional screenHeader after clear (login title+version)");
    Assert(window.Contains("IsInputRedirected", StringComparison.Ordinal)
        && window.Contains("IsOutputRedirected", StringComparison.Ordinal),
        "Ask clear must skip redirected stdin/stdout");
    Assert(window.Contains("ReadKeyedLine", StringComparison.Ordinal)
        && window.Contains("DrawScreenFooter", StringComparison.Ordinal)
        && src.Contains("Console.Write('*')", StringComparison.Ordinal)
        && src.Contains("ReadKey(intercept: true)", StringComparison.Ordinal)
        && src.Contains("ConsoleKey.Escape", StringComparison.Ordinal),
        "password Ask must print *, show ESC - Back, and treat Escape as back");

    string pickSrc = File.ReadAllText(Path.Combine(Path.GetDirectoryName(FindLauncherProgramPath()!)!, "ConsolePick.cs"));
    Assert(pickSrc.Contains("ClearScreen()", StringComparison.Ordinal)
        && pickSrc.Contains("!io.IsInputRedirected", StringComparison.Ordinal)
        && pickSrc.Contains("ESC - Back", StringComparison.Ordinal),
        "PickList must ClearScreen when not redirected and show ESC - Back");

    string readme = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "launcher-README.md"));
    Assert(readme.Contains("Clear between questions", StringComparison.OrdinalIgnoreCase)
        || readme.Contains("FR #687", StringComparison.Ordinal),
        "README must document clear between questions (FR #687)");
}

static void TestFr661PickListInPlace()
{
    var items = new[] { "alpha", "bravo", "charlie", "delta" };
    var keys = new[]
    {
        ConsoleKey.DownArrow, ConsoleKey.DownArrow, ConsoleKey.UpArrow, ConsoleKey.UpArrow,
        ConsoleKey.UpArrow, ConsoleKey.DownArrow, ConsoleKey.End, ConsoleKey.Home,
        ConsoleKey.DownArrow, ConsoleKey.UpArrow, ConsoleKey.Enter,
    };
    var io = new ScriptedPickIO(false,
        keys: keys.Select(k => new ConsoleKeyInfo('\0', k, false, false, false)).ToArray());
    Assert(ConsolePick.PickList(items, "Pick one:", io) == 0, "navigation result");
    Assert(io.Rows.Count == 1 + items.Length + 2 * (keys.Length - 1), "draw once then two rows per move");
    Assert(io.Rows[0].Text == "Pick one:" && !io.Rows[0].Highlighted, "prompt once, not highlighted");
    Assert(io.Footers.Contains("ESC - Back") && !io.Rows.Any(r => r.Text == "ESC - Back"), "ESC note is a screen footer, not a question row");
    for (int i = 0; i < items.Length; i++)
    {
        var row = io.Rows[i + 1];
        Assert(row.Top == io.MenuTop + i + 1 && row.Text.Contains(items[i]), "initial list drawn in order");
        Assert(row.Highlighted == (i == 0), "only initial selection highlighted");
    }
    int[] selections = { 1, 2, 1, 0, 3, 0, 3, 0, 1, 0 };
    int previous = 0;
    for (int move = 0; move < selections.Length; move++)
    {
        int start = 1 + items.Length + 2 * move;
        var oldRow = io.Rows[start];
        var newRow = io.Rows[start + 1];
        Assert(!oldRow.Highlighted && oldRow.Top == io.MenuTop + previous + 1 &&
            oldRow.Text == ConsolePick.FormatRow(previous, items[previous], false), "clear only old selection");
        int next = selections[move];
        Assert(newRow.Highlighted && newRow.Top == io.MenuTop + next + 1 &&
            newRow.Text == ConsolePick.FormatRow(next, items[next], true), "highlight only new selection with marker");
        Assert(io.RowCountsAtRead[move + 1] - io.RowCountsAtRead[move] == 2, "each key writes exactly two rows");
        previous = next;
    }
    Assert(io.Writes.Count(w => w == "Pick one:") == 1 &&
        !io.Writes.Any(w => w.Contains("--- (")), "no repeated prompt or selection headers");
    Assert(io.CursorMoves.All(p => p.Left == 0 && p.Top >= io.MenuTop &&
        p.Top <= io.MenuTop + items.Length + 1), "all writes stay in reserved block");
    Assert(io.CursorMoves[^1] == (0, io.MenuTop + items.Length + 1), "Enter leaves cursor below menu");
}

static void TestFr661PickListFallback()
{
    foreach (var (redirected, cursorCapable) in new[] { (true, true), (true, false), (false, false) })
    {
        var io = new ScriptedPickIO(redirected, lines: new[] { "2" }) { CanPositionCursor = cursorCapable };
        Assert(ConsolePick.PickList(new[] { "alpha", "bravo" }, "Pick one:", io) == 1, "numbered fallback result");
        Assert(io.Writes.SequenceEqual(new[] { "Pick one:\n", "   1. alpha\n", "   2. bravo\n", "Pick [1-2]: " }),
            "fallback prints the numbered list exactly once");
        Assert(io.Rows.Count == 0 && io.CursorMoves.Count == 0 && io.RowCountsAtRead.Count == 0,
            "fallback uses no cursor, attributes, or keypress reads");
    }
    foreach (string input in new[] { "", "0", "3", "no", "999999999999999999" })
    {
        var io = new ScriptedPickIO(false, lines: new[] { input }) { CanPositionCursor = false };
        Assert(ConsolePick.PickList(new[] { "alpha", "bravo" }, "Pick one:", io) is null, "invalid input cancels");
    }
}

static void TestFr661PickListNoOpAndWidth()
{
    var keys = new[] { ConsoleKey.Home, ConsoleKey.End, ConsoleKey.UpArrow, ConsoleKey.DownArrow, ConsoleKey.A, ConsoleKey.Enter };
    foreach (int initialIndex in new[] { -5, 0, 5 })
    {
        var io = new ScriptedPickIO(false,
            keys: keys.Select(k => new ConsoleKeyInfo('\0', k, false, false, false)).ToArray()) { Width = 12 };
        Assert(ConsolePick.PickList(new[] { "long\tlabel\ncannot wrap" }, "Long prompt cannot wrap", io, initialIndex) == 0,
            "single item stays selected and initial index is clamped");
        Assert(io.Rows.Count == 2 && io.Rows[1].Highlighted && io.Footers.Contains("ESC - Back"), "no redraw when selection is unchanged");
        Assert(io.Rows.All(r => r.Text.Length < io.Width && !r.Text.Any(char.IsControl)), "rows fit without control characters");
    }
    foreach (string label in new[] { "客户项目甲", "😀😀😀😀" })
    {
        var io = new ScriptedPickIO(false,
            keys: new[] { new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false) }) { Width = 12 };
        ConsolePick.PickList(new[] { label }, "Pick:", io);
        Assert(io.Rows[1].Text.EnumerateRunes().Sum(r => r.IsAscii ? 1 : 2) < io.Width,
            "wide characters must fit in console cells");
        Assert(!io.Rows[1].Text.Contains('\uFFFD'), "clipping must not split surrogate pairs");
    }
}

static void TestFr668DesktopShortcut()
{
    string desktop = Path.Combine(Path.GetTempPath(), "pa-desktop-" + Guid.NewGuid().ToString("N"));
    string install = Path.Combine(Path.GetTempPath(), "pa-install-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(desktop);
    Directory.CreateDirectory(install);
    string exe = Path.Combine(install, "PriorityAgent.exe");
    File.WriteAllText(exe, "fake-exe");
    var writer = new FakeShortcutWriter();
    try
    {
        var once = DesktopShortcut.Ensure(exe, desktop, writer);
        Assert(once.LinkPath == Path.Combine(desktop, "Priority Agent.lnk"), "link name must be Priority Agent.lnk");
        Assert(File.Exists(once.LinkPath), "shortcut file must exist after Ensure");
        Assert(writer.Writes == 1, "first Ensure writes once");
        Assert(writer.LastTarget == Path.GetFullPath(exe), "target is the installed exe");
        Assert(writer.LastWork == Path.GetFullPath(install), "working directory is the exe folder");
        Assert(writer.LastDescription == DesktopShortcut.Description, "description is stable");
        Assert(writer.LastIcon == Path.GetFullPath(exe) + ",0", "Desktop uses embedded exe icon");
        Assert(once.IconLocation == writer.LastIcon, "result IconLocation matches writer");

        string moved = Path.Combine(install, "PriorityAgent.exe");
        var twice = DesktopShortcut.Ensure(moved, desktop, writer);
        Assert(writer.Writes == 2, "second Ensure overwrites the same link");
        Assert(twice.LinkPath == once.LinkPath, "idempotent: one link path");
        Assert(Directory.GetFiles(desktop, "*.lnk").Length == 1, "no duplicate .lnk files");
        Assert(File.ReadAllText(twice.LinkPath).Contains(Path.GetFullPath(moved), StringComparison.Ordinal),
            "updated link points at the current exe");

        Assert(DesktopShortcut.Remove(desktop), "Remove deletes an existing shortcut");
        Assert(!File.Exists(once.LinkPath), "link is gone after Remove");
        Assert(!DesktopShortcut.Remove(desktop), "second Remove is a no-op");
    }
    finally
    {
        try { Directory.Delete(desktop, true); } catch { }
        try { Directory.Delete(install, true); } catch { }
    }
}

static void TestLoginScreenBannerWired()
{
    string src = ReadLauncherProgram();
    Assert(src.Contains("AskLogin", StringComparison.Ordinal), "login Ask wrapper");
    Assert(src.Contains("LoginScreenHeaderLines", StringComparison.Ordinal), "title + version header lines");
    Assert(src.Contains("MedatechErpLogin.Bind(HoursUserArg, Console.IsInputRedirected, AskLogin)", StringComparison.Ordinal),
        "Bind must use AskLogin so header survives Ask clear");
    Assert(src.Contains("screenHeader", StringComparison.Ordinal)
           && src.Contains("AFTER clear", StringComparison.OrdinalIgnoreCase),
        "Ask must print header after clear");
    Assert(src.Contains("ConsoleWindowIcon.TryApplyFromExe", StringComparison.Ordinal), "console icon from exe");
}

static void TestStartMenuIconAndHoursBrief()
{

    string desktop = Path.Combine(Path.GetTempPath(), "pa-desk-" + Guid.NewGuid().ToString("N"));
    string programs = Path.Combine(Path.GetTempPath(), "pa-menu-" + Guid.NewGuid().ToString("N"));
    string install = Path.Combine(Path.GetTempPath(), "pa-bin-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(desktop);
    Directory.CreateDirectory(programs);
    Directory.CreateDirectory(install);
    string exe = Path.Combine(install, "PriorityAgent.exe");
    File.WriteAllText(exe, "fake-exe");
    var writer = new FakeShortcutWriter();
    try
    {
        var (desk, menu, bobiverse) = DesktopShortcut.EnsureAll(exe, desktop, programs, writer);
        Assert(writer.Writes == 3, "EnsureAll writes Desktop + Start Menu + Bobiverse");
        Assert(menu.LinkPath == Path.Combine(programs, "Priority Agent.lnk"), "Start Menu link name");
        Assert(menu.IconLocation == Path.GetFullPath(exe) + ",0", "Start Menu uses embedded exe icon, not sidecar .ico");
        Assert(desk.IconLocation == menu.IconLocation, "Desktop and Start Menu share embedded icon");
        Assert(bobiverse.LinkPath == Path.Combine(programs, "Bobiverse", "Priority.lnk"), "Bobiverse Priority.lnk path");
        Assert(bobiverse.IconLocation == Path.GetFullPath(exe) + ",0", "Bobiverse Start Menu uses embedded exe icon");
        Assert(!menu.IconLocation.Contains("bob-systray", StringComparison.OrdinalIgnoreCase),
            "Start Menu must not use bob-systray.ico");
        string ico = Path.Combine(install, "priority.ico");
        File.WriteAllText(ico, "fake-ico");
        var withIco = DesktopShortcut.EnsureAll(exe, desktop, programs, writer);
        Assert(withIco.StartMenu.IconLocation == Path.GetFullPath(exe) + ",0",
            "sidecar priority.ico must not replace the embedded exe icon");
        Assert(withIco.Desktop.IconLocation == Path.GetFullPath(exe) + ",0",
            "Desktop shortcut uses the embedded exe icon");
        Assert(withIco.Bobiverse.IconLocation == Path.GetFullPath(exe) + ",0",
            "Bobiverse shortcut uses the embedded exe icon");
        Assert(!bobiverse.IconLocation.Contains("bob-systray", StringComparison.OrdinalIgnoreCase),
            "Bobiverse link must not use bob-systray.ico");

        string line = LauncherSupport.HoursRecordingUserBriefLine("SimonB", @"WONDERLAND\Administrator");
        Assert(line.Contains("SimonB", StringComparison.Ordinal), "brief names Priority login");
        Assert(line.Contains("on_behalf_of", StringComparison.Ordinal), "brief says on_behalf_of");
        Assert(line.Contains(@"WONDERLAND\Administrator", StringComparison.Ordinal), "brief names Windows user");

        string src = ReadLauncherProgram();
        Assert(src.Contains("HoursRecordingUserBriefLine", StringComparison.Ordinal), "Program wires hours brief line");
        Assert(src.Contains("EnsureAll", StringComparison.Ordinal), "Program --install uses EnsureAll");
    }
    finally
    {
        try { Directory.Delete(desktop, true); } catch { }
        try { Directory.Delete(programs, true); } catch { }
        try { Directory.Delete(install, true); } catch { }
    }
}

static void TestFr668ReadmeDesktopShortcut()
{
    string readme = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "launcher-README.md"));
    Assert(readme.Contains("PriorityAgent.exe --install", StringComparison.Ordinal),
        "README must document --install");
    Assert(readme.Contains("PriorityAgent.exe --uninstall", StringComparison.Ordinal),
        "README must document --uninstall");
    Assert(readme.Contains("Priority Agent", StringComparison.Ordinal)
           && readme.Contains("Desktop", StringComparison.OrdinalIgnoreCase),
        "README must name the Desktop shortcut");
    Assert(readme.Contains("Start Menu", StringComparison.OrdinalIgnoreCase)
           && readme.Contains("embedded", StringComparison.OrdinalIgnoreCase),
        "README must document Start Menu + embedded exe icon");
    Assert(!readme.Contains(@"C:\Users\", StringComparison.OrdinalIgnoreCase),
        "README must not hard-code a user Desktop path");
    string src = ReadLauncherProgram();
    Assert(src.Contains("args.Length != 1", StringComparison.Ordinal)
           && src.Contains("--install must be the only argument", StringComparison.Ordinal),
        "early --install path must reject extra arguments");
    Assert(src.Contains("--uninstall must be the only argument", StringComparison.Ordinal),
        "early --uninstall path must reject extra arguments");
}

static void TestFr613WaitSpinnerGlyphs()
{
    var frames = ConsoleWait.PreviewFrames("fetch", 4);
    Assert(frames.Count == 4, "expected 4 frames");
    var glyphs = frames.Select(f => f[^1]).Distinct().ToList();
    Assert(glyphs.Count >= 2, $"expected >=2 distinct glyphs, got {glyphs.Count}: {string.Join(',', glyphs)}");
    Assert(glyphs.All(g => ConsoleWait.Glyphs.Contains(g)), "glyphs must be from |/-\\ set");
}

static void TestFr613WaitQuietNoWrites()
{
    bool prev = ConsoleWait.Quiet;
    try
    {
        var redirected = new ScriptedWaitIO(redirected: true);
        int n = ConsoleWait.WithWait("clone", () => 7, redirected, TimeSpan.FromMilliseconds(1));
        Assert(n == 7, "action result");
        Assert(redirected.Writes.Count == 0, "redirected must not write spinner");

        ConsoleWait.Quiet = true;
        var tty = new ScriptedWaitIO(redirected: false);
        n = ConsoleWait.WithWait("clone", () => 9, tty, TimeSpan.FromMilliseconds(1));
        Assert(n == 9, "quiet action result");
        Assert(tty.Writes.Count == 0, "Quiet must not write spinner (MCP stdout)");
    }
    finally { ConsoleWait.Quiet = prev; }
}

static void TestFr614CloneWaitsWired()
{
    string src = ReadLauncherProgram();
    int start = src.IndexOf("static string? EnsureClone(", StringComparison.Ordinal);
    int end = src.IndexOf("static List<Customer> ListCustomers(", start, StringComparison.Ordinal);
    string window = src[start..end];
    Assert(window.Contains("ConsoleWait.WithWait(\"clone\", () => RunTo(Gh, CloneRoot, \"repo\", \"clone\", fullName, preferred))", StringComparison.Ordinal),
        "clone must execute inside WithWait");
    Assert(window.Contains("ConsoleWait.WithWait(\"fetch\", () => RunTo(Git, dir, \"fetch\", \"--prune\", \"--quiet\", \"origin\"))", StringComparison.Ordinal),
        "fetch must execute inside WithWait with existing flags");
    Assert(window.Contains("ConsoleWait.WithWait(\"fast-forward\", () => RunTo(Git, dir, \"merge\", \"--ff-only\", \"--quiet\", $\"origin/{branch}\"))", StringComparison.Ordinal),
        "merge must execute inside WithWait and remain ff-only");
}

static void TestFr614CloneGuardsPreserved()
{
    string src = ReadLauncherProgram();
    int start = src.IndexOf("static string? EnsureClone(", StringComparison.Ordinal);
    int end = src.IndexOf("static List<Customer> ListCustomers(", start, StringComparison.Ordinal);
    string window = src[start..end];
    int clone = window.IndexOf("ConsoleWait.WithWait(\"clone\"", StringComparison.Ordinal);
    int fetch = window.IndexOf("ConsoleWait.WithWait(\"fetch\"", StringComparison.Ordinal);
    int merge = window.IndexOf("ConsoleWait.WithWait(\"fast-forward\"", StringComparison.Ordinal);
    int dryClone = window.IndexOf("if (DryRun && !alwaysPull) { Info($\"would clone {fullName} -> {preferred}\"); return null; }", StringComparison.Ordinal);
    int offline = window.IndexOf("if (frc != 0) { Warn(\"git fetch failed (offline?) - using local copy\"); return dir; }", StringComparison.Ordinal);
    int dirty = window.IndexOf("if (cur != branch || dirtyNow)", StringComparison.Ordinal);
    int dryMerge = window.IndexOf("if (!alwaysPull) { Info($\"{behind} commit(s) behind origin/{branch}; dry run - not fast-forwarding.\"); return dir; }", StringComparison.Ordinal);
    Assert(dryClone >= 0 && dryClone < clone, "dry-run clone guard must precede the wait");
    Assert(offline > fetch && offline < merge, "failed fetch must keep using the local clone");
    Assert(dirty > fetch && dirty < dryMerge && window[dirty..dryMerge].Contains("return dir;", StringComparison.Ordinal),
        "dirty or wrong-branch clones must return before merge");
    Assert(dryMerge > fetch && dryMerge < merge, "dry-run must return before merge");
    Assert(window.Contains("has uncommitted changes: using it and skipping pull", StringComparison.Ordinal),
        "dirty clone warning must remain");
    Assert(window.Contains("Check(rc == 0, $\"cloned {fullName}\")", StringComparison.Ordinal)
        && window.Contains("Check(mrc == 0 && after == remote,", StringComparison.Ordinal),
        "final clone and fast-forward checks must remain outside the waits");
}

static void TestFr791TtlSkipsWhenCurrent()
{
    var now = new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);
    string sha = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    string stamp = ClonePullTtl.BuildStampJson(sha, sha, "main", now.AddMinutes(-10));
    Assert(ClonePullTtl.ShouldSkipFetch(sha, "main", forcePull: false, now, TimeSpan.FromMinutes(45), stamp),
        "fresh stamp with HEAD==origin must skip");
    Assert(ClonePullTtl.ResolveTtl(null) == TimeSpan.FromMinutes(45), "default TTL 45m");
    Assert(ClonePullTtl.ResolveTtl("60") == TimeSpan.FromMinutes(60), "env minutes honored");
    Assert(ClonePullTtl.ResolveTtl("1") == TimeSpan.FromMinutes(5), "TTL floor 5m");
    Assert(ClonePullTtl.StampPath(@"C:\ai\priority-mcp").Replace('/', '\\')
            .EndsWith(@"\.git\priority-agent-last-pull.json", StringComparison.OrdinalIgnoreCase),
        "stamp under .git");
}

static void TestFr791TtlDoesNotSkipWhenForcedOrStale()
{
    var now = new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);
    string sha = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
    string other = "cccccccccccccccccccccccccccccccccccccccc";
    string fresh = ClonePullTtl.BuildStampJson(sha, sha, "main", now.AddMinutes(-10));
    Assert(!ClonePullTtl.ShouldSkipFetch(sha, "main", forcePull: true, now, TimeSpan.FromMinutes(45), fresh),
        "force-pull must fetch");
    string stale = ClonePullTtl.BuildStampJson(sha, sha, "main", now.AddMinutes(-90));
    Assert(!ClonePullTtl.ShouldSkipFetch(sha, "main", forcePull: false, now, TimeSpan.FromMinutes(45), stale),
        "stale stamp must fetch");
    Assert(!ClonePullTtl.ShouldSkipFetch(other, "main", forcePull: false, now, TimeSpan.FromMinutes(45), fresh),
        "moved HEAD must fetch");
    string behind = ClonePullTtl.BuildStampJson(sha, other, "main", now.AddMinutes(-10));
    Assert(!ClonePullTtl.ShouldSkipFetch(sha, "main", forcePull: false, now, TimeSpan.FromMinutes(45), behind),
        "stamp that was not current must fetch");
    Assert(!ClonePullTtl.ShouldSkipFetch(sha, "main", forcePull: false, now, TimeSpan.FromMinutes(45), null),
        "missing stamp must fetch");
}

static void TestFr791EnsureCloneTtlWired()
{
    string src = ReadLauncherProgram();
    int start = src.IndexOf("static string? EnsureClone(", StringComparison.Ordinal);
    // FR #793 adds forceRefresh; FR #791 window ends at ListCustomers (keep-both on merge).
    int end = src.IndexOf("static List<Customer> ListCustomers(", start, StringComparison.Ordinal);
    Assert(start >= 0 && end > start, "EnsureClone..ListCustomers window bounds");
    string window = src[start..end];
    Assert(window.Contains("ClonePullTtl.ShouldSkipFetch", StringComparison.Ordinal), "TTL gate before fetch");
    Assert(window.Contains("skip fetch (TTL", StringComparison.Ordinal), "TTL skip log line");
    Assert(window.Contains("TryWriteClonePullStamp", StringComparison.Ordinal), "stamp after successful pull");
    Assert(src.Contains("case \"--force-pull\": ForcePull = true;", StringComparison.Ordinal), "--force-pull flag");
    Assert(src.Contains("--force-pull", StringComparison.Ordinal) && src.Contains("FR #791", StringComparison.Ordinal),
        "help documents force-pull / FR #791");
    string progPath = ReadLauncherProgramPath();
    string readme = File.ReadAllText(Path.Combine(Path.GetDirectoryName(progPath)!, "README.md"));
    Assert(readme.Contains("priority-agent-last-pull.json", StringComparison.Ordinal)
        && readme.Contains("PRIORITY_AGENT_CLONE_PULL_TTL_MIN", StringComparison.Ordinal),
        "README documents stamp + TTL env");
}

static void TestFr794PhaseTimingFormat()
{
    string line = PhaseTiming.Format("ensureclone_fetch", 104000, path: @"C:\AI\priority-mcp");
    Assert(line == @"phase ensureclone_fetch duration_ms=104000 path=C:\AI\priority-mcp",
        "format must match acceptance example shape");
    string withRoot = PhaseTiming.Format("search_roots", 12, root: @"C:\AI", extra: "count=3");
    Assert(withRoot == @"phase search_roots duration_ms=12 root=C:\AI count=3",
        "root and extra fields must append after duration_ms");
    Assert(PhaseTiming.Format("cli_discover", 0).StartsWith("phase cli_discover duration_ms=0", StringComparison.Ordinal),
        "zero duration is valid");
}

static void TestFr794PhaseTimingWired()
{
    string src = ReadLauncherProgram();
    Assert(src.Contains("Phase(\"airoot_resolve\"", StringComparison.Ordinal), "airoot_resolve phase");
    Assert(src.Contains("Phase(\"search_roots\"", StringComparison.Ordinal), "search_roots phase");
    Assert(src.Contains("Phase(\"cli_discover\"", StringComparison.Ordinal), "cli_discover phase");
    Assert(src.Contains("Phase(\"skills_count\"", StringComparison.Ordinal), "skills_count phase");
    Assert(src.Contains("Phase(\"list_customers\"", StringComparison.Ordinal), "list_customers phase");
    Assert(src.Contains("Phase(\"fuel_report\"", StringComparison.Ordinal), "fuel_report phase");
    Assert(src.Contains("Phase(\"mcp_register\"", StringComparison.Ordinal), "mcp_register phase");
    int start = src.IndexOf("static string? EnsureClone(", StringComparison.Ordinal);
    // FR #793: ListCustomers(bool forceRefresh = false) — match prefix, not old zero-arg signature.
    int end = src.IndexOf("static List<Customer> ListCustomers(", start, StringComparison.Ordinal);
    Assert(start >= 0 && end > start, "EnsureClone..ListCustomers window bounds");
    string window = src[start..end];
    Assert(window.Contains("Phase(\"ensureclone_sightings\"", StringComparison.Ordinal), "sightings phase inside EnsureClone");
    Assert(window.Contains("Phase(\"ensureclone_fetch\"", StringComparison.Ordinal), "fetch phase inside EnsureClone");
    Assert(window.Contains("Phase(\"ensureclone_ff\"", StringComparison.Ordinal), "ff phase inside EnsureClone");
    Assert(window.Contains("Phase(\"ensureclone_clone\"", StringComparison.Ordinal), "clone phase inside EnsureClone");
    Assert(src.Contains("FR #794", StringComparison.Ordinal), "Program must cite FR #794");
}

static void TestFr619HoursFetchTtyDone()
{
    bool prev = ConsoleWait.Quiet;
    try
    {
        ConsoleWait.Quiet = false;
        var tty = new ScriptedWaitIO(redirected: false);
        var result = HoursListFetch.Run(() =>
        {
            Thread.Sleep(80);
            return new HoursFetchResult(true, "{\"ok\":true}", "");
        }, tty);
        Assert(result.Ok && result.Json == "{\"ok\":true}", "success payload");
        string joined = string.Concat(tty.Writes);
        Assert(ConsoleWait.Glyphs.Any(g => joined.Contains(g)), "TTY hours fetch must show a spinner glyph");
        Assert(joined.Contains("hours fetch done", StringComparison.Ordinal), "success settles done");
    }
    finally { ConsoleWait.Quiet = prev; }
}

static void TestFr619HoursFetchFailNoDone()
{
    bool prev = ConsoleWait.Quiet;
    try
    {
        ConsoleWait.Quiet = false;
        var tty = new ScriptedWaitIO(redirected: false);
        const string detail = "hours GET HTTP 503; delivery unverified; no retry";
        var result = HoursListFetch.Run(() => new HoursFetchResult(false, "", detail), tty);
        Assert(!result.Ok && result.Detail == detail && result.Json.Length == 0, "failure detail preserved");
        string joined = string.Concat(tty.Writes);
        Assert(!joined.Contains("done", StringComparison.Ordinal), "failed hours fetch must not print done");
        var redirected = new ScriptedWaitIO(redirected: true);
        result = HoursListFetch.Run(() => new HoursFetchResult(false, "x", detail), redirected);
        Assert(!result.Ok && result.Detail == detail, "redirected failure detail");
        Assert(redirected.Writes.Count == 0, "redirected hours fetch must not write");
    }
    finally { ConsoleWait.Quiet = prev; }
}

static void TestFr619HoursFetchWired()
{
    string[] candidates =
    {
        Path.GetFullPath(Path.Combine("..", "launcher", "Program.cs")),
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "launcher", "Program.cs")),
        Path.GetFullPath("launcher/Program.cs"),
    };
    string? path = candidates.FirstOrDefault(File.Exists);
    Assert(path is not null, "launcher/Program.cs not found for hours fetch pin");
    string src = File.ReadAllText(path!);
    Assert(src.Contains("HoursListFetch.Run", StringComparison.Ordinal), "hours GET must use HoursListFetch");
    Assert(src.Contains("case \"--check-hours\"", StringComparison.Ordinal), "--check-hours stays");
    Assert(src.Contains("HOURS OVERRIDE: session", StringComparison.Ordinal), "SKIP override log stays");
    Assert(src.Contains("Relaunching the agent to report hours", StringComparison.Ordinal), "relaunch prompt stays");
}

static string ReadLauncherProgram()
{
    string[] candidates =
    {
        Path.GetFullPath(Path.Combine("..", "launcher", "Program.cs")),
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "launcher", "Program.cs")),
        Path.GetFullPath("launcher/Program.cs"),
    };
    string? path = candidates.FirstOrDefault(File.Exists);
    Assert(path is not null, "launcher/Program.cs not found");
    return File.ReadAllText(path!);
}

static void TestFr618McpRegisterDoctorWired()
{
    string src = ReadLauncherProgram();
    int method = src.IndexOf("static void EnsureWeightsHostedMcps(", StringComparison.Ordinal);
    Assert(method >= 0, "EnsureWeightsHostedMcps missing");
    int next = src.IndexOf("static string? FindNode(", StringComparison.Ordinal);
    Assert(next > method, "FindNode missing after weights MCP register");
    string window = src[method..next];
    int listWait = window.IndexOf("WithWait(\"mcp \"", StringComparison.Ordinal);
    int listCapture = window.IndexOf("\"mcp\", \"list\"", StringComparison.Ordinal);
    Assert(listWait >= 0 && listCapture > listWait, "mcp list must run inside WithWait");
    int addIdx = 0;
    int addCount = 0;
    while (true)
    {
        int nextAdd = window.IndexOf("\"mcp\", \"add\"", addIdx, StringComparison.Ordinal);
        if (nextAdd < 0) break;
        addCount++;
        int waitBefore = window.LastIndexOf("WithWait(\"mcp \"", nextAdd, StringComparison.Ordinal);
        Assert(waitBefore >= 0 && waitBefore < nextAdd, "each mcp add must run inside WithWait");
        addIdx = nextAdd + 1;
    }
    Assert(addCount >= 1, "weights mcp add path present");
    Assert(src.Contains("ConsoleWait.Quiet = true", StringComparison.Ordinal), "--mcp-catalog still sets Quiet");
}

static void TestFr669HostedMcpPreserved()
{
    // Reproduce 17 Nov 2026 11:35 GMT / Europe/London: hosted URL present, interactive start.
    const string hosted = "https://priority-mcp.ntsa.uk/mcp";
    const string localWant = @"C:\tools\node\node.exe C:\AI\priority-mcp\v2\apps\mcp-catalog\stdio.mjs";
    Assert(LauncherSupport.IsHostedMcpRegistration(hosted), "hosted URL detected");
    Assert(LauncherSupport.IsHostedMcpRegistration("http https://priority-mcp.ntsa.uk/mcp"), "transport-prefixed hosted");
    Assert(!LauncherSupport.IsHostedMcpRegistration(localWant), "stdio is not hosted");
    Assert(LauncherSupport.DecideGrokMcpAction(hosted, localWant, preferLocal: false) == "keep-hosted",
        "hosted must stay when not opted into local (the regression)");
    Assert(LauncherSupport.DecideGrokMcpAction(hosted, localWant, preferLocal: true) == "register-local",
        "opt-in local may replace hosted");
    Assert(LauncherSupport.DecideGrokMcpAction("", localWant, preferLocal: false) == "register-hosted",
        "empty defaults to hosted");
    Assert(LauncherSupport.DecideGrokMcpAction(localWant, localWant, preferLocal: false) == "register-hosted",
        "existing local without opt-in is replaced by the hosted MCP");
    Assert(LauncherSupport.DecideGrokMcpAction(localWant, localWant, preferLocal: true) == "keep-local",
        "matching local with opt-in is kept");
    Assert(LauncherSupport.PreferLocalMcpStdio("1"), "env 1 opts in");
    Assert(!LauncherSupport.PreferLocalMcpStdio(""), "empty env does not opt in");
    Assert(LauncherSupport.HostedMcpUrl == "https://priority-mcp.ntsa.uk/mcp", "default hosted constant");
}

static void TestPr1140EnsureGrokMcpWeightsOnly()
{
    string src = ReadLauncherProgram();
    int method = src.IndexOf("static void EnsureGrokMcp(", StringComparison.Ordinal);
    Assert(method >= 0, "EnsureGrokMcp missing");
    int next = src.IndexOf("static void EnsureWeightsHostedMcps(", StringComparison.Ordinal);
    Assert(next > method, "EnsureWeightsHostedMcps after EnsureGrokMcp");
    string window = src[method..next];
    Assert(window.Contains("LoadWeightsRowIfNeeded", StringComparison.Ordinal), "loads weights row");
    Assert(window.Contains("EnsureWeightsHostedMcps", StringComparison.Ordinal), "delegates to weights register");
    Assert(window.Contains("WeightsEnabledMcps", StringComparison.Ordinal), "uses enabled id list");
    Assert(!window.Contains("DecideGrokMcpAction", StringComparison.Ordinal), "no default hosted-catalog fallback");
    Assert(!window.Contains("HostedMcpUrl", StringComparison.Ordinal), "no priority-catalog default URL");
    int weights = src.IndexOf("static void EnsureWeightsHostedMcps(", StringComparison.Ordinal);
    string weightsWindow = src[weights..src.IndexOf("static string? FindNode(", StringComparison.Ordinal)];
    Assert(weightsWindow.Contains("TryGrokRegistration", StringComparison.Ordinal), "maps weights ids to grok names");
    Assert(weightsWindow.Contains("--transport", StringComparison.Ordinal), "hosted add uses --transport http");
}

static void TestFr1022McpAddSoftOkHelpers()
{
    const string hosted = "http https://priority-mcp.ntsa.uk/mcp";
    string list = "priority-catalog: " + hosted + "\nother: x\n";
    Assert(LauncherSupport.ParseGrokMcpListValue(list, "priority-catalog") == hosted, "parse mcp list line");
    Assert(LauncherSupport.GrokMcpListShowsWantedRegistration(hosted, "register-hosted", ""), "hosted soft-ok");
    Assert(!LauncherSupport.GrokMcpListShowsWantedRegistration("", "register-hosted", ""), "empty not ok");
    string local = @"C:\node\node.exe C:\AI\priority-mcp\v2\apps\mcp-catalog\stdio.mjs";
    Assert(LauncherSupport.GrokMcpListShowsWantedRegistration(local, "register-local", local), "local match");
}

static void TestFr1022RulesPathAndDebugFile()
{
    string root = NewTemp();
    try
    {
        string rulesPath = Path.Combine(root, "rules.md");
        File.WriteAllText(rulesPath, new string('r', 20_000));
        var args = LauncherSupport.BuildGrokArguments(root, Guid.NewGuid().ToString(), rulesPath, "brief", false);
        LauncherSupport.InsertGrokDebugFile(args, Path.Combine(root, "grok-debug.log"));
        int rulesIdx = args.IndexOf("--rules");
        Assert(rulesIdx >= 0 && args[rulesIdx + 1] == rulesPath, "--rules uses file path");
        Assert(args.Contains("--debug-file"), "debug-file present");
        int length = LauncherSupport.WindowsCommandLineLength("grok.exe", args);
        Assert(length < 2000, "argv stays small with rules file path");
    }
    finally { DeleteTempDirectory(root); }
}

static void TestFr1022EnsureGrokMcpSource()
{
    string src = ReadLauncherProgram();
    Assert(src.Contains("CheckGrokMcpAdd", StringComparison.Ordinal), "mcp add helper");
    Assert(src.Contains("rulesFile", StringComparison.Ordinal) && src.Contains("FR #1022", StringComparison.Ordinal), "rules file path");
    Assert(src.Contains("grok-debug.log", StringComparison.Ordinal), "debug log path");
    Assert(src.Contains("ParseGrokMcpListValue", StringComparison.Ordinal), "shared mcp list parse");
    Assert(src.Contains("SanitizeGrokChildEnvironment", StringComparison.Ordinal), "TERM sanitize");
    Assert(src.Contains("IsImmediateGrokFailure", StringComparison.Ordinal), "immediate-exit retry");
    Assert(src.Contains("IsMcpAddAccessDenied", StringComparison.Ordinal), "mcp add access-denied detect wired");
}

static void TestPr1140WeightMcpBrief()
{
    string src = ReadLauncherProgram();
    Assert(src.Contains("WeightMcpSentence()", StringComparison.Ordinal), "brief helper");
    Assert(src.Contains("Weights MCP list", StringComparison.Ordinal), "brief names weights-driven catalog");
}

static void TestMcpAccessDeniedConfigSoftOk()
{
    Assert(LauncherSupport.IsMcpAddAccessDenied("Error: Access is denied. (os error 5)"), "access denied detect");
    Assert(!LauncherSupport.IsMcpAddAccessDenied("server already exists"), "other errors not access denied");
    string toml = "[mcp_servers.teams]\nurl = \"https://example\"\n\n[mcp_servers.priority-catalog]\nurl = \"https://priority-mcp.ntsa.uk/mcp\"\n";
    Assert(LauncherSupport.ReadMcpUrlFromGrokConfigToml(toml, "priority-catalog") == "https://priority-mcp.ntsa.uk/mcp", "config url");
    Assert(LauncherSupport.SoftOkMcpDoctor(false, "https://priority-mcp.ntsa.uk/mcp", "register-hosted", ""), "doctor soft-ok hosted");
    Assert(!LauncherSupport.SoftOkMcpDoctor(false, "", "register-hosted", ""), "doctor hard-fail when missing");
}

static void TestGrokLaunchRetryHelpers()
{
    Assert(LauncherSupport.IsImmediateGrokFailure(1, 200), "200ms exit 1 is immediate");
    Assert(!LauncherSupport.IsImmediateGrokFailure(1, 10_000), "long run not immediate");
    Assert(!LauncherSupport.IsImmediateGrokFailure(0, 100), "success not failure");
    var psi = new System.Diagnostics.ProcessStartInfo("grok.exe") { UseShellExecute = false };
    psi.Environment["TERM"] = "dumb";
    LauncherSupport.SanitizeGrokChildEnvironment(psi);
    Assert(psi.Environment["TERM"] == "xterm-256color", "dumb TERM rewritten");
}

static void TestFr1026McpAddConfigLockRetry()
{
    Assert(LauncherSupport.GrokMcpAddLooksLikeConfigLock("Access is denied. (os error 5)"), "os error 5");
    Assert(!LauncherSupport.GrokMcpAddLooksLikeConfigLock("handshake failed"), "unrelated error");
    string list = "";
    Assert(LauncherSupport.ShouldRetryGrokMcpAdd(1, "Access is denied", list, "priority-catalog", "register-hosted", ""), "retry when missing");
    Assert(!LauncherSupport.ShouldRetryGrokMcpAdd(0, "", list, "priority-catalog", "register-hosted", ""), "no retry on success");
    const string hosted = "http https://priority-mcp.ntsa.uk/mcp";
    Assert(!LauncherSupport.ShouldRetryGrokMcpAdd(1, "Access is denied", "priority-catalog: " + hosted, "priority-catalog", "register-hosted", ""),
        "no retry when soft-ok would apply");
}

static void TestFr1026InstallPathDiscovery()
{
    string root = NewTemp();
    try
    {
        string olderDir = Path.Combine(root, "PriorityAgent 1.0.281");
        string newerDir = Path.Combine(root, "PriorityAgent 1.0.282");
        Directory.CreateDirectory(olderDir);
        Directory.CreateDirectory(newerDir);
        string olderExe = Path.Combine(olderDir, "PriorityAgent.exe");
        string newerExe = Path.Combine(newerDir, "PriorityAgent.exe");
        File.WriteAllBytes(olderExe, new byte[] { 1 });
        File.WriteAllBytes(newerExe, new byte[] { 2 });
        var candidates = InstallPathDiscovery.CollectInstallCandidates(root);
        Assert(candidates.Any(c => c.Equals(newerExe, StringComparison.OrdinalIgnoreCase)), "versioned folder discovered");
        string? pick = InstallPathDiscovery.PickNewestExistingExe(new[] { olderExe, newerExe });
        Assert(pick is not null, "pick non-null");
    }
    finally { DeleteTempDirectory(root); }
}

static void TestFr1026EnsureGrokMcpSource()
{
    string src = ReadLauncherProgram();
    Assert(src.Contains("GrokMcpAddWithConfigLockRetry", StringComparison.Ordinal), "retry helper wired");
    Assert(src.Contains("FR #1026", StringComparison.Ordinal), "fr stamp");
}

static void TestFr618SkillsInspectWired()
{
    string src = ReadLauncherProgram();
    int method = src.IndexOf("static void GrokInspect(", StringComparison.Ordinal);
    Assert(method >= 0, "GrokInspect missing");
    string window = src.Substring(method, Math.Min(700, src.Length - method));
    int wait = window.IndexOf("WithWait(\"skills\"", StringComparison.Ordinal);
    int capture = window.IndexOf("\"inspect\"", StringComparison.Ordinal);
    Assert(wait >= 0 && capture > wait, "grok inspect must run inside WithWait");
    Assert(window.Contains("grok inspect sees priority-* skills", StringComparison.Ordinal), "skills inspect message stays");
}

static void TestFr616FuelReportTtyDone()
{
    bool prev = ConsoleWait.Quiet;
    try
    {
        ConsoleWait.Quiet = false;
        var tty = new ScriptedWaitIO(redirected: false);
        var result = FuelReportFetch.Run(() =>
        {
            Thread.Sleep(80);
            return new FuelFetchResult(true, "{\"machines\":{}}", "");
        }, tty);
        Assert(result.Ok && result.Json.Contains("machines", StringComparison.Ordinal), "success payload");
        string joined = string.Concat(tty.Writes);
        Assert(ConsoleWait.Glyphs.Any(g => joined.Contains(g)), "TTY fuel report must show a spinner glyph");
        Assert(joined.Contains("fuel report done", StringComparison.Ordinal), "success settles done");
    }
    finally { ConsoleWait.Quiet = prev; }
}

static void TestFr616FuelReportFailNoDone()
{
    bool prev = ConsoleWait.Quiet;
    try
    {
        ConsoleWait.Quiet = false;
        var tty = new ScriptedWaitIO(redirected: false);
        const string detail = "A task was canceled.";
        var result = FuelReportFetch.Run(() => new FuelFetchResult(false, "", detail), tty);
        Assert(!result.Ok && result.Detail == detail && result.Json.Length == 0, "failure detail preserved");
        string joined = string.Concat(tty.Writes);
        Assert(!joined.Contains("done", StringComparison.Ordinal), "failed fuel report must not print done");
        var redirected = new ScriptedWaitIO(redirected: true);
        result = FuelReportFetch.Run(() => new FuelFetchResult(false, "x", detail), redirected);
        Assert(!result.Ok && result.Detail == detail, "redirected failure detail");
        Assert(redirected.Writes.Count == 0, "redirected fuel report must not write");
    }
    finally { ConsoleWait.Quiet = prev; }
}

static void TestFr616FuelReportWired()
{
    string src = ReadLauncherProgram();
    Assert(src.Contains("FuelReportFetch.Run", StringComparison.Ordinal), "fuel GET must use FuelReportFetch");
    Assert(src.Contains("case \"--no-fuel-check\"", StringComparison.Ordinal), "--no-fuel-check stays");
    Assert(src.Contains("Continue anyway?", StringComparison.Ordinal), "Continue anyway prompt stays");
    Assert(src.Contains("if (!NoFuel)", StringComparison.Ordinal) && src.Contains("FuelCheck()", StringComparison.Ordinal), "--no-fuel-check skips FuelCheck");
}

static void TestFr677GrokBuildPreferred()
{
    // Live flamingo shape 2026-11-17: pcent has grok-build:81 only (no Cursor Sand grok-chat).
    using var doc = JsonDocument.Parse(
        """{"machines":{"flamingo":{"id":"flamingo","pcent":{"grok-build":81},"weekly":81}}}""");
    Assert(FuelMeter.TryGetMachine(doc.RootElement, "flamingo", out var me), "machine flamingo");
    Assert(FuelMeter.TryRead(me, out var reading), "must read fuel");
    Assert(reading.Key == FuelMeter.KeyGrokBuild && reading.Percent == 81,
        $"expected grok-build 81, got {reading.Key} {reading.Percent}");
    // Prefer grok-build over a stale grok-chat if both exist.
    using var both = JsonDocument.Parse(
        """{"pcent":{"grok-build":81,"grok-chat":0},"weekly":81}""");
    Assert(FuelMeter.TryRead(both.RootElement, out var prefer), "both keys");
    Assert(prefer.Key == FuelMeter.KeyGrokBuild && prefer.Percent == 81, "grok-build wins over grok-chat");
}

static void TestFr677WeeklyFallback()
{
    using var doc = JsonDocument.Parse("""{"weekly":42,"pcent":{}}""");
    Assert(FuelMeter.TryRead(doc.RootElement, out var reading), "weekly fallback");
    Assert(reading.Key == FuelMeter.KeyWeekly && reading.Percent == 42, "weekly 42");
}

static void TestFr677LegacyGrokChat()
{
    using var doc = JsonDocument.Parse("""{"pcent":{"grok-chat":55}}""");
    Assert(FuelMeter.TryRead(doc.RootElement, out var reading), "legacy grok-chat");
    Assert(reading.Key == FuelMeter.KeyGrokChatLegacy && reading.Percent == 55, "grok-chat 55");
}

static void TestFr677UnknownWhenMissing()
{
    using var empty = JsonDocument.Parse("""{"machines":{"flamingo":{"pcent":{}}}}""");
    Assert(FuelMeter.TryGetMachine(empty.RootElement, "FLAMINGO", out var me), "case-insensitive machine");
    Assert(!FuelMeter.TryRead(me, out _), "empty pcent is unknown");
    using var none = JsonDocument.Parse("""{"machines":{}}""");
    Assert(!FuelMeter.TryGetMachine(none.RootElement, "flamingo", out _), "missing machine");
}

static void TestFr677FuelCheckWired()
{
    string src = ReadLauncherProgram();
    Assert(src.Contains("FuelMeter.TryRead", StringComparison.Ordinal), "FuelCheck must use FuelMeter.TryRead");
    Assert(src.Contains("FuelMeter.TryGetMachine", StringComparison.Ordinal), "FuelCheck must use FuelMeter.TryGetMachine");
    Assert(src.Contains("grok-build", StringComparison.Ordinal), "FuelCheck/docs path must name grok-build");
    // Must not be the old grok-chat-only gate.
    Assert(!src.Contains("pc.TryGetProperty(\"grok-chat\"", StringComparison.Ordinal),
        "FuelCheck must not read grok-chat alone");
    string readme = File.ReadAllText(Path.Combine(
        Path.GetDirectoryName(ReadLauncherProgramPath())!, "README.md"));
    Assert(readme.Contains("grok-build", StringComparison.Ordinal), "README must document grok-build");
}

static string ReadLauncherProgramPath()
{
    string[] candidates =
    {
        Path.GetFullPath(Path.Combine("..", "launcher", "Program.cs")),
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "launcher", "Program.cs")),
        Path.GetFullPath("launcher/Program.cs"),
    };
    string? path = candidates.FirstOrDefault(File.Exists);
    Assert(path is not null, "launcher/Program.cs not found");
    return path!;
}

static void TestFr613McpCatalogSetsQuiet()
{
    string[] candidates =
    {
        Path.GetFullPath(Path.Combine("..", "launcher", "Program.cs")),
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "launcher", "Program.cs")),
        Path.GetFullPath("launcher/Program.cs"),
    };
    string? path = candidates.FirstOrDefault(File.Exists);
    Assert(path is not null, "launcher/Program.cs not found for Quiet pin");
    string src = File.ReadAllText(path!);
    Assert(src.Contains("ConsoleWait.Quiet = true", StringComparison.Ordinal), "mcp-catalog path must set ConsoleWait.Quiet");
    Assert(src.Contains("--mcp-catalog", StringComparison.Ordinal), "expected --mcp-catalog branch");
}

static void TestMrb633WaitThrowNoDone()
{
    bool prev = ConsoleWait.Quiet;
    try
    {
        ConsoleWait.Quiet = false;
        var tty = new ScriptedWaitIO(redirected: false);
        bool threw = false;
        try
        {
            ConsoleWait.WithWait("clone", () => { throw new InvalidOperationException("boom"); }, tty, TimeSpan.FromMilliseconds(1));
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }
        Assert(threw, "action exception must propagate");
        string joined = string.Concat(tty.Writes);
        Assert(!joined.Contains("done", StringComparison.Ordinal), "must not print done when action throws");
    }
    finally { ConsoleWait.Quiet = prev; }
}

static void TestMrb633WaitTtyGlyphsAndSettle()
{
    bool prev = ConsoleWait.Quiet;
    try
    {
        ConsoleWait.Quiet = false;
        var tty = new ScriptedWaitIO(redirected: false);
        int n = ConsoleWait.WithWait("fetch", () =>
        {
            Thread.Sleep(50);
            return 3;
        }, tty, TimeSpan.FromMilliseconds(5));
        Assert(n == 3, "action result");
        string joined = string.Concat(tty.Writes);
        Assert(joined.Contains("fetch done", StringComparison.Ordinal), "settle must print fetch done");
        var glyphHits = ConsoleWait.Glyphs.Count(g => joined.Contains(g));
        Assert(glyphHits >= 1, "TTY path must emit at least one spinner glyph");
    }
    finally { ConsoleWait.Quiet = prev; }
}

static void TestFr611ProjectPickListFirstFolder()
{
    var folders = new[] { "SC100", "SC200" };
    var items = ProjectFolderPick.BuildItems(folders);
    // index 0 = customer level; Down once -> first folder; Enter
    var io = new ScriptedPickIO(
        redirected: false,
        keys: new[]
        {
            new ConsoleKeyInfo('\0', ConsoleKey.DownArrow, false, false, false),
            new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false),
        });
    int? picked = ConsolePick.PickList(items, "Pick project:", io);
    Assert(ProjectFolderPick.TryResolve(folders, picked, out string? project, out bool haitchNew), "resolve must succeed");
    Assert(!haitchNew && project == "SC100", $"expected SC100, got project={project} haitch={haitchNew}");
}

static void TestFr812PlanSeat()
{
    string brief = NewSubfolderPlan.BuildPlanBrief("SimonBarnett/rees", "sc", "Replace the pump");
    Assert(brief.Contains(NewSubfolderPlan.PlanMcpUrl, StringComparison.Ordinal), "brief names Plan MCP");
    Assert(brief.Contains("Plan skill DAG", StringComparison.Ordinal), "brief loads Plan skill DAG");
    Assert(brief.Contains("not a generic worker seat", StringComparison.Ordinal), "not a worker seat");
    Assert(!brief.Contains("ask Simon what to work on", StringComparison.Ordinal), "not the generic worker prompt");
    var args = NewSubfolderPlan.GrokAddPlanMcpArgs();
    Assert(args.Contains(NewSubfolderPlan.PlanMcpUrl), "grok mcp add targets plan-mcp.ntsa.uk");
    Assert(args.Contains(NewSubfolderPlan.PlanMcpName), "mcp name is plan");
    Assert(!args.Any(a => a.Contains("worker", StringComparison.OrdinalIgnoreCase)), "argv is not a worker seat");
}

static void TestFr812KindAndPayload()
{
    Assert(NewSubfolderPlan.TryParseKind(" so ", out string so) && so == "SO", "SO");
    Assert(NewSubfolderPlan.TryParseKind("WBS", out string wbs) && wbs == "WBS", "WBS");
    Assert(NewSubfolderPlan.TryParseKind("SC", out string sc) && sc == "SC", "SC");
    Assert(!NewSubfolderPlan.TryParseKind("XX", out _), "reject unknown kind");
    Assert(!NewSubfolderPlan.TryParseKind("", out _), "reject empty kind");
    string src = ReadLauncherProgramSrc();
    int method = src.IndexOf("static int BeginNewSubfolder(", StringComparison.Ordinal);
    Assert(method >= 0, "BeginNewSubfolder missing");
    string window = src.Substring(method, Math.Min(900, src.Length - method));
    Assert(window.Contains("ConsolePick.PickListWithDismiss(NewSubfolderPlan.Kinds, \"Kind:\")", StringComparison.Ordinal),
        "kind is a PickList of SC, SO, and WBS");
    Assert(src.Contains("CustomerRepoSeed.AddFolder", StringComparison.Ordinal),
        "new subfolder is added to the customer repo");
    string json = NewSubfolderPlan.BuildPayload("SimonBarnett/rees", "SC", "Site survey");
    using var doc = JsonDocument.Parse(json);
    Assert(doc.RootElement.GetProperty("action").GetString() == "new_subfolder", "action");
    Assert(doc.RootElement.GetProperty("mode").GetString() == "plan", "mode plan");
    Assert(doc.RootElement.GetProperty("kind").GetString() == "SC", "kind");
    Assert(doc.RootElement.GetProperty("title").GetString() == "Site survey", "title");
    Assert(doc.RootElement.GetProperty("customer").GetString() == "SimonBarnett/rees", "customer");
    Assert(doc.RootElement.GetProperty("plan_mcp").GetString() == NewSubfolderPlan.PlanMcpUrl, "plan_mcp");
    Assert(doc.RootElement.GetProperty("worker_seat").GetBoolean() == false, "worker_seat false");
}

static void TestFr812PostGitcustMock()
{
    string payload = NewSubfolderPlan.BuildPayload("SimonBarnett/rees", "WBS", "Phase 1");
    var handler = new CaptureHandler(System.Net.HttpStatusCode.OK, "{\"ok\":true}");
    var result = NewSubfolderPlan.Post("https://bob.ntsa.uk", payload, handler);
    Assert(result.Ok && result.Status == 200, "mock HTTP OK");
    Assert(result.Url.EndsWith("/bob/v1/gitcust", StringComparison.Ordinal), "gitcust path");
    Assert(handler.Method == HttpMethod.Post, "POST");
    Assert(handler.Body.Contains("\"title\":\"Phase 1\"", StringComparison.Ordinal), "posted title");
    Assert(handler.Body.Contains(NewSubfolderPlan.PlanMcpUrl, StringComparison.Ordinal), "posted plan mcp");
}

static void TestFr611ProjectResolveRows()
{
    var folders = new[] { "SC100", "SO9" };
    Assert(ProjectFolderPick.BuildItems(folders).Count == 4, "customer-level + 2 folders + New");
    Assert(ProjectFolderPick.TryResolve(folders, 0, out string? p0, out bool h0) && p0 is null && !h0, "0 = customer level");
    Assert(ProjectFolderPick.TryResolve(folders, 1, out string? p1, out bool h1) && p1 == "SC100" && !h1, "1 = first folder");
    Assert(ProjectFolderPick.TryResolve(folders, 2, out string? p2, out bool h2) && p2 == "SO9" && !h2, "2 = second folder");
    Assert(ProjectFolderPick.TryResolve(folders, 3, out string? p3, out bool h3) && p3 is null && h3, "3 = New/Haitch");
    Assert(!ProjectFolderPick.TryResolve(folders, null, out _, out _), "null index cancels");
    Assert(!ProjectFolderPick.TryResolve(folders, 99, out _, out _), "out of range cancels");
}

static void TestFr611ProjectRedirectedFirstFolder()
{
    var folders = new[] { "SC100", "SC200" };
    var items = ProjectFolderPick.BuildItems(folders);
    // redirected 1-based: 1=customer level, 2=SC100
    var io = new ScriptedPickIO(redirected: true, lines: new[] { "2" });
    int? picked = ConsolePick.PickList(items, "Pick project:", io);
    Assert(ProjectFolderPick.TryResolve(folders, picked, out string? project, out bool haitchNew), "resolve");
    Assert(project == "SC100" && !haitchNew, $"expected SC100 from redirected 2, got {project}");
}

static void TestFr610CustomerPickListFirstCustomer()
{
    var names = new[] { "rees", "other" };
    var items = CustomerPick.BuildItems(names);
    var io = new ScriptedPickIO(
        redirected: false,
        keys: new[]
        {
            new ConsoleKeyInfo('\0', ConsoleKey.DownArrow, false, false, false),
            new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false),
        });
    int? picked = ConsolePick.PickList(items, "Pick customer:", io);
    Assert(CustomerPick.TryResolve(names, picked, out int customerIndex, out bool haitchNew), "resolve must succeed");
    Assert(!haitchNew && customerIndex == 0 && names[customerIndex] == "rees", $"expected rees, index={customerIndex} haitch={haitchNew}");
}

static void TestFr610CustomerResolveRows()
{
    var names = new[] { "rees", "other" };
    Assert(CustomerPick.BuildItems(names).Count == 4, "General + 2 customers + New");
    Assert(CustomerPick.TryResolve(names, 0, out int i0, out bool h0) && i0 < 0 && !h0, "0 = General");
    Assert(CustomerPick.TryResolve(names, 1, out int i1, out bool h1) && i1 == 0 && !h1, "1 = first customer");
    Assert(CustomerPick.TryResolve(names, 2, out int i2, out bool h2) && i2 == 1 && !h2, "2 = second customer");
    Assert(CustomerPick.TryResolve(names, 3, out int i3, out bool h3) && i3 < 0 && h3, "3 = New/Haitch");
    Assert(!CustomerPick.TryResolve(names, null, out _, out _), "null index cancels");
    Assert(!CustomerPick.TryResolve(names, 99, out _, out _), "out of range cancels");
}

static void TestFr610CustomerRedirectedFirst()
{
    var names = new[] { "rees", "other" };
    var items = CustomerPick.BuildItems(names);
    var io = new ScriptedPickIO(redirected: true, lines: new[] { "2" });
    int? picked = ConsolePick.PickList(items, "Pick customer:", io);
    Assert(CustomerPick.TryResolve(names, picked, out int customerIndex, out bool haitchNew), "resolve");
    Assert(customerIndex == 0 && names[customerIndex] == "rees" && !haitchNew, $"expected rees from redirected 2, index={customerIndex}");
}

static string Fr635FixtureSeveralHosts() => """
{"airc_console_details":[
  {"nick":"host-a_console","channel":"#shop-a","machine":"host-a","domain":"DEV","workgroup":"WG1"},
  {"nick":"host-b_console","channel":"#shop-b","machine":"host-b"}
]}
""";

static void TestFr635ParseSeveralHosts()
{
    var result = AircHostFetch.ParseDigestJson(Fr635FixtureSeveralHosts());
    Assert(result.Ok && result.Hosts.Count == 2, "two hosts");
    Assert(result.Hosts[0].Machine == "host-a" && result.Hosts[0].Channel == "#shop-a", "host-a row");
    Assert(result.Hosts[0].DomainWorkgroup == "DEV\\WG1", "domain\\workgroup when reported");
    Assert(result.Hosts[1].Machine == "host-b" && result.Hosts[1].DomainWorkgroup is null, "host-b without domain");
    var items = AircHostPick.BuildItems(result.Hosts);
    Assert(items[0].Contains("host-a", StringComparison.Ordinal) && items[0].Contains("#shop-a", StringComparison.Ordinal), "display row");
    Assert(items[0].Contains("DEV\\WG1", StringComparison.Ordinal), "display includes domain");
}

static void TestFr635EmptyRosterMessage()
{
    var lines = new List<string>();
    int code = AircSlashCommand.Run(
        fetch: () => new AircHostFetchResult(true, Array.Empty<AircHost>(), ""),
        waitIo: new ScriptedWaitIO(redirected: true),
        writeLine: lines.Add);
    Assert(code == 0, "empty roster exit 0");
    Assert(lines.Any(l => l.Contains(AircSlashCommand.EmptyMessage, StringComparison.Ordinal)), "empty message");
}

static void TestFr635UnreachableRoster()
{
    var lines = new List<string>();
    int code = AircSlashCommand.Run(
        fetch: () => new AircHostFetchResult(false, Array.Empty<AircHost>(), "IRC roster unreachable (timeout). Retry with /airc when bob digest or IRC is back."),
        waitIo: new ScriptedWaitIO(redirected: true),
        writeLine: lines.Add);
    Assert(code == 2, "unreachable exit 2");
    Assert(lines.Any(l => l.Contains("Retry with /airc", StringComparison.Ordinal)), "retry hint");
}

static void TestFr635PickListSelectsAndSaves()
{
    var hosts = AircHostFetch.ParseDigestJson(Fr635FixtureSeveralHosts()).Hosts;
    AircHost? saved = null;
    var pick = new ScriptedPickIO(
        redirected: false,
        keys: new[]
        {
            new ConsoleKeyInfo('\0', ConsoleKey.DownArrow, false, false, false),
            new ConsoleKeyInfo('\r', ConsoleKey.Enter, false, false, false),
        });
    int code = AircSlashCommand.Run(
        fetch: () => new AircHostFetchResult(true, hosts, ""),
        pickIo: pick,
        waitIo: new ScriptedWaitIO(redirected: true),
        save: h => saved = h,
        writeLine: _ => { });
    Assert(code == 0, "select exit 0");
    Assert(saved is not null && saved.Value.Machine == "host-b", $"Down+Enter should pick host-b, got {saved?.Machine}");
}

static void TestFr635RedirectedAndEsc()
{
    var hosts = AircHostFetch.ParseDigestJson(Fr635FixtureSeveralHosts()).Hosts;
    AircHost? saved = null;
    var redirected = new ScriptedPickIO(redirected: true, lines: new[] { "1" });
    int code = AircSlashCommand.Run(
        fetch: () => new AircHostFetchResult(true, hosts, ""),
        pickIo: redirected,
        waitIo: new ScriptedWaitIO(redirected: true),
        save: h => saved = h,
        writeLine: _ => { });
    Assert(code == 0 && saved is not null && saved.Value.Machine == "host-a", "redirected 1 selects first host");

    saved = null;
    var lines = new List<string>();
    var esc = new ScriptedPickIO(
        redirected: false,
        keys: new[] { new ConsoleKeyInfo('\0', ConsoleKey.Escape, false, false, false) });
    code = AircSlashCommand.Run(
        fetch: () => new AircHostFetchResult(true, hosts, ""),
        pickIo: esc,
        waitIo: new ScriptedWaitIO(redirected: true),
        save: h => saved = h,
        writeLine: lines.Add);
    Assert(code == 0 && saved is null, "Esc cancels without save");
    Assert(lines.Any(l => l.Contains(AircSlashCommand.CancelMessage, StringComparison.Ordinal)), "cancel message");
}

static void TestFr635ProgramWiresSlash()
{
    string? path = FindLauncherProgramPath();
    Assert(path is not null, "Program.cs missing");
    string src = File.ReadAllText(path!);
    Assert(src.Contains("\"/airc\"", StringComparison.Ordinal) && src.Contains("AircSlashCommand.Run", StringComparison.Ordinal),
        "/airc must call AircSlashCommand.Run");
    Assert(src.Contains("ConsolePick.PickList", StringComparison.Ordinal) ||
        File.ReadAllText(Path.Combine(Path.GetDirectoryName(path!)!, "AircSlashCommand.cs")).Contains("ConsolePick.PickList", StringComparison.Ordinal),
        "PickList reused not copied");
}

static string? FindLauncherProgramPath()
{
    string[] candidates =
    {
        Path.GetFullPath(Path.Combine("..", "launcher", "Program.cs")),
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "launcher", "Program.cs")),
        Path.GetFullPath("launcher/Program.cs"),
    };
    return candidates.FirstOrDefault(File.Exists);
}

static string ReadLauncherProgramSrc()
{
    string? path = FindLauncherProgramPath();
    Assert(path is not null, "launcher/Program.cs not found");
    return File.ReadAllText(path!);
}

static void TestFr810LoginBeforeCustomerPick()
{
    string src = ReadLauncherProgramSrc();
    int bind = src.IndexOf("MedatechErpLogin.Bind(", StringComparison.Ordinal);
    int pick = src.IndexOf("\"Pick customer:\"", StringComparison.Ordinal);
    Assert(bind >= 0, "MedatechErpLogin.Bind missing");
    Assert(pick > bind, "Pick customer must come after Medatech ERP login bind");
}

static void TestFr675NoDuplicateCustomerList()
{
    // FR #675: Si — do not print the numbered topic dump then Pick customer again.
    // Keep the dump for --list only; interactive path goes straight to PickList.
    string src = ReadLauncherProgramSrc();
    int section = src.IndexOf("Customers from /bob/v1/gitcust", StringComparison.Ordinal);
    Assert(section >= 0, "customer section missing");
    int pick = src.IndexOf("Pick customer:", section, StringComparison.Ordinal);
    Assert(pick > section, "Pick customer missing after topic header");
    string block = src.Substring(section, pick - section);
    Assert(block.Contains("if (ListOnly)", StringComparison.Ordinal)
        || block.Contains("if(ListOnly)", StringComparison.Ordinal),
        "numbered customer dump must be gated on ListOnly before Pick customer");
    Assert(block.Contains("(not cloned yet)", StringComparison.Ordinal),
        "--list dump still shows clone status");
}

static void TestFr615ListCustomersUsesWithWait()
{
    string src = ReadLauncherProgramSrc();
    int method = src.IndexOf("static List<Customer> ListCustomers(", StringComparison.Ordinal);
    Assert(method >= 0, "ListCustomers method missing");
    string window = src.Substring(method, Math.Min(4500, src.Length - method));
    int wait = window.IndexOf("ConsoleWait.WithWait", StringComparison.Ordinal);
    int capture = window.IndexOf("GitcustCatalog.TryLoad", StringComparison.Ordinal);
    Assert(wait >= 0, "ListCustomers must wrap with ConsoleWait.WithWait");
    Assert(capture > wait, "gitcust GET must run inside WithWait");
    Assert(window.Contains("customers", StringComparison.OrdinalIgnoreCase) || window.Contains("\"customer", StringComparison.OrdinalIgnoreCase),
        "WithWait label should mention customers");
}

static void TestFr615ListCustomersFailurePathPin()
{
    string src = ReadLauncherProgramSrc();
    int method = src.IndexOf("static List<Customer> ListCustomers(", StringComparison.Ordinal);
    Assert(method >= 0, "ListCustomers method missing");
    string window = src.Substring(method, Math.Min(4500, src.Length - method));
    Assert(window.Contains("gitcust failed", StringComparison.Ordinal), "failure must Err with gitcust failed");
    Assert(window.Contains("return new()", StringComparison.Ordinal) || window.Contains("return new List", StringComparison.Ordinal),
        "failure must return empty list");
    Assert(src.Contains("ListCustomers(", StringComparison.Ordinal), "--list / interactive still call ListCustomers");
}

static void TestFr642ListCustomersFailThrowsForSettle()
{
    string src = ReadLauncherProgramSrc();
    int method = src.IndexOf("static List<Customer> ListCustomers(", StringComparison.Ordinal);
    Assert(method >= 0, "ListCustomers method missing");
    string window = src.Substring(method, Math.Min(4500, src.Length - method));
    int wait = window.IndexOf("ConsoleWait.WithWait", StringComparison.Ordinal);
    int err = window.IndexOf("Err(\"gitcust failed", StringComparison.Ordinal);
    int thr = window.IndexOf("throw new InvalidOperationException", StringComparison.Ordinal);
    Assert(wait >= 0 && err > wait && thr > err, "Err then throw must run inside WithWait so settle skips done");
    Assert(window.Contains("catch (InvalidOperationException)", StringComparison.Ordinal), "catch outside WithWait returns empty");
}

static void TestFr793CustomerCacheTtl()
{
    var now = new DateTime(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);
    var rows = new List<CustomerCacheRow>
    {
        new("rees", "SimonBarnett/rees", "main", "demo"),
    };
    string json = CustomerListCache.BuildJson("priority-customer", now.AddMinutes(-5), rows);
    string path = Path.Combine(Path.GetTempPath(), "priority-agent-fr793-" + Guid.NewGuid().ToString("N") + ".json");
    File.WriteAllText(path, json);
    Assert(CustomerListCache.TryLoad(path, "priority-customer", now, TimeSpan.FromMinutes(30), out var loaded, out var age),
        "fresh cache must load");
    Assert(loaded.Count == 1 && loaded[0].Name == "rees", "row round-trip");
    Assert(age.TotalMinutes >= 4.9 && age.TotalMinutes <= 5.1, "age ~5m");
    Assert(!CustomerListCache.TryLoad(path, "priority-customer", now.AddMinutes(40), TimeSpan.FromMinutes(30), out _, out _),
        "stale cache must miss");
    Assert(!CustomerListCache.TryLoad(path, "other-topic", now, TimeSpan.FromMinutes(30), out _, out _),
        "wrong topic must miss");
    Assert(CustomerListCache.ResolveTtl(null) == TimeSpan.FromMinutes(30), "default TTL 30m");
}

static void TestFr810GitcustParse()
{
    string json = """
        {"customers":[{"name":"rees","path":"rees","tasks":[
          {"kind":"sc","title":"SC263182","path":"rees/SC263182"},
          {"kind":"wbs","title":"Usage","path":"rees/120-UsageAv"}
        ]}]}
        """;
    var snap = GitcustCatalog.Parse(json);
    Assert(snap.Customers.Count == 1 && snap.Customers[0].FullName == "SimonBarnett/rees", "customer from catalog");
    var folders = GitcustCatalog.Folders(snap, "rees");
    Assert(folders.Count == 2 && folders[0] == "120-UsageAv" && folders[1] == "SC263182", "folder names, not titles");
    Assert(snap.Tasks.Any(t => t.Folder == "120-UsageAv" && t.Title == "Usage" && t.Kind == "wbs"), "wbs free-text title kept");
    string src = ReadLauncherProgramSrc();
    int method = src.IndexOf("static List<Customer> ListCustomers(bool forceRefresh", StringComparison.Ordinal);
    Assert(method >= 0, "ListCustomers present");
    string window = src.Substring(method, Math.Min(1800, src.Length - method));
    int git = window.IndexOf("GitcustCatalog.TryLoad", StringComparison.Ordinal);
    Assert(git >= 0 && !window.Contains("gh api", StringComparison.Ordinal), "gitcust only, no gh api fallback");
}

static void TestFr1164GitcustReposFullName()
{
    string json = """
        {"customers":[{"name":"merley paper converters limited","repos":["SimonBarnett/merley-paper-converters-limited"],"tasks":[]}]}
        """;
    var snap = GitcustCatalog.Parse(json);
    Assert(snap.Customers.Count == 1, "one customer");
    Assert(snap.Customers[0].Name == "merley paper converters limited", "display name unchanged");
    Assert(snap.Customers[0].FullName == "SimonBarnett/merley-paper-converters-limited", "clone from repos[0]");
    string fallback = """{"customers":[{"name":"rees","tasks":[]}]}""";
    var snap2 = GitcustCatalog.Parse(fallback);
    Assert(snap2.Customers[0].FullName == "SimonBarnett/rees", "no repos falls back to SimonBarnett/name");
}

static void TestFr793DeferAndRefreshWired()
{
    string src = ReadLauncherProgramSrc();
    Assert(src.Contains("skip ListCustomers (--general)", StringComparison.Ordinal), "--general skips scan");
    Assert(src.Contains("case \"--refresh-customers\": RefreshCustomers = true;", StringComparison.Ordinal),
        "--refresh-customers flag");
    Assert(src.Contains("GitcustCatalog.TryLoad", StringComparison.Ordinal), "live list is /gitcust");
    Assert(!src.Contains("not in customer cache; refreshing from gh", StringComparison.Ordinal),
        "customer miss does not refresh from gh");
    int method = src.IndexOf("static List<Customer> ListCustomers(bool forceRefresh", StringComparison.Ordinal);
    Assert(method >= 0, "ListCustomers(forceRefresh) signature");
    string readme = File.ReadAllText(Path.Combine(Path.GetDirectoryName(ReadLauncherProgramPath())!, "README.md"));
    Assert(readme.Contains("customers-topic-cache.json", StringComparison.Ordinal)
        && readme.Contains("PRIORITY_AGENT_CUSTOMERS_TTL_MIN", StringComparison.Ordinal),
        "README documents cache");
}

static string NewTemp()
{
    string path = Path.Combine(Path.GetTempPath(), "priority-agent-tests-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(path);
    return path;
}

static void DeleteTempDirectory(string path)
{
    try
    {
        if (!Directory.Exists(path)) return;
        foreach (string file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
        {
            try { File.SetAttributes(file, File.GetAttributes(file) & ~FileAttributes.ReadOnly); }
            catch (Exception ex) { Console.Error.WriteLine($"WARN cleanup attributes for {file}: {ex.Message}"); }
        }
        foreach (string directory in Directory.EnumerateDirectories(path, "*", SearchOption.AllDirectories))
        {
            try { File.SetAttributes(directory, File.GetAttributes(directory) & ~FileAttributes.ReadOnly); }
            catch (Exception ex) { Console.Error.WriteLine($"WARN cleanup attributes for {directory}: {ex.Message}"); }
        }
        Directory.Delete(path, true);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"WARN cleanup {path}: {ex.Message}");
    }
}

static void TestFr813PlanMcpPath()
{
    Assert(PlanSkillDagMcp.PlanMcpUrl.Contains("plan-mcp.ntsa.uk", StringComparison.Ordinal), "plan url");
    Assert(PlanSkillDagMcp.UsesPlanMcp(PlanSkillDagMcp.PlanMcpUrl, planMode: true), "plan mode + mcp");
    Assert(!PlanSkillDagMcp.UsesPlanMcp(PlanSkillDagMcp.PlanMcpUrl, planMode: false), "plan mode off");
}

static void TestFr813CredManEnterReuse()
{
    var d = MedatechCredManSession.Resolve("MEDATECH", typedUsername: null, enteredEmptyAtUsernamePrompt: true, hasStoredPassword: true);
    Assert(d.Ok && d.Username == "MEDATECH" && !d.ShouldPromptPassword, "Enter reuses stored");
}

static void TestFr813CredManTypedPassword()
{
    var d = MedatechCredManSession.Resolve("MEDATECH", typedUsername: "OTHER", enteredEmptyAtUsernamePrompt: false, hasStoredPassword: true);
    Assert(d.Ok && d.ShouldPromptPassword, "typed username asks password");
    Assert(MedatechCredManSession.PasswordPromptMasked().Contains('*'), "masked prompt");
}

static void TestFr813ODataActiveRowsOnly()
{
    string fixture = Path.Combine(AppContext.BaseDirectory, "fixtures", "fr813-odata-connections.json");
    using var doc = JsonDocument.Parse(File.ReadAllText(fixture));
  var active = ODataCustomerConnections.ActiveRowsFromCustomerPayload(doc.RootElement);
    Assert(active.Count == 2, "expected 2 active rows, got " + active.Count);
    Assert(active.All(r => ODataCustomerConnections.IsActiveRow(r)), "all active");
}

static void TestFr813ConnectionsCreateDir()
{
    string root = NewTemp();
    try
    {
        string dir = Path.Combine(root, "pw");
        var writer = new CustomerConnectionsPasswordFile(dir, "demo");
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "fr813-odata-connections.json"));
        using var doc = JsonDocument.Parse(json);
        var result = writer.WriteFromOData(doc.RootElement);
        Assert(Directory.Exists(dir), "passwords dir created");
        Assert(File.Exists(result.Path), "connections file");
        string text = File.ReadAllText(result.Path);
        Assert(text.Contains("web", StringComparison.Ordinal) && !text.Contains("retired", StringComparison.Ordinal), "inactive skipped");
        Assert(!text.Contains("FAKE_SECRET_2"), "inactive secret not written");
    }
    finally { DeleteTempDirectory(root); }
}

static void TestFr813SessionAircAppend()
{
    string root = NewTemp();
    try
    {
        var writer = new CustomerConnectionsPasswordFile(Path.Combine(root, "pw"), "demo");
        writer.WriteFromOData(JsonDocument.Parse("""{"ZEMG_CUSTCONECT_SUBFORM":[]}""").RootElement);
        writer.AppendSessionRoute("airc", new Dictionary<string, string> { ["console"] = "demo_console" });
        string text = File.ReadAllText(writer.FilePath);
        Assert(text.Contains("[session-airc]", StringComparison.Ordinal), "session block");
        Assert(text.Contains("demo_console", StringComparison.Ordinal), "airc host");
    }
    finally { DeleteTempDirectory(root); }
}

static void TestFr813DualPostOrder()
{
    var audit = new List<GitcustPostRecord>();
    var posts = new List<string>();
    var handler = new Fr813GitcustHandler(posts);
    var client = new GitcustClient(new HttpClient(handler), endpoint: "https://bob.ntsa.uk/bob/v1/gitcust");
    string root = NewTemp();
    string? passPrev = Environment.GetEnvironmentVariable("PRIORITY_AGENT_TEST_MEDATECH_PASSWORD");
    Environment.SetEnvironmentVariable("PRIORITY_AGENT_TEST_MEDATECH_PASSWORD", "stored");
    try
    {
        var answers = new Queue<string>(new[] { "1001", "acme", "SC263999", "Initial SC" });
        var prevSeed = CustomerRepoTool.Implementation;
        CustomerRepoTool.Implementation = (_, _, _) => 0;
        try
        {
            int rc = NewCustomerGitcustFlow.Run(new NewCustomerGitcustFlow.RunContext
            {
                PasswordsDir = Path.Combine(root, "pw"),
                Owner = "SimonBarnett",
                Topic = "priority-customer",
                Ask = _ => answers.Dequeue(),
                Info = _ => { },
                Err = _ => { },
                Gitcust = client,
                PlanMcpUrl = PlanSkillDagMcp.PlanMcpUrl,
                PlanMode = true,
                LastMedatechUsername = "MEDATECH",
                HasStoredMedatechPassword = true,
                PostAudit = audit,
                FetchODataCustomerJson = (_, _) => Task.FromResult(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "fr813-odata-connections.json"))),
            });
            Assert(rc == 0, "flow exit 0");
            Assert(posts[1].Contains("\"task\"", StringComparison.Ordinal) && posts[1].Contains("acme/SC263999", StringComparison.Ordinal),
                "subfolder POST is a nested task");
            Assert(audit.Count == 2, "two posts");
            Assert(audit[0].Order == 1 && audit[0].Label == "customer", "customer first");
            Assert(audit[1].Order == 2 && audit[1].Label == "subfolder", "subfolder second");
            Assert(posts.Count == 2, "handler saw 2");
        }
        finally
        {
            CustomerRepoTool.Implementation = prevSeed;
        }
    }
    finally
    {
        Environment.SetEnvironmentVariable("PRIORITY_AGENT_TEST_MEDATECH_PASSWORD", passPrev);
        DeleteTempDirectory(root);
    }
}

static void TestFr813GitcustLogRedaction()
{
    string redacted = GitcustRedaction.RedactPostBodyForLog("""{"customer":"x","password":"hunter2","token":"abc"}""");
    Assert(redacted.Contains("***") && !redacted.Contains("hunter2"), redacted);
}

static void TestFr813ProgramWiresGitcust()
{
    string src = ReadLauncherProgram();
    Assert(src.Contains("NewCustomerGitcustFlow.Run", StringComparison.Ordinal), "Program calls gitcust flow");
    int haitch = src.IndexOf("if (haitchNew)", StringComparison.Ordinal);
    Assert(haitch >= 0, "new-customer pick");
    string haitchWindow = src.Substring(haitch, Math.Min(2200, src.Length - haitch));
    Assert(haitchWindow.Contains("PlanMode = true", StringComparison.Ordinal),
        "picking New customer is Plan mode");
    Assert(haitchWindow.Contains("CreatedFolder", StringComparison.Ordinal),
        "new customer opens the created job");
    Assert(!haitchWindow.Contains("return gitcustRc == 0 ? 0", StringComparison.Ordinal),
        "new customer does not exit before the agent");
    Assert(ODataAllowlist.WebUrl == "https://priority.medatecherp.co.uk", ODataAllowlist.WebUrl);
    Assert(ODataAllowlist.Company == "live", ODataAllowlist.Company);
    string? flowPath = FindRepoFilePath("launcher", "NewCustomerGitcustFlow.cs");
    Assert(flowPath is not null, "flow source");
    string flow = File.ReadAllText(flowPath!);
    Assert(!flow.Contains("OData company code", StringComparison.Ordinal), "company is config");
    Assert(!flow.Contains("FormatUsernamePrompt", StringComparison.Ordinal), "new customer does not ask for login again");
    Assert(src.Contains("OData \" + ODataAllowlist.WebUrl", StringComparison.Ordinal)
        && src.IndexOf("askLogin:", StringComparison.Ordinal) < src.IndexOf("OData \" + ODataAllowlist.WebUrl", StringComparison.Ordinal)
        && src.IndexOf("OData \" + ODataAllowlist.WebUrl", StringComparison.Ordinal) < src.IndexOf("Customers from /bob/v1/gitcust", StringComparison.Ordinal),
        "OData check is after the first login and before customers");
    Assert(src.Contains("FR #813", StringComparison.Ordinal), "Program cites FR #813");
}

static void TestFr815CustomerSetupCastIronPost()
{
    string? skill = FindCustomerSetupSkillPath();
    Assert(skill is not null, "priority-customer-setup SKILL.md not found");
    string text = File.ReadAllText(skill);
    Assert(text.Contains("CAST IRON - POST `/gitcust` before done", StringComparison.Ordinal), "CAST IRON heading");
    Assert(text.Contains("POST before completion", StringComparison.OrdinalIgnoreCase), "POST before completion");
    Assert(text.Contains("plan-mcp.ntsa.uk/mcp", StringComparison.Ordinal), "Plan MCP");
    Assert(text.Contains("Enter alone", StringComparison.OrdinalIgnoreCase), "CredMan Enter");
    Assert(text.Contains("credmanUserLogin", StringComparison.Ordinal), "session CredMan hours");
    Assert(text.Contains("active", StringComparison.OrdinalIgnoreCase) && text.Contains(@"C:\passwords", StringComparison.Ordinal), "passwords active rows");
}

static void TestFr815CustomerSetupCatalogSync()
{
    string? skill = FindCustomerSetupSkillPath();
    Assert(skill is not null, "skill path");
    string catalog = Path.Combine(Path.GetDirectoryName(skill)!, "..", "..", "..", "v2", "apps", "mcp-catalog", "catalog", "priority-customer-setup", "SKILL.md");
    catalog = Path.GetFullPath(catalog);
    Assert(File.Exists(catalog), "catalog skill missing: " + catalog);
    Assert(File.ReadAllText(catalog) == File.ReadAllText(skill), "catalog must match .grok skill");
}

static string? FindCustomerSetupSkillPath()
{
    string? dir = Path.GetDirectoryName(ReadLauncherProgramPath());
    for (int i = 0; i < 8 && dir is not null; i++, dir = Path.GetDirectoryName(dir))
    {
        string path = Path.Combine(dir, ".grok", "skills", "priority-customer-setup", "SKILL.md");
        if (File.Exists(path))
            return path;
    }
    return null;
}

static void TestFr816ReadmeGitcustDocs()
{
    string? path = FindRepoReadmePath();
    Assert(path is not null, "launcher/README.md not found");
    string text = File.ReadAllText(path);
    Assert(text.Contains("Bob `/gitcust` client", StringComparison.Ordinal), "gitcust section");
    Assert(text.Contains("plan-mcp.ntsa.uk/mcp", StringComparison.Ordinal), "Plan MCP");
    Assert(text.Contains("bobiverse#9980", StringComparison.Ordinal) && text.Contains("bobiverse#9981", StringComparison.Ordinal), "parent digests");
    Assert(text.Contains("dual POST", StringComparison.OrdinalIgnoreCase), "dual POST");
}

static void TestFr816UatLogGitcust()
{
    string? uat = FindRepoFilePath("docs", "UAT-LOG.md");
    Assert(uat is not null, "UAT-LOG.md");
    string text = File.ReadAllText(uat);
    Assert(text.Contains("FR #816", StringComparison.Ordinal), "FR #816 slice");
    foreach (string row in new[] { "GC-1", "GC-2", "GC-3", "GC-4", "GC-5", "GC-6" })
        Assert(text.Contains(row, StringComparison.Ordinal), "missing " + row);
}

static void TestFr928CredentialHandoffGuards()
{
    Assert(CredentialHandoffGuards.SkipODataLoginPrecheck(false) == false, "normal path runs OData");
    Assert(CredentialHandoffGuards.SkipODataLoginPrecheck(true) == true, "handoff skips OData");
    Assert(CredentialHandoffGuards.AllowNewCustomerGitcust(false), "normal path allows gitcust");
    Assert(!CredentialHandoffGuards.AllowNewCustomerGitcust(true), "handoff blocks gitcust");
}

static void TestFr953ODataDefaultTimeout()
{
    Assert(ODataCustomerFetcher.DefaultTimeoutSeconds == 60, "default OData timeout");
    string? fetcherPath = FindRepoFilePath("launcher", "ODataCustomerFetcher.cs");
    Assert(fetcherPath is not null, "ODataCustomerFetcher.cs");
    string text = File.ReadAllText(fetcherPath!);
    Assert(text.Contains("PRIORITY_AGENT_ODATA_TIMEOUT_SEC", StringComparison.Ordinal), "documents env");
    Assert(!text.Contains("FromSeconds(20)", StringComparison.Ordinal), "removed 20s default");
}

static void TestFr953ODataTimeoutDetection()
{
    var ex = new TaskCanceledException(
        "The request was canceled due to the configured HttpClient.Timeout of 20 seconds elapsing.");
    Assert(ODataCustomerFetcher.IsTimeoutFailure(ex), "HttpClient timeout message");
    Assert(!ODataCustomerFetcher.IsTimeoutFailure(new InvalidOperationException("not allowed")),
        "other errors are not timeouts");
}

static void TestFr953ProgramODataRetryPick()
{
    string src = ReadLauncherProgram();
    Assert(src.Contains("odataPrecheck:", StringComparison.Ordinal), "retry loop label");
    Assert(src.Contains("OData timed out:", StringComparison.Ordinal), "timeout prompt");
    Assert(src.Contains("\"Retry\", \"Cancel\"", StringComparison.Ordinal), "retry/cancel choices");
    Assert(src.Contains("ODataCustomerFetcher.IsTimeoutFailure", StringComparison.Ordinal), "timeout gate");
    Assert(src.Contains("FR #953", StringComparison.Ordinal), "cites FR #953");
    Assert(src.Contains("loginAttemptsBeforeChoose = 12", StringComparison.Ordinal), "minute of 5s tries");
    int precheck = src.IndexOf("odataPrecheck:", StringComparison.Ordinal);
    int afterPrecheck = src.IndexOf("[2] Customers", precheck, StringComparison.Ordinal);
    string precheckBody = src.Substring(precheck, afterPrecheck - precheck);
    Assert(precheckBody.Contains("WriteODataStatus", StringComparison.Ordinal), "one overwriting connection line");
    Assert(precheckBody.Contains("\\r", StringComparison.Ordinal) || src.Contains("Console.Write(\"\\r\"", StringComparison.Ordinal),
        "connection status overwrites with carriage return");
    Assert(precheckBody.Contains("ConsoleWait.Glyphs", StringComparison.Ordinal), "spinner on the connection line");
    Assert(!precheckBody.Contains("Info(\"OData GET ", StringComparison.Ordinal), "no new console line per GET");
    Assert(!precheckBody.Contains("Err(\"OData timed out", StringComparison.Ordinal), "timeouts stay on the one line");
    Assert(!precheckBody.Contains("CancellationTokenSource(TimeSpan", StringComparison.Ordinal), "no extra cancel on the login GET");
    Assert(precheckBody.Contains("OData connected HTTP 200", StringComparison.Ordinal), "prints a successful connection");
    Assert(src.Contains("elapsed_ms ", StringComparison.Ordinal), "elapsed log");
    Assert(src.Contains("CompanyServiceUrl", StringComparison.Ordinal), "check url");
}

static void TestFr928ProgramWiresCredentialHandoff()
{
    string src = ReadLauncherProgram();
    Assert(src.Contains("case \"--credential-handoff\":", StringComparison.Ordinal), "--credential-handoff flag");
    Assert(src.Contains("CredentialHandoffOnly = true", StringComparison.Ordinal), "sets handoff flag");
    Assert(src.Contains("CredentialHandoffGuards.SkipODataLoginPrecheck(CredentialHandoffOnly)", StringComparison.Ordinal),
        "OData gate uses guards");
    Assert(src.Contains("credential-handoff: OData login precheck skipped", StringComparison.Ordinal), "handoff info line");
    int haitch = src.IndexOf("if (haitchNew)", StringComparison.Ordinal);
    Assert(haitch >= 0, "new-customer pick");
    string haitchWindow = src.Substring(haitch, Math.Min(800, src.Length - haitch));
    Assert(haitchWindow.Contains("CredentialHandoffGuards.AllowNewCustomerGitcust", StringComparison.Ordinal),
        "gitcust blocked in handoff");
    Assert(src.Contains("FR #928", StringComparison.Ordinal) || src.Contains("credential-handoff", StringComparison.Ordinal),
        "documents handoff mode");
    string? odataPath = FindRepoFilePath("launcher", "ODataCustomerFetcher.cs");
    Assert(odataPath is not null, "ODataCustomerFetcher");
    int odataStart = src.IndexOf("var loginFetcher = new ODataCustomerFetcher(", StringComparison.Ordinal);
    Assert(odataStart >= 0, "login OData fetcher");
    int odataGate = src.IndexOf("CredentialHandoffGuards.SkipODataLoginPrecheck", StringComparison.Ordinal);
    Assert(odataGate >= 0 && odataGate < odataStart, "OData fetcher is behind handoff gate");
}

static void TestFr929AgentRulesMedatechWorkPath()
{
    string? rules = FindRepoFilePath("launcher", "agent-rules.md");
    Assert(rules is not null, "agent-rules.md");
    string text = File.ReadAllText(rules);
    Assert(text.Contains("Get-MedatechWork.ps1", StringComparison.Ordinal), "points agents at script");
    Assert(text.Contains("--credential-handoff", StringComparison.Ordinal), "handoff path");
    Assert(text.Contains("ODataCustomerFetcher", StringComparison.Ordinal), "names launcher OData client to avoid");
    string? pytest = FindRepoFilePath("tests", "test_fr929_odata_session_agent.py");
    Assert(pytest is not null, "test_fr929_odata_session_agent.py");
}

static void TestFr928NoFixturePasswordInLoginSources()
{
    const string fixturePass = "PRIORITY_AGENT_TEST_MEDATECH_PASSWORD";
    foreach (string name in new[] { "MedatechErpLogin.cs", "CredManStore.cs", "Program.cs" })
    {
        string? path = FindRepoFilePath("launcher", name);
        Assert(path is not null, name);
        string text = File.ReadAllText(path!);
        Assert(!Regex.IsMatch(text, @"Info\s*\([^)]*password", RegexOptions.IgnoreCase),
            name + " must not Info-log password");
        Assert(!text.Contains("Console.WriteLine(" + fixturePass, StringComparison.Ordinal),
            name + " must not echo test password env");
    }
}

static void TestFr930CustomerRepoToolStub()
{
    int createCalls = 0;
    var prev = CustomerRepoTool.Implementation;
    try
    {
        CustomerRepoTool.Implementation = (req, _, _) =>
        {
            Assert(req.Topic == "priority-customer", "topic");
            Assert(req.Owner == "SimonBarnett", "owner");
            Assert(req.Folder == "SC263001", "folder");
            if (createCalls == 0)
            {
                createCalls++;
                return 0;
            }
            return 0;
        };
        var request = new CustomerRepoSeed.Request(
            "SimonBarnett", "acme", "priority-customer", "SC263001", "Seed", "1001", "live");
        Assert(CustomerRepoTool.CreateCustomerRepo(request, _ => { }, _ => { }) == 0, "first");
        Assert(CustomerRepoTool.CreateCustomerRepo(request, _ => { }, _ => { }) == 0, "second");
        Assert(createCalls == 1, "exactly one create path");
    }
    finally
    {
        CustomerRepoTool.Implementation = prev;
    }
}

static void TestFr931SalesOrderRequiresSoPrefix()
{
    var err = new List<string>();
    using var sw = new StringWriter();
    Assert(MedatechWorkTool.ReadSalesOrder("SC263001", sw, err.Add) == 2, "SC rejected");
    Assert(err.Count > 0, "error");
    var prev = MedatechWorkTool.Implementation;
    try
    {
        MedatechWorkTool.Implementation = _ => new MedatechWorkTool.InvokeResult(0, "{\"ok\":true,\"kind\":\"SO\"}", "");
        err.Clear();
        sw.GetStringBuilder().Clear();
        Assert(MedatechWorkTool.ReadSalesOrder("SO260184", sw, err.Add) == 0, "SO ok");
        Assert(sw.ToString().Contains("\"ok\"", StringComparison.Ordinal), "json");
    }
    finally
    {
        MedatechWorkTool.Implementation = prev;
    }
}

static void TestFr931MissingOrderNotSuccess()
{
    var prev = MedatechWorkTool.Implementation;
    try
    {
        MedatechWorkTool.Implementation = _ => new MedatechWorkTool.InvokeResult(3, "", "Sales order SO9 was not found.");
        using var sw = new StringWriter();
        var err = new List<string>();
        int rc = MedatechWorkTool.ReadSalesOrder("SO9", sw, err.Add);
        Assert(rc == 3, "exit 3");
        Assert(sw.ToString().Length == 0, "no stdout success");
    }
    finally
    {
        MedatechWorkTool.Implementation = prev;
    }
}

static void TestFr931ProgramExposesReadSalesOrderTool()
{
    string src = ReadLauncherProgram();
    Assert(src.Contains("read-sales-order", StringComparison.Ordinal), "tool name");
    Assert(src.Contains("MedatechWorkToolCli", StringComparison.Ordinal), "cli");
    string? script = FindRepoFilePath("tools", "Get-MedatechWork.ps1");
    Assert(script is not null, "Get-MedatechWork.ps1");
}

static void TestFr930LauncherCreatesCustomerRepo()
{
    string? flowPath = FindRepoFilePath("launcher", "NewCustomerGitcustFlow.cs");
    Assert(flowPath is not null, "flow");
    string flow = File.ReadAllText(flowPath!);
    Assert(flow.Contains("CustomerRepoTool.CreateCustomerRepo", StringComparison.Ordinal),
        "new-customer flow creates the GitHub repo after gitcust");
    Assert(!flow.Contains("New-PriorityCustomerRepo.ps1", StringComparison.Ordinal),
        "new-customer flow must not exit on a tool hint alone");
    var posts = new List<string>();
    var handler = new Fr813GitcustHandler(posts);
    var client = new GitcustClient(new HttpClient(handler), endpoint: "https://bob.ntsa.uk/bob/v1/gitcust");
    string root = NewTemp();
    string? passPrev = Environment.GetEnvironmentVariable("PRIORITY_AGENT_TEST_MEDATECH_PASSWORD");
    Environment.SetEnvironmentVariable("PRIORITY_AGENT_TEST_MEDATECH_PASSWORD", "stored");
    int seedCalls = 0;
    CustomerRepoSeed.Request? seen = null;
    var prevSeed = CustomerRepoTool.Implementation;
    try
    {
        CustomerRepoTool.Implementation = (req, _, _) =>
        {
            seedCalls++;
            seen = req;
            return 0;
        };
        var answers = new Queue<string>(new[] { "C000072", "medatech", "A4000007", "A4000007" });
        int rc = NewCustomerGitcustFlow.Run(new NewCustomerGitcustFlow.RunContext
        {
            PasswordsDir = Path.Combine(root, "pw"),
            Owner = "SimonBarnett",
            Topic = "priority-customer",
            Ask = _ => answers.Dequeue(),
            Info = _ => { },
            Err = _ => { },
            Gitcust = client,
            PlanMcpUrl = PlanSkillDagMcp.PlanMcpUrl,
            PlanMode = true,
            LastMedatechUsername = "MEDATECH",
            HasStoredMedatechPassword = true,
            FetchODataCustomerJson = (_, _) => Task.FromResult(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "fr813-odata-connections.json"))),
        });
        Assert(rc == 0, "flow exit 0");
        Assert(seedCalls == 1, "one CreateCustomerRepo call");
        Assert(seen is not null && seen.CustomerKey == "medatech" && seen.Folder == "A4000007", "seed request");
        Assert(posts.Count == 2, "dual POST still ran");
    }
    finally
    {
        CustomerRepoTool.Implementation = prevSeed;
        Environment.SetEnvironmentVariable("PRIORITY_AGENT_TEST_MEDATECH_PASSWORD", passPrev);
        DeleteTempDirectory(root);
    }
    string src = ReadLauncherProgram();
    Assert(src.Contains("--tool", StringComparison.Ordinal) && src.Contains("new-customer-repo", StringComparison.Ordinal),
        "Program exposes agent tool CLI");
    string? toolPs1 = FindRepoFilePath("tools", "New-PriorityCustomerRepo.ps1");
    Assert(toolPs1 is not null, "tools/New-PriorityCustomerRepo.ps1");
}

static string? FindRepoReadmePath()
{
    return FindRepoFilePath("launcher", "README.md");
}

static string? FindRepoFilePath(params string[] parts)
{
    string? dir = Path.GetDirectoryName(ReadLauncherProgramPath());
    for (int i = 0; i < 8 && dir is not null; i++, dir = Path.GetDirectoryName(dir))
    {
        string path = Path.Combine(new[] { dir }.Concat(parts).ToArray());
        if (File.Exists(path))
            return path;
    }
    return null;
}

static string ShellWriterFixtureDir()
{
    string fromOutput = Path.Combine(AppContext.BaseDirectory, "fixtures", "shell-writer");
    if (Directory.Exists(fromOutput))
        return fromOutput;
    string? golden = FindRepoFilePath("tests", "fixtures", "shell-writer", "dbi-min.txt");
    Assert(golden is not null, "shell-writer fixtures missing");
    return Path.GetDirectoryName(golden)!;
}

static string FindPriorityShellExe()
{
    string besideTests = Path.Combine(AppContext.BaseDirectory, "priority-shell.exe");
    if (File.Exists(besideTests))
        return besideTests;
    string? fromRepo = FindRepoFilePath("launcher", "shell-writer-cli", "bin", "Release", "net8.0", "priority-shell.exe");
    if (fromRepo is not null && File.Exists(fromRepo))
        return fromRepo;
    fromRepo = FindRepoFilePath("launcher", "shell-writer-cli", "out", "priority-shell.exe");
    Assert(fromRepo is not null, "priority-shell.exe not built; dotnet publish launcher/shell-writer-cli");
    return fromRepo;
}

static void TestShellGrammar()
{
    string dir = ShellWriterFixtureDir();
    foreach (string name in new[] { "dbi-min", "bring-min" })
    {
        string specJson = File.ReadAllText(Path.Combine(dir, name + ".spec.json"));
        string golden = File.ReadAllText(Path.Combine(dir, name + ".txt")).Replace("\r\n", "\n").Replace("\r", "\n");
        ShellSpec spec = ShellSpec.ParseJson(specJson);
        string actual = ShellGrammar.WriteEnvelopeText(spec).Replace("\r\n", "\n").Replace("\r", "\n");
        Assert(actual == golden, name + " envelope text differs from golden");
        byte[] bytes = ShellGrammar.WriteEnvelopeBytes(spec);
        Assert(bytes.Length >= 2 && bytes[0] == ShellGrammar.Utf16LeBom0 && bytes[1] == ShellGrammar.Utf16LeBom1,
            name + " bytes must start FF FE");
    }
}

static void TestShellWriterCli()
{
    string dir = ShellWriterFixtureDir();
    string exe = FindPriorityShellExe();
    string root = NewTemp();
    try
    {
        foreach (string name in new[] { "dbi-min", "bring-min" })
        {
            string specPath = Path.Combine(dir, name + ".spec.json");
            string outPath = Path.Combine(root, name + ".sh");
            string golden = File.ReadAllText(Path.Combine(dir, name + ".txt")).Replace("\r\n", "\n").Replace("\r", "\n");
            var psi = new ProcessStartInfo(exe, $"--spec \"{specPath}\" --out \"{outPath}\"")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            using var proc = Process.Start(psi) ?? throw new InvalidOperationException("start priority-shell");
            string stdout = proc.StandardOutput.ReadToEnd();
            string stderr = proc.StandardError.ReadToEnd();
            proc.WaitForExit();
            Assert(proc.ExitCode == 0, name + " exit " + proc.ExitCode + " stderr=" + stderr);
            Assert(!string.IsNullOrWhiteSpace(stdout) && stdout.TrimStart().StartsWith('{'), name + " stdout must be JSON");
            using JsonDocument doc = JsonDocument.Parse(stdout.Trim());
            Assert(doc.RootElement.GetProperty("upgradeId").GetString()?.Length > 0, "upgradeId");
            Assert(doc.RootElement.GetProperty("bytes").GetInt32() > 2, "bytes");
            Assert(doc.RootElement.GetProperty("sha256").GetString()?.Length == 64, "sha256");
            byte[] fileBytes = File.ReadAllBytes(outPath);
            Assert(fileBytes[0] == ShellGrammar.Utf16LeBom0 && fileBytes[1] == ShellGrammar.Utf16LeBom1, name + " file BOM");
            Assert(fileBytes.Length > 2, name + " file too short");
            string decoded = Encoding.Unicode.GetString(fileBytes, 2, fileBytes.Length - 2)
                .Replace("\r\n", "\n").Replace("\r", "\n");
            Assert(decoded == golden, name + " decoded text differs from golden");
        }
    }
    finally { DeleteTempDirectory(root); }
}

static void TestShellFixturesSha256()
{
    string? sumsPath = FindRepoFilePath("tests", "fixtures", "shell-writer", "SHA256SUMS");
    Assert(sumsPath is not null, "tests/fixtures/shell-writer/SHA256SUMS missing");
    string? dir = Path.GetDirectoryName(sumsPath);
    Assert(dir is not null, "shell-writer fixture directory missing");

    var expected = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    foreach (string line in File.ReadAllLines(sumsPath))
    {
        string trim = line.Trim();
        if (trim.Length == 0 || trim.StartsWith('#'))
            continue;
        int split = trim.IndexOf("  ", StringComparison.Ordinal);
        Assert(split > 0, $"bad SHA256SUMS line: {trim}");
        string hash = trim[..split].Trim().ToLowerInvariant();
        string name = trim[(split + 2)..].Trim();
        Assert(hash.Length == 64 && hash.All(Uri.IsHexDigit), $"bad hash for {name}");
        expected[name] = hash;
    }

    Assert(expected.ContainsKey("dbi-min.txt"), "SHA256SUMS must list dbi-min.txt");
    Assert(expected.ContainsKey("bring-min.txt"), "SHA256SUMS must list bring-min.txt");

    foreach (var (name, want) in expected)
    {
        string path = Path.Combine(dir, name);
        Assert(File.Exists(path), $"fixture missing: {name}");
        byte[] bytes = File.ReadAllBytes(path);
        string got = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        Assert(got == want, $"{name} SHA-256 mismatch (got {got}, want {want})");
    }
}

static void TestFr814SessionStoresCredman()
{
    string root = NewTemp();
    try
    {
        SessionLoginMeta.WriteIdentity(root, "MEDATECH", SessionLoginMeta.SourceCredman, "MEDATECH");
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "identity.json")));
        Assert(doc.RootElement.GetProperty("credmanUserLogin").GetString() == "MEDATECH", "credmanUserLogin");
        Assert(doc.RootElement.GetProperty("userLoginSource").GetString() == SessionLoginMeta.SourceCredman, "source credman");
    }
    finally { DeleteTempDirectory(root); }
}

static void TestFr814HoursPayloadUsesCredman()
{
    string root = NewTemp();
    try
    {
        SessionLoginMeta.WriteIdentity(root, "MEDATECH", SessionLoginMeta.SourceCredman, "MEDATECH");
        var resolved = BobHours.ResolveOnBehalfOf(root);
        Assert(resolved.Ok && resolved.UserLogin == "MEDATECH", resolved.Detail);
        var payload = new Dictionary<string, string?>
        {
            ["idempotency_key"] = "priority-agent-test",
            ["agent"] = "Haitch",
            ["on_behalf_of"] = "MEDATECH",
            ["start"] = "2026-11-28T10:00:00+00:00",
            ["description"] = BobHours.SampleCompletedWork,
        };
        var gate = BobHours.OnBehalfOfForHoursPost(root, payload);
        Assert(gate.Ok, gate.Detail);
        var body = BobHours.TryBuildCreateJson(payload, null, out string json);
        Assert(body.Ok, body.Detail);
        Assert(json.Contains("\"on_behalf_of\":\"MEDATECH\"", StringComparison.Ordinal), json);
    }
    finally { DeleteTempDirectory(root); }
}

static void TestFr814HoursPayloadRejectsMismatch()
{
    string root = NewTemp();
    try
    {
        SessionLoginMeta.WriteIdentity(root, "MEDATECH", SessionLoginMeta.SourceCredman, "MEDATECH");
        var payload = new Dictionary<string, string?>
        {
            ["idempotency_key"] = "priority-agent-test",
            ["agent"] = "Haitch",
            ["on_behalf_of"] = "OTHER",
            ["start"] = "2026-11-28T10:00:00+00:00",
        };
        var gate = BobHours.OnBehalfOfForHoursPost(root, payload);
        Assert(!gate.Ok && gate.Detail.Contains("does not match", StringComparison.Ordinal), gate.Detail);
    }
    finally { DeleteTempDirectory(root); }
}

static void TestFr814RedirectedCredmanBind()
{
    string? prev = Environment.GetEnvironmentVariable(CredManStore.TestUsernameEnv);
    try
    {
        Environment.SetEnvironmentVariable(CredManStore.TestUsernameEnv, "MEDATECH");
        var bind = MedatechErpLogin.Bind(null, inputRedirected: true, _ => null);
        Assert(bind.Ok && bind.UserLogin == "MEDATECH" && bind.CredmanUserLogin == "MEDATECH", bind.Detail);
    }
    finally
    {
        Environment.SetEnvironmentVariable(CredManStore.TestUsernameEnv, prev);
    }
}

static void Assert(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static void TestFr1016SystemProfileFallback()
{
    string prevUser = Environment.GetEnvironmentVariable("USERPROFILE") ?? "";
    string prevHome = Environment.GetEnvironmentVariable("HOMEDRIVE") ?? "";
    string prevPath = Environment.GetEnvironmentVariable("HOMEPATH") ?? "";
    string prevOverride = Environment.GetEnvironmentVariable(UserProfilePaths.UserProfileOverrideEnv) ?? "";
    string fakeHome = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "fr1016-home-" + Guid.NewGuid().ToString("N")));
    string homeDrive = Path.GetPathRoot(fakeHome)!.TrimEnd('\\', '/');
    if (!homeDrive.EndsWith(':'))
        homeDrive += ":";
    string homePath = fakeHome.Substring(homeDrive.Length);
    if (!homePath.StartsWith('\\'))
        homePath = "\\" + homePath;
    try
    {
        Environment.SetEnvironmentVariable("USERPROFILE", @"C:\WINDOWS\system32\config\systemprofile");
        Environment.SetEnvironmentVariable(UserProfilePaths.UserProfileOverrideEnv, null);
        Environment.SetEnvironmentVariable("HOMEDRIVE", homeDrive);
        Environment.SetEnvironmentVariable("HOMEPATH", homePath);
        string resolved = UserProfilePaths.ResolveUserProfile();
        Assert(!UserProfilePaths.IsBlockedProfileRoot(resolved),
            "resolved profile must not be systemprofile: " + resolved);
        Assert(resolved.Equals(Path.GetFullPath(fakeHome), StringComparison.OrdinalIgnoreCase),
            "expected HOMEDRIVE+HOMEPATH home");
    }
    finally
    {
        Environment.SetEnvironmentVariable("USERPROFILE", prevUser);
        Environment.SetEnvironmentVariable("HOMEDRIVE", prevHome);
        Environment.SetEnvironmentVariable("HOMEPATH", prevPath);
        Environment.SetEnvironmentVariable(UserProfilePaths.UserProfileOverrideEnv, string.IsNullOrEmpty(prevOverride) ? null : prevOverride);
    }
}

static void TestFr1016LocalAppDataNotSystemProfile()
{
    string prevLocal = Environment.GetEnvironmentVariable("LOCALAPPDATA") ?? "";
    string prevUser = Environment.GetEnvironmentVariable("USERPROFILE") ?? "";
    string prevHome = Environment.GetEnvironmentVariable("HOMEDRIVE") ?? "";
    string prevPath = Environment.GetEnvironmentVariable("HOMEPATH") ?? "";
    string prevLocalOverride = Environment.GetEnvironmentVariable(UserProfilePaths.LocalAppDataOverrideEnv) ?? "";
    string fakeHome = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "fr1016-local-" + Guid.NewGuid().ToString("N")));
    string homeDrive = Path.GetPathRoot(fakeHome)!.TrimEnd('\\', '/');
    if (!homeDrive.EndsWith(':'))
        homeDrive += ":";
    string homePath = fakeHome.Substring(homeDrive.Length);
    if (!homePath.StartsWith('\\'))
        homePath = "\\" + homePath;
    try
    {
        Environment.SetEnvironmentVariable("LOCALAPPDATA",
            @"C:\WINDOWS\system32\config\systemprofile\AppData\Local");
        Environment.SetEnvironmentVariable("USERPROFILE", @"C:\WINDOWS\system32\config\systemprofile");
        Environment.SetEnvironmentVariable(UserProfilePaths.LocalAppDataOverrideEnv, null);
        Environment.SetEnvironmentVariable("HOMEDRIVE", homeDrive);
        Environment.SetEnvironmentVariable("HOMEPATH", homePath);
        string local = UserProfilePaths.ResolveLocalAppData();
        Assert(!UserProfilePaths.IsBlockedProfileRoot(local),
            "local appdata must not be under systemprofile: " + local);
        string expected = Path.Combine(Path.GetFullPath(fakeHome), "AppData", "Local");
        Assert(local.Equals(expected, StringComparison.OrdinalIgnoreCase),
            "expected profile AppData\\Local");
    }
    finally
    {
        Environment.SetEnvironmentVariable("LOCALAPPDATA", prevLocal);
        Environment.SetEnvironmentVariable("USERPROFILE", prevUser);
        Environment.SetEnvironmentVariable("HOMEDRIVE", prevHome);
        Environment.SetEnvironmentVariable("HOMEPATH", prevPath);
        Environment.SetEnvironmentVariable(UserProfilePaths.LocalAppDataOverrideEnv, string.IsNullOrEmpty(prevLocalOverride) ? null : prevLocalOverride);
    }
}

static void TestPr1136BaseAgentParse()
{
    string json = """
        {"agents":[
          {"agent":"Priority","model":"gpt-5","context":"200k","effort":"low",
           "mcps":{"priority-mcp":true,"plan-mcp":"yes","bob-mcp":false}}
        ]}
        """;
    BaseAgent? row = BaseAgent.Parse(json, "Priority");
    Assert(row != null, "Priority row");
    Assert(row.Model == "gpt-5", "model");
    Assert(row.Context == "200k", "context");
    Assert(row.Effort == "low", "effort");
    Assert(row.EnabledMcps != null && row.EnabledMcps.Count == 2, "two mcps on");
    Assert(row.EnabledMcps!.Contains("priority-mcp", StringComparer.OrdinalIgnoreCase), "priority on");
    Assert(row.EnabledMcps.Contains("plan-mcp", StringComparer.OrdinalIgnoreCase), "plan on");
    string noMcps = """{"agents":[{"id":"Priority","model":"m","context":"c","effort":"e"}]}""";
    BaseAgent? bare = BaseAgent.Parse(noMcps, "Priority");
    Assert(bare != null && bare.EnabledMcps == null, "missing mcps object");
}

static void TestPr1136GrokRegistrationMap()
{
    Assert(BaseAgent.TryGrokRegistration("priority-mcp", out string n, out string u)
           && n == "priority-catalog" && u == "https://priority-mcp.ntsa.uk/mcp", "priority");
    Assert(BaseAgent.TryGrokRegistration("plan-mcp", out n, out u)
           && n == "plan" && u == "https://plan-mcp.ntsa.uk/mcp", "plan");
    Assert(!BaseAgent.TryGrokRegistration("unknown-mcp", out _, out _), "unknown");
}

static string ReadLauncherCliLaunch()
{
    string[] candidates =
    {
        Path.GetFullPath(Path.Combine("..", "launcher", "CliLaunch.cs")),
        Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "launcher", "CliLaunch.cs")),
        Path.GetFullPath("launcher/CliLaunch.cs"),
    };
    string? path = candidates.FirstOrDefault(File.Exists);
    Assert(path is not null, "launcher/CliLaunch.cs not found");
    return File.ReadAllText(path!);
}

static void TestPr1168ContextTokensScale()
{
    string src = ReadLauncherCliLaunch();
    int method = src.IndexOf("public static int ContextTokens(string? label)", StringComparison.Ordinal);
    Assert(method >= 0, "CliLaunch.ContextTokens missing");
    int end = src.IndexOf("public static string ContextCursorOverride", method, StringComparison.Ordinal);
    Assert(end > method, "ContextCursorOverride after ContextTokens");
    string window = src[method..end];
    Assert(window.Contains("int.TryParse", StringComparison.Ordinal), "parses Weights context label");
    Assert(window.Contains("n < 1000 ? n * 1000 : n", StringComparison.Ordinal),
        "256/512 labels scale to 256000/512000; >=1000 left as token count");
}

static void TestPr1168ApplyGrokContextGrokPath()
{
    string src = ReadLauncherProgram();
    int once = src.IndexOf("static int RunChosenCliOnce(", StringComparison.Ordinal);
    Assert(once >= 0, "RunChosenCliOnce missing");
    int grokIf = src.IndexOf("if (ChosenCli == CliKind.Grok)", once, StringComparison.Ordinal);
    Assert(grokIf > once && grokIf < once + 2500, "Grok child env block inside RunChosenCliOnce");
    string runWindow = src[grokIf..(grokIf + 450)];
    int sanitize = runWindow.IndexOf("SanitizeGrokChildEnvironment", StringComparison.Ordinal);
    int apply = runWindow.IndexOf("ApplyGrokContext", StringComparison.Ordinal);
    Assert(sanitize >= 0 && apply > sanitize, "ApplyGrokContext after SanitizeGrokChildEnvironment");
    int method = src.IndexOf("static void ApplyGrokContext(", StringComparison.Ordinal);
    int runCli = src.IndexOf("static int RunChosenCli(", method, StringComparison.Ordinal);
    string applyWindow = src[method..runCli];
    Assert(applyWindow.Contains("psi.Environment[\"GROK_CONFIG\"]", StringComparison.Ordinal), "sets GROK_CONFIG");
    Assert(applyWindow.Contains("context_window", StringComparison.Ordinal), "JSON carries context_window");
    Assert(applyWindow.Contains("CliLaunch.ContextTokens(context)", StringComparison.Ordinal), "reuses CliLaunch.ContextTokens");
}

static void TestGrokStartCapturesStderr()
{
    string src = ReadLauncherProgram();
    int once = src.IndexOf("static int RunChosenCliOnce(", StringComparison.Ordinal);
    Assert(once >= 0, "RunChosenCliOnce missing");
    int next = src.IndexOf("static int RunGrok(", once, StringComparison.Ordinal);
    string window = src[once..next];
    Assert(!window.Contains("RedirectStandardError = true", StringComparison.Ordinal), "interactive grok keeps the console");
    Assert(window.Contains("starting in this console", StringComparison.Ordinal), "says which window");
    Assert(window.Contains("start exe=", StringComparison.Ordinal), "logs the start");
    Assert(window.Contains("started pid=", StringComparison.Ordinal), "logs the pid");
}

static void TestPr1168ContextPassedLog()
{
    string src = ReadLauncherProgram();
    int tok = src.IndexOf("int contextTokens = CliLaunch.ContextTokens(PriorityStartSettings.Context)", StringComparison.Ordinal);
    Assert(tok >= 0, "pre-launch CliLaunch.ContextTokens call missing");
    int passed = src.IndexOf("context-passed: context_window=", tok, StringComparison.Ordinal);
    Assert(passed > tok && passed < tok + 600, "Grok context-passed log follows ContextTokens");
    Assert(src.Contains("via=GROK_CONFIG", StringComparison.Ordinal), "log names GROK_CONFIG");
    Assert(src.Contains("context-not-passed: cli=", StringComparison.Ordinal), "non-Grok CLI gets context-not-passed");
    Assert(src.Contains("ChosenCli == CliKind.Grok)", StringComparison.Ordinal), "passed log gated on Grok CLI");
}

static void TestPr1136LauncherWeightsMcpWired()
{
    string prog = ReadLauncherProgram();
    string launcherDir = Path.GetDirectoryName(
        new[]
        {
            Path.GetFullPath(Path.Combine("..", "launcher", "Program.cs")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "launcher", "Program.cs")),
            Path.GetFullPath("launcher/Program.cs"),
        }.First(File.Exists)!)!;
    string settings = File.ReadAllText(Path.Combine(launcherDir, "PriorityStartSettings.cs"));
    Assert(settings.Contains("BaseAgent.Load", StringComparison.Ordinal), "settings uses BaseAgent");
    Assert(settings.Contains("WeightsEnabledMcps", StringComparison.Ordinal), "weights mcps stored");
    Assert(prog.IndexOf("EnsureGrokMcp(", StringComparison.Ordinal) < prog.IndexOf("EnsureWeightsHostedMcps", StringComparison.Ordinal),
        "EnsureWeightsHostedMcps defined near EnsureGrokMcp");
    int mcp = prog.IndexOf("static void EnsureGrokMcp(", StringComparison.Ordinal);
    int load = prog.IndexOf("LoadWeightsRowIfNeeded", mcp, StringComparison.Ordinal);
    Assert(load > mcp && load < mcp + 600, "EnsureGrokMcp loads weights first");
}

static void TestShellWriterRefuse()
{
    string work = NewTemp();
    try
    {
        string proj = PriorityShellWriterProjectPath();
        string goodOut = Path.Combine(work, "good.sh");
        string goodSpec = Path.Combine(work, "good.json");
        File.WriteAllText(goodSpec, JsonSerializer.Serialize(new ShellSpec
        {
            UpgradeId = "9001",
            Title = "ok",
            Steps = [new ShellStep { Kind = "dbi", Body = "X;" }],
        }));
        var okRun = RunPriorityShellCli(proj, goodSpec, goodOut);
        Assert(okRun.ExitCode == 0, "happy path exits 0");
        Assert(File.Exists(goodOut), "happy path creates out file");

        (string name, ShellSpec specModel, bool preseed)[] cases =
        [
            ("title_missing", new ShellSpec { UpgradeId = "9002", Steps = [new ShellStep { Kind = "dbi", Body = "X;" }] }, false),
            ("steps_empty", new ShellSpec { UpgradeId = "9003", Title = "t", Steps = [] }, false),
            ("step_kind_invalid", new ShellSpec { UpgradeId = "9004", Title = "t", Steps = [new ShellStep { Kind = "take", Body = "X" }] }, false),
            ("step_body_empty", new ShellSpec { UpgradeId = "9005", Title = "t", Steps = [new ShellStep { Kind = "dbi", Body = "   " }] }, false),
            ("upgrade_id_unsafe", new ShellSpec { UpgradeId = "../evil", Title = "t", Steps = [new ShellStep { Kind = "dbi", Body = "X;" }] }, false),
            ("out_path_dotdot", new ShellSpec { UpgradeId = "9006", Title = "t", Steps = [new ShellStep { Kind = "dbi", Body = "X;" }] }, false),
        ];

        foreach ((string name, ShellSpec specModel, bool preseed) in cases)
        {
            string specFile = Path.Combine(work, name + ".json");
            File.WriteAllText(specFile, JsonSerializer.Serialize(specModel));
            string outFile = name == "out_path_dotdot"
                ? Path.Combine(work, "sub", "..", "escape.sh")
                : Path.Combine(work, name + ".sh");
            if (preseed)
                File.WriteAllText(outFile, "partial");
            var run = RunPriorityShellCli(proj, specFile, outFile);
            Assert(run.ExitCode != 0, name + " must exit non-zero");
            Assert(!File.Exists(outFile), name + " must not leave --out file");
        }

    }
    finally { DeleteTempDirectory(work); }
}

static string PriorityShellWriterProjectPath()
{
    string? fromEnv = Environment.GetEnvironmentVariable("PRIORITY_SHELL_TEST_PROJECT");
    if (!string.IsNullOrWhiteSpace(fromEnv) && File.Exists(fromEnv))
        return Path.GetFullPath(fromEnv);
    string local = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "launcher", "shell-writer-cli", "PriorityShell.Cli.csproj"));
    if (File.Exists(local))
        return local;
    throw new InvalidOperationException("priority-shell project not found at " + local);
}

static (int ExitCode, string StdOut, string StdErr) RunPriorityShellCli(string csproj, string specPath, string outPath)
{
    string repo = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(csproj)!, "..", ".."));
    var psi = new ProcessStartInfo("dotnet")
    {
        WorkingDirectory = repo,
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };
    psi.ArgumentList.Add("run");
    psi.ArgumentList.Add("--project");
    psi.ArgumentList.Add(csproj);
    psi.ArgumentList.Add("-c");
    psi.ArgumentList.Add("Release");
    psi.ArgumentList.Add("--");
    psi.ArgumentList.Add("--spec");
    psi.ArgumentList.Add(Path.GetFullPath(specPath));
    psi.ArgumentList.Add("--out");
    psi.ArgumentList.Add(outPath);
    using var proc = Process.Start(psi) ?? throw new InvalidOperationException("failed to start dotnet");
    string stdout = proc.StandardOutput.ReadToEnd();
    string stderr = proc.StandardError.ReadToEnd();
    proc.WaitForExit(TimeSpan.FromMinutes(2));
    return (proc.ExitCode, stdout, stderr);
}

sealed class FakeShortcutWriter : DesktopShortcut.IWriter
{
    public int Writes;
    public string? LastLink;
    public string? LastTarget;
    public string? LastWork;
    public string? LastIcon;
    public string? LastDescription;

    public void Write(string linkPath, string targetExe, string workingDirectory, string iconLocation, string description)
    {
        Writes++;
        LastLink = linkPath;
        LastTarget = targetExe;
        LastWork = workingDirectory;
        LastIcon = iconLocation;
        LastDescription = description;
        Directory.CreateDirectory(Path.GetDirectoryName(linkPath)!);
        File.WriteAllText(linkPath, "TargetPath=" + targetExe + "\nWorkingDirectory=" + workingDirectory + "\n");
    }
}

sealed class FixtureAircTransport : IAircTransport
{
    public HashSet<string> Connected { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<(string Channel, string Operation)> Sent { get; } = new();
    public int UnselectedCalls { get; private set; }

    public bool IsConnected(string host) => Connected.Contains(host);

    public string Send(string channel, string operation)
    {
        Sent.Add((channel, operation));
        return channel;
    }

    public string RelayUnselected(string operation)
    {
        UnselectedCalls++;
        return "default:" + operation;
    }
}

sealed class CaptureHandler : HttpMessageHandler
{
    readonly System.Net.HttpStatusCode _status;
    readonly string _response;
    public string Body = "";
    public HttpMethod? Method;
    public CaptureHandler(System.Net.HttpStatusCode status, string response)
    {
        _status = status;
        _response = response;
    }
    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Method = request.Method;
        Body = request.Content == null ? "" : request.Content.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult();
        return new HttpResponseMessage(_status)
        {
            Content = new StringContent(_response, Encoding.UTF8, "application/json"),
        };
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => Task.FromResult(Send(request, cancellationToken));
}

sealed class Fr813GitcustHandler : HttpMessageHandler
{
    readonly List<string> _bodies;
    public Fr813GitcustHandler(List<string> bodies) => _bodies = bodies;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Content != null)
            _bodies.Add(request.Content.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult());
        return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
    }
}
