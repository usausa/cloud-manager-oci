namespace CloudManager.Services;

using System.IO;

using CloudManager.Services.OracleCloud;

public sealed class ObjectDownloadTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReadDisposesInput(bool fail)
    {
        await using var input = new TrackedStream(fail);
        if (fail)
        {
            await Assert.ThrowsAsync<IOException>(async () => await ObjectStorageService.ReadBytesAsync(input, 3, null, TestContext.Current.CancellationToken));
        }
        else
        {
            Assert.Equal(new byte[] { 1, 2, 3 }, await ObjectStorageService.ReadBytesAsync(input, 3, null, TestContext.Current.CancellationToken));
        }
        Assert.True(input.IsDisposed);
    }

    [Fact]
    public async Task CopyDisposesOnlyInput()
    {
        await using var input = new TrackedStream(false);
        using var destination = new MemoryStream();
        await ObjectStorageService.CopyStreamAsync(input, destination, TestContext.Current.CancellationToken);
        Assert.True(input.IsDisposed);
        Assert.True(destination.CanWrite);
        Assert.Equal(new byte[] { 1, 2, 3 }, destination.ToArray());
    }

    [Fact]
    public async Task CancelledReadDisposesInput()
    {
        await using var input = new TrackedStream(false);
        using var source = new CancellationTokenSource();
        await source.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await ObjectStorageService.ReadBytesAsync(input, 3, null, source.Token));
        Assert.True(input.IsDisposed);
    }

    private sealed class TrackedStream(bool fail) : MemoryStream([1, 2, 3])
    {
        public bool IsDisposed { get; private set; }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            fail ? ValueTask.FromException<int>(new IOException("read failed")) : base.ReadAsync(buffer, cancellationToken);

        protected override void Dispose(bool disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
        }
    }
}
