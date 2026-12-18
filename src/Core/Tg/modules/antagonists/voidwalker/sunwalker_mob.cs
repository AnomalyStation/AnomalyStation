// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/voidwalker/sunwalker_mob.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the sunwalker, the voidwalker's admin-only burning variant that kidnaps nobody. The var block is generated. Its
// process override is tg's as written: nothing starts processing a sunwalker, so its hotspots come from its charge alone, as in tg.

/// Voidwalker murderbone variant focused around the sun (wow yet another fire element antag!!)
// tg: code/modules/antagonists/voidwalker/sunwalker_mob.dm:2
public partial class mob_living_basic_voidwalker_sunwalker : mob_living_basic_voidwalker
{
    // tg: code/modules/antagonists/voidwalker/sunwalker_mob.dm:46  var/static/list/ray_filter (proc-level)
    private static DmList unique_setup__ray_filter => TgState.Current.mob_living_basic_voidwalker_sunwalker__unique_setup__ray_filter;

    // tg: code/modules/antagonists/voidwalker/sunwalker_mob.dm:38
    public override async DmTask unique_setup()
    {
        await AddComponent(typeof(datum_component_igniter));
        await AddComponent(typeof(datum_component_vision_hurting), Dm.named("damage_per_second", 0.1f), Dm.named("message", null), Dm.named("silent", TRUE));
        await AddComponent(typeof(datum_component_space_dive), typeof(obj_effect_dummy_phased_mob_space_dive_sunwalker));

        create_reagents(1); // Needed for the water reagent interactions to work

        add_filter("sunwalker_rays", 3, unique_setup__ray_filter);
        Dm.animate(get_filter("sunwalker_rays"), Dm.named("offset", 1), Dm.named("time", 3 * SECONDS), Dm.named("loop", -1), Dm.named("flags", ANIMATION_PARALLEL));
    }

    // tg: code/modules/antagonists/voidwalker/sunwalker_mob.dm:49
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);

        if (!iscarbon(user))
            return dot;

        // MY EYEESSS!!!
        var carbon = (mob_living_carbon)user;
        if (Dm.num(carbon.get_eye_protection()) < 1)
        {
            var burning_orbs = Dm.locate_type(typeof(obj_item_organ_eyes), carbon.organs) as obj_item_organ_eyes;
            if (burning_orbs != null)
                await burning_orbs.apply_organ_damage(5);
        }
        return dot;
    }

    // tg: code/modules/antagonists/voidwalker/sunwalker_mob.dm:61
    public override async DmTask<object> UnarmedAttack(atom A = null, object proximity_flag = null, DmList modifiers = null)
    {
        object dot = await base.UnarmedAttack(A, proximity_flag, modifiers);

        do_sparks(rand(1, 4), source: A);
        return dot;
    }

    // tg: code/modules/antagonists/voidwalker/sunwalker_mob.dm:66
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        object dot = base.process(seconds_per_tick, __extra);
        if (isopenturf(loc))
        {
            var location = (turf)loc;
            location.hotspot_expose(hotspot_temperature, hotspot_volume);

            if (prob(2))
                Dm.@new<obj_effect_hotspot>(location);
        }
        return dot;
    }

    // tg: code/modules/antagonists/voidwalker/sunwalker_mob.dm:75
    public override async DmTask<object> reagent_expose(datum_reagent chem = null, float? methods = null, object reac_volume = null, float? show_message = null, float? touch_protection = null)
    {
        object dot = await base.reagent_expose(chem, methods, reac_volume, show_message, touch_protection);

        if (istype(chem, typeof(datum_reagent_water)) && Dm.num(health) > water_damage_cutoff)
        {
            await take_overall_damage(water_damage);
            playsound(this, Dm.resource("sound/items/tools/welder.ogg"), 80, TRUE, 1);
            do_sparks(rand(4, 8), source: this);
        }
        return dot;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/voidwalker/sunwalker_mob.dm:46  var/static/list/ray_filter = list(type = "rays", size = 32, color = COLOR_BLUE_VERY_LIGHT)
    internal DmList mob_living_basic_voidwalker_sunwalker__unique_setup__ray_filter = Dm.list(Dm.kv("type", "rays"), Dm.kv("size", 32), Dm.kv("color", COLOR_BLUE_VERY_LIGHT));
}
