namespace PriorityAgent;

/// <summary>FR #928: credential-only launcher handoff — agent owns OData/gitcust after CLI start.</summary>
public static class CredentialHandoffGuards
{
    public static bool SkipODataLoginPrecheck(bool credentialHandoffOnly) => credentialHandoffOnly;

    public static bool AllowNewCustomerGitcust(bool credentialHandoffOnly) => !credentialHandoffOnly;
}