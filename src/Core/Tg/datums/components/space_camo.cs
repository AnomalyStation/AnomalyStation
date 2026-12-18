// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/space_camo.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the voidwalker's camouflage. On a space tile its holder fades to its space alpha (zero: unseen by others) and
// leaves the data HUDs; an attack, a hit or Unsettle reveals it for a while. Its holder sees itself through a private image (the
// stealthed sprite). The var block is generated.

/// Camouflage us when we enter space by increasing alpha and or changing color
// tg: code/datums/components/space_camo.dm:1
public partial class datum_component_space_camo : datum_component
{
    // tg: code/datums/components/space_camo.dm:22
    [DmParams("space_alpha", "non_space_alpha", "alpha_to_self", "reveal_after_combat", "camo_icon")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        if (!ismovable(parent))
            return COMPONENT_INCOMPATIBLE;

        space_alpha = Dm.arg(__extra, 0);
        non_space_alpha = Dm.arg(__extra, 1);
        reveal_after_combat = Dm.arg(__extra, 3);
        camo_icon = Dm.arg(__extra, 4) as image;
        alpha_to_self = Dm.arg(__extra, 2) ?? 120;
        return null;
    }

    // tg: code/datums/components/space_camo.dm:32
    public override async DmTask RegisterWithParent()
    {
        RegisterSignals(parent, Dm.list(COMSIG_ATOM_ENTERING, COMSIG_MOVABLE_TURF_INITIALIZING), nameof(on_atom_entering));
        if (!isliving(parent))
            return;

        var living_parent = (mob_living)parent;

        position_indicator = camo_icon ?? Dm.image(living_parent, ABOVE_LIGHTING_PLANE);

        position_indicator.loc = living_parent;

        SET_PLANE_EXPLICIT(position_indicator, ABOVE_LIGHTING_PLANE, living_parent);
        position_indicator.appearance_flags = Dm.bitor(position_indicator.appearance_flags, RESET_ALPHA);
        position_indicator.alpha = 0;

        RegisterSignal(parent, SIGNAL_ADDTRAIT(TRAIT_INVISIBILITY_BLOCKED), nameof(added_invisibility_block));
        RegisterSignal(parent, SIGNAL_REMOVETRAIT(TRAIT_INVISIBILITY_BLOCKED), nameof(removed_invisibility_block));

        RegisterSignals(parent, Dm.list(COMSIG_ATOM_WAS_ATTACKED, COMSIG_MOB_ITEM_ATTACK, COMSIG_LIVING_UNARMED_ATTACK, COMSIG_ATOM_BULLET_ACT, COMSIG_ATOM_REVEAL), nameof(force_exit_camo));
        RegisterSignal(parent, COMSIG_MOB_LOGIN, nameof(show_client_image));
        show_client_image(parent as mob);
    }

    // tg: code/datums/components/space_camo.dm:54
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        UnregisterSignal(parent, Dm.list(
            COMSIG_ATOM_ENTERING,
            COMSIG_MOVABLE_TURF_INITIALIZING,
            COMSIG_ATOM_WAS_ATTACKED,
            COMSIG_MOB_ITEM_ATTACK,
            COMSIG_LIVING_UNARMED_ATTACK,
            COMSIG_ATOM_BULLET_ACT,
            COMSIG_ATOM_REVEAL,
            COMSIG_MOB_LOGIN));
        remove_client_image(parent as mob);
    }

    // tg: code/datums/components/space_camo.dm:67
    public override object Destroy(float? force = null)
    {
        object dot = base.Destroy(force);
        position_indicator = null;
        return dot;
    }

    // tg: code/datums/components/space_camo.dm:71
    [SignalHandler]
    public virtual void on_atom_entering(atom_movable entering = null, atom entered = null)
    {
        if (!Dm.truthy(attempt_enter_camo()))
            exit_camo(parent as atom_movable);
    }

    // tg: code/datums/components/space_camo.dm:77
    public virtual object attempt_enter_camo()
    {
        if (!istype(get_turf(parent as atom), camo_tile) || Dm.num(next_camo) > Dm.num(world.time) || HAS_TRAIT(parent, TRAIT_INVISIBILITY_BLOCKED))
            return FALSE;

        if (!Dm.truthy(is_camouflaged))
            enter_camo(parent as atom_movable);

        return TRUE;
    }

    // tg: code/datums/components/space_camo.dm:86
    [SignalHandler]
    public virtual void force_exit_camo(params object[] __extra)
    {
        exit_camo(parent as atom_movable);
        next_camo = world.time + Dm.num(reveal_after_combat);
        _addtimer(Dm.@new<datum_callback>(this, nameof(attempt_enter_camo)), Dm.num(reveal_after_combat), Dm.bitor(TIMER_OVERRIDE, TIMER_UNIQUE),
            file: "code/datums/components/space_camo.dm", line: 91);
    }

    // tg: code/datums/components/space_camo.dm:93
    public virtual void enter_camo(atom_movable parent = null)
    {
        if (!Dm.eq(parent.alpha, space_alpha))
        {
            Dm.animate(parent, Dm.named("alpha", space_alpha), Dm.named("time", 0.5f * SECONDS));
            if (position_indicator != null)
                Dm.animate(position_indicator, Dm.named("alpha", alpha_to_self), Dm.named("time", 0.5f * SECONDS));
        }
        parent.remove_from_all_data_huds();
        is_camouflaged = TRUE;
    }

    // tg: code/datums/components/space_camo.dm:102
    public virtual void exit_camo(atom_movable parent = null)
    {
        if (!Dm.truthy(is_camouflaged))
            return;

        Dm.animate(parent, Dm.named("alpha", non_space_alpha), Dm.named("time", 0.5f * SECONDS));
        if (position_indicator != null)
            Dm.animate(position_indicator, Dm.named("alpha", 0), Dm.named("time", 0.5f * SECONDS));
        parent.add_to_all_human_data_huds();
        DO_FLOATING_ANIM(parent);
        is_camouflaged = FALSE;
    }

    // tg: code/datums/components/space_camo.dm:114
    [SignalHandler]
    public virtual void show_client_image(mob show_to = null)
    {
        if (show_to?.client != null)
            Dm.combine(show_to.client.images, position_indicator);
    }

    // tg: code/datums/components/space_camo.dm:118
    [SignalHandler]
    public virtual void remove_client_image(mob remove_from = null)
    {
        if (remove_from?.client != null)
            Dm.remove(remove_from.client.images, position_indicator);
    }

    // tg: code/datums/components/space_camo.dm:122
    [SignalHandler]
    public virtual void added_invisibility_block(atom_movable parent = null, params object[] __extra)
    {
        exit_camo(parent);
    }

    // tg: code/datums/components/space_camo.dm:127
    [SignalHandler]
    public virtual void removed_invisibility_block(atom_movable parent = null, params object[] __extra)
    {
        attempt_enter_camo();
    }
}
