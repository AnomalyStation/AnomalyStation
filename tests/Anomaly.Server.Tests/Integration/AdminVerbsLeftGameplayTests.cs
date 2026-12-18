using System.IO;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The later admin verbs through the real server, as a host uses them: the toggles, Possess and Release, the prompts of Make pAI and
/// Create Black Market Item, the round end sound, the full-crew spawner's guard and a gondola pod's mob delivering its cargo.
/// </summary>
public sealed class AdminVerbsLeftGameplayTests : IDisposable
{
    private const int Second = 20;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-adminverbsleft-" + Guid.NewGuid().ToString("N"));

    public AdminVerbsLeftGameplayTests()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "admin_ranks.txt"), "Name = Host\nInclude = EVERYTHING\nExclude =\nEdit = EVERYTHING\n");
        File.WriteAllText(Path.Combine(_folder, "admins.txt"), "Boss = Host\n");
    }

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private ServerConfig Config(int seed) => new()
    {
        Seed = (ulong)seed, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        DevCommands = false, ConfigFile = Path.Combine(_folder, "server.txt"), Lobby = false,
    };

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static client Boss(RealHeadlessWorld w) => In(w, () => (client)GLOB.directory["boss"]);

    // starts the verb as the dynamic invocation does; a prompt keeps it waiting for the player's window
    private static void Invoke(RealHeadlessWorld w, Type verb, params object[] args)
    {
        In(w, () => { Waiting.Detach(SSadmin_verbs.dynamic_invoke_verb(((client)GLOB.directory["boss"]).mob, verb, args)); return 0; });
        w.Run(Second);
    }

    private static UiWindowState Window(RealHeadlessWorld.Player p, string @interface) => p.Session.Replica.UiWindows.Values.FirstOrDefault(v => v.Interface == @interface);

    private static void Submit(RealHeadlessWorld w, RealHeadlessWorld.Player p, string @interface, string entry) => Submit(w, p, @interface, UiValue.Of(entry));

    private static void Submit(RealHeadlessWorld w, RealHeadlessWorld.Player p, string @interface, UiValue entry)
    {
        UiWindowState window = Window(p, @interface);
        Assert.True(window != null, "no " + @interface + " window; open: " + string.Join(", ", p.Session.Replica.UiWindows.Values.Select(v => v.Interface)) + "\n" + w.Err);
        Assert.True(p.Session.UiAct(window.Window, "submit", UiValue.ObjectOf(("entry", entry))));
        w.Run(Second / 2);
    }

    [Fact]
    public void The_toggles_flip_and_the_round_end_sound_is_kept()
    {
        using var w = new RealHeadlessWorld(config: Config(19401));
        w.Join("Boss");
        w.Run(Second);

        bool before = In(w, () => Dm.truthy(SScameras.disable_camera_updates));
        Invoke(w, typeof(datum_admin_verb_pause_camera_updates));
        Assert.Equal(!before, In(w, () => Dm.truthy(SScameras.disable_camera_updates)));
        Invoke(w, typeof(datum_admin_verb_pause_camera_updates));
        Assert.Equal(before, In(w, () => Dm.truthy(SScameras.disable_camera_updates)));

        Invoke(w, typeof(datum_admin_verb_toggle_admin_esp));
        Assert.True(In(w, () => HAS_TRAIT(Boss(w).mob, TRAIT_ADMIN_ESP)));
        Invoke(w, typeof(datum_admin_verb_toggle_admin_esp));
        Assert.False(In(w, () => HAS_TRAIT(Boss(w).mob, TRAIT_ADMIN_ESP)));

        In(w, () => { SSticker.SetRoundEndSound("sound/announcer/default/approachingnewdestiny.ogg"); return 0; });
        Assert.True(In(w, () => Dm.truthy(SSticker.round_end_sound)));
        Assert.True(In(w, () => Dm.truthy(SSticker.round_end_sound_sent)));
        Assert.DoesNotContain("runtime at tick", w.Err.ToString());
    }

    [Fact]
    public void Possess_binds_the_admin_to_an_object_and_Release_lets_go()
    {
        using var w = new RealHeadlessWorld(config: Config(19402));
        w.Join("Boss");
        w.Run(Second);
        var chair = In(w, () => Dm.@new<obj_structure_chair>(get_step(Boss(w).mob, Dm.NORTH)));

        Invoke(w, typeof(datum_admin_verb_possess), chair);
        Assert.NotNull(In(w, () => Boss(w).mob.GetComponent(typeof(datum_component_object_possession))));
        Invoke(w, typeof(datum_admin_verb_release));
        Assert.Null(In(w, () => Boss(w).mob.GetComponent(typeof(datum_component_object_possession))));
    }

    [Fact]
    public void Make_pAI_puts_the_chosen_player_in_a_new_pAI()
    {
        using var w = new RealHeadlessWorld(config: Config(19403));
        RealHeadlessWorld.Player boss = w.Join("Boss");
        RealHeadlessWorld.Player cara = w.Join("Cara");
        w.Run(Second);
        var tile = In(w, () => get_turf(Boss(w).mob));

        Invoke(w, typeof(datum_admin_verb_makepAI), tile);
        Submit(w, boss, "ListInputWindow", In(w, () => ((client)GLOB.directory["cara"]).mob.name));
        Submit(w, cara, "TextInputModal", "Pipsqueak");
        if (Window(boss, "AlertModal") != null)
            Assert.True(boss.Session.UiAct(Window(boss, "AlertModal").Window, "choose", UiValue.ObjectOf(("choice", UiValue.Of("Yes")))));
        w.Run(Second);

        Assert.IsType<mob_living_silicon_pai>(In(w, () => ((client)GLOB.directory["cara"]).mob));
        Assert.Equal("Pipsqueak", In(w, () => ((client)GLOB.directory["cara"]).mob.name));
    }

    [Fact]
    public void Create_Black_Market_Item_lists_the_admin_item_with_its_price_and_stock()
    {
        using var w = new RealHeadlessWorld(config: Config(19404));
        RealHeadlessWorld.Player boss = w.Join("Boss");
        w.Run(Second);
        float before = In(w, () => SSmarket.admin_items_spawned);

        Invoke(w, typeof(datum_admin_verb_new_blackmarket_item), "/obj/item/soap");
        Assert.True(Window(boss, "ListInputWindow") != null, "the path list");
        Submit(w, boss, "ListInputWindow", "ITEM/soap");
        Submit(w, boss, "TextInputModal", "Cursed Soap");
        Submit(w, boss, "TextInputModal", "It slips.");
        Submit(w, boss, "NumberInputModal", UiValue.Of(250));
        Submit(w, boss, "NumberInputModal", UiValue.Of(3));
        Submit(w, boss, "ListInputWindow", BLACKMARKET_CATEGORY_MISC);

        Assert.Equal(before + 1, In(w, () => SSmarket.admin_items_spawned));
    }

    [Fact]
    public void Spawn_Debug_Full_Crew_makes_a_dummy_for_every_crew_job()
    {
        using var w = new RealHeadlessWorld(config: Config(19405));
        RealHeadlessWorld.Player boss = w.Join("Boss");
        w.Run(Second);
        float minds = In(w, () => Dm.length(SSticker.minds));
        // the test room has no observer spawn to dump the dummies on
        In(w, () => Dm.@new<obj_effect_landmark_observer_start>(get_turf(Boss(w).mob)));

        Invoke(w, typeof(datum_admin_verb_spawn_debug_full_crew));
        for (int i = 0; i < 2 && Window(boss, "AlertModal") != null; i++)
        {
            Assert.True(boss.Session.UiAct(Window(boss, "AlertModal").Window, "choose", UiValue.ObjectOf(("choice", UiValue.Of("Yes")))));
            w.Run(Second);
        }
        w.Run(10 * Second);
        Assert.True(In(w, () => Dm.length(SSticker.minds)) > minds + 10, "dummies were made: " + (In(w, () => Dm.length(SSticker.minds)) - minds) + "; open: " + string.Join(", ", boss.Session.Replica.UiWindows.Values.Select(v => v.Interface)) + "\n" + w.Err);
        Assert.DoesNotContain("runtime at tick", w.Err.ToString());
    }

    [Fact]
    public void A_gondola_pod_opens_through_its_mob_and_the_cargo_lands_on_the_floor()
    {
        using var w = new RealHeadlessWorld(config: Config(19406));
        w.Join("Boss");
        w.Run(Second);
        var tile = In(w, () => get_step(get_step(get_turf(Boss(w).mob), Dm.NORTH), Dm.NORTH) as turf);
        var cargo = In(w, () =>
        {
            var pod = Dm.@new<obj_structure_closet_supplypod>(tile, typeof(datum_pod_style_gondola));
            var soap = Dm.@new<obj_item_soap>(pod);
            Waiting.NoSleep(pod.pre_open());
            return soap;
        });
        bool seen = false;
        for (int i = 0; i < 40; i++)
        {
            seen |= In(w, () => Dm.each<mob_living_basic_pet_gondola_gondolapod>(tile.contents).Any());
            w.Run(Second / 2);
        }

        Assert.True(seen, "the pod's mob stood on the tile\n" + w.Err);
        Assert.True(In(w, () => cargo.loc is turf), "cargo in " + In(w, () => cargo.loc) + "; pods " + In(w, () => Dm.each<mob_living_basic_pet_gondola_gondolapod>(tile.contents).Count()) + "\n" + w.Err);
        Assert.DoesNotContain("runtime at tick", w.Err.ToString());
    }
}
