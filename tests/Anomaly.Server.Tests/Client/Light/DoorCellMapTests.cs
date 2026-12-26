using Anomaly.Client.Shared.Light;

namespace Anomaly.Server.Tests.Client.Light;

/// <summary>The kept door cells (<see cref="DoorCellMap"/>) are what a fresh fill gives after every way a door changes, on every level, and only the changed cells are read.</summary>
public class DoorCellMapTests
{
    private const byte North = 1, East = 4;
    private const int Side = 12, Levels = 9;

    [Fact]
    public void ADoorOnAnotherLevelIsFollowed()
    {
        var station = new Station();
        station.Door(5, 5, 4, North);
        station.Door(7, 3, 8, East);
        DoorCellMap map = station.Kept();

        station.Opaque.Remove((7, 3, 8)); // opens, four levels from the one the player is on
        map.Touch(7, 3, 8);
        Assert.Equal(new[] { (7, 3, 8) }, map.Update());
        station.AssertCurrent(map);

        station.Opaque.Add((7, 3, 8)); // and shuts
        map.Touch(7, 3, 8);
        Assert.Equal(new[] { (7, 3, 8) }, map.Update());
        station.AssertCurrent(map);
        Assert.Empty(map.Update());
    }

    [Fact]
    public void ADoorBuiltTurnedOrTakenDownIsFollowed()
    {
        var station = new Station();
        DoorCellMap map = station.Kept();

        // the cell turns opaque in one message and the door's face is known in a later frame
        station.Opaque.Add((4, 6, 2));
        map.Touch(4, 6, 2);
        Assert.Empty(map.Update());
        station.Faces[(4, 6, 2)] = North;
        map.Touch(4, 6, 2);
        Assert.Single(map.Update());
        station.AssertCurrent(map);

        station.Faces[(4, 6, 2)] = East;
        map.Touch(4, 6, 2);
        Assert.Single(map.Update());
        station.AssertCurrent(map);

        // taken down behind a wall: the cell stays opaque and holds no door
        station.Faces.Remove((4, 6, 2));
        map.Touch(4, 6, 2);
        Assert.Single(map.Update());
        station.AssertCurrent(map);
    }

    [Fact]
    public void ACurtainsPlaneFollowsTheCellsBesideIt()
    {
        var station = new Station();
        station.Opaque.Add((5, 5, 4)); // opaque by a thing in it, between walls to the west and the east
        station.Things.Add((5, 5, 4));
        station.Opaque.Add((4, 5, 4));
        station.Opaque.Add((6, 5, 4));
        DoorCellMap map = station.Kept();

        foreach ((int x, int y, bool wall) in new[] { (4, 5, false), (6, 5, false), (5, 4, true), (5, 6, true) }) // now to the south and the north
        {
            if (wall)
                station.Opaque.Add((x, y, 4));
            else
                station.Opaque.Remove((x, y, 4));
            map.Touch(x, y, 4);
        }
        Assert.Equal(new[] { (5, 5, 4) }, map.Update());
        station.AssertCurrent(map);

        station.Things.Clear(); // a wall is built in its place: opaque as before, and without a plane
        map.Touch(5, 5, 4);
        Assert.Equal(new[] { (5, 5, 4) }, map.Update());
        station.AssertCurrent(map);
    }

    [Fact]
    public void AChangeOfLevelReadsNoCell()
    {
        var station = new Station();
        station.Door(5, 5, 4, North);
        DoorCellMap map = station.Kept();
        station.Reads = 0;
        for (int z = 1; z <= Levels; z++)
            map.Level(z);
        Assert.Empty(map.Update());
        Assert.Equal(0, station.Reads);

        map.Touch(5, 5, 4); // touched and the same as before: it and its neighbours are read, not the level
        Assert.Empty(map.Update());
        Assert.InRange(station.Reads, 1, 10);
    }

    [Fact]
    public void ALevelFirstAskedForAfterAChangeIsCurrent()
    {
        var station = new Station();
        var map = new DoorCellMap(station, station.FaceAt);
        station.Door(5, 5, 3, North);
        map.Touch(5, 5, 3); // no texels of it are kept yet
        Assert.Empty(map.Update());
        station.AssertCurrent(map);
    }

    [Fact]
    public void CellsOffTheMapAreLeftOut()
    {
        var station = new Station();
        DoorCellMap map = station.Kept();
        foreach ((int x, int y) in new[] { (0, 1), (1, 0), (Side + 1, 1), (1, Side + 1), (-3, -3) })
            map.Touch(x, y, 1);
        Assert.Empty(map.Update());
        station.AssertCurrent(map);
    }

    private sealed class Station : ILightCells
    {
        public readonly HashSet<(int, int, int)> Opaque = new();
        public readonly HashSet<(int, int, int)> Things = new();
        public readonly Dictionary<(int, int, int), byte> Faces = new();
        public int Reads;

        public int MaxX => Side;

        public int MaxY => Side;

        public bool IsOpaque(int x, int y, int z)
        {
            Reads++;
            return Opaque.Contains((x, y, z));
        }

        public uint BaseLight(int x, int y, int z) => 0;

        public bool IsSpaceTurf(int x, int y, int z) => false;

        public bool IsWallTurf(int x, int y, int z) => Opaque.Contains((x, y, z)) && !Things.Contains((x, y, z));

        public byte FaceAt(int x, int y, int z) => Faces.GetValueOrDefault((x, y, z));

        public void Door(int x, int y, int z, byte face)
        {
            Opaque.Add((x, y, z));
            Faces[(x, y, z)] = face;
        }

        public DoorCellMap Kept()
        {
            var map = new DoorCellMap(this, FaceAt);
            for (int z = 1; z <= Levels; z++)
                map.Level(z);
            return map;
        }

        public void AssertCurrent(DoorCellMap map)
        {
            for (int z = 1; z <= Levels; z++)
            {
                var fresh = new byte[(Side + 1) * (Side + 1)];
                DoorCellLight.Fill(fresh, this, z, FaceAt);
                Assert.Equal(fresh, map.Level(z));
            }
        }
    }
}
