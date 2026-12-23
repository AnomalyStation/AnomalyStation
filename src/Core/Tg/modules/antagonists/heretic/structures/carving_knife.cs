// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/structures/carving_knife.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The rune carver, a heretic knife that carves up to three rune traps into the floor, its Rune Break action and the three
// carvings: the nearly invisible alert rune, the grasping rune and the mad rune.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_structures_carving_knife;

namespace Anomaly.Core.Tg;

// The rune carver, a heretic knife that can draw rune traps.
// tg: code/modules/antagonists/heretic/structures/carving_knife.dm:2
public partial class obj_item_melee_rune_carver : obj_item_melee
{
    /// Turfs that you cannot draw carvings on (tg's static typecache; the three roots are checked with istype, which takes
    /// their subtypes as the typecache does).
    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:28
    public static bool is_blacklisted_turf(atom target)
        => istype(target, typeof(turf_open_space)) || istype(target, typeof(turf_open_openspace)) || istype(target, typeof(turf_open_lava));

    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:32
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        alt_continuous = string_list(alt_continuous) as DmList;
        alt_simple = string_list(alt_simple) as DmList;
        Waiting.NoSleep(AddComponent(typeof(datum_component_alternative_sharpness), SHARP_POINTY, alt_continuous, alt_simple));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:47
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        DmList dot = await base.examine(user, __extra) as DmList ?? Dm.list();
        if (!IS_HERETIC_OR_MONSTER(user) && !isobserver(user))
            return dot;

        Dm.append(ref dot, span_notice(I18n.T(Tx.total_carvings_have_been_drawn, current_runes.len, max_rune_amt)));
        Dm.append(ref dot, span_info(I18n.T(Tx.the_following_runes_can_be_carved)));
        foreach (Type trap in Dm.each<Type>(subtypesof(typeof(obj_structure_trap_eldritch))))
        {
            string potion_string = span_info(I18n.T(Tx.the,
                Dm.initial(trap, (obj_structure_trap_eldritch t) => t.name),
                Dm.initial(trap, (obj_structure_trap_eldritch t) => t.carver_tip)));
            Dm.append(ref dot, potion_string);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:58
    public override DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!IS_HERETIC_OR_MONSTER(user))
            return DmTask<object>.FromResult(NONE);
        if (!isopenturf(interacting_with) || is_blacklisted_turf(interacting_with))
            return DmTask<object>.FromResult(NONE);

        Waiting.Detach(try_carve_rune((turf_open)interacting_with, user)); // INVOKE_ASYNC
        return DmTask<object>.FromResult(ITEM_INTERACT_SUCCESS);
    }

    /*
     * Begin trying to carve a rune. Go through a few checks, then call do_carve_rune if successful.
     */
    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:70
    public virtual async DmTask try_carve_rune(turf_open target_turf = null, mob user = null)
    {
        if (Dm.truthy(drawing))
        {
            target_turf.balloon_alert(user, I18n.T(Tx.already_carving));
            return;
        }

        if (Dm.locate_type(typeof(obj_structure_trap_eldritch), range(1, target_turf)) != null)
        {
            target_turf.balloon_alert(user, I18n.T(Tx.to_close_to_another_carving));
            return;
        }

        foreach (datum_weakref rune_ref in Dm.each<datum_weakref>(current_runes))
        {
            if (rune_ref?.resolve() == null)
                Dm.remove(current_runes, rune_ref);
        }

        if (current_runes.len >= max_rune_amt)
        {
            target_turf.balloon_alert(user, I18n.T(Tx.too_many_carvings));
            return;
        }

        drawing = TRUE;
        await do_carve_rune(target_turf, user);
        drawing = FALSE;
    }

    /*
     * The actual proc that handles selecting the rune to draw and creating it.
     */
    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:93
    public virtual async DmTask do_carve_rune(turf_open target_turf = null, mob user = null)
    {
        // tg caches these two lists in statics; they are cheap to build, so they are built per use here.
        // Assoc list of [name] to [image] for the radial (to show tooltips)
        DmList choices = Dm.list();
        // Assoc list of [name] to [path] for after the radial
        DmList names_to_path = Dm.list();
        foreach (Type trap in Dm.each<Type>(subtypesof(typeof(obj_structure_trap_eldritch))))
        {
            string trap_name = Dm.initial(trap, (obj_structure_trap_eldritch t) => t.name);
            names_to_path[trap_name] = trap;
            choices[trap_name] = image(icon: Dm.initial(trap, (obj_structure_trap_eldritch t) => t.icon), icon_state: Dm.initial(trap, (obj_structure_trap_eldritch t) => t.icon_state));
        }

        object picked_choice = await show_radial_menu(user, target_turf, choices, require_near: TRUE, tooltips: TRUE);

        if (picked_choice == null)
            return;

        var to_make = names_to_path[picked_choice] as Type;
        if (!ispath(to_make, typeof(obj_structure_trap_eldritch)))
            CRASH(Dm.text("[] attempted to create a rune of incorrect type! (got: [])", type, to_make));

        target_turf.balloon_alert(user, I18n.T(Tx.carving, picked_choice));
        user.playsound_local(target_turf, Dm.resource("sound/items/sheath.ogg"), 50, TRUE);
        if (!Dm.truthy(await do_after(user, 5 * SECONDS, target: target_turf)))
        {
            target_turf.balloon_alert(user, I18n.T(Tx.interrupted));
            return;
        }

        target_turf.balloon_alert(user, I18n.T(Tx.carved, picked_choice));
        var new_rune = Dm.@new(to_make, target_turf, user) as obj_structure_trap_eldritch;
        Dm.append(ref current_runes, WEAKREF(new_rune));
    }
}

