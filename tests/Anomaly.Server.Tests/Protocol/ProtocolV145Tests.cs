using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>
/// Protocol version 145 (docs/ai/specs/protocol.md section 149): coordinates past a level that is stored whole, a map with grids of open space, and what a replica makes of
/// both: a tile nobody told it of is plain space, and the first change in a block of 16 by 16 tiles adds the block.
/// </summary>
public class ProtocolV145Tests
{
    private const int Shut = 0, Through = 1; // the shapes of plain space: with a level below it, and on a grid's lowest level
    private static readonly WalkTile Hole = new([], through: true);

    // Six levels of 20 by 20 tiles: level 1 for itself, 2 to 6 a grid with a field on 4 that goes on to -40 and 60 on every side. Space is type 0 and hull type 1.
    private static readonly TileGrid Grid = new(2, 6, 4, 4, -40, -40, 60, 60);
    private static readonly TileState Plain = new(0, 7, 0, 1, Through, false), Hull = new(1, 9, CellFlags.Opaque, 0, Shut, true);

    private static MapGrid OpenMap(params BlockAt[] blocks)
    {
        var map = new MapGrid { Tick = 5, Width = 20, Height = 20, Levels = 6, Plain = Plain };
        map.TurfTypes.AddRange(["/turf/open/space/basic", "/turf/closed/wall"]);
        map.BaseLights.Add(new BaseLight(0x10203040));
        map.Shapes.Add(Hole);
        map.Grids.Add(Grid);
        map.Blocks.AddRange(blocks);
        // the fields are hull, the first tile of every block hull and the rest of it plain
        List<TileState> tiles = [.. Enumerable.Repeat(Hull, 2 * 400)];
        foreach (BlockAt block in blocks)
            tiles.AddRange(Enumerable.Range(0, BlockAt.Cells).Select(i => i == 0 ? Hull : Plain.On(block.Z, map.Cells)));
        Fill(map, tiles);
        return map;
    }

    internal static void Fill(MapGrid map, List<TileState> tiles)
    {
        map.SolidBits = new byte[(tiles.Count + 7) / 8];
        for (int i = 0; i < tiles.Count; i++)
            if (tiles[i].Solid) map.SolidBits[i >> 3] |= (byte)(1 << (i & 7));
        foreach ((List<TurfRun> runs, Func<TileState, int> of) in new (List<TurfRun>, Func<TileState, int>)[]
                 {
                     (map.Runs, t => t.TypeIndex), (map.AppearanceRuns, t => (int)t.Appearance), (map.FlagRuns, t => t.Flags), (map.BaseLightRuns, t => t.BaseLight), (map.ShapeRuns, t => t.Shape),
                 })
            for (int from = 0, i = 1; i <= tiles.Count; i++)
                if (i == tiles.Count || of(tiles[i]) != of(tiles[from]))
                {
                    runs.Add(new TurfRun(i - from, of(tiles[from])));
                    from = i;
                }
    }

    private static MapGrid RoundTrip(MapGrid map)
    {
        byte[] bytes = Codec.Encode(map);
        Assert.True(Codec.TryDecode(bytes, out MapGrid back, out ProtocolError error), error.ToString());
        Msg.AssertEqual(map, back);
        Assert.Equal(map.Grids, back.Grids);
        Assert.Equal(map.Blocks, back.Blocks);
        Assert.Equal(map.Plain, back.Plain);
        Assert.Equal(bytes, Codec.Encode(back));
        return back;
    }

    internal static ReplicaWorld ReplicaOf(MapGrid map)
    {
        var replica = new ReplicaWorld();
        Assert.True(replica.TryApply(Codec.Encode(map), out _, out ProtocolError error), error.ToString());
        Snapshot snapshot = Msg.Snapshot(map.Tick, 0, 0, ["/mob"]);
        for (int i = 0; i < 12; i++)
            snapshot.Appearances.Add(new AppearanceEntry());
        Assert.True(replica.TryApply(Codec.Encode(snapshot), out _, out error), error.ToString());
        return replica;
    }

    private static void Apply(ReplicaWorld replica, Delta delta) => Assert.True(replica.TryApply(Codec.Encode(delta), out _, out ProtocolError error), error.ToString());

