namespace PriorityAgent;

/// <summary>Non-interactive CLI for <c>PriorityAgent.exe --tool new-customer-repo</c>.</summary>
public static class CustomerRepoToolCli
{
    public static int Run(string[] args)
    {
        string owner = "SimonBarnett";
        string topic = "priority-customer";
        string? customerKey = null;
        string? folder = null;
        string? title = null;
        string medatechCustNo = "";
        string company = ODataAllowlist.Company;

        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i];
            if (!a.StartsWith("--", StringComparison.Ordinal))
            {
                return Usage();
            }

            string flag = a[2..].ToLowerInvariant();
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException(a + " needs a value");
            switch (flag)
            {
                case "owner": owner = Next(); break;
                case "topic": topic = Next(); break;
                case "customer-key": customerKey = Next(); break;
                case "folder": folder = Next(); break;
                case "title": title = Next(); break;
                case "medatech-cust-no": medatechCustNo = Next(); break;
                case "company": company = Next(); break;
                default: return Usage();
            }
        }

        customerKey = (customerKey ?? "").Trim().ToLowerInvariant();
        folder = (folder ?? "").Trim();
        title = string.IsNullOrWhiteSpace(title) ? folder : title.Trim();
        if (customerKey.Length == 0 || folder.Length == 0)
            return Usage();

        var request = new CustomerRepoSeed.Request(owner, customerKey, topic, folder, title, medatechCustNo, company);
        return CustomerRepoTool.CreateCustomerRepo(request, Console.WriteLine, line => Console.Error.WriteLine(line));
    }

    static int Usage()
    {
        Console.Error.WriteLine(
            "usage: PriorityAgent.exe --tool new-customer-repo --customer-key <key> --folder <SCnnn> " +
            "[--owner SimonBarnett] [--topic priority-customer] [--title text] [--medatech-cust-no n] [--company live]");
        return 2;
    }
}