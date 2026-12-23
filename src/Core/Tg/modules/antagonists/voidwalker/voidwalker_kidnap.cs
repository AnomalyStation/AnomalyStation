// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/voidwalker/voidwalker_kidnap.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_voidwalker_voidwalker_kidnap;

namespace Anomaly.Core.Tg;

// The whole file: the void the voidwalker's victims are taken to (its landmarks and area, the map is
// _maps/templates/lazy_templates/voidwalker_void.dmm), the wisp a victim drives there to eat the wisp food and heal before being
// dumped back on the station, and the void energy cuffs. The var blocks, the area and the wisp food are generated.

public partial class datum_controller_global_vars
{
    /// A global assoc list for the drop of point
    // tg: code/modules/antagonists/voidwalker/voidwalker_kidnap.dm:2  GLOBAL_LIST_EMPTY(voidwalker_void)
    public DmList voidwalker_void;

    // tg: code/modules/antagonists/voidwalker/voidwalker_kidnap.dm:2
    public virtual void InitGlobalvoidwalker_void()
    {
        voidwalker_void = Dm.list();
        Dm.append(ref gvars_datum_init_order, "voidwalker_void");
    }
}

/// Lardmarks meant to designate where voidwalker kidnapees are sent
// tg: code/modules/antagonists/voidwalker/voidwalker_kidnap.dm:5
public partial class obj_effect_landmark_voidwalker_void : obj_effect_landmark
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_kidnap.dm:9
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Dm.append(ref GLOB.voidwalker_void, this);
        return dot;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_kidnap.dm:13
    public override object Destroy(float? force = null)
    {
        Dm.remove(GLOB.voidwalker_void, this);
        return base.Destroy(force);
    }
}

/// Mini car where people drive around in in their mangled corpse to heal a bit before they get dumped back on station
// tg: code/modules/antagonists/voidwalker/voidwalker_kidnap.dm:27
public partial class obj_effect_wisp_mobile : obj_effect
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_kidnap.dm:50
    public override async DmTask<object> Entered(atom_movable arrived = null, atom old_loc = null, DmList old_locs = null)
    {
        object dot = await base.Entered(arrived, old_loc, old_locs);

        if (!isliving(arrived))
            return dot;

        var driver = (mob_living)arrived;
        await driver.forceMove(this);
        driver.add_traits(wisp_driver_traits, REF(this));
        await add_atom_colour(random_color(), FIXED_COLOUR_PRIORITY);

        _addtimer(Dm.@new<datum_callback>(driver, nameof(atom_movable.forceMove), get_safe_random_station_turf_equal_weight()), 60 * SECONDS,
            file: "code/modules/antagonists/voidwalker/voidwalker_kidnap.dm", line: 61);
        return dot;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_kidnap.dm:63
    public override async DmTask<object> relaymove(mob_living user = null, object direction = null)
    {
        if (Dm.num(can_move) >= Dm.num(world.time))
            return null;
        can_move = world.time + move_delay;

        if (isturf(loc))
        {
            can_move = world.time + move_delay;
            await try_step_multiz(direction);
        }
        return null;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_kidnap.dm:72
    public override async DmTask<object> Moved(atom old_loc = null, object movement_dir = null, object forced = null, DmList old_locs = null, float? momentum_change = null)
    {
        object dot = await base.Moved(old_loc, movement_dir, forced, old_locs, momentum_change);

        await maybe_loop_us(movement_dir);

        var food = Dm.locate_type(food_type, loc) as datum;
        if (food == null)
            return dot;

        qdel(food);

        // make new food
        area our_area = get_area(this) as area;
        Dm.@new(food_type, pick(get_area_turfs(our_area)));

        var driver = Dm.locate_type(typeof(mob_living), contents) as mob_living;
        if (driver != null)
        {
            await driver.heal_ordered_damage(heal_per_food, Dm.list(BRUTE, BURN, OXY));
            playsound(this, Dm.resource("sound/misc/server-ready.ogg"), 50, TRUE, -1);
        }
        return dot;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_kidnap.dm:92
    public override async DmTask<object> Exited(atom_movable gone = null, object direction = null)
    {
        object dot = await base.Exited(gone, direction);

        gone.remove_traits(wisp_driver_traits, REF(this));
        to_chat(gone, span_boldwarning(I18n.T(Tx.you_feel_watched)));
        qdel(this);
        return dot;
    }

    /// Loop us around, maybe, if we're going to bump into a wall
    // tg: code/modules/antagonists/voidwalker/voidwalker_kidnap.dm:100
    public virtual async DmTask maybe_loop_us(object movement_dir = null)
    {
        turf check_turf = get_step(get_turf(this), Dm.num(movement_dir));
        if (!Dm.truthy(check_turf?.density)) //we're not facing a wall, so dont do anything
            return;

        // Loop us to the other side
        object reversed_dir = turn(movement_dir, 180);
        check_turf = get_turf(this);

        while (!Dm.truthy(check_turf.density))
            check_turf = get_step(check_turf, Dm.num(reversed_dir));

        // We found the wall on the opposite side, so take two steps back (one to get off the wall, another to not be wall adjacent)
        check_turf = get_step(get_step(check_turf, Dm.num(movement_dir)), Dm.num(movement_dir));
        await forceMove(check_turf);
    }
}
