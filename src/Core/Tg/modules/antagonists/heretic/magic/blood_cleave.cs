// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/blood_cleave.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/blood_cleave.dm:2
public partial class datum_action_cooldown_spell_pointed_cleave : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/antagonists/heretic/magic/blood_cleave.dm:24
    public override async DmTask<object> is_valid_target(atom cast_on = null)
        => Dm.truthy(await base.is_valid_target(cast_on)) && ishuman(cast_on) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/magic/blood_cleave.dm:27
    public override async DmTask<object> cast(atom cast_on_atom = null)
    {
        var cast_on = (mob_living_carbon_human)cast_on_atom;
        await base.cast(cast_on);
        foreach (mob_living_carbon_human victim in Dm.each<mob_living_carbon_human>(range(cleave_radius, cast_on)))
        {
            if (victim == owner || Dm.truthy(IS_HERETIC_OR_MONSTER(victim)))
                continue;
            if (Dm.truthy(victim.can_block_magic(antimagic_flags)))
            {
                victim.visible_message(
                    span_danger(I18n.T("[]'s flashes in a firey glow, but repels the blaze!", victim)),
                    span_danger(I18n.T("Your body begins to flash a firey glow, but you are protected!!")));
                continue;
            }
            if (!Dm.truthy(CAN_HAVE_BLOOD(victim)))
                continue;

            victim.visible_message(
                span_danger(I18n.T("[]'s veins are shredded from within as an unholy blaze erupts from [] blood!", victim, victim.p_their())),
                span_danger(I18n.T("Your veins burst from within and unholy flame erupts from your blood!")));

            var bodypart = pick(victim.get_bodyparts()) as obj_item_bodypart;
            var crit_wound = Dm.@new(wound_type) as datum_wound_slash_flesh;
            await crit_wound.apply_wound(bodypart);
            await victim.apply_damage(20, BURN, wound_bonus: CANT_WOUND);
            Dm.@new<obj_effect_temp_visual_cleave>(get_turf(victim));
        }
        return TRUE;
    }
}
