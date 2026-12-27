using Anomaly.Client.Shared;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>Overhead speech and the point arrow are drawn over everything, so they show only while the viewer sees what they are about (DV160, DV232).</summary>
public class OverheadSightTests
{
    private const double Eye = 0.65; // a standing eye over its floor, in levels

    // Two rooms with a wall along x 8 between them and a door in it at y 5. Every floor is solid but the named ones.
    private sealed class Rooms : ISightCells
    {
        public readonly HashSet<(int, int, int)> Opaque = new(), OpenFloors = new();
        public int Levels = 1;
        public bool CeilingsHidden;

        public Rooms()
        {
            for (int y = -20; y <= 40; y++)
                if (y != 5)
                    Opaque.Add((8, y, 1));
        }

        public void DoorShut(bool shut)
        {
            if (shut)
                Opaque.Add((8, 5, 1));
            else
                Opaque.Remove((8, 5, 1));
        }

        public bool IsOpaque(int x, int y, int z) => Opaque.Contains((x, y, z));
        public bool FloorOpen(int x, int y, int z) => OpenFloors.Contains((x, y, z));
        public bool CeilingOpen(int x, int y, int z) => CeilingsHidden;
        public int TopOf(int z) => Levels;
    }

    private static OverheadSight From(ISightCells cells, double x, double y, double level, double reach = 40)
    {
        var sight = new OverheadSight(cells);
        sight.LookFrom(new SightPoint(x, y, level), new SightPoint(x, y, level), reach);
        return sight;
    }

    private static bool Sees(ISightCells cells, (double X, double Y, double Level) eye, double x, double y, double feet)
        => From(cells, eye.X, eye.Y, eye.Level).SeesBody(1, new SightPoint(x, y, feet), 0);

    [Fact]
    public void ASpeakerBehindAWallOrAShutDoorIsNotSeenAndOneInAnOpenDoorwaysViewIs()
    {
        var rooms = new Rooms();
        Assert.True(Sees(rooms, (5, 5, 1 + Eye), 3, 9, 1));
        Assert.True(Sees(rooms, (5, 5, 1 + Eye), 11, 5, 1)); // through the open door, or one with glass, or a window: none is opaque
        Assert.False(Sees(rooms, (5, 5, 1 + Eye), 11, 9, 1));
        rooms.DoorShut(true);
        Assert.False(Sees(rooms, (5, 5, 1 + Eye), 11, 5, 1));
        Assert.True(Sees(rooms, (5, 5, 1 + Eye), 8, 5, 1)); // in the doorway itself
        Assert.True(Sees(rooms, (8, 5, 1 + Eye), 11, 5, 1)); // and from it
    }

    [Fact]
    public void ABodyHalfBehindACornerIsSeenAndOneWhollyBehindItIsNot()
    {
        var corner = new Rooms();
        corner.Opaque.RemoveWhere(c => c.Item2 > 4);
        Assert.True(Sees(corner, (5, 5, 1 + Eye), 11, 3.9, 1));
        Assert.False(Sees(corner, (5, 5, 1 + Eye), 11, 3, 1));
    }

    [Fact]
    public void AnotherDeckIsSeenThroughItsOpenFloorAlone()
    {
        var decks = new Rooms { Levels = 2 };
        decks.Opaque.Clear();
        for (int x = 7; x <= 9; x++)
            decks.OpenFloors.Add((x, 5, 2));
        Assert.True(Sees(decks, (5, 5, 2 + Eye), 10, 5, 1));  // down the shaft
        Assert.False(Sees(decks, (5, 5, 2 + Eye), 20, 5, 1)); // under the floor past it
        Assert.False(Sees(decks, (5, 9, 2 + Eye), 5, 9, 1));  // right under the feet
        // a balcony from the hall below: who stands at its edge, not who stands back from it
        decks.OpenFloors.Clear();
        for (int x = 1; x <= 7; x++)
            decks.OpenFloors.Add((x, 5, 2));
        Assert.True(Sees(decks, (5, 5, 1 + Eye), 8, 5, 2));
        Assert.False(Sees(decks, (5, 5, 1 + Eye), 16, 5, 2));
    }

