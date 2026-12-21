// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/wolves_among_sheep.dm and
// code/datums/proximity_monitor/fields/heretic_arena.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
/*!
 * Contains the spell "Wolves among Sheep"
 * Handles the creation of the "arena", in terms of visuals. Banishes windows/airlocks and puts down the floors
 * For the functionality of the spell itself see [/obj/effect/abstract/heretic_arena] which is created during [/proc/create_arena()]
 */
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/datums/proximity_monitor/fields/heretic_arena.dm:1  GLOBAL_LIST_EMPTY(heretic_arenas)
public partial class datum_controller_global_vars
{
    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:1
    public DmList heretic_arenas;

    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:1
    public virtual void InitGlobalheretic_arenas()
    {
        heretic_arenas = Dm.list();
        Dm.append(ref gvars_datum_init_order, "heretic_arenas");
    }
}

// tg: code/modules/antagonists/heretic/magic/wolves_among_sheep.dm:7
public partial class datum_action_cooldown_spell_wolves_among_sheep : datum_action_cooldown_spell
{
    // tg: code/modules/antagonists/heretic/magic/wolves_among_sheep.dm:37
    public override async DmTask<object> cast(atom cast_on = null)
    {
        object dot = await base.cast(cast_on);
        center_turf = get_turf(owner);
        playsound(center_turf, "sound/machines/airlock/airlockopen.ogg", 750, TRUE);
        to_transform = Dm.list();
        _addtimer(Dm.@new<datum_callback>(this, nameof(create_arena), center_turf), 1 * SECONDS, file: "code/modules/antagonists/heretic/magic/wolves_among_sheep.dm", line: 41);
        revert_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(revert_effects)), 61 * SECONDS, TIMER_STOPPABLE, file: "code/modules/antagonists/heretic/magic/wolves_among_sheep.dm", line: 42); // 1 second to spread out, 60 seconds to fight

        // Loop to make the spreading floor effect before finalizing our arena
        foreach (turf transform_turf in Dm.each<turf>(RANGE_TURFS(max_range, center_turf)))
        {
            float turf_distance = Dm.num(get_dist(center_turf, transform_turf));
            if (turf_distance > greatest_dist)
            {
                greatest_dist = turf_distance;
                if (greatest_dist > Dm.num(max_range))
                    stack_trace(Dm.text("greatest_dist ([]) has somehow exceeded the expected maximum range ([])", greatest_dist, max_range), "code/modules/antagonists/heretic/magic/wolves_among_sheep.dm", 49);
            }
            string key = Dm.text("[]", turf_distance);
            if (to_transform[key] == null)
                to_transform[key] = Dm.list();
            Dm.append(to_transform[key] as DmList, transform_turf);
        }
        for (int iterator = 1; iterator <= greatest_dist; iterator++)
        {
            string key = Dm.text("[]", iterator);
            if (to_transform[key] == null)
                continue;
            _addtimer(Dm.@new<datum_callback>(this, nameof(apply_visual), to_transform[key]), 1 * iterator, file: "code/modules/antagonists/heretic/magic/wolves_among_sheep.dm", line: 57); // 0.9 SECONDS to convert our area
        }

        // Loop doesnt catch src.loc so we have to handle it manually
        await apply_visual(Dm.list(center_turf));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/magic/wolves_among_sheep.dm:64
    public override async DmTask<object> can_cast_spell(float? feedback = null)
    {
        object dot = await base.can_cast_spell(feedback);
        foreach (atom nearby_arena in Dm.each<atom>(GLOB.heretic_arenas))
        {
            // We can't allow arenas to overlap because they break each other during cleanup.
            // If any future coder wants to allow arenas to merge or fight like domains, feel free to implement it.
            if (Dm.num(get_dist(owner, nearby_arena)) <= 25)
            {
                if (Dm.truthy(feedback))
                    owner.balloon_alert(owner, I18n.T("another arena nearby!"));
                return FALSE;
            }
        }
        return dot;
    }

    /// Applies a visual to each turf
    // tg: code/modules/antagonists/heretic/magic/wolves_among_sheep.dm:76
    public virtual async DmTask apply_visual(DmList turfs = null)
    {
        foreach (turf target in Dm.each<turf>(turfs))
        {
            if (isopenturf(target))
            {
                string turf_icon = Dm.text("rose_stone_[]", pick(1, 2, 3, 4, 5, 6, 7, 8));
                target.add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_everyone), "heretic_arena", image(icon: Dm.resource("icons/turf/floors/rose_stone_turf.dmi"), loc: target, icon_state: turf_icon, layer: ABOVE_OPEN_TURF_LAYER));
            }
            else if (isclosedturf(target))
            {
                string wall_icon = Dm.text("rose_stone_[]", pick(1, 2, 3, 4, 5, 6, 7, 8));
                target.add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_everyone), "heretic_arena", image(icon: Dm.resource("icons/turf/walls/rose_stone_wall.dmi"), loc: target, icon_state: wall_icon, layer: ABOVE_OPEN_TURF_LAYER));
            }

            target.turf_flags = Dm.num(Dm.bitor(target.turf_flags, NOJAUNT)); // We make the arena a NOJAUNT area so that stinky people cannot teleport in

            // Phase out the doors (restore them afterwards)
            foreach (obj_machinery_door_airlock to_banish in Dm.each<obj_machinery_door_airlock>(target.contents))
            {
                Dm.append(banished_airlocks, to_banish);
                banished_airlocks[to_banish] = to_banish.loc;
                await to_banish.moveToNullspace();
            }
            // Windows will also get an alt appearance
            foreach (obj_structure_window to_change in Dm.each<obj_structure_window>(target.contents))
                to_change.add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_everyone), "heretic_arena", image(icon: Dm.resource("icons/obj/structures.dmi"), loc: to_change, icon_state: "stone_window_pane", layer: ABOVE_OPEN_TURF_LAYER));
        }
    }

    /// Sets up the proximity monitor which handles things that are within the area and leave once they get someone to crit
    // tg: code/modules/antagonists/heretic/magic/wolves_among_sheep.dm:98
    public virtual async DmTask create_arena(turf target = null)
    {
        RegisterSignal(owner, COMSIG_MOB_STATCHANGE, nameof(on_caster_crit), @override: TRUE); // tg logs an "overridden" stack trace here: the action already listens for the stat change

        // This is where most of the funcionality of the spell is
        ongoing_arena = await Dm.new_async<obj_effect_abstract_heretic_arena>(target, max_range, 60 * SECONDS, owner);
        RegisterSignal(ongoing_arena as datum, COMSIG_QDELETING, nameof(on_arena_delete));
    }

    /// Clears the timer if the arena is deleted
    // tg: code/modules/antagonists/heretic/magic/wolves_among_sheep.dm:106
    [SignalHandler]
    public virtual void on_arena_delete(datum source = null, object force = null)
    {
        deltimer(revert_timer);
        ongoing_arena = null;
        revert_effects();
    }

    /// If the caster goes into crit, the arena falls apart right away
    // tg: code/modules/antagonists/heretic/magic/wolves_among_sheep.dm:113
    [SignalHandler]
    public virtual void on_caster_crit(datum source = null, object new_stat = null, object old_stat = null)
    {
        if (Dm.num(new_stat) < SOFT_CRIT)
            return;
        deltimer(revert_timer);
        revert_effects();
    }

    /// Undoes our changes
    // tg: code/modules/antagonists/heretic/magic/wolves_among_sheep.dm:120
    public virtual void revert_effects()
    {
        UnregisterSignal(owner, COMSIG_MOB_STATCHANGE);
        for (int iterator = 1; iterator <= greatest_dist; iterator++)
        {
            float backwards_iterator = greatest_dist - iterator + 1; //We go backwards
            string key = Dm.text("[]", backwards_iterator);
            if (to_transform[key] == null)
                continue;
            _addtimer(Dm.@new<datum_callback>(this, nameof(revert_terrain), to_transform[key]), 1 * iterator, file: "code/modules/antagonists/heretic/magic/wolves_among_sheep.dm", line: 126);
        }
        _addtimer(Dm.@new<datum_callback>(this, nameof(revert_terrain), Dm.list(center_turf)), 1 * SECONDS, file: "code/modules/antagonists/heretic/magic/wolves_among_sheep.dm", line: 127);
        if (ongoing_arena != null)
            QDEL_NULL(ref ongoing_arena);
    }

    /// Transforms all the turfs and restores the airlocks
    // tg: code/modules/antagonists/heretic/magic/wolves_among_sheep.dm:131
    public virtual async DmTask revert_terrain(DmList turfs = null)
    {
        foreach (turf target in Dm.each<turf>(turfs))
        {
            target.remove_alt_appearance("heretic_arena");
            target.turf_flags = Dm.initial(target, (turf p) => p.turf_flags); // Restore flags to what they were
            foreach (obj_structure_window to_revert in Dm.each<obj_structure_window>(target.contents))
                to_revert.remove_alt_appearance("heretic_arena");
        }
        foreach (obj_machinery_door_airlock to_restore in Dm.each<obj_machinery_door_airlock>(banished_airlocks))
        {
            await to_restore.forceMove(banished_airlocks[to_restore] as atom);
            Dm.remove(banished_airlocks, to_restore);
        }
    }
}

