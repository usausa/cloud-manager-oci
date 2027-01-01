namespace CloudManager.Settings;

using System.ComponentModel.DataAnnotations;

using CloudManager.Host.Settings;

public sealed class OciSettingTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("ap-tokyo-1", true)]
    [InlineData("not-a-region", false)]
    public void DefaultRegionIsValidated(string? region, bool expected)
    {
        var setting = new OciSetting { DefaultProfile = "DEFAULT", DefaultRegion = region };
        Assert.Equal(expected, Validator.TryValidateObject(setting, new ValidationContext(setting), [], true));
    }
}