    private static int At(byte[] bytes, params byte[] part) => bytes.AsSpan().IndexOf(part);

    // ---- coordinates ----

    [Theory]
    [InlineData(1, new byte[] { 1 })]
    [InlineData(255, new byte[] { 0xFF, 0x01 })]
    [InlineData(300, new byte[] { 0xAC, 0x02 })]
    [InlineData(Limits.MaxTile, new byte[] { 0x80, 0x80, 0x01 })]
    [InlineData(0, new byte[] { 0, 0 })]
    [InlineData(-5, new byte[] { 0, 5 })]
    [InlineData(Limits.MinTile, new byte[] { 0, 0xFF, 0x7F })]
    public void ATilesCoordinateGoesBelowZeroAfterAZero(int tile, byte[] wire)
    {
        Delta d = Msg.Delta(4);
        d.SolidChanged.Add(new CellSolidChange(tile, 77, 3, true));
        byte[] bytes = Codec.Encode(d);
        Assert.True(At(bytes, [.. wire, 77, 3, 1]) > 0, Convert.ToHexString(bytes));
        Assert.True(Codec.TryDecode(bytes, out Delta back, out ProtocolError error), error.ToString());
        Assert.Equal(d.SolidChanged, back.SolidChanged);
    }

    [Theory]
    [InlineData(1, new byte[] { 1 })]
    [InlineData(255, new byte[] { 0xFF })]
    [InlineData(0, new byte[] { 0, 0 })]
    [InlineData(-5, new byte[] { 0, 9 })]
    [InlineData(256, new byte[] { 0, 0x80, 0x04 })]
    [InlineData(Limits.MaxTile, new byte[] { 0, 0x80, 0x80, 0x02 })]
    public void AClicksTileTakesOneByteInsideAField(int tile, byte[] wire)
    {
        var click = new ActionMessage(1, ActionKind.Click, 0, ClickButton.Left, ClickModifiers.None, null) { TargetKind = TargetKind.Turf, TurfX = 77, TurfY = tile, TurfZ = 300 };
        byte[] bytes = Codec.Encode(click);
        Assert.True(At(bytes, [77, .. wire, 0xAC, 0x02]) > 0, Convert.ToHexString(bytes));
        Assert.True(Codec.TryDecode(bytes, out ActionMessage back, out ProtocolError error), error.ToString());
        Assert.Equal(click, back);
    }

    [Fact]
    public void ATileThatIsNotInItsShortestFormIsMalformed()
    {
        var click = new ActionMessage(1, ActionKind.Click, 0, ClickButton.Left, ClickModifiers.None, null) { TargetKind = TargetKind.Turf, TurfX = 77, TurfY = 78, TurfZ = 79 };
        byte[] bytes = Codec.Encode(click);
        int at = At(bytes, 77, 78, 79);
        byte[] far = [.. bytes[..at], 0, 0x9A, 0x01, .. bytes[(at + 1)..]]; // 77 as zigzag, after the 0 of a tile outside a field
        Assert.False(Codec.TryDecode(far, out ActionMessage _, out ProtocolError error));
        Assert.Equal(ProtocolError.BadValue, error);
        byte[] past = [.. bytes[..at], 0, 0x82, 0x80, 0x02, .. bytes[(at + 1)..]]; // 16385
        Assert.False(Codec.TryDecode(past, out ActionMessage _, out error));
        Assert.Equal(ProtocolError.BadValue, error);
    }

