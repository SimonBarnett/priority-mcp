namespace PriorityAgent;

/// <summary>FR #930: agent-callable wrapper around <see cref="CustomerRepoSeed"/> (launcher does not call Create).</summary>
public static class CustomerRepoTool
{
    /// <summary>Test seam: when set, <see cref="CreateCustomerRepo"/> delegates here.</summary>
    public static Func<CustomerRepoSeed.Request, Action<string>, Action<string>, int>? Implementation { get; set; }

    public static int CreateCustomerRepo(CustomerRepoSeed.Request request, Action<string> info, Action<string> err)
    {
        if (Implementation is not null)
            return Implementation(request, info, err);
        return CustomerRepoSeed.Create(request, info, err);
    }
}