using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace PriorityShell.Grammar;

public static class ShellGrammar
{
    static readonly Regex SafeUpgradeId =
        new(@"^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public sealed record WriteResult(byte[] Bytes, string Text, string Sha256Hex);

    public static bool IsSafeUpgradeId(string? upgradeId)
    {
        if (string.IsNullOrWhiteSpace(upgradeId))
            return false;
        string t = upgradeId.Trim();
        if (t.Contains('/') || t.Contains('\\') || t.Contains(':'))
            return false;
        if (t.Contains("..", StringComparison.Ordinal))
            return false;
        return SafeUpgradeId.IsMatch(t);
    }

    public static bool BodyHasClosingEof(string? body)
    {
        if (string.IsNullOrEmpty(body))
            return false;
        foreach (string raw in body.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            if (raw.Trim() == "EOF")
                return true;
        }

        return false;
    }

    public static string? Validate(ShellSpec spec)
    {
        if (spec == null)
            return "spec_missing";
        if (!IsSafeUpgradeId(spec.UpgradeId))
            return "upgrade_id_unsafe";
        if (string.IsNullOrWhiteSpace(spec.Title))
            return "title_missing";
        if (spec.Steps == null || spec.Steps.Count == 0)
            return "steps_empty";

        foreach (ShellStep step in spec.Steps)
        {
            string kind = (step.Kind ?? "").Trim();
            if (!kind.Equals("dbi", StringComparison.OrdinalIgnoreCase)
                && !kind.Equals("bring", StringComparison.OrdinalIgnoreCase))
                return "step_kind_invalid";
            if (!BodyHasClosingEof(step.Body))
                return "step_body_no_eof";
        }

        return null;
    }

    public static WriteResult Encode(ShellSpec spec)
    {
        string? err = Validate(spec);
        if (err != null)
            throw new InvalidOperationException(err);

        var sb = new StringBuilder();
        sb.AppendLine("echo Begin of Upgrade");
        sb.Append("echo Title ");
        sb.AppendLine(spec.Title!.Trim());
        if (!string.IsNullOrWhiteSpace(spec.Note))
        {
            sb.Append("echo NOTE ");
            sb.AppendLine(spec.Note.Trim());
        }

        foreach (ShellStep step in spec.Steps!)
        {
            string kind = step.Kind!.Trim();
            bool isDbi = kind.Equals("dbi", StringComparison.OrdinalIgnoreCase);
            sb.Append(isDbi ? "DBI <<\\EOF" : "BRING << \\EOF");
            sb.AppendLine();
            string normalized = step.Body!.Replace("\r\n", "\n").Replace('\r', '\n');
            if (!normalized.EndsWith('\n'))
                normalized += "\n";
            sb.Append(normalized);
        }

        sb.AppendLine("echo End of Upgrade");
        string text = sb.ToString().Replace("\n", "\r\n");
        byte[] bytes = new byte[2 + Encoding.Unicode.GetByteCount(text)];
        bytes[0] = 0xFF;
        bytes[1] = 0xFE;
        Encoding.Unicode.GetBytes(text, 0, text.Length, bytes, 2);
        string decoded = Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
        string sha = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        return new WriteResult(bytes, decoded, sha);
    }
}