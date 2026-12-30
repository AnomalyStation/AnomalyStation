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
/// The medical department's shift on MetaStation through the real server with the lobby and the open jobs: each test late-joins a
/// player as the job and plays the job's tg work loop with the job's own gear and the station's machines, with Bob, an assistant,
/// as the patient. The walks between rooms are teleports (the walk there would only add ticks).
/// </summary>
public class MedicalShiftGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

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

    internal static ClickTarget On(atom a, AimZone zone = AimZone.None) => new(TargetKind.Entity, a.dm_id, 0, 0, 0, 16, 16, zone);

    internal static bool Clear(turf t) => t is turf_open && !Dm.truthy(t.density) && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density));

    // A free floor tile next to the thing.
    internal static turf Beside(atom thing)
    {
        foreach (float dir in new float[] { SOUTH, NORTH, EAST, WEST, SOUTHEAST, SOUTHWEST, NORTHEAST, NORTHWEST })
            if (get_step(thing, dir) is turf t && Clear(t) && Dm.truthy(Waiting.NoSleep(thing.Adjacent(t))))
                return t;
        return null;
    }

    // Two free floor tiles side by side in an area of the station: the worker's and the patient's.
    internal static (turf Mine, turf His) Room<TArea>() where TArea : area
    {
        foreach (turf t in Dm.each<turf>(get_area_turfs(typeof(TArea))).OrderBy(t => t.dm_id))
            if (Clear(t) && get_step(t, EAST) is turf next && Clear(next) && get_area(next) is TArea)
                return (t, next);
        return (null, null);
    }

    internal static void Put(mob m, atom place) => Waiting.NoSleep(m.forceMove(place as turf ?? Beside(place)));

    // The item out of a carried storage or a worn slot into the empty hand, made the active one first (a worn item comes off into the active hand,
    // as tg's click on its slot).
    internal static void Take(RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living_carbon_human me, obj_item item)
    {
        if (In(w, () => me.get_active_held_item()) != null)
        {
            p.Session.Keybinding(KeybindingCode.SwapHands);
            w.Run(3);
        }
        int free = In(w, () => (int)Dm.num(me.active_hand_index));
        Assert.Null(In(w, () => me.get_active_held_item()));
        Assert.True(p.Session.InventoryMove(item.dm_id, InventoryTarget.Hand, index: free));
        w.Run(Second / 2);
        Assert.True(item == In(w, () => me.get_active_held_item()),
            In(w, () => $"{item.name} not taken: it is in {(item.loc as atom)?.name}; hands: {string.Join(", ", Dm.each(me.held_items).Select(o => (o as atom)?.name ?? "empty"))}"));
    }

    // A round started with two late-joiners: the job under test and an assistant.
    internal static (RealHeadlessWorld w, RealHeadlessWorld.Player me, RealHeadlessWorld.Player bob, mob_living_carbon_human worker, mob_living_carbon_human patient, List<string> texts)
        Shift(ulong seed, string job)
    {
        RealHeadlessWorld w = HeadsGameplayTests.Round(seed);
        RealHeadlessWorld.Player me = w.Join("Alice");
        RealHeadlessWorld.Player bob = w.Join("Bob");
        var texts = new List<string>();
        me.Client.ServerTextReceived += t => texts.Add(t.Html ?? "");
        me.Session.DevCommand("startnow");
        w.Run(5 * Second);
        mob_living_carbon_human worker = HeadsGameplayTests.LateJoin(w, me, job);
        mob_living_carbon_human patient = HeadsGameplayTests.LateJoin(w, bob, JOB_ASSISTANT);
        Reach.SetHand(w.World, 3f); // (they work tile by tile: what lies on the next tile's floor or hangs on its far wall is just past a hand's 2 m)
        return (w, me, bob, worker, patient, texts);
    }

    internal static T Carried<T>(RealHeadlessWorld w, mob m) where T : atom
        => In(w, () => Dm.each_cast<atom>(m.get_all_contents()).OfType<T>().First());

    [MetaServerFact]
    public void A_medical_doctor_scans_a_bruised_patient_with_the_analyzer_from_his_kit_and_sutures_him()
    {
        var (w, alice, _, doctor, bob, texts) = Shift(19390, JOB_MEDICAL_DOCTOR);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            // tg's doctor: the surgery medkit in a hand (medical_doctor.dm), the analyzer and the sutures in it
            var kit = Assert.IsType<obj_item_storage_medkit_surgery>(In(w, () => Dm.each_cast<obj_item>(doctor.held_items).OfType<obj_item_storage_medkit_surgery>().FirstOrDefault()));
            Assert.IsType<obj_item_clothing_suit_toggle_labcoat>(In(w, () => doctor.wear_suit));
            var analyzer = In(w, () => Dm.each_cast<atom>(kit.contents).OfType<obj_item_healthanalyzer>().First());
            var sutures = In(w, () => Dm.each_cast<atom>(kit.contents).OfType<obj_item_stack_medical_suture>().First());

            // Bob walks into the treatment centre bruised
            Do(w, () =>
            {
                var (mine, his) = Room<area_station_medical_treatment_center>();
                Put(doctor, mine);
                Put(bob, his);
                doctor.face_atom(bob);
                Waiting.NoSleep(((obj_item_bodypart)bob.get_bodypart(BODY_ZONE_CHEST)).receive_damage(25, 0, wound_bonus: CANT_WOUND));
            });
            w.Run(Second);
            float bruised = In(w, () => Dm.num(bob.get_brute_loss()));
            Assert.True(bruised >= 24, $"Bob is bruised ({bruised})");

            // the scan: tg's readout with Bob's name in the doctor's chat
            Take(w, alice, doctor, analyzer);
            Assert.True(alice.Session.Click(On(bob, AimZone.Chest), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            string name = In(w, () => Dm.str(bob.name));
            Assert.Contains(texts, t => t.Contains("Analyzing results for", StringComparison.Ordinal) && t.Contains(name, StringComparison.Ordinal));
            output.WriteLine($"scanned {name} at {bruised} brute");

            // the analyzer back in the kit, the sutures out, his chest sewn
            Assert.True(alice.Session.InventoryMove(analyzer.dm_id, InventoryTarget.Storage, kit.dm_id));
            w.Run(Second / 2);
            Assert.Same(kit, In(w, () => analyzer.loc));
            Take(w, alice, doctor, sutures);
            Assert.True(alice.Session.Click(On(bob, AimZone.Chest), ClickButton.Left, ClickModifiers.None));
            w.Run(4 * Second);
            float sewn = In(w, () => Dm.num(bob.get_brute_loss()));
            output.WriteLine($"brute {bruised} -> {sewn}");
            Assert.True(sewn <= bruised - 10, "the suture heals its 10 brute");
            Assert.Contains(texts, t => t.Contains("You apply", StringComparison.Ordinal) || t.Contains("You finish", StringComparison.Ordinal));
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    [MetaServerFact]
    public void A_paramedic_finds_a_collapsed_crewman_on_his_crew_monitor_wheels_him_on_his_roller_bed_and_puts_him_in_stasis()
    {
        var (w, alice, _, medic, bob, _) = Shift(19391, JOB_PARAMEDIC);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            // tg's paramedic (paramedic.dm): the crew monitor in the belt, the roller bed in the backpack
            var monitor = Carried<obj_item_sensor_device>(w, medic);
            var roller = Carried<obj_item_emergency_bed>(w, medic);
            Assert.IsType<obj_item_storage_belt_medical_paramedic>(In(w, () => medic.belt));

            // Bob collapses in the central hallway with his sensors on coordinates
            string name = In(w, () =>
            {
                var (_, his) = Room<area_station_hallway_primary_central>();
                Put(bob, his);
                ((obj_item_clothing_under)bob.w_uniform).set_sensor_mode(SENSOR_COORDS);
                Waiting.NoSleep(bob.adjust_oxy_loss(110));
                return Dm.str(((obj_item_card_id)bob.wear_id.GetID()).registered_name);
            });
            w.Run(2 * Second);
            Assert.True(In(w, () => Dm.num(bob.stat)) >= SOFT_CRIT, "Bob is down");

            // the crew monitor from the belt, used in hand: tg's CrewConsole lists Bob in the hallway
            Take(w, alice, medic, monitor);
            alice.Session.Keybinding(KeybindingCode.ActivateInhand);
            w.Run(3 * Second);
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
            TguiWindow console = HeadsGameplayTests.Window(windows, alice.Session.Replica, "CrewConsole");
            Assert.NotNull(console);
            List<string> rows = console.Content.Walk().Select(n => n.Text).Where(t => t != null).ToList();
            output.WriteLine("crew monitor: " + string.Join(" | ", rows.Take(30)));
            Assert.Contains(rows, t => t.Contains(name, StringComparison.Ordinal));
            alice.Session.UiClose(console.Index);
            w.Run(3);

            // there: the roller bed from the backpack, unfolded in hand, Bob dragged onto it
            Assert.True(alice.Session.InventoryMove(monitor.dm_id, InventoryTarget.Slot, 0, (int)ITEM_SLOT_BELT));
            w.Run(Second / 2);
            Do(w, () => Put(medic, Beside(bob)));
            w.Run(Second / 2);
            Take(w, alice, medic, roller);
            alice.Session.Keybinding(KeybindingCode.ActivateInhand);
            w.Run(Second / 2);
            var bed = In(w, () => Dm.each_cast<atom>(((turf)medic.loc).contents).OfType<obj_structure_bed_medical_emergency>().Single());
            Assert.True(alice.Session.Drop(new DragRelease(On(bob), On(bed), ClickButton.Left, ClickModifiers.None, 4)));
            w.Run(3 * Second);
            Assert.Same(bed, In(w, () => bob.buckled));
            Assert.Equal("emerg_up", In(w, () => Dm.str(bed.icon_state)));

            // the trip to medbay's stasis room; there he is unbuckled with a hand and dragged onto the stasis bed
            obj_machinery_stasis stasis = In(w, () => Dm.each<obj_machinery_stasis>().Where(s => get_area(s) is area_station_medical && Beside(s) != null).OrderBy(s => s.dm_id).First());
            Do(w, () =>
            {
                turf near = Beside(stasis);
                Waiting.NoSleep(bed.unbuckle_mob(bob));
                Waiting.NoSleep(bed.forceMove(near));
                Put(bob, near);
                Waiting.NoSleep(bed.buckle_mob(bob, force: 1));
                Put(medic, Dm.each<turf>(orange(1, near)).First(t => Clear(t) && Dm.truthy(Waiting.NoSleep(stasis.Adjacent(t)))));
            });
            w.Run(Second / 2);
            Assert.True(alice.Session.Click(On(bed), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            Assert.Null(In(w, () => bob.buckled));
            Assert.True(alice.Session.Drop(new DragRelease(On(bob), On(stasis), ClickButton.Left, ClickModifiers.None, 4)));
            w.Run(3 * Second);
            Assert.Same(stasis, In(w, () => bob.buckled));
            Assert.True(In(w, () => HAS_TRAIT(bob, TRAIT_STASIS)), "the stasis bed holds him as he is");
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    [MetaServerFact]
    public void A_chemist_mixes_helbital_at_the_dispenser_presses_a_pill_at_the_chem_master_and_feeds_it_to_a_bruised_patient()
    {
        var (w, alice, _, chemist, bob, texts) = Shift(19392, JOB_CHEMIST);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            ReplicaWorld replica = alice.Session.Replica;
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
            // tg's chemist (chemist.dm): the science goggles, the dropper and a buffer bottle in the pockets
            Assert.IsType<obj_item_clothing_glasses_science>(In(w, () => chemist.glasses));
            Assert.IsType<obj_item_reagent_containers_dropper>(In(w, () => chemist.r_store));

            T Lab<T>() where T : atom => In(w, () => Dm.each<T>().Where(m => m.GetType() == typeof(T) && get_area(m) is area_station_medical_chemistry && Beside(m) != null).OrderBy(m => m.dm_id).First());
            var dispenser = Lab<obj_machinery_chem_dispenser>();
            var master = Lab<obj_machinery_chem_master>();
            var beaker = In(w, () =>
            {
                Put(chemist, Beside(dispenser));
                var b = Dm.@new<obj_item_reagent_containers_cup_beaker_large>(chemist.loc);
                Waiting.NoSleep(chemist.put_in_active_hand(b));
                return b;
            });
            w.Run(Second / 2);

            // the dispenser: sugar, fluorine and carbon, ten units each, make helbital in the beaker at room temperature
            Assert.True(alice.Session.Click(On(dispenser), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            Assert.Same(dispenser, In(w, () => beaker.loc));
            TguiWindow window = HeadsGameplayTests.Window(windows, replica, "ChemDispenser");
            Assert.NotNull(window);
            window.Content.Walk().First(n => n.Key == "amount:10").OnClick();
            w.Run(Second / 2);
            foreach (string reagent in new[] { "Sugar", "Fluorine", "Carbon" })
            {
                window = HeadsGameplayTests.Window(windows, replica, "ChemDispenser");
                window.Content.Walk().First(n => n.Key == $"dispense:{reagent}:").OnClick();
                w.Run(Second / 2);
            }
            // the reaction runs over a few seconds (fermichem); the chemist waits for it to settle
            for (int i = 0; i < 30 && In(w, () => Dm.truthy(((datum_reagents)beaker.reagents).is_reacting)); i++)
                w.Run(Second);
            var mix = (datum_reagents)beaker.reagents;
            float made = In(w, () => Dm.num(mix.get_reagent_amount(typeof(datum_reagent_medicine_c2_helbital))));
            output.WriteLine(In(w, () => $"helbital {made} of {mix.total_volume} at {mix.chem_temp} K, pH {mix.ph}"));
            Assert.True(made >= 20, "the three make helbital");
            window = HeadsGameplayTests.Window(windows, replica, "ChemDispenser");
            window.Content.Walk().First(n => n.Key == "eject").OnClick();
            w.Run(Second / 2);
            Assert.Same(chemist, In(w, () => beaker.loc));
            alice.Session.UiClose(window.Index);

            // the ChemMaster: the beaker in, all of it to the buffer, one pill named by tg's prompt
            Do(w, () => Put(chemist, Beside(master)));
            w.Run(Second / 2);
            Assert.True(alice.Session.Click(On(master), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            Assert.Same(master, In(w, () => beaker.loc));
            window = HeadsGameplayTests.Window(windows, replica, "ChemMaster");
            Assert.NotNull(window);
            foreach (UiNode all in window.Content.Walk().Where(n => n.Key == "all").ToList())
                all.OnClick();
            w.Run(Second / 2);
            window = HeadsGameplayTests.Window(windows, replica, "ChemMaster");
            window.Content.Walk().First(n => n.Key != null && n.Key.StartsWith("container:", StringComparison.Ordinal) && n.DmIconState != null && n.DmIconState.StartsWith("pill", StringComparison.Ordinal)).OnClick();
            w.Run(Second / 2);
            window = HeadsGameplayTests.Window(windows, replica, "ChemMaster");
            window.Content.Walk().First(n => n.Key == "print").OnClick();
            w.Run(Second);
            TguiWindow prompt = HeadsGameplayTests.Window(windows, replica, "TextInputModal");
            Assert.NotNull(prompt);
            prompt.Context.Act("submit", ("entry", "helbital pill"));
            w.Run(4 * Second);
            var pill = In(w, () => Dm.each<obj_item_reagent_containers_applicator_pill>().Single(p => Dm.str(p.name) == "helbital pill"));
            Assert.True(replica.TryGet(pill.dm_id, out _), "the client sees the printed pill");
            alice.Session.UiClose(HeadsGameplayTests.Window(windows, replica, "ChemMaster").Index);

            // the pill picked up and fed to Bob, bruised beside the machine; it heals him
            Do(w, () =>
            {
                Waiting.NoSleep(chemist.drop_all_held_items());
                Put(bob, Dm.each<turf>(orange(1, chemist)).First(t => Clear(t) && t != chemist.loc));
                Waiting.NoSleep(((obj_item_bodypart)bob.get_bodypart(BODY_ZONE_CHEST)).receive_damage(30, 0, wound_bonus: CANT_WOUND));
                if (!Dm.truthy(Waiting.NoSleep(chemist.Adjacent(pill))))
                    Waiting.NoSleep(pill.forceMove(chemist.loc));
            });
            w.Run(Second / 2);
            Assert.True(alice.Session.Click(On(pill), ClickButton.Left, ClickModifiers.None));
            w.Run(Second / 2);
            Assert.Same(pill, In(w, () => chemist.get_active_held_item()));
            float bruised = In(w, () => Dm.num(bob.get_brute_loss()));
            Assert.True(alice.Session.Click(On(bob, AimZone.Mouth), ClickButton.Left, ClickModifiers.None));
            w.Run(5 * Second);
            Assert.True(In(w, () => QDELETED(pill) || pill.loc == bob), "Bob swallowed the pill (it dissolves inside him)");
            w.Run(10 * Second);
            float healed = In(w, () => Dm.num(bob.get_brute_loss()));
            output.WriteLine($"brute {bruised} -> {healed}");
            Assert.True(healed < bruised, "helbital heals his bruises");
            Assert.Contains(texts, t => t.Contains("forces", StringComparison.Ordinal) && t.Contains("to swallow the helbital pill", StringComparison.Ordinal));
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    // A free tile next to both things: where a worker stands to drag one onto the other.
    internal static turf Between(atom a, atom b)
        => Dm.each<turf>(orange(1, a)).FirstOrDefault(t => Clear(t) && Dm.truthy(Waiting.NoSleep(a.Adjacent(t))) && Dm.truthy(Waiting.NoSleep(b.Adjacent(t))));

    [MetaServerFact]
    public void A_chief_medical_officer_takes_the_hypospray_from_his_locker_finds_a_hurt_crewman_with_his_pinpointer_and_injects_him()
    {
        var (w, alice, _, cmo, bob, texts) = Shift(19393, JOB_CHIEF_MEDICAL_OFFICER);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            ReplicaWorld replica = alice.Session.Replica;
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
            // tg's CMO (chief_medical_officer.dm): his surgery medkit in a hand, the crew pinpointer in a pocket
            var medkit = Assert.IsType<obj_item_storage_medkit_surgery_cmo>(In(w, () => Dm.each_cast<obj_item>(cmo.held_items).OfType<obj_item_storage_medkit_surgery_cmo>().FirstOrDefault()));
            var pinpointer = Assert.IsType<obj_item_pinpointer_crew>(In(w, () => cmo.r_store));

            // his office: the medkit set down, then his locker unlocked by his ID with an empty hand and opened
            var locker = In(w, () => Dm.each<obj_structure_closet_secure_closet_chief_medical>().Where(l => get_area(l) is area_station_command_heads_quarters_cmo).OrderBy(l => l.dm_id).First());
            Do(w, () => Put(cmo, Beside(locker)));
            w.Run(Second / 2);
            if (In(w, () => cmo.get_active_held_item()) != medkit)
                alice.Session.Keybinding(KeybindingCode.SwapHands);
            w.Run(3);
            alice.Session.Keybinding(KeybindingCode.DropItem);
            w.Run(Second / 2);
            Assert.Null(In(w, () => cmo.get_active_held_item()));
            Assert.True(In(w, () => Dm.truthy(locker.locked)));
            Assert.True(alice.Session.Click(On(locker), ClickButton.Left, ClickModifiers.None));
            w.Run(Second / 2);
            Assert.False(In(w, () => Dm.truthy(locker.locked)), "his ID unlocks his locker");
            Assert.True(alice.Session.Click(On(locker), ClickButton.Left, ClickModifiers.None));
            w.Run(Second / 2);
            Assert.True(In(w, () => Dm.truthy(locker.opened)));
            var hypospray = In(w, () => Dm.each_cast<atom>(((turf)locker.loc).contents).OfType<obj_item_reagent_containers_hypospray_cmo>().Single());
            Assert.True(alice.Session.Click(On(hypospray), ClickButton.Left, ClickModifiers.None));
            w.Run(Second / 2);
            Assert.Same(hypospray, In(w, () => cmo.get_active_held_item()));

            // Bob is hurt in the central hallway with his sensors on coordinates
            string name = In(w, () =>
            {
                var (_, his) = Room<area_station_hallway_primary_central>();
                Put(bob, his);
                ((obj_item_clothing_under)bob.w_uniform).set_sensor_mode(SENSOR_COORDS);
                Waiting.NoSleep(((obj_item_bodypart)bob.get_bodypart(BODY_ZONE_CHEST)).receive_damage(30, 0, wound_bonus: CANT_WOUND));
                return Dm.str(((obj_item_card_id)bob.wear_id.GetID()).registered_name);
            });

            // the pinpointer in the other hand, switched on: tg's list of the tracked crew, Bob picked; it points at him
            Take(w, alice, cmo, pinpointer);
            alice.Session.Keybinding(KeybindingCode.ActivateInhand);
            w.Run(Second);
            TguiWindow list = HeadsGameplayTests.Window(windows, replica, "ListInputWindow");
            Assert.NotNull(list);
            list.Context.Act("submit", ("entry", name));
            w.Run(Second);
            Assert.True(In(w, () => Dm.truthy(pinpointer.active)), "the pinpointer is on");
            Assert.Same(bob, In(w, () => pinpointer.target));
            Assert.Contains(texts, t => t.Contains("You activate your pinpointer", StringComparison.Ordinal));
            float pointed = In(w, () => Dm.num(pinpointer.dir));
            float toBob = In(w, () => Dm.num(get_dir(get_turf(cmo), get_turf(bob))));
            output.WriteLine($"pinpointer dir {pointed}, Bob lies {toBob}");
            Assert.Equal(toBob, pointed);

            // the walk there; the hypospray's omnizine into Bob heals him
            Do(w, () => Put(cmo, Beside(bob)));
            w.Run(Second / 2);
            alice.Session.Keybinding(KeybindingCode.SwapHands);
            w.Run(3);
            Assert.Same(hypospray, In(w, () => cmo.get_active_held_item()));
            float hurt = In(w, () => Dm.num(bob.get_brute_loss()));
            Assert.True(alice.Session.Click(On(bob, AimZone.Chest), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            Assert.True(In(w, () => Dm.num(((datum_reagents)hypospray.reagents).total_volume)) < 30, "the hypospray injected");
            w.Run(10 * Second);
            float healed = In(w, () => Dm.num(bob.get_brute_loss()));
            output.WriteLine($"brute {hurt} -> {healed}");
            Assert.True(healed < hurt, "omnizine heals his bruises");
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    [MetaServerFact]
    public void A_coroner_lays_a_dead_crewman_on_the_morgue_table_opens_his_chest_with_the_autopsy_tray_and_prints_the_autopsy_report()
    {
        var (w, alice, _, coroner, bob, texts) = Shift(19394, JOB_CORONER);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            // tg's coroner (coroner.dm): the autopsy scanner in the backpack
            var scanner = Carried<obj_item_autopsy_scanner>(w, coroner);
            Assert.True(In(w, () => HAS_MIND_TRAIT(coroner, TRAIT_MORBID)), "the coroner is morbid");

            // the morgue's operating table and its autopsy tray; Bob dead beside the table
            var table = In(w, () => Dm.each<obj_structure_table_optable>().Where(t => get_area(t) is area_station_medical_morgue).OrderBy(t => t.dm_id).First());
            var tray = In(w, () => Dm.each<obj_item_surgery_tray>().Where(t => get_area(t) is area_station_medical_morgue).OrderBy(t => t.dm_id).First());
            Do(w, () =>
            {
                Put(bob, Beside(table));
                Waiting.NoSleep(bob.death());
                Put(coroner, Between(table, bob));
                // the tray wheeled up to the table with him
                Waiting.NoSleep(tray.forceMove(Dm.each<turf>(orange(1, coroner)).First(t => Clear(t) && t != bob.loc)));
            });
            w.Run(Second);
            Assert.Equal(DEAD, In(w, () => Dm.num(bob.stat)));

            // the body dragged onto the table
            Assert.True(alice.Session.Drop(new DragRelease(On(bob), On(table), ClickButton.Left, ClickModifiers.None, 4)));
            w.Run(3 * Second);
            Assert.Same(table, In(w, () => bob.buckled));

            // his jumpsuit covers the chest: stripped off through tg's strip menu (the body dragged onto the coroner) and set down
            Assert.True(alice.Session.Drop(new DragRelease(On(bob), On(coroner), ClickButton.Left, ClickModifiers.None, 4)));
            w.Run(Second / 2);
            TguiWindow strip = HeadsGameplayTests.Window(HeadsGameplayTests.WindowsOf(alice), alice.Session.Replica, "StripMenu");
            Assert.NotNull(strip);
            strip.Content.Walk().First(n => n.Key == "slot:jumpsuit").OnClick();
            for (int i = 0; i < 10 && In(w, () => bob.w_uniform) != null; i++)
                w.Run(Second);
            Assert.Null(In(w, () => bob.w_uniform));
            alice.Session.UiClose(strip.Index);
            if (In(w, () => coroner.get_active_held_item()) is obj_item_clothing_under)
                alice.Session.Keybinding(KeybindingCode.DropItem);
            w.Run(Second / 2);

            // the tray opened; a tool from it, used on the chest until the step is done, then back into the tray
            Assert.True(alice.Session.Click(On(tray), ClickButton.Left, ClickModifiers.Alt));
            w.Run(Second / 2);
            obj_item_bodypart chest = In(w, () => (obj_item_bodypart)bob.get_bodypart(BODY_ZONE_CHEST));
            bool Has(float state) => In(w, () => LIMB_HAS_SURGERY_STATE(chest, state));
            // a tool that fits more than one operation asks with tg's radial: the slice named pick
            void Cut(string pick)
            {
                Assert.True(alice.Session.Click(On(bob, AimZone.Chest), ClickButton.Left, ClickModifiers.None));
                w.Run(Second / 2);
                if (alice.Session.Replica.TopRadial is RadialMenuMessage choice)
                {
                    output.WriteLine("radial: " + string.Join(", ", choice.Elements.Select(e => e.Name)));
                    int at = choice.Elements.FindIndex(e => (e.Name ?? "").Contains(pick, StringComparison.OrdinalIgnoreCase));
                    Assert.True(at >= 0, "no " + pick + " slice");
                    Assert.True(alice.Session.RadialPick(choice.MenuId, at + 1));
                }
            }
            void Operate<T>(float state, string pick) where T : obj_item
            {
                var tool = In(w, () => Dm.each_cast<atom>(tray.contents).OfType<T>().First());
                Take(w, alice, coroner, tool);
                Cut(pick);
                for (int i = 0; i < 10 && !Has(state); i++)
                    w.Run(Second);
                Assert.True(Has(state), $"{tool.GetType().Name} on the chest: " + string.Join(" | ", texts.TakeLast(4)));
                Assert.True(alice.Session.InventoryMove(tool.dm_id, InventoryTarget.Storage, tray.dm_id));
                w.Run(Second / 2);
            }
            Operate<obj_item_scalpel>(SURGERY_SKIN_CUT, "skin incision");
            Operate<obj_item_retractor>(SURGERY_SKIN_OPEN, "retract skin");

            // the autopsy: the scanner from the backpack on the open chest, ten seconds, and tg's report printed
            Take(w, alice, coroner, scanner);
            Cut("autopsy");
            for (int i = 0; i < 15 && !In(w, () => HAS_TRAIT_FROM(bob, TRAIT_DISSECTED, AUTOPSY_TRAIT)); i++)
                w.Run(Second);
            Assert.True(In(w, () => HAS_TRAIT_FROM(bob, TRAIT_DISSECTED, AUTOPSY_TRAIT)), "the autopsy is done: " + string.Join(" | ", texts.TakeLast(4)));
            Assert.Contains(texts, t => t.Contains("You begin performing an autopsy", StringComparison.Ordinal));
            string body = In(w, () => Dm.str(bob.name));
            var report = In(w, () => Dm.each<obj_item_paper>().FirstOrDefault(p => Dm.str(p.name).StartsWith("autopsy report of " + body, StringComparison.Ordinal)));
            Assert.NotNull(report);
            output.WriteLine(In(w, () => Dm.str(report.name)));
            Assert.True(In(w, () => Dm.truthy(coroner.is_holding(report))), "the report is printed into his free hand");
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }
}
