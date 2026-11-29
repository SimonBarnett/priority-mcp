namespace PriorityAgent;

/// <summary>Non-interactive CLI for <c>PriorityAgent.exe --tool read-sales-order</c>.</summary>
public static class MedatechWorkToolCli
{
    public static int Run(string[] args)
    {
        string? id = null;
        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i];
            if (!a.StartsWith("--", StringComparison.Ordinal))
                return Usage();
            string flag = a[2..].ToLowerInvariant();
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException(a + " needs a value");
            switch (flag)
            {
                case "id": id = Next(); break;
                default: return Usage();
            }
        }

        if (string.IsNullOrWhiteSpace(id))
            return Usage();

        return MedatechWorkTool.ReadSalesOrder(id, Console.Out, line => Console.Error.WriteLine(line));
    }

    static int Usage()
    {
        Console.Error.WriteLine("usage: PriorityAgent.exe --tool read-sales-order --id SO<digits>");
        return 2;
    }
}