    // Two decks with stairs on the tile (8, 5) of the lower one: the upper floor is open over that tile alone.
    private static Rooms Stairs()
    {
        var decks = new Rooms { Levels = 2 };
        decks.Opaque.Clear();
        decks.OpenFloors.Add((8, 5, 2));
        return decks;
    }

    [Fact]
    public void ASpeakerUpTheStairsIsSeenFromBothDecks()
    {
        Rooms decks = Stairs();
        for (int away = 1; away <= 12; away++)
        {
            foreach (double feet in new[] { 1.4, 1.5, 1.7, 1.95 }) // the head is over the upper floor
            {
                Assert.True(Sees(decks, (8 - away, 5, 2 + Eye), 8, 5, feet), $"{feet} from {away} tiles on the upper deck");
                Assert.True(Sees(decks, (8 + away, 5 + away, 2 + Eye), 8, 5, feet), $"{feet} from {away} tiles aslant on the upper deck");
            }
            foreach (double feet in new[] { 1.0, 1.4, 1.5, 1.7 }) // the legs at least are under it
                Assert.True(Sees(decks, (8 - away, 5, 1 + Eye), 8, 5, feet), $"{feet} from {away} tiles on the lower deck");
        }
        Assert.False(Sees(decks, (3, 5, 2 + Eye), 8, 5, 1)); // at the foot of the flight, under the floor
        decks.Opaque.Add((6, 5, 2));
        Assert.False(Sees(decks, (3, 5, 2 + Eye), 8, 5, 1.5)); // a wall on the upper deck hides the head
    }

    [Fact]
    public void AViewerOnTheStairsSeesTheSpeakersOfBothDecks()
    {
        Rooms decks = Stairs();
        decks.Opaque.Add((11, 5, 1));
        var floorEye = new SightPoint(8, 5, 1 + Eye);
        foreach (double up in new[] { 0.4, 0.5, 0.7, 0.95 })
        {
            var eye = new SightPoint(8, 5, 1 + up + Eye);
            var sight = new OverheadSight(decks);
            sight.LookFrom(eye, eye, 40, floorEye);
            for (int away = 1; away <= 12; away++)
            {
                Assert.True(sight.SeesBody(away, new SightPoint(8 + away, 5, 2), 0), $"up {up}: {away} tiles away on the upper deck");
                Assert.True(sight.SeesBody(100 + away, new SightPoint(8 - away, 5, 1), 0), $"up {up}: {away} tiles away on the lower deck");
            }
            Assert.False(sight.SeesBody(200, new SightPoint(14, 5, 1), 0), $"up {up}: behind the lower deck's wall");
        }
        // either eye alone misses a deck
        Assert.False(Sees(decks, (8, 5, 1 + Eye), 14, 5, 2));
        Assert.False(Sees(decks, (8, 5, 1.5 + Eye), 3, 5, 1));
    }

    [Fact]
    public void AnArrowWhosePointerIsUpTheStairsIsSeenFromTheUpperDeck()
    {
        Rooms decks = Stairs();
        var aim = new SightPoint(12, 5, 2.4);
        Assert.True(From(decks, 3, 5, 2 + Eye).SeesArrow(1, new SightPoint(8, 5, 1.5), aim, 0));
        Assert.False(From(decks, 3, 5, 2 + Eye).SeesArrow(1, new SightPoint(8, 5, 1), aim, 0)); // the pointer is at the foot of the flight
    }

    [Fact]
    public void ACameraOverTheRoomsSeesIntoThemOverTheWallsOnceTheCeilingsAreNotDrawn()
    {
        var rooms = new Rooms();
        Assert.False(Sees(rooms, (5, 5, 5), 10, 5, 1));
        rooms.CeilingsHidden = true;
        Assert.True(Sees(rooms, (5, 5, 5), 10, 5, 1));
        Assert.False(Sees(rooms, (-10, 9, 3), 9, 9, 1)); // close behind a wall, seen at a flat angle
    }

