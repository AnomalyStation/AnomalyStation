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
/// tg's emissive helpers (__HELPERS/lighting.dm) and the first sites that use them: the APC's indicator lights, the lamp,
/// the light switch and the button. An emissive is a copy of an icon state on EMISSIVE_PLANE whose colour matrix writes its
/// strength into one channel; the client turns it into the mask of the pixels that stay lit in the dark.
/// </summary>
public class EmissiveAppearanceTests
{
    private const int ApcX = 3, ApcY = 2, LampX = 5, SwitchX = 7, ButtonX = 9;

    private static float[] Matrix(object color) => Dm.each(color as DmList).Select(Dm.num).ToArray();

    private static float[] Row(float r, float g, float b, float a) =>
        new float[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, a, r, g, b, 0 };

    // an atom's overlays list holds frozen appearances (DmAppearance), as BYOND's does
    private static List<DmAppearance> Emissives(AudioRoom r, atom a) => r.In(() =>
        Dm.each(a.overlays).OfType<DmAppearance>().Where(m => m.plane == EMISSIVE_PLANE).ToList());

    private static List<string> States(AudioRoom r, atom a) => r.In(() => Dm.each(a.overlays).Select(o => o switch
    {
        string t => t,
        mutable_appearance m => m.icon_state,
        DmAppearance d => d.icon_state,
        _ => null,
    }).Where(s => s != null).ToList());

    [Fact]
    public void EmissiveAppearanceTakesTheEmissivePlaneFlagsAndTheMatrixOfEachEffectType()
    {
        var r = new AudioRoom(6, 6, seed: 21000);
        r.In(() =>
        {
            var spokesman = Dm.@new<obj_item_stack_rods>(locate(2, 2, 1));
            var bloom = (mutable_appearance)emissive_appearance("icons/obj/machines/wallmounts.dmi", "apcox-1", spokesman);
            Assert.Equal(EMISSIVE_PLANE, bloom.plane);
            Assert.Equal(FLOAT_LAYER, bloom.layer);
            Assert.Equal(255f, bloom.alpha);
            Assert.Equal(EMISSIVE_APPEARANCE_FLAGS, (int)bloom.appearance_flags & EMISSIVE_APPEARANCE_FLAGS);
            Assert.Equal(Row(1, 0, 0, 1), Matrix(bloom.color)); // red: bloom (__DEFINES/lighting.dm:88)
            Assert.Same(GLOB.emissive_color, bloom.color);

            var noBloom = (mutable_appearance)emissive_appearance("i.dmi", "s", spokesman, effect_type: EMISSIVE_NO_BLOOM);
            Assert.Equal(Row(0, 1, 0, 1), Matrix(noBloom.color)); // green: no bloom
            var specular = (mutable_appearance)emissive_appearance("i.dmi", "s", spokesman, effect_type: EMISSIVE_SPECULAR);
            Assert.Equal(Row(0, 0, 1, 1), Matrix(specular.color)); // blue: specular

            // a fainter emissive keeps the overlay's alpha at 255 and scales its channel instead (lighting.dm:17-24)
            var faint = (mutable_appearance)emissive_appearance("i.dmi", "s", spokesman, alpha: 51);
            Assert.Equal(255f, faint.alpha);
            Assert.Equal(Row(0.2f, 0, 0, 1), Matrix(faint.color));

            // a topdown spokesman (a floor) puts the emissive in the floor's emissive layer range (layers.dm:171)
            var floor = locate(3, 3, 1);
            var onFloor = (mutable_appearance)emissive_appearance("i.dmi", "s", floor);
            Assert.Equal(TOPDOWN_TO_EMISSIVE_LAYER(floor.layer), onFloor.layer, 4);
        });
        Assert.Empty(r.Room.RuntimeText);
    }

