// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/actions/leave_host.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blood_worm_actions_leave_host;

namespace Anomaly.Core.Tg;

// The whole file: the host action that makes the worm leave its host after three seconds of shaking.

// tg: code/modules/antagonists/blood_worm/actions/leave_host.dm:1
public partial class datum_action_cooldown_mob_cooldown_blood_worm_eject : datum_action_cooldown_mob_cooldown_blood_worm
{
    // tg: code/modules/antagonists/blood_worm/actions/leave_host.dm:14
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (!ishuman(owner) && !(owner is mob_living_basic_blood_worm))
            return FALSE;
        return await base.IsAvailable(feedback);
    }

    // tg: code/modules/antagonists/blood_worm/actions/leave_host.dm:19
    public override async DmTask<object> Activate(atom target = null)
    {
        mob_living_basic_blood_worm worm = this.target as mob_living_basic_blood_worm;
        mob_living_carbon_human host = worm.host;

        host.visible_message(
            message: span_danger(I18n.T(Tx.collapse_and_start_shaking_violently, host, host.p_s(), host.p_s())),
            ignored_mobs: owner);

        to_chat(owner, span_danger(I18n.T(Tx.you_begin_leaving_your_host)));

        host.add_traits(Dm.list(TRAIT_FLOORED, TRAIT_INCAPACITATED, TRAIT_IMMOBILIZED), REF(this));

        do_jitter_effect(worm);

        for (int i = 1; i <= 2; i++)
            _addtimer(Dm.@new<datum_callback>(this, nameof(do_jitter_effect), worm), i * SECONDS, TIMER_DELETE_ME, file: "code/modules/antagonists/blood_worm/actions/leave_host.dm", line: 36);

        if (!Dm.truthy(await do_after(owner, 3 * SECONDS, worm.host, Dm.bitor(Dm.bitor(IGNORE_TARGET_LOC_CHANGE, IGNORE_USER_LOC_CHANGE), IGNORE_INCAPACITATED), extra_checks: Dm.@new<datum_callback>(this, nameof(make_sure_shit_doesnt_go_wack), worm))))
        {
            REMOVE_TRAITS_IN(host, REF(this));
            return null;
        }

        REMOVE_TRAITS_IN(host, REF(this));

        worm.leave_host();

        return await base.Activate(target);
    }

    // Basically, if the worm is somehow removed midway through, the do_after will continue because it ignores the loc change of the worm. This check prevents that.
    // tg: code/modules/antagonists/blood_worm/actions/leave_host.dm:46
    public virtual object make_sure_shit_doesnt_go_wack(mob_living_basic_blood_worm worm = null) => worm.host;

    // tg: code/modules/antagonists/blood_worm/actions/leave_host.dm:49
    public virtual void do_jitter_effect(mob_living_basic_blood_worm worm = null) => worm.host?.do_jitter_animation(100);
}
