using System.IO;
using System.Text.Json.Nodes;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.Replication;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Open space (docs/ai/specs/endless-space.md) through the real server and the game's own client and prediction: a station of two decks in the middle of a stack of levels that
/// goes on up, down and to all sides past it. One flies anywhere there, builds anywhere, and the client foresees every movement, as it has a tile before anyone meets it.
/// </summary>
public class OpenSpaceGameplayTests(ITestOutputHelper output)
{
    internal const int Second = 20, Size = 24;

    // Level 1 is the room one joins in; 2 to 12 are open space from -120 to 160, with the station's two decks on 6 and 7.
    internal const int Lowest = 2, LowerDeck = 6, UpperDeck = 7, Highest = 12;

    internal static RealHeadlessWorld Station(int latency = 0, int highest = Highest, float speed = 1f, int framesPerTick = 3)
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5, TimeoutSteps = 4000, MinLatencySteps = latency, MaxLatencySteps = latency },
            new ServerConfig { Seed = 7, RoomWidth = Size, RoomHeight = Size, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = speed, DevCommands = true }, framesPerTick, strict: false);
        In(w, () =>
        {
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1f, "room", Dm.list(Dm.kv(ZTRAIT_STATION, Dm.TRUE))));
            SSmapping.z_level_to_stack = Dm.list(Dm.list(1f));
            Dm.@new<area_space_nearstation>(); // (what is built in space belongs to it)
            Dm.world.turf = typeof(turf_open_space_basic);
            OpenSpace.Add("Station", new TileGrid(Lowest, highest, LowerDeck, UpperDeck, -120, -120, 160, 160));
            SSatoms.InitializeAtoms(block(1, 1, LowerDeck, Dm.world.maxx, Dm.world.maxy, UpperDeck));
            // the decks: a hut of 7 by 7 tiles, open to space on one side, with a roof on the upper one's floor
            for (int x = 8; x <= 14; x++)
                for (int y = 8; y <= 14; y++)
                {
                    Lay(x, y, LowerDeck, x is 8 or 14 || y is 8 or 14 && x != 11 ? typeof(turf_closed_wall) : typeof(turf_open_floor_iron));
                    Lay(x, y, UpperDeck, typeof(turf_open_floor_plating));
                }
            return 0;
        });
        return w;
    }

    private static void Lay(int x, int y, int z, Type type) => Waiting.Detach(locate(x, y, z).ChangeTurf(type));

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void In(RealHeadlessWorld w, Action f)
    {
        using (w.World.Enter())
            f();
    }

    // A player with wings whom space does no harm, at a place in it.
    internal static mob_living_carbon_human Flier(RealHeadlessWorld w, RealHeadlessWorld.Player p, int x, int y, int z)
    {
        var me = (mob_living_carbon_human)w.MobOf(p);
        In(w, () =>
        {
            foreach (string trait in new string[] { TRAIT_GODMODE, TRAIT_NOBREATH, TRAIT_RESISTCOLD, TRAIT_RESISTLOWPRESSURE })
                ADD_TRAIT(me, trait, "test");
            DevCommands.Fly(me);
            Waiting.Detach(me.forceMove(locate(x, y, z)));
        });
        return me;
    }

    private static MotionState State(RealHeadlessWorld w, mob who)
    {
        Assert.True(LocomotionSeam.TryGetState(w.World, who.dm_id, out MotionState state, out _));
        return state;
    }

    // The client against the world in a box on every open level.
    private static void AssertSame(RealHeadlessWorld w, RealHeadlessWorld.Player p, int west, int south, int east, int north)
    {
        for (int z = Lowest; z <= Highest; z++)
        {
            List<string> differences = In(w, () => V2Views.CellDifferences(p.Client.Replica, w.World, west, south, east, north, z));
            Assert.True(differences.Count == 0, V2Views.Describe(w.World.Tick, differences));
        }
    }

    private static void AssertNoRuntimes(RealHeadlessWorld w) => Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void Wherever_one_flies_out_there_the_client_foresees_it(int latency)
    {
        using RealHeadlessWorld w = Station(latency);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: latency > 0 ? 2 : 1);
        mob me = Flier(w, p, 11, 5, LowerDeck);
        var random = new Random(41 + latency);
        // things to meet, near the station and past its field on every side: walls, floors and lattices on seven levels
        In(w, () =>
        {
            for (int i = 0; i < 160; i++)
            {
                (int x, int y, int z) = (random.Next(-14, 40), random.Next(-14, 40), random.Next(LowerDeck - 3, UpperDeck + 4));
                if (locate(x, y, z) is not turf_open_space space)
                    continue;
                if (random.Next(3) == 0)
                    _ = Dm.@new<obj_structure_lattice>(space);
                else
                    Lay(x, y, z, random.Next(2) == 0 ? typeof(turf_closed_wall) : typeof(turf_open_floor_plating));
            }
        });
        w.Run(Second);
        AssertSame(w, p, -20, -20, 45, 45);

        int blocks = p.Client.Replica.Cells.Blocks.Count;
        var trace = new PredictionTrace(p);
        var levels = new HashSet<int>();
        (int west, int south, int east, int north) = (int.MaxValue, int.MaxValue, int.MinValue, int.MinValue);
        double far = 0;
        MotionState before = State(w, me);
        // round the station, past its field on every side, up and down: to the next corner at times, any other way the rest of it
        (int X, int Y)[] corners = [(-8, -8), (-8, 34), (34, 34), (34, -8)];
        int corner = 0;
        for (int leg = 0; leg < 140 && corner < 5; leg++)
        {
            (int x, int y) = corners[corner % 4];
            if (Math.Abs(before.TileX - x) < 7 && Math.Abs(before.TileY - y) < 7)
                (x, y) = corners[++corner % 4];
            p.Yaw = Math.IEEERemainder(Math.Atan2(before.TileX - x, y - before.TileY) + random.Next(3) switch { 0 => random.NextDouble() * 4 - 2, _ => 0 }, 2 * Math.PI);
            p.Pitch = random.Next(3) == 0 ? 0 : random.NextDouble() * 2.6 - 1.3;
            p.Keys = random.Next(10) switch { 0 => MoveKeys.Up, 1 => MoveKeys.Down, 2 => MoveKeys.Left, 3 => MoveKeys.Forward | MoveKeys.Up, _ => MoveKeys.Forward };
            trace.Leg = $"leg {leg} at tick {w.World.Tick} from {PredictionTrace.At(in before)}, {p.Keys}, yaw {p.Yaw:0.00}, pitch {p.Pitch:0.00}";
            w.Run(random.Next(5, 25), _ =>
            {
                MotionState now = State(w, me);
                far += Math.Sqrt(Math.Pow(now.X - before.X, 2) + Math.Pow(now.Y - before.Y, 2)) / 256;
                before = now;
                levels.Add(now.Z);
                (west, south, east, north) = (Math.Min(west, now.TileX), Math.Min(south, now.TileY), Math.Max(east, now.TileX), Math.Max(north, now.TileY));
                trace.Note();
            });
        }
        output.WriteLine($"latency {latency}: {far:0} tiles between ({west}, {south}) and ({east}, {north}) on levels {string.Join(", ", levels.Order())}; {p.Counters.Corrections} corrections, {p.Counters.Mismatches} mismatches");
        output.WriteLine(trace.ToString());
        Assert.Equal(0, trace.Faults);
        Assert.True(levels.Count >= 6 && west < 1 && south < 1 && east > Size && north > Size, "the flight did not go past the station on all sides");
        Assert.Equal(blocks, p.Client.Replica.Cells.Blocks.Count); // to fly adds nothing to what the client has
        AssertSame(w, p, west - 2, south - 2, east + 2, north + 2);
        AssertNoRuntimes(w);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void A_wall_built_ahead_of_a_flier_is_there_for_the_client_too(int latency)
    {
        using RealHeadlessWorld w = Station(latency);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: latency > 0 ? 2 : 1);
        mob me = Flier(w, p, -30, 60, 9);
        w.Run(Second);
        Assert.DoesNotContain(BlockAt.Of(-40, 60, 9), p.Client.Replica.Cells.Blocks);
        var trace = new PredictionTrace(p);
        (p.Yaw, p.Pitch, p.Keys) = (Math.PI / 2, 0, MoveKeys.Forward); // west
        // under way already, when a wall goes up five tiles ahead, in space where nobody built before
        w.Run(Second, _ => trace.Note());
        int at = State(w, me).TileX - 5;
        In(w, () =>
        {
            for (int y = 58; y <= 62; y++)
                for (int z = 8; z <= 10; z++)
                    Lay(at, y, z, typeof(turf_closed_wall));
        });
        w.Run(4 * Second, _ => trace.Note());
        MotionState stopped = State(w, me);
        output.WriteLine($"the wall at {at}, the flier stopped at {PredictionTrace.At(in stopped)}; {trace.Faults} corrections");
        Assert.Equal((at + 1, 60, 9), (stopped.TileX, stopped.TileY, stopped.Z));
        Assert.Equal((stopped.X, stopped.Y, stopped.Height), (p.Session.Prediction.Predicted.X, p.Session.Prediction.Predicted.Y, p.Session.Prediction.Predicted.Height));
        Assert.Contains(BlockAt.Of(at, 60, 9), p.Client.Replica.Cells.Blocks);
        Assert.Equal(0, trace.Faults);
        AssertSame(w, p, at - 12, 50, at + 12, 70);

        // torn down again, the way is free
        In(w, () =>
        {
            for (int y = 58; y <= 62; y++)
                for (int z = 8; z <= 10; z++)
                    Lay(at, y, z, typeof(turf_open_space_basic));
        });
        w.Run(2 * Second, _ => trace.Note());
        Assert.True(State(w, me).TileX < at - 3, "the way is free where the wall was");
        Assert.InRange(trace.Faults, 0, 1); // (who presses against a wall that goes hears of it a little later than it does, there as anywhere)
        AssertNoRuntimes(w);
    }

    // Flies one way until nothing goes on that way any more, then lets go of the keys: gives where it rests. With a level to reach: until it is there, and gives where it was then.
    private static MotionState Press(RealHeadlessWorld w, RealHeadlessWorld.Player p, mob who, MoveKeys keys, PredictionTrace trace, string leg, int to = 0)
    {
        (trace.Leg, p.Keys) = (leg, keys);
        MotionState reached = State(w, who);
        for (int i = 0; i < 4 * Second && reached.Z != to; i++)
        {
            w.Run(1, _ => trace.Note());
            reached = State(w, who);
        }
        p.Keys = MoveKeys.None;
        w.Run(Second, _ => trace.Note());
        MotionState at = State(w, who);
        Assert.Equal((at.X, at.Y, at.Z, at.Height), (p.Session.Prediction.Predicted.X, p.Session.Prediction.Predicted.Y, p.Session.Prediction.Predicted.Z, p.Session.Prediction.Predicted.Height));
        return to > 0 ? reached : at;
    }

    // Takes the wings off and puts magboots on, switched on.
    private static obj_item_clothing_shoes_magboots Booted(RealHeadlessWorld w, mob_living_carbon_human me) => In(w, () =>
    {
        DevCommands.Fly(me);
        if (me.shoes != null)
            Waiting.Detach(me.dropItemToGround(me.shoes));
        var worn = Dm.@new<obj_item_clothing_shoes_magboots>(me.loc);
        Waiting.Detach(me.equip_to_slot_or_del(worn, ITEM_SLOT_FEET));
        Waiting.Detach(worn.attack_self(me));
        return worn;
    });

    // A path to the east in empty space over the station, from (8, 11): what lies on each tile of it, on the level over the last.
    private const int PathLevel = UpperDeck + 2;

    public enum Way
    {
        Catwalks, // plating, catwalks, plating, lattices: a solar field
        Tops, // the tops of grilles, girders and walls, which stand on the level below
    }

    private static string Spot(MotionState s) => PredictionTrace.At(in s);

    private static void Pave(Way path)
    {
        for (int x = 8; x <= 19; x++)
            for (int y = 10; y <= 12; y++)
            {
                if (path == Way.Catwalks && x is <= 9 or 14)
                    Lay(x, y, PathLevel, typeof(turf_open_floor_plating));
                else if (path == Way.Catwalks)
                    _ = x < 14 ? Dm.@new<obj_structure_lattice_catwalk>(locate(x, y, PathLevel)) : Dm.@new<obj_structure_lattice>(locate(x, y, PathLevel));
                else if (x >= 16)
                    Lay(x, y, PathLevel - 1, typeof(turf_closed_wall));
                else
                    _ = x < 12 ? Dm.@new<obj_structure_grille>(locate(x, y, PathLevel - 1)) : (obj_structure)Dm.@new<obj_structure_girder>(locate(x, y, PathLevel - 1));
            }
    }

    [Theory]
    [InlineData(Way.Catwalks, 0)]
    [InlineData(Way.Catwalks, 3)]
    [InlineData(Way.Tops, 0)]
    [InlineData(Way.Tops, 3)]
    public void In_magboots_one_walks_on_metal_over_nothing_and_off_its_end(Way path, int latency)
    {
        using RealHeadlessWorld w = Station(latency);
        RealHeadlessWorld.Player p = w.Join("Zed", inputBufferTarget: latency > 0 ? 2 : 1);
        In(w, () => Pave(path));
        mob_living_carbon_human me = Flier(w, p, 11, 11, PathLevel + 1);
        obj_item_clothing_shoes_magboots boots = Booted(w, me);
        bool Held() => In(w, () => Dm.truthy(me.has_gravity()));
        w.Run(Second);
        Assert.False(Held());
        var trace = new PredictionTrace(p) { Leg = "down onto it" };
        In(w, () => Waiting.Detach(me.newtonian_move(0f, drift_force: 1f, dm_rise: -1f)));
        w.Run(Second / 2);
        trace.Forget(trace.Leg); // (nobody foresees the shove itself)
        w.Run(3 * Second, _ => trace.Note());
        MotionState at = State(w, me);
        Assert.Equal((11, 11, PathLevel, 0), (at.TileX, at.TileY, at.Z, at.Height));
        Assert.True(Held());

        (trace.Leg, p.Yaw, p.Pitch, p.Keys) = ("along it", -Math.PI / 2, -0.7, MoveKeys.Forward); // east, with an eye on the way
        for (int i = 0; i < 20 * Second && at.TileX < 19; i++)
        {
            w.Run(1, _ => trace.Note());
            at = State(w, me);
            Assert.True(at.TileX > 19 || at.Z == PathLevel && at.Height == 0 && Held(), $"came off at {PredictionTrace.At(in at)}");
        }
        trace.Leg = "off its end";
        w.Run(2 * Second, _ => trace.Note());
        p.Keys = MoveKeys.None;
        w.Run(Second, _ => trace.Note());
        at = State(w, me);
        Assert.True(at.TileX > 21 && at.Z == PathLevel && !Held(), $"drifted to {PredictionTrace.At(in at)}");
        output.WriteLine(trace.ToString());
        Assert.Equal(0, trace.Faults);

        // without the boots on it holds nobody
        In(w, () => Waiting.Detach(me.forceMove(locate(11, 11, PathLevel))));
        w.Run(Second);
        Assert.True(Held());
        In(w, () => Waiting.Detach(boots.attack_self(me)));
        w.Run(2);
        Assert.False(Held());
        AssertNoRuntimes(w);
    }

    [Fact]
    public void What_goes_from_under_magboots_lets_go_and_what_is_built_there_takes_hold()
    {
        using RealHeadlessWorld w = Station();
        RealHeadlessWorld.Player p = w.Join("Zed", inputBufferTarget: 1);
        mob_living_carbon_human me = Flier(w, p, 11, 11, PathLevel);
        Booted(w, me);
        bool Held() => In(w, () => Dm.truthy(me.has_gravity()));
        w.Run(Second);
        Assert.False(Held());
        foreach (Type kind in new[] { typeof(obj_structure_lattice), typeof(obj_structure_lattice_catwalk) })
        {
            var under = In(w, () => (obj_structure)Dm.@new(kind, locate(11, 11, PathLevel)));
            w.Run(1);
            Assert.True(Held(), $"on {kind.Name} at {Spot(State(w, me))}, which is at {In(w, () => $"{under.x}, {under.y}, {under.z}, anchored {under.anchored}, gone {under.gc_destroyed}")}");
            In(w, () => GlobalProcs.qdel(under));
            w.Run(1);
            Assert.False(Held(), $"without {kind.Name}");
            MotionState at = State(w, me);
            Assert.True((at.TileX, at.TileY, at.Z, at.Height) == (11, 11, PathLevel, 0), $"without {kind.Name} one floats where one was, not at {Spot(at)}");
        }
        // on top of what is as high as its level, not of what is lower
        foreach ((Type kind, bool holds) in new[] { (typeof(obj_structure_grille), true), (typeof(obj_structure_girder), true), (typeof(obj_structure_safe), false), (typeof(obj_structure_rack), false) })
        {
            var under = In(w, () => (obj_structure)Dm.@new(kind, locate(11, 11, PathLevel - 1)));
            w.Run(1);
            MotionState at = State(w, me);
            Assert.True(Held() == holds && (at.Z, at.Height) == (PathLevel, 0), $"over {kind.Name}: held {Held()} at {Spot(at)}");
            In(w, () => GlobalProcs.qdel(under));
            w.Run(1);
            Assert.False(Held(), $"when {kind.Name} is gone");
        }
        AssertNoRuntimes(w);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void In_magboots_one_sets_up_a_solar_panel_from_the_lane_of_catwalks_beside_it(int latency)
    {
        using RealHeadlessWorld w = Station(latency);
        RealHeadlessWorld.Player p = w.Join("Zed", inputBufferTarget: latency > 0 ? 2 : 1);
        In(w, () => Pave(Way.Catwalks));
        mob_living_carbon_human me = Flier(w, p, 9, 11, PathLevel); // (on the floor at the lane's near end, where the console stands)
        Booted(w, me);
        In(w, () => ADD_TRAIT(me, TRAIT_ADVANCEDTOOLUSER, "test"));
        w.Run(Second);
        void Hold(Func<turf, obj_item> make) => In(w, () =>
        {
            Waiting.Detach(me.drop_all_held_items());
            Waiting.Detach(me.put_in_hands(make(me.loc as turf)));
        });
        void Click(atom target)
        {
            In(w, () => Waiting.Detach(me.ClickOn(target, "left=1")));
            w.Run(Second);
        }
        turf At(int x) => In(w, () => locate(x, 11, PathLevel));
        T On<T>(int x) where T : atom => In(w, () => Dm.locate<T>(locate(x, 11, PathLevel)));
        var trace = new PredictionTrace(p) { Leg = "along the lane" };
        void WalkTo(int x)
        {
            int way = Math.Sign(x - State(w, me).TileX), middle = x * 256;
            (p.Yaw, p.Keys) = (-way * Math.PI / 2, way == 0 ? MoveKeys.None : MoveKeys.Forward);
            for (int i = 0; i < 5 * Second && (middle - p.Session.Prediction.Predicted.X) * way > 20; i++)
                w.Run(1, _ => trace.Note());
            p.Keys = MoveKeys.None;
            w.Run(Second / 2, _ => trace.Note());
            MotionState at = State(w, me);
            Assert.Equal((x, 11, PathLevel, 0), (at.TileX, at.TileY, at.Z, at.Height));
        }

        // a cable from the console to the panel, laid from the lane
        Hold(on => Dm.@new<obj_item_stack_cable_coil>(on));
        for (int x = 9; x <= 13; x++)
        {
            WalkTo(x);
            Click(At(x));
            Assert.NotNull(On<obj_structure_cable>(x));
        }
        Click(At(14));
        Assert.NotNull(On<obj_structure_cable>(14));
        // the panel, on the floor across the lane's end
        var frame = In(w, () => Dm.@new<obj_item_solar_assembly>(At(14)));
        Hold(on => Dm.@new<obj_item_wrench>(on));
        Click(frame);
        Assert.True(In(w, () => Dm.truthy(frame.anchored)));
        Hold(on => Dm.@new<obj_item_stack_sheet_glass>(on, 5));
        Click(frame);
        var panel = On<obj_machinery_power_solar>(14);
        Assert.NotNull(panel);
        // and back to the console, which finds it
        WalkTo(10);
        var console = In(w, () => Dm.@new<obj_machinery_power_solar_control>(At(9)));
        In(w, () => Waiting.Detach(me.drop_all_held_items()));
        w.Run(Second);
        p.Keys = MoveKeys.Forward; // (up to it)
        w.Run(Second);
        p.Keys = MoveKeys.None;
        w.Run(Second);
        In(w, () =>
        {
            Waiting.Detach(console.set_machine_stat(0)); // (open space gives a machine no power)
            var ui = Dm.@new<datum_tgui>(me, console, "SolarControl", "Solar");
            Assert.Equal(UI_INTERACTIVE, Dm.num(Waiting.NoSleep(console.ui_status(me, GLOB.default_state))));
            Waiting.Detach(console.ui_act("refresh", Dm.list(), ui, null));
        });
        Assert.Same(console, In(w, () => panel.control));
        output.WriteLine(trace.ToString());
        Assert.Equal(0, trace.Faults);
        AssertNoRuntimes(w);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void Magboots_pull_their_wearer_onto_a_roof_and_hold_there(int latency)
    {
        using RealHeadlessWorld w = Station(latency);
        RealHeadlessWorld.Player p = w.Join("Zed", inputBufferTarget: latency > 0 ? 2 : 1);
        CeilingSystem roofs = CeilingSystem.Of(w.World);
        In(w, () =>
        {
            for (int x = 8; x <= 14; x++)
                for (int y = 8; y <= 14; y++)
                    Assert.True(roofs.Set(x, y, UpperDeck, CeilingState.Of(CeilingState.Plating)));
        });
        mob_living_carbon_human me = Flier(w, p, 11, 11, UpperDeck + 3);
        bool Held() => In(w, () => Dm.truthy(me.has_gravity()));
        obj_item_clothing_shoes_magboots boots = Booted(w, me);
        w.Run(Second);
        Assert.Same(boots, me.shoes);
        Assert.False(Held());
        var trace = new PredictionTrace(p) { Leg = "down onto the roof" };
        void Push(float angle, float rise)
        {
            In(w, () => Waiting.Detach(me.newtonian_move(angle, drift_force: 1f, dm_rise: rise)));
            w.Run(Second / 2);
            trace.Forget(trace.Leg); // (nobody foresees the shove itself)
        }
        Push(0f, -1f);
        w.Run(3 * Second, _ => trace.Note());
        MotionState at = State(w, me);
        Assert.Equal((11, 11, UpperDeck + 1, 0), (at.TileX, at.TileY, at.Z, at.Height));
        Assert.True(Held());

        (trace.Leg, p.Keys) = ("along the roof", MoveKeys.Forward); // (north)
        w.Run(Second / 2, _ => trace.Note());
        p.Keys = MoveKeys.None;
        w.Run(Second / 2, _ => trace.Note());
        at = State(w, me);
        Assert.True(at.TileY > 11 && Held(), $"walked to {PredictionTrace.At(in at)}");

        (trace.Leg, p.Keys) = ("off the roof's edge", MoveKeys.Forward);
        w.Run(3 * Second, _ => trace.Note());
        p.Keys = MoveKeys.None;
        w.Run(Second / 2, _ => trace.Note());
        at = State(w, me);
        Assert.True(at.TileY > 16 && at.Z == UpperDeck + 1 && !Held(), $"drifted to {PredictionTrace.At(in at)}");
        In(w, () => Waiting.Detach(me.forceMove(locate(11, 12, UpperDeck + 1))));
        w.Run(Second);
        at = State(w, me);
        trace.Forget(trace.Leg);
        Assert.True(Held());

        // the roof goes from under the boots: nothing holds any more, and a push sends one off, over the edge and back onto what is left of the roof from the side
        In(w, () => Assert.True(roofs.Set(at.TileX, at.TileY, UpperDeck, default)));
        w.Run(1);
        Assert.False(Held());
        In(w, () => Assert.True(roofs.Set(at.TileX, at.TileY, UpperDeck, CeilingState.Of(CeilingState.Plating))));
        w.Run(1);
        Assert.True(Held());
        In(w, () => Waiting.Detach(me.forceMove(locate(11, 18, UpperDeck + 1))));
        trace.Leg = "moved beside the roof";
        w.Run(Second);
        trace.Forget(trace.Leg);
        Assert.False(Held());
        trace.Leg = "from the side onto the roof";
        Push(180f, 0f);
        w.Run(3 * Second, _ => trace.Note());
        at = State(w, me);
        Assert.Equal((11, 14, UpperDeck + 1, 0), (at.TileX, at.TileY, at.Z, at.Height));

        output.WriteLine(trace.ToString());
        Assert.Equal(0, trace.Faults);
        AssertNoRuntimes(w);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void A_roof_and_a_floor_stop_a_flier_and_a_hole_in_them_lets_one_in_and_out(int latency)
    {
        using RealHeadlessWorld w = Station(latency);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: latency > 0 ? 2 : 1);
        void Roof(bool there) => In(w, () => Assert.True(CeilingSystem.Of(w.World).Set(11, 11, UpperDeck, there ? CeilingState.Of(CeilingState.Plating) : default)));
        In(w, () =>
        {
            // the upper deck becomes a room as well: walls round it, a roof over it
            for (int x = 8; x <= 14; x++)
                for (int y = 8; y <= 14; y++)
                    if (x is 8 or 14 || y is 8 or 14)
                        Lay(x, y, UpperDeck, typeof(turf_closed_wall));
                    else
                        Assert.True(CeilingSystem.Of(w.World).Set(x, y, UpperDeck, CeilingState.Of(CeilingState.Plating)));
        });
        mob me = Flier(w, p, 11, 11, UpperDeck + 3);
        w.Run(Second);
        var trace = new PredictionTrace(p);

        MotionState on = Press(w, p, me, MoveKeys.Down, trace, "down onto the roof");
        Assert.Equal((11, 11, UpperDeck + 1, 0), (on.TileX, on.TileY, on.Z, on.Height));
        Roof(false);
        w.Run(Second / 2);
        MotionState inside = Press(w, p, me, MoveKeys.Down, trace, "down through the hole");
        Assert.Equal((11, 11, UpperDeck, 0), (inside.TileX, inside.TileY, inside.Z, inside.Height));
        MotionState outside = Press(w, p, me, MoveKeys.Up, trace, "up through the hole", to: UpperDeck + 2);
        Assert.Equal((11, 11, UpperDeck + 2), (outside.TileX, outside.TileY, outside.Z));
        Roof(true);
        w.Run(Second / 2);
        on = Press(w, p, me, MoveKeys.Down, trace, "down onto the mended roof");
        Assert.Equal((UpperDeck + 1, 0), (on.Z, on.Height));

        // the other way round: from under the station
        In(w, () => Waiting.Detach(me.forceMove(locate(11, 11, LowerDeck - 3))));
        trace.Leg = "moved under the station";
        w.Run(Second);
        trace.Forget(trace.Leg);
        MotionState under = Press(w, p, me, MoveKeys.Up, trace, "up under the floor");
        Assert.Equal((11, 11, LowerDeck - 1), (under.TileX, under.TileY, under.Z));
        In(w, () => Lay(11, 11, LowerDeck, typeof(turf_open_space_basic)));
        w.Run(Second / 2);
        inside = Press(w, p, me, MoveKeys.Up, trace, "up through the floor");
        Assert.Equal((11, 11, LowerDeck), (inside.TileX, inside.TileY, inside.Z)); // under the upper deck's floor
        Assert.True(inside.Height > 0);
        outside = Press(w, p, me, MoveKeys.Down, trace, "down through the floor", to: LowerDeck - 2);
        Assert.Equal((11, 11, LowerDeck - 2), (outside.TileX, outside.TileY, outside.Z));

        output.WriteLine(trace.ToString());
        Assert.Equal(0, trace.Faults);
        AssertSame(w, p, 0, 0, Size, Size);
        AssertNoRuntimes(w);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void At_a_far_end_of_space_one_comes_in_again_from_the_opposite_side(int latency)
    {
        using RealHeadlessWorld w = Station(latency);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: latency > 0 ? 2 : 1);
        mob me = Flier(w, p, 40, 5, Highest - 2);
        w.Run(Second);
        var trace = new PredictionTrace(p) { Leg = "over the top" };
        var levels = new List<int>();
        p.Keys = MoveKeys.Up;
        w.Run(5 * Second, _ =>
        {
            trace.Note();
            if (levels.Count == 0 || levels[^1] != State(w, me).Z)
                levels.Add(State(w, me).Z);
        });
        output.WriteLine("levels " + string.Join(", ", levels));
        int top = levels.IndexOf(Highest - 1);
        Assert.True(top >= 0 && levels.Skip(top + 1).SkipWhile(z => z == Highest).First() == Lowest + 1, "from the topmost level one comes to the lowest");
        Assert.Contains(Lowest + 3, levels.Skip(top)); // and flies on up from there
        MotionState now = State(w, me);
        Assert.Equal((40, 5), (now.TileX, now.TileY));

        (p.Keys, p.Yaw, trace.Leg) = (MoveKeys.None, Math.PI / 2, "past the west end");
        w.Run(Second); // (the key is let go when the server hears of it)
        In(w, () => Waiting.Detach(me.forceMove(locate(-115, 30, 9))));
        w.Run(Second);
        trace.Forget(trace.Leg);
        trace.Leg = "past the west end";
        p.Keys = MoveKeys.Forward;
        w.Run(5 * Second, _ => trace.Note());
        now = State(w, me);
        Assert.InRange(now.TileX, 130, 159);
        Assert.Equal((30, 9), (now.TileY, now.Z));
        output.WriteLine($"{trace.Faults} corrections\n{trace}");
        Assert.InRange(trace.Faults, 0, 4); // the one place where the client is put somewhere else by the server: 4 km out
        p.Keys = MoveKeys.None;
        w.Run(Second);
        AssertSame(w, p, now.TileX - 20, now.TileY - 10, now.TileX + 2, now.TileY + 10);
        AssertNoRuntimes(w);
    }

    /// <summary>One reads from a GPS which way a ruin is, how far off and how much higher or lower, and flies there: past the sides of the station's field, and nothing on the way corrects the client.</summary>
    [Theory]
    [InlineData(-190, 40, 90)]
    [InlineData(150, -160, 340)]
    public void A_ruin_is_found_by_its_GPS_and_reached_in_flight(int ruinX, int ruinY, int ruinZ)
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5, TimeoutSteps = 4000, MinLatencySteps = 2, MaxLatencySteps = 2 },
            new ServerConfig { Seed = 7, RoomWidth = Size, RoomHeight = Size, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f, DevCommands = true }, strict: false);
        In(w, () =>
        {
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1f, "room", Dm.list(Dm.kv(ZTRAIT_STATION, Dm.TRUE))));
            SSmapping.z_level_to_stack = Dm.list(Dm.list(1f));
            Dm.@new<area_space_nearstation>();
            Dm.world.turf = typeof(turf_open_space_basic);
            OpenSpace.Add("Station", new TileGrid(2, 401, 201, 202, -600, -600, 600, 600));
            SSatoms.InitializeAtoms(block(1, 1, 201, Dm.world.maxx, Dm.world.maxy, 202));
            for (int x = -3; x <= 3; x++)
                for (int y = -3; y <= 3; y++)
                    Lay(ruinX + x, ruinY + y, ruinZ, typeof(turf_open_floor_plating));
            obj_item_gps there = Dm.@new<obj_item_gps>(locate(ruinX, ruinY, ruinZ));
            ((datum_component_gps)there.GetComponent(typeof(datum_component_gps))).gpstag = "RUIN";
        });
        RealHeadlessWorld.Player p = w.Join("Pilot", inputBufferTarget: 2);
        mob_living_carbon_human me = Flier(w, p, 12, 12, 204);
        In(w, () => Hold(w, me, Dm.@new<obj_item_gps>(me.loc)));
        w.Run(Second);
        p.Session.Keybinding(KeybindingCode.ActivateInhand);
        w.Run(Second);
        UiWindowState window = Assert.Single(p.Session.Replica.UiWindows.Tgui());
        Assert.Equal("Gps", window.Interface);
        UiValue Signal() => Assert.Single(window.Merged.Arr("signals"), s => s.Str("entrytag") == "RUIN");
        output.WriteLine($"at the start: {Signal().Num("dist")} away at {Signal().Num("degrees")} degrees, {Signal().Num("height")} up");

        var trace = new PredictionTrace(p) { Leg = "to the ruin" };
        int seconds = 0;
        for (; seconds < 200 && Signal().Num("dist") > 4; seconds++)
        {
            double away = Signal().Num("dist"), height = Signal().Num("height"), turn = Signal().Num("degrees") * Math.PI / 180; // (clockwise from north; a level is as high as a tile is wide)
            p.Yaw = Math.IEEERemainder(-turn, 2 * Math.PI);
            p.Pitch = Math.Asin(Math.Clamp(height / away, -1, 1));
            p.Keys = MoveKeys.Forward;
            w.Run(Second, _ => trace.Note());
        }
        p.Keys = MoveKeys.None;
        w.Run(Second, _ => trace.Note());
        MotionState at = State(w, me);
        output.WriteLine($"after {seconds} s at {PredictionTrace.At(in at)}\n{trace}");
        Assert.True(Math.Abs(at.TileX - ruinX) < 9 && Math.Abs(at.TileY - ruinY) < 9 && Math.Abs(at.Z - ruinZ) < 9, "it is not there");
        Assert.Equal("/turf/open/floor/plating", p.Client.Replica.TurfTypeAt(ruinX, ruinY, ruinZ));
        Assert.Contains(p.Client.Replica.Entities, e => e.State.X == ruinX && e.State.Y == ruinY && e.State.Z == ruinZ); // the GPS that lies there
        Assert.Equal(0, trace.Faults);
        AssertNoRuntimes(w);
    }

    // tg's multi-z debug map (52 by 52 tiles, 13 levels with the hull on 6 to 8) with the setting MetaStation Tall has: the repository's maps, but for the one file.
    // Null where links cannot be made.
    private static string MapsWithOpenSpace(string name)
    {
        string maps = MultizDebugBreachTests.RepoMaps(), folder = Path.Combine(Path.GetTempPath(), "anomaly-open-space-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "map_jsons"));
        try
        {
            foreach (string part in Directory.GetDirectories(maps).Where(d => Path.GetFileName(d) != "map_jsons"))
                Directory.CreateSymbolicLink(Path.Combine(folder, Path.GetFileName(part)), part);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Directory.Delete(folder, true);
            return null;
        }
        foreach (string file in Directory.GetFiles(Path.Combine(maps, "map_jsons")))
            File.Copy(file, Path.Combine(folder, "map_jsons", Path.GetFileName(file)));
        string json = Path.Combine(folder, "map_jsons", name + ".json");
        JsonNode config = JsonNode.Parse(File.ReadAllText(json));
        config["open_space"] = true;
        File.WriteAllText(json, config.ToJsonString());
        return folder;
    }

    /// <summary>A server starts on a map that asks for open space, and a flier goes all round its station: over the roof, down the far side and back underneath.</summary>
    [Fact]
    public void A_map_that_asks_for_it_is_started_with_open_space_round_it()
    {
        string maps = MapsWithOpenSpace("multiz_debug");
        if (maps == null)
            return;
        try
        {
            using RealHeadlessWorld w = MultizDebugBreachTests.Boot(maps);
            Assert.Equal(OpenSpace.Round + 1, OpenSpace.GroundLevel(w.World)); // the map's level 1
            const int Up = OpenSpace.Round;
            In(w, () =>
            {
                Assert.IsAssignableFrom<turf_closed>(locate(42, 20, Up + 6)); // the east hull
                Assert.IsAssignableFrom<turf_open_space>(locate(43, 20, Up + 6));
                Assert.Null(GET_TURF_ABOVE(locate(20, 20, Up + 13))); // nobody has been over the last of its levels
                Assert.True(MapView.IsUnmade(w.World, 20, 20, Up + 14));
                Assert.True(MapView.IsUnmade(w.World, 20, 20, 1));
            });
            RealHeadlessWorld.Player p = w.Join("Flier");
            Assert.Equal(OpenSpace.Round + 1, p.Client.Replica.Cells.GroundLevel);
            mob me = Flier(w, p, 47, 20, Up + 6);
            w.Run(Second);
            var trace = new PredictionTrace(p);
            MotionState Fly(MoveKeys keys, double yaw, int ticks, string leg)
            {
                (p.Yaw, trace.Leg, p.Keys) = (yaw, leg, keys);
                w.Run(ticks, _ => trace.Note());
                p.Keys = MoveKeys.None;
                w.Run(Second, _ => trace.Note());
                output.WriteLine($"{leg}: {State(w, me).TileX}, {State(w, me).TileY}, {State(w, me).Z - Up}");
                return State(w, me);
            }

            MotionState at = Fly(MoveKeys.Up, 0, 7 * Second, "up past the last of the map's own levels");
            Assert.True(at.Z > Up + 13, "over the map: " + (at.Z - Up));
            at = Fly(MoveKeys.Forward, Math.PI / 2, 12 * Second, "over the station");
            Assert.InRange(at.TileX, 2, 10);
            at = Fly(MoveKeys.Down, 0, 14 * Second, "down the far side");
            Assert.True(at.Z < Up + 1, "under the map: " + (at.Z - Up));
            at = Fly(MoveKeys.Forward, -Math.PI / 2, 12 * Second, "back under the station");
            Assert.InRange(at.TileX, 43, 51);
            Fly(MoveKeys.Up, 0, 7 * Second, "up beside the hull");
            output.WriteLine($"{trace.Faults} corrections\n{trace}");
            Assert.Equal(0, trace.Faults);
            Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
        }
        finally
        {
            foreach (string link in Directory.GetDirectories(maps).Where(d => new DirectoryInfo(d).LinkTarget != null))
                Directory.Delete(link); // (the link, not what it leads to)
            Directory.Delete(maps, true);
        }
    }

    [Fact]
    public void The_dev_menu_is_told_which_blocks_of_tiles_the_server_keeps()
    {
        using RealHeadlessWorld w = Station();
        RealHeadlessWorld.Player p = w.Join("Flier");
        var reports = new List<DevBlockReport>();
        p.Client.DevBlockReportReceived += reports.Add;
        Flier(w, p, 90, -56, 9);
        In(w, () => Lay(72, -56, 9, typeof(turf_open_floor_plating))); // the middle of the block of 65 to 80 and -63 to -48
        w.Run(3);
        p.Session.DevBlockProbe(90, -56, 9);
        w.Run(3);
        DevBlockReport report = Assert.Single(reports);
        Assert.Equal(new BlockAt(5, -4, 9), report.Middle);
        DevBlock Of(int x, int y) => Assert.Single(report.Blocks, b => b.At == new BlockAt(x, y, 9));
        Assert.Equal((DevBlockKind.Built, 256, 1), (Of(4, -4).Kind, Of(4, -4).Tiles, Of(4, -4).Built));
        Assert.Equal((DevBlockKind.Rim, 16, 0), (Of(3, -4).Kind, Of(3, -4).Tiles, Of(3, -4).Built)); // its eastmost column
        Assert.Equal((DevBlockKind.Rim, 1, 0), (Of(3, -5).Kind, Of(3, -5).Tiles, Of(3, -5).Built)); // and one corner
        Assert.Equal((DevBlockKind.Passing, 0), (Of(5, -4).Kind, Of(5, -4).Built)); // the flier's
        Assert.All(report.Blocks, b => Assert.InRange(b.At.Z, 5, Highest));

        p.Session.DevBlockProbe(11, 11, LowerDeck);
        w.Run(3);
        DevBlock deck = Assert.Single(reports[1].Blocks, b => b.At == BlockAt.Of(11, 11, LowerDeck));
        Assert.Equal((DevBlockKind.Whole, 256), (deck.Kind, deck.Tiles));
        Assert.InRange(deck.Built, 7 * 7, 7 * 7);
        AssertNoRuntimes(w);
    }

    private static void Hold(RealHeadlessWorld w, mob_living_carbon_human who, obj_item what)
    {
        Waiting.NoSleep(who.drop_all_held_items());
        Waiting.NoSleep(who.put_in_hands(what));
    }

    [Fact]
    public void One_builds_shoots_and_is_hunted_out_there_as_on_the_station()
    {
        using RealHeadlessWorld w = Station(latency: 2);
        RealHeadlessWorld.Player a = w.Join("Alice", inputBufferTarget: 2), b = w.Join("Bob", inputBufferTarget: 2);
        mob_living_carbon_human alice = Flier(w, a, -60, -60, 11), bob = Flier(w, b, -60, -54, 11);
        In(w, () => Hold(w, alice, Dm.@new<obj_item_stack_rods>(alice.loc, 10f)));
        w.Run(Second);

        // rods make a lattice of the next tile, floor tiles a floor of that
        var next = new ClickTarget(TargetKind.Turf, 0, -60, -59, 11);
        Assert.True(a.Session.Click(next, ClickButton.Left, ClickModifiers.None));
        w.Run(Second);
        long lattice = In(w, () => Dm.locate<obj_structure_lattice>(locate(-60, -59, 11))?.dm_id ?? 0);
        Assert.NotEqual(0, lattice);
        In(w, () => Hold(w, alice, Dm.@new<obj_item_stack_tile_iron>(alice.loc, 10f)));
        w.Run(Second);
        foreach (RealHeadlessWorld.Player p in new[] { a, b })
            Assert.True(p.Client.Replica.TryGet(lattice, out _), p.Name + " sees the lattice");
        Assert.True(a.Session.Click(next, ClickButton.Left, ClickModifiers.None));
        w.Run(Second);
        foreach (RealHeadlessWorld.Player p in new[] { a, b })
        {
            Assert.Equal("/turf/open/floor/plating", p.Client.Replica.TurfTypeAt(-60, -59, 11));
            Assert.False(p.Client.Replica.TryGet(lattice, out _), p.Name + " sees that the lattice is gone");
            AssertSame(w, p, -80, -80, -40, -40);
        }

        // a shot finds its mark
        In(w, () =>
        {
            REMOVE_TRAIT(bob, TRAIT_GODMODE, "test");
            Hold(w, alice, Dm.@new<obj_item_gun_energy_disabler>(alice.loc));
        });
        w.Run(Second);
        float stamina = In(w, () => Dm.num(bob.get_stamina_loss()));
        Assert.True(a.Session.Click(new ClickTarget(TargetKind.Entity, bob.dm_id, 0, 0, 0, 16, 18, AimZone.Chest), ClickButton.Left, ClickModifiers.None));
        w.Run(Second);
        Assert.Equal(stamina + 30, In(w, () => Dm.num(bob.get_stamina_loss())), 0.01);

        // a carp comes after her where she flies, as long as it sees her
        mob_living_basic_carp carp = In(w, () =>
        {
            REMOVE_TRAIT(alice, TRAIT_GODMODE, "test");
            Waiting.Detach(bob.forceMove(locate(5, 5, 1)));
            var fish = Dm.@new<mob_living_basic_carp>(locate(-66, -61, 11));
            ((datum_ai_controller)fish.ai_controller).clear_blackboard_key(BB_CARP_RIFT); // (which it would come through)
            return fish;
        });
        float before = In(w, () => Dm.num(alice.get_brute_loss()));
        for (int i = 0; i < 400 && !In(w, () => ReferenceEquals(((datum_ai_controller)carp.ai_controller).blackboard[BB_CURRENT_TARGET], alice)); i++)
            w.Run(1);
        (a.Yaw, a.Pitch, a.Keys) = (-2.2, -0.9, MoveKeys.Forward); // south-east and down
        w.Run(Second);
        a.Keys = MoveKeys.None;
        int ticks = 0;
        while (ticks++ < 900 && In(w, () => Dm.num(alice.get_brute_loss())) <= before)
            w.Run(1);
        MotionState it = State(w, carp), she = State(w, alice);
        output.WriteLine($"bitten after {ticks} ticks: the carp is at {PredictionTrace.At(in it)}, Alice at {PredictionTrace.At(in she)}");
        Assert.True(In(w, () => Dm.num(alice.get_brute_loss())) > before, "the carp came after her and bit");
        Assert.True(she.Z < 11 && she.TileY < -61, "she had flown off");
        AssertNoRuntimes(w);
    }

    [Fact]
    public void One_who_flies_over_the_station_aims_at_what_is_on_its_roof()
    {
        using RealHeadlessWorld w = Station();
        RealHeadlessWorld.Player p = w.Join("Alice");
        mob_living_carbon_human me = Flier(w, p, 4, 11, Highest - 1); // (beside it: nobody needed the tiles right under her)
        long crate = In(w, () => Dm.@new<obj_structure_closet_crate>(locate(9, 11, UpperDeck)).dm_id);
        w.Run(2 * Second);
        var heard = new List<ServerText>();
        p.Client.ServerTextReceived += heard.Add;
        foreach (ClickTarget target in new ClickTarget[] { new(TargetKind.Entity, crate, 0, 0, 0, 16, 16), new(TargetKind.Turf, 0, 10, 11, UpperDeck, 16, 16) })
        {
            heard.Clear();
            Assert.True(p.Session.Click(target, ClickButton.Left, ClickModifiers.Shift));
            w.Run(Second);
            Assert.True(heard.Any(t => t.Html != null && t.Html.Contains("boxed_message", StringComparison.Ordinal)), $"she examines {target}");
        }
        AssertNoRuntimes(w);
    }

    [Fact]
    public void What_is_thrown_and_what_is_heard_out_there_reaches_both_clients()
    {
        using RealHeadlessWorld w = Station();
        RealHeadlessWorld.Player alice = w.Join("Alice"), bob = w.Join("Bob");
        mob_living_carbon_human thrower = Flier(w, alice, -20, -20, 4);
        Flier(w, bob, -16, -14, 4);
        obj_item_wrench wrench = In(w, () =>
        {
            var held = Dm.@new<obj_item_wrench>(thrower.loc);
            Hold(w, thrower, held);
            return held;
        });
        w.Run(Second);
        Assert.Same(thrower, In(w, () => wrench.loc));
        var heard = new List<SoundEvent>();
        bob.Client.Replica.SoundsReceived += heard.AddRange;

        alice.Session.Keybinding(KeybindingCode.ToggleThrowMode);
        w.Run(3);
        Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Turf, 0, -20, -8, 4), ClickButton.Left, ClickModifiers.None));
        w.Run(6 * Second);
        (float x, float y, float z) = In(w, () => (wrench.x, wrench.y, wrench.z));
        output.WriteLine($"the wrench is at {x}, {y}, {z}; {heard.Count} sounds");
        Assert.True(y > -8, "it goes on through space"); // tg: nothing stops it there
        foreach (RealHeadlessWorld.Player p in new[] { alice, bob })
        {
            Assert.True(p.Client.Replica.TryGet(wrench.dm_id, out ReplicaEntity seen), p.Name + " sees it");
            Assert.InRange(Math.Abs(seen.State.Y - y), 0, 1);
        }
        In(w, () => playsound(locate(-19, -14, 4), "sound/items/tools/wirecutter.ogg", 50, Dm.TRUE));
        w.Run(3);
        Assert.Contains(heard, s => (s.X, s.Y) == (-19, -14));
        AssertNoRuntimes(w);
    }

    [Fact]
    public void Who_joins_later_finds_what_was_built_and_a_minute_after_the_last_flight_space_is_empty_again()
    {
        using RealHeadlessWorld w = Station();
        RealHeadlessWorld.Player alice = w.Join("Alice");
        mob me = Flier(w, alice, 40, 40, 10);
        In(w, () => Lay(90, -60, 3, typeof(turf_open_floor_plating)));
        w.Run(2); // (a tile's surroundings are made at the end of the tick it is built in)
        int still = In(w, () => MapView.OpenTurfs(w.World).Count());
        (alice.Yaw, alice.Pitch, alice.Keys) = (0.7, 0.2, MoveKeys.Forward);
        w.Run(10 * Second);
        alice.Keys = MoveKeys.None;
        int most = In(w, () => MapView.OpenTurfs(w.World).Count());
        output.WriteLine($"tiles of open space: {still} at rest, {most} after 10 seconds of flight");

        RealHeadlessWorld.Player bob = w.Join("Bob");
        Assert.Equal("/turf/open/floor/plating", bob.Client.Replica.TurfTypeAt(90, -60, 3));
        AssertSame(w, bob, 80, -70, 100, -50);
        AssertSame(w, bob, 1, 1, Size, Size);
        In(w, () => Waiting.Detach(me.forceMove(locate(5, 5, 1))));
        w.Run(65 * Second);
        int left = In(w, () => MapView.OpenTurfs(w.World).Count());
        output.WriteLine($"a minute later: {left}");
        Assert.True(left <= still, $"{left} tiles are left of {most}, {still} belong to what is built");
        AssertNoRuntimes(w);
    }
}
