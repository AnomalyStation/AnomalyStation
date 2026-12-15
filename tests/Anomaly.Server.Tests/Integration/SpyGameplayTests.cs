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
/// Dynamic's roundstart Spies on MetaStation through the real server: Alice turns the spy on in the lobby's Antagonists page, queues
/// the ruleset from the Dynamic panel and starts the round; she is the spy, her info window opens, her PDA is the spy uplink and,
/// used in hand, opens the SpyUplink window with the bounties; a right click with it on a bounty's target scans it, takes it and
/// puts the reward in her hands.
/// </summary>
public sealed class SpyGameplayTests
{
    [MetaServerFact]
    public void A_roundstart_spy_opens_the_uplink_and_claims_a_bounty()
    {
        var folder = Directory.CreateTempSubdirectory("anomaly-spy-");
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
            Lobby = true, OpenJobs = true, Map = "metastation", MapsFolder = MetaServer.Folder(), Seed = 19516,
            ConfigFile = Path.Combine(folder, "server.txt"), PlayerSavesFolder = Path.Combine(folder, "saves"),
            Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        };
        Directory.CreateDirectory(config.PlayerSavesFolder);
        // tg's spies want ten players and ceil(pop / 20) + 1 spies; the host's dynamic.toml lowers both for a two-player round
        File.WriteAllText(Path.Combine(folder, "dynamic.toml"), "[\"Roundstart Spies\"]\nmin_pop = 0\nmin_antag_cap = 1\n");
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19516, TimeoutSteps = 60000 }, config, strict: false);
        T In<T>(Func<T> get) { using (w.World.Enter()) return get(); }
        for (int i = 0; i < 200 && In(() => SSticker.current_state) < Defines.GAME_STATE_PREGAME; i++)
            w.Run(1);
        var alice = w.Join("Alice");
        var bob = w.Join("Bob");
        TguiWindows windows = new() { SendAct = (id, act, args) => alice.Session.UiAct(id, act, args), SendClose = id => alice.Session.UiClose(id) };

        // the lobby's character setup, its Antagonists page, a click on the spy's picture, the menu closed (tg's ui_close saves)
        Window(windows, alice, Limits.LobbyUiInterface).Context.Act("character_setup");
        w.Run(10);
        TguiWindow prefs = Window(windows, alice, "PreferencesMenu");
        prefs.Content.Walk().Single(n => n.Key == "page:Antagonists").Children[0].OnClick();
        prefs = Window(windows, alice, "PreferencesMenu");
        prefs.Content.Walk().Single(n => n.Key == "antag:spy").Walk().Single(n => n.Key == "icon").OnClick();
        w.Run(10);
        prefs = Window(windows, alice, "PreferencesMenu");
        Assert.Equal("green", prefs.Content.Walk().Single(n => n.Key == "antag:spy").Walk().Single(n => n.Key == "icon").Color);
        alice.Session.UiClose(prefs.Index);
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
        var spies = panel.Context.Data.Obj("all_rulesets").Single(pair => pair.Key == "roundstart").Value.Items.Single(rule => rule.Str("id") == "Roundstart Spies");
        panel.Context.Act("add_queued_ruleset", ("ruleset_type", spies.Str("typepath")));
        w.Run(10);
        Assert.IsType<datum_dynamic_ruleset_roundstart_spies>(In(() => SSdynamic.queued_rulesets[1]));
        alice.Session.UiClose(panel.Index);
        alice.Session.DevCommand("startnow");
        for (int i = 0; i < 1800 && !alice.Session.Replica.UiWindows.Values.Any(v => v.Interface == "AntagInfoSpy"); i += 5)
            w.Run(5);

        var me = Assert.IsAssignableFrom<mob_living_carbon_human>(w.MobOf(alice));
        // the ticker holds the new crew still (TRAIT_NO_TRANSFORM from SS_Ticker) until the round has started; clicks wait for it
        for (int i = 0; i < 60 * Second && In(() => HAS_TRAIT(me, Defines.TRAIT_NO_TRANSFORM)); i += 5)
            w.Run(5);
        Assert.False(In(() => HAS_TRAIT(me, Defines.TRAIT_NO_TRANSFORM)));
        var spy = In(() => me.mind.has_antag_datum(typeof(datum_antagonist_spy)) as datum_antagonist_spy);
        Assert.NotNull(spy);
        Assert.Null(In(() => w.MobOf(bob).mind.has_antag_datum(typeof(datum_antagonist_spy))));
        var info = Window(windows, alice, "AntagInfoSpy");
        Assert.NotNull(info);
        string location = In(() => spy.uplink_location as string);
        Assert.Contains(info.Content.Walk(), n => n.Text != null && n.Text.Contains("disguised as " + location));

        // the uplink's host in her hand; used in hand, it opens the bounty list
        var uplink = In(() => spy.uplink_weakref.resolve() as datum_component_spy_uplink);
        Assert.NotNull(uplink);
        var host = In(() => uplink.parent as obj_item);
        In(() =>
        {
            Waiting.NoSleep(me.temporarilyRemoveItemFromInventory(host, force: 1));
            Waiting.NoSleep(me.put_in_active_hand(host));
            return 0;
        });
        Assert.Same(host, In(() => me.get_active_held_item()));
        alice.Session.Keybinding(KeybindingCode.ActivateInhand);
        w.Run(10);
        var list = Window(windows, alice, "SpyUplink");
        Assert.NotNull(list);
        Assert.Contains(list.Content.Walk(), n => n.Title == "Spy Bounties");
        int rolled = In(() => Dm.each(datum_component_spy_uplink.handler.get_all_bounties()).Count());
        Assert.True(rolled > 0, "no bounty rolled on MetaStation");

        // a steal bounty for a bike horn on the next tile, rewarding a megaphone; a right click with the uplink claims it
        var bounty = In(() =>
        {
            var handler = datum_component_spy_uplink.handler;
            var made = Waiting.NoSleep(Dm.new_async<datum_spy_bounty_objective_item_random_easy>(handler));
            made.desired_item = Dm.@new<datum_objective_item>();
            made.name = "Bike Horn Theft";
            made.help = "Steal a silly bike horn! Honk!.";
            made.initalized = 1;
            made.reward_item = SStraitor.uplink_items_by_type[typeof(datum_uplink_item_spy_unique_megaphone)] as datum_uplink_item;
            Dm.append_at(handler.bounties, Defines.SPY_DIFFICULTY_EASY, made);
            return made;
        });
        var horn = In(() =>
        {
            // an open tile next to her (her spawn may face a wall or a table)
            turf spot = new[] { Dm.NORTH, Dm.SOUTH, Dm.EAST, Dm.WEST }.Select(d => get_step(me, d) as turf)
                .FirstOrDefault(t => t != null && !Dm.truthy(t.density) && !Dm.truthy(Waiting.NoSleep(t.is_blocked_turf(exclude_mobs: 1)))) ?? me.loc as turf;
            return Dm.@new<obj_item_bikehorn>(spot);
        });
        w.Run(10); // the horn reaches her view before the click names it
        Assert.True(alice.Session.Click(new ClickTarget(TargetKind.Entity, horn.dm_id, 0, 0, 0, 16, 16), ClickButton.Right, ClickModifiers.None));
        w.Run(5);
        Assert.True(In(() => Dm.locate_type(typeof(obj_effect_scan_effect), horn.loc) != null), "the right click started no scan");
        w.Run(Second * 3);
        Assert.Equal(1f, In(() => bounty.claimed));
        Assert.Equal(1f, In(() => spy.bounties_claimed));
        Assert.True(In(() => Dm.each(me.held_items).OfType<obj_item_megaphone>().Any()));
        Assert.True(In(() => QDELETED(horn) || horn.loc == null));
    }
}
