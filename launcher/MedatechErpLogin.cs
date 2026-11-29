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
        string Detail);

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

        string? typed = null;
        if (ShouldAsk(hoursUserArg, lastUsed, hasStored, inputRedirected))
            typed = ask(MedatechCredManSession.FormatUsernamePrompt(lastUsed))?.Trim();

        bool emptyEnter = string.IsNullOrEmpty(typed);
        var decision = MedatechCredManSession.Resolve(lastUsed, typed, emptyEnter, hasStored);
        if (!decision.Ok || string.IsNullOrWhiteSpace(decision.Username))
            return new(false, "", "", "", decision.Detail ?? "Medatech username required.");

        if (decision.ShouldPromptPassword)
        {
            string? _ = ask(MedatechCredManSession.PasswordPromptMasked());
        }

        string? credmanLogin = CredManStore.ReadUsername(target);
        string sessionUser = credmanLogin ?? decision.Username;
        if (!BobHours.IsPriorityUserLogin(sessionUser))
            return new(false, "", "", "", "Priority USERLOGIN is not a usable login");

        string source = credmanLogin != null ? SessionLoginMeta.SourceCredman : SessionLoginMeta.SourceClient;
        if (emptyEnter && lastUsed != null && string.Equals(sessionUser, lastUsed, StringComparison.Ordinal))
            source = SessionLoginMeta.SourceSaved;

        return new(true, sessionUser, source, credmanLogin ?? sessionUser, "Medatech ERP session bound");
    }

    public static bool ShouldAsk(string? hoursUserArg, string? lastUsed, bool hasStoredPassword, bool inputRedirected)
    {
        if (inputRedirected || !string.IsNullOrWhiteSpace(hoursUserArg))
            return false;
        string saved = (lastUsed ?? "").Trim();
        if (saved.Length > 0 && BobHours.IsPriorityUserLogin(saved))
            return false;
        return true;
    }
}