    [Fact]
    public void BlockersKeepOnlyTheAlphaAndCopyTheAtom()
    {
        var r = new AudioRoom(6, 6, seed: 21001);
        r.In(() =>
        {
            var thing = Dm.@new<obj_item_stack_rods>(locate(2, 2, 1));
            var block = (mutable_appearance)emissive_blocker("i.dmi", "s", thing, alpha: 102);
            Assert.Equal(EMISSIVE_PLANE, block.plane);
            Assert.Equal(102f, block.alpha);
            Assert.Equal(Row(0, 0, 0, 0.4f), Matrix(block.color));
            Assert.Same(GLOB.em_block_color, ((mutable_appearance)emissive_blocker("i.dmi", "s", thing)).color);

            thing.dir = EAST;
            var fast = (mutable_appearance)fast_emissive_blocker(thing);
            Assert.Equal(thing.icon, fast.icon);
            Assert.Equal(thing.icon_state, fast.icon_state);
            Assert.Equal(EAST, fast.dir);
            Assert.Equal(EMISSIVE_PLANE, fast.plane);
            Assert.Equal(Row(0, 0, 0, 1), Matrix(fast.color));
        });
        Assert.Empty(r.Room.RuntimeText);
    }

    [Fact]
    public void ThePilotSitesCarryTheEmissiveTwinsOfTheirLights()
    {
        obj_machinery_power_apc apc = null;
        obj_machinery_light lamp = null;
        obj_machinery_light_switch lightSwitch = null;
        obj_machinery_button button = null;
        var r = new AudioRoom(13, 6, seed: 21002, mapExtras: w =>
        {
            ((area)GLOB.areas_by_type[typeof(area_misc_testroom)]).requires_power = TRUE;
            apc = Dm.@new<obj_machinery_power_apc_auto_name_directional_south>(locate(ApcX, ApcY, 1));
            lamp = Dm.@new<obj_machinery_light_directional_south>(locate(LampX, ApcY, 1));
            lightSwitch = Dm.@new<obj_machinery_light_switch_directional_south>(locate(SwitchX, ApcY, 1));
            button = Dm.@new<obj_machinery_button_door_directional_south>(locate(ButtonX, ApcY, 1));
        });
        r.In(() => { lamp.allow_break_on_init = FALSE; if (!Dm.eq(lamp.status, LIGHT_OK)) Waiting.NoSleep(lamp.fix()); });
        r.Step(40);

        // the APC (apc_appearance.dm:49-61): each indicator light has its emissive twin of the same state
        List<string> twins = Emissives(r, apc).Select(m => m.icon_state).ToList();
        Assert.Equal(5, twins.Count);
        foreach (string state in twins)
            Assert.Equal(2, States(r, apc).Count(s => s == state));
        Assert.Contains(twins, s => s.StartsWith("apcox-"));
        Assert.Contains(twins, s => s.StartsWith("apco2-"));

        // the lamp (light.dm:194): the fixture's own state on the emissive plane, at the fixture's alpha
        DmAppearance glow = Assert.Single(Emissives(r, lamp));
        Assert.Equal(r.In(() => lamp.base_state), glow.icon_state);
        Assert.Equal(r.In(() => lamp.overlay_icon), glow.icon);

        // the light switch (lightswitch.dm:71) and the button (buttons.dm:118)
        string switchState = r.In(() => Dm.text("[]-emissive[]", lightSwitch.base_icon_state, Dm.truthy(((area)lightSwitch.area).lightswitch) ? "-on" : "-off"));
        Assert.Equal(switchState, Assert.Single(Emissives(r, lightSwitch)).icon_state);
        Assert.Equal(r.In(() => Dm.text("[]-light-mask", button.base_icon_state)), Assert.Single(Emissives(r, button)).icon_state);

        // a lamp switched off loses its glow
        r.In(() => Waiting.NoSleep(lamp.set_on(FALSE)));
        r.Step(2);
        Assert.Empty(Emissives(r, lamp));
        Assert.Empty(r.Room.RuntimeText);
    }
}
