using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Emissives;

/// <summary>
/// The station machines' and displays' emissive overlays: a powered machine carries tg's emissive twin of its lit screen or
/// light, and an airlock's or a cracked newscaster's blockers cut the glow under them.
/// </summary>
public class StationMachineEmissiveTests
{
    private const int Y = 2;

    private static float[] Matrix(object color) => Dm.each(color as DmList).Select(Dm.num).ToArray();

    private static readonly float[] BlockRow = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0 };

    private static List<DmAppearance> OnEmissivePlane(AudioRoom r, atom a) => r.In(() =>
        Dm.each(a.overlays).OfType<DmAppearance>().Where(m => m.plane == EMISSIVE_PLANE).ToList());

    private static List<string> Glows(AudioRoom r, atom a) => r.In(() =>
        OnEmissivePlane(r, a).Where(m => !Matrix(m.color).SequenceEqual(BlockRow)).Select(m => m.icon_state).ToList());

    private static List<string> Blocks(AudioRoom r, atom a) => r.In(() =>
        OnEmissivePlane(r, a).Where(m => Matrix(m.color).SequenceEqual(BlockRow)).Select(m => m.icon_state).ToList());

    private static AudioRoom PoweredRoom(ulong seed, Action<World> things) => new(16, 6, seed: seed, mapExtras: w =>
    {
        ((area)GLOB.areas_by_type[typeof(area_misc_testroom)]).requires_power = TRUE;
        Dm.@new<obj_machinery_power_apc_auto_name_directional_south>(locate(1, Y, 1));
        things(w);
    });

    [Fact]
    public void ComputersDoorsAndAlarmsCarryTheirGlow()
    {
        obj_machinery_computer_crew computer = null;
        obj_machinery_door_airlock_public airlock = null;
        obj_machinery_door_firedoor firelock = null;
        obj_machinery_firealarm alarm = null;
        obj_machinery_camera camera = null;
        obj_machinery_turretid turrets = null;
        var r = PoweredRoom(21020, w =>
        {
            computer = Dm.@new<obj_machinery_computer_crew>(locate(3, 4, 1));
            airlock = Dm.@new<obj_machinery_door_airlock_public>(locate(5, 4, 1));
            firelock = Dm.@new<obj_machinery_door_firedoor>(locate(7, 4, 1));
            alarm = Dm.@new<obj_machinery_firealarm_directional_south>(locate(3, Y, 1));
            camera = Dm.@new<obj_machinery_camera_directional_south>(locate(5, Y, 1));
            turrets = Dm.@new<obj_machinery_turretid>(locate(9, 4, 1));
        });
        r.Step(10);

        // _computer.dm:85: the screen's own state glows
        Assert.Equal(r.In(() => computer.icon_screen), Assert.Single(Glows(r, computer)));

        // airlock.dm:592-624: each layer of the door has a twin on the emissive plane, a blocker but for the lights and sparks
        List<string> blocks = Blocks(r, airlock);
        Assert.Contains("closed", blocks);
        Assert.All(Glows(r, airlock), s => Assert.True(s.StartsWith("lights_") || s.StartsWith("sparks"), s));

        // firedoor.dm:662: the hazard lights glow while an alarm is up
        Assert.Empty(Glows(r, firelock));
        r.In(() => { firelock.alarm_type = FIRELOCK_ALARM_TYPE_GENERIC; firelock.update_appearance(); });
        Assert.Equal(FIRELOCK_ALARM_TYPE_GENERIC, Assert.Single(Glows(r, firelock)));

        // firealarm.dm:187, camera.dm:357, turret_control.dm:72
        Assert.Equal("fire_level_e", Assert.Single(Glows(r, alarm)));
        Assert.Equal(r.In(() => Dm.text("[]_on", camera.base_icon_state)), Assert.Single(Glows(r, camera)));
        Assert.Contains("emissive_screen", Glows(r, turrets));

        // without power the screens go dark
        r.In(() =>
        {
            Waiting.NoSleep(computer.set_machine_stat(Dm.bitor(computer.machine_stat, NOPOWER)));
            computer.update_appearance();
        });
        Assert.Empty(Glows(r, computer));
        Assert.Empty(r.Room.RuntimeText);
    }

    [Fact]
    public void DisplaysGlowAndACrackBlocksTheGlowUnderIt()
    {
        obj_machinery_newscaster news = null;
        obj_machinery_incident_display_delam_directional_south delam = null;
        obj_machinery_requests_console requests = null;
        var r = PoweredRoom(21021, w =>
        {
            news = Dm.@new<obj_machinery_newscaster_directional_south>(locate(3, Y, 1));
            delam = Dm.@new<obj_machinery_incident_display_delam_directional_south>(locate(5, Y, 1));
            requests = Dm.@new<obj_machinery_requests_console_directional_south>(locate(7, Y, 1));
        });
        r.Step(10);

        Assert.Equal(r.In(() => Dm.text("[]_normal", news.base_icon_state)), Assert.Single(Glows(r, news)));
        Assert.Empty(Blocks(r, news));
        // newscaster_machine.dm:117-125: a cracked screen's crack blocks the glow under it
        r.In(() =>
        {
            news.atom_integrity = Dm.num(news.max_integrity) * 0.6f;
            news.update_appearance();
        });
        Assert.Equal("crack1", Assert.Single(Blocks(r, news)));

        // incident_display.dm:277-323: the backlight at DISPLAY_BASE_ALPHA, the overlay, two digits and the trend at DISPLAY_PIXEL_ALPHA
        // past its advert (incident_display.dm:279) the display shows its count
        r.In(() => { delam.active_advert = 0; delam.update_appearance(); });
        List<DmAppearance> display = OnEmissivePlane(r, delam);
        Assert.Contains(display, m => m.icon_state == "display_emissive" && Math.Abs(Matrix(m.color)[16] - 64f / 255f) < 1e-4f);
        Assert.Contains(display, m => m.icon_state == "overlay_delam");
        Assert.Equal(2, display.Count(m => m.icon_state.StartsWith("num_")));

        // requests_console.dm:101: the screen of the message priority
        Assert.Equal(r.In(() => Dm.text("[]0", requests.base_icon_state)), Assert.Single(Glows(r, requests)));
        Assert.Empty(r.Room.RuntimeText);
    }

    [Fact]
    public void ServiceMachinesGlowWhilePowered()
    {
        obj_machinery_vending_medical vendor = null;
        obj_machinery_hydroponics_constructable tray = null;
        obj_machinery_biogenerator biogenerator = null;
        obj_machinery_chem_master chemMaster = null;
        obj_machinery_microwave microwave = null;
        obj_machinery_smartfridge fridge = null;
        obj_machinery_gibber gibber = null;
        obj_machinery_vatgrower vat = null;
        var r = PoweredRoom(21022, w =>
        {
            vendor = Dm.@new<obj_machinery_vending_medical>(locate(2, 4, 1));
            tray = Dm.@new<obj_machinery_hydroponics_constructable>(locate(4, 4, 1));
            biogenerator = Dm.@new<obj_machinery_biogenerator>(locate(6, 4, 1));
            chemMaster = Dm.@new<obj_machinery_chem_master>(locate(8, 4, 1));
            microwave = Dm.@new<obj_machinery_microwave>(locate(10, 4, 1));
            fridge = Dm.@new<obj_machinery_smartfridge>(locate(12, 4, 1));
            gibber = Dm.@new<obj_machinery_gibber>(locate(14, 4, 1));
            vat = Dm.@new<obj_machinery_vatgrower>(locate(14, 2, 1));
        });
        r.Step(10);

        Assert.Equal(r.In(() => vendor.light_mask), Assert.Single(Glows(r, vendor))); // _vending.dm:401
        Assert.Contains(r.In(() => Dm.text("[]_o_screen", biogenerator.icon_state)), Glows(r, biogenerator)); // biogenerator.dm:194
        Assert.Contains(r.In(() => Dm.text("[]_overlay_lightmask", chemMaster.base_icon_state)), Glows(r, chemMaster)); // chem_master.dm:127
        Assert.Contains(Glows(r, microwave), s => s.StartsWith("emissive_")); // microwave.dm:278
        Assert.Contains(r.In(() => Dm.text("[]-light-mask", fridge.base_icon_state)), Glows(r, fridge)); // smartfridge.dm:256
        Assert.Equal("grinder_empty", Assert.Single(Glows(r, gibber))); // gibber.dm:68
        Assert.Contains(r.In(() => Dm.text("[]_glow", vat.icon_state)), Glows(r, vat)); // vatgrower.dm:140

        // hydroponics.dm:494: the auto-grow ring glows
        r.In(() => { tray.set_self_sustaining(TRUE); });
        Assert.Contains(r.In(() => tray.self_sustaining_overlay_icon_state), Glows(r, tray));

        // a broken vendor's light goes out
        r.In(() =>
        {
            Waiting.NoSleep(vendor.set_machine_stat(Dm.bitor(vendor.machine_stat, BROKEN)));
            vendor.update_appearance();
        });
        Assert.Empty(Glows(r, vendor));
        Assert.Empty(r.Room.RuntimeText);
    }
}
