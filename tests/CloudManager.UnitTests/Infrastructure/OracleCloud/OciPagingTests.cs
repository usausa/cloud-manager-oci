namespace CloudManager.Infrastructure.OracleCloud;

public sealed class OciPagingTests
{
    [Fact]
    public async Task PagingFollowsTokensAndKeepsItemsInOrder()
    {
        var tokens = new List<string?>();
        var result = await OciPaging.ListAllAsync(token =>
        {
            tokens.Add(token);
            return Task.FromResult(token switch
            {
                null => new Page([1], "next"),
                "next" => new Page(null, "last"),
                _ => new Page([2, 3], null)
            });
        }, static page => page.Items, static page => page.Next).ConfigureAwait(true);

        Assert.Equal([null, "next", "last"], tokens);
        Assert.Equal([1, 2, 3], result);
    }

    private sealed record Page(List<int>? Items, string? Next);
}
