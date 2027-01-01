namespace CloudManager.Infrastructure.OracleCloud;

using CloudManager.Models;

public sealed class OciPollingTests
{
    [Fact]
    public async Task PollingRecognizesTheTargetAndReportsProgress()
    {
        var updates = new ProgressRecorder();
        await OciPolling.WaitForStateAsync(static _ => Task.FromResult("active"), "ACTIVE", 10,
            updates, TestContext.Current.CancellationToken).ConfigureAwait(true);
        Assert.Single(updates.Values);
    }

    [Fact]
    public async Task PollingHonorsCallerCancellation()
    {
        using var cancel = new CancellationTokenSource();
        await cancel.CancelAsync().ConfigureAwait(true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            OciPolling.WaitForStateAsync(static _ => throw new InvalidOperationException("must not fetch"),
                "ACTIVE", 60, new ProgressRecorder(), cancel.Token).AsTask()).ConfigureAwait(true);
    }

    [Fact]
    public async Task PollingTimeoutDoesNotReportSuccess()
    {
        await Assert.ThrowsAsync<TimeoutException>(() =>
            OciPolling.WaitForStateAsync(static _ => throw new InvalidOperationException("must not fetch"),
                "ACTIVE", 0, new ProgressRecorder(), TestContext.Current.CancellationToken).AsTask()).ConfigureAwait(true);
    }

    private sealed class ProgressRecorder : IProgress<ProgressUpdate>
    {
        public List<ProgressUpdate> Values { get; } = [];

        public void Report(ProgressUpdate value) => Values.Add(value);
    }
}
