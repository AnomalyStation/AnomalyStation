using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Capture the flag through the real server on the default test room: an arena of two spawners and two flags runs, two ghosts open the
/// CTF panel, join red and blue with the panel's own join action, the red player takes the blue flag to the red spawner and the round
/// ends with the win announced to both players.
/// </summary>
public class CaptureTheFlagGameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static UiWindowState Window(RealHeadlessWorld.Player p) => p.Session.Replica.UiWindows.Tgui().LastOrDefault(x => x.Interface == "CTFPanel");

    private static mob MobOf(RealHeadlessWorld w, RealHeadlessWorld.Player p)
        => w.World.Objects.TryGet(w.Host.AvatarOf(p.Name), out object o) ? o as mob : null;

    private static List<ServerText> Listen(RealHeadlessWorld.Player p)
    {
        var chat = new List<ServerText>();
        p.Client.ServerTextReceived += chat.Add;
        return chat;
    }

    private static bool Heard(List<ServerText> chat, string text) => chat.Any(t => t.Html != null && t.Html.Contains(text, StringComparison.OrdinalIgnoreCase));

    // opens the panel for the ghost as the ghost's verb does, then presses the team's Join button as the client sends it
    private static void JoinFromPanel(RealHeadlessWorld w, RealHeadlessWorld.Player p, string team)
    {
        In(w, () => { Waiting.Detach(GLOB.ctf_panel.ui_interact(MobOf(w, p))); return 0; });
        w.Run(Second);
        UiWindowState panel = Window(p);
        Assert.NotNull(panel);
        var windows = new TguiWindows { SendAct = (window, action, parameters) => p.Session.UiAct(window, action, parameters), SendClose = window => p.Session.UiClose(window) };
        windows.Sync(p.Session.Replica.UiWindows, 1280, 720, 1);
        UiNode tree = windows.Get(panel.Window).Content;
        tree.Walk().First(n => n.Key != null && n.Key.StartsWith("team:", StringComparison.Ordinal) && n.Key.EndsWith(team + " team", StringComparison.Ordinal))
            .Walk().First(n => n.Key == "join").OnClick();
        w.Run(2 * Second);
    }

    [Fact]
    public void Two_ghosts_join_from_the_panel_and_the_red_player_captures_the_blue_flag()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19468, TimeoutSteps = 40000 }, strict: false);
        RealHeadlessWorld.Player red = w.Join("Red1");
        RealHeadlessWorld.Player blue = w.Join("Blue1");
        w.Run(Second);
        var errors = new List<Exception>();
        Action<Exception> sink = w.World.RuntimeErrorSink;
        w.World.RuntimeErrorSink = e => { errors.Add(e); sink?.Invoke(e); };
        List<ServerText> redChat = Listen(red), blueChat = Listen(blue);

        obj_machinery_ctf_spawner_red redSpawner = null;
        obj_item_ctf_flag_blue blueFlag = null;
        datum_ctf_controller game = null;
        In(w, () =>
        {
            SSticker.current_state = GAME_STATE_PLAYING;
            redSpawner = Dm.@new<obj_machinery_ctf_spawner_red>(locate(4, 12, 1));
            var blueSpawner = Dm.@new<obj_machinery_ctf_spawner_blue>(locate(20, 12, 1));
            Dm.@new<obj_item_ctf_flag_red>(locate(6, 12, 1));
            blueFlag = Dm.@new<obj_item_ctf_flag_blue>(locate(18, 12, 1));
            // one class each, so a joining ghost is not asked to pick one from a radial menu
            redSpawner.ctf_gear = Dm.list(Dm.kv("Rifleman", typeof(datum_outfit_ctf_red)));
            blueSpawner.ctf_gear = Dm.list(Dm.kv("Rifleman", typeof(datum_outfit_ctf_blue)));
            game = GLOB.ctf_games[CTF_GHOST_CTF_GAME_ID] as datum_ctf_controller;
            game.setup_rules(points_to_win: 1);
            game.start_ctf();
            return 0;
        });
        w.Run(2);

        foreach (var p in new[] { red, blue })
        {
            In(w, () => { ((mob_living_carbon_human)MobOf(w, p)).ghostize(TRUE); return 0; });
            w.Run(Second);
            Assert.IsType<mob_dead_observer>(MobOf(w, p));
        }
        JoinFromPanel(w, red, "Red");
        JoinFromPanel(w, blue, "Blue");
        var redBody = Assert.IsType<mob_living_carbon_human>(MobOf(w, red));
        Assert.IsType<mob_living_carbon_human>(MobOf(w, blue));
        Assert.Equal(1, In(w, () => game.get_players("Red").Count));
        Assert.Equal(1, In(w, () => game.get_players("Blue").Count));

        // the red player walks to the blue flag, takes it and brings it to the red spawner
        In(w, () => { Waiting.Detach(redBody.forceMove(locate(18, 13, 1))); return 0; });
        w.Run(2);
        In(w, () => { redBody.swap_hand(); Waiting.Detach(blueFlag.attack_hand(redBody, Dm.list())); return 0; });
        w.Run(2 * Second);
        Assert.Same(redBody, In(w, () => blueFlag.loc));
        In(w, () => { Waiting.Detach(redBody.forceMove(locate(5, 12, 1))); return 0; });
        w.Run(2);
        In(w, () => { Waiting.Detach(redSpawner.item_interaction(redBody, blueFlag, Dm.list())); return 0; });
        w.Run(2 * Second);

        Assert.False(In(w, () => Dm.truthy(game.ctf_enabled)));
        Assert.True(Heard(redChat, "Red team wins"), "the win is announced to the red player");
        Assert.True(Heard(blueChat, "Red team wins"), "the win is announced to the blue player");
        Assert.Empty(errors);
    }
}
