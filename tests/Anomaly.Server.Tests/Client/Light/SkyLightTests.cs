using Anomaly.Client.Shared.Light;

namespace Anomaly.Server.Tests.Client.Light;

/// <summary>D288: the light of space reaches the cells open to the sky, in the stars' colour from above and the lava planet's from below.</summary>
public class SkyLightTests
{
    [Fact]
    public void OnlyOpenSpaceIsOpenToTheSkyWithoutCeilings()
    {
        var map = new ArrayCells(4, 3);
        map.SetSpace(1, 1, true);  // open space
        map.SetSpace(2, 1, true);
        map.SetOpaque(2, 1, true); // an opaque thing in space
        map.SetOpaque(3, 1, true); // a wall
        ILightCells cells = map;
        Assert.Equal(Sky.Open, cells.SkyOver(1, 1, 1));
        Assert.Equal(Sky.None, cells.SkyOver(2, 1, 1));
        Assert.Equal(Sky.None, cells.SkyOver(3, 1, 1));
        Assert.Equal(Sky.None, cells.SkyOver(4, 1, 1)); // a floor
    }

    [Fact]
    public void TheStarsAreBlueFromAboveThePlanetRedFromBelowAndNoneAtZero()
    {
        var (up, side, down) = SkyLight.Cube(1f);
        Assert.True(up.B > up.R, "the stars: tg's COLOR_STARLIGHT is blue");
        Assert.True(down.R > 2f * down.G && down.R > 2f * down.B, "the planet: magma red");
        Assert.True(side.B > 0f && side.R > up.R * SkyLight.StarSide / SkyLight.StarUp, "the sides see a little of the planet");
        var (u0, s0, d0) = SkyLight.Cube(0f);
        Assert.Equal((0f, 0f, 0f), u0);
        Assert.Equal((0f, 0f, 0f), s0);
        Assert.Equal((0f, 0f, 0f), d0);
    }
}
