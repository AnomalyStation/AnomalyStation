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
/// The basketball minigame through the real server on MetaStation: two ghosts open the Minigames menu from their HUD's button, pick
/// Basketball, sign up in the lobby and one starts the game; a stadium loads, each player gets a team body in it, they dunk the ball
/// into the other team's hoop by clicking it, the hoops count the points and the game's end announces the winner and dusts the loser.
/// </summary>
public class BasketballGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void Do(RealHeadlessWorld w, Action a) => In<object>(w, () => { a(); return null; });

    private static UiNode Shown(TguiWindows windows, ReplicaWorld replica, int index)
    {
        windows.Sync(replica.UiWindows, 1280, 720, 1);
        return windows.Get(index)?.Content;
    }

    private static UiNode ByKey(UiNode tree, string key) => tree.Walk().First(n => n.Key == key);

    private static TguiWindows Windows(RealHeadlessWorld.Player p) => new TguiWindows
    {
        SendAct = (window, action, parameters) => p.Session.UiAct(window, action, parameters),
        SendClose = window => p.Session.UiClose(window),
    };

    private static mob MobOf(RealHeadlessWorld w, RealHeadlessWorld.Player p)
        => w.World.Objects.TryGet(w.Host.AvatarOf(p.Name), out object o) ? o as mob : null;

    private static UiWindowState Window(RealHeadlessWorld.Player p, string iface) => p.Session.Replica.UiWindows.Tgui().LastOrDefault(x => x.Interface == iface);

    [MetaServerFact]
    public void Two_ghosts_play_basketball_score_through_the_hoops_and_the_controller_counts_it()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19480, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        var players = new List<RealHeadlessWorld.Player> { w.Join("Ann"), w.Join("Bob") };
        w.Run(2 * Second);

        foreach (RealHeadlessWorld.Player p in players)
        {
            var body = (mob_living_carbon_human)w.MobOf(p);
            In(w, () => body.ghostize(TRUE));
        }
        w.Run(Second);

        foreach (RealHeadlessWorld.Player p in players)
        {
            Assert.IsType<mob_dead_observer>(MobOf(w, p));
            long button = p.Session.Replica.Screen.Values.Single(e => In(w, () => w.World.Objects.TryGet(e.Id, out object o) && o is atom_movable_screen_ghost_minigames_menu)).Id;
            Assert.True(p.Session.Click(new ClickTarget(TargetKind.Screen, button, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
            w.Run(Second);
            TguiWindows windows = Windows(p);
            ByKey(Shown(windows, p.Session.Replica, Window(p, "MinigamesMenu").Window), "play:basketball").OnClick();
            w.Run(Second);
            UiWindowState panel = Window(p, "BasketballPanel");
            Assert.NotNull(panel);
            ByKey(Shown(windows, p.Session.Replica, panel.Window), "signup").OnClick();
            w.Run(Second / 2);
        }
        Assert.Equal(2, In(w, () => length(GLOB.basketball_signup)));
        RealHeadlessWorld.Player ann = players[0], bob = players[1];
        UiNode lobby = Shown(Windows(ann), ann.Session.Replica, Window(ann, "BasketballPanel").Window);
        Assert.Equal("The lobby has 2 players signed up. The minigame is for 2 to 7 players.", ByKey(lobby, "count").Text);

        ByKey(Shown(Windows(ann), ann.Session.Replica, Window(ann, "BasketballPanel").Window), "start").OnClick();
        w.Run(10 * Second);

        var game = In(w, () => GLOB.basketball_game as datum_basketball_controller);
        Assert.NotNull(game);
        Assert.Equal(0, In(w, () => length(GLOB.basketball_signup))); // both were picked
        Assert.NotNull(In(w, () => game.home_hoop));
        Assert.NotNull(In(w, () => game.away_hoop));
        Assert.Equal(1, In(w, () => length(game.home_team_ckeys)));
        Assert.Equal(1, In(w, () => length(game.away_team_ckeys)));
        var annBody = Assert.IsType<mob_living_carbon_human>(MobOf(w, ann));
        var bobBody = Assert.IsType<mob_living_carbon_human>(MobOf(w, bob));
        Assert.True(In(w, () => HAS_TRAIT(annBody, TRAIT_PACIFISM)));
        Assert.Equal(In(w, () => game.home_hoop.z), In(w, () => annBody.z)); // in the stadium the template loaded

        // a team scores in the hoop that lists its players' keys (the opposing hoop); the teams are dealt at random
        obj_structure_hoop_minigame annHoop = In(w, () => Dm.@in("ann", game.home_hoop.team_ckeys) ? game.home_hoop : game.away_hoop);
        obj_structure_hoop_minigame bobHoop = In(w, () => annHoop == game.home_hoop ? game.away_hoop : game.home_hoop);
        Dunk(w, ann, annBody, annHoop);
        Dunk(w, ann, annBody, annHoop);
        Dunk(w, bob, bobBody, bobHoop);
        output.WriteLine($"home hoop {In(w, () => game.home_hoop.total_score)}, away hoop {In(w, () => game.away_hoop.total_score)}");
        Assert.Equal(4, In(w, () => annHoop.total_score));
        Assert.Equal(2, In(w, () => bobHoop.total_score));

        // time runs out: the team that scored more wins and the other one is dusted
        Do(w, () => Waiting.NoSleep(game.victory()));
        w.Run(2 * Second);
        Assert.True(In(w, () => QDELETED(bobBody) || bobBody.stat == DEAD || MobOf(w, bob) != bobBody));
        Assert.False(In(w, () => QDELETED(annBody)));
    }

    // the player stands next to the hoop with a ball in hand and clicks the hoop: tg's dunk
    private static void Dunk(RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living_carbon_human baller, obj_structure_hoop_minigame hoop)
    {
        Do(w, () =>
        {
            turf spot = null;
            foreach (float dir in new float[] { SOUTH, NORTH, EAST, WEST })
            {
                var t = get_step(hoop, dir) as turf;
                if (t != null && !Dm.truthy(t.density))
                {
                    spot = t;
                    break;
                }
            }
            Waiting.NoSleep(baller.forceMove(spot));
            var ball = Dm.@new<obj_item_toy_basketball>(spot);
            Assert.True(Dm.truthy(Waiting.NoSleep(baller.put_in_active_hand(ball))));
        });
        w.Run(Second);
        Assert.True(p.Session.Click(new ClickTarget(TargetKind.Entity, In(w, () => hoop.dm_id), 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(Second);
    }
}
