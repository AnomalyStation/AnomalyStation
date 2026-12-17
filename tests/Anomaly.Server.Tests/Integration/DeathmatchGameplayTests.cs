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
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The deathmatch minigame through the real server on MetaStation: two ghosts open the Minigames menu from their HUD's button, one
/// hosts a lobby from the Deathmatch Lobbies window and the other joins it; both ready up and the host starts the match, which loads
/// the Ragecage arena and puts each of them in a fighter's body in it; one fighter dies and the other one is announced the winner.
/// </summary>
public class DeathmatchGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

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

    private static UiWindowState Window(RealHeadlessWorld.Player p, string iface) => p.Session.Replica.UiWindows.Tgui().LastOrDefault(x => x.Interface == iface);

    private static UiNode Open(RealHeadlessWorld w, RealHeadlessWorld.Player p, string iface)
    {
        w.Run(Second / 2);
        UiWindowState window = Window(p, iface);
        Assert.NotNull(window);
        return Shown(Windows(p), p.Session.Replica, window.Window);
    }

    [MetaServerFact]
    public void Two_ghosts_host_and_join_a_deathmatch_fight_it_out_on_Ragecage_and_the_survivor_wins()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19510, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder()), strict: false);
        var players = new List<RealHeadlessWorld.Player> { w.Join("Ann"), w.Join("Bob") };
        w.Run(2 * Second);

        foreach (RealHeadlessWorld.Player p in players)
        {
            var body = (mob_living_carbon_human)w.MobOf(p);
            In(w, () => body.ghostize(TRUE));
        }
        w.Run(Second);
        RealHeadlessWorld.Player ann = players[0], bob = players[1];

        // every ghost opens the Minigames menu from its HUD button and picks Deathmatch
        foreach (RealHeadlessWorld.Player p in players)
        {
            long button = p.Session.Replica.Screen.Values.Single(e => In(w, () => w.World.Objects.TryGet(e.Id, out object o) && o is atom_movable_screen_ghost_minigames_menu)).Id;
            Assert.True(p.Session.Click(new ClickTarget(TargetKind.Screen, button, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
            ByKey(Open(w, p, "MinigamesMenu"), "play:deathmatch").OnClick();
            w.Run(Second / 2);
            Assert.NotNull(Window(p, "DeathmatchPanel"));
            if (p == ann)
            {
                ByKey(Open(w, p, "DeathmatchPanel"), "host").OnClick();
                w.Run(Second);
            }
        }

        // Ann's lobby is listed for Bob, who joins it
        Assert.Equal(1, In(w, () => length(GLOB.deathmatch_game.lobbies)));
        w.Run(Second);
        ByKey(Open(w, bob, "DeathmatchPanel"), "join:0").OnClick();
        w.Run(Second);
        var lobby = In(w, () => (datum_deathmatch_lobby)GLOB.deathmatch_game.lobbies["ann"]);
        Assert.Equal(2, In(w, () => length(lobby.players)));

        foreach (RealHeadlessWorld.Player p in players)
        {
            ByKey(Open(w, p, "DeathmatchLobby"), "ready:" + p.Name.ToLowerInvariant()).OnClick();
            w.Run(Second / 2);
        }
        Assert.Equal(2f, In(w, () => Dm.num(lobby.ready_count)));
        ByKey(Open(w, ann, "DeathmatchLobby"), "start").OnClick();
        for (int i = 0; i < 30 && In(w, () => lobby.playing) != DEATHMATCH_PLAYING; i++)
            w.Run(Second);
        Assert.Equal(DEATHMATCH_PLAYING, In(w, () => lobby.playing));

        // each of them fights in a body of the arena's own level
        var annBody = In(w, () => (mob_living_carbon_human)((DmList)lobby.players["ann"])["mob"]);
        var bobBody = In(w, () => (mob_living_carbon_human)((DmList)lobby.players["bob"])["mob"]);
        Assert.Same(annBody, w.MobOf(ann));
        Assert.Same(bobBody, w.MobOf(bob));
        Assert.True(In(w, () => annBody.z != 1 && annBody.z == bobBody.z));
        Assert.IsAssignableFrom<area_deathmatch>(In(w, () => get_area(annBody)));
        output.WriteLine($"fighters on z {In(w, () => annBody.z)}");

        // Bob loses: the lobby announces Ann as the winner and closes
        In<object>(w, () => Waiting.NoSleep(bobBody.death()));
        w.Run(3 * Second);
        Assert.True(In(w, () => QDELETED(lobby)));
        Assert.Null(In(w, () => GLOB.deathmatch_game.lobbies["ann"]));
        Assert.NotSame(annBody, w.MobOf(ann));
        Assert.NotSame(bobBody, w.MobOf(bob));
    }
}
