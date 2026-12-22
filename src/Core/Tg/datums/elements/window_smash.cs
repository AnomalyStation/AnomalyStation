// Translated from tgstation (snapshot 1d99bd7f): code/datums/elements/window_smash.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// An element applied to mobs that are flying through the air, so that they smash the windows in their way.
// tg: code/datums/elements/window_smash.dm:6
public partial class datum_element_window_smashing : datum_element
{
    // tg: code/datums/elements/window_smash.dm:8
    [DmParams("target", "duration")]
    public override async DmTask<object> Attach(datum target = null, params object[] __extra)
    {
        object duration = Dm.arg(__extra, 0) ?? 1.5f * SECONDS;
        object dot = await base.Attach(target, Dm.forward(__extra, duration));
        if (target is not mob_living living_target)
            return ELEMENT_INCOMPATIBLE;
        RegisterSignal(living_target, COMSIG_MOVABLE_MOVED, nameof(flying_window_smash));
        ADD_TRAIT(target, TRAIT_PASSWINDOW, TRAM_PASSENGER_TRAIT);
        _addtimer(Dm.@new<datum_callback>(this, nameof(Detach), living_target), Dm.num(duration), file: "code/datums/elements/window_smash.dm", line: 15);
        return dot;
    }

    /// Smash any windows that the mob is flying through
    // tg: code/datums/elements/window_smash.dm:18
    [SignalHandler]
    public virtual void flying_window_smash(atom_movable flying_mob = null, atom old_loc = null, object direction = null)
    {
        turf target_turf = get_turf(flying_mob) as turf;
        foreach (obj_structure_tram tram_wall in Dm.each<obj_structure_tram>(target_turf?.contents))
            Waiting.NoSleep(tram_wall.smash_and_injure(flying_mob as mob_living, old_loc, direction));

        foreach (obj_structure_window window in Dm.each<obj_structure_window>(target_turf?.contents))
            Waiting.NoSleep(window.smash_and_injure(flying_mob as mob_living, old_loc, direction));

        foreach (obj_structure_grille grille in Dm.each<obj_structure_grille>(target_turf?.contents))
            Waiting.NoSleep(grille.smash_and_injure(flying_mob as mob_living, old_loc, direction));
    }

    // tg: code/datums/elements/window_smash.dm:30
    public override object Detach(datum source = null, params object[] __extra)
    {
        UnregisterSignal(source, COMSIG_MOVABLE_MOVED);
        REMOVE_TRAIT(source, TRAIT_PASSWINDOW, TRAM_PASSENGER_TRAIT);
        return base.Detach(source, __extra);
    }
}
