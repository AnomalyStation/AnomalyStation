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
/// The creatures', items' and furniture's emissive overlays: the Lavaland fauna's glowing eyes and cracks, a bin's lamp,
/// a closet's lock light, a medbot's screen, a living starfish and a candela beacon.
/// </summary>
public class CreatureAndItemEmissiveTests
{
    private static List<DmAppearance> OnEmissivePlane(AudioRoom r, atom a) => r.In(() =>
        Dm.each(a.overlays).OfType<DmAppearance>().Where(m => m.plane == EMISSIVE_PLANE).ToList());

    private static List<string> Glows(AudioRoom r, atom a) => OnEmissivePlane(r, a).Select(m => m.icon_state).ToList();

    [Fact]
    public void FaunaGlowWhileAliveAndGoOutWhenDead()
    {
        mob_living_basic_mining_goliath goliath = null;
        mob_living_basic_mining_watcher watcher = null;
        var r = new AudioRoom(10, 6, seed: 21100, mapExtras: w =>
        {
            goliath = Dm.@new<mob_living_basic_mining_goliath>(locate(3, 3, 1));
            watcher = Dm.@new<mob_living_basic_mining_watcher>(locate(6, 3, 1));
        });
        r.Step(5);

        // goliath.dm:186, watcher.dm:72-73
        Assert.Equal(r.In(() => Dm.text("[]_e", goliath.icon_living)), Assert.Single(Glows(r, goliath)));
        Assert.Equal(new[] { "watcher_emissive", "watcher_emissive_bloom" }, Glows(r, watcher).OrderBy(s => s.Length));

        r.In(() => { Waiting.NoSleep(goliath.death()); goliath.update_appearance(UPDATE_OVERLAYS); });
        r.Step(2);
        Assert.Empty(Glows(r, goliath));
        Assert.Empty(r.Room.RuntimeText);
    }

    [Fact]
    public void BinClosetAndMedbotCarryTheirLights()
    {
        obj_structure_closet_crate_bin bin = null;
        obj_structure_closet closet = null;
        mob_living_basic_bot_medbot medbot = null;
        var r = new AudioRoom(10, 6, seed: 21101, mapExtras: w =>
        {
            bin = Dm.@new<obj_structure_closet_crate_bin>(locate(3, 3, 1));
            closet = Dm.@new<obj_structure_closet>(locate(5, 3, 1));
            medbot = Dm.@new<mob_living_basic_bot_medbot>(locate(7, 3, 1));
        });
        r.Step(5);

        // bins.dm:27: the empty bin's lamp
        Assert.Equal(r.In(() => Dm.text("[]_empty", bin.base_icon_state)), Assert.Single(Glows(r, bin)));

        // closets.dm:281: a locked secure closet's lock light; an unsecured one has none
        Assert.Empty(Glows(r, closet));
        r.In(() => { closet.secure = TRUE; closet.update_appearance(UPDATE_OVERLAYS); });
        r.Step(2);
        Assert.Equal("locked", Assert.Single(Glows(r, closet)));

        // medbot.dm:223: the screen of a bot that is on
        r.In(() => { medbot.bot_mode_flags = Dm.bitor(medbot.bot_mode_flags, BOT_MODE_ON); medbot.update_appearance(UPDATE_OVERLAYS); });
        r.Step(2);
        Assert.Contains(Glows(r, medbot), s => s.Contains("_overlay_on_"));
        Assert.Empty(r.Room.RuntimeText);
    }

    [Fact]
    public void StarfishGlowsOnlyWhileAlive()
    {
        obj_item_fish_starfish starfish = null;
        var r = new AudioRoom(8, 6, seed: 21102, mapExtras: w =>
            starfish = Dm.@new<obj_item_fish_starfish>(locate(3, 3, 1)));
        r.Step(5);

        // air_space.dm:106-108
        Assert.Equal("starfish_emissive", Assert.Single(Glows(r, starfish)));
        // effect_type = EMISSIVE_NO_BLOOM: the dim colour row
        Assert.Equal(NoBloomRow(r), r.In(() => Dm.each(OnEmissivePlane(r, starfish)[0].color as DmList).Select(Dm.num).ToArray()));
        Assert.Empty(r.Room.RuntimeText);
    }

    private static float[] NoBloomRow(AudioRoom r) => r.In(() => Dm.each(GLOB.emissive_color_no_bloom as DmList).Select(Dm.num).ToArray());
}
