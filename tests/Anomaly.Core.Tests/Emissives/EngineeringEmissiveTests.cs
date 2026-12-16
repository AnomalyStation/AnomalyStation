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
/// The emissive twins of the engineering, atmospherics, power and transport machines: each lit part of the sprite has a copy
/// on EMISSIVE_PLANE, which the client turns into the mask of the pixels that stay lit in the dark.
/// </summary>
public class EngineeringEmissiveTests
{
    // an atom's overlays list holds frozen appearances (DmAppearance), as BYOND's does
    private static List<DmAppearance> OnEmissivePlane(AudioRoom r, atom a) => r.In(() =>
        Dm.each(a.overlays).OfType<DmAppearance>().Where(m => m.plane == EMISSIVE_PLANE).ToList());

    // a blocker's matrix keeps only the alpha (__DEFINES/lighting.dm:114): its three channel slots are 0
    private static bool IsBlocker(DmAppearance m) => m.color is DmList c && Dm.num(c[17]) == 0 && Dm.num(c[18]) == 0 && Dm.num(c[19]) == 0;

    private static List<string> Lit(AudioRoom r, atom a) => OnEmissivePlane(r, a).Where(m => !IsBlocker(m)).Select(m => m.icon_state).ToList();

    [Fact]
    public void TheEngineRoomMachinesCarryTheirEmissiveTwins()
    {
        obj_machinery_power_smes smes = null;
        obj_machinery_power_emitter emitter = null;
        obj_machinery_space_heater heater = null;
        obj_machinery_airalarm alarm = null;
        obj_machinery_power_supermatter_crystal_engine crystal = null;
        var r = new AudioRoom(12, 6, seed: 21040, mapExtras: w =>
        {
            smes = Dm.@new<obj_machinery_power_smes>(locate(2, 3, 1));
            emitter = Dm.@new<obj_machinery_power_emitter>(locate(4, 3, 1));
            heater = Dm.@new<obj_machinery_space_heater>(locate(6, 3, 1));
            alarm = Dm.@new<obj_machinery_airalarm_directional_south>(locate(8, 2, 1));
            crystal = Dm.@new<obj_machinery_power_supermatter_crystal_engine>(locate(10, 3, 1));
        });
        r.Step(5);

        // the SMES's light mask (smes.dm:153; one without a terminal is broken, so it is mended here) and the supermatter's (supermatter.dm:531)
        r.In(() => { smes.panel_open = FALSE; Waiting.NoSleep(smes.set_machine_stat(0)); smes.update_appearance(); });
        Assert.Contains("smes-emissive", Lit(r, smes));
        Assert.Contains("sm-emissive", Lit(r, crystal));
        // the air alarm's screen (_air_alarm.dm:570): the emissive twin of the visible state
        string screen = Assert.Single(Lit(r, alarm));
        Assert.StartsWith("alarm", screen);

        // the emitter glows only while it fires (emitter.dm:161)
        Assert.Empty(Lit(r, emitter));
        r.In(() => { emitter.active = TRUE; emitter.update_appearance(); });
        Assert.Equal("emitter_overlay", Assert.Single(Lit(r, emitter)));

        // the space heater (spaceheater.dm:119-126): its mode's emissive while on, the open panel's blocker
        r.In(() => { heater.on = TRUE; heater.panel_open = TRUE; heater.update_appearance(); });
        string mode = r.In(() => Dm.text("[]-[]-emissive", heater.base_icon_state, heater.mode));
        Assert.Equal(mode, Assert.Single(Lit(r, heater)));
        DmAppearance block = Assert.Single(OnEmissivePlane(r, heater), IsBlocker);
        Assert.Equal(r.In(() => Dm.text("[]-open", heater.base_icon_state)), block.icon_state);
        Assert.Empty(r.Room.RuntimeText);
    }

    [Fact]
    public void TheManufacturingArrowsHaveEmissiveCopies()
    {
        obj_machinery_power_manufacturing_smelter smelter = null;
        var r = new AudioRoom(6, 6, seed: 21041, mapExtras: w =>
            smelter = Dm.@new<obj_machinery_power_manufacturing_smelter>(locate(3, 3, 1)));
        r.Step(2);
        r.In(() =>
        {
            // _manufacturing.dm:68-81: the arrow and its emissive copy at the same offsets
            var arrows = (DmList)smelter.generate_io_overlays(NORTH, COLOR_ORANGE);
            Assert.Equal(2, arrows.Count);
            var arrow = (image)arrows[1];
            var glow = (mutable_appearance)arrows[2];
            Assert.Equal(EMISSIVE_PLANE, glow.plane);
            Assert.Equal(arrow.icon_state, glow.icon_state);
            Assert.Equal(arrow.pixel_z, glow.pixel_z);
            Assert.Equal(32f, glow.pixel_z);
        });
        Assert.Empty(r.Room.RuntimeText);
    }
}
