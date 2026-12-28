using Anomaly.Client.Shared.Light;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Light;

/// <summary>D288: the light of space reaches the cells open to the sky, in the stars' colour from above and the lava planet's from below.</summary>
public class SkyLightTests
{
    [Fact]
    public void OnlyOpenSpaceIsOpenToTheSkyWithoutCeilings()
    {
        var cells = new ArrayCells(4, 3);
        cells.SetSpace(1, 1, true);  // open space
        cells.SetSpace(2, 1, true);
        cells.SetOpaque(2, 1, true); // an opaque thing in space
        cells.SetOpaque(3, 1, true); // a wall
        var texels = new byte[5 * 4];
        texels[0] = 7; // stale data is cleared
        SkyLight.Fill(texels, cells, 1);
        Assert.Equal(255, texels[1 * 5 + 1]);
        Assert.Equal(0, texels[1 * 5 + 2]);
        Assert.Equal(0, texels[1 * 5 + 3]);
        Assert.Equal(0, texels[1 * 5 + 4]); // a floor
        Assert.Equal(0, texels[0]);
        Assert.Equal(255, SkyLight.At(cells, 1, 1, 1));
    }

    private const string Iron = "/turf/open/floor/iron", Glass = "/turf/open/floor/glass", Gap = "/turf/open/openspace", Wall = "/turf/closed/wall";

    // two decks of one stack, a tile per column: the turf of each deck and what is over the upper one
    private static ReplicaWorld TwoDecks(params (string Lower, string Upper, string Roof)[] columns)
    {
        var map = new MapGrid { Width = columns.Length, Height = 1, Levels = 2 };
        map.TurfTypes.AddRange(new[] { Iron, Glass, Gap, Wall });
        foreach (var c in columns)
            map.Runs.Add(new TurfRun(1, map.TurfTypes.IndexOf(c.Lower)));
        foreach (var c in columns)
            map.Runs.Add(new TurfRun(1, map.TurfTypes.IndexOf(c.Upper)));
        map.LinkedBelowLevels.Add(2);
        for (int i = 0; i < columns.Length; i++)
            if (columns[i].Roof != null)
                map.Ceilings.Add(new(i + 1, 1, 2, CeilingState.Of(columns[i].Roof)));
        var replica = new ReplicaWorld();
        replica.Apply(map);
        replica.Apply(new Snapshot());
        return replica;
    }

    // the mask of both decks, lower first, filled in one pass; every cell is what SkyLight.At says of it alone
    private static (byte[] Lower, byte[] Upper) Masks(ReplicaWorld replica)
    {
        var cells = new ReplicaLightCells(replica, replica.Map.Width, 1);
        int w = cells.MaxX + 1;
        var levels = new[] { new byte[w * 2], new byte[w * 2] };
        cells.FillSkyStack(levels, 1);
        for (int z = 1; z <= 2; z++)
            for (int x = 1; x < w; x++)
                Assert.Equal(SkyLight.At(cells, x, 1, z), levels[z - 1][w + x]);
        return (levels[0][(w + 1)..], levels[1][(w + 1)..]);
    }

    [Fact]
    public void ACoveredCellWithNoCeilingOfItsOwnIsMarkedApartFromTheSkyAndFromARoomWithOne()
    {
        const byte Covered = 0;
        var (lower, upper) = Masks(TwoDecks(
            (Iron, Iron, Iron),    // a room on each deck
            (Iron, Gap, Iron),     // a room two decks high under a roof
            (Iron, Gap, Glass),    // one under a glass roof
            (Iron, Gap, null),     // one open to the sky
            (Iron, Glass, null),   // a room under a glass floor: that is no sky, but the sun comes through it
            (Iron, Wall, Iron)));  // and one under a wall
        Assert.Equal(new[] { Covered, SkyLight.OpenAbove, SkyLight.Open, SkyLight.Open, SkyLight.OpenAbove, Covered }, lower);
        Assert.Equal(new[] { Covered, Covered, SkyLight.Open, SkyLight.Open, SkyLight.Open, Covered }, upper); // the top deck has nothing above to go on into
    }

    [Fact]
    public void AFloorBuiltAcrossATallRoomIsItsLowerDecksCeilingUntilItIsTakenAway()
    {
        ReplicaWorld replica = TwoDecks((Iron, Gap, Iron), (Iron, Gap, Iron));
        var cells = new ReplicaLightCells(replica, 2, 1);
        var levels = new[] { new byte[6], new byte[6] };
        cells.FillSkyStack(levels, 1);
        Assert.Equal(SkyLight.OpenAbove, levels[0][3 + 1]);
        long tick = 0;
        foreach ((string turf, byte below) in new[] { (Iron, (byte)0), (Gap, SkyLight.OpenAbove) })
        {
            var delta = new Delta { Tick = ++tick };
            delta.TurfTypeChanged.Add(new CellTurfTypeChange(1, 1, 2, replica.Map.TurfTypes.IndexOf(turf)));
            replica.Apply(delta);
            cells.FillSkyStack(levels, 1, 1, 1, 1, 1); // the changed cell's column alone, as the client refills it
            Assert.Equal(below, levels[0][3 + 1]);
            Assert.Equal(SkyLight.OpenAbove, levels[0][3 + 2]); // the tile beside it keeps its own
            Assert.Equal(0, levels[1][3 + 1]);
        }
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
