using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The engineering department's shift on MetaStation through the real server with the lobby and the open jobs: each test
/// late-joins a player as the job and plays the job's tg work loop with the job's own outfit, access and tools, by clicks and
/// the machines' tgui windows. The players are put beside the machines by a teleport (the walk there would only add ticks).
/// </summary>
public class EngineeringShiftGameplayTests(ITestOutputHelper output)
{
    internal const int Second = 20;

    internal static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    internal static void Do(RealHeadlessWorld w, Action f)
    {
        using (w.World.Enter())
            f();
    }

    internal static void RunUntil(RealHeadlessWorld w, Func<bool> done, int seconds, string what)
    {
        for (int t = 0; t < seconds * Second && !In(w, done); t++)
            w.Run(1);
        Assert.True(In(w, done), what);
    }

    internal static ClickTarget On(atom a) => new(TargetKind.Entity, a.dm_id, 0, 0, 0, 16, 16);

    internal static bool Clear(turf t) => t is turf_open && !Dm.truthy(t.density) && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density));

    // A free floor tile from which the thing can be reached.
    internal static turf Beside(atom thing)
    {
        foreach (float dir in new float[] { SOUTH, NORTH, EAST, WEST, SOUTHEAST, SOUTHWEST, NORTHEAST, NORTHWEST })
            if (get_step(thing, dir) is turf t && Clear(t) && Dm.truthy(Waiting.NoSleep(thing.Adjacent(t))))
                return t;
        return null;
    }

    internal static void Put(mob m, atom place) => Waiting.NoSleep(m.forceMove(place as turf ?? Beside(place)));

    internal static T Carried<T>(RealHeadlessWorld w, mob m) where T : atom
        => In(w, () => Dm.each_cast<atom>(m.get_all_contents()).OfType<T>().First());

    // The item out of a carried storage or a worn slot into the empty hand, which is then the active one.
    internal static void Take(RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living_carbon_human me, obj_item item)
    {
        int active = In(w, () => (int)Dm.num(me.active_hand_index));
        int free = In(w, () => me.get_item_for_held_index(active) == null ? active : active == 1 ? 2 : 1);
        Assert.True(p.Session.InventoryMove(item.dm_id, InventoryTarget.Hand, index: free));
        w.Run(Second / 2);
        if (free != active)
        {
            p.Session.Keybinding(KeybindingCode.SwapHands);
            w.Run(3);
        }
        Assert.Same(item, In(w, () => me.get_active_held_item()));
    }

    // The held item back into a worn slot (tg's slot id).
    internal static void Wear(RealHeadlessWorld w, RealHeadlessWorld.Player p, obj_item item, int slot)
    {
        Assert.True(p.Session.InventoryMove(item.dm_id, InventoryTarget.Slot, index: slot));
        w.Run(Second / 2);
    }

    // A click on the machine with the empty hand opens its window.
    internal static TguiWindow Open(RealHeadlessWorld w, RealHeadlessWorld.Player p, TguiWindows windows, atom machine, string @interface)
    {
        Assert.True(p.Session.Click(On(machine), ClickButton.Left, ClickModifiers.None));
        w.Run(Second / 2);
        TguiWindow window = HeadsGameplayTests.Window(windows, p.Session.Replica, @interface);
        Assert.NotNull(window);
        return window;
    }

    internal static TguiWindow Act(RealHeadlessWorld w, RealHeadlessWorld.Player p, TguiWindows windows, TguiWindow window, string action, params (string, object)[] args)
    {
        window.Context.Act(action, args);
        w.Run(Second / 2);
        return HeadsGameplayTests.Window(windows, p.Session.Replica, window.Interface);
    }

    // A round started with the job under test late-joined as Alice and, when asked, a second late-joiner, Bob.
    internal static (RealHeadlessWorld w, RealHeadlessWorld.Player me, mob_living_carbon_human worker, List<string> texts, RealHeadlessWorld.Player bob, mob_living_carbon_human other)
        Shift(ulong seed, string job, string bobsJob = null)
    {
        RealHeadlessWorld w = HeadsGameplayTests.Round(seed);
        RealHeadlessWorld.Player me = w.Join("Alice");
        RealHeadlessWorld.Player bob = bobsJob != null ? w.Join("Bob") : null;
        var texts = new List<string>();
        me.Client.ServerTextReceived += t => texts.Add(t.Html ?? "");
        me.Session.DevCommand("startnow");
        w.Run(5 * Second);
        mob_living_carbon_human worker = HeadsGameplayTests.LateJoin(w, me, job);
        mob_living_carbon_human other = bobsJob != null ? HeadsGameplayTests.LateJoin(w, bob, bobsJob) : null;
        Reach.SetHand(w.World, 3f); // (they work tile by tile: what lies on the next tile's floor or hangs on its far wall is just past a hand's 2 m)
        return (w, me, worker, texts, bob, other);
    }

    [MetaServerFact]
    public void A_station_engineer_starts_the_supermatter_with_the_emitters_locks_one_with_his_id_and_maxes_the_smes_input()
    {
        var (w, alice, engineer, texts, _, _) = Shift(19410, JOB_STATION_ENGINEER);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            // tg's engineer (station_engineer.dm): the full tool belt, the T-ray scanner in a pocket, a loaded RCD in the backpack
            Assert.IsType<obj_item_storage_belt_utility_full_engi>(In(w, () => engineer.belt));
            Assert.IsType<obj_item_t_scanner>(In(w, () => engineer.r_store));
            Assert.NotNull(Carried<obj_item_construction_rcd_loaded>(w, engineer));
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);

            // the engine: the crystal at rest, the welded emitters around it on the engine's network
            obj_machinery_power_supermatter_crystal sm = In(w, () => GLOB.main_supermatter_engine as obj_machinery_power_supermatter_crystal);
            Assert.NotNull(sm);
            Assert.Equal(0f, In(w, () => sm.internal_energy));
            List<obj_machinery_power_emitter> emitters = In(w, () => Dm.each<obj_machinery_power_emitter>(Dm.world)
                .Where(e => Dm.truthy(e.welded) && e.powernet != null && e.z == sm.z && Math.Abs(e.x - sm.x) <= 8 && Math.Abs(e.y - sm.y) <= 8).OrderBy(e => e.dm_id).ToList());
            Assert.NotEmpty(emitters);
            foreach (var emitter in emitters)
            {
                Do(w, () => Put(engineer, emitter));
                w.Run(Second / 2);
                Assert.True(alice.Session.Click(On(emitter), ClickButton.Left, ClickModifiers.None));
                w.Run(3);
                Assert.True(In(w, () => Dm.truthy(emitter.active)), "his hand turns the emitter on");
            }

            // the last one's controls locked with his ID (emitter.dm:340-357: the engineer's access, only while it is on)
            var id = Assert.IsAssignableFrom<obj_item_card_id>(In(w, () => engineer.wear_id));
            Take(w, alice, engineer, id);
            Assert.True(alice.Session.Click(On(emitters[^1]), ClickButton.Left, ClickModifiers.None));
            w.Run(3);
            Assert.True(In(w, () => Dm.truthy(emitters[^1].locked)), "his ID locks the emitter's controls");
            Assert.Contains(texts, t => t.Contains("You lock the controls", StringComparison.Ordinal));
            Wear(w, alice, id, ITEM_SLOT_ID);
            Assert.Same(id, In(w, () => engineer.wear_id));

            // the beams energise the crystal
            RunUntil(w, () => sm.internal_energy > 0, 30, "the emitters' beams energise the crystal");
            output.WriteLine($"the crystal at {In(w, () => sm.internal_energy)} MeV from {emitters.Count} emitters");

            // the Engineering SMES: its window, the input switched on at its maximum (smes.dm:456-492)
            obj_machinery_power_smes smes = In(w, () => Dm.each_cast<obj_machinery_power_smes_engineering>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_power_smes_engineering)))
                .Where(u => Dm.truthy(is_station_level(u.z)) && Beside(u) != null).OrderBy(u => u.dm_id).First());
            Do(w, () => Put(engineer, smes));
            w.Run(Second / 2);
            TguiWindow ui = Open(w, alice, windows, smes, "Smes");
            if (!In(w, () => Dm.truthy(smes.input_attempt)))
                ui = Act(w, alice, windows, ui, "tryinput");
            ui = Act(w, alice, windows, ui, "input", ("target", "max"));
            ui = Act(w, alice, windows, ui, "output", ("target", "max"));
            Assert.True(In(w, () => Dm.truthy(smes.input_attempt)));
            Assert.Equal(In(w, () => smes.input_level_max), In(w, () => smes.input_level));
            Assert.Equal(In(w, () => smes.output_level_max), In(w, () => smes.output_level));
            Assert.Equal(In(w, () => smes.input_level_max), ui.Context.Data.Num("inputLevel"));
            output.WriteLine(w.Err.ToString());
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    [MetaServerFact]
    public void An_atmospheric_technician_unlocks_the_distro_air_alarm_with_his_id_maxes_the_distro_pump_and_reads_it_with_his_analyzer()
    {
        var (w, alice, tech, texts, _, _) = Shift(19411, JOB_ATMOSPHERIC_TECHNICIAN);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            // tg's atmos tech (atmospheric_technician.dm): the overalls, the atmos belt, the analyzer in a pocket
            var analyzer = Assert.IsType<obj_item_analyzer>(In(w, () => tech.r_store));
            Assert.IsType<obj_item_storage_belt_utility_atmostech>(In(w, () => tech.belt));
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);

            // atmospherics' Air to Distro pump, with the room's air alarm on its tile (MetaStation.dmm)
            var pump = In(w, () => Dm.each<obj_machinery_atmospherics_components_binary_pump>(Dm.world)
                .Single(p => Dm.eq(p.name, "Air to Distro") && Dm.truthy(is_station_level(p.z))));
            var alarm = In(w, () => Dm.locate<obj_machinery_airalarm>(pump.loc));
            Assert.NotNull(alarm);
            Assert.True(In(w, () => Dm.truthy(alarm.locked)));
            Do(w, () => Put(tech, pump));
            w.Run(Second / 2);

            // his ID unlocks the alarm, which opens (air_alarm_interact.dm:70-83); the room set to refill (air_alarm_modes.dm:92)
            var id = Assert.IsAssignableFrom<obj_item_card_id>(In(w, () => tech.wear_id));
            Take(w, alice, tech, id);
            Assert.True(alice.Session.Click(On(alarm), ClickButton.Left, ClickModifiers.None));
            w.Run(Second / 2);
            Assert.False(In(w, () => Dm.truthy(alarm.locked)), "his atmospherics access unlocks the alarm");
            TguiWindow ui = HeadsGameplayTests.Window(windows, alice.Session.Replica, "AirAlarm");
            Assert.NotNull(ui);
            ui = Act(w, alice, windows, ui, "mode", ("mode", "/datum/air_alarm_mode/refill"));
            Assert.IsType<datum_air_alarm_mode_refill>(In(w, () => alarm.selected_mode));
            alice.Session.UiClose(ui.Index);
            Wear(w, alice, id, ITEM_SLOT_ID);

            // the distro pump's window: the output pressure to its maximum (pump.dm:91-101), the distro's pressure rises
            float distro0 = In(w, () => Dm.num(((datum_gas_mixture)pump.airs[2]).return_pressure()));
            ui = Open(w, alice, windows, pump, "AtmosPump");
            ui = Act(w, alice, windows, ui, "pressure", ("pressure", "max"));
            Assert.Equal((float)MAX_OUTPUT_PRESSURE, In(w, () => pump.target_pressure));
            Assert.Equal(MAX_OUTPUT_PRESSURE, ui.Context.Data.Num("pressure"));
            alice.Session.UiClose(ui.Index);
            w.Run(10 * Second);
            float distro1 = In(w, () => Dm.num(((datum_gas_mixture)pump.airs[2]).return_pressure()));
            output.WriteLine($"the distro at {distro0} kPa, then {distro1} kPa");
            Assert.True(distro1 > distro0, "the maxed pump raises the distro's pressure");

            // the analyzer from his pocket on the pump: tg's readout (gas_analyzer.dm:213-223)
            Take(w, alice, tech, analyzer);
            Assert.True(alice.Session.Click(On(pump), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            Assert.Contains(texts, t => t.Contains("Results of analysis", StringComparison.Ordinal) && t.Contains("Air to Distro", StringComparison.Ordinal));
            output.WriteLine(w.Err.ToString());
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    // An airless plating tile outside the hull with bare space east of it and nothing dense on it.
    private static turf Hull(atom near)
    {
        foreach (turf_open_floor_plating_airless t in Dm.each<turf_open_floor_plating_airless>(Dm.world).OrderBy(t => t.dm_id))
            if (Dm.eq(t.z, near.z) && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density))
                && get_step(t, EAST) is turf_open_space space && !Dm.each_cast<atom>(space.contents).Any())
                return t;
        return null;
    }

    [MetaServerFact]
    public void A_chief_engineer_switches_a_rooms_lights_from_the_apc_control_console_and_patches_the_hull_with_his_rcd()
    {
        var (w, alice, ce, texts, _, _) = Shift(19412, JOB_CHIEF_ENGINEER);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            // tg's CE (chief_engineer.dm): the chief's belt, the white hardhat, his RCD in the backpack
            Assert.IsType<obj_item_storage_belt_utility_chief_full>(In(w, () => ce.belt));
            var rcd = Carried<obj_item_construction_rcd_ce>(w, ce);
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);

            // his office's APC control console: logged in with his ID (apc_control.dm:154-176)
            var console = In(w, () => Dm.each<obj_machinery_computer_apc_control>(Dm.world).Single(c => get_area(c) is area_station_command_heads_quarters_ce));
            Do(w, () => Put(ce, console));
            w.Run(Second / 2);
            TguiWindow ui = Open(w, alice, windows, console, "ApcControl");
            Assert.False(ui.Context.Data.Truthy("authenticated"));
            ui = Act(w, alice, windows, ui, "log-in");
            Assert.True(ui.Context.Data.Truthy("authenticated"), "the CE's access logs him in");
            // the area's name less tg's \improper mark, which the window's text drops
            string office = new(In(w, () => Dm.str(((area)get_area(console)).name)).Where(c => c < '\uE000' || c > '\uF8FF').ToArray());
            UiValue entry = ui.Context.Data.Arr("apcs").First(a => a.Str("name") == office);
            var apc = In(w, () => ((area)get_area(console)).apc as obj_machinery_power_apc);
            Assert.NotNull(apc);

            // his office's lights off from the console (:200-235), then back to auto
            ui = Act(w, alice, windows, ui, "toggle-minor", ("ref", entry.Str("ref")), ("type", "lighting"), ("value", 0));
            Assert.Equal(0f, In(w, () => apc.lighting));
            w.Run(Second);
            Assert.False(In(w, () => Dm.truthy(((area)get_area(console)).power_light)), "the office's lights lose their power");
            // tg's act returns no update: the window shows it at the next autoupdate
            ui = HeadsGameplayTests.Window(windows, alice.Session.Replica, "ApcControl");
            Assert.Equal(0, ui.Context.Data.Arr("apcs").First(a => a.Str("name") == office).Num("lgt"));
            ui = Act(w, alice, windows, ui, "toggle-minor", ("ref", entry.Str("ref")), ("type", "lighting"), ("value", 3));
            Assert.Equal(3f, In(w, () => apc.lighting));
            w.Run(Second);
            Assert.True(In(w, () => Dm.truthy(((area)get_area(console)).power_light)), "and get it back");
            alice.Session.UiClose(ui.Index);

            // the hull: his RCD lays plating on the space beside it, then a wall on the plating
            turf hull = In(w, () => Hull(ce));
            Assert.NotNull(hull);
            turf space = In(w, () => get_step(hull, EAST));
            Do(w, () => Put(ce, hull));
            Take(w, alice, ce, rcd);
            Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Turf, 0, (int)In(w, () => space.x), (int)In(w, () => space.y), (int)In(w, () => space.z)), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            turf built = In(w, () => get_step(hull, EAST));
            Assert.IsType<turf_open_floor_plating>(built);
            Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Turf, 0, (int)In(w, () => built.x), (int)In(w, () => built.y), (int)In(w, () => built.z)), ClickButton.Left, ClickModifiers.None));
            w.Run(4 * Second);
            Assert.IsType<turf_closed_wall>(In(w, () => get_step(hull, EAST)));
            output.WriteLine(w.Err.ToString());
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }
}
