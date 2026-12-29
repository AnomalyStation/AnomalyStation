using Anomaly.Core.Motion;
using static Anomaly.Core.Tests.Motion.MotionTest;

namespace Anomaly.Core.Tests.Motion;

/// <summary>How loose things move: on the rope of who drags them, before who pushes them, round corners, over edges and up the stairs.</summary>
public partial class ThingMotionTests
{
    private const int Tile = 256, Man = 1, Crate = 10, Chair = 11, CrateTop = 80, Radius = 45;

    // A run at the server's speed, and what a crate is dragged at (tg's slowdown makes three ticks a tile six more).
    private static readonly MotionParams Runner = Run with { TilesPerTick = 1f / 6f };
    private static readonly MotionParams Dragger = Run with { TilesPerTick = 1f / 12f, Pulling = Crate };

    private static MotionParams Thing(long id, int west, int south, int east, int north, int top = CrateTop, BoxKind kind = BoxKind.Climbed, byte weight = 6)
        => new(0f, MotionStep.CargoRadius, false, 1, Cargo: new Cargo(id, new WalkBox((short)west, (short)south, (short)east, (short)north, 0, (short)top, Kind: kind), weight, true));

    private static MotionState At(int x, int y, int z = 1, int height = 0)
    {
        MotionState s = MotionState.AtTile(0, 0, z);
        (s.X, s.Y, s.Height) = (x, y, height);
        return s;
    }

    private static LevelsView WithCrate(LevelsView view, int x, int y, int z = 1, int height = 0, int half = 70)
    {
        view.Loose.Put(Crate, At(x, y, z, height), Thing(Crate, -half, -48, half, 48));
        return view;
    }

    private static MotionState StateOf(LevelsView view, long id)
    {
        Assert.True(view.Loose.TryGet(id, out MotionState state, out _));
        return state;
    }

    // A tick of somebody who walks, with what they push and drag, in the order of the server and of a prediction.
    private static void Tick(LevelsView view, ref MotionState man, int moveX, int moveY, in MotionParams parameters)
    {
        MotionState before = man;
        var events = new MotionEvents();
        MotionStep.Coast(view, Crate);
        MotionStep.Coast(view, Chair);
        MotionStep.StepPushing(ref man, new MotionInput(0, (sbyte)moveX, (sbyte)moveY, 0, MotionInputFlags.None), in parameters, view, events, Man);
        MotionStep.ChangeLevel(ref man, events, 0, in parameters, view);
        MotionStep.Drag(view, in before, in man, in parameters, Man);
        AssertClear(view, Crate);
        AssertClear(view, Chair);
    }

    // Nothing loose stands in a wall or in another loose thing (by more than what rounding a corner takes).
    private static void AssertClear(LevelsView view, long id)
    {
        if (!view.Loose.TryGet(id, out MotionState s, out MotionParams p))
            return;
        const int corner = 4;
        WalkBox box = p.Cargo.Box;
        (int west, int south, int east, int north) = (s.X + box.West + corner, s.Y + box.South + corner, s.X + box.East - corner, s.Y + box.North - corner);
        for (int ty = MotionMath.TileOf(south); ty <= MotionMath.TileOf(north); ty++)
            for (int tx = MotionMath.TileOf(west); tx <= MotionMath.TileOf(east); tx++)
                foreach (WalkBox other in view.ShapeAt(tx, ty, s.Z).All)
                    if (view.LooseAt(tx, ty, s.Z, other.Thing) != id && other.Top > s.Height && other.Bottom < s.Height + box.Top && (other.Kind & BoxKind.Low) == 0 && MotionStep.Holds(in other, in p, lying: false))
                        Assert.False(tx * Tile + other.West < east && tx * Tile + other.East > west && ty * Tile + other.South < north && ty * Tile + other.North > south,
                            $"thing {id} at ({s.X}, {s.Y}, {s.Height}) stands in a box of tile ({tx}, {ty})");
    }

    [Fact]
    public void ADraggedCrateKeepsItsDistanceAndTheSpeedOfWhoDragsIt()
    {
        LevelsView view = WithCrate(new LevelsView(), 5 * Tile, 5 * Tile);
        MotionState man = At(6 * Tile, 5 * Tile);
        int rope = MotionStep.RopeLength(Thing(Crate, -70, -48, 70, 48), in Dragger);
        Assert.Equal(70 + Radius + 38, rope);
        int last = StateOf(view, Crate).X;
        for (int i = 0; i < 60; i++)
        {
            int from = man.X;
            Tick(view, ref man, 127, 0, in Dragger);
            MotionState crate = StateOf(view, Crate);
            Assert.InRange(crate.X - last, 0, (man.X - from) * 5 / 4 + 3);
            if (i > 25)
            {
                Assert.InRange(man.X - crate.X, rope - 1, rope + 1);
                Assert.InRange(crate.X - last, man.X - from - 1, man.X - from + 1);
            }
            last = crate.X;
        }
        Assert.Equal(5 * Tile, StateOf(view, Crate).Y);
        // it stands when they do
        for (int i = 0; i < 5; i++)
            Tick(view, ref man, 0, 0, in Dragger);
        Assert.Equal(last, StateOf(view, Crate).X);
    }

