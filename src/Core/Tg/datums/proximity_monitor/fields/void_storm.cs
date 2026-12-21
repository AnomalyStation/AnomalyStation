// Translated from tgstation (snapshot 1d99bd7f): code/datums/proximity_monitor/fields/void_storm.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/*!
 * Void storm for the void heretic ascension
 *
 * Follows the heretic around and acts like an aura with damaging effects for non-heretics
 */
// tg: code/datums/proximity_monitor/fields/void_storm.dm:6
public partial class datum_proximity_monitor_advanced_void_storm : datum_proximity_monitor_advanced
{
    // tg: code/datums/proximity_monitor/fields/void_storm.dm:12
    [DmParams("_host", "range", "_ignore_if_not_on_turf")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        recalculate_field(full_recalc: TRUE);
    }

    // tg: code/datums/proximity_monitor/fields/void_storm.dm:16
    public override void recalculate_field(object full_recalc = null)
    {
        full_recalc = TRUE; // We always perform a full recalc because we need to update ALL the sprites
        base.recalculate_field(full_recalc);
    }

    // tg: code/datums/proximity_monitor/fields/void_storm.dm:20
    public override void cleanup_field_turf(turf target = null)
    {
        base.cleanup_field_turf(target);
        var effect = LAZYACCESS(turf_effects, target) as obj_effect_abstract;
        if (turf_effects != null)
            Dm.remove(turf_effects, target);
        if (effect != null)
            qdel(effect);
    }

    // tg: code/datums/proximity_monitor/fields/void_storm.dm:27
    public override void setup_field_turf(turf target = null)
    {
        base.setup_field_turf(target);
        var effect = Dm.@new<obj_effect_abstract>(target); // Makes the field visible to players.
        effect.alpha = 255 - get_dist(target, host.loc) * 23;
        effect.color = COLOR_BLACK;
        effect.icon = Dm.resource("icons/effects/weather_effects.dmi");
        effect.icon_state = "snow_storm";
        effect.mouse_opacity = MOUSE_OPACITY_TRANSPARENT;
        effect.layer = ABOVE_ALL_MOB_LAYER;
        SET_PLANE(effect, ABOVE_GAME_PLANE, target);
        turf_effects ??= Dm.list();
        turf_effects[target] = effect;
    }
}