// Invisible effect that doesnt exist outside of containing the prox monitor
// tg: code/datums/proximity_monitor/fields/heretic_arena.dm:4
public partial class obj_effect_abstract_heretic_arena : obj_effect_abstract
{
    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:16
    [DmParams("mapload", "range", "duration", "caster")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        object range = Dm.arg(__extra, 0);
        object duration = Dm.arg(__extra, 1);
        arena = Waiting.NoSleep(Dm.new_async<datum_proximity_monitor_advanced_heretic_arena>(this, range)) as datum_proximity_monitor_advanced_heretic_arena;
        _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), this), Dm.num(duration), file: "code/datums/proximity_monitor/fields/heretic_arena.dm", line: 18); // QDEL_IN
        arena.set_caster(Dm.arg(__extra, 2) as atom);
        Dm.append(GLOB.heretic_arenas, this);
        return dot;
    }

    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:22
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref arena);
        Dm.remove(GLOB.heretic_arenas, this);
        return base.Destroy(force);
    }
}

// tg: code/datums/proximity_monitor/fields/heretic_arena.dm:28
public partial class datum_proximity_monitor_advanced_heretic_arena : datum_proximity_monitor_advanced
{
    /// List of immunities given to our combatants
    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:37
    public static readonly DmList given_immunities = Dm.list(
        TRAIT_BOMBIMMUNE,
        TRAIT_IGNORESLOWDOWN,
        TRAIT_NO_SLIP_ALL,
        TRAIT_NOBREATH,
        TRAIT_PIERCEIMMUNE,
        TRAIT_PUSHIMMUNE,
        TRAIT_RADIMMUNE,
        TRAIT_RESISTCOLD,
        TRAIT_RESISTHEAT,
        TRAIT_RESISTHIGHPRESSURE,
        TRAIT_RESISTLOWPRESSURE,
        TRAIT_SHOCKIMMUNE,
        TRAIT_SLEEPIMMUNE,
        TRAIT_STUNIMMUNE,
        TRAIT_FORCED_GRAVITY);

    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:56
    [DmParams("_host", "range", "_ignore_if_not_on_turf")]
    public override async DmTask New(params object[] __extra)
    {
        object range = Dm.arg(__extra, 1);
        await base.New(__extra);
        recalculate_field(full_recalc: TRUE);
        var things_in_range = this.host == null ? Dm.list() : range_list(range);
        foreach (mob_living_carbon_human human_in_range in Dm.each<mob_living_carbon_human>(things_in_range))
        {
            human_in_range.add_traits(given_immunities, HERETIC_ARENA_TRAIT);
            Dm.append(contained_mobs, human_in_range);
            if (!IS_HERETIC(human_in_range))
            {
                var new_blade = Dm.@new<obj_item_melee_sickly_blade_training>(get_turf(human_in_range));
                Dm.append(welfare_blades, new_blade);
                Waiting.Detach(human_in_range.put_in_hands(new_blade));
                to_chat(human_in_range, span_boldbig(I18n.T("Escape is impossible. The only way out is to defeat another participant in this battle to the death.")));
                human_in_range.balloon_alert(human_in_range, I18n.T("start killing!"));
            }
            await human_in_range.apply_status_effect(typeof(datum_status_effect_arena_tracker));
            RegisterSignal(human_in_range, COMSIG_CAN_Z_MOVE, nameof(on_try_z_move));
            RegisterSignal(human_in_range, COMSIG_LADDER_TRAVEL, nameof(on_try_ladder));
            RegisterSignal(human_in_range, COMSIG_MOVABLE_PRE_MOVE, nameof(on_pre_move));
            RegisterSignal(human_in_range, COMSIG_MOVABLE_POST_TELEPORT, nameof(on_teleport));
        }
    }