    [Fact]
    public void AnAnswerFollowsADoorAndCostsAFewLinesFourTimesASecond()
    {
        var rooms = new Rooms();
        OverheadSight sight = From(rooms, 5, 5, 1 + Eye);
        Assert.True(sight.SeesBody(1, new SightPoint(11, 5, 1), 0));
        rooms.DoorShut(true);
        Assert.True(sight.SeesBody(1, new SightPoint(11, 5, 1), 0.05));
        Assert.False(sight.SeesBody(1, new SightPoint(11, 5, 1), 0.25)); // the line still hangs there, and goes
        rooms.DoorShut(false);
        Assert.False(sight.SeesBody(1, new SightPoint(11, 5, 1), 0.45));
        Assert.True(sight.SeesBody(1, new SightPoint(11, 5, 1), 0.5)); // and comes back for the rest of its life
        rooms.DoorShut(true);
        Assert.True(sight.SeesBody(1, new SightPoint(11, 5, 1), 0.6, since: 0.3));
        Assert.False(sight.SeesBody(1, new SightPoint(11, 5, 1), 0.61, since: 0.61)); // a new line is looked for at once
        rooms.DoorShut(false);

        long before = sight.Lines;
        for (int frame = 0; frame < 200; frame++)
            Assert.False(sight.SeesBody(2, new SightPoint(11, 9, 1), 1 + frame / 200.0));
        Assert.InRange(sight.Lines - before, 10, 20); // the first look, one for its turn and three more
        for (int id = 3; id < 2000; id++) // the ones not asked for again are let go
            sight.SeesBody(id, new SightPoint(3, 9, 1), 10 + id);
        Assert.False(sight.SeesBody(2, new SightPoint(11, 9, 1), 5000));
    }

    [Fact]
    public void ACrowdThatStartsTogetherIsNotLookedForInOneFrame()
    {
        OverheadSight sight = From(new Rooms(), 5, 5, 1 + Eye);
        Assert.Equal(8 * 4, Frame(0)); // new: all at once
        long most = 0, all = 0;
        for (int frame = 1; frame <= 256; frame++)
        {
            long lines = Frame(frame / 256.0);
            (most, all) = (Math.Max(most, lines), all + lines);
        }
        Assert.Equal(4, most); // one of them
        Assert.InRange(all, 8 * 4 * 4, 8 * 4 * 5);

        long Frame(double now)
        {
            long before = sight.Lines;
            for (int id = 1; id <= 8; id++)
                Assert.False(sight.SeesBody(id, new SightPoint(11, 9, 1), now));
            return sight.Lines - before;
        }
    }

    [Fact]
    public void PastTheEndOfTheViewNothingIsSeen()
    {
        var rooms = new Rooms();
        OverheadSight sight = From(rooms, 5, 5, 1 + Eye, reach: 20);
        Assert.True(sight.SeesBody(1, new SightPoint(20, 5, 1), 0));
        Assert.False(sight.SeesBody(2, new SightPoint(30, 5, 1), 0));
    }

