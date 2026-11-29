using System.Diagnostics;
using System.Text;

namespace PriorityAgent;

/// <summary>Create the private customer GitHub repo and its first SC/SO folder.</summary>
public static class CustomerRepoSeed
{
    public sealed record Request(
        string Owner,
        string CustomerKey,
        string Topic,
        string Folder,
        string Title,
        string MedatechCustNo,
        string Company);

    public static int Create(Request request, Action<string> info, Action<string> err)
    {
        if (string.IsNullOrWhiteSpace(request.Owner) || string.IsNullOrWhiteSpace(request.CustomerKey))
        {
            err("customer repo name is missing");
            return 2;
        }
        string full = request.Owner + "/" + request.CustomerKey;
        string gh = "gh";
        string git = "git";
        if (Run(gh, "repo", "view", full, "--json", "name") == 0)
        {
            info("repo already exists: https://github.com/" + full);
            return 0;
        }

        string root = Path.Combine(Path.GetTempPath(), "priority-agent-repo-" + request.CustomerKey + "-" + Guid.NewGuid().ToString("N"));
        try
        {
            WriteScaffold(root, request);
            if (Run(git, "-C", root, "init", "-b", "main") != 0)
            {
                err("git init failed for " + full);
                return 2;
            }
            Run(git, "-C", root, "config", "user.email", "priority-agent@localhost");
            Run(git, "-C", root, "config", "user.name", "Priority Agent");
            if (Run(git, "-C", root, "add", ".") != 0)
            {
                err("git add failed for " + full);
                return 2;
            }
            if (Run(git, "-C", root, "commit", "-m", "Seed " + request.CustomerKey + " and " + request.Folder) != 0)
            {
                err("git commit failed for " + full);
                return 2;
            }
            if (Run(gh, "repo", "create", full, "--private", "--source", root, "--remote", "origin", "--push",
                    "--description", "Priority customer " + request.CustomerKey) != 0)
            {
                err("gh repo create failed for " + full);
                return 2;
            }
            Run(gh, "repo", "edit", full, "--add-topic", request.Topic);
            info("created repo https://github.com/" + full + " with " + request.Folder);
            return 0;
        }
        finally
        {
            try { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); } catch { }
        }
    }

    public static void WriteScaffold(string root, Request request)
    {
        Directory.CreateDirectory(Path.Combine(root, request.Folder));
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        File.WriteAllText(Path.Combine(root, "README.md"),
            "# " + request.CustomerKey + "\n\nPriority customer repo. Medatech customer code `" + request.MedatechCustNo
            + "`. Company facts are in [company.md](company.md). Secrets stay in `C:\\passwords\\"
            + request.CustomerKey + "-connections.txt`. See [connections.md](connections.md).\n\nWork folder: ["
            + request.Folder + "](" + request.Folder + "/).\n", utf8);
        File.WriteAllText(Path.Combine(root, "company.md"),
            "# " + request.CustomerKey + " — company knowledge\n\nSecret-free facts. Do not put passwords or tokens in this file.\n\n"
            + "| Field | Value |\n|-------|-------|\n| Customer | " + request.CustomerKey + " |\n| Medatech customer code | "
            + request.MedatechCustNo + " |\n| Priority company | " + request.Company + " |\n", utf8);
        File.WriteAllText(Path.Combine(root, "connections.md"),
            "# " + request.CustomerKey + " connections (no secrets)\n\nPasswords live in `C:\\passwords\\"
            + request.CustomerKey + "-connections.txt`. Never copy them into this repo.\n", utf8);
        File.WriteAllText(Path.Combine(root, "AGENTS.md"),
            "Hours are reported only through https://bob.ntsa.uk/bob/v1/hours, following SimonBarnett/priority-mcp launcher/agent-rules.md. Never store hours in this repo.\n", utf8);
        File.WriteAllText(Path.Combine(root, request.Folder, "project.md"),
            "# Mapping for this folder. The folder name is the authoritative SC or SO id.\n\npriority_project:\nwbs:\n", utf8);
        File.WriteAllText(Path.Combine(root, request.Folder, "log.md"),
            "# Work log\n\nTitle: " + request.Title + "\n\nNarrative only. Hours go to https://bob.ntsa.uk/bob/v1/hours.\n", utf8);
    }

    static int Run(string file, params string[] args)
    {
        var psi = new ProcessStartInfo(file)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (string a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi);
        if (p == null) return 1;
        p.WaitForExit(120000);
        return p.HasExited ? p.ExitCode : 1;
    }
}