    /// tg's range(range): everything within the radius around the arena's centre
    private DmList range_list(object radius) => range(radius, get_turf(host)) as DmList;

    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:77
    public override object Destroy(float? force = null)
    {
        foreach (mob_living_carbon_human mob in Dm.each<mob_living_carbon_human>(contained_mobs))
        {
            mob.remove_traits(given_immunities, HERETIC_ARENA_TRAIT);
            mob.remove_status_effect(typeof(datum_status_effect_arena_tracker));
            UnregisterSignal(mob, Dm.list(COMSIG_CAN_Z_MOVE, COMSIG_LADDER_TRAVEL, COMSIG_MOVABLE_PRE_MOVE, COMSIG_MOVABLE_POST_TELEPORT));
            to_chat(mob, span_boldbig(I18n.T("Your bloodlust is sated.")));
            mob.balloon_alert(mob, I18n.T("escape the arena!"));
        }
        foreach (turf to_restore in Dm.each<turf>(border_walls))
            Waiting.NoSleep(to_restore.ChangeTurf(border_walls[to_restore] as Type));
        foreach (obj to_refund in Dm.each<obj>(welfare_blades))
            qdel(to_refund);
        arena_caster = null;
        return base.Destroy(force);
    }

    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:90
    public override void setup_edge_turf(turf target = null)
    {
        base.setup_edge_turf(target);
        Type old_turf = target.GetType();
        // TURF-IDENTITY: tg goes on using the replaced turf; the wall that took its place is what the arena restores later
        if (Waiting.NoSleep(target.ChangeTurf(typeof(turf_closed_indestructible_heretic_wall))) is not turf wall)
            return;
        Dm.append(border_walls, wall);
        border_walls[wall] = old_turf;
    }

    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:97
    public override void field_edge_uncrossed(atom_movable movable = null, turf old_location = null, turf new_location = null)
    {
        if (!isliving(movable))
            return;
        var living_mob = (mob_living)movable;
        _addtimer(Dm.@new<datum_callback>(living_mob, nameof(mob_living.remove_status_effect), typeof(datum_status_effect_arena_tracker)), 10 * SECONDS, file: "code/datums/proximity_monitor/fields/heretic_arena.dm", line: 100);
        living_mob.remove_traits(given_immunities, HERETIC_ARENA_TRAIT);
        if (living_mob == arena_caster)
            _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), host), 3 * SECONDS, file: "code/datums/proximity_monitor/fields/heretic_arena.dm", line: 103); // QDEL_IN
    }

    /// Prevents using ladders
    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:106
    [SignalHandler]
    public virtual object on_try_ladder(mob climber = null)
    {
        return LADDER_TRAVEL_BLOCK;
    }

    /// If we try to enter a space turf that has a mirage, we will block the movement
    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:111
    public virtual object on_pre_move(atom_movable mover = null, atom newloc = null)
    {
        if (Dm.locate<atom_movable_mirage_holder>(newloc.contents) != null)
            return COMPONENT_MOVABLE_BLOCK_PRE_MOVE;
        return null;
    }

    /// Blocks Z movement to new z levels
    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:116
    [SignalHandler]
    public virtual object on_try_z_move(atom_movable source = null, turf start = null, turf destination = null)
    {
        if (start.z == destination.z)
            return null;
        return COMPONENT_CANT_Z_MOVE;
    }

    /// If our caster teleports away (after winning presumably) we'll collapse the arena so that it doens't needlessly linger
    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:123
    public virtual void on_teleport(atom teleportee = null, atom destination = null, object channel = null)
    {
        if (teleportee == arena_caster)
            qdel(host);
    }

    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:127
    public virtual void set_caster(atom caster = null)
    {
        arena_caster = caster;
    }
}

