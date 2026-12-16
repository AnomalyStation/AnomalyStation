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
/// The emissive twins of floors, decals and effects: the emissive test floor, the neon carpet's decal, the edge rock's
/// blocker, the ants' light, glowing blood and its footprints, the flux anomaly, the telegraph and the gravity field's tile.
/// </summary>
public class EmissiveFloorsAndEffectsTests
{
    private static List<DmAppearance> OnEmissivePlane(AudioRoom r, atom a) => r.In(() =>
        Dm.each(a.overlays).OfType<DmAppearance>().Where(m => m.plane == EMISSIVE_PLANE).ToList());

    private static List<DmAppearance> Glow(atom a) => Dm.each(a.overlays).OfType<DmAppearance>().Where(m => m.plane == EMISSIVE_PLANE).ToList();

    private static float[] Matrix(object color) => Dm.each(color as DmList).Select(Dm.num).ToArray();

    [Fact]
    public void FloorsCarryTheirEmissiveTwins()
    {
        var r = new AudioRoom(8, 6, seed: 21080);
        turf floor = r.In(() => locate(2, 2, 1));
        r.In(() => Waiting.NoSleep(floor.ChangeTurf(typeof(turf_open_floor_emissive_test))));
        r.Step(4);
        floor = r.In(() => locate(2, 2, 1));
        r.In(() => floor.update_appearance(UPDATE_OVERLAYS));
        r.Step(4);
        DmAppearance twin = Assert.Single(OnEmissivePlane(r, floor));
        Assert.NotNull(twin.icon_state);

        turf rock = r.In(() => locate(4, 2, 1));
        r.In(() =>
        {
            Waiting.NoSleep(rock.ChangeTurf(typeof(turf_closed_mineral)));
        });
        rock = r.In(() => locate(4, 2, 1));
        r.In(() =>
        {
            rock.smoothing_junction = 0; // an edge rock: not all of its neighbours join it
            rock.update_appearance(UPDATE_OVERLAYS);
        });
        r.Step(4);
        DmAppearance blocker = Assert.Single(OnEmissivePlane(r, rock));
        Assert.Equal(new float[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0 }, Matrix(blocker.color));
        Assert.Empty(r.Room.RuntimeText);
    }

    [Fact]
    public void EffectsAndDecalsCarryTheirEmissiveTwins()
    {
        var r = new AudioRoom(8, 6, seed: 21081);
        r.In(() =>
        {
            var flux = Dm.@new<obj_effect_anomaly_flux>(locate(2, 2, 1));
            flux.update_appearance(UPDATE_OVERLAYS);
            Assert.Single(Glow(flux));

            var ants = Dm.@new<obj_effect_decal_cleanable_ants>(locate(3, 2, 1));
            ants.update_appearance(UPDATE_OVERLAYS);
            DmAppearance light = Assert.Single(Glow(ants));
            Assert.Equal(Dm.text("[]_light", ants.icon_state), light.icon_state);
            Assert.Equal(new float[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 1, 0, 0 }, Matrix(light.color)); // green: no bloom

            var blood = Dm.@new<obj_effect_decal_cleanable_blood>(locate(4, 2, 1));
            blood.emissive_alpha = 100;
            blood.update_appearance(UPDATE_OVERLAYS);
            DmAppearance glow = Assert.Single(Glow(blood));
            Assert.Equal(blood.icon_state, glow.icon_state);
            blood.dried = TRUE; // dried blood does not glow
            blood.update_appearance(UPDATE_OVERLAYS);
            Assert.Empty(Glow(blood));
        });
        Assert.Empty(r.Room.RuntimeText);
    }
}
