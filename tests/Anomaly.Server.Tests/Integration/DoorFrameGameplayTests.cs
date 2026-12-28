using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Walking through open doors: their frames and the ends of their leaves are solid, but whoever walks against one goes round it into the doorway, without a stop, a jump or a
/// correction. (tg's open door lets everybody through, so a press on its frame once took the mob onto the door's tile at once.) And through doors that open while one presses
/// against them: the server tells the client ahead in which tick a door lets one through.
/// </summary>
public class DoorFrameGameplayTests(ITestOutputHelper output)
{
    // A wall along y 12 with a gap at x 10, or at x 10 and 11, and open doors in it.
    private static void Doors(RealHeadlessWorld w, string what)
    {
        using World.Scope _ = w.World.Enter();
        if (what != "airlock")
            Waiting.NoSleep(locate(11, 12, 1).ChangeTurf(typeof(turf_open_floor_iron), flags: CHANGETURF_NO_AREA_CHANGE));
        for (int x = 10; x <= (what == "airlock" ? 10 : 11); x++)
        {
            if (what != "airlock")
                Dm.@new<obj_machinery_door_firedoor>(locate(x, 12, 1));
            if (what == "fire doors")
                continue;
            var door = Dm.@new<obj_machinery_door_airlock>(locate(x, 12, 1));
            door.power_change();
            door.autoclose = FALSE;
            Waiting.Detach(door.open());
        }
    }

    [Theory]
    [InlineData("fire doors", 0)]
    [InlineData("fire doors", 4)]
    [InlineData("airlock", 0)]
    [InlineData("airlock", 4)]
    [InlineData("airlocks under fire doors", 0)]
    [InlineData("airlocks under fire doors", 4)]
    public void One_walks_through_an_open_door_at_any_offset(string what, int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 10, 9, wall: 12);
        using (w)
        {
            Doors(w, what);
            w.Run(2 * latency + 60);
            (long, long, long) before;
            double last = what == "airlock" ? 10.5 : 11.5; // where the doorway ends
            int through = 0;
            foreach (MoveKeys side in new[] { MoveKeys.Left, MoveKeys.Right })
                for (int steps = side == MoveKeys.Left ? 0 : 1; steps <= 6; steps++)
                {
                    using (w.World.Enter())
                        Waiting.NoSleep(me.forceMove(locate(steps > 3 && what != "airlock" ? 11 : 10, 9, 1)));
                    w.Run(2 * latency + 20);
                    before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
                    p.Yaw = 0;
                    p.Keys = side;
                    w.Run(steps);
                    p.Keys = MoveKeys.None;
                    w.Run(2 * latency + 10);

                    MotionState at = w.ServerState(p);
                    double from = at.X / 256.0;
                    p.Keys = MoveKeys.Forward;
                    int ticks = 0, most = 0;
                    for (; ticks < 60 && w.ServerState(p).TileY < 14; ticks++)
                    {
                        w.Run(1);
                        MotionState now = w.ServerState(p);
                        most = Math.Max(most, Math.Max(Math.Abs(now.X - at.X), Math.Abs(now.Y - at.Y)));
                        at = now;
                    }
                    p.Keys = MoveKeys.None;
                    w.Run(2 * latency + 10);
                    output.WriteLine($"from x {from:0.00} to {at.X / 256.0:0.00}, {ticks} ticks, at most {most} subunits a tick, mob at {me.x}, {me.y}");
                    Assert.True(most <= 62, $"it jumped {most} subunits in a tick"); // (a run is 43)
                    if (from > 9.53 && from < last - 0.03) // before the doorway, and not before the wall beside it
                    {
                        Assert.True(ticks < latency + 36, $"from x {from:0.00} it took {ticks} ticks");
                        through++;
                    }
                    BoxCollisionGameplayTests.SameOnBothSides(w, p, before);
                }
            Assert.True(through >= (what == "airlock" ? 5 : 9), $"only {through} walks led to the doorway");
        }
    }

    [Theory]
    [InlineData(typeof(obj_machinery_door_airlock), 0)]
    [InlineData(typeof(obj_machinery_door_airlock), 2)]
    [InlineData(typeof(obj_machinery_door_airlock), 4)]
    [InlineData(typeof(obj_machinery_door_window), 0)]
    [InlineData(typeof(obj_machinery_door_window), 2)]
    [InlineData(typeof(obj_machinery_door_window), 4)]
    [InlineData(typeof(obj_machinery_door_firedoor), 2)]
    [InlineData(typeof(obj_machinery_door_poddoor), 2)]
    [InlineData(typeof(obj_machinery_door_poddoor_shutters), 2)]
    public void One_who_presses_against_a_door_goes_through_it_the_moment_it_opens(Type kind, int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 10, 9, wall: 12);
        using (w)
        {
            obj_machinery_door door;
            using (w.World.Enter())
            {
                door = (obj_machinery_door)Dm.@new(kind, locate(10, 12, 1));
                Waiting.NoSleep(door.setDir(SOUTH));
                door.power_change();
                door.autoclose = FALSE;
            }
            w.Run(2 * latency + 40);
            foreach (int aside in new[] { 0, 3, -3 }) // ticks to the side before one walks up to it
            {
                using (w.World.Enter())
                {
                    if (!Dm.truthy(door.density))
                        Waiting.Detach(door.close());
                    Waiting.NoSleep(me.forceMove(locate(10, 9, 1)));
                }
                w.Run(2 * latency + 60);
                Assert.True(Dm.truthy(door.density));
                (long, long, long) before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
                p.Yaw = 0;
                p.Keys = aside < 0 ? MoveKeys.Left : MoveKeys.Right;
                w.Run(Math.Abs(aside));
                p.Keys = MoveKeys.Forward;
                bool own = door is obj_machinery_door_airlock or obj_machinery_door_window; // (these open for who walks into them)
                int ticks = 0, opened = 0;
                for (; ticks < 100 && w.ServerState(p).TileY < 14; ticks++)
                {
                    if (!own && ticks == 30)
                        using (w.World.Enter())
                            Waiting.Detach(door.open());
                    w.Run(1);
                    if (opened == 0 && !Dm.truthy(door.density))
                        opened = ticks;
                }
                p.Keys = MoveKeys.None;
                w.Run(2 * latency + 10);
                output.WriteLine($"aside {aside}: open after {opened} ticks, through after {ticks}; {p.Counters.Corrections - before.Item1} corrections, {p.Counters.Mismatches - before.Item2} mismatches");
                Assert.True(ticks < 100, "it does not get through");
                Assert.True(ticks - opened < 24, $"it stands before the open door ({ticks - opened} ticks)");
                BoxCollisionGameplayTests.SameOnBothSides(w, p, before);
            }
        }
    }
}