    // A corridor one tile wide that turns, and another way round: whoever drags a crate walks it close to the inner corner.
    [Theory]
    [InlineData(70, 48)]
    [InlineData(48, 70)]
    [InlineData(100, 100)]
    [InlineData(121, 121)] // as wide as a thing gets
    public void ItComesRoundACornerOfACorridor(int halfX, int halfY)
    {
        var view = new LevelsView();
        for (int x = 1; x <= 20; x++)
            for (int y = 1; y <= 20; y++)
                if (!(y == 5 && x <= 12) && !(x == 12 && y >= 5 && y <= 14) && !(y == 14 && x >= 6 && x <= 12))
                    view.Wall(x, y);
        view.Loose.Put(Crate, At(4 * Tile, 5 * Tile), Thing(Crate, -halfX, -halfY, halfX, halfY));
        MotionState man = At(5 * Tile, 5 * Tile);
        foreach ((int x, int y) in new[] { (12 * Tile - 60, 5 * Tile + 60), (12 * Tile - 60, 14 * Tile - 60), (6 * Tile, 14 * Tile) })
            for (int i = 0; i < 200 && (man.X, man.Y) != (x, y); i++)
            {
                MotionState was = StateOf(view, Crate);
                Tick(view, ref man, Math.Clamp((x - man.X) * 6, -127, 127), Math.Clamp((y - man.Y) * 6, -127, 127), in Dragger);
                MotionState crate = StateOf(view, Crate);
                double behind = Math.Sqrt(Math.Pow(man.X - crate.X, 2) + Math.Pow(man.Y - crate.Y, 2));
                Assert.True(behind < MotionStep.RopeLength(Thing(Crate, -halfX, -halfY, halfX, halfY), in Dragger) + 130, $"{behind:0} behind at ({crate.X / 256.0:0.00}, {crate.Y / 256.0:0.00}), who drags it is at ({man.X / 256.0:0.00}, {man.Y / 256.0:0.00})");
                Assert.True(Math.Abs(crate.X - was.X) + Math.Abs(crate.Y - was.Y) < 60);
            }
        Assert.InRange(StateOf(view, Crate).Y, 14 * Tile - 8, 14 * Tile + 8);
    }

    [Theory]
    [InlineData(BoxKind.None, false)] // a machine
    [InlineData(BoxKind.Things, false)] // a chair that is bolted down
    [InlineData(BoxKind.Low, true)] // the small steps: up onto them
    public void WhatIsInItsWayStopsItAndStepsDoNot(BoxKind kind, bool passes)
    {
        LevelsView view = WithCrate(new LevelsView().Box(9, 5, 1, 48, -40, -40, 40, 40, kind), 5 * Tile, 5 * Tile);
        MotionState man = At(5 * Tile + 160, 5 * Tile);
        MotionParams through = Dragger with { NoClip = true }; // (who drags it walks straight on)
        for (int i = 0; i < 120 && man.X < 13 * Tile; i++)
            Tick(view, ref man, 127, 0, in through);
        MotionState crate = StateOf(view, Crate);
        if (passes)
            Assert.True(crate.X > 10 * Tile);
        else
            Assert.Equal(9 * Tile - 40 - 70, crate.X);
    }

    [Fact]
    public void ACrateIsPushedAtThePaceAtWhichItIsDraggedAndStopsAtAWall()
    {
        LevelsView view = WithCrate(new LevelsView().Wall(10, 5), 6 * Tile, 5 * Tile);
        MotionState man = At(4 * Tile, 5 * Tile + 10);
        int touched = 0, last = man.X;
        for (int i = 0; i < 90; i++)
        {
            MotionState was = StateOf(view, Crate);
            Tick(view, ref man, 127, 0, in Runner);
            MotionState crate = StateOf(view, Crate);
            Assert.True(crate.X - 70 - Radius >= man.X, $"in the crate at tick {i}");
            if (crate.X != was.X)
            {
                touched++;
                Assert.InRange(crate.X - was.X, 1, 22);
                if (touched is > 2 and < 30)
                    Assert.Equal((21, 21), (crate.X - was.X, man.X - last));
            }
            last = man.X;
        }
        Assert.Equal((10 * Tile - 128 - 70, 5 * Tile), (StateOf(view, Crate).X, StateOf(view, Crate).Y));
        Assert.InRange(man.X, StateOf(view, Crate).X - 70 - Radius - 1, StateOf(view, Crate).X - 70 - Radius);
        Assert.True(touched > 30);
    }

