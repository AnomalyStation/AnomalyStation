using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// A player's xenomorph through the real server and client: a sentinel's neurotoxin spit (tg's click ability, <c>InterceptClickOn</c>) flies along the
/// player's crosshair (DV94), as a gun's shot does, whatever the click landed on; a drone's weeds and resin are made where it aims (DV1714).
/// </summary>
public class XenomorphAimGameplayTests(ITestOutputHelper output)
{
    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    // the camera ray from the player's eye (its predicted position, at `eye` metres) to the point (x, y, up): tiles and metres, as the client's pick ray
    private static ShotAim AimAt(RealHeadlessWorld.Player p, double eye, double x, double y, double up)
    {
        (float ox, float oy, int z) = p.Session.Prediction.RenderPosition();
        double eastE = (ox - 0.5) * 2, northE = (oy - 0.5) * 2;
        double dx = (x - 0.5) * 2 - eastE, dy = (y - 0.5) * 2 - northE, dz = up - eye, length = Math.Sqrt(dx * dx + dy * dy + dz * dz);
        return PlaySession.AimOf(new PickRay(eastE, northE, eye, z, dx / length, dy / length, dz / length, 10));
    }

    [Fact]
    public void A_sentinels_neurotoxin_flies_along_the_crosshair()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 41, TimeoutSteps = 2000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player bob = w.Join("Bob");
        var bobMob = (mob_living_carbon_human)w.MobOf(bob);
        w.Run(10);
        alice.Session.DevCommand("spawn /mob/living/carbon/alien/adult/sentinel");
        w.Run(3);
        alice.Session.DevCommand("possess last");
        w.Run(10);
        var sentinel = Assert.IsType<mob_living_carbon_alien_adult_sentinel>(w.MobOf(alice));
        // Bob three tiles east and two north of the sentinel: off every straight line the click's own target would give
        (float sx, float sy) = In(w, () =>
        {
            turf here = get_turf(sentinel);
            Waiting.NoSleep(bobMob.forceMove(locate(Dm.num(here.x) + 3, Dm.num(here.y) + 2, Dm.num(here.z))));
            Waiting.NoSleep(sentinel.adjustPlasma(500));
            return (Dm.num(here.x), Dm.num(here.y));
        });
        w.Run(10);
        In(w, () =>
        {
            var spit = Dm.each<datum_action>(sentinel.actions).OfType<datum_action_cooldown_alien_acid_neurotoxin>().Single();
            return Waiting.NoSleep(spit.Trigger(sentinel));
        });
        w.Run(2);
        (double bx, double by) = In(w, () => LocomotionSeam.TryGetState(w.World, bobMob.dm_id, out Anomaly.Core.Motion.MotionState s, out _)
            ? (s.X / 256.0, s.Y / 256.0) : (Dm.num(bobMob.x), Dm.num(bobMob.y)));
        double eye = In(w, () => 1.3);
        ShotAim aim = AimAt(alice, eye, bx, by, 1.0);
        // the click lands on the floor straight east of the sentinel (what a click under a moving crosshair may hit); the aim is Bob's chest
        turf floor = In(w, () => locate(sx + 2, sy, Dm.num(get_turf(sentinel).z)));
        float staminaBefore = In(w, () => Dm.num(bobMob.get_stamina_loss()));
        var angles = new List<double>();
        void Watch(long _)
        {
            foreach (ReplicaEntity e in alice.Session.Replica.Entities)
                if (e.Shot is ShotState shot && (e.TypePath ?? "").Contains("neurotoxin"))
                    angles.Add(shot.AngleDegrees);
        }
        Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Turf, 0, (int)Dm.num(floor.x), (int)Dm.num(floor.y), (int)Dm.num(floor.z), 16, 16, AimZone.None),
            ClickButton.Left, ClickModifiers.None, aim));
        w.Run(20, Watch);
        foreach (double a in angles.Distinct())
            output.WriteLine($"neurotoxin angle {a:0.0}");
        output.WriteLine($"Bob stamina {staminaBefore} -> {In(w, () => Dm.num(bobMob.get_stamina_loss()))}, aims corrected {w.Host.Sessions.Single(s => s.Key == "Alice").AimsCorrected}");
        Assert.True(In(w, () => Dm.num(bobMob.get_stamina_loss())) > staminaBefore, "the spit hits Bob, where the crosshair was");
    }

    [Fact]
    public void A_drones_weeds_and_resin_are_made_where_it_aims()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 42, TimeoutSteps = 2000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        w.Run(10);
        alice.Session.DevCommand("spawn /mob/living/carbon/alien/adult/drone");
        w.Run(3);
        alice.Session.DevCommand("possess last");
        w.Run(10);
        var drone = Assert.IsType<mob_living_carbon_alien_adult_drone>(w.MobOf(alice));
        (int x, int y, int z) = In(w, () =>
        {
            turf here = get_turf(drone);
            Waiting.NoSleep(drone.adjustPlasma(500));
            return ((int)Dm.num(here.x), (int)Dm.num(here.y), (int)Dm.num(here.z));
        });
        turf ahead = In(w, () => locate(x, y + 1, z));
        Assert.True(In(w, () => ahead is turf_open && !isspaceturf(ahead)), "an open floor north of the drone");
        alice.Session.Hover(new ClickTarget(TargetKind.Turf, 0, x, y + 1, z), w.Now);
        w.Run(5);
        In(w, () =>
        {
            var weeds = Dm.each<datum_action>(drone.actions).OfType<datum_action_cooldown_alien_make_structure_plant_weeds>().Single();
            Waiting.NoSleep(weeds.Trigger(drone));
            var resin = Dm.each<datum_action>(drone.actions).OfType<datum_action_cooldown_alien_make_structure_resin>().Single();
            Assert.Same(ahead, resin.build_turf());
            return 0;
        });
        w.Run(5);
        Assert.True(In(w, () => Dm.locate<obj_structure_alien_weeds>(ahead) != null), "the weeds grow on the aimed turf");
        // looking down at its own feet, it plants them under itself
        alice.Session.Hover(new ClickTarget(TargetKind.Turf, 0, x, y, z), w.Now);
        w.Run(5);
        turf own = In(w, () => get_turf(drone));
        In(w, () =>
        {
            var resin = Dm.each<datum_action>(drone.actions).OfType<datum_action_cooldown_alien_make_structure_resin>().Single();
            Assert.Same(own, resin.build_turf());
            return 0;
        });
    }

    // DV1715: a praetorian's tail sweep draws tg's tailsweep swirl on the eight tiles about it, one after another, which its client sees
    [Fact]
    public void A_praetorians_tail_sweep_swirls_round_it()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 43, TimeoutSteps = 2000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        w.Run(10);
        alice.Session.DevCommand("spawn /mob/living/carbon/alien/adult/royal/praetorian");
        w.Run(3);
        alice.Session.DevCommand("possess last");
        w.Run(10);
        var praetorian = Assert.IsType<mob_living_carbon_alien_adult_royal_praetorian>(w.MobOf(alice));
        turf here = In(w, () => get_turf(praetorian));
        In(w, () =>
        {
            var sweep = Dm.each<datum_action>(praetorian.actions).OfType<datum_action_cooldown_spell_aoe_repulse_xeno>().Single();
            return Waiting.NoSleep(sweep.Trigger(praetorian));
        });
        var seen = new Dictionary<long, (int X, int Y)>();
        w.Run(30, _ =>
        {
            foreach (ReplicaEntity e in alice.Session.Replica.Entities)
                if (e.TypePath == "/obj/effect/temp_visual/dir_setting/tailsweep")
                    seen.TryAdd(e.Id, (e.State.X, e.State.Y));
        });
        output.WriteLine($"{seen.Count} swirls around {Dm.num(here.x)},{Dm.num(here.y)}");
        int open = In(w, () => Dm.each<turf>(orange(1, here)).Count(t => !isclosedturf(t)));
        Assert.Equal(open, seen.Count);
    }

    private static string MultizFixture()
    {
        for (string dir = AppContext.BaseDirectory; dir != null; dir = Path.GetDirectoryName(dir))
        {
            string candidate = Path.Combine(dir, "tests", "fixtures", "maps", "t2", "multiz");
            if (Directory.Exists(candidate)) return candidate;
        }
        throw new InvalidOperationException("tests/fixtures/maps/t2/multiz not found");
    }

    // DV1713/DV1714: the queen, 3 m tall, builds on the level above where open space is over her, and not under a floor of it
    [Fact]
    public void The_queen_builds_on_the_level_above_through_open_space()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 44, TimeoutSteps = 2000 }, MapJoinTests.MapConfig("multiz", MultizFixture()), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        w.Run(10);
        alice.Session.DevCommand("spawn /mob/living/carbon/alien/adult/royal/queen");
        w.Run(3);
        alice.Session.DevCommand("possess last");
        w.Run(10);
        var queen = Assert.IsType<mob_living_carbon_alien_adult_royal_queen>(w.MobOf(alice));
        var resin = In(w, () => Dm.each<datum_action>(queen.actions).OfType<datum_action_cooldown_alien_make_structure_resin>().Single());
        // under the hole at (3, 3, 2): the floor beside it up there is in reach
        In(w, () => Waiting.NoSleep(queen.forceMove(locate(3, 3, 1))));
        w.Run(10);
        Assert.IsType<turf_open_openspace>(In(w, () => locate(3, 3, 2)));
        turf upper = In(w, () => locate(2, 3, 2));
        Assert.True(In(w, () => upper is turf_open and not turf_open_openspace), "a floor beside the hole");
        alice.Session.Hover(new ClickTarget(TargetKind.Turf, 0, 2, 3, 2), w.Now);
        w.Run(5);
        Assert.Same(upper, In(w, () => resin.build_turf()));
        // under the floor of the level above, the level above is out of reach: the queen builds on her own turf
        In(w, () => Waiting.NoSleep(queen.forceMove(locate(2, 3, 1))));
        w.Run(10);
        alice.Session.Hover(new ClickTarget(TargetKind.Turf, 0, 2, 3, 2), w.Now);
        w.Run(5);
        Assert.Same(In(w, () => locate(2, 3, 1)), In(w, () => resin.build_turf()));
        // a resin wall under the hole: aimed at, the open space over it takes the next wall, stacked on it
        In(w, () => Dm.@new(typeof(obj_structure_alien_resin_wall), locate(3, 3, 1)));
        In(w, () => Waiting.NoSleep(queen.forceMove(locate(3, 3, 1))));
        w.Run(10);
        alice.Session.Hover(new ClickTarget(TargetKind.Turf, 0, 3, 3, 1), w.Now);
        w.Run(5);
        Assert.Same(In(w, () => locate(3, 3, 2)), In(w, () => resin.build_turf()));
    }
}
