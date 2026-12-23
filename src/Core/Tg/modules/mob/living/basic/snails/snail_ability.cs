// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/snails/snail_ability.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_snails_snail_ability;

namespace Anomaly.Core.Tg;

// The whole file (gaps package C4).

// tg: code/modules/mob/living/basic/snails/snail_ability.dm:1
public partial class datum_action_cooldown_mob_cooldown_shell_retreat : datum_action_cooldown_mob_cooldown
{
    // tg: code/modules/mob/living/basic/snails/snail_ability.dm:9
    public override async DmTask<object> Activate(atom target = null)
    {
        object dot = await base.Activate(target);
        if (HAS_TRAIT(owner, TRAIT_SHELL_RETREATED))
            unretreat_from_shell();
        else
            retreat_into_shell();
        return dot;
    }

    // tg: code/modules/mob/living/basic/snails/snail_ability.dm:13
    [SignalHandler]
    public virtual void unretreat_from_shell()
    {
        owner.visible_message(
            span_danger(I18n.T(Tx.slowly_pops_its_head_out_of_its, owner)),
            span_userdanger(I18n.T(Tx.you_pop_your_head_out_of_your))
        );
        REMOVE_TRAIT(owner, TRAIT_SHELL_RETREATED, REF(this));
        UnregisterSignal(owner, Dm.list(COMSIG_MOVABLE_ATTEMPTED_MOVE, COMSIG_LIVING_DEATH));
        owner.update_appearance(UPDATE_ICON_STATE);
    }

    // tg: code/modules/mob/living/basic/snails/snail_ability.dm:22
    public virtual void retreat_into_shell()
    {
        owner.visible_message(
            span_danger(I18n.T(Tx.quickly_escapes_into_its_shell, owner)),
            span_userdanger(I18n.T(Tx.you_hide_in_your_shell))
        );
        RegisterSignals(owner, Dm.list(COMSIG_LIVING_DEATH, COMSIG_MOVABLE_ATTEMPTED_MOVE), nameof(unretreat_from_shell));
        ADD_TRAIT(owner, TRAIT_SHELL_RETREATED, REF(this));
        owner.update_appearance(UPDATE_ICON_STATE);
    }
}
