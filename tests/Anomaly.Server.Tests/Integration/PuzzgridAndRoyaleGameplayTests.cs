using System.IO;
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
/// The Puzzgrid smite with its window, the Validate Puzzgrid Config verb, and the rumble royale (implanter, remote, implants, the
/// controller), run on a real server as an admin of the Host rank does.
/// </summary>
public sealed class PuzzgridAndRoyaleGameplayTests : IDisposable
{
    private const int Second = 20;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-puzzgrid-" + Guid.NewGuid().ToString("N"));

    public PuzzgridAndRoyaleGameplayTests()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "admin_ranks.txt"), "Name = Host\nInclude = EVERYTHING\nExclude =\nEdit = EVERYTHING\n");
        File.WriteAllText(Path.Combine(_folder, "admins.txt"), "Boss = Host\n");
        File.WriteAllText(Path.Combine(_folder, "puzzgrids.txt"), string.Join("\n", "[{\"cells\":[\"a1\",\"a2\",\"a3\",\"a4\"],\"description\":\"A\"},{\"cells\":[\"b1\",\"b2\",\"b3\",\"b4\"],\"description\":\"B\"},"
            + "{\"cells\":[\"c1\",\"c2\",\"c3\",\"c4\"],\"description\":\"C\"},{\"cells\":[\"d1\",\"d2\",\"d3\",\"d4\"],\"description\":\"D\"}]"));
    }

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private ServerConfig Config() => new()
    {
        Seed = 19421, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        DevCommands = false, ConfigFile = Path.Combine(_folder, "server.txt"), Lobby = false,
    };

    private static UiWindowState Window(RealHeadlessWorld.Player p, string @interface) => p.Session.Replica.UiWindows.Values.SingleOrDefault(v => v.Interface == @interface);

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static List<ServerText> Listen(RealHeadlessWorld.Player p)
    {
        var chat = new List<ServerText>();
        p.Client.ServerTextReceived += chat.Add;
        return chat;
    }

    private static bool Heard(List<ServerText> chat, string text) => chat.Any(t => t.Html != null && t.Html.Contains(text, StringComparison.Ordinal));

    // the Puzzgrid smite on Pleb with the answers of its two prompts: no time limit, and what happens when they lose
    private static obj_structure_puzzgrid_effect PuzzgridSmite(RealHeadlessWorld w, RealHeadlessWorld.Player boss, mob_living target, string onLoss)
    {
        boss.Session.DevCommand("admin-verb admin_smite Pleb");
        w.Run(Second / 2);
        UiWindowState list = Window(boss, "ListInputWindow");
        Assert.True(boss.Session.UiAct(list.Window, "submit", UiValue.ObjectOf(("entry", UiValue.Of("Puzzgrid")))));
        w.Run(Second / 2);
        UiWindowState number = Window(boss, "NumberInputModal");
        Assert.True(boss.Session.UiAct(number.Window, "submit", UiValue.ObjectOf(("entry", UiValue.Of(0)))));
        w.Run(Second / 2);
        UiWindowState alert = Window(boss, "AlertModal");
        Assert.True(boss.Session.UiAct(alert.Window, "choose", UiValue.ObjectOf(("choice", UiValue.Of(onLoss)))));
        w.Run(Second);
        return In(w, () => target.loc as obj_structure_puzzgrid_effect);
    }

    private static void Pick(RealHeadlessWorld w, datum_component_puzzgrid grid, params string[] answers)
    {
        foreach (string a in answers)
            In(w, () => Waiting.NoSleep(grid.try_select(a)));
    }

    [Fact]
    public void Solving_the_puzzgrid_sets_the_smitten_free()
    {
        using var w = new RealHeadlessWorld(config: Config());
        RealHeadlessWorld.Player boss = w.Join("Boss");
        RealHeadlessWorld.Player pleb = w.Join("Pleb");
        w.Run(4 * Second);
        var plebMob = (mob_living_carbon_human)w.MobOf(pleb);

        obj_structure_puzzgrid_effect effect = PuzzgridSmite(w, boss, plebMob, "New puzzle");
        Assert.NotNull(effect);
        Assert.True(In(w, () => HAS_TRAIT_FROM(plebMob, TRAIT_IMMOBILIZED, "/obj/structure/puzzgrid_effect")));
        var grid = In(w, () => (datum_component_puzzgrid)effect.GetComponent(typeof(datum_component_puzzgrid)));
        Assert.Equal(16, In(w, () => (int)Dm.length(grid.all_answers)));

        // the window is the tgui interface Puzzgrid, with the board of answers
        In(w, () => { Waiting.NoSleep(grid.ui_interact(In2(w, effect))); return 0; });
        w.Run(Second);

        Pick(w, grid, "a1", "a2", "a3", "a4");
        Assert.Equal(1, In(w, () => grid.solved_groups.Count));
        Pick(w, grid, "b1", "b2", "b3", "b4");
        Assert.Equal(2, In(w, () => grid.solved_groups.Count));
        Pick(w, grid, "c1", "c2", "c3", "c4"); // the third solved group wins: the last one is the rest
        w.Run(Second);
        Assert.True(In(w, () => grid.solved_groups.Count) == 3, "solved " + In(w, () => grid.solved_groups.Count));
        Assert.True(In(w, () => QDELETED(grid)), "component alive");
        Assert.True(In(w, () => effect.victim == null), "victim kept, loc " + In(w, () => plebMob.loc));
        Assert.False(In(w, () => HAS_TRAIT_FROM(plebMob, TRAIT_IMMOBILIZED, "/obj/structure/puzzgrid_effect")));
        Assert.NotEqual(effect, In(w, () => plebMob.loc));
    }

    private static mob In2(RealHeadlessWorld w, obj_structure_puzzgrid_effect effect) => In(w, () => effect.victim);

    [Fact]
    public void Running_out_of_lives_gibs_the_smitten_when_asked_to()
    {
        using var w = new RealHeadlessWorld(config: Config());
        RealHeadlessWorld.Player boss = w.Join("Boss");
        RealHeadlessWorld.Player pleb = w.Join("Pleb");
        w.Run(4 * Second);
        var plebMob = (mob_living_carbon_human)w.MobOf(pleb);

        obj_structure_puzzgrid_effect effect = PuzzgridSmite(w, boss, plebMob, "Gib");
        var grid = In(w, () => (datum_component_puzzgrid)effect.GetComponent(typeof(datum_component_puzzgrid)));
        Pick(w, grid, "a1", "a2", "a3", "a4");
        Pick(w, grid, "b1", "b2", "b3", "b4");
        // two groups solved: every wrong group costs a life, and the select cooldown must pass between them
        for (int life = 3; life > 0; life--)
        {
            Assert.Equal(life, In(w, () => (int)grid.lives));
            Pick(w, grid, "c1", "c2", "d1", "d2");
            w.Run(Second);
        }
        Assert.True(In(w, () => plebMob.stat) == DEAD || In(w, () => QDELETED(plebMob)));
    }

    [Fact]
    public void Validate_puzzgrid_config_reports_the_lines_that_are_not_puzzgrids()
    {
        File.AppendAllText(Path.Combine(_folder, "puzzgrids.txt"), "\nnot json at all\n[{\"cells\":[\"x\"]}]\n");
        using var w = new RealHeadlessWorld(config: Config());
        RealHeadlessWorld.Player boss = w.Join("Boss");
        List<ServerText> chat = Listen(boss);
        w.Run(4 * Second);
        boss.Session.DevCommand("admin-verb validate_puzzgrids");
        w.Run(2 * Second);
        Assert.True(Heard(chat, "is not a JSON"));
        Assert.True(Heard(chat, "did not have a 'description' field"));
        Assert.True(Heard(chat, "Validated."));
    }

    [Fact]
    public void The_royale_remote_starts_a_battle_and_the_last_contestant_wins()
    {
        using var w = new RealHeadlessWorld(config: Config());
        RealHeadlessWorld.Player boss = w.Join("Boss");
        RealHeadlessWorld.Player pleb = w.Join("Pleb");
        w.Run(4 * Second);
        var bossMob = (mob_living_carbon_human)w.MobOf(boss);
        var plebMob = (mob_living_carbon_human)w.MobOf(pleb);

        var implanter = In(w, () => Dm.@new<obj_item_royale_implanter>(bossMob.loc));
        var remote = In(w, () => Dm.@new<obj_item_royale_remote>(bossMob.loc));
        In(w, () => { remote.required_contestants = 2; remote.link_implanter(implanter); return 0; });
        Assert.True(In(w, () => Dm.truthy(implanter.linked)));

        // each implants the other; the implant is put in by a timed action
        In(w, () => { Waiting.Detach(implanter.interact_with_atom(plebMob, bossMob, null)); return 0; });
        w.Run(3 * Second);
        In(w, () => { Waiting.Detach(implanter.interact_with_atom(bossMob, plebMob, null)); return 0; });
        w.Run(3 * Second);
        Assert.Equal(2, In(w, () => (int)Dm.length(remote.implanted_implants)));
        var implants = In(w, () => Dm.each<obj_item_implant_explosive_battle_royale>(remote.implanted_implants).ToList());
        In(w, () => { foreach (var i in implants) { i.explosion_devastate = 0; i.explosion_heavy = 0; i.explosion_light = 0; } return 0; });

        In(w, () => { Waiting.Detach(remote.attack_self(bossMob)); return 0; });
        w.Run(Second);
        Assert.Equal(1, In(w, () => (int)Dm.length(GLOB.battle_royale_master.active_battles)));
        Assert.True(In(w, () => implants.All(i => Dm.truthy(i.battle_started))));
        Assert.True(In(w, () => bossMob.mind.has_antag_datum(typeof(datum_antagonist_survivalist_battle_royale)) != null));

        // one contestant dies: the implant goes off after its delay, and the other one is the winner
        In(w, () => { Waiting.NoSleep(plebMob.death()); return 0; });
        w.Run(15 * Second);
        Assert.Equal(0, In(w, () => (int)Dm.length(GLOB.battle_royale_master.active_battles)));
        Assert.True(In(w, () => bossMob.mind.has_antag_datum(typeof(datum_antagonist_survivalist_battle_royale)) == null));
        Assert.NotEqual(DEAD, In(w, () => bossMob.stat));
    }

    [Fact]
    public void A_royale_implant_out_of_its_zone_explodes_its_host()
    {
        using var w = new RealHeadlessWorld(config: Config());
        RealHeadlessWorld.Player boss = w.Join("Boss");
        w.Run(4 * Second);
        var bossMob = (mob_living_carbon_human)w.MobOf(boss);

        var implant = In(w, () => Dm.@new<obj_item_implant_explosive_battle_royale>());
        Assert.True(In(w, () => Dm.truthy(Waiting.NoSleep(implant.implant(bossMob, null)))));
        In(w, () => { Waiting.NoSleep(implant.start_battle("Medical Bay", Dm.list(typeof(area_station_medical)))); implant.limit_areas(); return 0; });
        w.Run(2 * Second);
        Assert.False(In(w, () => Dm.truthy(implant.has_exploded)));
        w.Run(6 * Second);
        Assert.True(In(w, () => Dm.truthy(implant.has_exploded)));
    }
}
