namespace CloudManager.Components;

using CloudManager.Host.Components.Pages;
using CloudManager.Models.OracleCloud.Dns;

public sealed class DnsPageTests
{
    [Theory]
    [InlineData("www.example", "A", "www.example", "A", true)]
    [InlineData("www.example", "A", "WWW.EXAMPLE.", "a", true)]
    [InlineData("www.example.", "A", "www.example", "A", true)]
    [InlineData("www.example", "A", "www.example", "AAAA", false)]
    [InlineData("www.example", "A", "api.example", "A", false)]
    public void ExistingRecordIsFound(string existingDomain, string existingType, string domain, string rtype, bool expected)
    {
        var record = new DnsRecordInfo(existingDomain, existingType, 300, ["127.0.0.1"]);
        Assert.Equal(expected ? record : null, DnsPage.FindRecord([record], domain, rtype));
    }
}