// tg: code/modules/antagonists/heretic/structures/carving_knife.dm:129
public partial class datum_action_item_action_rune_shatter : datum_action_item_action
{
    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:137
    [DmParams("Target")]
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        if (Dm.arg(__extra, 0) is not obj_item_melee_rune_carver)
        {
            qdel(this);
            return;
        }
    }

    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:143
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        if (!IS_HERETIC_OR_MONSTER(grant_to))
            return null;

        return await base.Grant(grant_to, __extra);
    }

    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:149
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        object dot = await base.IsAvailable(feedback);
        if (!Dm.truthy(dot))
            return dot;
        if (!IS_HERETIC_OR_MONSTER(owner))
            return FALSE;
        var target_sword = target as obj_item_melee_rune_carver;
        if (target_sword.current_runes.len == 0)
            return FALSE;
        return dot;
    }

    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:159
    public override async DmTask<object> do_effect(object trigger_flags = null)
    {
        owner.playsound_local(get_turf(owner), Dm.resource("sound/effects/magic/blind.ogg"), 50, TRUE);
        var target_sword = target as obj_item_melee_rune_carver;
        QDEL_LIST(target_sword.current_runes);
        target_sword.SpinAnimation(5, 1);
        await DmTask.CompletedTask;
        return TRUE;
    }
}

// The actual rune traps the knife draws.
// tg: code/modules/antagonists/heretic/structures/carving_knife.dm:167
public partial class obj_structure_trap_eldritch : obj_structure_trap
{
    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:177
    [DmParams("mapload", "new_owner")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (Dm.arg(__extra, 0) is datum new_owner)
            owner = WEAKREF(new_owner) as datum_weakref;
        return dot;
    }

    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:182
    [SignalHandler]
    public override void on_entered(datum source = null, atom_movable victim = null)
    {
        if (!isliving(victim))
            return;
        var living_mob = (mob_living)victim;
        if (owner != null && WEAKREF(living_mob) == owner)
            return;
        if (IS_HERETIC_OR_MONSTER(living_mob))
            return;
        base.on_entered(source, victim);
    }

    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:192
    public override DmTask<object> item_interaction(mob_living user = null, obj_item tool = null, DmList modifiers = null, params object[] __extra)
    {
        if (istype(tool, typeof(obj_item_melee_rune_carver)) || HAS_TRAIT(tool, TRAIT_NULLROD_ITEM))
        {
            (loc as atom)?.balloon_alert(user, I18n.T(Tx.carving_dispelled));
            playsound(this, Dm.resource("sound/items/sheath.ogg"), 50, TRUE, SHORT_RANGE_SOUND_EXTRARANGE, ignore_walls: FALSE);
            qdel(this);
            return DmTask<object>.FromResult(ITEM_INTERACT_SUCCESS);
        }

        return DmTask<object>.FromResult(NONE);
    }
}

// tg: code/modules/antagonists/heretic/structures/carving_knife.dm:201
public partial class obj_structure_trap_eldritch_alert : obj_structure_trap_eldritch
{
    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:209
    public override async DmTask trap_effect(mob_living victim = null)
    {
        var real_owner = owner?.resolve() as mob_living;
        if (real_owner != null)
        {
            to_chat(real_owner, span_userdanger(I18n.T(Tx.has_stepped_foot_on_the_alert_rune, victim.real_name, get_area(this))));
            real_owner.playsound_local(get_turf(real_owner), Dm.resource("sound/effects/magic/curse.ogg"), 50, TRUE);
        }
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/antagonists/heretic/structures/carving_knife.dm:215
public partial class obj_structure_trap_eldritch_tentacle : obj_structure_trap_eldritch
{
    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:222
    public override async DmTask trap_effect(mob_living victim = null)
    {
        if (victim is not mob_living_carbon carbon_victim)
            return;
        await carbon_victim.Paralyze(5 * SECONDS);
        await carbon_victim.apply_damage(20, BRUTE, BODY_ZONE_R_LEG);
        await carbon_victim.apply_damage(20, BRUTE, BODY_ZONE_L_LEG);
        playsound(this, Dm.resource("sound/effects/magic/demon_attack1.ogg"), 75, TRUE);
    }
}

// tg: code/modules/antagonists/heretic/structures/carving_knife.dm:231
public partial class obj_structure_trap_eldritch_mad : obj_structure_trap_eldritch
{
    // tg: code/modules/antagonists/heretic/structures/carving_knife.dm:238
    public override async DmTask trap_effect(mob_living victim = null)
    {
        if (victim is not mob_living_carbon carbon_victim)
            return;
        await carbon_victim.adjust_stamina_loss(80);
        await carbon_victim.adjust_silence(20 * SECONDS);
        await carbon_victim.adjust_stutter(1 * MINUTES);
        await carbon_victim.adjust_confusion(5 * SECONDS);
        await carbon_victim.set_jitter_if_lower(20 * SECONDS);
        await carbon_victim.set_dizzy_if_lower(40 * SECONDS);
        await carbon_victim.adjust_temp_blindness(4 * SECONDS);
        await carbon_victim.add_mood_event("gates_of_mansus", typeof(datum_mood_event_gates_of_mansus));
        playsound(this, Dm.resource("sound/effects/magic/blind.ogg"), 75, TRUE);
    }
}
