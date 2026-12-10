using System.Text;
using System.Text.Json;
using PriorityShell.Grammar;

return Run(args);

static int Run(string[] args)
{
    string? specPath = null;
    string? outPath = null;
    for (int i = 0; i < args.Length; i++)
    {
        string a = args[i];
        if (a == "--spec" && i + 1 < args.Length)
        {
            specPath = args[++i];
            continue;
        }

        if (a == "--out" && i + 1 < args.Length)
        {
            outPath = args[++i];
            continue;
        }

        Console.Error.WriteLine("Unknown or incomplete argument: " + a);
        return 2;
    }

    if (string.IsNullOrWhiteSpace(specPath) || string.IsNullOrWhiteSpace(outPath))
    {
        Console.Error.WriteLine("Usage: priority-shell --spec <json-file> --out <path.sh>");
        return 2;
    }

    if (outPath.Contains("..", StringComparison.Ordinal))
    {
        Console.Error.WriteLine("refuse: output path must not contain ..");
        return 1;
    }

    string fullOut = Path.GetFullPath(outPath);

    ShellSpec spec;
    try
    {
        string json = File.ReadAllText(specPath, Encoding.UTF8);
        ShellSpec? parsed = JsonSerializer.Deserialize<ShellSpec>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (parsed == null)
        {
            Console.Error.WriteLine("refuse: spec_missing");
            DeleteIfExists(fullOut);
            return 1;
        }

        spec = parsed;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine("refuse: spec read failed: " + ex.Message);
        return 1;
    }

    string? validation = ShellGrammar.Validate(spec);
    if (validation != null)
    {
        Console.Error.WriteLine("refuse: " + validation);
        DeleteIfExists(fullOut);
        return 1;
    }

    try
    {
        ShellGrammar.WriteResult written = ShellGrammar.Encode(spec);
        string dir = Path.GetDirectoryName(fullOut)!;
        Directory.CreateDirectory(dir);
        string temp = Path.Combine(dir, ".priority-shell-" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.WriteAllBytes(temp, written.Bytes);
            if (File.Exists(fullOut))
                File.Delete(fullOut);
            File.Move(temp, fullOut);
        }
        catch
        {
            DeleteIfExists(temp);
            throw;
        }

        var result = new Dictionary<string, object?>
        {
            ["path"] = fullOut,
            ["sha256"] = written.Sha256Hex,
            ["bytes"] = written.Bytes.Length,
            ["upgradeId"] = spec.UpgradeId!.Trim(),
        };
        Console.WriteLine(JsonSerializer.Serialize(result));
        return 0;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine("refuse: " + ex.Message);
        DeleteIfExists(fullOut);
        return 1;
    }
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
    }
}
