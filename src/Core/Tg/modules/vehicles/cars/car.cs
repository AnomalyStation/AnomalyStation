// Translated from tgstation (snapshot 1d99bd7f): code/modules/vehicles/cars/car.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_vehicles_cars_car;

namespace Anomaly.Core.Tg;

// The whole file: the base car, a sealed vehicle driven with a key whose move cadence, engine sound and trunk it handles itself (it has
// no riding component): a car that can kidnap lets a driver stuff a person lying in front of it into the trunk, and the people inside
// it push their way out, or tip out at once if they are not kidnapped. The var block is generated.

// tg: code/modules/vehicles/cars/car.dm:2
public partial class obj_vehicle_sealed_car : obj_vehicle_sealed
{
    // tg: code/modules/vehicles/cars/car.dm:21
    public override void generate_actions()
    {
        base.generate_actions();
        if (key_type != null)
            initialize_controller_action_type(typeof(datum_action_vehicle_sealed_remove_key), VEHICLE_CONTROL_DRIVE);
        if (Dm.truthy(Dm.bitand(car_traits, CAN_KIDNAP)))
            initialize_controller_action_type(typeof(datum_action_vehicle_sealed_dump_kidnapped_mobs), VEHICLE_CONTROL_DRIVE);
    }

    // tg: code/modules/vehicles/cars/car.dm:27
    public override async DmTask<object> mouse_drop_receive(atom dropping = null, mob user = null, object @params = null)
    {
        if (!isliving(user) || (HAS_TRAIT(user, TRAIT_HANDS_BLOCKED) && !is_driver(user)))
            return null;
        if (Dm.truthy(Dm.bitand(car_traits, CAN_KIDNAP)) && isliving(dropping) && user != dropping)
        {
            mob_living kidnapped = (mob_living)dropping;
            kidnapped.visible_message(span_warning(I18n.T(Tx.starts_forcing_into, user, kidnapped, this)));
            await mob_try_forced_enter(user, kidnapped);
        }
        return await base.mouse_drop_receive(dropping, user, @params);
    }

    // The kidnapped pushes against the trunk for escape_time; anyone else is let out at once. (tg returns whether the exit happened; no
    // caller of ours reads it.)
    // tg: code/modules/vehicles/cars/car.dm:35
    public override async DmTask mob_try_exit(mob future_pedestrian = null, mob user = null, object silent = null, object randomstep = null)
    {
        silent ??= FALSE;
        if (future_pedestrian != user || !Dm.truthy(Dm.bitand(LAZYACCESS(occupants, future_pedestrian), VEHICLE_CONTROL_KIDNAPPED)))
        {
            await mob_exit(future_pedestrian, silent);
            return;
        }
        if (Dm.num(escape_time) > 0)
        {
            to_chat(user, span_notice(I18n.T(Tx.you_push_against_the_back_of_s, this)));
            if (!Dm.truthy(await do_after(user, escape_time, target: this)))
                return;
        }
        to_chat(user, span_danger(I18n.T(Tx.gets_out_of, user, this)));
        await mob_exit(future_pedestrian, silent);
    }

    // tg: code/modules/vehicles/cars/car.dm:46
    public override async DmTask<object> attack_hand(mob user = null, DmList modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_hand(user, modifiers, __extra);
        if (!Dm.truthy(Dm.bitand(car_traits, CAN_KIDNAP)))
            return dot;
        to_chat(user, span_notice(I18n.T(Tx.you_start_opening_s_trunk, this)));
        if (!Dm.truthy(await do_after(user, 30)))
            return dot;
        if (Dm.truthy(return_amount_of_controllers_with_flag(VEHICLE_CONTROL_KIDNAPPED)))
        {
            to_chat(user, span_notice(I18n.T(Tx.the_people_stuck_in_s_trunk_all, this)));
            await dump_specific_mobs(VEHICLE_CONTROL_KIDNAPPED);
            return dot;
        }
        to_chat(user, span_notice(I18n.T(Tx.it_seems_s_trunk_was_empty, this)));
        return dot;
    }

    ///attempts to force a mob into the car
    // tg: code/modules/vehicles/cars/car.dm:59
    public virtual async DmTask<object> mob_try_forced_enter(mob forcer = null, mob kidnapped = null, object silent = null)
    {
        silent ??= FALSE;
        if (occupant_amount() >= Dm.num(max_occupants))
            return FALSE;
        atom old_loc = loc;
        object enter_delay__1 = get_enter_delay(kidnapped);
        if (Dm.eq(enter_delay__1, 0) || Dm.truthy(await do_after(forcer, enter_delay__1, kidnapped, extra_checks: Dm.@new<datum_callback>(this, nameof(is_car_stationary), old_loc))))
        {
            await mob_forced_enter(kidnapped, silent);
            return TRUE;
        }
        return FALSE;
    }

    ///Callback proc to check for
    // tg: code/modules/vehicles/cars/car.dm:70
    public virtual object is_car_stationary(atom old_loc = null) => old_loc == loc ? TRUE : FALSE;

    ///Proc called when someone is forcefully stuffedd into a car
    // tg: code/modules/vehicles/cars/car.dm:74
    public virtual async DmTask mob_forced_enter(mob kidnapped = null, object silent = null)
    {
        silent ??= FALSE;
        if (!Dm.truthy(silent))
        {
            kidnapped.visible_message(span_warning(I18n.T(Tx.is_forced_into, kidnapped, this)));
            if (Dm.truthy(forced_enter_sound))
                playsound(this, forced_enter_sound, 70, TRUE, MEDIUM_RANGE_SOUND_EXTRARANGE);
        }
        await kidnapped.forceMove(this);
        await add_occupant(kidnapped, VEHICLE_CONTROL_KIDNAPPED, TRUE);
    }

    // tg: code/modules/vehicles/cars/car.dm:82
    public override async DmTask atom_destruction(object damage_flag = null)
    {
        await explosion(this, heavy_impact_range: 1, light_impact_range: 2, flash_range: 3, adminlog: 0);
        log_message(Dm.text("[] exploded due to destruction", this), LOG_ATTACK);
        await base.atom_destruction(damage_flag);
    }

    // tg: code/modules/vehicles/cars/car.dm:87
    public override async DmTask<object> relaymove(mob_living user = null, object direction = null)
    {
        if (is_driver(user) && Dm.truthy(canmove) && (key_type == null || Dm.truthy(istype(inserted_key, key_type))))
            await vehicle_move(direction);
        return TRUE;
    }

    // tg: code/modules/vehicles/cars/car.dm:92
    public override async DmTask<object> vehicle_move(object direction = null, object forcerotate = null)
    {
        if (!(cooldown_vehicle_move <= world.time)) // !COOLDOWN_FINISHED
            return FALSE;
        cooldown_vehicle_move = world.time + vehicle_move_delay; // COOLDOWN_START

        if (enginesound_cooldown <= world.time)
        {
            enginesound_cooldown = world.time + engine_sound_length;
            playsound(get_turf(this), engine_sound, 100, TRUE);
        }

        if (trailer != null)
        {
            object dir_to_move = get_dir(trailer.loc, loc);
            object did_move = await try_step_multiz(direction);
            if (Dm.truthy(did_move))
                await step(trailer, Dm.num(dir_to_move));
            return did_move;
        }
        after_move(direction);
        return await try_step_multiz(direction);
    }
}
