using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace PriorityAgent;

/// <summary>FR #931: agent reads a sales order via <c>tools/Get-MedatechWork.ps1</c> (no launcher OData).</summary>
public static class MedatechWorkTool
{
    public sealed record InvokeResult(int ExitCode, string StdOut, string StdErr);

    /// <summary>Test seam; when set, <see cref="ReadSalesOrder"/> delegates here.</summary>
    public static Func<string, InvokeResult>? Implementation { get; set; }

    static readonly Regex SoId = new(@"^SO[0-9]+$", RegexOptions.CultureInvariant);

    public static int ReadSalesOrder(string id, TextWriter stdout, Action<string> err)
    {
        id = (id ?? "").Trim();
        if (!SoId.IsMatch(id))
        {
            err("Sales-order id must be SO followed by digits.");
            return 2;
        }

        InvokeResult result = Implementation?.Invoke(id) ?? InvokeScript(id);
        if (result.ExitCode != 0)
        {
            if (!string.IsNullOrWhiteSpace(result.StdErr))
                err(result.StdErr.TrimEnd());
            return result.ExitCode;
        }

        stdout.Write(result.StdOut);
        if (!result.StdOut.EndsWith('\n'))
            stdout.WriteLine();
        return 0;
    }

    static InvokeResult InvokeScript(string id)
    {
        string? script = FindRepoFile("tools", "Get-MedatechWork.ps1");
        if (script is null)
        {
            return new InvokeResult(2, "", "tools/Get-MedatechWork.ps1 not found");
        }

        var psi = new ProcessStartInfo("powershell.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            WorkingDirectory = Path.GetDirectoryName(script)!,
        };
        psi.ArgumentList.Add("-NoProfile");
        psi.ArgumentList.Add("-ExecutionPolicy");
        psi.ArgumentList.Add("Bypass");
        psi.ArgumentList.Add("-File");
        psi.ArgumentList.Add(script);
        psi.ArgumentList.Add("-Id");
        psi.ArgumentList.Add(id);

        using var p = Process.Start(psi);
        if (p is null)
            return new InvokeResult(1, "", "failed to start powershell");
        string stdout = p.StandardOutput.ReadToEnd();
        string stderr = p.StandardError.ReadToEnd();
        p.WaitForExit(120_000);
        return new InvokeResult(p.ExitCode, stdout, stderr);
    }

    static string? FindRepoFile(params string[] parts)
    {
        string? dir = AppContext.BaseDirectory;
        for (int i = 0; i < 10 && dir is not null; i++, dir = Path.GetDirectoryName(dir))
        {
            string path = Path.Combine(new[] { dir }.Concat(parts).ToArray());
            if (File.Exists(path))
                return path;
        }

        dir = Path.GetDirectoryName(typeof(MedatechWorkTool).Assembly.Location);
        for (int i = 0; i < 10 && dir is not null; i++, dir = Path.GetDirectoryName(dir))
        {
            string path = Path.Combine(new[] { dir }.Concat(parts).ToArray());
            if (File.Exists(path))
                return path;
        }

        return null;
    }
}