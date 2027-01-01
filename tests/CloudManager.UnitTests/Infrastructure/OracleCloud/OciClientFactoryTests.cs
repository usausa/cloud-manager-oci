namespace CloudManager.Infrastructure.OracleCloud;

using System.Net;
using System.Net.Http;

using Oci.Common;
using Oci.Common.Model;
using Oci.Common.Retry;

public sealed class OciClientFactoryTests
{
    [Fact]
    public async Task ScopedListKeepsSuccessfulCompartmentsAndReportsFailures()
    {
        var factory = new OciClientFactory(static () =>
            new OciContext(null!, Region.FromRegionId("ap-tokyo-1"), "root", "root", ["one", "denied", "two"]));
        var warnings = new List<string>();
        factory.ListingWarning += (_, warning) => warnings.Add($"{String.Join(',', warning.CompartmentIds)}: {warning.Message}");
        var result = await factory.ListInScopeAsync<string>(static compartment =>
            compartment == "denied"
                ? throw new OciException(HttpStatusCode.NotFound, "permission denied", "NotAuthorizedOrNotFound", "id")
                : ValueTask.FromResult(new List<string> { compartment }), TestContext.Current.CancellationToken).ConfigureAwait(true);

        Assert.Equal(["one", "two"], result);
        Assert.Single(warnings);
        Assert.Contains("denied", warnings[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task ScopedListDoesNotReportSuccessWhenEveryCompartmentFails()
    {
        var factory = new OciClientFactory(static () =>
            new OciContext(null!, Region.FromRegionId("ap-tokyo-1"), "root", "root", ["one", "two"]));
        await Assert.ThrowsAsync<OciException>(() =>
            factory.ListInScopeAsync<string>(static _ => throw new OciException(HttpStatusCode.Forbidden, "denied", "NotAllowed", "id"),
                TestContext.Current.CancellationToken).AsTask()).ConfigureAwait(true);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, 2)]
    [InlineData(HttpStatusCode.ServiceUnavailable, 1)]
    public async Task ThrottleOnlyRetryIgnoresServerErrors(HttpStatusCode status, int expectedCalls)
    {
        var retrier = new GenericRetrier(OciClientFactory.ThrottleOnlyRetry);
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://example.invalid");
        var calls = 0;
        using var response = await retrier.MakeRetryingCall((clone, _, _) =>
        {
            clone.Dispose();
            calls++;
            return Task.FromResult(new HttpResponseMessage(calls == 1 ? status : HttpStatusCode.OK));
        }, request, HttpCompletionOption.ResponseContentRead, TestContext.Current.CancellationToken).ConfigureAwait(true);

        Assert.Equal(expectedCalls, calls);
    }
}
