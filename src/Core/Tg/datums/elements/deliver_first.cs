// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/deliver_first.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Makes crates unable to be sold or opened until they reach their destination, where opening one pays the cargo department.
// tg: code/datums/elements/deliver_first.dm:11
public partial class datum_element_deliver_first : datum_element
{
    // tg: code/datums/elements/deliver_first.dm:10  #define DENY_SOUND_COOLDOWN (2 SECONDS)
    private const float DENY_SOUND_COOLDOWN = 2 * SECONDS;

    // tg: code/datums/elements/deliver_first.dm:21
    [DmParams("target", "goal_area_type", "payment")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object dot = await base.Attach(target, __extra);
        if (target is not obj_structure_closet closet)
            return ELEMENT_INCOMPATIBLE;
        this.goal_area_type = Dm.arg(__extra, 0);
        this.payment = Dm.arg(__extra, 1);
        RegisterSignal(target, COMSIG_ATOM_EXAMINE, nameof(on_examine));
        RegisterSignal(target, COMSIG_MOVABLE_MOVED, nameof(on_moved));
        RegisterSignal(target, COMSIG_ATOM_EMAG_ACT, nameof(on_emag));
        RegisterSignal(target, COMSIG_CLOSET_POST_OPEN, nameof(on_post_open));
        ADD_TRAIT(target, TRAIT_BANNED_FROM_CARGO_SHUTTLE, REF(this));
        //registers pre_open when appropriate
        area_check(closet);
        return dot;
    }

    // tg: code/datums/elements/deliver_first.dm:35
    public override object Detach(datum source = null, params object[] __extra)
    {
        object dot = base.Detach(source, __extra);
        REMOVE_TRAIT(source, TRAIT_BANNED_FROM_CARGO_SHUTTLE, REF(this));
        UnregisterSignal(source, Dm.list(
            COMSIG_ATOM_EXAMINE,
            COMSIG_MOVABLE_MOVED,
            COMSIG_ATOM_EMAG_ACT,
            COMSIG_CLOSET_PRE_OPEN,
            COMSIG_CLOSET_POST_OPEN));
        return dot;
    }

    ///signal sent from examining target
    // tg: code/datums/elements/deliver_first.dm:47
    [SignalHandler]
    public virtual void on_examine(obj_structure_closet target = null, mob user = null, DmList examine_list = null)
    {
        Dm.append(examine_list, span_warning(I18n.T("An electronic delivery lock prevents this from opening until it reaches its destination, [].", GLOB.areas_by_type[goal_area_type])));
        Dm.append(examine_list, span_warning(I18n.T("This crate cannot be sold until it is opened.")));
    }

    ///registers the signal that blocks target from opening when outside of the valid area, returns if it is now unlocked
    // tg: code/datums/elements/deliver_first.dm:53
    public virtual object area_check(obj_structure_closet target = null)
    {
        area target_area = get_area(target) as area;
        if (Dm.eq(target_area?.type, goal_area_type))
        {
            UnregisterSignal(target, COMSIG_CLOSET_PRE_OPEN);
            return TRUE;
        }
        RegisterSignal(target, COMSIG_CLOSET_PRE_OPEN, nameof(on_pre_open), @override: TRUE); //very purposefully overriding
        return FALSE;
    }

    // tg: code/datums/elements/deliver_first.dm:62
    [SignalHandler]
    public virtual void on_moved(obj_structure_closet target = null, atom oldloc = null, object direction = null)
    {
        area_check(target);
    }

    // tg: code/datums/elements/deliver_first.dm:66
    [SignalHandler]
    public virtual void on_emag(obj_structure_closet target = null, mob emagger = null)
    {
        emagger?.balloon_alert(emagger, I18n.T("delivery lock bypassed"));
        remove_lock(target);
    }

    ///signal called before opening target, blocks opening
    // tg: code/datums/elements/deliver_first.dm:72
    [SignalHandler]
    public virtual object on_pre_open(obj_structure_closet target = null, mob_living user = null, object force = null)
    {
        if (Dm.truthy(force))
            return null;
        if (target is obj_structure_closet_crate opening_crate && opening_crate.manifest != null) //we don't want to send feedback if they're just tearing off the manifest
            return BLOCK_OPEN;
        if (user != null)
            target.balloon_alert(user, I18n.T("access denied until delivery!"));
        if (deny_cooldown <= world.time) // COOLDOWN_FINISHED(src, deny_cooldown), inline
        {
            playsound(target, Dm.resource("sound/machines/buzz/buzz-two.ogg"), 30, TRUE);
            deny_cooldown = world.time + DENY_SOUND_COOLDOWN; // COOLDOWN_START, inline
        }
        return BLOCK_OPEN;
    }

    ///signal called by successfully opening target
    // tg: code/datums/elements/deliver_first.dm:88
    [SignalHandler]
    public virtual void on_post_open(obj_structure_closet target = null, mob_living user = null, object force = null)
    {
        if (Dm.truthy(area_check(target)))
        {
            //noice, delivered!
            datum_bank_account cargo_account = SSeconomy.get_dep_account(ACCOUNT_CAR);
            cargo_account.adjust_money(DEPARTMENTAL_ORDER_REWARD_COEFFICIENT * Dm.pow(log(10, Dm.num(payment)), DEPARTMENTAL_ORDER_REWARD_EXPONENT));
        }
        remove_lock(target);
    }

    ///called to remove the element in a flavorful way, either from delivery or from emagging/breaking open the crate
    // tg: code/datums/elements/deliver_first.dm:98
    public virtual void remove_lock(obj_structure_closet target = null)
    {
        target.visible_message(span_notice(I18n.T("[]'s delivery lock self destructs, spewing sparks from the mechanism!", target)));
        var spark_system = Dm.@new<datum_effect_system_basic_spark_spread>(target.loc, 4, 0);
        Waiting.NoSleep(spark_system.start());
        playsound(target, SFX_SPARKS, 50, TRUE, SHORT_RANGE_SOUND_EXTRARANGE); // tg plays it at the element, which has no place, so nobody hears it
        target.RemoveElement(typeof(datum_element_deliver_first), goal_area_type, payment);
    }
}
