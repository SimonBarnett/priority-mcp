using System.Text.Json;
using PriorityShell.Writer;

string? specPath = null;
string? outPath = null;
for (int i = 0; i < args.Length; i++)
{
    string a = args[i];
    if (!a.StartsWith("--", StringComparison.Ordinal))
        return Usage("unknown argument: " + a);
    string flag = a[2..].ToLowerInvariant();
    string Next() => i + 1 < args.Length ? args[++i] : throw new ShellSpecException(flag + " needs a value");
    switch (flag)
    {
        case "spec": specPath = Next(); break;
        case "out": outPath = Next(); break;
        default: return Usage("unknown flag: " + a);
    }
}

if (string.IsNullOrWhiteSpace(specPath) || string.IsNullOrWhiteSpace(outPath))
    return Usage("both --spec and --out are required");

string fullOut = Path.GetFullPath(outPath);
try
{
    if (ContainsParentSegment(outPath))
        throw new ShellSpecException("output path must not contain ..");

    string json = File.ReadAllText(specPath);
    ShellSpec spec = ShellSpec.ParseJson(json);
    byte[] bytes = ShellGrammar.WriteEnvelopeBytes(spec);

    string? parent = Path.GetDirectoryName(fullOut);
    if (!string.IsNullOrEmpty(parent))
        Directory.CreateDirectory(parent);

    File.WriteAllBytes(fullOut, bytes);

    var result = new
    {
        path = fullOut,
        sha256 = ShellGrammar.Sha256Hex(bytes),
        bytes = bytes.Length,
        upgradeId = spec.UpgradeId,
    };
    Console.WriteLine(JsonSerializer.Serialize(result));
    return 0;
}
catch (ShellSpecException ex)
{
    Console.Error.WriteLine(ex.Message);
    DeleteIfExists(fullOut);
    return 2;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    DeleteIfExists(fullOut);
    return 1;
}

static void DeleteIfExists(string path)
{
    try
    {
        if (File.Exists(path))
            File.Delete(path);
    }
    catch
    {
        // best-effort cleanup after refuse
    }
}

static int Usage(string detail)
{
    Console.Error.WriteLine(detail);
    Console.Error.WriteLine("usage: priority-shell.exe --spec <json> --out <file.sh>");
    return 2;
}

static bool ContainsParentSegment(string path)
{
    foreach (string segment in path.Split('/', '\\'))
    {
        if (segment == "..")
            return true;
    }
    return false;
}