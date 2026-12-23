// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/items/implants/implant_abductor.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_items_implants_implant_abductor;

namespace Anomaly.Core.Tg;

// The abductors' recall implant: it returns its bearer to the mothership's pad.

// tg: code/game/objects/items/implants/implant_abductor.dm:1
public partial class obj_item_implant_abductor : obj_item_implant
{
    // tg: code/game/objects/items/implants/implant_abductor.dm:9
    public override async DmTask<object> activate(params object[] __extra)
    {
        object dot = await base.activate(__extra);
        if (Dm.truthy(on_cooldown))
        {
            to_chat(imp_in, span_warning(Dm.text("You must wait [] seconds to use [] again!", Dm.num(timeleft(on_cooldown)) * 0.1f, this)));
            return null;
        }

        if (home == null && !link_pad())
        {
            imp_in.balloon_alert(imp_in, I18n.T(Tx.no_teleport_pads_detected));
            return null;
        }

        await home.Retrieve(imp_in);
        on_cooldown = _addtimer(Dm.@new<datum_callback>(this, nameof(reset_cooldown)), cooldown, TIMER_STOPPABLE, file: "code/game/objects/items/implants/implant_abductor.dm", line: 19);
        return dot;
    }

    // tg: code/game/objects/items/implants/implant_abductor.dm:19 (VARSET_CALLBACK(src, on_cooldown, null))
    [DmCallable]
    public virtual void reset_cooldown() => on_cooldown = null;

    // tg: code/game/objects/items/implants/implant_abductor.dm:21
    public override async DmTask<object> implant(mob_living target = null, mob user = null, float? silent = null, float? force = null, params object[] __extra)
    {
        silent ??= FALSE;
        force ??= FALSE;
        object dot = await base.implant(target, user, silent, force, __extra);
        if (!Dm.truthy(dot))
            return FALSE;

        link_pad();
        return TRUE;
    }

    /**
     * Manages the process of linking a recall implant to an abductor pad
     *
     * Attempts to link the abductor implant to an abductor console. First, it tries to do so through the abductor's antag datum
     * If not, a random teleport pad will be defaulted to. Returns TRUE if a home is found, and FALSE is one somehow is not.
     */
    // tg: code/game/objects/items/implants/implant_abductor.dm:36
    public virtual bool link_pad()
    {
        if (home != null)
            return true;

        obj_machinery_abductor_console console;
        if (ishuman(imp_in))
        {
            var new_abductor = imp_in.mind.has_antag_datum(typeof(datum_antagonist_abductor)) as datum_antagonist_abductor;
            if (new_abductor != null)
            {
                console = get_abductor_console(new_abductor.team.team_number);
                if (console == null)
                {
                    warning(Dm.text("Attempted to link [] within [] to a pad using their abductor antagonist datum, however no associated machinery exists for their team.", name, imp_in));
                    return false;
                }
                home = console.pad;
            }
        }

        if (home != null)
            return true;

        //If we still cannot find a home associated with our team, we just pick a random pad and make it our own.
        DmList consoles = Dm.list();
        foreach (object found_console in Dm.each(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_abductor_console))))
            Dm.append(ref consoles, found_console);
        console = pick(consoles) as obj_machinery_abductor_console;
        if (console != null)
            home = console.pad;

        if (home != null)
            return true;

        stack_trace(Dm.text("[] within [] failed to find any abductor machinery to connect to.", name, imp_in), "code/game/objects/items/implants/implant_abductor.dm", 65);

        return false; //We somehow couldn't find any pads (maybe they're not loaded in yet)
    }
}