    [Fact]
    public void TheStationAiReadsSpeechOnTheTilesNoCameraSeesAndSeesNoArrowThere()
    {
        var rooms = new Rooms();
        OverheadSight sight = From(rooms, 5, 5, 1 + Eye, reach: 20);
        sight.Covered = (x, _, _) => x > 10;
        sight.AiLevel = 1;
        Assert.True(sight.SeesBody(2, new SightPoint(12, 5, 1), 0));
        Assert.True(sight.SeesBody(3, new SightPoint(12, 9, 1), 0)); // behind a wall too
        Assert.False(sight.SeesBody(4, new SightPoint(30, 5, 1), 0)); // past the end of the view
        Assert.False(sight.SeesArrow(5, Standing(12, 5), new SightPoint(12, 6, 1.4), 0));
        Assert.True(sight.SeesArrow(6, Standing(5, 9), new SightPoint(6, 9, 1.4), 0)); // where a camera sees

        // on the deck under its eye: through the openings alone, static or none
        sight = From(Stairs(), 3, 5, 2 + Eye);
        sight.Covered = (_, _, _) => true;
        sight.AiLevel = 2;
        Assert.True(sight.SeesBody(1, new SightPoint(8, 5, 1.5), 0));
        Assert.False(sight.SeesBody(2, new SightPoint(3, 9, 1), 0));
    }

    [Fact]
    public void TheStaticOfACameraEyeHidesTheArrowDrawnThereAndNoSpeech()
    {
        var rooms = new Rooms();
        OverheadSight sight = From(rooms, 5, 5, 1 + Eye, reach: 20);
        sight.Covered = (x, _, _) => x > 10;
        Assert.True(sight.SeesBody(1, new SightPoint(12, 5, 1), 0)); // a free line
        Assert.False(sight.SeesBody(2, new SightPoint(12, 9, 1), 0)); // a wall between
        Assert.False(sight.SeesArrow(3, Standing(5, 5), new SightPoint(12, 5, 1.4), 0)); // the point under the static
        Assert.True(sight.SeesArrow(4, Standing(12, 5), new SightPoint(6, 5, 1.4), 0)); // its pointer alone there
    }

    [Fact]
    public void OnlyAStationAiThatSeesTheMobsReadsAllTheSpeechOnItsLevel()
    {
        var whole = new VisionState(SightFlags.SeeTurfs | SightFlags.SeeMobs | SightFlags.SeeObjs, 0, 0, 0, 0);
        Assert.Equal(3, ObserverVision.AiSpeechLevel(aiView: true, whole, 3));
        Assert.Equal(0, ObserverVision.AiSpeechLevel(aiView: true, VisionState.Normal, 3)); // it lost its power
        Assert.Equal(0, ObserverVision.AiSpeechLevel(aiView: false, whole, 3));
    }

    [Fact]
    public void AnArrowIsSeenOnlyByWhoSeesBothThePointerAndThePoint()
    {
        var rooms = new Rooms();
        SightPoint pointer = Standing(5, 5), far = Standing(5, 9);
        Assert.True(Arrow(rooms, (3, 3), pointer, new SightPoint(6, 9, 1.4)));
        Assert.True(Arrow(rooms, (3, 3), pointer, new SightPoint(6, 9, 1)));     // on the floor
        Assert.False(Arrow(rooms, (11, 9), pointer, new SightPoint(6, 9, 1.4))); // neither
        Assert.False(Arrow(rooms, (11, 5), pointer, new SightPoint(3, 12, 1.4))); // the pointer alone, through the door
        Assert.False(Arrow(rooms, (12, 9), far, new SightPoint(11, 3, 1.4)));     // the point alone: tg's arrow is on the pointer's tile, out of view
        Assert.True(Arrow(rooms, (5, 5), pointer, new SightPoint(11, 5, 1.4)));   // the own arrow
    }

    [Fact]
    public void AnArrowOnAWallOrAShutDoorIsSeenFromThePointersSide()
    {
        var rooms = new Rooms();
        SightPoint pointer = Standing(5, 5);
        var face = new SightPoint(7.5, 9, 1.5);
        var lamp = new SightPoint(7.9, 9, 1.7); // a thing whose picture is drawn into the wall
        Assert.True(Arrow(rooms, (3, 3), pointer, face));
        Assert.True(Arrow(rooms, (3, 3), pointer, lamp));
        Assert.False(Arrow(rooms, (11, 5), pointer, face)); // sees the pointer through the door, and the wall's other side
        Assert.False(Arrow(rooms, (11, 5), pointer, lamp));
        rooms.DoorShut(true);
        Assert.True(Arrow(rooms, (3, 3), pointer, new SightPoint(8, 5, 1.5)));
        Assert.False(Arrow(rooms, (11, 5), pointer, new SightPoint(8, 5, 1.5)));
    }

