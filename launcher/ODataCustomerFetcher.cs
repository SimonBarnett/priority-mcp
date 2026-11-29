using System.Net.Http.Headers;
using System.Text;

namespace PriorityAgent;

/// <summary>Fetch CUSTOMERS entity JSON from allowlisted OData base (FR #813).</summary>
public sealed class ODataCustomerFetcher
{
    readonly HttpClient _http;

    public ODataCustomerFetcher(HttpClient? http = null)
    {
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
    }

    /// <summary>Authenticated GET of the company service root. Does not log the password.</summary>
    public async Task CheckAsync(string odataBase, string company, string basicUser, string basicPassword, CancellationToken ct = default)
    {
        if (!ODataAllowlist.IsAllowed(odataBase))
            throw new InvalidOperationException("OData base is not on the allowlist.");
        string url = odataBase.TrimEnd('/') + "/tabula.ini/" + company + "/";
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