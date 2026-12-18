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
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The giant spiders on MetaStation through the real server: the host executes Dynamic's "Spiders" midround ruleset from the Dynamic
/// panel; it lays broodmother egg clusters in dark maintenance, nearly ripe (dynamic_ruleset_midround.dm:43); the ghosts are told
/// they are ready to hatch, and a ghost's click on a cluster hatches it into a broodmother spiderling, a spider antagonist with the
/// eggs' directive, which its own client now plays.
/// </summary>
public class SpidersGameplayTests
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void Do(RealHeadlessWorld w, Action f)
    {
        using (w.World.Enter())
            f();
    }

    [MetaServerFact]
    public void On_MetaStation_the_host_executes_Spiders_and_a_ghost_hatches_from_the_broodmother_eggs()
    {
        var folder = Directory.CreateTempSubdirectory("anomaly-spiders-");
        try
        {
            Hatch(folder.FullName);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private static void Hatch(string folder)
    {
        // a local player holds the !localhost! admin rank, as with the lobby (the Dynamic panel is R_ADMIN)
        var config = new ServerConfig
        {
            Seed = 19840, Console = false, StatusEveryTicks = 100000, Map = "metastation", MapsFolder = MetaServer.Folder(), MoveSpeedScale = 1f, LocalAdmin = true,
            ConfigFile = Path.Combine(folder, "server.txt"), PlayerSavesFolder = Path.Combine(folder, "saves"),
        };
        Directory.CreateDirectory(config.PlayerSavesFolder);
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19840, TimeoutSteps = 60000 }, config, strict: false);
        RealHeadlessWorld.Player host = w.Join("Host");
        RealHeadlessWorld.Player hatchling = w.Join("Hatchling");
        mob_living hatchlingBody = w.MobOf(hatchling);
        var chat = new List<string>();
        hatchling.Client.ServerTextReceived += t => chat.Add(t.Html);
        w.Run(4 * Second);
        Do(w, () => hatchlingBody.ghostize(Dm.FALSE));
        w.Run(Second);
        var ghost = In(w, () => Dm.each<mob_dead_observer>(Dm.world).Single(g => g.client != null && g.ckey == "hatchling"));

        // the host's Dynamic panel: Execute on the midround "Spiders"
        var windows = new TguiWindows { SendAct = (id, act, args) => host.Session.UiAct(id, act, args), SendClose = id => host.Session.UiClose(id) };
        host.Session.DevCommand("dynamic-panel");
        w.Run(10);
        windows.Sync(host.Session.Replica.UiWindows, 1280, 720, 1);
        var panel = windows.Open.Single(ui => ui.Interface == "DynamicAdmin");
        var spiders = panel.Context.Data.Obj("all_rulesets").Single(pair => pair.Key == "heavy_midround").Value.Items.Single(rule => rule.Str("id") == "Spiders");
        panel.Context.Act("execute_ruleset", ("ruleset_type", spiders.Str("typepath")));
        w.Run(2 * Second);

        List<obj_effect_mob_spawn_ghost_role_spider_midwife> eggs = In(w, () => Dm.each<obj_effect_mob_spawn_ghost_role_spider_midwife>(Dm.world).ToList());
        Assert.NotEmpty(eggs);
        Assert.All(eggs, e => Assert.True(In(w, () => get_area(e) is area_station_maintenance), "an egg cluster outside maintenance"));
        for (int i = 0; i < 10 && !In(w, () => eggs.All(e => Dm.truthy(e.ready))); i++)
            w.Run(Second); // SSobj's next fires
        Assert.True(In(w, () => eggs.All(e => Dm.truthy(e.ready))), $"the eggs are ripe: {string.Join(", ", eggs.Select(e => e.amount_grown))}");
        Assert.Contains(chat, h => h.Contains("is ready to hatch!", StringComparison.Ordinal));

        // the ghost floats to the first cluster and clicks it
        obj_structure_spider_eggcluster cluster = eggs[0].egg;
        Do(w, () => Waiting.NoSleep(ghost.forceMove(get_turf(cluster))));
        w.Run(Second);
        Assert.True(hatchling.Session.Replica.TryGet(cluster.dm_id, out _), "the ghost's client draws the egg cluster");
        Assert.True(hatchling.Session.Click(new ClickTarget(TargetKind.Entity, cluster.dm_id, 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));
        w.Run(2 * Second);

        var spider = In(w, () => Dm.each<mob_living_basic_spider_growing_spiderling_midwife>(Dm.world).SingleOrDefault(s => s.ckey == "hatchling"));
        Assert.NotNull(spider);
        Assert.True(In(w, () => Dm.truthy(spider.mind.has_antag_datum(typeof(datum_antagonist_spider)))));
        Assert.Equal("Ensure the survival of the spider species and overtake whatever structure you find yourself in.", spider.directive);
        Assert.True(In(w, () => QDELETED(cluster)));
        Assert.True(hatchling.Session.Replica.TryGet(spider.dm_id, out _), "the client plays the spiderling");
    }
}