// tg: code/datums/proximity_monitor/fields/heretic_arena.dm:130
public partial class turf_closed_indestructible_heretic_wall : turf_closed_indestructible
{
    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:138
    public override async DmTask<object> CanAllowThrough(atom_movable mover = null, object border_dir = null)
    {
        if (isliving(mover))
        {
            var living_mover = (mob_living)mover;
            if (living_mover.has_status_effect(typeof(datum_status_effect_arena_tracker)) is datum_status_effect_arena_tracker tracker && Dm.truthy(tracker.arena_victor))
                return TRUE;
        }
        return await base.CanAllowThrough(mover, border_dir);
    }

    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:146
    public override object Bumped(atom_movable bumped_atom = null)
    {
        object dot = base.Bumped(bumped_atom);
        if (!isliving(bumped_atom))
            return dot;
        var living_mob = (mob_living)bumped_atom;
        var target = get_edge_target_turf(living_mob, Dm.num(get_dir(this, get_step_away(living_mob, this)))) as atom;
        Waiting.NoSleep(living_mob.throw_at(target, 4, 5));
        to_chat(living_mob, span_userdanger(I18n.T("The wall repels you with tremendous force!")));
        return dot;
    }
}

/**
 * Status applied to every mob in the heretic arena.
 * Tracks the last person to damage owner.
 * When owner enters crit, we send a signal to last_attacker status so they can leave the arena
 */
