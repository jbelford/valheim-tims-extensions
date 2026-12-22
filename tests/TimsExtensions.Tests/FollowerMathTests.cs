using JbMods.TimsExtensions.Logic;
using Xunit;

namespace JbMods.TimsExtensions.Tests;

public class FollowerMathTests
{
    private const float Shift = 14f;

    [Fact]
    public void RoundOffAfterTimsMovesTheBarIsNotAMove()
    {
        Assert.False(FollowerMath.MovedByOthers(0.0001f, -0.00012f, 0f, Shift));
    }

    [Fact]
    public void BarPutBackToItsRestingPlaceIsAMove()
    {
        Assert.True(FollowerMath.MovedByOthers(0f, Shift, 0f, Shift));
    }

    [Fact]
    public void WithoutAShiftOnlyTinyDifferencesAreIgnored()
    {
        Assert.False(FollowerMath.MovedByOthers(0.0005f, 0f, 0f, 0f));
        Assert.True(FollowerMath.MovedByOthers(0.01f, 0f, 0f, 0f));
    }
}
