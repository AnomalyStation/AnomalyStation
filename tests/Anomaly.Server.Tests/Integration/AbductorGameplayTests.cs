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
/// The abductors through the real server on MetaStation: the "Abductors" midround ruleset, forced as the Dynamic panel does, polls the
/// ghosts; the two who sign up wake on the abductors' ship as its scientist and agent (alien species, the ship's console, pad,
/// experiment machine and camera beside them), and the scientist opens the ship console's window and buys the agent's helmet
/// with the experiment machine's credits (it appears on the pad) and takes a gland from the ship's replacement organ storage.
/// </summary>
public class AbductorGameplayTests(ITestOutputHelper output)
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

    private static void SignUp(RealHeadlessWorld w, RealHeadlessWorld.Player player, client playerClient)
    {
        var ghost = Assert.IsType<mob_dead_observer>(In(w, () => playerClient.mob));
        atom_movable_screen_alert_poll_alert alert = null;
        for (int i = 0; i < 20 && alert == null; i++)
        {
            w.Run(Second / 2);
            alert = In(w, () => Dm.each(ghost.alerts).Select(k => ghost.alerts[k]).OfType<atom_movable_screen_alert_poll_alert>().SingleOrDefault());
        }
        Assert.NotNull(alert);
        w.Run(2);
        Assert.True(player.Session.Click(new ClickTarget(TargetKind.Screen, In(w, () => alert.dm_id), 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(4);
    }

    [MetaServerFact]
    public void The_forced_ruleset_puts_two_ghosts_on_the_ship_and_the_scientist_buys_gear_at_its_console()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19730, TimeoutSteps = 90000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder(), noInterest: true), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player gina = w.Join("Gina");
        RealHeadlessWorld.Player hank = w.Join("Hank");
        w.Run(2 * Second);
        int bootErr = w.Err.ToString().Length;

        client ginaClient = In(w, () => w.MobOf(gina).client);
        client hankClient = In(w, () => w.MobOf(hank).client);
        Do(w, () =>
        {
            foreach (client c in new[] { ginaClient, hankClient })
            {
                Dm.append(ref c.prefs.be_special, ROLE_ABDUCTOR);
                ((mob)c.mob).ghostize(Dm.TRUE);
            }
        });
        w.Run(2);
        Do(w, () => Waiting.Detach(SSdynamic.force_run_midround(typeof(datum_dynamic_ruleset_midround_from_ghosts_abductors))));
        SignUp(w, gina, ginaClient);
        SignUp(w, hank, hankClient);

        RunUntil(w, () => ginaClient.mob is mob_living_carbon_human && hankClient.mob is mob_living_carbon_human, 90);
        output.WriteLine("server errors:\n" + string.Join("\n", w.Err.ToString().Split('\n').TakeLast(30)));
        var first = Assert.IsType<mob_living_carbon_human>(In(w, () => ginaClient.mob));
        var second = Assert.IsType<mob_living_carbon_human>(In(w, () => hankClient.mob));
        w.Run(2 * Second);
        var datums = In(w, () => new[] { first, second }.Select(h => h.mind.has_antag_datum(typeof(datum_antagonist_abductor)) as datum_antagonist_abductor).ToList());
        Assert.All(datums, d => Assert.NotNull(d));
        Assert.Single(datums, d => d is datum_antagonist_abductor_scientist);
        Assert.Single(datums, d => d is datum_antagonist_abductor_agent);
        Assert.Same(datums[0].team, datums[1].team);
        Assert.All(new[] { first, second }, h => Assert.IsType<datum_species_abductor>(In(w, () => h.dna.species)));
        Assert.Contains(In(w, () => Dm.each<datum_dynamic_ruleset>(SSdynamic.executed_rulesets).ToList()), r => r is datum_dynamic_ruleset_midround_from_ghosts_abductors);

        // the scientist stands on the ship, beside its console
        var scientist = datums[0] is datum_antagonist_abductor_scientist ? first : second;
        RealHeadlessWorld.Player scientistPlayer = ReferenceEquals(scientist, first) ? gina : hank;
        var console = In(w, () => get_abductor_console(datums[0].team.team_number));
        Assert.NotNull(console);
        Assert.NotNull(In(w, () => console.pad));
        Assert.NotNull(In(w, () => console.experiment));
        Assert.NotNull(In(w, () => console.camera));
        Assert.Equal(console.z, scientist.z);

        // she opens the console's window and buys the helmet with the experiment machine's credits
        Do(w, () =>
        {
            console.experiment.credits = 3;
            Waiting.NoSleep(scientist.forceMove(Dm.each<turf>(orange(1, console)).First(t => t is turf_open && !Dm.truthy(t.density))));
        });
        w.Run(Second);
        Assert.True(scientistPlayer.Session.Click(CryoGameplayTests.On(console), ClickButton.Left, ClickModifiers.None));
        var windows = new TguiWindows { SendAct = (window, action, parameters) => scientistPlayer.Session.UiAct(window, action, parameters), SendClose = window => scientistPlayer.Session.UiClose(window) };
        TguiWindow shop = null;
        for (int t = 0; t < 3 * Second && shop == null; t++)
        {
            w.Run(1);
            windows.Sync(scientistPlayer.Session.Replica.UiWindows, 1280, 720, 1);
            shop = windows.Open.FirstOrDefault(x => x.Interface == "AbductorConsole");
        }
        Assert.NotNull(shop);
        Assert.Contains("Agent Helmet", shop.Content.AllText());
        shop.Context.Act("buy", ("name", "Agent Helmet"));
        w.Run(2 * Second);
        Assert.NotEmpty(In(w, () => Dm.each<obj_item_clothing_head_helmet_abductor>(console.pad.loc.contents).ToList()));
        Assert.Equal(2, In(w, () => (int)Dm.num(console.experiment.credits)));

        // then she takes a gland from the ship's replacement organ storage
        var dispenser = In(w, () => Dm.each<obj_machinery_abductor_gland_dispenser>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_abductor_gland_dispenser))).FirstOrDefault(d => d.z == console.z));
        Assert.NotNull(dispenser);
        Do(w, () => Waiting.NoSleep(scientist.forceMove(Dm.each<turf>(orange(1, dispenser)).First(t => t is turf_open && !Dm.truthy(t.density)))));
        w.Run(Second);
        Assert.True(scientistPlayer.Session.Click(CryoGameplayTests.On(dispenser), ClickButton.Left, ClickModifiers.None));
        TguiWindow glands = null;
        for (int t = 0; t < 3 * Second && glands == null; t++)
        {
            w.Run(1);
            windows.Sync(scientistPlayer.Session.Replica.UiWindows, 1280, 720, 1);
            glands = windows.Open.FirstOrDefault(x => x.Interface == "GlandDispenser");
        }
        Assert.NotNull(glands);
        float stock = In(w, () => Dm.num(dispenser.amounts[1]));
        glands.Context.Act("dispense", ("gland_id", "1"));
        w.Run(2 * Second);
        Assert.Equal(stock - 1, In(w, () => Dm.num(dispenser.amounts[1])));
        // the gland lands on the machine's tile and may be blown a tile or two by the ship's air before it is looked at
        Assert.NotEmpty(In(w, () => Dm.each<turf>(range(3, dispenser)).SelectMany(t => Dm.each<obj_item_organ_heart_gland>(t.contents)).ToList()));
        Assert.DoesNotContain("runtime", w.Err.ToString()[bootErr..]);
    }
}