    [Fact]
    public void PositionsReachBothEndsOfOpenSpaceAndAreTwoNumbersInsideAField()
    {
        // the middle of tile 255 is 65280; its west edge is the last position of a field's 254
        foreach ((int x, int y, bool near) in new[]
                 {
                     (256, 256, true), (128, 65407, true), (127, 256, false), (0, 0, false), (-7000, 65408, false), (Limits.MinPosSubunits, Limits.MaxPosSubunits, false),
                 })
        {
            EntityState body = Msg.State(1, x: MotionMath.TileOf(x), y: MotionMath.TileOf(y), z: 3) with { HasPos = true, PosX = x, PosY = y };
            byte[] bytes = Codec.Encode(Msg.Snapshot(5, 0, 0, ["/mob"], body));
            Assert.True(Codec.TryDecode(bytes, out Snapshot back, out ProtocolError error), error.ToString());
            Assert.Equal(body, back.Entities[0]);
            byte[] pair = [(byte)x, (byte)(x >> 8), (byte)y, (byte)(y >> 8)];
            Assert.Equal(near, At(bytes, 0xFF, 0xFF) < 0);
            if (!near)
                continue;
            int at = At(bytes, pair);
            var w = new Msg.RawWriter();
            w.VarInt(x).VarInt(y);
            byte[] far = [.. bytes[..at], 0xFF, 0xFF, .. w.ToArray(), .. bytes[(at + 4)..]];
            Assert.False(Codec.TryDecode(far, out Snapshot _, out error));
        }
    }

