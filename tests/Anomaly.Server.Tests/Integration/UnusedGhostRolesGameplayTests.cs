using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// An unused ghost role through the real server: Alice spawns tg's timeless prison (unused_roles.dm:144, the exile's spawner, which
/// no map places), Gina ghosts, opens the spawners menu, picks the prison and answers its "Become a penitent exile?" alert; she wakes as
/// a shadowperson named after the Wish Granter, reads her wish, and an empty sleeper is left where the prison stood.
/// </summary>
public class UnusedGhostRolesGameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static UiWindowState Window(RealHeadlessWorld.Player p, string @interface) =>
        p.Session.Replica.UiWindows.Values.FirstOrDefault(v => v.Interface == @interface);

    private static void Act(RealHeadlessWorld w, RealHeadlessWorld.Player p, string @interface, string action, params (string Key, UiValue Value)[] pairs)
    {
        UiWindowState window = Window(p, @interface);
        Assert.True(window != null, "no " + @interface + " window (" + string.Join(", ", p.Session.Replica.UiWindows.Values.Select(v => v.Interface)) + ")");
        Assert.True(p.Session.UiAct(window.Window, action, UiValue.ObjectOf(pairs)), action);
        w.Run(Second);
    }

    private static mob Gina(RealHeadlessWorld w) => In(w, () => Dm.each<mob>(GLOB.player_list).First(m => Dm.str(m.ckey) == "gina"));

    [Fact]
    public void A_ghost_takes_the_spawned_timeless_prison_from_the_spawners_menu()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19361, TimeoutSteps = 9000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player gina = w.Join("Gina");
        var chat = new List<ServerText>();
        gina.Client.ServerTextReceived += chat.Add;
        w.Run(Second);
        var (x, y) = In(w, () => ((int)Dm.num(w.MobOf(alice).x) + 2, (int)Dm.num(w.MobOf(alice).y)));
        alice.Session.DevCommand($"spawn /obj/effect/mob_spawn/ghost_role/human/exile {x} {y} 1");
        w.Run(Second);
        var prison = In(w, () => Dm.each<obj_effect_mob_spawn_ghost_role_human_exile>((locate(x, y, 1) as turf).contents).Single());
        Assert.Equal("sleeper", In(w, () => prison.icon_state));
        int runtimes = w.World.RuntimeErrorCount;

        In(w, () => ((mob_living)w.MobOf(gina)).ghostize(Dm.TRUE));
        w.Run(Second);
        var ghost = Assert.IsType<mob_dead_observer>(Gina(w));
        In(w, () => { ghost.open_spawners_menu(); return 0; });
        w.Run(Second);
        UiWindowState menu = Window(gina, "SpawnersMenu");
        Assert.NotNull(menu);
        Assert.Contains(menu.Merged.Get("spawners").Items, s => s.Get("name").Text == "timeless prison");

        Act(w, gina, "SpawnersMenu", "spawn", ("name", UiValue.Of("timeless prison")));
        Act(w, gina, "AlertModal", "choose", ("choice", UiValue.Of("Yes")));
        w.Run(Second);

        var exile = Assert.IsType<mob_living_carbon_human>(Gina(w));
        Assert.IsType<datum_species_shadow>(In(w, () => exile.dna.species));
        Assert.StartsWith("Wish Granter's Victim (", In(w, () => Dm.str(exile.real_name)));
        Assert.IsType<datum_job_exile>(In(w, () => exile.mind.assigned_role));
        Assert.Contains(chat, t => (t.Html ?? "").Contains("You wished", StringComparison.Ordinal));
        Assert.True(In(w, () => QDELETED(prison)));
        Assert.NotNull(In(w, () => Dm.each<obj_structure_fluff_empty_sleeper>((locate(x, y, 1) as turf).contents).SingleOrDefault()));
        Assert.Equal(runtimes, w.World.RuntimeErrorCount);
    }
}
