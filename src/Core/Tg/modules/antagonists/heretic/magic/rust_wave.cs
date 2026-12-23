// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/rust_wave.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_rust_wave;

namespace Anomaly.Core.Tg;

// Shoots out in a wave-like, what rust heretics themselves get
// tg: code/modules/antagonists/heretic/magic/rust_wave.dm:2
public partial class datum_action_cooldown_spell_cone_staggered_entropic_plume : datum_action_cooldown_spell_cone_staggered
{
    // tg: code/modules/antagonists/heretic/magic/rust_wave.dm:25
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        Dm.@new<obj_effect_temp_visual_dir_setting_entropic>(get_step(cast_on, cast_on.dir), cast_on.dir);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/rust_wave.dm:29
    public override async DmTask do_turf_cone_effect(turf target_turf = null, atom caster = null, object level = null)
    {
        if (caster is mob_living living_caster)
            await living_caster.do_rust_heretic_act(target_turf);
        else
            await target_turf.rust_heretic_act();
    }

    // tg: code/modules/antagonists/heretic/magic/rust_wave.dm:35
    public override async DmTask do_mob_cone_effect(mob_living victim = null, atom caster = null, object level = null)
    {
        if (Dm.truthy(victim.can_block_magic(antimagic_flags)) || IS_HERETIC_OR_MONSTER(victim) || victim == caster)
            return;
        await victim.apply_status_effect(typeof(datum_status_effect_forced_combat_amok));
        await victim.apply_status_effect(typeof(datum_status_effect_cloudstruck), 5 * SECONDS);
        victim.adjust_disgust(100);
        to_chat(victim, span_boldwarning(I18n.T(Tx.you_feel_filled_with_a_rage_that)));
    }

    // tg: code/modules/antagonists/heretic/magic/rust_wave.dm:43
    public override object calculate_cone_shape(object current_level = null)
    {
        // At the first level (that isn't level 1) we will be small
        if (Dm.eq(current_level, 2))
            return 3;
        // At the max level, we turn small again
        if (Dm.eq(current_level, cone_levels))
            return 3;
        // Otherwise, all levels in between will be wider
        return 5;
    }
}

// tg: code/modules/antagonists/heretic/magic/rust_wave.dm:52
public partial class obj_effect_temp_visual_dir_setting_entropic : obj_effect_temp_visual_dir_setting
{
    // tg: code/modules/antagonists/heretic/magic/rust_wave.dm:57
    public override async DmTask setDir(object dir = null)
    {
        await base.setDir(dir);
        object sw__1 = dir;
        if (Dm.eq(sw__1, NORTH))
        {
            pixel_x = -64;
        }
        else if (Dm.eq(sw__1, SOUTH))
        {
            pixel_x = -64;
            pixel_y = -128;
        }
        else if (Dm.eq(sw__1, EAST))
        {
            pixel_y = -64;
        }
        else if (Dm.eq(sw__1, WEST))
        {
            pixel_y = -64;
            pixel_x = -128;
        }
    }
}

// tg: code/modules/antagonists/heretic/magic/rust_wave.dm:75
public partial class obj_projectile_magic_aoe_rust_wave : obj_projectile_magic_aoe
{
    // tg: code/modules/antagonists/heretic/magic/rust_wave.dm:87
    public override async DmTask<object> Moved(atom old_loc = null, object movement_dir = null, object forced = null, DmList old_locs = null, float? momentum_change = null)
    {
        object dot = await base.Moved(old_loc, movement_dir, forced, old_locs, momentum_change);
        playsound(this, Dm.resource("sound/items/tools/welder.ogg"), 75, TRUE);
        DmList turflist = Dm.list();
        Dm.append(turflist, get_turf(this));
        var T1 = get_step(this, turn(Dm.num(movement_dir), 90));
        Dm.append(turflist, T1);
        Dm.append(turflist, get_step(T1, turn(Dm.num(movement_dir), 90)));
        T1 = get_step(this, turn(Dm.num(movement_dir), -90));
        Dm.append(turflist, T1);
        Dm.append(turflist, get_step(T1, turn(Dm.num(movement_dir), -90)));
        foreach (object t in Dm.each(turflist))
        {
            if (t is not turf T || prob(25))
                continue;
            await T.rust_heretic_act();
        }
        return dot;
    }
}
