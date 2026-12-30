using System.IO;
using System.Text;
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
/// DV2020 through the real server and the game's own prediction: whoever is not on their feet moves like a free camera, to where they look, from level to level as through a
/// room, and their client foresees all of it. The hall has three linked levels without gravity and air: rooms with holes in their floors in the west, open space with
/// lattices in the east.
/// </summary>
public class LevelFlightGameplayTests(ITestOutputHelper output)
{
    public enum Flier { Pusher, Jetpack, StabilizedJetpack, Wings, Noclip, Ghost, Walker }

    private const int Size = 24, Levels = 3, Hull = 12; // (the wall between the rooms and space)

    private static readonly Lazy<string> Maps = new(() => HallMap("flight-hall", gravity: false));

    /// <summary>Writes the map of an empty hall of three linked levels, every tile of them a floor of iron, and returns its folder; the map's name is "hall".</summary>
    internal static string HallMap(string name, bool gravity)
    {
        string folder = Path.Combine(AppContext.BaseDirectory, name);
        Directory.CreateDirectory(Path.Combine(folder, "map_files", "FlightHall"));
        Directory.CreateDirectory(Path.Combine(folder, "map_jsons"));
        const string area = " | /area/station/hallway/primary/central\n";
        var text = new StringBuilder($"anomaly-map 1\nsource _maps/map_files/FlightHall/FlightHall.dmm tg 1d99bd7f\nsize {Size} {Size} {Levels}\nchunk 32\ndefault /turf/open/floor/iron{area}");
        for (int z = 1; z <= Levels; z++)
        {
            text.Append($"\n[chunk 1 1 {z}]\n");
            for (int y = Size; y >= 1; y--)
                for (int x = 1; x <= Size; x++)
                    if (x is 1 or Size || y is 1 or Size)
                        text.Append($"{x},{y}: /turf/closed/indestructible{area}");
                    else if ((x, y, z) == (3, 3, 1))
                        text.Append($"{x},{y}: /obj/effect/landmark/latejoin | /turf/open/floor/iron{area}");
        }
        File.WriteAllText(Path.Combine(folder, "map_files", "FlightHall", "FlightHall.as3dmap"), text.ToString());
        string trait(string under) => "{ \"Linkage\": \"Cross\", \"Gravity\": " + (gravity ? 1 : 0) + ", \"Baseturf\": \"" + under + "\" }";
        File.WriteAllText(Path.Combine(folder, "map_jsons", "hall.json"), "{ \"version\": 1, \"map_name\": \"Flight hall\", \"map_path\": \"map_files/FlightHall\", \"map_file\": \"FlightHall.dmm\", \"traits\": ["
            + trait("/turf/open/floor/plating") + ", " + trait("/turf/open/openspace") + ", " + trait("/turf/open/openspace") + "] }");
        return folder;
    }

