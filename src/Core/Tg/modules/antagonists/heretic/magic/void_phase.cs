// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/void_phase.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_void_phase;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/void_phase.dm:1
public partial class datum_action_cooldown_spell_pointed_void_phase : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/antagonists/heretic/magic/void_phase.dm:22
    public override async DmTask<object> before_cast(atom cast_on = null)
    {
        object dot = await base.before_cast(cast_on);
        if (Dm.truthy(Dm.bitand(dot, SPELL_CANCEL_CAST)))
            return dot;

        if (owner != null && get_dist(get_turf(owner), get_turf(cast_on)) < min_cast_range)
        {
            cast_on.balloon_alert(owner, I18n.T(Tx.too_close));
            return Dm.bitor(dot, SPELL_CANCEL_CAST);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/void_phase.dm:31
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        turf source_turf = get_turf(owner);
        turf targeted_turf = get_turf(cast_on);

        await cause_aoe(source_turf, typeof(obj_effect_temp_visual_voidin));
        await cause_aoe(targeted_turf, typeof(obj_effect_temp_visual_voidout));

        await do_teleport(owner as atom_movable, targeted_turf, precision: 1, no_effects: TRUE, channel: TELEPORT_CHANNEL_MAGIC);
        return dot;
    }

    /// Does the AOE effect of the blink at the passed turf
    // tg: code/modules/antagonists/heretic/magic/void_phase.dm:44
    public virtual async DmTask cause_aoe(turf target_turf = null, Type effect_type = null)
    {
        Dm.@new(effect_type ?? typeof(obj_effect_temp_visual_voidin), target_turf);
        playsound(target_turf, Dm.resource("sound/effects/magic/voidblink.ogg"), 60, FALSE);
        foreach (mob_living living_mob in Dm.each<mob_living>(range(damage_radius, target_turf)))
        {
            if (IS_HERETIC_OR_MONSTER(living_mob) || living_mob == owner)
                continue;
            if (Dm.truthy(living_mob.can_block_magic(antimagic_flags)))
                continue;
            await living_mob.apply_damage(40, BRUTE, wound_bonus: CANT_WOUND);
            await living_mob.apply_status_effect(typeof(datum_status_effect_void_chill), 2);
        }
    }
}