// tg: code/datums/proximity_monitor/fields/heretic_arena.dm:197
public partial class datum_status_effect_arena_tracker : datum_status_effect
{
    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:212
    public override async DmTask<object> on_apply(params object[] __extra)
    {
        RegisterSignal(owner, COMSIG_MOB_STATCHANGE, nameof(on_enter_crit));
        RegisterSignal(owner, COMSIG_MOVABLE_IMPACT_ZONE, nameof(on_impact_zone));
        RegisterSignal(owner, COMSIG_MOB_APPLY_DAMAGE, nameof(damage_taken));
        owner.add_traits(Dm.list(TRAIT_ELDRITCH_ARENA_PARTICIPANT, TRAIT_NO_TELEPORT), TRAIT_STATUS_EFFECT(id));
        crown_overlay = mutable_appearance(Dm.resource("icons/mob/effects/crown.dmi"), "arena_fighter", -HALO_LAYER) as mutable_appearance;
        crown_overlay.pixel_z = 24;
        if (ishuman(owner))
        {
            var human_parent = (mob_living_carbon_human)owner;
            human_parent.apply_height(crown_overlay, UPPER_BODY);
            var human_head = human_parent.get_bodypart(BODY_ZONE_HEAD) as obj_item_bodypart_head;
            human_head?.worn_head_offset?.apply_offset(crown_overlay);
        }
        owner.add_overlay(crown_overlay);
        return TRUE;
    }

    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:227
    public override async DmTask<object> on_remove()
    {
        UnregisterSignal(owner, Dm.list(COMSIG_MOB_STATCHANGE, COMSIG_MOB_APPLY_DAMAGE));
        owner.remove_traits(Dm.list(TRAIT_ELDRITCH_ARENA_PARTICIPANT, TRAIT_NO_TELEPORT), TRAIT_STATUS_EFFECT(id));
        owner.cut_overlay(crown_overlay);
        crown_overlay = null;
        return null;
    }

    // If our last attacker is an arena participant, we let them know they've scored a critical hit
    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:234
    [SignalHandler]
    public virtual void on_enter_crit(mob owner = null, object new_stat = null, object old_stat = null)
    {
        if (Dm.num(new_stat) < SOFT_CRIT)
            return;
        if (last_attacker == null)
            return; // Safety check in case they somehow enter crit with *nobody* attacking them
        var our_attacker = last_attacker.resolve() as mob_living;
        if (!isliving(our_attacker) || our_attacker == owner) // We don't allow people to crit themselves as a valid way to escape
            return;
        if (our_attacker.has_status_effect(typeof(datum_status_effect_arena_tracker)) is not datum_status_effect_arena_tracker their_tracker)
            return; // Somebody killed us who isn't an arena participant
        Waiting.NoSleep(their_tracker.on_crit_somebody());
    }

    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:246
    [SignalHandler]
    public virtual void damage_taken(datum source = null, object damage_amount = null, object damagetype = null, object def_zone = null, object blocked = null, object wound_bonus = null, object exposed_wound_bonus = null, object sharpness = null, object attack_direction = null, object attacking_item = null, object wound_clothing = null)
    {
        if (attacking_item == null)
            return;
        if (attacking_item is not obj attacking_object)
            return;

        // Track being hit by a mob holding a stick
        if (ismob(attacking_object.loc))
        {
            last_attacker = WEAKREF(attacking_object.loc as datum) as datum_weakref;
            return;
        }

        // Edge case. If our attacking_item is a gun which the owner has dropped we need to find out who shot us
        // Track being hit by a mob shooting a stick
        if (attacking_object is obj_projectile attacking_projectile)
        {
            if (ismob(attacking_projectile.firer))
                last_attacker = WEAKREF(attacking_projectile.firer as datum) as datum_weakref;
        }
    }

