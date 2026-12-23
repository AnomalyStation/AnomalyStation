// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/glass_passer.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_components_glass_passer;

namespace Anomaly.Core.Tg;

// The whole file: moving through windows and grilles (not shocked ones), at once or after a short pass time, with the glass left
// wobbly and passable behind the passer for a while. The var block is generated.

/// Allows us to move through glass but not electrified glass. Can also do a little slowdown before passing through
// tg: code/datums/components/glass_passer.dm:2
public partial class datum_component_glass_passer : datum_component
{
    // tg: code/datums/components/glass_passer.dm:8
    [DmParams("pass_time", "deform_glass")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        if (!ismob(parent)) //if its not a mob then just directly use passwindow
            return COMPONENT_INCOMPATIBLE;

        pass_time = Dm.num(Dm.arg(__extra, 0));
        deform_glass = Dm.num(Dm.arg(__extra, 1));
        return null;
    }

    // tg: code/datums/components/glass_passer.dm:15
    public override async DmTask RegisterWithParent()
    {
        if (!Dm.truthy(pass_time))
            ADD_TRAIT(parent, TRAIT_PASSWINDOW, GetType());
        else
            RegisterSignal(parent, COMSIG_MOVABLE_BUMP, nameof(bumped));

        var mobbers = (mob)parent;
        mobbers.generic_canpass = FALSE;
        RegisterSignal(parent, COMSIG_MOVABLE_CROSS_OVER, nameof(on_cross_over));

        if (Dm.truthy(deform_glass))
            RegisterSignal(parent, COMSIG_MOVABLE_MOVED, nameof(on_moved));
    }

    // tg: code/datums/components/glass_passer.dm:29
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        if (parent != null)
            REMOVE_TRAIT(parent, TRAIT_PASSWINDOW, GetType());
    }

    // tg: code/datums/components/glass_passer.dm:33
    [SignalHandler]
    public virtual object on_cross_over(mob passer = null, atom crosser = null)
    {
        if (istype(crosser, typeof(obj_structure_grille)))
        {
            var grillefriend = (obj_structure_grille)crosser;
            if (Dm.truthy(grillefriend.is_shocked())) //prevent passage of shocked
            {
                crosser.balloon_alert(passer, I18n.T(Tx.is_shocked));
                return COMPONENT_BLOCK_CROSS;
            }
        }

        return null;
    }

    // tg: code/datums/components/glass_passer.dm:45
    [SignalHandler]
    public virtual void on_moved(mob_living phaser = null, atom old_loc = null, object dir = null, object forced = null, DmList old_locs = null)
    {
        foreach (obj_structure structure in Dm.each<obj_structure>(old_loc))
        {
            if (!Dm.truthy(structure.density) || !istype(structure, typeof(obj_structure_window)) && !istype(structure, typeof(obj_structure_grille)))
                continue;

            blomperize(structure);
        }
    }

    /// Make the window temporarily passable
    // tg: code/datums/components/glass_passer.dm:54
    public virtual void blomperize(obj_structure structure = null)
    {
        structure.density = FALSE;
        apply_wibbly_filters(structure);

        _addtimer(Dm.@new<datum_callback>(this, nameof(unblomperize), structure), deform_glass, file: "code/datums/components/glass_passer.dm", line: 58);
    }

    /// Reset the windows passability
    // tg: code/datums/components/glass_passer.dm:61
    public virtual void unblomperize(obj_structure structure = null)
    {
        structure.density = Dm.initial(structure.GetType(), (obj_structure p) => p.density);
        remove_wibbly_filters(structure, 0.5f * SECONDS);
    }

    // tg: code/datums/components/glass_passer.dm:65
    [SignalHandler]
    public virtual void bumped(mob_living owner = null, atom bumpee = null)
    {
        if (!istype(bumpee, typeof(obj_structure_window)))
            return;

        Waiting.Detach(phase_through_glass(owner, bumpee)); // INVOKE_ASYNC
    }

    // tg: code/datums/components/glass_passer.dm:72
    public virtual async DmTask phase_through_glass(mob_living owner = null, atom bumpee = null)
    {
        if (!Dm.truthy(await do_after(owner, pass_time, bumpee)))
            return;
        ADD_TRAIT(owner, TRAIT_PASSWINDOW, GetType());
        await try_move_adjacent(owner, get_dir(owner, bumpee));
        REMOVE_TRAIT(owner, TRAIT_PASSWINDOW, GetType());
    }
}
