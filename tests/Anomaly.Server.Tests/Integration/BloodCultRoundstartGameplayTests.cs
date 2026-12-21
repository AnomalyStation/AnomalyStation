using System.IO;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Dynamic's roundstart Blood Cult on MetaStation through the real server: Alice turns the cultist on in the lobby's Antagonists page,
/// queues the ruleset from the Dynamic panel and starts the round; she is the cult leader with the dagger the cult gives, she draws
/// an offer rune with it through the rune list's window and invokes the rune, and Bob, a plain crewman, is not a cultist. A forge placed beside her smiths the eldritch longsword through its radial menu.
/// </summary>
public sealed class BloodCultRoundstartGameplayTests
{
    [MetaServerFact]
    public void The_host_queues_the_Blood_Cult_and_the_cultist_draws_a_rune()
    {
        var folder = Directory.CreateTempSubdirectory("anomaly-cult-");
        try
        {
            RunRound(folder.FullName);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private const int Second = 20;

    private static TguiWindow Window(TguiWindows windows, RealHeadlessWorld.Player p, string name)
    {
        windows.Sync(p.Session.Replica.UiWindows, 1280, 720, 1);
        return windows.Open.SingleOrDefault(ui => ui.Interface == name);
    }

    private static void RunRound(string folder)
    {
        var config = new ServerConfig
        {
            Lobby = true, OpenJobs = true, Map = "metastation", MapsFolder = MetaServer.Folder(), Seed = 19660,
            ConfigFile = Path.Combine(folder, "server.txt"), PlayerSavesFolder = Path.Combine(folder, "saves"),
            Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        };
        Directory.CreateDirectory(config.PlayerSavesFolder);
        // tg's cult wants thirty players; the host's dynamic.toml lowers it for a two-player round
        File.WriteAllText(Path.Combine(folder, "dynamic.toml"), "[\"Roundstart Blood Cult\"]\nmin_pop = 0\nmin_antag_cap = 1\n");
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19660, TimeoutSteps = 60000 }, config, strict: false);
        T In<T>(Func<T> get) { using (w.World.Enter()) return get(); }
        for (int i = 0; i < 200 && In(() => SSticker.current_state) < Defines.GAME_STATE_PREGAME; i++)
            w.Run(1);
        var alice = w.Join("Alice");
        var bob = w.Join("Bob");
        TguiWindows windows = new() { SendAct = (id, act, args) => alice.Session.UiAct(id, act, args), SendClose = id => alice.Session.UiClose(id) };

        Window(windows, alice, Limits.LobbyUiInterface).Context.Act("character_setup");
        w.Run(10);
        TguiWindow prefs = Window(windows, alice, "PreferencesMenu");
        prefs.Content.Walk().Single(n => n.Key == "page:Antagonists").Children[0].OnClick();
        prefs = Window(windows, alice, "PreferencesMenu");
        prefs.Content.Walk().Single(n => n.Key == "antag:cultist").Walk().Single(n => n.Key == "icon").OnClick();
        w.Run(10);
        alice.Session.UiClose(Window(windows, alice, "PreferencesMenu").Index);
        w.Run(10);
        foreach (var player in new[] { alice, bob })
        {
            var lobby = player.Session.Replica.UiWindows.Values.Single(x => x.Interface == Limits.LobbyUiInterface);
            player.Session.UiAct(lobby.Window, "ready_toggle", UiValue.ObjectOf());
        }
        w.Run(10);

        alice.Session.DevCommand("dynamic-panel");
        w.Run(10);
        var panel = Window(windows, alice, "DynamicAdmin");
        var cult = panel.Context.Data.Obj("all_rulesets").Single(pair => pair.Key == "roundstart").Value.Items.Single(rule => rule.Str("id") == "Roundstart Blood Cult");
        panel.Context.Act("add_queued_ruleset", ("ruleset_type", cult.Str("typepath")));
        w.Run(10);
        Assert.IsType<datum_dynamic_ruleset_roundstart_blood_cult>(In(() => SSdynamic.queued_rulesets[1]));
        alice.Session.UiClose(panel.Index);
        alice.Session.DevCommand("startnow");
        w.Run(10 * Second);

        var me = Assert.IsAssignableFrom<mob_living_carbon_human>(w.MobOf(alice));
        Assert.NotNull(In(() => me.mind.has_antag_datum(typeof(datum_antagonist_cult))));
        Assert.Null(In(() => w.MobOf(bob).mind.has_antag_datum(typeof(datum_antagonist_cult))));
        var dagger = In(() => Dm.each<obj_item_melee_cultblade_dagger>(me.get_all_contents()).FirstOrDefault());
        Assert.NotNull(dagger);

        // the dagger in hand, used in hand: the rune list opens and "Offer" is picked in it
        In(() => { Assert.True(Dm.truthy(Waiting.NoSleep(me.put_in_active_hand(dagger)))); return 0; });
        In(() => { Waiting.Detach(dagger.attack_self(me)); return 0; });
        w.Run(10);
        var list = Window(windows, alice, "ListInputWindow");
        Assert.NotNull(list);
        list.Context.Act("submit", ("entry", "Offer"));
        w.Run(15 * Second);
        var rune = In(() => Dm.locate<obj_effect_rune_convert>(me.loc));
        Assert.NotNull(rune);

        // Alice invokes the rune by hand: with no one to offer it only glows, and nothing breaks
        Assert.True(alice.Session.Interact(new ClickTarget(TargetKind.Entity, In(() => rune.dm_id), 0, 0, 0, 16, 16)));
        w.Run(3 * Second);
        Assert.NotNull(In(() => Dm.locate<obj_effect_rune_convert>(me.loc)));

        // a forge beside her: clicking it opens its radial menu and the longsword is smithed on the forge's tile
        var forge = In(() => Dm.@new<obj_structure_destructible_cult_item_dispenser_forge>(get_step(me, 2 /* SOUTH */)));
        w.Run(Second);
        Assert.True(alice.Session.Interact(new ClickTarget(TargetKind.Entity, In(() => forge.dm_id), 0, 0, 0, 16, 16)));
        w.Run(Second / 2);
        RadialMenuMessage menu = alice.Session.Replica.TopRadial;
        Assert.True(menu != null, "no forge menu");
        int slice = menu.Elements.FindIndex(e => (e.Name ?? "").Contains("Longsword", StringComparison.OrdinalIgnoreCase));
        Assert.True(slice >= 0, "no longsword slice");
        Assert.True(alice.Session.RadialPick(menu.MenuId, slice + 1));
        w.Run(Second);
        // the made item is spilled off the forge's solid tile
        Assert.NotNull(In(() => Dm.each<obj_item_melee_cultblade>(Builtins.range(2, forge.loc)).FirstOrDefault()));

        // the Geometer's rune on her tile, in an area the cult's summoning objective names: the invocation calls Nar'Sie
        // down and the cult team's ending starts
        var narsieRune = In(() => Dm.@new<obj_effect_rune_narsie>(get_step(me, 8 /* EAST */)));
        In(() =>
        {
            var team = ((datum_antagonist_cult)me.mind.has_antag_datum(typeof(datum_antagonist_cult))).cult_team;
            var objective = Dm.locate<datum_objective_eldergod>(team.objectives);
            Dm.append(ref objective.summon_spots, get_area(narsieRune));
            return 0;
        });
        In(() => { Waiting.Detach(narsieRune.invoke(Dm.list(me))); return 0; });
        w.Run(10 * Second);
        Assert.NotNull(In(() => GLOB.cult_narsie));
    }
}
