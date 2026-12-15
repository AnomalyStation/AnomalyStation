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
/// The slaughter demon through the real server on MetaStation: the "Slaughter Demon" midround ruleset (weight 0, so a host executes
/// it), forced as tg's admin panel does, polls the ghosts; the ghost who signs up wakes as a slaughter demon hidden in a pool of blood
/// at a space carp spawn, with its blood crawl on the action bar and the AntagInfoDemon window open on its powers.
/// </summary>
public class SlaughterDemonGameplayTests(ITestOutputHelper output)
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
    public void The_forced_ruleset_makes_the_ghost_who_signs_up_a_slaughter_demon_in_blood()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19489, TimeoutSteps = 60000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder(), noInterest: true), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player gina = w.Join("Gina");
        w.Run(Second);
        w.Run(Second); // the boot's last template loads
        int bootErr = w.Err.ToString().Length;

        client ginaClient = In(w, () => w.MobOf(gina).client);
        Do(w, () =>
        {
            ((mob)ginaClient.mob).ghostize(Dm.TRUE);
        });
        w.Run(2);
        Do(w, () => Waiting.Detach(SSdynamic.force_run_midround(typeof(datum_dynamic_ruleset_midround_from_ghosts_slaughter_demon))));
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

        RunUntil(w, () => ginaClient.mob is mob_living_basic_demon_slaughter, 60);
        output.WriteLine("server errors:\n" + string.Join("\n", w.Err.ToString().Split('\n').TakeLast(30)));
        var demon = Assert.IsType<mob_living_basic_demon_slaughter>(In(w, () => ginaClient.mob));
        w.Run(Second);
        Assert.NotNull(In(w, () => demon.mind.has_antag_datum(typeof(datum_antagonist_slaughter))));
        Assert.IsType<obj_effect_dummy_phased_mob_blood>(In(w, () => demon.loc));
        Assert.Contains(In(w, () => (object)get_turf(demon)), In(w, () => Dm.each<obj_effect_landmark_carpspawn>(GLOB.landmarks_list).Select(l => (object)get_turf(l)).ToList()));
        Assert.Contains(In(w, () => Dm.each(demon.actions).ToList()), a => a is datum_action_cooldown_spell_jaunt_bloodcrawl_slaughter_demon);
        Assert.Contains(In(w, () => Dm.each<datum_dynamic_ruleset>(SSdynamic.executed_rulesets).ToList()), r => r is datum_dynamic_ruleset_midround_from_ghosts_slaughter_demon);

        UiWindowState info = gina.Session.Replica.UiWindows.Values.SingleOrDefault(v => v.Interface == "AntagInfoDemon");
        Assert.True(info != null, "no AntagInfoDemon: " + string.Join(", ", gina.Session.Replica.UiWindows.Values.Select(v => v.Interface)));
        var context = new TguiContext(info.Window, info.Interface, info.Title, 2, info.Merged, (_, _) => { }, new TguiLocalState());
        var nodes = Anomaly.Client.Shared.Tgui.Interfaces.AntagInfoDemon.Render(context).Walk().ToList();
        Assert.Contains(nodes, n => n.Title == "Demonic Powers");
        Assert.Contains(nodes, n => n.Text != null && n.Text.StartsWith("You're a Demon of Wrath", StringComparison.Ordinal));
        Assert.DoesNotContain("runtime", w.Err.ToString()[bootErr..]);
    }
}