    [Fact]
    public void WhoOnlyWalksPastACrateDoesNotMoveIt()
    {
        LevelsView view = WithCrate(new LevelsView(), 6 * Tile, 5 * Tile);
        MotionState man = At(4 * Tile, 5 * Tile + 48 + Radius - 6); // (its corner is a little in the way)
        for (int i = 0; i < 40; i++)
            Tick(view, ref man, 127, i > 12 ? -40 : 0, in Runner);
        Assert.InRange(StateOf(view, Crate).X, 6 * Tile, 6 * Tile + 12);
        Assert.Equal(5 * Tile, StateOf(view, Crate).Y);
        Assert.True(man.X > 8 * Tile);
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(true, 50)]
    [InlineData(false, 0)]
    [InlineData(false, 50)]
    public void ACratePushesALooseChairButNoOtherCrate(bool chair, int aside)
    {
        LevelsView view = WithCrate(new LevelsView(), 6 * Tile, 5 * Tile);
        view.Loose.Put(Chair, At(8 * Tile, 5 * Tile + aside), chair ? Thing(Chair, -36, -36, 36, 36, 60, BoxKind.Things, 0) : Thing(Chair, -70, -48, 70, 48));
        MotionState man = At(4 * Tile, 5 * Tile);
        for (int i = 0; i < 100; i++)
            Tick(view, ref man, 127, 0, in Runner);
        if (chair)
            Assert.True(StateOf(view, Chair).X > 11 * Tile && StateOf(view, Crate).X > 10 * Tile);
        else
            Assert.Equal((8 * Tile - 140, 8 * Tile), (StateOf(view, Crate).X, StateOf(view, Chair).X));
    }

    // Through an opening one tile wide, though it does not come at the middle of it.
    [Theory]
    [InlineData(70, 90, true)]
    [InlineData(70, -90, false)]
    [InlineData(121, 40, true)]
    [InlineData(121, -70, false)]
    public void ItSlipsIntoADoorway(int half, int aside, bool pushed)
    {
        var view = new LevelsView();
        for (int x = 1; x <= 20; x++)
            if (x != 8)
                view.Wall(x, 8);
        view.Loose.Put(Crate, At(8 * Tile + aside, 6 * Tile), Thing(Crate, -half, -half, half, half));
        MotionState man = At(8 * Tile + (pushed ? aside : 0), (pushed ? 4 : 7) * Tile);
        for (int i = 0; i < 150 && man.Y < 13 * Tile; i++)
            Tick(view, ref man, 0, 127, pushed ? Runner : Dragger);
        Assert.True(StateOf(view, Crate).Y > 10 * Tile, $"the crate is at ({StateOf(view, Crate).X / 256.0:0.00}, {StateOf(view, Crate).Y / 256.0:0.00})");
    }

