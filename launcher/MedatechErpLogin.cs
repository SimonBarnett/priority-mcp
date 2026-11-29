namespace PriorityAgent;

/// <summary>Bind Medatech ERP session username for OData + hours (FR #814).</summary>
public static class MedatechErpLogin
{
    public const string InstanceId = "medatech";

    public readonly record struct BindResult(
        bool Ok,
        string UserLogin,
        string Source,
        string CredmanUserLogin,
        string Detail)
    {
        public bool PromptedUser { get; init; }
        public bool PromptedPassword { get; init; }
    }

    /// <summary>
    /// Resolves the Priority USERLOGIN for this agent session from Medatech CredMan UX.
    /// <c>--hours-user</c> and redirected stdin skip interactive Medatech prompts (FR #810 / FR-004).
    /// </summary>
    public static BindResult Bind(
        string? hoursUserArg,
        bool inputRedirected,
        Func<string, string?> ask)
    {
        string target = CredManStore.ResolveTarget();
        bool hasStored = CredManStore.HasPassword(target);
        string? lastUsed = LastUserFile.ReadUserLogin(InstanceId);

        string flag = (hoursUserArg ?? "").Trim();
        if (flag.Length > 0)
        {
            if (!BobHours.IsPriorityUserLogin(flag))
                return new(false, "", SessionLoginMeta.SourceFlag, "", "Priority USERLOGIN is not a usable login");
            string? cred = CredManStore.ReadUsername(target);
            if (cred != null && !string.Equals(cred, flag, StringComparison.Ordinal))
                return new(false, "", SessionLoginMeta.SourceFlag, cred,
                    "session CredMan user is " + cred + "; refusing --hours-user " + flag);
            string credman = cred ?? flag;
            return new(true, flag, SessionLoginMeta.SourceFlag, credman, "hours-user flag");
        }

        if (inputRedirected)
        {
            string? credUser = CredManStore.ReadUsername(target);
            string? bound = credUser ?? lastUsed;
            if (string.IsNullOrWhiteSpace(bound))
                return new(false, "", "", "", "Priority USERLOGIN unavailable");
            if (!BobHours.IsPriorityUserLogin(bound))
                return new(false, "", "", "", "Priority USERLOGIN is not a usable login");
            return new(true, bound, SessionLoginMeta.SourceCredman, credUser ?? bound, "redirected CredMan session user");
        }

        bool askUser = ShouldAsk(hoursUserArg, lastUsed, hasStored, inputRedirected);
        while (true)
        {
        string? typed = null;
        if (askUser)
            typed = ask(MedatechCredManSession.FormatUsernamePrompt(lastUsed))?.Trim();
        if (ConsoleQuestions.IsBack(typed))
            return new(false, "", "", "", "esc-back") { PromptedUser = true };

        bool emptyEnter = string.IsNullOrEmpty(typed);
        var decision = MedatechCredManSession.Resolve(lastUsed, typed, emptyEnter, hasStored);
        if (!decision.Ok || string.IsNullOrWhiteSpace(decision.Username))
            return new(false, "", "", "", decision.Detail ?? "Medatech username required.") { PromptedUser = askUser };

        bool promptedPassword = false;
        string? secret = null;
        if (decision.ShouldPromptPassword)
        {
            secret = ask(MedatechCredManSession.PasswordPromptMasked());
            if (ConsoleQuestions.IsBack(secret))
            {
                if (askUser)
                    continue;
                return new(false, "", "", "", "esc-back") { PromptedPassword = true };
            }
            promptedPassword = true;
        }

        bool retyped = !string.IsNullOrEmpty(typed);
        string? credmanLogin = CredManStore.ReadUsername(target);
        string sessionUser = retyped ? decision.Username : (credmanLogin ?? decision.Username);
        if (promptedPassword)
        {
            if (!CredManStore.Write(sessionUser, secret ?? "", target))
                return new(false, "", "", "", "Medatech credentials were not saved.") { PromptedUser = askUser, PromptedPassword = true };
            LastUserFile.Remember(InstanceId, sessionUser);
        }
        if (!BobHours.IsPriorityUserLogin(sessionUser))
            return new(false, "", "", "", "Priority USERLOGIN is not a usable login");

        string source = credmanLogin != null ? SessionLoginMeta.SourceCredman : SessionLoginMeta.SourceClient;
        if (emptyEnter && lastUsed != null && string.Equals(sessionUser, lastUsed, StringComparison.Ordinal))
            source = SessionLoginMeta.SourceSaved;

        return new(true, sessionUser, source, credmanLogin ?? sessionUser, "Medatech ERP session bound")
        {
            PromptedUser = askUser,
            PromptedPassword = promptedPassword,
        };
        }
    }

    public static bool ShouldAsk(string? hoursUserArg, string? lastUsed, bool hasStoredPassword, bool inputRedirected)
    {
        _ = lastUsed;
        _ = hasStoredPassword;
        if (inputRedirected || !string.IsNullOrWhiteSpace(hoursUserArg))
            return false;
        return true;
    }
}