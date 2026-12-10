using System.Security.Cryptography;
using System.Text;

namespace PriorityShell.Writer;

/// <summary>Emit Priority Prepare Upgrade shell text and UTF-16 LE bytes with BOM.</summary>
public static class ShellGrammar
{
    public const byte Utf16LeBom0 = 0xFF;
    public const byte Utf16LeBom1 = 0xFE;

    static readonly Encoding Utf16LeNoBom = new UnicodeEncoding(bigEndian: false, byteOrderMark: false);

    public static string WriteEnvelopeText(ShellSpec spec)
    {
        spec.Validate();
        var sb = new StringBuilder();
        AppendLine(sb, "echo Begin of Upgrade");
        AppendLine(sb, "echo Title");
        AppendLine(sb, spec.Title.TrimEnd());
        if (!string.IsNullOrWhiteSpace(spec.Note))
        {
            AppendLine(sb, "echo NOTE");
            AppendLine(sb, spec.Note!.TrimEnd());
        }

        foreach (var step in spec.Steps)
        {
            string marker = step.IsDbi ? @"DBI <<\EOF" : @"BRING << \EOF";
            AppendLine(sb, marker);
            AppendRawBody(sb, step.Body);
            AppendLine(sb, "EOF");
        }

        AppendLine(sb, "echo End of Upgrade");
        return sb.ToString();
    }

    public static byte[] WriteEnvelopeBytes(ShellSpec spec)
    {
        byte[] body = Utf16LeNoBom.GetBytes(WriteEnvelopeText(spec));
        var withBom = new byte[body.Length + 2];
        withBom[0] = Utf16LeBom0;
        withBom[1] = Utf16LeBom1;
        Buffer.BlockCopy(body, 0, withBom, 2, body.Length);
        return withBom;
    }

    public static string Sha256Hex(byte[] bytes)
    {
        byte[] hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    static void AppendRawBody(StringBuilder sb, string body)
    {
        string normalized = body.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd('\n');
        if (normalized.Length == 0)
            return;
        foreach (string line in normalized.Split('\n'))
            AppendLine(sb, line);
    }

    static void AppendLine(StringBuilder sb, string line)
    {
        sb.Append(line);
        sb.Append("\r\n");
    }
}