    [Fact]
    public void OverTheEdgeOfAPlatformItFallsBesideIt()
    {
        var view = new LevelsView();
        for (int x = 4; x <= 7; x++)
            for (int y = 4; y <= 6; y++)
                view.Table(x, y, top: 96);
        WithCrate(view, 7 * Tile, 5 * Tile, height: 96);
        MotionState man = At(6 * Tile, 5 * Tile, height: 96);
        int highest = 96;
        for (int i = 0; i < 60; i++)
        {
            MotionState was = StateOf(view, Crate);
            // it is not looked at for boxes while it slips off the edge
            MotionState before = man;
            var events = new MotionEvents();
            MotionStep.Coast(view, Crate);
            MotionStep.StepPushing(ref man, new MotionInput(0, 127, 0, 0, MotionInputFlags.None), in Runner, view, events, Man);
            MotionState crate = StateOf(view, Crate);
            if (was.Height > 0 && crate.Height != was.Height)
                Assert.True(crate.X > 7 * Tile + 128, "it fell with its middle over the platform");
            Assert.True(crate.Height <= highest);
            highest = crate.Height;
            if (man.X > 7 * Tile + 100)
                break;
        }
        for (int i = 0; i < 20; i++)
            MotionStep.Coast(view, Crate);
        MotionState landed = StateOf(view, Crate);
        Assert.Equal((0, 0), (landed.Height, landed.VelH));
        Assert.True(landed.X - 70 >= 7 * Tile + 128, $"it stands in the platform: {landed.X - 7 * Tile - 128}");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ItIsDraggedUpAndDownAFlightOfStairs(bool up)
    {
        LevelsView view = new LevelsView().Stairs(8, 5, 1, MotionDir.East);
        WithCrate(view, (up ? 5 : 12) * Tile, 5 * Tile, up ? 1 : 2);
        MotionState man = At((up ? 6 : 11) * Tile, 5 * Tile, up ? 1 : 2);
        int last = Level(StateOf(view, Crate));
        for (int i = 0; i < 160 && (up ? man.X < 12 * Tile : man.X > 4 * Tile); i++)
        {
            Tick(view, ref man, up ? 127 : -127, 0, in Dragger);
            int now = Level(StateOf(view, Crate));
            Assert.InRange(now - last, -29, 29); // (on the slope, no drop)
            last = now;
        }
        MotionState crate = StateOf(view, Crate);
        Assert.Equal((up ? 2 : 1, 0), (crate.Z, crate.Height));
        Assert.InRange(Math.Abs(man.X - crate.X), 150, 156);

        int Level(MotionState s) => s.Z * view.LevelHeight + s.Height;
    }

    [Fact]
    public void PutOnATableItStandsOnItButNotOnWhatIsLooseLikeItself()
    {
        LevelsView view = WithCrate(new LevelsView().Table(5, 5), 9 * Tile, 9 * Tile);
        MotionParams chair = Thing(Chair, -50, -50, 50, 50);
        Assert.Equal(GridView.TableTop, MotionStep.RestHeight(view, 5 * Tile, 5 * Tile, 1, in chair));
        Assert.Equal(0, MotionStep.RestHeight(view, 9 * Tile, 9 * Tile, 1, in chair));
    }

    [Fact]
    public void WhatTgLetsOntoATableIsDraggedUpOntoItAndFallsOffTheFarEdge()
    {
        const ushort table = 1; // PASSTABLE
        LevelsView view = new LevelsView();
        view.Box(6, 5, 1, GridView.TableTop, -124, -124, 124, 124, BoxKind.Climbed, passes: table);
        view.Loose.Put(Crate, At(4 * Tile, 5 * Tile), Thing(Crate, -40, -30, 40, 30, top: 50) with { Passes = table });
        MotionState man = At(5 * Tile, 5 * Tile);
        var way = new List<MotionState>();
        for (int i = 0; i < 60; i++)
        {
            Tick(view, ref man, 127, 0, Dragger with { Passes = table });
            way.Add(StateOf(view, Crate));
        }
        string trace = string.Join("\n", way.Select(s => $"{s.X / 256.0:F2}, {s.Height}"));
        Assert.All(way, s => Assert.True(s.X >= 5 * Tile + 100 || s.Height == 0, trace));
        Assert.Contains(way, s => s.X > 6 * Tile && s.Height == GridView.TableTop);
        Assert.Contains(way, s => s.X > 6 * Tile + 128 && s.Height is > 0 and < GridView.TableTop); // it falls, it does not jump
        Assert.True(way[^1].X > 7 * Tile && way[^1].Height == 0, trace);
    }

    [Fact]
    public void PushedOverAHoleItFallsToTheLevelBelow()
    {
        LevelsView view = WithCrate(new LevelsView().Hole(8, 5, 2), 6 * Tile, 5 * Tile, 2);
        MotionState man = At(5 * Tile, 5 * Tile, 2);
        for (int i = 0; i < 100 && StateOf(view, Crate).Z == 2; i++)
            Tick(view, ref man, 127, 0, in Runner);
        for (int i = 0; i < 20; i++)
            MotionStep.Coast(view, Crate);
        MotionState crate = StateOf(view, Crate);
        Assert.Equal((1, 0, 0), (crate.Z, crate.Height, crate.VelH));
        Assert.InRange(crate.X, 8 * Tile - 128, 9 * Tile + 128);
    }

    [Fact]
    public void WithoutWeightTheRopeTakesItUpAndDown()
    {
        LevelsView view = new LevelsView().Hole(6, 5, 2);
        MotionState floating = At(6 * Tile, 5 * Tile);
        floating.Driver = MotionDriver.ZeroG;
        view.Loose.Put(Crate, in floating, Thing(Crate, -70, -48, 70, 48));
        MotionParams flier = Dragger with { Radius = Runner.Radius };
        MotionState man = At(6 * Tile, 5 * Tile, height: 90);
        man.Driver = MotionDriver.ZeroG;
        for (int i = 0; i < 60 && (man.Z < 2 || man.Height < 20); i++)
        {
            MotionState before = man;
            var events = new MotionEvents();
            MotionStep.Step(ref man, new MotionInput(0, 0, 0, 0, MotionInputFlags.None, 127), in flier, view, events, Man);
            MotionStep.Drag(view, in before, in man, in flier, Man);
        }
        MotionState crate = StateOf(view, Crate);
        Assert.Equal((6 * Tile, 5 * Tile), (crate.X, crate.Y));
        int below = (man.Z - crate.Z) * Tile + man.Height - crate.Height;
        Assert.InRange(below, 150, 157);
    }

    [Fact]
    public void ATileShowsThePartsOfTheThingsThatReachIntoItInTheOrderOfTheirIds()
    {
        LevelsView view = new LevelsView().Table(5, 5);
        view.Loose.Put(12, At(5 * Tile + 100, 5 * Tile), Thing(12, -70, -48, 70, 48));
        view.Loose.Put(11, At(5 * Tile, 5 * Tile + 100, height: 200), Thing(11, -40, -60, 40, 60));
        WalkTile tile = view.ShapeAt(5, 5, 1);
        Assert.Equal(3, tile.All.Length);
        Assert.Equal(new WalkBox(-40, 40, 40, 128, 200, 255, Kind: BoxKind.Climbed, Thing: 128), tile.All[1]);
        Assert.Equal(new WalkBox(30, -48, 128, 48, 0, CrateTop, Kind: BoxKind.Climbed, Thing: 129), tile.All[2]);
        Assert.Equal((11, 12, 0), (view.LooseAt(5, 5, 1, 128), view.LooseAt(5, 5, 1, 129), view.LooseAt(5, 5, 1, 130)));
        Assert.Equal((12, 11), (view.LooseAt(6, 5, 1, 128), view.LooseAt(5, 6, 1, 128)));
        Assert.Same(tile, view.ShapeAt(5, 5, 1));
        view.PutThing(12, At(6 * Tile, 5 * Tile));
        Assert.Equal((2, 0L, 12L), (view.ShapeAt(5, 5, 1).All.Length, view.LooseAt(5, 5, 1, 129), view.LooseAt(6, 5, 1, 128)));
        Assert.True(view.Loose.Remove(11));
        Assert.Same(view[5, 5, 1], view.ShapeAt(5, 5, 1));
        Assert.Equal(1, view.Loose.Count);
    }

    // Whatever one does with a crate and a chair in a room full of things, they stay out of the walls and of each other, and the same happens every time.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void DraggedAndPushedAtRandomTheyStayOutOfWallsAndOfEachOther(int seed)
    {
        Assert.Equal(Stroll(seed), Stroll(seed));

        static (int, int, int, int, int, int) Stroll(int seed)
        {
            var random = new Random(seed);
            var view = new LevelsView();
            for (int i = 0; i < 60; i++)
            {
                (int x, int y) = (random.Next(2, 20), random.Next(2, 20));
                if (Math.Abs(x - 10) <= 1 && Math.Abs(y - 10) <= 1)
                    continue;
                if (random.Next(2) == 0)
                    view.Wall(x, y);
                else
                    view.Box(x, y, 1, 100, random.Next(-128, 0), random.Next(-128, 0), random.Next(1, 128), random.Next(1, 128), random.Next(3) == 0 ? BoxKind.Things : BoxKind.None);
            }
            WithCrate(view, 10 * Tile, 10 * Tile);
            view.Loose.Put(Chair, At(11 * Tile, 11 * Tile), Thing(Chair, -36, -36, 36, 36, 60, BoxKind.Things, 0));
            MotionState man = At(9 * Tile, 10 * Tile);
            (int moveX, int moveY) = (0, 0);
            MotionParams parameters = Runner;
            for (int i = 0; i < 4000; i++)
            {
                if (i % 40 == 0)
                {
                    // (mostly toward one of them, or with one of them on the rope)
                    MotionState to = StateOf(view, random.Next(2) == 0 ? Crate : Chair);
                    (moveX, moveY) = random.Next(3) == 0 ? (random.Next(-127, 128), random.Next(-127, 128)) : (Math.Clamp(to.X - man.X, -127, 127), Math.Clamp(to.Y - man.Y, -127, 127));
                    parameters = random.Next(3) switch { 0 => Dragger, 1 => Dragger with { Pulling = Chair }, _ => Runner };
                }
                Tick(view, ref man, moveX, moveY, in parameters);
            }
            (MotionState crate, MotionState chair) = (StateOf(view, Crate), StateOf(view, Chair));
            return (man.X, man.Y, crate.X, crate.Y, chair.X, chair.Y);
        }
    }
}
