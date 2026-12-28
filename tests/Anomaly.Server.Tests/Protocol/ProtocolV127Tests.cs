using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 127: the shapes of the cells in MapGrid and Delta, the own mob's pass flags, and the client's guesses of a door and a push over the shapes.</summary>
public class ProtocolV127Tests
{
    private static readonly WalkBox Crate = new(-60, -50, 60, 50, 0, 100, 1, BoxKind.Climbed, 1);
    private static readonly WalkBox DoorBox = new(-128, -20, 128, 20, 0, 256, 2, BoxKind.Door, 1);
    private static readonly WalkBox Pane = new(-128, 120, 128, 128, 0, 200, 2, BoxKind.None, 2);

    private static MapGrid Room(params (int Cell, ushort Shape)[] cells)
    {
        var grid = new MapGrid { Tick = 1, Width = 5, Height = 1, Levels = 1, SolidBits = new byte[1] };
        grid.TurfTypes.Add("/turf/open/floor");
        grid.Runs.Add(new TurfRun(5, 0));
        grid.Shapes.Add(new WalkTile([Crate]));
        grid.Shapes.Add(new WalkTile([DoorBox]));
        var shapes = new ushort[5];
        foreach ((int cell, ushort shape) in cells)
        {
            shapes[cell] = shape;
            grid.SolidBits[0] |= (byte)(1 << cell);
        }
        foreach (ushort shape in shapes)
            grid.ShapeRuns.Add(new TurfRun(1, shape));
        return grid;
    }

    private static ReplicaWorld Replica(params (int Cell, ushort Shape)[] cells)
    {
        Assert.True(Codec.TryDecode(Codec.Encode(Room(cells)), out MapGrid grid, out ProtocolError error), error.ToString());
        var replica = new ReplicaWorld();
        replica.Apply(grid);
        return replica;
    }

    [Fact]
    public void AMapGridCarriesTheShapesAndACellWithoutOneIsAsItsFlagsSay()
    {
        ReplicaWorld replica = Replica((1, 1), (3, 2), (4, 0));
        Assert.Equal(WalkTile.Empty, replica.ShapeAt(1, 1, 1));
        Assert.Equal(new WalkTile([Crate]), replica.ShapeAt(2, 1, 1));
        Assert.Equal(new WalkTile([DoorBox]), replica.ShapeAt(4, 1, 1));
        Assert.Equal(WalkTile.Wall, replica.ShapeAt(5, 1, 1)); // solid, and no shape of its own
        Assert.Equal(WalkTile.Wall, replica.ShapeAt(6, 1, 1)); // off the map
    }

