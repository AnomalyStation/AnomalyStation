// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/labyrinth_handbook.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The labyrinth handbook of the Concierge's Rite and the barrier of paper it raises.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/items/labyrinth_handbook.dm:1
public partial class obj_effect_forcefield_wizard_heretic : obj_effect_forcefield_wizard
{
    // tg: code/modules/antagonists/heretic/items/labyrinth_handbook.dm:7
    public override async DmTask<object> CanAllowThrough(atom_movable mover = null, object border_dir = null)
    {
        if (mover.throwing?.get_thrower() is obj_effect_forcefield_wizard_heretic)
            return TRUE;
        return await base.CanAllowThrough(mover, border_dir);
    }

    // tg: code/modules/antagonists/heretic/items/labyrinth_handbook.dm:12
    public override object Bumped(atom_movable bumpee = null)
    {
        object dot = base.Bumped(bumpee);
        if (bumpee is not mob_living living || IS_HERETIC_OR_MONSTER(living))
            return dot;
        var throwtarget = get_edge_target_turf(loc as atom, get_dir(loc as atom, get_step_away(living, loc)));
        Waiting.NoSleep(living.safe_throw_at(throwtarget as atom, 10, 10, this, force: MOVE_FORCE_EXTREMELY_STRONG));
        visible_message(span_danger(I18n.T("[] repulses [] in a storm of paper!", this, living)));
        return dot;
    }
}

///A heretic item that spawns a barrier at the clicked turf, 3 uses
// tg: code/modules/antagonists/heretic/items/labyrinth_handbook.dm:23
public partial class obj_item_heretic_labyrinth_handbook : obj_item
{
    // tg: code/modules/antagonists/heretic/items/labyrinth_handbook.dm:49
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        var result = await base.examine(user, __extra) as DmList;
        if (!IS_HERETIC_OR_MONSTER(user))
            return result;
        Dm.append(result, span_hypnophrase(I18n.T("Materializes a barrier upon any tile in sight, which only you can pass through. Lasts 8 seconds.")));
        Dm.append(result, span_notice(I18n.T("It has <b>[]</b> charge\\s remaining.", charges)));
        return result;
    }

    // tg: code/modules/antagonists/heretic/items/labyrinth_handbook.dm:55
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (HAS_TRAIT(interacting_with, TRAIT_COMBAT_MODE_SKIP_INTERACTION))
            return NONE;
        return await ranged_interact_with_atom(interacting_with, user, modifiers);
    }

    // tg: code/modules/antagonists/heretic/items/labyrinth_handbook.dm:60
    public override async DmTask<object> ranged_interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!IS_HERETIC(user))
        {
            if (user is mob_living_carbon_human human_user)
            {
                to_chat(human_user, span_userdanger(I18n.T("Your mind burns as you stare deep into the book, a headache setting in like your brain is on fire!")));
                await human_user.adjust_organ_loss(ORGAN_SLOT_BRAIN, 30, 190);
                await human_user.add_mood_event("gates_of_mansus", typeof(datum_mood_event_gates_of_mansus));
                await human_user.dropItemToGround(this);
            }
            return ITEM_INTERACT_BLOCKING;
        }

        if (charges <= 0)
        {
            balloon_alert(user, I18n.T("no charges!"));
            return ITEM_INTERACT_BLOCKING;
        }

        var turf_target = get_turf(interacting_with);
        if (Dm.locate_type(barrier_type, turf_target.contents) != null)
        {
            user.balloon_alert(user, I18n.T("already occupied!"));
            return ITEM_INTERACT_BLOCKING;
        }
        turf_target.visible_message(span_warning(I18n.T("A storm of paper materializes!")));
        Dm.@new<obj_effect_temp_visual_paper_scatter>(turf_target);
        playsound(turf_target, Dm.resource("sound/effects/magic/smoke.ogg"), 30);
        Dm.@new(barrier_type, turf_target, user);
        charges--;
        Dm.append(charge_timers, _addtimer(Dm.@new<datum_callback>(this, nameof(recharge)), charge_time, TIMER_STOPPABLE,
            file: "code/modules/antagonists/heretic/items/labyrinth_handbook.dm", line: 82));
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/antagonists/heretic/items/labyrinth_handbook.dm:85
    public virtual void recharge()
    {
        charges = min(charges + 1, max_charges);
    }
}
