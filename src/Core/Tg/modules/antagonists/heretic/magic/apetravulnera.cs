// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/apetravulnera.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_apetravulnera;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/apetravulnera.dm:1
public partial class datum_action_cooldown_spell_pointed_apetra_vulnera : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/antagonists/heretic/magic/apetravulnera.dm:20
    public override async DmTask<object> is_valid_target(atom cast_on = null)
        => Dm.truthy(await base.is_valid_target(cast_on)) && ishuman(cast_on) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/magic/apetravulnera.dm:23
    public override async DmTask<object> cast(atom cast_on_atom = null)
    {
        var cast_on = (mob_living_carbon_human)cast_on_atom;
        await base.cast(cast_on);
        if (Dm.truthy(IS_HERETIC_OR_MONSTER(cast_on)))
            return FALSE;
        if (!Dm.truthy(CAN_HAVE_BLOOD(cast_on)))
            return FALSE;
        if (Dm.truthy(cast_on.can_block_magic(antimagic_flags)))
        {
            cast_on.visible_message(
                span_danger(I18n.T(Tx.s_bruises_briefly_glow_but_repels_the, cast_on)),
                span_danger(I18n.T(Tx.your_bruises_sting_a_little_but_you)));
            return FALSE;
        }

        bool a_limb_got_damaged = false;
        foreach (obj_item_bodypart bodypart in Dm.each<obj_item_bodypart>(cast_on.get_bodyparts()))
        {
            if (bodypart.brute_dam < 15)
                continue;
            a_limb_got_damaged = true;
            var crit_wound = Dm.@new(wound_type) as datum_wound_slash;
            await crit_wound.apply_wound(bodypart);
        }

        if (!a_limb_got_damaged)
        {
            var crit_wound = Dm.@new(wound_type) as datum_wound_slash;
            await crit_wound.apply_wound(pick(cast_on.get_bodyparts()) as obj_item_bodypart);
        }

        cast_on.visible_message(
            span_danger(I18n.T(Tx.s_scratches_and_bruises_are_torn_open, cast_on)),
            span_danger(I18n.T(Tx.your_scratches_and_bruises_are_torn_open)));
        Dm.@new<obj_effect_temp_visual_cleave>(get_turf(cast_on));
        return TRUE;
    }
}
