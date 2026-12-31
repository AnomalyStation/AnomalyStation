using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Client.Shared.World;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Building in open space (docs/ai/specs/endless-space.md 3.4), only by looking, clicking and the tools' windows, as in the game: a look into emptiness meets nothing, so the client
/// picks the empty tile within the hand's reach, outlines it, and the click builds there.
/// </summary>
public class SpaceBuildingGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    // a kilometre west of the station and some 220 m under it
    private const int X = -490, Y = 100, Z = 90;

    private static RealHeadlessWorld World()
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5, TimeoutSteps = 4000, MinLatencySteps = 1, MaxLatencySteps = 1 },
            new ServerConfig { Seed = 7, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f, DevCommands = true }, strict: false);
        using (w.World.Enter())
        {
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1f, "room", Dm.list(Dm.kv(ZTRAIT_STATION, Dm.TRUE))));
            SSmapping.z_level_to_stack = Dm.list(Dm.list(1f));
            Dm.@new<area_space_nearstation>();
            Dm.world.turf = typeof(turf_open_space_basic);
            OpenSpace.Add("Station", new TileGrid(2, 401, 201, 202, -600, -600, 600, 600));
            SSatoms.InitializeAtoms(block(1, 1, 201, Dm.world.maxx, Dm.world.maxy, 202));
        }
        return w;
    }

    /// <summary>A player who builds. What they look at is what the game's pick finds on the client's own map (the things on it left out: a click on a tile goes past them).</summary>
    private sealed class Builder : IPickWorld
    {
        private readonly RealHeadlessWorld _w;
        private readonly Action<int> _run;
        private readonly WorldPicker _picker;
        private readonly TguiWindows _windows;
        private double _yaw, _pitch;

        public RealHeadlessWorld.Player P { get; }
        public mob_living_carbon_human Me { get; }
        public ReplicaWorld Map => P.Client.Replica;

        public Builder(RealHeadlessWorld w, string name, Action<int> run)
        {
            (_w, _run, P) = (w, run, w.Join(name));
            Me = (mob_living_carbon_human)w.MobOf(P);
            _picker = new WorldPicker(this) { PickEmptyCeilings = true, EmptyCeilingsYield = true }; // (as with any thing in hand that makes ceilings)
            _windows = new TguiWindows { SendAct = (window, action, parameters) => P.Session.UiAct(window, action, parameters), SendClose = window => P.Session.UiClose(window) };
            using (w.World.Enter())
            {
                foreach (string trait in new string[] { TRAIT_GODMODE, TRAIT_NOBREATH, TRAIT_RESISTCOLD, TRAIT_RESISTLOWPRESSURE, TRAIT_ADVANCEDTOOLUSER })
                    ADD_TRAIT(Me, trait, "test");
                DevCommands.Fly(Me);
            }
        }

        public void GoTo(int x, int y, int z)
        {
            using (_w.World.Enter())
                Waiting.NoSleep(Me.forceMove(locate(x, y, z)));
            _run(Second / 2);
        }

        public T Hold<T>(object[] arguments = null) where T : obj_item
        {
            T item;
            using (_w.World.Enter())
            {
                foreach (obj_item old in Dm.each(Me.held_items.Copy()).OfType<obj_item>().ToList())
                    qdel(old);
                item = Dm.@new<T>([Me.loc, .. arguments ?? []]);
                Assert.True(Dm.truthy(Waiting.NoSleep(Me.put_in_active_hand(item))));
            }
            _run(4);
            return item;
        }

        /// <summary>Looks that way (degrees clockwise from north, and up): the empty tile that is outlined for whoever holds a thing to build with, or else what is looked at.</summary>
        public PickHit Look(double yaw, double pitch)
        {
            (_yaw, _pitch) = (yaw, pitch);
            PickRay ray = Ray();
            PickHit empty = P.Client.BuildPreview.OnEmpty ? _picker.EmptyTile(ray, Me.dm_id, Map.Own.HandReach) : default;
            PickHit seen = empty.IsHit ? empty : _picker.Pick(ray, Me.dm_id);
            P.Session.Hover(ClickTarget.Of(seen), _w.Now + 1000);
            _run(4);
            return seen;
        }

        private PickRay Ray()
        {
            (float x, float y, int z) = P.Session.Prediction.RenderPosition();
            const double rad = Math.PI / 180;
            double flat = Math.Cos(_pitch * rad);
            return new PickRay((x - 0.5) * 2, (y - 0.5) * 2, WorldScale.DefaultEyeHeight, z, flat * Math.Sin(_yaw * rad), flat * Math.Cos(_yaw * rad), Math.Sin(_pitch * rad), WorldPicker.Range);
        }

        /// <summary>Looks that way and clicks, then waits until something is so.</summary>
        public PickHit Click(double yaw, double pitch, Func<bool> until, string what)
        {
            PickHit at = Look(yaw, pitch);
            Assert.True(at.IsHit, $"nothing to click for {what}");
            Assert.True(P.Session.Click(ClickTarget.Of(at), ClickButton.Left, ClickModifiers.None, PlaySession.AimOf(Ray())));
            Wait(until, $"{what} (a click at {at.Kind} {at.X}, {at.Y}, {at.Z})");
            return at;
        }

        public void ClickThing(atom thing, Func<bool> until, string what)
        {
            Assert.True(P.Session.Click(new ClickTarget(TargetKind.Entity, thing.dm_id, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
            Wait(until, what);
        }

        public void Wait(Func<bool> until, string what)
        {
            for (int i = 0; i < 15 * Second; i++)
            {
                using (_w.World.Enter())
                    if (until())
                        return;
                _run(1);
            }
            Assert.Fail($"{what} did not come about{_w.Err}");
        }

        public void Use() => P.Session.Keybinding(KeybindingCode.ActivateInhand);

        public UiWindowState Window(string name) => Assert.Single(Map.UiWindows.Tgui(), v => v.Interface == name);

        /// <summary>Presses a part of a tool's window.</summary>
        public void Press(string window, string key)
        {
            _run(Second / 2);
            UiWindowState shown = Window(window);
            _windows.Sync(Map.UiWindows, 1280, 720, 1);
            _windows.Get(shown.Window).Content.Walk().First(n => n.Key == key).OnClick();
            _run(Second / 2);
        }

        public void Answer(string window, string entry)
        {
            _run(Second / 2);
            Assert.True(P.Session.UiAct(Window(window).Window, "submit", UiValue.ObjectOf(("entry", UiValue.Of(entry)))));
            _run(Second / 2);
        }

        // ---- the client's map as the pick sees it

        private TurfKind KindAt(int x, int y, int z) => TurfStyle.Classify(Map.TurfTypeAt(x, y, z));
        public (int West, int South, int East, int North) Bounds(int z) => Map.Cells.BoundsOf(z);
        public int Levels => Map.Cells.Levels;
        public double WallHeight => WorldScale.WallHeight;
        public double LevelHeight => TileSpace.LevelHeight;
        public bool IsWallCell(int x, int y, int z) => KindAt(x, y, z) == TurfKind.Closed;
        public bool HasCeiling(int x, int y, int z) => Map.CeilingAt(x, y, z).Exists || !IsEmpty(x, y, z + 1);
        public bool IsEmpty(int x, int y, int z) => KindAt(x, y, z) == TurfKind.Void;
        public bool LevelAbove(int x, int y, int z) => Map.IsLinkedBelow(z + 1);
        public bool OpenBelow(int x, int y, int z) => IsEmpty(x, y, z) && Map.IsLinkedBelow(z);
        public void CollectMoving(in PickRay ray, List<PickShape> into) { }
        public void CollectStatic(int x, int y, int z, List<PickShape> into) { }
    }

    private static (int, int, int) At(PickHit hit) => (hit.X, hit.Y, hit.Z);

    [Fact]
    public void A_room_built_a_kilometre_out_has_a_door_power_and_air_that_stays()
    {
        using RealHeadlessWorld w = World();
        Action eachTick = null;
        void Run(int ticks) => w.Run(ticks, _ => eachTick?.Invoke());
        var b = new Builder(w, "Builder", Run);
        var near = new Builder(w, "Near", Run);
        b.GoTo(X - 1, Y, Z);
        near.GoTo(X + 5, Y + 5, Z);
        Run(Second);
        int stored = b.Map.Cells.Blocks.Count;

        // somebody flies round the place all the while, up and down past it and against its walls
        var trace = new PredictionTrace(near.P);
        var random = new Random(3);
        double away = 0; // how far from the place they stay, tiles
        eachTick = () =>
        {
            if (w.World.Tick % 15 == 0)
            {
                (float x, float y, int z) = near.P.Session.Prediction.RenderPosition();
                double turn = Math.Sqrt((x - X) * (x - X) + (y - Y) * (y - Y)) < away ? Math.PI : 0;
                near.P.Yaw = Math.IEEERemainder(Math.Atan2(x - X, Y - y) + turn + (random.NextDouble() - 0.5) * 2.4, 2 * Math.PI);
                near.P.Pitch = Math.Clamp((Z - z) * 0.4 + random.NextDouble() - 0.5, -1.3, 1.3);
                near.P.Keys = random.Next(8) switch { 0 => MoveKeys.Up, 1 => MoveKeys.Down, 2 => MoveKeys.Left, _ => MoveKeys.Forward };
                trace.Leg = $"tick {w.World.Tick}, {near.P.Keys}, yaw {near.P.Yaw:0.00}, pitch {near.P.Pitch:0.00}";
            }
            trace.Note();
        };
        turf Turf(int x, int y) => locate(x, y, Z);

        // ---- the first floor: rods make a lattice in the emptiness ahead, a tile makes plating of it
        b.Hold<obj_item_stack_rods>([50]);
        Assert.Equal((X, Y, Z), At(b.Look(90, 0)));
        BuildPreviewMessage shown = b.P.Client.BuildPreview;
        Assert.Equal((X, Y, Z, "icons/obj/smooth_structures/lattice.dmi"), (shown.X, shown.Y, shown.Z, shown.Icon));
        b.Click(90, 0, () => Dm.locate<obj_structure_lattice>(Turf(X, Y)) != null, "a lattice");
        b.Hold<obj_item_stack_tile_iron>([50]);
        Assert.Equal((X, Y, Z), At(b.Look(90, 0)));
        Assert.Equal((X, Y, "icons/turf/floors.dmi"), (b.P.Client.BuildPreview.X, b.P.Client.BuildPreview.Y, b.P.Client.BuildPreview.Icon));
        b.Click(90, 0, () => Turf(X, Y) is turf_open_floor_plating, "plating on the lattice");
        Assert.Equal((X, Y + 1, Z), At(b.Look(45, 0))); // beside a floor a tile needs no lattice
        Run(2);
        Assert.False(b.P.Client.BuildPreview.IsSet && !b.P.Client.BuildPreview.OnEmpty);

        // ---- the rest with an RCD, from the one tile: plating all round, walls on it, a door to the east
        b.GoTo(X, Y, Z);
        obj_item_construction_rcd rcd = b.Hold<obj_item_construction_rcd_loaded>();
        using (w.World.Enter())
            rcd.matter = rcd.max_matter = 1000f;
        (double Yaw, int X, int Y)[] ways = [(0, 0, 1), (45, 1, 1), (90, 1, 0), (135, 1, -1), (180, 0, -1), (225, -1, -1), (270, -1, 0), (315, -1, 1)];
        foreach ((double yaw, int dx, int dy) in ways)
            Assert.Equal((X + dx, Y + dy, Z), At(b.Click(yaw, 0, () => Turf(X + dx, Y + dy) is turf_open_floor_plating, "plating")));
        foreach ((double yaw, int dx, int dy) in ways.Where(d => d.Yaw != 90).OrderBy(d => d.Yaw % 90 == 0)) // the corners first: no hand goes round between two walls
            Assert.Equal((X + dx, Y + dy, Z), At(b.Click(yaw, -40, () => Turf(X + dx, Y + dy) is turf_closed_wall, "a wall")));
        b.Use();
        b.Press("RapidConstructionDevice", "root-Airlocks");
        b.Press("RapidConstructionDevice", "tab-Solid Airlocks");
        b.Press("RapidConstructionDevice", "design-Airlock");
        obj_machinery_door_airlock door = null;
        b.Click(90, -40, () => (door = Dm.locate<obj_machinery_door_airlock>(Turf(X + 1, Y))) != null, "an airlock");

        // ---- a ceiling over the one tile inside: a lattice between the walls, a tile on it
        b.Hold<obj_item_stack_rods>([50]);
        PickHit over = b.Click(0, 89, () => CeilingSystem.Of(w.World).At(X, Y, Z).Lattice != CeilingLattice.None, "a ceiling's lattice");
        Assert.Equal((TargetKind.Ceiling, X, Y, Z), (over.Kind, over.X, over.Y, over.Z));
        b.Hold<obj_item_stack_tile_iron>([50]);
        b.Click(0, 89, () => CeilingSystem.Of(w.World).At(X, Y, Z).Sealed, "a ceiling");

        // ---- a room of its own with the blueprints, and an APC on its wall: frame, board, wires, cell, cover, breaker
        b.Hold<obj_item_blueprints>();
        b.Use();
        b.Press("Blueprints", "create");
        b.Answer("ListInputWindow", "New Area");
        b.Answer("TextInputModal", "Far Hut");
        area hut = null;
        b.Wait(() => (hut = (area)get_area(b.Me)) is { } a && Equals(a.name, "Far Hut"), "an area");
        b.Hold<obj_item_wallframe_apc>();
        b.Click(0, 0, () => hut.apc != null, "an APC's frame");
        obj_machinery_power_apc apc = hut.apc;
        b.Hold<obj_item_electronics_apc>();
        b.ClickThing(apc, () => Dm.truthy(apc.has_electronics), "the APC's board");
        b.Hold<obj_item_screwdriver>();
        b.ClickThing(apc, () => !Dm.truthy(Dm.bitand(apc.machine_stat, MAINT)), "the board screwed on");
        b.Hold<obj_item_stack_cable_coil>([30]);
        b.ClickThing(apc, () => apc.terminal != null, "the APC's terminal");
        b.Hold<obj_item_stock_parts_power_store_cell_high>();
        b.ClickThing(apc, () => apc.cell != null, "the APC's cell");
        b.Hold<obj_item_crowbar>();
        b.ClickThing(apc, () => !Dm.truthy(apc.opened), "the APC's cover");
        using (w.World.Enter())
            foreach (obj_item held in Dm.each(b.Me.held_items.Copy()).OfType<obj_item>().ToList())
                qdel(held);
        Run(Second);
        b.ClickThing(apc, () => b.Map.UiWindows.Tgui().Any(v => v.Interface == "Apc"),
            $"the APC's window (opened {apc.opened}, stat {apc.machine_stat}, board {apc.has_electronics}, {b.Me.x}, {b.Me.y}, {b.Me.z} and {apc.x}, {apc.y}, {apc.z})");
        Assert.True(b.P.Session.UiAct(b.Window("Apc").Window, "breaker", UiValue.ObjectOf()));
        b.Wait(() => Dm.truthy(hut.power_equip) && Dm.truthy(door.hasPower()), "power for the door");

        // ---- air: it stays while the door is shut (whoever flies against it opens it, so nobody does for a while), and goes when it opens
        away = 6;
        b.Wait(() => door.density is float and > 0 && Dm.num(near.Me.x) is var nx && Dm.num(near.Me.y) is var ny && Math.Max(Math.Abs(nx - X), Math.Abs(ny - Y)) >= 4, "a shut door with nobody at it");
        float Pressure() => Dm.num(Waiting.NoSleep(Turf(X, Y).return_air()) is datum_gas_mixture air ? air.return_pressure() : 0);
        float before = 0, after = 0;
        using (w.World.Enter())
            ((turf_open)Turf(X, Y)).atmos_spawn_air("o2=22;n2=82;TEMP=1232"); // (a vacuum has the heat capacity of space: what is let into it cools down, here to 293 K)
        Run(2 * Second);
        using (w.World.Enter())
            before = Pressure();
        Run(40 * Second);
        using (w.World.Enter())
            after = Pressure();
        output.WriteLine($"{before:0.0} kPa in the hut, {after:0.0} forty seconds later");
        Assert.InRange(before, 95, 110);
        Assert.InRange(after, before - 1, before + 1);

        (b.P.Yaw, b.P.Pitch, b.P.Keys) = (-Math.PI / 2, 0, MoveKeys.Forward); // against the door, and out
        b.Wait(() => Dm.num(b.Me.x) > X + 2, "the way out through the door");
        b.P.Keys = MoveKeys.None;
        b.Wait(() => Pressure() < 20, "the air's way out behind them");

        // ---- all of it is on both clients, in two blocks of tiles at most, and nobody who was near was corrected
        eachTick = null;
        output.WriteLine($"{b.Map.Cells.Blocks.Count - stored} blocks more on the client\n{trace}");
        foreach (ReplicaWorld map in new[] { b.Map, near.Map })
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    using (w.World.Enter())
                        Assert.Equal(DmTypes.PathOf(Turf(X + dx, Y + dy).GetType()), map.TurfTypeAt(X + dx, Y + dy, Z));
        Assert.InRange(b.Map.Cells.Blocks.Count - stored, 1, 4);
        Assert.Equal(0, trace.Faults);
        Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
    }
}