    /// <summary>The hall as above, with two gaps in the hull; with <paramref name="rooms"/> its rooms have gravity.</summary>
    private static RealHeadlessWorld Hall(int latency, bool rooms = false)
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5, TimeoutSteps = 4000, MinLatencySteps = latency, MaxLatencySteps = latency },
            new ServerConfig { Seed = 7, Console = false, StatusEveryTicks = 100000, Map = "hall", MapsFolder = Maps.Value }, strict: false);
        using (w.World.Enter())
        {
            var random = new Random(3);
            for (int z = 1; z <= Levels; z++)
                for (int x = 2; x < Size; x++)
                    for (int y = 2; y < Size; y++)
                    {
                        Type made = x == Hull ? y is 7 or 16 ? null : typeof(turf_closed_wall) : x > Hull ? typeof(turf_open_space_basic)
                            : z > 1 && (x is 5 or 6 && y is 8 or 9 || x is 9 && y is 16) ? typeof(turf_open_openspace) : x is 4 or 8 && y is 5 or 12 or 19 ? typeof(turf_closed_wall) : null;
                        if (made != null)
                            Waiting.NoSleep(locate(x, y, z).ChangeTurf(made, flags: CHANGETURF_NO_AREA_CHANGE));
                        if (x > Hull && random.Next(9) == 0)
                            _ = Dm.@new<obj_structure_lattice>(locate(x, y, z));
                    }
            foreach (area place in Dm.each<area>(GLOB.areas))
                place.default_gravity = 0f;
            for (int z = 1; z <= Levels; z++)
                for (int x = 2; x < Size; x++)
                    for (int y = 2; y < Size; y++)
                    {
                        if (locate(x, y, z) is not turf_open open)
                            continue;
                        open.air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
                        open.force_no_gravity = !rooms || x > Hull ? Dm.TRUE : Dm.FALSE;
                    }
            if (rooms)
                for (int z = 1; z <= Levels; z++)
                    SSmapping.gravity_by_z_level[z] = 1f;
        }
        return w;
    }

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static mob Become(RealHeadlessWorld w, RealHeadlessWorld.Player p, Flier flier)
    {
        var me = (mob_living_carbon_human)w.MobOf(p);
        using (w.World.Enter())
        {
            ADD_TRAIT(me, TRAIT_GODMODE, "test");
            ADD_TRAIT(me, TRAIT_NOBREATH, "test");
            ADD_TRAIT(me, TRAIT_RESISTCOLD, "test"); // (whoever freezes gets slower, which no client foresees)
            ADD_TRAIT(me, TRAIT_RESISTLOWPRESSURE, "test");
            switch (flier)
            {
                case Flier.Jetpack or Flier.StabilizedJetpack:
                    if (me.back is obj_item worn)
                        Waiting.NoSleep(me.dropItemToGround(worn));
                    var pack = Dm.@new<obj_item_tank_jetpack_carbondioxide>(me.loc);
                    Waiting.NoSleep(me.equip_to_slot_or_del(pack, ITEM_SLOT_BACK));
                    Assert.Same(me, pack.loc);
                    Waiting.NoSleep(pack.turn_on(me));
                    Waiting.NoSleep(pack.configure_jetpack(flier == Flier.StabilizedJetpack ? Dm.TRUE : Dm.FALSE, me));
                    break;
                case Flier.Wings:
                    DevCommands.Fly(me);
                    break;
                case Flier.Noclip:
                    DevCommands.Fly(me);
                    DevCommands.NoClip(me);
                    break;
                case Flier.Ghost:
                    return (mob)me.ghostize(Dm.TRUE);
            }
        }
        return me;
    }

    private static MotionState State(RealHeadlessWorld w, mob who)
    {
        Assert.True(LocomotionSeam.TryGetState(w.World, who.dm_id, out MotionState state, out _));
        return state;
    }

    // DV2015: a carp with its own mind, in the same hall: she flies off to the level at the top, it comes after her through the open space and bites, and her client sees it
    // come on one smooth way.
    [Fact]
    public void ACarpComesAfterAPlayerThroughTheLevels()
    {
        using RealHeadlessWorld w = Hall(latency: 2);
        RealHeadlessWorld.Player p = w.Join("Alice", inputBufferTarget: 2);
        var alice = (mob_living_carbon_human)Become(w, p, Flier.Wings);
        mob_living_basic_carp carp = null;
        using (w.World.Enter())
        {
            REMOVE_TRAIT(alice, TRAIT_GODMODE, "test");
            foreach (mob_living animal in Dm.each<mob_living>().Where(m => m != alice).ToList())
                qdel(animal);
            Waiting.NoSleep(alice.forceMove(locate(18, 14, 1)));
            carp = Dm.@new<mob_living_basic_carp>(locate(18, 9, 1));
            ((datum_ai_controller)carp.ai_controller).clear_blackboard_key(BB_CARP_RIFT); // (which it would come through)
        }
        for (int i = 0; i < 400 && !In(w, () => ReferenceEquals(((datum_ai_controller)carp.ai_controller).blackboard[BB_CURRENT_TARGET], alice)); i++)
            w.Run(1);
        (p.Yaw, p.Pitch, p.Keys) = (0, 1.0, MoveKeys.Forward); // north and up
        for (int i = 0; i < 200 && State(w, alice).Z < 3; i++)
            w.Run(1);
        p.Keys = MoveKeys.None;
        float before = In(w, () => Dm.num(alice.get_brute_loss()));
        double High(MotionState s) => (s.Z - 1) * 2 + s.Height / 128.0;
        (double X, double Y, double Up)? last = null;
        double most = 0;
        int ticks = 0;
        bool Bitten() => In(w, () => Dm.num(alice.get_brute_loss())) > before && State(w, carp).Z == State(w, alice).Z;
        while (ticks++ < 900 && !Bitten())
            w.Run(1, _ =>
            {
                if (!p.Client.Replica.TryGet(carp.dm_id, out ReplicaEntity seen) || !p.Session.Poses.TryGetPose(seen, out RenderPose pose))
                    return;
                (double X, double Y, double Up) now = (pose.X * 2, pose.Y * 2, (pose.Z - 1) * 2 + pose.Rise);
                if (last is { } was)
                    most = Math.Max(most, Math.Sqrt(Math.Pow(now.X - was.X, 2) + Math.Pow(now.Y - was.Y, 2) + Math.Pow(now.Up - was.Up, 2)));
                last = now;
            });
        MotionState it = State(w, carp), she = State(w, alice);
        Assert.True(Bitten(), $"after {ticks} ticks it is at {At(it)}, she at {At(she)}, " + In(w, () => $"its target {((datum_ai_controller)carp.ai_controller).blackboard[BB_CURRENT_TARGET]}"));
        output.WriteLine($"bitten after {ticks} ticks, {High(it):0.0} m up beside her {High(she):0.0} m; drawn {most:0.00} m a tick at most");
        Assert.True(High(it) > 2, $"it is {High(it):0.0} m up");
        Assert.InRange(most, 0.01, 0.75);
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }

    // One who flies against the ceiling stops with the head at it, and is drawn whole there; a monkey gets as much higher as it is smaller.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheHeadStopsAtTheCeiling(bool monkey)
    {
        using RealHeadlessWorld w = Hall(latency: 2);
        RealHeadlessWorld.Player p = w.Join("Alice", inputBufferTarget: 2);
        mob me = Become(w, p, Flier.Wings);
        using (w.World.Enter())
        {
            if (monkey)
                ((mob_living_carbon_human)me).set_species(typeof(datum_species_monkey));
            Waiting.NoSleep(me.forceMove(locate(3, 14, 1)));
        }
        w.Run(20);
        var trace = new PredictionTrace(p);
        (p.Yaw, p.Pitch, p.Keys) = (0, 0.9, MoveKeys.Forward | MoveKeys.Up);
        double tall = monkey ? 1.1 : 1.5, most = 0;
        w.Run(60, _ =>
        {
            trace.Note();
            if (!p.Client.Replica.TryGet(p.Client.OwnEntity, out ReplicaEntity own) || !p.Session.Poses.TryGetPose(own, out RenderPose pose))
                return;
            most = Math.Max(most, pose.Rise);
            (float share, float sink) = BodyEyes.CeilingFit((float)tall - 0.05f, BodyEyes.TallOf(own.State), pose.Rise, !own.FlightAt(p.Session.RenderTick).IsMoving, covered: true);
            Assert.Equal((1f, 0f), (share, sink));
        });
        Assert.Equal(2 - tall, State(w, me).Height / 128.0, 0.02);
        Assert.Equal(2 - tall, most, 0.03);
        Assert.Equal(1, State(w, me).Z);
        Assert.Equal((0, 0), (trace.Faults, w.World.RuntimeErrorCount));
    }

    private static string At(MotionState s) => PredictionTrace.At(in s);

    [Theory]
    [InlineData(Flier.Pusher, 0)]
    [InlineData(Flier.Pusher, 2)]
    [InlineData(Flier.Pusher, 4)]
    [InlineData(Flier.Jetpack, 0)]
    [InlineData(Flier.Jetpack, 2)]
    [InlineData(Flier.Jetpack, 4)]
    [InlineData(Flier.StabilizedJetpack, 0)]
    [InlineData(Flier.StabilizedJetpack, 2)]
    [InlineData(Flier.StabilizedJetpack, 4)]
    [InlineData(Flier.Wings, 2)]
    [InlineData(Flier.Wings, 4)]
    [InlineData(Flier.Noclip, 2)]
    [InlineData(Flier.Ghost, 2)]
    [InlineData(Flier.Walker, 0)]
    [InlineData(Flier.Walker, 2)]
    [InlineData(Flier.Walker, 4)]
    public void WhereverOneFliesTheClientForesawIt(Flier flier, int latency)
    {
        using RealHeadlessWorld w = Hall(latency, rooms: flier == Flier.Walker);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: latency > 0 ? 2 : 1);
        mob me = Become(w, p, flier);
        if (flier is not (Flier.Pusher or Flier.Walker)) // (who have nothing in reach there)
            using (w.World.Enter())
                Waiting.NoSleep(me.forceMove(locate(18, 12, 2)));
        w.Run(20);
        var random = new Random(17 + (int)flier * 31 + latency);
        var trace = new PredictionTrace(p);
        var seen = new HashSet<int>();
        double far = 0;
        for (int n = 0; n < 90; n++)
        {
            MotionState from = State(w, me);
            p.Yaw = random.NextDouble() * 2 * Math.PI - Math.PI;
            p.Pitch = random.Next(3) == 0 ? 0 : random.NextDouble() * 2.6 - 1.3;
            p.Keys = random.Next(10) switch { 0 => MoveKeys.None, 1 => MoveKeys.Up, 2 => MoveKeys.Down, 3 => MoveKeys.Left, 4 => MoveKeys.Back | MoveKeys.Up, _ => MoveKeys.Forward };
            trace.Leg = $"leg {n} at tick {w.World.Tick} from {At(from)}, {p.Keys}, yaw {p.Yaw:0.00}, pitch {p.Pitch:0.00}";
            w.Run(random.Next(3, 28), _ =>
            {
                seen.Add(State(w, me).Z);
                trace.Note();
            });
            MotionState to = State(w, me);
            double way = Math.Abs(to.X - from.X) + Math.Abs(to.Y - from.Y) + Math.Abs(to.Height - from.Height) + Math.Abs(to.Z - from.Z) * 256;
            far += way;
            if (way > 0 || flier is not (Flier.Pusher or Flier.Walker))
                continue;
            // nothing in reach, as in the middle of a hall: it is put beside another wall
            trace.Leg = "put aside";
            p.Keys = MoveKeys.None;
            using (w.World.Enter())
                Waiting.NoSleep(me.forceMove(locate(random.Next(2) == 0 ? Hull - 1 : Hull + 1, random.Next(3, Size - 2), random.Next(1, Levels + 1))));
            w.Run(15);
            trace.Forget("put aside");
        }
        output.WriteLine($"{flier}, latency {latency}: {far / 128:0} m, levels {string.Join(", ", seen.Order())}, {p.Counters.Corrections} corrections, {p.Counters.Mismatches} mismatches, largest {p.Counters.MaxErrorTiles * 2:0.00} m");
        output.WriteLine(trace.ToString());
        Assert.Equal(0, w.World.RuntimeErrorCount);
        Assert.Equal([1, 2, 3], seen.Order());
        Assert.Equal(0, trace.Faults);
    }
}