    [Fact]
    public void AThingInTheMiddleOfItsTileHasNoPlaceOfItsOwnWhichIsNotThePlaceZero()
    {
        foreach ((int x, int y) in new[] { (EntityChange.NoPlace, EntityChange.NoPlace), (0, 0), (-300, 5) })
        {
            Delta d = Msg.Delta(6, changed: [new EntityChange { Id = 3, Mask = NetField.Pos | NetField.Yaw, PosX = x, PosY = y }]);
            Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta back, out ProtocolError error), error.ToString());
            Assert.Equal((x, y), (back.Changed[0].PosX, back.Changed[0].PosY));
        }
    }

    [Theory]
    [InlineData(-5.5f, 12000.25f, 900, true)]
    [InlineData(Limits.MinTile - 0.5f, Limits.MaxTile + 0.5f, Limits.MaxMapLevels, true)]
    [InlineData(Limits.MinTile - 1.5f, 5f, 1, false)]
    [InlineData(5f, Limits.MaxTile + 1.5f, 1, false)]
    public void AThingFliesAsFarAsOpenSpaceGoes(float x, float y, int z, bool there)
    {
        EntityState thing = Msg.State(1, x: 5, y: 5, z: z) with { Flight = new FlightArc(8, x, y, z, 12f, -0.4f, 0.3f, 0f, 0f) };
        Snapshot snapshot = Msg.Snapshot(5, 0, 0, ["/obj/item/wrench"], thing);
        if (!there)
        {
            Assert.Throws<ProtocolException>(() => Codec.Encode(snapshot));
            return;
        }
        Assert.True(Codec.TryDecode(Codec.Encode(snapshot), out Snapshot back, out ProtocolError error), error.ToString());
        Assert.Equal(thing.Flight, back.Entities[0].Flight);
    }

    [Fact]
    public void AirSoundsAndGasReportsReachOutThere()
    {
        var air = new AirflowUpdate();
        air.Runs.Add(new AirflowRun(-3, 4000, 900, [Airflow.Pack(1f, 0f, 0f, 3), Airflow.Unchanged, Airflow.Clear]));
        air.Vents.Add(new AirflowVent(260, -12, 900, AirflowVents.Pack(AirflowVentKind.Out, 2)));
        Assert.True(Codec.TryDecode(Codec.Encode(air), out AirflowUpdate airBack, out ProtocolError error), error.ToString());
        Assert.Equal((-3, 4000, 900), (airBack.Runs[0].X0, airBack.Runs[0].Y, airBack.Runs[0].Z));
        Assert.Equal(air.Runs[0].Cells, airBack.Runs[0].Cells);
        Assert.Equal(air.Vents, airBack.Vents);

        var sounds = new Sounds();
        sounds.Events.Add(new SoundEvent { Kind = SoundKind.Play, Channel = 7, Path = 1, Volume = 50, Positional = true, X = -90, Y = 16000, Z = 12000 });
        Assert.True(Codec.TryDecode(Codec.Encode(sounds), out Sounds soundsBack, out error), error.ToString());
        Assert.Equal(sounds.Events, soundsBack.Events);

        var gas = new DevGasReport { X0 = -7, Y0 = 250, Z = 5000, Width = 1, Height = 1 };
        gas.Cells.Add(new DevGasCell(DevCellKind.Space, 0f, 2.7f, []));
        Assert.True(Codec.TryDecode(Codec.Encode(gas), out DevGasReport gasBack, out error), error.ToString());
        Assert.Equal((-7, 250, 5000), (gasBack.X0, gasBack.Y0, gasBack.Z));
    }

    // ---- a map with open space ----

    [Fact]
    public void AMapWithOpenSpaceRoundTripsAndSaysNothingOfTheEmptyBlocks()
    {
        BlockAt west = BlockAt.Of(-20, 3, 4), up = BlockAt.Of(5, 5, 6);
        MapGrid map = OpenMap(west, up);
        Assert.Equal((2, 2 * 400 + 2 * 256), (map.FieldCount, map.CellCount));
        MapGrid back = RoundTrip(map);
        Assert.Equal(map.CellCount, back.ExpandCells().Length);
        Assert.True(back.Cells.IndexOf(-20, 3, 4) >= MapCells.FirstOfBlocks);
        Assert.Equal(-1, back.Cells.IndexOf(-20, 3, 5));

        // a map of whole levels has one byte more than before: no grids
        MapGrid flat = Msg.FlatMap(20, 20, 2);
        byte[] bytes = Codec.Encode(flat);
        Assert.Equal([3, 7, 20, 20, 2, 0, 0, 0, 0, 1], bytes[..10]);
        RoundTrip(flat);

        // and thousands of levels of nothing cost only what is said of them
        MapGrid high = OpenMap();
        high.Levels = Limits.MaxMapLevels;
        high.Grids[0] = Grid with { High = Limits.MaxMapLevels };
        Assert.InRange(Codec.Encode(high).Length, 1, Codec.Encode(OpenMap()).Length + 8);
        RoundTrip(high);
    }

    [Fact]
    public void AMapWhoseOpenSpaceMakesNoSenseIsRefused()
    {
        BlockAt block = BlockAt.Of(-20, 3, 4);
        void Refused(Action<MapGrid> spoil)
        {
            MapGrid map = OpenMap(block);
            spoil(map);
            Assert.Throws<ProtocolException>(() => Codec.Encode(map));
        }

        Refused(m => m.Grids[0] = Grid with { High = 7 }); // a level that the map has not
        Refused(m => m.Grids[0] = Grid with { Low = 0 });
        Refused(m => m.Grids[0] = Grid with { FieldHigh = 7 });
        Refused(m => m.Grids[0] = Grid with { MinX = 61 }); // no tile
        Refused(m => m.Grids[0] = Grid with { MinX = Limits.MinTile - 1 });
        Refused(m => m.Grids[0] = Grid with { Rim = 256 });
        Refused(m => m.Grids.Add(new TileGrid(6, 6, 1, 0, 1, 1, 5, 5))); // a level of another grid
        Refused(m => m.Blocks.Add(block)); // twice
        Refused(m => m.Blocks[0] = BlockAt.Of(5, 5, 4)); // a block of the field's
        Refused(m => m.Blocks[0] = BlockAt.Of(-60, 5, 4)); // past the grid's end
        Refused(m => m.Blocks[0] = BlockAt.Of(5, 5, 1)); // a level of no grid
        Refused(m => m.Plain = Plain with { Solid = true });
        Refused(m => m.Plain = Plain with { TypeIndex = 2 }); // outside the tables
        Refused(m => m.Plain = Plain with { BaseLight = 2 });
        Refused(m => m.Plain = Plain with { Shape = 2 });
        Refused(m => m.Grids.Clear()); // no grid, but something about open space

        MapGrid many = Msg.FlatMap(1, 1, Limits.MaxMapFields + 1);
        Assert.Throws<ProtocolException>(() => Codec.Encode(many));
        many = Msg.FlatMap(1, 1, Limits.MaxMapFields + 1);
        many.Runs[0] = new TurfRun(Limits.MaxMapFields, 0);
        many.Grids.Add(new TileGrid(3, 3, 1, 0, 1, 1, 9, 9));
        RoundTrip(many); // (one of its levels is not stored whole)
    }

    // ---- the replica ----

    [Fact]
    public void WhatNobodyToldTheReplicaIsPlainSpaceAndPastTheEndIsAWall()
    {
        ReplicaWorld replica = ReplicaOf(OpenMap(BlockAt.Of(-20, 3, 4)));
        Assert.Single(replica.Cells.Blocks);
        foreach ((int x, int y, int z) in new[] { (-20, 3, 5), (60, 60, 3), (25, 5, 4), (5, 5, 6), (-18, 4, 4) })
        {
            Assert.True(replica.TryGetTile(x, y, z, out TileState tile));
            Assert.Equal(Plain, tile);
            Assert.False(replica.IsSolid(x, y, z));
            Assert.True(replica.ShapeAt(x, y, z).Through);
            Assert.Equal("/turf/open/space/basic", replica.TurfTypeAt(x, y, z));
            Assert.Equal(TableRef.Public(7), replica.TurfAppearance(x, y, z));
        }
        // nobody gets through the lowest level of a grid, whose floor is all it differs by
        Assert.True(replica.TryGetTile(25, 5, 2, out TileState low));
        Assert.Equal(Plain with { Shape = 0 }, low);
        Assert.False(replica.ShapeAt(25, 5, 2).Through);
        Assert.Equal(0, replica.ShapeAt(25, 5, 2).Boxes.Length);

        Assert.True(replica.IsSolid(-31, 1, 4)); // the block's first tile is hull
        foreach ((int x, int y, int z) in new[] { (61, 5, 4), (5, -41, 5), (0, 5, 1), (21, 5, 1), (5, 5, 0), (5, 5, 7) })
        {
            Assert.True(replica.IsOutsideMap(x, y, z));
            Assert.True(replica.IsSolid(x, y, z));
            Assert.False(replica.TryGetTile(x, y, z, out _));
        }
        Assert.Single(replica.Cells.Blocks); // nothing of that made a block
    }

    [Fact]
    public void TheFirstChangeInABlockAddsItWithItsOtherTilesPlain()
    {
        ReplicaWorld replica = ReplicaOf(OpenMap());
        var heard = new List<(int, int, int)>();
        replica.CellsChanged += cells => heard.AddRange(cells);
        Delta built = Msg.Delta(6);
        built.FirstNewType = 1;
        built.SolidChanged.Add(new CellSolidChange(-7, 30, 5, true));
        built.TurfTypeChanged.Add(new CellTurfTypeChange(-7, 30, 5, 1));
        built.CellShapeChanged.Add(new CellShapeChange(-7, 30, 5, 0));
        built.CellFlagsChanged.Add(new CellFlagsChange(40, 40, 2, CellFlags.Starlight)); // on the lowest level
        Apply(replica, built);

        Assert.Equal([BlockAt.Of(-7, 30, 5), BlockAt.Of(40, 40, 2)], replica.Cells.Blocks);
        Assert.Contains((-7, 30, 5), heard);
        Assert.True(replica.TryGetTile(-7, 30, 5, out TileState hull));
        Assert.Equal(Plain with { TypeIndex = 1, Shape = 0, Solid = true }, hull);
        Assert.True(replica.TryGetTile(-8, 30, 5, out TileState beside));
        Assert.Equal(Plain, beside);
        Assert.True(replica.TryGetTile(40, 40, 2, out TileState lit));
        Assert.Equal(Plain with { Shape = 0, Flags = CellFlags.Starlight }, lit);
        Assert.True(replica.TryGetTile(41, 40, 2, out beside));
        Assert.Equal(Plain with { Shape = 0 }, beside);

        // taken down again it is as the rest; the block stays
        Delta gone = Msg.Delta(7);
        gone.FirstNewType = 1;
        gone.SolidChanged.Add(new CellSolidChange(-7, 30, 5, false));
        gone.TurfTypeChanged.Add(new CellTurfTypeChange(-7, 30, 5, 0));
        gone.CellShapeChanged.Add(new CellShapeChange(-7, 30, 5, Through));
        Apply(replica, gone);
        Assert.True(replica.TryGetTile(-7, 30, 5, out hull));
        Assert.Equal(Plain, hull);
        Assert.Equal(2, replica.Cells.Blocks.Count);

        Delta outside = Msg.Delta(8);
        outside.FirstNewType = 1;
        outside.SolidChanged.Add(new CellSolidChange(61, 5, 4, true));
        Assert.Throws<ProtocolException>(() => replica.Apply(outside));
    }

    [Fact]
    public void AGrowthThatAddsOnlyOpenSpaceKeepsTheTilesAndTheBlocks()
    {
        ReplicaWorld replica = ReplicaOf(OpenMap(BlockAt.Of(-20, 3, 4)));
        MapGrid growth = OpenMap();
        (growth.Tick, growth.Levels, growth.GrownFromWidth, growth.GrownFromHeight, growth.GrownFromLevels) = (6, 9, 20, 20, 6);
        growth.Grids.Add(new TileGrid(7, 9, 1, 0, -5, -5, 5, 5, 1));
        growth.Runs.Clear();
        growth.AppearanceRuns.Clear();
        growth.FlagRuns.Clear();
        growth.BaseLightRuns.Clear();
        growth.ShapeRuns.Clear();
        growth.SolidBits = [];
        Assert.Equal(0, growth.SentCellCount);
        RoundTrip(growth);
        MapGrowth? grown = null;
        replica.MapGrown += g => grown = g;
        Assert.True(replica.TryApply(Codec.Encode(growth), out _, out ProtocolError error), error.ToString());
        Apply(replica, new Delta { Tick = 6, FirstNewType = 1 });

        Assert.Equal((6, 9), (grown.Value.OldLevels, grown.Value.Levels));
        Assert.True(replica.IsSolid(-31, 1, 4));
        Assert.True(replica.IsSolid(5, 5, 4));
        Assert.True(replica.TryGetTile(-5, 5, 8, out TileState tile));
        Assert.Equal(Plain, tile);
        Assert.True(replica.TryGetTile(-5, 5, 7, out tile));
        Assert.Equal(Plain with { Shape = 0 }, tile); // the new grid does not stand on the one below it
        Assert.True(replica.IsOutsideMap(6, 5, 8));

        // a grid the client has cannot change, and neither can plain space
        foreach (Action<MapGrid> spoil in new Action<MapGrid>[] { m => m.Grids[0] = Grid with { MaxX = 61 }, m => m.Plain = Plain with { Appearance = 8 } })
        {
            MapGrid wrong = OpenMap();
            (wrong.Tick, wrong.Levels, wrong.GrownFromWidth, wrong.GrownFromHeight, wrong.GrownFromLevels) = (7, 10, 20, 20, 9);
            wrong.Grids.Add(growth.Grids[1]);
            wrong.Grids.Add(new TileGrid(10, 10, 1, 0, 1, 1, 5, 5));
            wrong.Runs.Clear();
            wrong.AppearanceRuns.Clear();
            wrong.FlagRuns.Clear();
            wrong.BaseLightRuns.Clear();
            wrong.ShapeRuns.Clear();
            wrong.SolidBits = [];
            spoil(wrong);
            Assert.Throws<ProtocolException>(() => replica.Apply(wrong));
        }
    }

    [Fact]
    public void LevelsStandOnEachOtherInsideAGridAndNowhereElse()
    {
        ReplicaWorld replica = ReplicaOf(OpenMap(BlockAt.Of(5, 5, 6)));
        Assert.Equal([false, false, true, true, true, true, false], Enumerable.Range(1, 7).Select(replica.IsLinkedBelow));
        Assert.True(replica.SameStack(2, 6));
        Assert.False(replica.SameStack(1, 2));
        Assert.Equal(4, replica.NextOver(5, 5, 2)); // the field
        Assert.Equal(6, replica.NextOver(5, 5, 4)); // the block, past a level with nothing
        Assert.Equal(0, replica.NextOver(25, 25, 2));
        Assert.Equal(0, replica.NextOver(5, 5, 1));
    }

    [Fact]
    public void TheSkyShinesThroughPlainSpaceAndPastWhatHangsHigh()
    {
        MapGrid map = OpenMap();
        (map.Levels, map.Grids[0]) = (4000, Grid with { High = 4000 });
        ReplicaWorld replica = ReplicaOf(map);
        Delta lit = Msg.Delta(6);
        lit.FirstNewType = 1;
        foreach ((int x, int y) in new[] { (25, 25), (26, 25), (5, 5) })
            lit.CellFlagsChanged.Add(new CellFlagsChange(x, y, 2, CellFlags.Starlight));
        Apply(replica, lit);
        Assert.True(replica.ReceivesExteriorLight(25, 25, 2));
        Assert.False(replica.ReceivesExteriorLight(5, 5, 2)); // hull on the field over it
        Delta built = Msg.Delta(7);
        built.FirstNewType = 1;
        built.TurfTypeChanged.AddRange([new CellTurfTypeChange(25, 25, 2 + ReplicaWorld.SkyReach, 1), new CellTurfTypeChange(26, 25, 3 + ReplicaWorld.SkyReach, 1)]);
        Apply(replica, built);
        Assert.False(replica.ReceivesExteriorLight(25, 25, 2));
        Assert.True(replica.ReceivesExteriorLight(26, 25, 2));
    }

    [Fact]
    public void RandomMapsRoundTripAndEveryCutOrSpoiltOneIsRefusedOrReadsTheSameAgain()
    {
        var rng = new Random(145);
        for (int n = 0; n < 60; n++)
        {
            int size = rng.Next(1, 40), levels = rng.Next(2, 60);
            var map = new MapGrid { Tick = n, Width = size, Height = size, Levels = levels };
            map.TurfTypes.AddRange(["/a", "/b", "/c"]);
            map.BaseLights.Add(new BaseLight(5));
            map.Shapes.Add(Hole);
            for (int z = rng.Next(1, 4); z <= levels; z += rng.Next(1, 4))
            {
                int high = Math.Min(levels, z + rng.Next(0, 20)), first = rng.Next(z, high + 1), last = rng.Next(3) == 0 ? first - 1 : rng.Next(first, high + 1);
                (first, last) = last < first ? (1, 0) : (first, last);
                map.Grids.Add(new TileGrid(z, high, first, last, rng.Next(-200, 1), rng.Next(Limits.MinTile, 1), rng.Next(1, 200), rng.Next(1, Limits.MaxTile + 1), rng.Next(0, 9)));
                z = high;
            }
            if (map.FieldCount > Limits.MaxMapFields) continue;
            var cells = new MapCells(size, size, levels, map.Grids);
            for (int b = 0; b < 12; b++)
                if (BlockAt.Of(rng.Next(-220, 220), rng.Next(-300, 300), rng.Next(1, levels + 1)) is var block && cells.IsOpen(block) && !map.Blocks.Contains(block))
                    map.Blocks.Add(block);
            TileState Tile() => new(rng.Next(3), (uint)rng.Next(9), (ushort)rng.Next(2), (ushort)rng.Next(2), (ushort)rng.Next(2), rng.Next(2) == 0);
            if (map.Grids.Count > 0) map.Plain = Tile() with { Solid = false };
            var tiles = new List<TileState>();
            while (tiles.Count < map.CellCount)
                tiles.AddRange(Enumerable.Repeat(Tile(), Math.Min(rng.Next(1, 200), map.CellCount - tiles.Count)));
            Fill(map, tiles);
            RoundTrip(map);

            ReplicaWorld replica = ReplicaOf(map);
            for (int k = 0; k < 200; k++)
            {
                (int x, int y, int z) = (rng.Next(-210, 210), rng.Next(-310, 310), rng.Next(0, levels + 2));
                int i = map.Cells.IndexOf(x, y, z);
                Assert.Equal(map.Cells.Holds(x, y, z), replica.TryGetTile(x, y, z, out TileState tile));
                if (i >= 0) Assert.Equal(tiles[map.Cells.RowOf(i)], tile);
                else if (map.Cells.Holds(x, y, z)) Assert.Equal(map.Plain.On(z, map.Cells), tile);
            }

            byte[] bytes = Codec.Encode(map);
            for (int k = 0; k < 40; k++)
            {
                byte[] spoilt = k % 2 == 0 ? bytes[..rng.Next(1, bytes.Length)] : [.. bytes];
                if (k % 2 == 1) spoilt[rng.Next(1, Math.Min(bytes.Length, 120))] = (byte)rng.Next(256);
                if (Codec.TryDecode(spoilt, out MapGrid read, out ProtocolError _))
                    Assert.Equal(spoilt, Codec.Encode(read));
            }
        }
    }
}
