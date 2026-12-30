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
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// What pushes a player who floats in space by their own doing, a shot or a throw, is foreseen by their client: it changes how they drift at once, however far off the server is,
/// and the server's word of it a round trip later moves nothing.
/// </summary>
public class OwnPushGameplayTests(ITestOutputHelper output)
{
    private const int Size = 64;

    // Bob in the middle of nothing, on his way east as fast as one newton sends him
    private static (RealHeadlessWorld W, RealHeadlessWorld.Player P, mob_living_carbon_human Bob) Adrift(int latency)
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 77, TimeoutSteps = 2000, MinLatencySteps = latency, MaxLatencySteps = latency },
            new ServerConfig { Seed = 7, RoomWidth = Size, RoomHeight = Size, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 0.5f }, strict: false);
        RealHeadlessWorld.Player p = w.Join("Bob", inputBufferTarget: latency > 0 ? 2 : 1);
        var bob = (mob_living_carbon_human)w.MobOf(p);
        using (w.World.Enter())
        {
            SSevents.can_fire = FALSE;
            foreach (string trait in new[] { TRAIT_GODMODE, TRAIT_NOBREATH, TRAIT_RESISTCOLD, TRAIT_RESISTLOWPRESSURE })
                ADD_TRAIT(bob, trait, "test");
            for (int x = 2; x < Size; x++)
                for (int y = 2; y < Size; y++)
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_space_basic), flags: CHANGETURF_NO_AREA_CHANGE));
            foreach (obj_item held in Dm.each_cast<obj_item>(bob.held_items).Where(i => i != null).ToList())
                qdel(held);
            Waiting.NoSleep(bob.forceMove(locate(20, 32, 1)));
        }
        w.Run(20);
        return (w, p, bob);
    }

    private static T Give<T>(RealHeadlessWorld w, mob_living_carbon_human bob) where T : obj_item
    {
        T thing;
        using (w.World.Enter())
            Waiting.NoSleep(bob.put_in_active_hand(thing = Dm.@new<T>(get_turf(bob))));
        w.Run(4);
        return thing;
    }

    private static void Drift(RealHeadlessWorld w, mob_living_carbon_human bob)
    {
        using (w.World.Enter())
            Waiting.NoSleep(bob.newtonian_move(90f));
        w.Run(30);
    }

    // The crosshair that way, by the compass, level: over the tile five off
    private static (ClickTarget Target, ShotAim Aim) Aim(RealHeadlessWorld.Player p, double yaw)
    {
        (float x, float y, int z) = p.Session.Prediction.RenderPosition();
        (double east, double north) = (Math.Sin(yaw * Math.PI / 180), Math.Cos(yaw * Math.PI / 180));
        p.Yaw = -yaw * Math.PI / 180;
        return (new ClickTarget(TargetKind.Turf, 0, (int)Math.Round(x + east * 5), (int)Math.Round(y + north * 5), z),
            PlaySession.AimOf(new PickRay((x - 0.5) * 2, (y - 0.5) * 2, WorldScale.DefaultEyeHeight, z, east, north, 0, 20)));
    }

    // Runs so many ticks and tells how the view went after it: the farthest east, where it ended, the longest way in a frame (metres), and what the server corrected
    private string Watch(RealHeadlessWorld w, RealHeadlessWorld.Player p, int ticks, out double back, out double longest, out long corrections)
    {
        double most = double.MinValue, last = double.NaN, leap = 0;
        PredictionCounters before = p.Counters;
        w.AfterFrame = () =>
        {
            double x = p.Session.Prediction.RenderPosition().X * 2;
            most = Math.Max(most, x);
            if (!double.IsNaN(last))
                leap = Math.Max(leap, Math.Abs(x - last));
            last = x;
        };
        w.Run(ticks);
        w.AfterFrame = null;
        (back, longest, corrections) = (most - last, leap, p.Counters.Corrections - before.Corrections);
        return $"{back:0.00} m back from the farthest, {longest:0.00} m in a frame at most, {corrections} corrections, {p.Counters.Snaps - before.Snaps} snaps";
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void AThrowAheadStopsTheViewAtOnce(int latency)
    {
        var (w, p, bob) = Adrift(latency);
        using (w)
        {
            Give<obj_item_wrench>(w, bob);
            Drift(w, bob);
            (ClickTarget target, ShotAim aim) = Aim(p, 90);
            p.Session.KeyCombo("R"); // the throw's key goes ahead of it, as every key pressed does
            p.Session.Throw(target, aim);
            string how = Watch(w, p, 20, out double back, out _, out long corrections);
            output.WriteLine(how);
            Assert.True(back < 0.03 && corrections == 0, how);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void ARocketAheadTurnsTheViewBackAtOnce(int latency)
    {
        var (w, p, bob) = Adrift(latency);
        using (w)
        {
            Give<obj_item_gun_ballistic_rocketlauncher_unrestricted>(w, bob);
            Drift(w, bob);
            (ClickTarget target, ShotAim aim) = Aim(p, 90);
            p.Session.MouseDown(target, ClickButton.Left, ClickModifiers.None, aim, w.Now, shoots: true);
            p.Session.Click(target, ClickButton.Left, ClickModifiers.None, aim);
            string how = Watch(w, p, 20, out _, out double longest, out long corrections);
            output.WriteLine(how);
            Assert.True(longest < 0.25 && corrections == 0, how);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void EveryRoundOfAHeldTriggerSlowsTheViewAtOnce(int latency)
    {
        var (w, p, bob) = Adrift(latency);
        using (w)
        {
            var gun = Give<obj_item_gun_ballistic_automatic_tommygun>(w, bob);
            Drift(w, bob);
            float rounds = gun.get_ammo();
            (ClickTarget target, ShotAim aim) = Aim(p, 90);
            p.Session.MouseDown(target, ClickButton.Left, ClickModifiers.None, aim, w.Now, shoots: true);
            string how = Watch(w, p, 30, out _, out double longest, out long corrections);
            p.Session.MouseUp(target, ClickModifiers.None, aim);
            output.WriteLine($"{rounds - gun.get_ammo()} rounds: {how}");
            Assert.InRange(rounds - gun.get_ammo(), 5, 40);
            Assert.True(longest < 0.1 && corrections == 0, how); // (4 metres a second are 0.07 m in a frame)
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void AThrowAddsToTheFlightByAJetpackAtOnce(int latency)
    {
        var (w, p, bob) = Adrift(latency);
        using (w)
        {
            using (w.World.Enter())
            {
                qdel(bob.back);
                var jet = Dm.@new<obj_item_tank_jetpack_carbondioxide>(bob.loc);
                Assert.True(Dm.truthy(Waiting.NoSleep(bob.equip_to_slot_or_del(jet, ITEM_SLOT_BACK))));
                Assert.True(Dm.truthy(Waiting.NoSleep(jet.turn_on(bob))));
            }
            Give<obj_item_storage_toolbox>(w, bob);
            (ClickTarget target, ShotAim aim) = Aim(p, 90);
            p.Keys = MoveKeys.Back;
            w.Run(8);
            p.Keys = MoveKeys.Forward;
            w.Run(8);
            p.Session.Throw(target, aim);
            string how = Watch(w, p, 20, out _, out double longest, out long corrections);
            output.WriteLine(how);
            Assert.True(longest < 0.15 && corrections == 0, how);
        }
    }
}
