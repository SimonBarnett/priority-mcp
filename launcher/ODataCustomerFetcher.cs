using System.Net.Http.Headers;
using System.Text;

namespace PriorityAgent;

/// <summary>Fetch CUSTOMERS entity JSON from allowlisted OData base (FR #813).</summary>
public sealed class ODataCustomerFetcher
{
    /// <summary>Env <c>PRIORITY_AGENT_ODATA_TIMEOUT_SEC</c> (default 60, max 180).</summary>
    public static int DefaultTimeoutSeconds { get; } = ParseTimeoutSeconds(
        Environment.GetEnvironmentVariable("PRIORITY_AGENT_ODATA_TIMEOUT_SEC"),
        fallbackSeconds: 60);

    readonly HttpClient _http;

    public ODataCustomerFetcher(HttpClient? http = null, TimeSpan? timeout = null)
    {
        _http = http ?? new HttpClient { Timeout = timeout ?? TimeSpan.FromSeconds(DefaultTimeoutSeconds) };
    }

    /// <summary>HttpClient timeout and slow OData endpoints (FR #953).</summary>
    public static bool IsTimeoutFailure(Exception ex)
    {
        for (Exception? walk = ex; walk is not null; walk = walk.InnerException)
        {
            if (walk is TaskCanceledException or TimeoutException)
                return true;
            string msg = walk.Message ?? "";
            if (msg.Contains("HttpClient.Timeout", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("timed out", StringComparison.OrdinalIgnoreCase)
                || msg.Contains("canceled due to the configured", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    static int ParseTimeoutSeconds(string? raw, int fallbackSeconds)
    {
        if (int.TryParse((raw ?? "").Trim(), out int sec) && sec >= 5 && sec <= 180)
            return sec;
        return fallbackSeconds;
    }

    /// <summary>Company service root used by <see cref="CheckAsync"/>. No credentials.</summary>
    public static string CompanyServiceUrl(string odataBase, string company)
        => odataBase.TrimEnd('/') + "/tabula.ini/" + company + "/";

    /// <summary>Authenticated GET of the company service root. Does not log the password.</summary>
    public async Task CheckAsync(string odataBase, string company, string basicUser, string basicPassword, CancellationToken ct = default)
    {
        if (!ODataAllowlist.IsAllowed(odataBase))
            throw new InvalidOperationException("OData base is not on the allowlist.");
        string url = CompanyServiceUrl(odataBase, company);
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        ApplyBasic(req, basicUser, basicPassword);
        using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();
    }

    public async Task<string> FetchCustomerJsonAsync(string odataBase, string company, string medatechCustNo, string? basicUser, string? basicPassword, CancellationToken ct = default)
    {
        string url = ODataAllowlist.BuildCustomerEntityUrl(odataBase, company, medatechCustNo);
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        ApplyBasic(req, basicUser, basicPassword);
        using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
    }

    static void ApplyBasic(HttpRequestMessage req, string? basicUser, string? basicPassword)
    {
        if (string.IsNullOrEmpty(basicUser))
            return;
        string cred = Convert.ToBase64String(Encoding.UTF8.GetBytes(basicUser + ":" + (basicPassword ?? "")));
        req.Headers.Authorization = new AuthenticationHeaderValue("Basic", cred);
    }
}