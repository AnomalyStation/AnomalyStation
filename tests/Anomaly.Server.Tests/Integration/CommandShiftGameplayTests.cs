using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using static Anomaly.Server.Tests.Integration.SecurityShiftGameplayTests;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The command department's shift on MetaStation through the real server with the lobby and the open jobs: the captain's
/// announcement and alert level at the communications console, the head of personnel's access change at the identification
/// console, each played by clicks and the job's tgui windows; and the bridge assistant a planned station trait brings after a reboot,
/// with its coffeemaker on the bridge, signed up for in the lobby.
/// </summary>
public class CommandShiftGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static UiNode ByKey(UiNode tree, string key) => tree.Walk().First(n => n.Key == key);

    private static obj_machinery_computer_communications BridgeComms(RealHeadlessWorld w) => In(w, () => Dm.each<obj_machinery_computer_communications>(Dm.world)
        .First(c => get_area(c) is area_station_command_bridge));

    [MetaServerFact]
    public void The_captain_announces_to_the_crew_and_raises_the_alert_to_blue_with_a_swipe_of_his_ID()
    {
        var (w, alice, bob, captain, crewman, texts) = Shift(19378, JOB_CAPTAIN);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            var heard = new List<string>();
            bob.Client.ServerTextReceived += t => heard.Add(t.Html ?? "");
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);

            // the bridge's communications console: the captain's ID logs him in
            var console = BridgeComms(w);
            Do(w, () => Put(captain, get_step(console, console.dir)));
            w.Run(Second / 2);
            TguiWindow comms = Open(w, alice, windows, console, "CommunicationsConsole");
            comms = Act(w, alice, windows, comms, "toggleAuthentication");
            Assert.True(comms.Context.Data.Truthy("authenticated"));
            Assert.True(comms.Context.Data.Truthy("canMakeAnnouncement"));

            // the priority announcement (communications.dm:778): tg's text prompt, then the crew hears it
            const string message = "All hands, report to the bridge for the shift briefing.";
            Act(w, alice, windows, comms, "makePriorityAnnouncement");
            TguiWindow prompt = HeadsGameplayTests.Window(windows, alice.Session.Replica, "TextInputModal");
            Assert.NotNull(prompt);
            prompt.Context.Act("submit", ("entry", message));
            w.Run(Second);
            output.WriteLine("Bob heard: " + string.Join(" | ", heard.TakeLast(3)));
            Assert.Contains(heard, t => t.Contains(message, StringComparison.Ordinal));

            // the alert level needs the captain's ID in the hand (communications.dm:188-206): taken off his ID slot
            Assert.Equal(SEC_LEVEL_GREEN, In(w, () => (int)Dm.num(SSsecurity_level.get_current_level_as_number())));
            var id = In(w, () => (obj_item)captain.wear_id);
            Assert.True(alice.Session.Click(Worn(id), ClickButton.Left, ClickModifiers.None));
            w.Run(3);
            Assert.Same(id, In(w, () => captain.get_active_held_item()));
            comms = HeadsGameplayTests.Window(windows, alice.Session.Replica, "CommunicationsConsole");
            Act(w, alice, windows, comms, "changeSecurityLevel", ("newSecurityLevel", "blue"));
            w.Run(Second);
            Assert.Equal(SEC_LEVEL_BLUE, In(w, () => (int)Dm.num(SSsecurity_level.get_current_level_as_number())));
            output.WriteLine("Bob heard: " + string.Join(" | ", heard.TakeLast(2)));
            Assert.Contains(heard, t => t.Contains("Blue", StringComparison.OrdinalIgnoreCase));
            output.WriteLine(w.Err.ToString());
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    [MetaServerFact]
    public void The_head_of_personnel_grants_a_crewman_EVA_access_at_the_identification_console_and_the_EVA_door_opens_for_him()
    {
        var (w, alice, bob, hop, crewman, texts) = Shift(19379, JOB_HEAD_OF_PERSONNEL);
        using (w)
        {
            int bootRuntimes = w.World.RuntimeErrorCount;
            var card = In(w, () => (obj_item_card_id)crewman.wear_id);
            Assert.DoesNotContain(ACCESS_EVA, In(w, () => Dm.each<object>(card.access).ToList()));

            // a door that wants EVA access refuses the assistant
            obj_machinery_door_airlock door = In(w, () => Dm.each<obj_machinery_door_airlock>(Dm.world).First(d =>
                Dm.truthy(d.check_access_list(Dm.list(ACCESS_EVA))) && !Dm.truthy(d.check_access_list(card.access)) && Beside(d) != null));
            output.WriteLine("the door: " + In(w, () => Dm.str(door.name)) + " in " + In(w, () => get_area(door)?.GetType().Name));
            Do(w, () => Put(crewman, door));
            w.Run(Second / 2);
            Assert.True(bob.Session.Click(On(door), ClickButton.Left, ClickModifiers.None));
            w.Run(2 * Second);
            Assert.True(In(w, () => Dm.truthy(door.density)), "the door refuses him before");

            // the identification console in the HoP's office; the crewman hands over his ID by dropping it beside the HoP
            var console = In(w, () => Dm.each_cast<obj_machinery_modular_computer_preset_id>(SSmachines.get_machines_by_type(typeof(obj_machinery_modular_computer_preset_id)))
                .First(m => get_area(m) is area_station_command_heads_quarters_hop));
            Do(w, () =>
            {
                Put(hop, console);
                Put(crewman, Dm.each<turf>(orange(1, hop.loc)).First(t => Clear(t) && get_dist(t, console) > 0));
            });
            w.Run(Second / 2);
            Assert.True(bob.Session.Click(Worn(card), ClickButton.Left, ClickModifiers.None));
            w.Run(3);
            Assert.Same(card, In(w, () => crewman.get_active_held_item()));
            bob.Session.Keybinding(KeybindingCode.DropItem);
            w.Run(3);
            Assert.IsAssignableFrom<turf>(In(w, () => card.loc));

            // NtOS on the console (an empty hand), the ID writer, the HoP's own ID as the login card, the crewman's as the target
            TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
            TguiWindow ntos = Open(w, alice, windows, console, "NtosMain");
            ByKey(ntos.Content, "program:plexagonidwriter").Walk().First(n => n.Key == "run").OnClick();
            w.Run(Second);
            Assert.NotNull(HeadsGameplayTests.Window(windows, alice.Session.Replica, "NtosCard"));
            var own = In(w, () => (obj_item)hop.wear_id);
            Assert.True(alice.Session.Click(Worn(own), ClickButton.Left, ClickModifiers.None));
            w.Run(3);
            ByKey(HeadsGameplayTests.Window(windows, alice.Session.Replica, "NtosCard").Content, "card-main-id").OnClick();
            w.Run(Second);
            Assert.Same(own, In(w, () => console.cpu.stored_id));
            Assert.True(alice.Session.Click(On(card), ClickButton.Left, ClickModifiers.None));
            w.Run(3);
            Assert.Same(card, In(w, () => hop.get_active_held_item()));
            ByKey(HeadsGameplayTests.Window(windows, alice.Session.Replica, "NtosCard").Content, "card-alt-id").OnClick();
            w.Run(Second);
            Assert.Same(card, In(w, () => console.cpu.alt_stored_id));
            ByKey(HeadsGameplayTests.Window(windows, alice.Session.Replica, "NtosCard").Content, "card-login").OnClick();
            w.Run(Second);
            TguiWindow writer = HeadsGameplayTests.Window(windows, alice.Session.Replica, "NtosCard");
            Assert.False(string.IsNullOrEmpty(writer.Context.Data.Str("authed_user")));

            // EVA access onto the card, which comes back out into the HoP's hand and is dropped for the crewman
            writer = Act(w, alice, windows, writer, "PRG_access", ("access_target", ACCESS_EVA));
            Assert.Contains(ACCESS_EVA, In(w, () => Dm.each<object>(card.access).ToList()));
            ByKey(writer.Content, "card-alt-id").OnClick();
            w.Run(Second);
            Assert.Same(card, In(w, () => hop.get_active_held_item()));
            alice.Session.Keybinding(KeybindingCode.DropItem);
            w.Run(3);
            Assert.True(bob.Session.Click(On(card), ClickButton.Left, ClickModifiers.None));
            w.Run(3);
            Assert.Same(card, In(w, () => crewman.get_active_held_item()));

            // the card in his other hand, an empty hand on the door: it opens now
            bob.Session.Keybinding(KeybindingCode.SwapHands);
            w.Run(3);
            Do(w, () => Put(crewman, door));
            w.Run(Second / 2);
            Assert.True(bob.Session.Click(On(door), ClickButton.Left, ClickModifiers.None));
            w.Run(2 * Second);
            Assert.False(In(w, () => Dm.truthy(door.density)), "the door opens for him after");
            output.WriteLine(w.Err.ToString());
            Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
        }
    }

    [MetaServerFact]
    public void A_planned_bridge_assistant_trait_puts_a_coffeemaker_on_the_bridge_and_the_player_who_signs_up_starts_there_and_logs_in_at_its_console()
    {
        ServerConfig meta = MapJoinTests.MapConfig("metastation", MetaServer.Folder());
        var config = new ServerConfig
        {
            Seed = meta.Seed, Console = false, StatusEveryTicks = 100000, Map = meta.Map, MapsFolder = meta.MapsFolder, MoveSpeedScale = 1f,
            Lobby = true, StationTraits = true, DevCommands = true,
        };
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19380, TimeoutSteps = 20000 }, config, strict: false);
        TraitJobGameplayTests.RunUntil(w, () => In(w, () => SSticker.current_state) >= GAME_STATE_PREGAME, 10 * Second, "the pregame");
        RealHeadlessWorld.Player alice = w.Join("Alice");

        // the trait planned for the next round, as the station traits panel writes it (station_traits_panel.dm), then the reboot:
        // the next world's SSstation rolls only it, before the map's atoms initialize
        Do(w, () => Dm.text2file("[\"/datum/station_trait/job/bridge_assistant\"]", FUTURE_STATION_TRAITS_FILE));
        alice.Session.DevCommand("reboot now");
        TraitJobGameplayTests.RunUntil(w, () => w.Host.Restarts == 1, 60 * Second, "the world reboots");
        TraitJobGameplayTests.RunUntil(w, () => In(w, () => SSticker?.current_state) >= GAME_STATE_PREGAME, 60 * Second, "the next pregame");
        int bootRuntimes = w.World.RuntimeErrorCount;
        Assert.Equal(new[] { typeof(datum_station_trait_job_bridge_assistant) }, In(w, () => Dm.each<datum_station_trait>(SSstation.station_traits).Select(t => t.GetType()).ToArray()));

        // the trait's coffeemaker on a bridge table (job_traits.dm:106; MetaStation's only one is in the cafeteria)
        var coffee = In(w, () => Dm.each<obj_machinery_coffeemaker>(Dm.world).FirstOrDefault(c => get_area(c) is area_station_command_bridge));
        Assert.NotNull(coffee);
        Assert.True(In(w, () => Dm.each_cast<atom>((coffee.loc as turf).contents).Any(a => a is obj_structure_table)), "the coffeemaker stands on a table");

        TraitJobGameplayTests.SignUp(w, alice, "Bridge Assistant");
        alice.Session.DevCommand("startnow");
        TraitJobGameplayTests.RunUntil(w, () => In(w, () => SSticker.current_state) == GAME_STATE_PLAYING
            && HeadsGameplayTests.MobOf(w, alice) is mob_living_carbon_human, 15 * Second, "the round starts with Alice in her body");
        var assistant = Assert.IsType<mob_living_carbon_human>(HeadsGameplayTests.MobOf(w, alice));
        // tg holds the roundstart crew still for three seconds (ticker.dm:584-597)
        TraitJobGameplayTests.RunUntil(w, () => !In(w, () => HAS_TRAIT(assistant, TRAIT_NO_TRANSFORM)), 30 * Second, "the roundstart hold ends");

        // tg's bridge assistant (bridge_assistant.dm): a chair on the bridge, the command uniform, the flash and the mini e-gun, the axe trauma
        Assert.Equal(JOB_BRIDGE_ASSISTANT, In(w, () => Dm.str(assistant.mind.assigned_role.title)));
        Assert.IsType<area_station_command_bridge>(In(w, () => get_area(assistant)));
        Assert.True(In(w, () => Dm.each_cast<atom>((assistant.loc as turf).contents).Any(a => a is obj_structure_chair)), "he starts on a chair");
        Assert.IsType<obj_item_clothing_under_trek_command_next>(In(w, () => assistant.w_uniform));
        Assert.IsType<obj_item_gun_energy_e_gun_mini>(In(w, () => assistant.l_store));
        Assert.IsType<obj_item_assembly_flash_handheld>(In(w, () => assistant.r_store));
        Assert.True(In(w, () => Dm.truthy(assistant.has_trauma_type(typeof(datum_brain_trauma_special_axedoration)))));

        // his command access logs him in at the bridge's console, but the announcement stays the captain's
        var console = BridgeComms(w);
        Do(w, () => Put(assistant, get_step(console, console.dir)));
        w.Run(Second / 2);
        TguiWindows windows = HeadsGameplayTests.WindowsOf(alice);
        TguiWindow comms = Open(w, alice, windows, console, "CommunicationsConsole");
        comms = Act(w, alice, windows, comms, "toggleAuthentication");
        Assert.True(comms.Context.Data.Truthy("authenticated"));
        Assert.False(comms.Context.Data.Truthy("canMakeAnnouncement"));
        output.WriteLine(w.Err.ToString());
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }
}