    ///Called when impacted by something thrown at us, setting the last attacker to the person throwing the item.
    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:273
    [SignalHandler]
    public virtual void on_impact_zone(atom source = null, mob_living hitby = null, object zone = null, object blocked = null, datum_thrownthing throwingdatum = null)
    {
        // Track being hit by a mob throwing a stick
        if (!isitem(throwingdatum?.thrownthing))
            return;
        var thrown_by = throwingdatum.get_thrower();
        if (ismob(thrown_by))
            last_attacker = WEAKREF(thrown_by as datum) as datum_weakref;
    }

    /// Called when you crit somebody to update your crown
    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:156
    public virtual async DmTask on_crit_somebody()
    {
        owner.cut_overlay(crown_overlay);
        crown_overlay = mutable_appearance(Dm.resource("icons/mob/effects/crown.dmi"), "arena_victor", -HALO_LAYER) as mutable_appearance;
        crown_overlay.pixel_z = 24;
        if (ishuman(owner))
        {
            var human_parent = (mob_living_carbon_human)owner;
            human_parent.apply_height(crown_overlay, UPPER_BODY);
            var human_head = human_parent.get_bodypart(BODY_ZONE_HEAD) as obj_item_bodypart_head;
            human_head?.worn_head_offset?.apply_offset(crown_overlay);
        }
        owner.add_overlay(crown_overlay);
        owner.remove_traits(Dm.list(TRAIT_ELDRITCH_ARENA_PARTICIPANT, TRAIT_NO_TELEPORT), TRAIT_STATUS_EFFECT(id));
        crit_count++;

        // The mansus celebrates your efforts
        if (IS_HERETIC(owner))
        {
            // enemies are given 17 force 0 ap blades, heretics have 50 armor: meaning 30 healing reverses about 4 hits of damage
            await owner.heal_overall_damage(round(30 / crit_count, DAMAGE_PRECISION), round(30 / crit_count, DAMAGE_PRECISION));
            await owner.adjust_tox_loss(round(-20 / crit_count, DAMAGE_PRECISION), forced: TRUE); // Slime heretics everywhere...
            await owner.adjust_oxy_loss(round(-20 / crit_count, DAMAGE_PRECISION), forced: TRUE);
            if (owner is mob_living_carbon carbon_owner)
            {
                foreach (datum_wound wound in Dm.each<datum_wound>(carbon_owner.all_wounds))
                    await wound.remove_wound();
            }
            if (crit_count == 3)
            {
                var our_heretic = GET_HERETIC(owner) as datum_antagonist_heretic;
                var our_knowledge = our_heretic.get_knowledge(typeof(datum_heretic_knowledge_spell_wolves_among_sheep)) as datum_heretic_knowledge_spell_wolves_among_sheep;
                if (our_knowledge != null)
                    await our_knowledge.add_charges(1);
            }
        }

        if (Dm.truthy(arena_victor)) // No need to spam if we've already killed at least 1 person
            return;
        if (IS_HERETIC(owner))
            to_chat(owner, span_big(span_hypnophrase(I18n.T("The mansus is pleased with your performance, you may leave now."))));
        else
            to_chat(owner, span_big(span_hypnophrase(I18n.T("You have done well, you may leave now."))));
        arena_victor = TRUE;
    }
}

// tg: code/datums/proximity_monitor/fields/heretic_arena.dm:290
public partial class datum_antagonist_heretic_arena_participant : datum_antagonist
{
    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:299
    public override async DmTask on_gain()
    {
        await forge_objectives();
        await base.on_gain();
    }

    // tg: code/datums/proximity_monitor/fields/heretic_arena.dm:303
    public override async DmTask forge_objectives(params object[] __extra)
    {
        var survive = Dm.@new<datum_objective>();
        survive.owner = owner;
        survive.explanation_text = I18n.T("You have been trapped in an arena. The only way out is to slaughter someone else. Kill your captor, or betray your friends - the choice is yours.");
        Dm.append(objectives, survive);
        var fight_to_escape = Dm.@new<datum_objective>();
        fight_to_escape.owner = owner;
        fight_to_escape.explanation_text = I18n.T("Escape is impossible. The only way out is to defeat another participant in this battle to the death. A weapon has been bestowed unto you, granting you a fighting chance, it would be quite a shame were you to attempt to break it.");
        Dm.append(objectives, fight_to_escape);
        await DmTask.CompletedTask;
    }
}
