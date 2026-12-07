namespace PriorityAgent;

/// <summary>Wrapper around <see cref="CustomerRepoSeed"/>. New-customer flow and --tool new-customer-repo both use this.</summary>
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