// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/blood_siphon.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_magic_blood_siphon;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/magic/blood_siphon.dm:1
public partial class datum_action_cooldown_spell_pointed_blood_siphon : datum_action_cooldown_spell_pointed
{
    // tg: code/modules/antagonists/heretic/magic/blood_siphon.dm:17
    public override async DmTask<object> can_cast_spell(float? feedback = null)
        => Dm.truthy(await base.can_cast_spell(feedback ?? TRUE)) && isliving(owner) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/magic/blood_siphon.dm:20
    public override async DmTask<object> is_valid_target(atom cast_on = null)
        => Dm.truthy(await base.is_valid_target(cast_on)) && isliving(cast_on) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/magic/blood_siphon.dm:23
    public override async DmTask<object> cast(atom cast_on_atom = null)
    {
        var cast_on = (mob_living)cast_on_atom;
        await base.cast(cast_on);
        playsound(owner, "sound/effects/magic/demon_attack1.ogg", 75, TRUE);
        if (Dm.truthy(cast_on.can_block_magic()))
        {
            owner.balloon_alert(owner, I18n.T(Tx.spell_blocked));
            cast_on.visible_message(
                span_danger(I18n.T(Tx.the_spell_bounces_off_of, cast_on)),
                span_danger(I18n.T(Tx.the_spell_bounces_off_of_you)));
            return FALSE;
        }

        cast_on.visible_message(
            span_danger(I18n.T(Tx.turns_pale_as_a_red_glow_envelops, cast_on, cast_on.p_them())),
            span_danger(I18n.T(Tx.you_pale_as_a_red_glow_enevelops)));

        var living_owner = (mob_living)owner;
        await cast_on.adjust_brute_loss(20);
        await living_owner.adjust_brute_loss(-20);
        await cast_on.transfer_blood_to(living_owner, 20, ignore_low_blood: TRUE, ignore_incompatibility: TRUE, transfer_viruses: FALSE);

        if (!iscarbon(cast_on) || !iscarbon(owner))
            return TRUE;

        var carbon_target = (mob_living_carbon)cast_on;
        var carbon_user = (mob_living_carbon)owner;
        foreach (obj_item_bodypart bodypart in Dm.each<obj_item_bodypart>(carbon_user.get_bodyparts()))
        {
            foreach (datum_wound iter_wound in Dm.each<datum_wound>(bodypart.wounds))
            {
                if (Dm.truthy(prob(50)))
                    continue;
                var target_bodypart = carbon_target.get_bodypart(Dm.str(bodypart.body_zone)) as obj_item_bodypart;
                if (target_bodypart == null)
                    continue;
                await iter_wound.remove_wound();
                await iter_wound.apply_wound(target_bodypart);
            }
        }
        return TRUE;
    }
}
