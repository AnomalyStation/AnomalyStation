using Anomaly.Client.Shared.Light;

namespace Anomaly.Server.Tests.Client.Light;

/// <summary>Which lamps are drawn for somebody outside: those whose light can be seen from there (<see cref="LampSight"/>).</summary>
public class LampSightTests
{
    private const int Room = 5;

    // A room of 5 x 5 tiles on level 5 with walls round it, in the middle of open space; its lamp hangs in its south-west corner.
    private static ArrayCells Hut()
    {
        var cells = new ArrayCells(30, 30, 9);
        for (int z = 2; z <= 9; z++)
            for (int x = 1; x <= 30; x++)
                for (int y = 1; y <= 30; y++)
                    cells.SetOpen(x, y, z, true);
        for (int x = 10; x <= 16; x++)
        {
            for (int y = 10; y <= 16; y++)
            {
                if (x is 10 or 16 || y is 10 or 16)
                    cells.SetOpaque(x, y, true, Room);
                cells.SetOpen(x, y, Room, false);
                cells.SetOpen(x, y, Room + 1, false);
            }
        }
        return cells;
    }

    private static bool Shows(ArrayCells cells, float x, float y, float z) => LampSight.Shows(cells, x, y, z, 11, 11, Room, 8);

    [Fact]
    public void ALampOfAClosedRoomIsSeenFromNowhereOutside()
    {
        ArrayCells cells = Hut();
        foreach ((float x, float y, float z) in new[] { (13f, 13f, 1f), (13f, 13f, 9f), (2f, 13f, Room), (29f, 25f, 7.3f), (13f, 2f, 3f) })
            Assert.False(Shows(cells, x, y, z), $"{x}, {y}, {z}");
    }

    [Fact]
    public void AWindowShowsItToWhoeverLooksIn()
    {
        ArrayCells cells = Hut();
        cells.SetOpaque(16, 13, false, Room);
        Assert.True(Shows(cells, 28, 13, Room)); // (the lamp itself is not in view, the floor it lights is)
        Assert.False(Shows(cells, 2, 13, Room));
        Assert.False(Shows(cells, 13, 13, 9));
    }

    [Fact]
    public void AGlassRoofShowsItFromAboveAndAHoleInTheFloorFromBelow()
    {
        ArrayCells cells = Hut();
        cells.SetOpen(13, 13, Room + 1, true);
        Assert.True(Shows(cells, 13, 13, 9));
        Assert.False(Shows(cells, 13, 13, 1));

        cells = Hut();
        cells.SetOpen(11, 13, Room, true);
        Assert.True(Shows(cells, 11, 13, 1));
        Assert.False(Shows(cells, 13, 13, 9));
    }

    [Fact]
    public void ItsLightInTheTallRoomUnderItCounts()
    {
        ArrayCells cells = Hut();
        // the level below is part of the room, with walls round it and a window to the west; the floor of the room above is open over the lamp's own tile
        for (int i = 10; i <= 16; i++)
            foreach ((int x, int y) in new[] { (i, 10), (i, 16), (10, i), (16, i) })
                cells.SetOpaque(x, y, true, Room - 1);
        for (int x = 11; x <= 15; x++)
            for (int y = 11; y <= 15; y++)
                cells.SetOpen(x, y, Room - 1, false);
        cells.SetOpen(11, 11, Room, true);
        Assert.False(Shows(cells, 2, 11, Room - 1));
        cells.SetOpaque(10, 11, false, Room - 1);
        Assert.True(Shows(cells, 2, 11, Room - 1));
    }

    [Fact]
    public void ALampOutsideIsSeen()
    {
        ArrayCells cells = Hut();
        Assert.True(LampSight.Shows(cells, 29, 20, 8, 20, 20, Room, 4));
        Assert.True(LampSight.Shows(cells, 20, 20, 1, 20, 20, Room, 4)); // straight below it
        Assert.False(LampSight.Shows(cells, 13, 2, Room, 13, 18, Room, 1)); // behind the room
    }
}
