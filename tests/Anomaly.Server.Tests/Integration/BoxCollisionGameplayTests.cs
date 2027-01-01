using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Bodies and the boxes of things through the real server, with a client that predicts (docs/ai/specs/real-3d-bodies.md, part A): a body stands in the niche before a shut
/// door while tg's mob stays on the tile it came from (DV2008), goes past what does not fill its tile, and collides with the same boxes on both sides.
/// </summary>
public class BoxCollisionGameplayTests(ITestOutputHelper output)
{
    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    // A floor from (6, 6) to (14, 18), when `wall` is given with a wall along that row that has a gap at x 10.
    internal static (RealHeadlessWorld W, RealHeadlessWorld.Player P, mob_living Me) Scene(int latency, int x, int y, int wall = 0)
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 127, TimeoutSteps = 800, MinLatencySteps = latency, MaxLatencySteps = latency },
            new ServerConfig { Seed = 7, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 0.5f });
        RealHeadlessWorld.Player p = w.Join("Alice", inputBufferTarget: latency > 0 ? 2 : 1);
        mob_living me = w.MobOf(p);
        using (w.World.Enter())
        {
            GlobalProcs.ADD_TRAIT(me, TRAIT_GODMODE, "test");
            ((area)GlobalProcs.get_area(locate(10, 12, 1))).requires_power = FALSE;
            for (int cx = 6; cx <= 14; cx++)
                for (int cy = 6; cy <= 18; cy++)
                    Waiting.NoSleep(locate(cx, cy, 1).ChangeTurf(cy == wall && cx != 10 ? typeof(turf_closed_wall) : typeof(turf_open_floor_iron), flags: CHANGETURF_NO_AREA_CHANGE));
            Waiting.NoSleep(me.forceMove(locate(x, y, 1)));
        }
        w.Run(2 * latency + 20);
        return (w, p, me);
    }

    internal static void SameOnBothSides(RealHeadlessWorld w, RealHeadlessWorld.Player p, (long Corrections, long Mismatches, long Snaps) before)
    {
        Assert.Equal(before, (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps));
        MotionState server = w.ServerState(p);
        Assert.Equal((server.X, server.Y), (p.Session.Prediction.Predicted.X, p.Session.Prediction.Predicted.Y));
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    // tg's try_to_crowbar: a firelock with a cold alarm opens to a crowbar and stays open while whoever holds it is beside it.
    [Fact]
    public void A_crowbar_holds_a_cold_firelock_open_for_who_stands_by_it()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = Scene(0, 10, 11, wall: 12);
        using (w)
        {
            obj_machinery_door_firedoor firelock = In(w, () =>
            {
                var made = Dm.@new<obj_machinery_door_firedoor>(locate(10, 12, 1));
                made.power_change();
                Waiting.NoSleep(me.put_in_active_hand(Dm.@new<obj_item_crowbar>(me.loc)));
                made.activate(FIRELOCK_ALARM_TYPE_COLD);
                return made;
            });
            w.Run(30);
            Assert.True(In(w, () => truthy(firelock.density)), "the alarm closes it");
            Assert.True(p.Session.Click(firelock.dm_id, ClickButton.Left, ClickModifiers.None));
            w.Run(40);
            Assert.False(In(w, () => truthy(firelock.density)), "the crowbar opens it and it stays open");
            In(w, () => Waiting.NoSleep(me.forceMove(locate(10, 7, 1))));
            w.Run(60);
            Assert.True(In(w, () => truthy(firelock.density)), "let go, it closes again");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void A_body_stands_in_the_niche_before_a_bolted_door_and_goes_through_once_it_opens(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = Scene(latency, 10, 9, wall: 12);
        using (w)
        {
            obj_machinery_door_airlock door = In(w, () =>
            {
                var made = Dm.@new<obj_machinery_door_airlock>(locate(10, 12, 1));
                made.power_change();
                made.bolt();
                return made;
            });
            w.Run(2 * latency + 40);
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);

            p.Yaw = 0;
            p.Keys = MoveKeys.Forward;
            w.Run(60);
            MotionState at = w.ServerState(p);
            output.WriteLine($"before the door: body at tile {at.TileX}, {at.TileY} ({at.Y - at.TileY * 256} from its middle), mob at {me.x}, {me.y}");
            Assert.Equal((10, 12), (at.TileX, at.TileY)); // the middle of the body is over the door's tile, up to its leaves
            Assert.Equal((10f, 11f), (me.x, me.y)); // tg's mob is before it
            p.Keys = MoveKeys.None;
            w.Run(2 * latency + 10);
            SameOnBothSides(w, p, before);

            In(w, () => { door.unbolt(); return 0; });
            w.Run(2 * latency + 10);
            p.Keys = MoveKeys.Forward;
            w.Run(80);
            p.Keys = MoveKeys.None;
            w.Run(2 * latency + 10);
            Assert.True(me.y >= 14, $"it is through the door: at {me.x}, {me.y}");
            SameOnBothSides(w, p, before);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void A_body_goes_along_machines_that_do_not_fill_their_tile(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = Scene(latency, 7, 10);
        using (w)
        {
            In(w, () =>
            {
                for (int x = 8; x <= 12; x++)
                    Waiting.NoSleep(Dm.@new<obj_structure_closet>(locate(x, 11, 1)).set_anchored(TRUE));
                return 0;
            });
            w.Run(2 * latency + 20);
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            p.Yaw = -Math.PI / 3; // east, and a little into the row
            p.Keys = MoveKeys.Forward;
            int over = 0;
            var tiles = new HashSet<(float, float)>();
            for (int tick = 0; tick < 200 && me.x < 13; tick++)
            {
                w.Run(1);
                MotionState at = w.ServerState(p);
                over += at.TileY == 11 && at.TileX is >= 8 and <= 12 ? 1 : 0;
                tiles.Add((me.x, me.y));
            }
            p.Keys = MoveKeys.None;
            w.Run(2 * latency + 10);
            output.WriteLine($"{over} ticks over the lockers' tiles, the mob on {string.Join(" ", tiles)}");
            Assert.True(me.x >= 13, $"it is past the row: at {me.x}, {me.y}");
            Assert.True(over > 10, "the middle of the body was over their tiles");
            Assert.DoesNotContain(tiles, t => t is (>= 8 and <= 12, 11)); // tg's mob never was
            SameOnBothSides(w, p, before);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void A_body_goes_between_two_rows_of_machines(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = Scene(latency, 6, 11);
        using (w)
        {
            In(w, () =>
            {
                for (int x = 8; x <= 12; x++)
                    for (int y = 11; y <= 12; y++)
                        Waiting.NoSleep(Dm.@new<obj_structure_closet>(locate(x, y, 1)).set_anchored(TRUE));
                return 0;
            });
            p.Yaw = -Math.PI / 2;
            p.Keys = MoveKeys.Left; // up to the line between the two rows
            w.Run(3);
            p.Keys = MoveKeys.None;
            w.Run(2 * latency + 20);
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            p.Keys = MoveKeys.Forward;
            w.Run(60);
            p.Keys = MoveKeys.None;
            w.Run(2 * latency + 10);
            output.WriteLine($"mob at {me.x}, {me.y}, body at {w.ServerState(p).X / 256.0}, {w.ServerState(p).Y / 256.0}");
            Assert.True(me.x >= 13, $"it is past the rows: at {me.x}, {me.y}");
            SameOnBothSides(w, p, before);
        }
    }

    [Fact]
    public void A_locker_takes_who_stands_in_it_and_not_who_stands_beside_it()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = Scene(0, 10, 10);
        using (w)
        {
            obj_structure_closet locker = In(w, () =>
            {
                var made = Dm.@new<obj_structure_closet>(locate(10, 11, 1));
                Waiting.NoSleep(made.open(null, TRUE));
                Waiting.NoSleep(made.forceMove(me.loc));
                return made;
            });
            w.Run(10);
            Assert.Same(locker, In(w, () => { Waiting.NoSleep(locker.close()); return me.loc; }));
            In(w, () => { Waiting.NoSleep(locker.open(null, TRUE)); return 0; });
            w.Run(10);

            p.Yaw = 0;
            for (int i = 0; i < 20 && w.ServerState(p).Y - 10 * 256 <= 80; i++)
            {
                p.Keys = MoveKeys.Forward; // small steps
                w.Run(1);
                p.Keys = MoveKeys.None;
                w.Run(6);
            }
            Assert.InRange(w.ServerState(p).Y - 10 * 256, 81, 127); // still on its tile, at the edge
            Assert.IsAssignableFrom<turf>(In(w, () => { Waiting.NoSleep(locker.close()); return me.loc; }));
            In(w, () => { Waiting.NoSleep(locker.open(null, TRUE)); return 0; });
            In(w, () => { Waiting.Detach(me.set_resting(TRUE, TRUE, TRUE)); return 0; });
            w.Run(5);
            Assert.Same(locker, In(w, () => { Waiting.NoSleep(locker.close()); return me.loc; })); // lying, wherever on the tile
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
    }

    [Theory]
    [InlineData(0, 1, EAST)] // walls north and south of it: one goes through it from the west to the east
    [InlineData(1, 0, SOUTH)]
    public void Plastic_flaps_hang_across_the_passage_they_are_in(int dx, int dy, int dir)
    {
        (RealHeadlessWorld w, _, _) = Scene(0, 7, 8);
        using (w)
            In(w, () =>
            {
                foreach (int side in new[] { -1, 2 }) // a passage two tiles wide, with two of them side by side
                    Waiting.NoSleep(locate(10 + side * dx, 12 + side * dy, 1).ChangeTurf(typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE));
                Assert.All(new[] { 0, 1 }.Select(i => Dm.@new<obj_structure_plasticflaps_opaque>(locate(10 + i * dx, 12 + i * dy, 1))).ToArray(), flaps => Assert.Equal(dir, flaps.dir));
                return 0;
            });
    }

    [Fact]
    public void The_client_has_the_servers_boxes_whatever_changes()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, _) = Scene(2, 10, 8);
        using (w)
        {
            var random = new Random(3);
            var things = new List<obj>();
            Func<turf, obj>[] makes =
            [
                at => Dm.@new<obj_structure_closet>(at), at => Dm.@new<obj_structure_closet_crate>(at), at => Dm.@new<obj_structure_table>(at), at => Dm.@new<obj_structure_window_reinforced>(at),
                at => Dm.@new<obj_machinery_door_airlock>(at), at => Dm.@new<obj_structure_railing>(at), at => Dm.@new<obj_structure_chair>(at), at => Dm.@new<obj_structure_plasticflaps>(at),
                at => Dm.@new<obj_structure_grille>(at), at => Dm.@new<obj_machinery_door_window>(at),
            ];
            for (int round = 0; round < 25; round++)
            {
                In(w, () =>
                {
                    for (int n = 0; n < 12; n++)
                    {
                        turf at = locate(random.Next(6, 15), random.Next(9, 19), 1);
                        obj thing = things.Count > 0 ? things[random.Next(things.Count)] : null;
                        switch (random.Next(7))
                        {
                            case 0 or 1: things.Add(makes[random.Next(makes.Length)](at)); break;
                            case 2 when thing != null: things.Remove(thing); GlobalProcs.qdel(thing); break;
                            case 3 when thing != null: Waiting.NoSleep(thing.forceMove(at)); break;
                            case 4 when thing != null: Waiting.NoSleep(thing.setDir(new[] { NORTH, SOUTH, EAST, WEST }[random.Next(4)])); break;
                            case 5 when thing is obj_machinery_door door: Waiting.Detach(Dm.truthy(door.density) ? door.open() : door.close()); break;
                            case 6: Waiting.NoSleep(at.ChangeTurf(Dm.truthy(at.density) ? typeof(turf_open_floor_iron) : typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE)); break;
                        }
                    }
                    things.RemoveAll(t => GlobalProcs.QDELETED(t));
                    return 0;
                });
                w.Run(25); // (a door's leaves move for half a second)
                Assert.Equal([], Different(w, p.Session.Replica));
            }
            Assert.True(p.Session.Replica.Shapes.Count > 20, "the tiles were of many kinds");
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
    }

    /// <summary>The cells of the first level whose boxes the client and the server do not agree on.</summary>
    internal static List<string> Different(RealHeadlessWorld w, ReplicaWorld replica)
    {
        using World.Scope _ = w.World.Enter();
        var loose = new LooseThings(); // (what nobody bolted down is not in the server's shapes of the tiles)
        var dragged = new HashSet<(int, int, int)>(); // the tiles round what somebody drags: the client is a tick behind
        for (long id = 0; w.World.Objects.TryGetNextLive(id, out id, out object made);)
            if (made is obj { loc: turf on } thing && ShapeIndex.Of(w.World).TryGetLoose(id, out MotionState at, out MotionParams body))
            {
                loose.Put(id, in at, in body);
                for (int way = 0; thing.pulledby != null && way < 9; way++)
                    dragged.Add(((int)on.x + way % 3 - 1, (int)on.y + way / 3 - 1, (int)on.z));
            }
        var different = new List<string>();
        for (int z = 1; z <= MapView.Levels(w.World); z++)
            for (int x = 1; x <= replica.Map.Width; x++)
                for (int y = 1; y <= replica.Map.Height && different.Count < 20; y++)
                    if (loose.On(ShapeIndex.Of(w.World).WalkAt(x, y, z).Boxes, x, y, z) is var server && replica.ShapeAt(x, y, z) is var client && !server.Equals(client) && !dragged.Contains((x, y, z)))
                        different.Add($"({x}, {y}, {z}): server {string.Join(", ", server.All.ToArray())}; client {string.Join(", ", client.All.ToArray())}");
        return different;
    }
}
