using System.IO;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Dynamic's Nations on MetaStation through the real server: the host queues it from the Dynamic panel in the lobby and starts the
/// round; she joins as a station engineer, so she is a separatist of her department's nation and its window opens with the nation's
/// name; Bob, an assistant, stays out. The assistants' department is not one of SSjob's (tg files their job under the undefined
/// department), and a nation of the assistants is still made from their job.
/// </summary>
public sealed class NationsGameplayTests
{
    [MetaServerFact]
    public void The_host_queues_Nations_and_starts_the_round_as_a_separatist_engineer()
    {
        var folder = Directory.CreateTempSubdirectory("anomaly-nations-");
        try
        {
            RunRound(folder.FullName);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private static void RunRound(string folder)
    {
        var config = new ServerConfig
        {
            Lobby = true, OpenJobs = true, Map = "metastation", MapsFolder = MetaServer.Folder(), Seed = 19254,
            ConfigFile = Path.Combine(folder, "server.txt"), PlayerSavesFolder = Path.Combine(folder, "saves"),
            Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        };
        Directory.CreateDirectory(config.PlayerSavesFolder);
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19254, TimeoutSteps = 60000 }, config, strict: false);
        T In<T>(Func<T> get) { using (w.World.Enter()) return get(); }
        for (int i = 0; i < 200 && In(() => SSticker.current_state) < Defines.GAME_STATE_PREGAME; i++)
            w.Run(1);
        var host = w.Join("Alice");
        var crew = w.Join("Bob");
        TguiWindows WindowsOf(RealHeadlessWorld.Player p) => new() { SendAct = (id, act, args) => p.Session.UiAct(id, act, args), SendClose = id => p.Session.UiClose(id) };
        var hostWindows = WindowsOf(host);
        TguiWindow Window(TguiWindows windows, RealHeadlessWorld.Player p, string name)
        {
            windows.Sync(p.Session.Replica.UiWindows, 1280, 720, 1);
            return windows.Open.Single(ui => ui.Interface == name);
        }

        // the host wants the engineer's job; Bob wants none and gets tg's overflow role, the assistant
        Window(hostWindows, host, Limits.LobbyUiInterface).Context.Act("character_setup");
        w.Run(10);
        Window(hostWindows, host, "PreferencesMenu").Context.Act("set_job_preference", ("job", "Station Engineer"), ("level", Defines.JP_HIGH));
        w.Run(10);
        host.Session.UiClose(Window(hostWindows, host, "PreferencesMenu").Index);
        w.Run(10);
        foreach (var player in new[] { host, crew })
        {
            var lobby = player.Session.Replica.UiWindows.Values.Single(x => x.Interface == Limits.LobbyUiInterface);
            player.Session.UiAct(lobby.Window, "ready_toggle", UiValue.ObjectOf());
        }
        w.Run(10);

        host.Session.DevCommand("dynamic-panel");
        w.Run(10);
        var panel = Window(hostWindows, host, "DynamicAdmin");
        var nations = panel.Context.Data.Obj("all_rulesets").Single(pair => pair.Key == "roundstart").Value.Items.Single(rule => rule.Str("id") == "Nations");
        panel.Context.Act("add_queued_ruleset", ("ruleset_type", nations.Str("typepath")));
        w.Run(10);
        Assert.IsType<datum_dynamic_ruleset_roundstart_nations>(In(() => SSdynamic.queued_rulesets[1]));
        host.Session.UiClose(panel.Index);
        host.Session.DevCommand("startnow");
        for (int i = 0; i < 1800 && !host.Session.Replica.UiWindows.Values.Any(v => v.Interface == "AntagInfoSeparatist"); i += 5)
            w.Run(5);

        var engineer = Assert.IsAssignableFrom<mob_living_carbon_human>(w.MobOf(host));
        var assistant = Assert.IsAssignableFrom<mob_living_carbon_human>(w.MobOf(crew));
        Assert.IsType<datum_job_station_engineer>(engineer.mind.assigned_role);
        Assert.IsType<datum_job_assistant>(assistant.mind.assigned_role);
        var separatist = In(() => engineer.mind.has_antag_datum(typeof(datum_antagonist_separatist)) as datum_antagonist_separatist);
        Assert.NotNull(separatist);
        Assert.IsType<datum_job_department_engineering>(separatist.nation.department);
        Assert.Null(In(() => assistant.mind.has_antag_datum(typeof(datum_antagonist_separatist))));
        Assert.Equal(typeof(datum_ai_laws_united_nations), In(() => GLOB.round_default_lawset));
        Assert.All(In(() => Dm.each(SSdynamic.rulesets_to_spawn).Select(category => Dm.num(SSdynamic.rulesets_to_spawn[category])).ToList()), n => Assert.Equal(0f, n));

        string nation = Dm.str(separatist.nation.name);
        var info = Window(hostWindows, host, "AntagInfoSeparatist");
        Assert.Equal(nation, info.Context.Data.Str("nation"));
        Assert.Contains(info.Content.Walk(), n => n.Text == $"You are the Separatist for a free {nation}!");
        Assert.DoesNotContain(crew.Session.Replica.UiWindows.Values, ui => ui.Interface == "AntagInfoSeparatist");

        // the assistants' nation (the Department Revolt's random pick can make it): SSjob holds no assistants' department
        Assert.Null(In(() => SSjob.get_department_type(typeof(datum_job_department_assistant))));
        In(() => { Waiting.Detach(create_separatist_nation(typeof(datum_job_department_assistant), notify_admins: 0)); return 0; });
        w.Run(20);
        var revolted = In(() => assistant.mind.has_antag_datum(typeof(datum_antagonist_separatist)) as datum_antagonist_separatist);
        Assert.NotNull(revolted);
        Assert.Matches("^The [a-z ]+ of [A-Z][a-z]+$", Dm.str(revolted.nation.name));
        Assert.Same(separatist, In(() => engineer.mind.has_antag_datum(typeof(datum_antagonist_separatist))));
        Assert.Contains(crew.Session.Replica.UiWindows.Values, ui => ui.Interface == "AntagInfoSeparatist");
    }
}