    [Fact]
    public void AnArrowOnTheDeckBelowIsSeenDownTheSameShaftAndByWhoStandsThere()
    {
        var decks = new Rooms { Levels = 2 };
        decks.Opaque.Clear();
        for (int x = 7; x <= 9; x++)
            for (int y = 4; y <= 7; y++)
                decks.OpenFloors.Add((x, y, 2));
        var pointer = new SightPoint(5, 5, 2);
        var floor = new SightPoint(9.4, 5, 1);
        Assert.True(From(decks, 5, 6, 2 + Eye).SeesArrow(1, pointer, floor, 0));
        Assert.True(From(decks, 9, 9, 1 + Eye).SeesArrow(1, pointer, floor, 0));
        Assert.False(From(decks, 5, 15, 2 + Eye).SeesArrow(1, pointer, floor, 0)); // sees the pointer, not down the shaft
        Assert.False(From(decks, 20, 5, 1 + Eye).SeesArrow(1, pointer, floor, 0)); // sees the floor, not up to the pointer
    }

    [Fact]
    public void ALineAgreesWithTheSameLineSampledFinely()
    {
        var random = new Random(7);
        for (int round = 0; round < 40; round++)
        {
            var cells = new Rooms { Levels = 3 };
            cells.Opaque.Clear();
            for (int i = 0; i < 120; i++)
                cells.Opaque.Add((random.Next(1, 13), random.Next(1, 13), random.Next(1, 4)));
            for (int i = 0; i < 160; i++)
                cells.OpenFloors.Add((random.Next(1, 13), random.Next(1, 13), random.Next(2, 4)));
            for (int line = 0; line < 20; line++)
            {
                SightPoint from = Any(), to = Any();
                (bool surely, bool maybe) = Sampled(cells, from, to);
                bool clear = SightLine.Clear(cells, from, to);
                Assert.False(clear && surely, $"{from} to {to}: passed what is in the way");
                Assert.False(!clear && !maybe, $"{from} to {to}: stopped with nothing in the way");
            }
        }

        SightPoint Any() => new(0.6 + 11.8 * random.NextDouble(), 0.6 + 11.8 * random.NextDouble(), 1.01 + 2.98 * random.NextDouble());
    }

    [Fact]
    public void TheReplicasFloorsAreOpenWhereTheyAreOpenSpaceOrGlassAndWhereTheViewLeavesThemOut()
    {
        MapGrid map = Msg.FlatMap(6, 1, 3);
        map.TurfTypes.Clear();
        map.TurfTypes.AddRange(new[] { "/turf/open/floor/iron", "/turf/open/openspace", "/turf/open/floor/glass/reinforced", "/turf/closed/wall" });
        map.Runs.Clear();
        map.Runs.Add(new TurfRun(6, 0));
        map.Runs.Add(new TurfRun(1, 0)); // level 2: a floor, two of open space, a glass floor, a wall, a floor
        map.Runs.Add(new TurfRun(2, 1));
        map.Runs.Add(new TurfRun(1, 2));
        map.Runs.Add(new TurfRun(1, 3));
        map.Runs.Add(new TurfRun(1, 0));
        map.Runs.Add(new TurfRun(6, 1)); // level 3 stands on nothing
        map.FlagRuns.Clear();
        map.FlagRuns.Add(new TurfRun(10, 0));
        map.FlagRuns.Add(new TurfRun(1, CellFlags.Opaque));
        map.FlagRuns.Add(new TurfRun(7, 0));
        map.LinkedBelowLevels.Add(2);
        map.Ceilings.Add(new CeilingChange(3, 1, 1, CeilingState.Of(CeilingState.Plating))); // a ceiling built under the second open cell
        var world = new ReplicaWorld();
        world.Apply(map);
        var cells = new ReplicaSightCells(world);
        Assert.Equal(new[] { false, true, false, true, false, false }, Floors(2));
        Assert.All(Floors(3), Assert.False);
        Assert.Equal((2, 2, 3), (cells.TopOf(1), cells.TopOf(2), cells.TopOf(3)));
        Assert.True(cells.IsOpaque(5, 1, 2));
        Assert.False(cells.IsOpaque(4, 1, 2));
        Assert.False(cells.CeilingOpen(3, 1, 1));
        Assert.True(cells.CeilingOpen(2, 1, 1));

        cells.CeilingsHidden = true;
        Assert.True(cells.FloorOpen(3, 1, 2));
        Assert.False(cells.FloorOpen(1, 1, 2)); // a deck's floor is no ceiling
        cells.FloorHidden = (x, _, z) => x == 1 && z == 2;
        cells.WallFaded = (x, _, _) => x == 5;
        cells.LevelsTo = 1;
        Assert.True(cells.FloorOpen(1, 1, 2));
        Assert.False(cells.IsOpaque(5, 1, 2));
        Assert.Equal(1, cells.TopOf(1));

        bool[] Floors(int z) => Enumerable.Range(1, 6).Select(x => cells.FloorOpen(x, 1, z)).ToArray();
    }

