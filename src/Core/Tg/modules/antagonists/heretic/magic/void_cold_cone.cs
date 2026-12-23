// Translated from tgstation (snapshot 1d99bd7f): code/modules/spells/spell_types/cone/cone_of_cold.dm and
// code/modules/antagonists/heretic/magic/void_cold_cone.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_void_cold_cone;

namespace Anomaly.Core.Tg;

// tg: code/modules/spells/spell_types/cone/cone_of_cold.dm:1
public partial class datum_action_cooldown_spell_cone_staggered_cone_of_cold : datum_action_cooldown_spell_cone_staggered
{
    // tg: code/modules/spells/spell_types/cone/cone_of_cold.dm:38
    public override async DmTask do_turf_cone_effect(turf target_turf = null, atom caster = null, object level = null)
    {
        if (Dm.num(turf_freeze_type) == 0 || unfreeze_turf_duration <= 0) // 0 duration = don't apply the slip
            return;
        if (!isopenturf(target_turf))
            return;
        var frozen_floor = (turf_open)target_turf;
        await frozen_floor.MakeSlippery(turf_freeze_type, unfreeze_turf_duration, permanent: unfreeze_turf_duration == INFINITY ? TRUE : FALSE);
    }

    // tg: code/modules/spells/spell_types/cone/cone_of_cold.dm:46
    public override async DmTask do_mob_cone_effect(mob_living target_mob = null, atom caster = null, object level = null)
    {
        if (Dm.truthy(target_mob.can_block_magic(antimagic_flags)) || target_mob == caster || HAS_TRAIT(target_mob, TRAIT_RESISTCOLD))
            return;

        if (frozen_status_effect_path != null && unfreeze_mob_duration > 0) // 0 duration = don't apply the status effect
        {
            var freeze = await target_mob.apply_status_effect(frozen_status_effect_path) as datum_status_effect;
            if (unfreeze_mob_duration != INFINITY && freeze != null)
                freeze.duration = unfreeze_mob_duration;
        }

        if (on_freeze_brute_damage != 0 || on_freeze_burn_damage != 0)
            await target_mob.take_overall_damage(on_freeze_brute_damage, on_freeze_burn_damage);

        to_chat(target_mob, span_userdanger(I18n.T(Tx.you_feel_a_bitter_cold)));
    }

    // tg: code/modules/spells/spell_types/cone/cone_of_cold.dm:59
    public override async DmTask do_obj_cone_effect(obj target_obj = null, atom caster = null, object level = null)
    {
        if (unfreeze_object_duration <= 0) // 0 duration = don't apply a freeze
            return;
        if (!Dm.truthy(await target_obj.freeze()))
            return;
        if (unfreeze_object_duration == INFINITY) // Infinity duration = don't set an unfreeze timer
            return;
        _addtimer(Dm.@new<datum_callback>(target_obj, nameof(obj.unfreeze)), unfreeze_object_duration, file: "code/modules/spells/spell_types/cone/cone_of_cold.dm", line: 67);
    }
}

// tg: code/modules/antagonists/heretic/magic/void_cold_cone.dm:1
public partial class datum_action_cooldown_spell_cone_staggered_cone_of_cold_void : datum_action_cooldown_spell_cone_staggered_cone_of_cold
{
    // tg: code/modules/antagonists/heretic/magic/void_cold_cone.dm:32
    public override async DmTask do_mob_cone_effect(mob_living target_mob = null, atom caster = null, object level = null)
    {
        if (IS_HERETIC_OR_MONSTER(target_mob))
            return;

        await base.do_mob_cone_effect(target_mob, caster, level);
    }
}
