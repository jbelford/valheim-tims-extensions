using JbMods.TimsExtensions.Logic;
using Xunit;

namespace JbMods.TimsExtensions.Tests;

public class ChestSettingTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UnsetChestsFollowTheServerDefault(bool serverDefault)
    {
        Assert.Equal(serverDefault, ChestSetting.IsOn(ChestSetting.FollowDefault, serverDefault));
    }

    [Fact]
    public void ExplicitChoiceWinsOverTheServerDefault()
    {
        Assert.False(ChestSetting.IsOn(ChestSetting.Off, serverDefault: true));
        Assert.True(ChestSetting.IsOn(ChestSetting.On, serverDefault: false));
    }

    [Fact]
    public void ClickingAnUnsetChestFlipsWhatThePlayerSees()
    {
        var stored = ChestSetting.Toggled(ChestSetting.FollowDefault, serverDefault: true);
        Assert.False(ChestSetting.IsOn(stored, serverDefault: true));
        Assert.False(ChestSetting.IsOn(stored, serverDefault: false));
    }
}
