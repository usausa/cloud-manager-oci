namespace CloudManager.Infrastructure.OracleCloud;

public sealed class OciListingWarningEventArgs(IReadOnlyList<string> compartmentIds, string message) : EventArgs
{
    public IReadOnlyList<string> CompartmentIds { get; } = compartmentIds;

    public string Message { get; } = message;
}
