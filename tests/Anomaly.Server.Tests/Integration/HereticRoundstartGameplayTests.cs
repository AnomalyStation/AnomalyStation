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
/// Dynamic's roundstart Heretics on MetaStation through the real server: Alice turns the heretic on in the lobby's Antagonists page,
/// queues the ruleset from the Dynamic panel and starts the round; she is the heretic, her info window opens with the open paths
/// (ash and void), and Bob, a plain crewman, is not.
/// </summary>
public sealed class HereticRoundstartGameplayTests
{
    [MetaServerFact]
    public void The_host_queues_Heretics_and_starts_the_round_as_a_heretic()
    {
        var folder = Directory.CreateTempSubdirectory("anomaly-heretic-");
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
            Lobby = true, OpenJobs = true, Map = "metastation", MapsFolder = MetaServer.Folder(), Seed = 19622,
            ConfigFile = Path.Combine(folder, "server.txt"), PlayerSavesFolder = Path.Combine(folder, "saves"),
            Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        };
        Directory.CreateDirectory(config.PlayerSavesFolder);
        // tg's heretics want thirty players (spread of sacrifice targets); the host's dynamic.toml lowers it for a two-player round
        File.WriteAllText(Path.Combine(folder, "dynamic.toml"), "[\"Roundstart Heretics\"]\nmin_pop = 0\nmin_antag_cap = 1\n");
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19622, TimeoutSteps = 60000 }, config, strict: false);
        T In<T>(Func<T> get) { using (w.World.Enter()) return get(); }
        for (int i = 0; i < 200 && In(() => SSticker.current_state) < Defines.GAME_STATE_PREGAME; i++)
            w.Run(1);
        var alice = w.Join("Alice");
        var bob = w.Join("Bob");
        TguiWindows windows = new() { SendAct = (id, act, args) => alice.Session.UiAct(id, act, args), SendClose = id => alice.Session.UiClose(id) };

        // the lobby's character setup, its Antagonists page, a click on the heretic's picture, the menu closed (tg's ui_close saves)
        Window(windows, alice, Limits.LobbyUiInterface).Context.Act("character_setup");
        w.Run(10);
        TguiWindow prefs = Window(windows, alice, "PreferencesMenu");
        prefs.Content.Walk().Single(n => n.Key == "page:Antagonists").Children[0].OnClick();
        prefs = Window(windows, alice, "PreferencesMenu");
        prefs.Content.Walk().Single(n => n.Key == "antag:heretic").Walk().Single(n => n.Key == "icon").OnClick();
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
        var heretics = panel.Context.Data.Obj("all_rulesets").Single(pair => pair.Key == "roundstart").Value.Items.Single(rule => rule.Str("id") == "Roundstart Heretics");
        panel.Context.Act("add_queued_ruleset", ("ruleset_type", heretics.Str("typepath")));
        w.Run(10);
        Assert.IsType<datum_dynamic_ruleset_roundstart_heretic>(In(() => SSdynamic.queued_rulesets[1]));
        alice.Session.UiClose(panel.Index);
        alice.Session.DevCommand("startnow");
        for (int i = 0; i < 1800 && !alice.Session.Replica.UiWindows.Values.Any(v => v.Interface == "AntagInfoHeretic"); i += 5)
            w.Run(5);

        var me = Assert.IsAssignableFrom<mob_living_carbon_human>(w.MobOf(alice));
        var heretic = In(() => me.mind.has_antag_datum(typeof(datum_antagonist_heretic)) as datum_antagonist_heretic);
        Assert.NotNull(heretic);
        Assert.Null(In(() => w.MobOf(bob).mind.has_antag_datum(typeof(datum_antagonist_heretic))));
        Assert.NotNull(Window(windows, alice, "AntagInfoHeretic"));
        // the paths that are ported are open: the starting knowledge offers their blades, no other
        Assert.True(In(() => heretic_path_is_ported(typeof(datum_heretic_knowledge_tree_column_void))));
        Assert.True(In(() => heretic_path_is_ported(typeof(datum_heretic_knowledge_tree_column_lock))));
        Assert.False(In(() => heretic_path_is_ported(typeof(datum_heretic_knowledge_tree_column_moon))));
    }
}
