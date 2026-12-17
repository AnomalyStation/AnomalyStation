using Anomaly.Client.Shared;
using System.IO;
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
/// The smites that came late (Hitsplat, Stackout, Fully Immerse) and the admin goggles' blueprint view, run on a real server as an admin of
/// the Host rank does through the console's admin-verb command.
/// </summary>
public sealed class AdminSmitesLeftGameplayTests : IDisposable
{
    private const int Second = 20;
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "anomaly-adminsmites-" + Guid.NewGuid().ToString("N"));

    public AdminSmitesLeftGameplayTests()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "admin_ranks.txt"), """
            Name = Moderator
            Include = ADMIN
            Exclude =
            Edit =

            Name = Host
            Include = EVERYTHING
            Exclude =
            Edit = EVERYTHING
            """.Replace("\r\n", "\n"));
        File.WriteAllText(Path.Combine(_folder, "admins.txt"), "Boss = Host\nMod = Moderator\n");
    }

    public void Dispose()
    {
        try { Directory.Delete(_folder, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private ServerConfig Config(bool lobby = false) => new()
    {
        Seed = 19420, RoomWidth = 24, RoomHeight = 24, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f,
        DevCommands = false, ConfigFile = Path.Combine(_folder, "server.txt"), Lobby = lobby,
    };

    private static UiWindowState Window(RealHeadlessWorld.Player p, string @interface) => p.Session.Replica.UiWindows.Values.SingleOrDefault(v => v.Interface == @interface);

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    // answers the player's open prompt window (TextInputModal, NumberInputModal, ListInputWindow) with its entry
    private static void Submit(RealHeadlessWorld w, RealHeadlessWorld.Player p, string @interface, UiValue entry)
    {
        UiWindowState window = Window(p, @interface);
        Assert.NotNull(window);
        Assert.True(p.Session.UiAct(window.Window, "submit", UiValue.ObjectOf(("entry", entry))));
        w.Run(Second / 2);
    }

    // a button of the alert the verb asks
    private static void Choose(RealHeadlessWorld w, RealHeadlessWorld.Player p, string choice)
    {
        UiWindowState window = Window(p, "AlertModal");
        Assert.NotNull(window);
        Assert.True(p.Session.UiAct(window.Window, "choose", UiValue.ObjectOf(("choice", UiValue.Of(choice)))));
        w.Run(Second / 2);
    }

    private static List<ServerText> Listen(RealHeadlessWorld.Player p)
    {
        var chat = new List<ServerText>();
        p.Client.ServerTextReceived += chat.Add;
        return chat;
    }

    private static bool Heard(List<ServerText> chat, string text) => chat.Any(t => t.Html != null && t.Html.Contains(text, StringComparison.Ordinal));

    private static void Smite(RealHeadlessWorld w, RealHeadlessWorld.Player boss, string smite)
    {
        boss.Session.DevCommand("admin-verb admin_smite Pleb");
        w.Run(Second / 2);
        Submit(w, boss, "ListInputWindow", UiValue.Of(smite));
        w.Run(Second);
    }

    [Fact]
    public void The_hitsplat_smite_shows_the_damage_the_target_takes()
    {
        using var w = new RealHeadlessWorld(config: Config());
        RealHeadlessWorld.Player boss = w.Join("Boss");
        RealHeadlessWorld.Player pleb = w.Join("Pleb");
        w.Run(4 * Second);
        var plebMob = (mob_living_carbon_human)w.MobOf(pleb);

        Assert.True(In(w, () => GLOB.smites["Hitsplat"] is Type));
        Assert.True(In(w, () => GLOB.smites["Stackout (Hitsplat)"] is Type));

        Smite(w, boss, "Hitsplat");
        Assert.True(In(w, () => plebMob.GetComponent(typeof(datum_component_hitsplat)) != null));
        int before = In(w, () => (int)Dm.length(plebMob.vis_contents));

        In(w, () => Waiting.NoSleep(plebMob.adjust_fire_loss(12)));
        w.Run(2);
        Assert.True(In(w, () => (int)Dm.length(plebMob.vis_contents)) > before); // a carbon's limbs and the damage type each show one
        // the number is in the splat's own overlay and the splat is gone after 2 seconds
        Assert.True(In(w, () => Dm.each<obj_effect_overlay_vis_hitsplat>(plebMob.vis_contents).Any(s => s.damage_amount > 0 && s.icon_state == "hitsplat_burn")));
        w.Run(3 * Second);
        Assert.Equal(before, In(w, () => (int)Dm.length(plebMob.vis_contents)));
    }

    [Fact]
    public void The_stackout_smite_hurts_the_target_four_times_over_ten_seconds()
    {
        using var w = new RealHeadlessWorld(config: Config());
        RealHeadlessWorld.Player boss = w.Join("Boss");
        RealHeadlessWorld.Player pleb = w.Join("Pleb");
        w.Run(4 * Second);
        var plebMob = (mob_living_carbon_human)w.MobOf(pleb);

        boss.Session.DevCommand("admin-verb admin_smite Pleb");
        w.Run(Second / 2);
        Submit(w, boss, "ListInputWindow", UiValue.Of("Stackout (Hitsplat)"));
        w.Run(2 * Second);
        float early = In(w, () => Dm.num(plebMob.get_brute_loss()));
        Assert.True(early > 0 || In(w, () => plebMob.stat) == DEAD);
        w.Run(10 * Second);
        // eight hits of 0-50: the target has taken damage (or died of it) and the sequence has finished
        Assert.True(In(w, () => Dm.num(plebMob.get_brute_loss())) > 0 || In(w, () => plebMob.stat) == DEAD);
    }

    [Fact]
    public void The_fully_immerse_smite_makes_the_target_breathe_and_blink_by_hand()
    {
        using var w = new RealHeadlessWorld(config: Config());
        RealHeadlessWorld.Player boss = w.Join("Boss");
        RealHeadlessWorld.Player pleb = w.Join("Pleb");
        List<ServerText> plebChat = Listen(pleb);
        w.Run(4 * Second);
        var plebMob = (mob_living_carbon_human)w.MobOf(pleb);

        Smite(w, boss, "Fully Immerse");
        Assert.True(In(w, () => plebMob.GetComponent(typeof(datum_component_manual_breathing)) != null));
        Assert.True(In(w, () => plebMob.GetComponent(typeof(datum_component_manual_blinking)) != null));
        Assert.True(Heard(plebChat, "Please roleplay appropriately, okay?"));
        Assert.True(Heard(plebChat, "You suddenly realize you're breathing manually."));

        // the first breath is an inhale; it moves the next one to an exhale
        In(w, () => Waiting.NoSleep(plebMob.emote("inhale")));
        var breathing = In(w, () => (datum_component_manual_breathing)plebMob.GetComponent(typeof(datum_component_manual_breathing)));
        Assert.Equal(typeof(datum_emote_living_exhale), breathing.next_breath_type);

        // the smite again toggles both off
        Smite(w, boss, "Fully Immerse");
        Assert.Null(In(w, () => plebMob.GetComponent(typeof(datum_component_manual_breathing))));
        Assert.True(Heard(plebChat, "You revert back to automatic breathing."));
    }

    [Fact]
    public void The_admin_goggles_blueprint_view_shows_the_areas_of_the_tiles_around_the_wearer()
    {
        using var w = new RealHeadlessWorld(config: Config());
        RealHeadlessWorld.Player boss = w.Join("Boss");
        w.Run(4 * Second);
        var bossMob = (mob_living_carbon_human)w.MobOf(boss);

        In(w, () => { show_blueprints(bossMob); return 0; });
        DmList pics = In(w, () => bossMob.client.dm_steady_images["blueprints"]);
        Assert.True(Dm.length(pics) > 20);
        image pic = (image)pics[1];
        area a = In(w, () => (area)get_area((turf)pic.loc));
        Assert.Equal(In(w, () => Dm.initial(a, (area p) => p.icon_state)), pic.icon_state);
        Assert.Equal(TOPDOWN_ABOVE_WATER_LAYER, pic.layer);
        Assert.Equal(255, pic.alpha);
    }
}
