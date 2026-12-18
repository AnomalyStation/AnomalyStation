using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The nightmare through the real server on MetaStation: the "Nightmare" midround ruleset, forced as tg's admin panel does, polls the
/// ghosts; the ghost who wants the role and signs up wakes as a nightmare in a dark maintenance tunnel, with the light eater in her
/// hand, Shadow Walk and Terrorize on her action bar and the AntagInfoNightmare window open.
/// </summary>
public class NightmareGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void Do(RealHeadlessWorld w, Action a)
    {
        using (w.World.Enter())
            a();
    }

    private static void RunUntil(RealHeadlessWorld w, Func<bool> done, int seconds)
    {
        for (int i = 0; i < seconds * 4 && !In(w, done); i++)
            w.Run(Second / 4);
    }

    [MetaServerFact]
    public void The_forced_ruleset_makes_the_ghost_who_signs_up_a_nightmare_in_dark_maintenance()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19477, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder(), noInterest: true), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player gina = w.Join("Gina");
        w.Run(Second);
        w.Run(Second); // the boot's last template loads
        int bootErr = w.Err.ToString().Length;

        client ginaClient = In(w, () => w.MobOf(gina).client);
        Do(w, () =>
        {
            Dm.append(ref ginaClient.prefs.be_special, ROLE_NIGHTMARE);
            ((mob)ginaClient.mob).ghostize(Dm.TRUE);
        });
        w.Run(2);
        Do(w, () => Waiting.Detach(SSdynamic.force_run_midround(typeof(datum_dynamic_ruleset_midround_from_ghosts_nightmare))));
        var ghost = Assert.IsType<mob_dead_observer>(In(w, () => ginaClient.mob));
        atom_movable_screen_alert_poll_alert alert = null;
        for (int i = 0; i < 20 && alert == null; i++)
        {
            w.Run(Second / 2);
            alert = In(w, () => Dm.each(ghost.alerts).Select(k => ghost.alerts[k]).OfType<atom_movable_screen_alert_poll_alert>().SingleOrDefault());
        }
        Assert.NotNull(alert);
        w.Run(2);
        Assert.True(gina.Session.Click(new ClickTarget(TargetKind.Screen, In(w, () => alert.dm_id), 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(4);

        RunUntil(w, () => ginaClient.mob is mob_living_carbon_human, 60);
        output.WriteLine("server errors:\n" + string.Join("\n", w.Err.ToString().Split('\n').TakeLast(30)));
        var her = Assert.IsType<mob_living_carbon_human>(In(w, () => ginaClient.mob));
        w.Run(Second);
        Assert.NotNull(In(w, () => her.mind.has_antag_datum(typeof(datum_antagonist_nightmare))));
        Assert.IsType<datum_species_shadow_nightmare>(In(w, () => her.dna.species));
        Assert.True(In(w, () => Dm.truthy(is_station_level(her.z))));
        Assert.Contains(In(w, () => (object)get_turf(her)), In(w, () => Dm.each<atom>(GLOB.generic_maintenance_landmarks).Select(l => (object)get_turf(l)).ToList())); // a maintenance spawn landmark
        Assert.Contains(In(w, () => Dm.each(her.held_items).ToList()), i => i is obj_item_light_eater);
        Assert.Contains(In(w, () => Dm.each(her.actions).ToList()), a => a is datum_action_cooldown_spell_pointed_terrorize);
        Assert.Contains(In(w, () => Dm.each(her.actions).ToList()), a => a is datum_action_cooldown_spell_jaunt_shadow_walk);
        Assert.Contains(In(w, () => Dm.each<datum_dynamic_ruleset>(SSdynamic.executed_rulesets).ToList()), r => r is datum_dynamic_ruleset_midround_from_ghosts_nightmare);

        UiWindowState info = gina.Session.Replica.UiWindows.Values.SingleOrDefault(v => v.Interface == "AntagInfoNightmare");
        Assert.True(info != null, "no AntagInfoNightmare: " + string.Join(", ", gina.Session.Replica.UiWindows.Values.Select(v => v.Interface)));
        var context = new TguiContext(info.Window, info.Interface, info.Title, 2, info.Merged, (_, _) => { }, new TguiLocalState());
        Assert.Contains(Anomaly.Client.Shared.Tgui.Interfaces.AntagInfoNightmare.Render(context).Walk(), n => n.Label == "Light Eater");
        Assert.DoesNotContain("runtime", w.Err.ToString()[bootErr..]);
    }
}