    [Fact]
    public void ADeltaAddsShapesAndChangesCells()
    {
        var d = new Delta { Tick = 4, FirstNewShape = 3 };
        d.NewShapes.Add(new WalkTile([Crate, Pane]));
        d.CellShapeChanged.Add(new CellShapeChange(2, 1, 1, 3));
        d.CellShapeChanged.Add(new CellShapeChange(4, 1, 1, 0));
        d.CellShapeChanged.Add(new CellShapeChange(5, 1, 1, 2, 14));
        Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta back, out ProtocolError error), error.ToString());
        Assert.Equal(3u, back.FirstNewShape);
        Assert.Equal(d.NewShapes, back.NewShapes);
        Assert.Equal(d.CellShapeChanged, back.CellShapeChanged);
    }

    /// <summary>Version 131: boxes that are in nobody's way travel with the others, behind them, and mean the same on the other side.</summary>
    [Fact]
    public void ABedAChairAndTheFrameOfAnOpenDoorCome()
    {
        var bed = new WalkBox(-40, -110, 40, 110, 0, 72, 0, BoxKind.Low | BoxKind.Things, 1);
        var frame = new WalkBox(-128, -128, -102, -95, 0, 256, 2, BoxKind.GateNorthSouth, 2);
        var tile = new WalkTile([bed, frame, bed with { Kind = BoxKind.Things, Top = 120, Thing = 3 }]);
        var d = new Delta { Tick = 4, FirstNewShape = 1 };
        d.NewShapes.Add(tile);
        Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta back, out ProtocolError error), error.ToString());
        WalkTile read = Assert.Single(back.NewShapes);
        Assert.Equal(tile, read);
        Assert.Equal([frame], read.Boxes.ToArray());
        Assert.True(read.StopsThings);
        Assert.Equal(72, read.LiftAt(0, 0, passes: 0));
    }

    /// <summary>Version 131: a door says ahead how its cell will be: so it is for the frames from that tick on, until the tick's own Delta has what it is.</summary>
    [Fact]
    public void ACellIsAsItsDoorSaidFromTheTickOnThatItNamed()
    {
        ReplicaWorld replica = Replica((3, 2));
        replica.Apply(Msg.Snapshot(10, 5, 0, new[] { "/mob/living/carbon/human" }, Msg.State(5, 0, 1, 1)));
        WalkTile shut = new([DoorBox]), crate = new([Crate]);
        WalkTile At(long tick)
        {
            replica.GuessFrame = (uint)(tick - replica.Tick);
            Assert.Equal(tick, replica.TickOfFrame(replica.GuessFrame));
            return replica.ShapeAt(4, 1, 1);
        }
        replica.GuessDoorOpening(7, 4, 1, 1, 9); // the client thought it would open in tick 19
        Delta said = Msg.Delta(11);
        said.CellShapeChanged.Add(new CellShapeChange(4, 1, 1, 1, 4));
        replica.Apply(said);
        Assert.Equal(shut, At(14));
        Assert.Equal(crate, At(15)); // the server knows better
        Assert.Equal(crate, At(20));
        for (int tick = 12; tick <= 14; tick++)
            replica.Apply(Msg.Delta(tick));
        Assert.Equal(crate, At(15));
        replica.Apply(Msg.Delta(15)); // nothing came of it
        Assert.Equal(shut, At(16));
    }

    [Fact]
    public void ABoxOutsideItsTileOrOfAKindThereIsNotIsRefused()
    {
        foreach (WalkBox bad in new[] { Crate with { East = -60 }, Crate with { Bottom = 101 }, Crate with { Kind = BoxKind.GateNorthSouth | BoxKind.GateEastWest }, Crate with { North = 129 } })
        {
            var d = new Delta { Tick = 4, FirstNewShape = 1 };
            d.NewShapes.Add(new WalkTile([bad]));
            Assert.Throws<ProtocolException>(() => Codec.Encode(d));
        }
    }

    [Theory]
    [InlineData((ushort)0)]
    [InlineData((ushort)1)]
    [InlineData(ushort.MaxValue)]
    public void ThePassFlagsRoundTrip(ushort passes)
    {
        var d = new Delta { Tick = 4, Own = new OwnBlock { HasMotion = true, Motion = MotionState.AtTile(5, 5, 1), Params = MotionParams.DefaultRun with { PassesFlaps = true, Passes = passes } } };
        Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta back, out ProtocolError error), error.ToString());
        Assert.Equal(passes, back.Own.Params.Passes);
        Assert.True(back.Own.Params.PassesFlaps);
    }

    [Fact]
    public void AGuessedPushMovesTheBoxesFromItsFrameOnAndAGuessedDoorLosesItsLeaves()
    {
        ReplicaWorld replica = Replica((1, 1), (3, 2));
        replica.GuessFrame = 9;
        replica.GuessPushed(2, 1, 3, 1, 1, 1, 10);
        Assert.Equal(new WalkTile([Crate]), replica.ShapeAt(2, 1, 1));
        replica.GuessFrame = 10;
        Assert.Equal(0, replica.ShapeAt(2, 1, 1).Boxes.Length);
        WalkBox moved = Assert.Single(replica.ShapeAt(3, 1, 1).Boxes.ToArray());
        Assert.Equal(Crate with { Thing = moved.Thing }, moved);
        Assert.False(replica.IsSolid(2, 1, 1));
        Assert.True(replica.IsSolid(3, 1, 1));

        // pushed on once more: the frames between still find it where it was then
        replica.GuessPushed(3, 1, 2, 1, 1, moved.Thing, 12);
        Assert.True(replica.IsSolid(3, 1, 1));
        replica.GuessFrame = 12;
        Assert.Equal(0, replica.ShapeAt(3, 1, 1).Boxes.Length);
        Assert.Single(replica.ShapeAt(2, 1, 1).Boxes.ToArray());
        replica.ClearPushGuess(2, 1, 3, 1, 1, 10);
        replica.ClearPushGuess(3, 1, 2, 1, 1, 12);
        Assert.Equal(new WalkTile([Crate]), replica.ShapeAt(2, 1, 1));

        replica.GuessDoorOpening(7, 4, 1, 1, 20);
        Assert.Equal(1, replica.ShapeAt(4, 1, 1).Boxes.Length);
        replica.GuessFrame = 20;
        Assert.Equal(0, replica.ShapeAt(4, 1, 1).Boxes.Length);
        Assert.False(replica.IsSolid(4, 1, 1));
        replica.ClearPassable(4, 1, 1);
        Assert.False(replica.IsSolid(4, 1, 1) && replica.ShapeAt(4, 1, 1).Boxes.Length == 0);
        Assert.Equal(1, replica.ShapeAt(4, 1, 1).Boxes.Length);
    }
}