    [Fact]
    public void APlaceInTheWorldIsItsTileAndLevel()
    {
        var at = SightPoint.OfWorld(TileSpace.WorldX(12), TileSpace.WorldY(3) + TileSpace.EyeHeight, TileSpace.WorldZ(7));
        Assert.Equal((12, 7, 3), at.Cell);
        Assert.Equal((12.0, 7.0, 3.65), (Math.Round(at.X, 4), Math.Round(at.Y, 4), Math.Round(at.Level, 4)));
        Assert.Equal((12, 7, 3), SightPoint.OfWorld(TileSpace.WorldX(12), TileSpace.WorldY(3), TileSpace.WorldZ(7)).Cell); // on the floor itself
    }

    private static SightPoint Standing(double x, double y) => new(x, y, 1);

    private static bool Arrow(ISightCells cells, (double X, double Y) eye, SightPoint pointer, SightPoint aim)
        => From(cells, eye.X, eye.Y, 1 + Eye).SeesArrow(1, pointer, aim, 0);

    // What is in the way by small steps: surely where the line is well inside an opaque cell or crosses a closed floor away from its cell's edge.
    private static (bool Surely, bool Maybe) Sampled(Rooms cells, SightPoint from, SightPoint to)
    {
        const int Steps = 3000;
        bool surely = false, maybe = false;
        int inside = 0;
        (int X, int Y, int Z) was = from.Cell, end = to.Cell;
        for (int i = 1; i <= Steps; i++)
        {
            double t = i / (double)Steps;
            (int X, int Y, int Z) at = new SightPoint(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t, from.Level + (to.Level - from.Level) * t).Cell;
            if (at.Z != was.Z)
            {
                int floor = Math.Max(at.Z, was.Z);
                bool shut = !cells.FloorOpen(at.X, at.Y, floor);
                maybe |= shut || !cells.FloorOpen(was.X, was.Y, floor);
                surely |= shut && (at.X, at.Y) == (was.X, was.Y);
            }
            inside = at != was ? 0 : inside + 1;
            if (at != from.Cell && at != end && cells.IsOpaque(at.X, at.Y, at.Z))
            {
                maybe = true;
                surely |= inside >= 2;
            }
            // (a corner may be cut by less than a step: a cell beside the way counts as one that may be in it)
            if ((at.X != was.X ? 1 : 0) + (at.Y != was.Y ? 1 : 0) + (at.Z != was.Z ? 1 : 0) > 1)
                maybe = true;
            was = at;
        }
        return (surely, maybe);
    }
}
