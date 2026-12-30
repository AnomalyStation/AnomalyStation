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
/// The security department's shift on MetaStation through the real server with the lobby and the open jobs: each test
/// late-joins a player as the job and plays the job's tg work loop by clicks and its tgui windows, with an assistant as the
/// suspect. The players are put beside the machines by a teleport (the walk there would only add ticks).
/// </summary>
public class SecurityShiftGameplayTests(ITestOutputHelper output)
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

    internal static ClickTarget On(atom a) => new(TargetKind.Entity, a.dm_id, 0, 0, 0, 16, 16);

    internal static ClickTarget Worn(obj_item item) => new(TargetKind.Screen, item.dm_id, 0, 0, 0, 16, 16);

    internal static bool Clear(turf t) => t is turf_open && !Dm.truthy(t.density) && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density));

    // A free floor tile next to the thing (or under it, for a wall mount over the floor).
    internal static turf Beside(atom thing)
    {
        if (thing.loc is turf own && Clear(own))
            return own;
        foreach (float dir in new float[] { SOUTH, NORTH, EAST, WEST, SOUTHEAST, SOUTHWEST, NORTHEAST, NORTHWEST })
            if (get_step(thing, dir) is turf t && Clear(t))
                return t;
        return null;
    }

    internal static void Put(mob m, atom place) => Waiting.NoSleep(m.forceMove(place as turf ?? Beside(place)));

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

    // A round started with two late-joiners: the job under test and an assistant.
    internal static (RealHeadlessWorld w, RealHeadlessWorld.Player me, RealHeadlessWorld.Player bob, mob_living_carbon_human worker, mob_living_carbon_human suspect, List<string> texts)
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
        mob_living_carbon_human suspect = HeadsGameplayTests.LateJoin(w, bob, JOB_ASSISTANT);
        Reach.SetHand(w.World, 3f); // (they work tile by tile: what lies on the next tile's floor or hangs on its far wall is just past a hand's 2 m)
        return (w, me, bob, worker, suspect, texts);
    }

    [MetaServerFact]
    public void A_security_officer_flashes_and_cuffs_a_suspect_and_the_cells_brig_timer_holds_him_until_it_runs_out()
    {
        var (w, alice, bob, officer, suspect, texts) = Shift(19370, JOB_SECURITY_OFFICER);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            // tg's officer: a department or the halls (security_officer.dm:154-157), the flash and the cuffs in the pockets
            Assert.Contains(texts, t => t.Contains("assigned to", StringComparison.Ordinal) || t.Contains("Patrol the halls", StringComparison.Ordinal));
            var flash = Assert.IsType<obj_item_assembly_flash_handheld>(In(w, () => officer.r_store));
            var cuffs = Assert.IsType<obj_item_restraints_handcuffs>(In(w, () => officer.l_store));
            Assert.IsType<obj_item_gun_energy_disabler>(In(w, () => officer.s_store));

            // Cell 1's timer, its door, its locker and its flasher
            obj_machinery_status_display_door_timer timer = In(w, () => Dm.each<obj_machinery_status_display_door_timer>(Dm.world).Single(t => Dm.eq(t.id, "Cell 1")));
            var door = In(w, () => Dm.each_cast<datum_weakref>(timer.doors).Select(r => r.resolve()).OfType<obj_machinery_door>().First());
            var locker = In(w, () => Dm.each_cast<datum_weakref>(timer.closets).Select(r => r.resolve()).OfType<obj_structure_closet_secure_closet_brig>().FirstOrDefault());
            Assert.True(In(w, () => Dm.each_cast<datum_weakref>(timer.flashers).Any()), "Cell 1 has its flasher");

            // the arrest in the hall outside the cell: the flash from the pocket, then the cuffs
            Do(w, () =>
            {
                turf hall = Beside(timer);
                Put(officer, hall);
                Put(suspect, Dm.each<turf>(orange(1, hall)).First(t => Clear(t) && t != door.loc));
                officer.face_atom(suspect);
                suspect.face_atom(officer);
            });
            w.Run(Second / 2);
            Assert.True(alice.Session.Click(Worn(flash), ClickButton.Left, ClickModifiers.None));
            w.Run(3);
            Assert.Same(flash, In(w, () => officer.get_active_held_item()));
            Assert.True(alice.Session.Click(On(suspect), ClickButton.Left, ClickModifiers.None));
            w.Run(6);
            Assert.True(In(w, () => Dm.truthy(suspect.IsKnockdown())), "the head-on flash knocks him down");
            w.Run(Second); // the flash's melee click cooldown
            alice.Session.Keybinding(KeybindingCode.SwapHands);
            w.Run(3);
            Assert.True(alice.Session.Click(Worn(cuffs), ClickButton.Left, ClickModifiers.None));
            w.Run(3);
            Assert.Same(cuffs, In(w, () => officer.get_active_held_item()));
            Assert.True(alice.Session.Click(On(suspect), ClickButton.Left, ClickModifiers.None));
            w.Run(5 * Second);
            Assert.Same(cuffs, In(w, () => suspect.handcuffed));
            output.WriteLine("arrested");

            // he is pulled into the cell (the pull by a ctrl-click; the walk is a teleport) and the windoor shuts behind him
            Assert.True(alice.Session.Click(On(suspect), ClickButton.Left, ClickModifiers.Ctrl));
            w.Run(3);
            Assert.Same(suspect, In(w, () => officer.pulling));
            Do(w, () =>
            {
                Waiting.NoSleep(officer.stop_pulling());
                Put(suspect, door.loc);
            });
            w.Run(Second);
            Assert.True(In(w, () => Dm.truthy(door.density)), "the cell's windoor is shut");

            // the brig timer: ten seconds, start; the locker locks, the flasher flashes the cell
            Do(w, () => Put(officer, Beside(timer)));
            w.Run(Second / 2);
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
            TguiWindow ui = Open(w, alice, windows, timer, "BrigTimer");
            ui = Act(w, alice, windows, ui, "time", ("adjust", 100));
            Assert.Equal(10f, In(w, () => timer.time_left(seconds: TRUE)));
            ui = Act(w, alice, windows, ui, "start");
            Assert.True(In(w, () => Dm.truthy(timer.timing)));
            Assert.True(ui.Context.Data.Truthy("timing"));
            if (locker != null)
                Assert.True(In(w, () => Dm.truthy(locker.locked)), "the cell's locker locks");
            Assert.True(In(w, () => Dm.truthy(door.density)), "the door holds while the timer runs");
            Act(w, alice, windows, ui, "flash");
            Assert.True(In(w, () => Dm.each_cast<datum_weakref>(timer.flashers).Select(r => r.resolve()).OfType<obj_machinery_flasher>().All(f => f.flash_cooldown > 0)), "the cell's flasher went off");

            // the time runs out: the door opens, the locker unlocks, the timer's announcement goes out on the security channel
            w.Run(12 * Second);
            Assert.False(In(w, () => Dm.truthy(timer.timing)));
            Assert.False(In(w, () => Dm.truthy(door.density)), "the door opens when the time is up");
            if (locker != null)
                Assert.False(In(w, () => Dm.truthy(locker.locked)), "and the locker unlocks");
            output.WriteLine("texts: " + string.Join(" | ", texts.TakeLast(6)));
            Assert.Contains(texts, t => t.Contains("Timer for Cell 1 has expired", StringComparison.Ordinal));
            output.WriteLine(w.Err.ToString());
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    [MetaServerFact]
    public void A_warden_files_the_crime_on_the_records_console_and_sends_the_prisoner_to_the_labour_camp()
    {
        var (w, alice, bob, warden, prisoner, texts) = Shift(19371, JOB_WARDEN);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            string name = In(w, () => Dm.str(prisoner.real_name));
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);

            // the brig's records console: log in, a crime on the assistant's record makes him wanted (security.dm:207-232)
            obj_machinery_computer_records_security records = In(w, () => Dm.each<obj_machinery_computer_records_security>(Dm.world)
                .First(c => get_area(c) is area_station_security && Beside(c) != null));
            Do(w, () => Put(warden, records));
            w.Run(Second / 2);
            TguiWindow ui = Open(w, alice, windows, records, "SecurityRecords");
            ui = Act(w, alice, windows, ui, "login");
            Assert.True(ui.Context.Data.Truthy("authenticated"));
            UiValue record = ui.Context.Data.Arr("records").First(r => r.Str("name") == name);
            Assert.Equal(WANTED_NONE, record.Str("wanted_status"));
            ui = Act(w, alice, windows, ui, "add_crime", ("crew_ref", record.Str("crew_ref")), ("name", "Grand theft"), ("details", "The captain's spare"), ("fine", 0));
            record = ui.Context.Data.Arr("records").First(r => r.Str("name") == name);
            Assert.Equal(WANTED_ARREST, record.Str("wanted_status"));
            Assert.Contains(record.Arr("crimes"), c => c.Str("name") == "Grand theft");
            // the warden's security HUD sunglasses show the wanted mark over him
            Assert.IsType<obj_item_clothing_glasses_hud_security_sunglasses>(In(w, () => warden.glasses));
            Assert.Equal("hudwanted", In(w, () => Dm.str((prisoner.hud_list[WANTED_HUD] as image).icon_state)));
            output.WriteLine("wanted");

            // the labour camp: the teleporter's console beside its teleporter, a prisoner ID from the brig's box
            var console = In(w, () => Dm.each<obj_machinery_computer_prisoner_gulag_teleporter_computer>(Dm.world).Single());
            var teleporter = In(w, () => console.teleporter);
            Assert.NotNull(teleporter);
            Assert.NotNull(In(w, () => console.beacon));
            obj_item_card_id_advanced_prisoner id = In(w, () =>
            {
                var box = Dm.each<obj_item_storage_box_prisoner>(Dm.world).OrderBy(b => get_dist(b, console)).First();
                var card = Dm.each<obj_item_card_id_advanced_prisoner>(box.contents).First();
                Put(warden, console);
                Waiting.NoSleep(warden.drop_all_held_items());
                Assert.True(Dm.truthy(Waiting.NoSleep(warden.put_in_active_hand(card))));
                return card;
            });
            w.Run(Second / 2);
            // the ID goes in by a click with it (_prisoner.dm's item_interaction), the window opens to the empty hand
            Assert.True(alice.Session.Click(On(console), ClickButton.Left, ClickModifiers.None));
            w.Run(Second / 2);
            Assert.Same(id, In(w, () => console.contained_id));
            ui = Open(w, alice, windows, console, "GulagTeleporterConsole");
            ui = Act(w, alice, windows, ui, "toggle_open");
            Assert.True(In(w, () => Dm.truthy(teleporter.state_open)));
            Do(w, () => Put(prisoner, teleporter.loc));
            ui = Act(w, alice, windows, ui, "toggle_open");
            Assert.Same(prisoner, In(w, () => teleporter.occupant));
            ui = Act(w, alice, windows, ui, "set_goal", ("value", 150));
            Assert.Equal(150f, In(w, () => id.goal));
            Assert.Equal(name, ui.Context.Data.Field("prisoner").Str("name"));
            Assert.Equal(WANTED_ARREST, ui.Context.Data.Field("prisoner").Str("crimstat"));
            Assert.True(ui.Context.Data.Truthy("can_teleport"));
            ui = Act(w, alice, windows, ui, "teleport");
            w.Run(Second);

            // he stands at the camp's beacon on Lavaland in the prisoner's jumpsuit with the ID, his things in the reclaimer
            Assert.Same(In(w, () => get_turf(console.beacon)), In(w, () => get_turf(prisoner)));
            Assert.True(In(w, () => Dm.truthy(is_mining_level(prisoner.z))));
            Assert.IsAssignableFrom<obj_item_clothing_under_rank_prisoner>(In(w, () => prisoner.w_uniform));
            Assert.Same(id, In(w, () => prisoner.wear_id));
            var reclaimer = In(w, () => teleporter.linked_reclaimer);
            Assert.NotNull(reclaimer);
            Assert.NotEmpty(In(w, () => Dm.each_cast<obj_item>(reclaimer.stored_items[prisoner] as DmList).ToList()));
            Do(w, () => Put(warden, records));
            ui = Act(w, alice, windows, Open(w, alice, windows, records, "SecurityRecords"), "login");
            Assert.Equal(WANTED_PRISONER, ui.Context.Data.Arr("records").First(r => r.Str("name") == name).Str("wanted_status"));
            output.WriteLine(w.Err.ToString());
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }
    private static obj_machinery_computer_records_security RecordsConsole(RealHeadlessWorld w) => In(w, () => Dm.each<obj_machinery_computer_records_security>(Dm.world)
        .First(c => get_area(c) is area_station_security && Beside(c) != null));

    [MetaServerFact]
    public void A_head_of_security_fines_a_crewman_who_pays_it_at_the_warrant_console_and_prints_his_wanted_poster()
    {
        var (w, alice, bob, hos, crewman, texts) = Shift(19374, JOB_HEAD_OF_SECURITY);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            string name = In(w, () => Dm.str(crewman.real_name));
            datum_record_crew target = In(w, () => Dm.each<datum_record_crew>(GLOB.manifest.general).First(r => Dm.eq(r.name, name)));
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
            TguiWindows bobWindows = HeadsGameplayTests.WindowsOf(bob);

            // a fine is a citation, not a crime: no arrest (security.dm:236-242)
            var records = RecordsConsole(w);
            Do(w, () => Put(hos, records));
            w.Run(Second / 2);
            TguiWindow ui = Act(w, alice, windows, Open(w, alice, windows, records, "SecurityRecords"), "login");
            string crewRef = ui.Context.Data.Arr("records").First(r => r.Str("name") == name).Str("crew_ref");
            ui = Act(w, alice, windows, ui, "add_crime", ("crew_ref", crewRef), ("name", "Littering"), ("details", "Cigarette butts in the hall"), ("fine", 50));
            var citation = In(w, () => Dm.each<datum_crime_citation>(target.citations).Single());
            Assert.Equal(50f, In(w, () => Dm.num(citation.fine)));
            Assert.Equal(WANTED_NONE, ui.Context.Data.Arr("records").First(r => r.Str("name") == name).Str("wanted_status"));

            // the crewman pays it from his ID's account at the warrant console; the money goes to security's budget
            var warrants = In(w, () => Dm.each<obj_machinery_computer_warrant>(Dm.world).First(c => Beside(c) != null));
            Do(w, () => Put(crewman, warrants));
            w.Run(Second / 2);
            datum_bank_account account = In(w, () => (crewman.get_idcard(TRUE) as obj_item_card_id).registered_account);
            datum_bank_account security = In(w, () => SSeconomy.get_dep_account(ACCOUNT_SEC) as datum_bank_account);
            float wallet = In(w, () => account.account_balance), budget = In(w, () => security.account_balance);
            output.WriteLine($"wallet {wallet}, budget {budget}");
            TguiWindow pay = Open(w, bob, bobWindows, warrants, "WarrantConsole");
            UiValue entry = pay.Context.Data.Arr("records").First(r => r.Str("crew_name") == name);
            UiValue fine = Assert.Single(entry.Arr("citations"));
            Assert.Equal("Littering", fine.Str("fine_name"));
            Act(w, bob, bobWindows, pay, "pay", ("crew_ref", entry.Str("crew_ref")), ("fine_ref", fine.Str("fine_ref")), ("amount", 50));
            Assert.Equal(wallet - 50, In(w, () => account.account_balance));
            Assert.Equal(budget + 50, In(w, () => security.account_balance));
            Assert.Equal(0f, In(w, () => Dm.num(citation.fine)));
            Assert.Equal(50f, In(w, () => Dm.num(citation.paid)));
            Assert.False(In(w, () => Dm.truthy(citation.valid)), "a fully paid citation is closed");

            // then a crime, and the head of security prints his wanted poster at the records console
            ui = Act(w, alice, windows, ui, "add_crime", ("crew_ref", crewRef), ("name", "Resisting arrest"), ("details", "Ran from the fine"), ("fine", 0));
            Assert.Equal(WANTED_ARREST, ui.Context.Data.Arr("records").First(r => r.Str("name") == name).Str("wanted_status"));
            Act(w, alice, windows, ui, "print_record", ("crew_ref", crewRef), ("type", "wanted"));
            w.Run(3 * Second);
            // printed out at the console after two seconds (security.dm:329-335, :387)
            var poster = In(w, () => Dm.each<obj_item_poster_wanted>(Dm.world).SingleOrDefault());
            Assert.NotNull(poster);
            Assert.True(In(w, () => get_dist(poster, records) <= 1), "the poster comes out at the console"); // on this map it lands on the tile in front of the console
            output.WriteLine("poster: " + In(w, () => Dm.str(poster.name)));
            output.WriteLine(w.Err.ToString());
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    [MetaServerFact]
    public void A_detective_scans_a_tool_the_suspect_handled_matches_his_fingerprints_to_his_record_and_bags_it()
    {
        var (w, alice, bob, detective, suspect, texts) = Shift(19375, JOB_DETECTIVE);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            string name = In(w, () => Dm.str(suspect.real_name));
            string print = In(w, () => Dm.str(Dm.each<datum_record_crew>(GLOB.manifest.general).First(r => Dm.eq(r.name, name)).fingerprint));
            // tg's detective outfit: the scanner and a box of evidence bags in the backpack
            var scanner = In(w, () => Dm.each<obj_item_detective_scanner>(detective.back.contents).Single());
            var bag = In(w, () => Dm.each<obj_item_evidencebag>(Dm.each<obj_item_storage_box_evidence>(detective.back.contents).Single().contents).First());

            // the suspect picks up a crowbar in the hall and drops it again
            var records = RecordsConsole(w);
            obj_item_crowbar crowbar = In(w, () =>
            {
                turf hall = Beside(records);
                Put(suspect, hall);
                Waiting.NoSleep(suspect.drop_all_held_items());
                return Dm.@new<obj_item_crowbar>(Dm.each<turf>(orange(1, hall)).First(Clear));
            });
            w.Run(Second / 2);
            Assert.True(bob.Session.Click(On(crowbar), ClickButton.Left, ClickModifiers.None));
            w.Run(3);
            Assert.Same(crowbar, In(w, () => suspect.get_active_held_item()));
            bob.Session.Keybinding(KeybindingCode.DropItem);
            w.Run(3);
            Assert.IsAssignableFrom<turf>(In(w, () => crowbar.loc));

            // the detective scans it with the scanner from his backpack (scanner.dm:94-189: three seconds of analysis)
            Do(w, () =>
            {
                Put(detective, crowbar);
                Waiting.NoSleep(detective.drop_all_held_items());
                Assert.True(Dm.truthy(Waiting.NoSleep(detective.put_in_active_hand(scanner))));
            });
            w.Run(Second / 2);
            Assert.True(alice.Session.Click(On(crowbar), ClickButton.Left, ClickModifiers.None));
            w.Run(4 * Second);
            Assert.Contains(texts, t => t.Contains("You scan", StringComparison.Ordinal));
            Assert.Equal(1, In(w, () => (int)Dm.length(scanner.log_data)));

            // the scanner's window lists the suspect's fingerprint, the one on his security record
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
            alice.Session.Keybinding(KeybindingCode.ActivateInhand);
            w.Run(Second / 2);
            TguiWindow ui = HeadsGameplayTests.Window(windows, alice.Session.Replica, "ForensicScanner");
            Assert.NotNull(ui);
            Assert.Contains(print, ui.Context.Data.ToJson(), StringComparison.Ordinal);

            // the crowbar goes into an evidence bag from the box
            alice.Session.Keybinding(KeybindingCode.SwapHands);
            w.Run(3);
            Do(w, () => Assert.True(Dm.truthy(Waiting.NoSleep(detective.put_in_active_hand(bag)))));
            Assert.True(alice.Session.Click(On(crowbar), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            Assert.Same(bag, In(w, () => crowbar.loc));
            output.WriteLine("bag: " + In(w, () => Dm.str(bag.desc)));
            output.WriteLine(w.Err.ToString());
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }
}
