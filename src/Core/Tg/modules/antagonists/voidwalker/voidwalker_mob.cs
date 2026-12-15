// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/voidwalker/voidwalker_mob.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the voidwalker, a glass-like creature from space that passes through windows, hides in space, drains its victims'
// breath and drags the fallen into the void, and turns walls into its own windows. The var block is generated.

/// Voidwalker mob to void all over the place
// tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:5
public partial class mob_living_basic_voidwalker : mob_living_basic
{
    //Minimum strength to convert a wall into a void window.
    private const float WALL_CONVERT_STRENGTH = 40;

    /// Our means of communicating with the world
    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:59  (a type, then the action)
    public object telepathy = typeof(datum_action_cooldown_spell_list_target_telepathy_voidwalker);
    /// Our cool charge ability
    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:61  (a type, then the action)
    public object charge = typeof(datum_action_cooldown_mob_cooldown_charge_voidwalker);

    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:6  (the generated constructor, kept here: hand mode)
    public mob_living_basic_voidwalker()
    {
        name = "voidwalker";
        desc = "A glass-like entity from the void between stars. You probably shouldn't stare.";
        icon = Dm.resource("icons/mob/simple/voidwalker.dmi");
        icon_state = "voidwalker";
        mob_biotypes = 128;
        maxHealth = 150;
        health = 150;
        pressure_resistance = 200;
        combat_mode = 1;
        obj_damage = 15;
        melee_damage_lower = 12;
        melee_damage_upper = 15;
        melee_attack_cooldown = 8;
        melee_damage_type = "oxygen";
        attack_sound = Dm.resource("sound/items/weapons/shrink_hit.ogg");
        attack_vis_effect = "void";
        minimum_survivable_temperature = 0;
        maximum_survivable_temperature = 1500;
        basic_mob_flags = 1;
        speed = 0;
        hud_type = typeof(datum_hud_dextrous_voidwalker);
        sight = 20;
        lighting_cutoff_red = 30;
        lighting_cutoff_green = 15;
        lighting_cutoff_blue = 30;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:14  (the generated var initializer, kept here: hand mode)
    protected internal override void dm_init_vars()
    {
        base.dm_init_vars();
        physiology = Dm.list(Dm.kv("burn", 0.66f), Dm.kv("oxygen", 0)); // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:14
        faction = Dm.list("carp"); // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:30
        habitable_atmos = null; // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:32
        hud_possible = Dm.list("19"); // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:40
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:87
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        ADD_TRAIT(this, TRAIT_FREE_HYPERSPACE_MOVEMENT, INNATE_TRAIT); //Need to set before init cause if we init in hyperspace we get dragged before the trait can be added
        object dot = base.Initialize(mapload, __extra);

        status_flags = Dm.bitand(status_flags, ~(int)CANSTUN);
        Waiting.NoSleep(AddElement(typeof(datum_element_simple_flying)));
        Waiting.NoSleep(AddElement(typeof(datum_element_glass_pacifist)));

        Waiting.NoSleep(AddComponent(typeof(datum_component_regenerator), Dm.named("brute_per_second", 2), Dm.named("burn_per_second", 2), Dm.named("outline_colour", regenerate_colour), Dm.named("regen_check", Dm.@new<datum_callback>(this, nameof(can_regen)))));
        Waiting.NoSleep(AddComponent(typeof(datum_component_glass_passer), Dm.named("deform_glass", 5 * SECONDS)));
        Waiting.NoSleep(AddComponent(typeof(datum_component_planet_allergy)));

        Waiting.NoSleep(AddElement(typeof(datum_element_dextrous), Dm.named("hud_type", hud_type)));
        Waiting.NoSleep(AddComponent(typeof(datum_component_basic_inhands), Dm.named("x_offset", -2f)));

        Waiting.NoSleep(AddElement(typeof(datum_element_pick_and_drop_only)));

        Waiting.NoSleep(AddComponent(typeof(datum_component_debris_bleeder),
            Dm.list(Dm.kv(typeof(obj_effect_spawner_random_glass_shards), 20), Dm.kv(typeof(obj_effect_spawner_random_glass_debris), 0)),
            BRUTE, SFX_SHATTER, Dm.named("sound_threshold", 20)));

        charge = Dm.@new(charge as Type, this) as datum_action_cooldown_mob_cooldown_charge;
        Waiting.NoSleep((charge as datum_action).Grant(this));

        // Glass passing is handled by the glass passer component
        ADD_TRAIT(this, TRAIT_PASSWINDOW, INNATE_TRAIT);

        // Voidwalker lore is that radio's actually attracted them, so they should be able to listen to it
        var internal_radio = Dm.@new<obj_item_radio>(this);
        // tg puts the captain's key's type path in the slot and recalculateChannels reads its channels off the path; the port reads
        // them off a key of that type inside the radio, which gives the same channels
        internal_radio.keyslot = Dm.@new<obj_item_encryptionkey_heads_captain>(internal_radio);
        internal_radio.subspace_transmission = TRUE;
        internal_radio.canhear_range = 0; // anything higher and people in the area will hear it too
        internal_radio.recalculateChannels();

        telepathy = Dm.@new(telepathy as Type, this) as datum_action_cooldown_spell_list_target_telepathy_voidwalker;
        Waiting.NoSleep((telepathy as datum_action).Grant(this));

        Waiting.NoSleep(unique_setup());
        return dot;
    }

    /// Stuff you might want different on subtypes
    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:127
    public virtual async DmTask unique_setup()
    {
        await AddComponent(typeof(datum_component_space_camo), space_alpha, non_space_alpha, 255, 5 * SECONDS, Dm.image(icon, Dm.text("[]_stealthed", icon_state), ABOVE_LIGHTING_PLANE));
        await AddComponent(typeof(datum_component_space_dive), typeof(obj_effect_dummy_phased_mob_space_dive_voidwalker));

        unsettle = Dm.@new<datum_action_cooldown_spell_pointed_unsettle>(this);
        await unsettle.Grant(this);

        await fully_replace_character_name(null, pick(GLOB.voidwalker_names));
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:136
    public override object Destroy(float? force = null)
    {
        QDEL_NULL(ref unsettle);
        if (telepathy is datum t)
            qdel(t);
        telepathy = null;
        if (charge is datum c)
            qdel(c);
        charge = null;

        return base.Destroy(force);
    }

    /// Called on COMSIG_LIVING_UNARMED_ATTACK
    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:144
    public override async DmTask<object> early_melee_attack(atom target = null, DmList modifiers = null, float? ignore_cooldown = null)
    {
        object dot = await base.early_melee_attack(target, modifiers, ignore_cooldown);

        if (Dm.truthy(dot) || !Dm.truthy(can_do_abductions))
            return dot;

        if (ishuman(target))
        {
            var hewmon = (mob_living_carbon_human)target;

            object should_attack = await try_kidnap(hewmon);

            // Marks the victim with nodeath
            await hewmon.apply_status_effect(typeof(datum_status_effect_void_chomped));

            if (!Dm.truthy(should_attack))
                return BASIC_MOB_CONTINUE_ATTACK_CHAIN;

            if (Dm.eq(hewmon.stat, HARD_CRIT) && !Dm.truthy(hewmon.has_trauma_type(typeof(datum_brain_trauma_voided))))
            {
                hewmon.balloon_alert(this, I18n.T("is in crit!"));
                await hewmon.Stun(5 * SECONDS); // blocks some crit movement mechanics from a bunch of sources
                return BASIC_MOB_END_ATTACK_CHAIN_COOLDOWN;
            }
        }

        // left click
        if (Dm.truthy(LAZYACCESS(modifiers, LEFT_CLICK)))
            melee_damage_type = ishuman(target) ? Dm.initial(GetType(), (mob_living_basic p) => p.melee_damage_type) : rclick_damage_type;

        // Right click
        else
        {
            melee_damage_type = rclick_damage_type;

            if (!istype(target, typeof(turf_closed_wall)))
                return BASIC_MOB_CONTINUE_ATTACK_CHAIN;
            Waiting.Detach(try_convert_wall(target as turf_closed_wall)); // INVOKE_ASYNC
        }
        return BASIC_MOB_CONTINUE_ATTACK_CHAIN;
    }

    /// Called by the regenerator component so we only regen in space
    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:180
    public virtual object can_regen()
    {
        if (istype(get_turf(this), home_turf))
            return TRUE;
        return FALSE;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:185
    public override object can_speak__proc(float? allow_mimes = null)
        => Dm.truthy(can_speak) ? base.can_speak__proc(allow_mimes) : can_speak;

    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:188
    public override async DmTask<object> Moved(atom old_loc = null, object movement_dir = null, object forced = null, DmList old_locs = null, float? momentum_change = null)
    {
        object dot = await base.Moved(old_loc, movement_dir, forced, old_locs, momentum_change);

        if (!isturf(loc) || speed_modifier == null)
            return dot;

        var new_turf = (turf)loc;

        //apply debufs for being in gravity
        area local_area = get_area(new_turf) as area;
        if (Dm.truthy(new_turf.has_gravity()) && !is_area_nearby_station(local_area))
            await add_movespeed_modifier(speed_modifier);
        //remove debufs for not being in gravity
        else
            remove_movespeed_modifier(speed_modifier);
        return dot;
    }

    // tg: code/__DEFINES/is_helpers.dm:367  #define is_area_nearby_station(checked_area)
    private static bool is_area_nearby_station(area checked_area)
        => istype(checked_area, typeof(area_space)) || istype(checked_area, typeof(area_space_nearstation)) || istype(checked_area, typeof(area_station_asteroid));

    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:204
    public override async DmTask<object> death(object gibbed = null, params object[] __extra)
    {
        turf spawn_loc = get_turf(this);
        Dm.@new<obj_effect_spawner_random_glass_shards>(spawn_loc);
        Dm.@new<obj_item_clothing_head_helmet_skull_cosmic>(spawn_loc);
        playsound(get_turf(this), SFX_SHATTER, 100);

        return await base.death(gibbed, __extra);
    }

    ///
    /// Kidnapping
    ///

    /// Start the kidnap interactions, including surprises for those who are already voided
    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:217
    public virtual async DmTask<object> try_kidnap(mob_living_carbon_human victim = null)
    {
        if (Dm.truthy(victim.has_trauma_type(typeof(datum_brain_trauma_voided))))
        {
            victim.balloon_alert(this, I18n.T("already voided!"));
            Dm.@new<obj_effect_temp_visual_circle_wave_unsettle>(get_turf(victim));
            await victim.SetSleeping(30 * SECONDS);
            return FALSE;
        }

        if (Dm.eq(victim.stat, DEAD))
        {
            victim.balloon_alert(this, I18n.T("is dead!"));
            return FALSE;
        }

        if (!IS_UNCONSCIOUS_OR_CRIT(victim)) //we're still beating them up!!
            return TRUE;

        if (!istype(get_turf(victim), home_turf) && Dm.locate_type(kidnapping_decal, get_turf(victim)) == null)
        {
            victim.balloon_alert(this, I18n.T("not in space!"));
            return FALSE;
        }

        if (!Dm.truthy(kidnapping))
        {
            Waiting.Detach(kidnap(this, victim)); // INVOKE_ASYNC
            return FALSE;
        }
        return null;
    }

    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:248  var/static/list/wave_filter (proc-level)
    private static DmList kidnap__wave_filter => TgState.Current.mob_living_basic_voidwalker__kidnap__wave_filter;

    /// Start kidnapping the victim
    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:240
    public virtual async DmTask kidnap(mob_living parent = null, mob_living victim = null)
    {
        await victim.Paralyze(kidnap_time); //so they don't get up if we already got em

        victim.add_filter("wave_filter_kidnap", 3, kidnap__wave_filter);
        Dm.animate(victim.get_filter("wave_filter_kidnap"), Dm.named("offset", 32), Dm.named("time", kidnap_time));

        kidnapping = TRUE;

        if (Dm.truthy(await do_after(parent, kidnap_time, victim, extra_checks: Dm.@new<datum_callback>(this, nameof(check_incapacitated), victim))))
            await take_them(victim);

        victim.remove_filter("wave_filter_kidnap");

        kidnapping = FALSE;
    }

    /// Woosh! You got takened
    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:257
    public virtual async DmTask take_them(mob_living victim = null)
    {
        if (ishuman(victim))
        {
            var hewmon = (mob_living_carbon_human)victim;
            await hewmon.gain_trauma(typeof(datum_brain_trauma_voided));
        }

        await victim.flash_act(INFINITY, override_blindness_check: TRUE, visual: TRUE, type: typeof(atom_movable_screen_fullscreen_flash_black));
        Dm.@new<obj_effect_temp_visual_circle_wave_unsettle>(get_turf(victim));

        if (!Dm.truthy(await SSmapping.lazy_load_template(LAZY_TEMPLATE_KEY_VOIDWALKER_VOID)) || Dm.length(GLOB.voidwalker_void) == 0)
        {
            await victim.forceMove(get_random_station_turf() as atom);
            await victim.heal_overall_damage(brute: 80, burn: 20);
            throw Dm.CRASH(Dm.text("[] was instantly dumped after being voidwalker kidnapped due to a missing landmark!", victim), "code/modules/antagonists/voidwalker/voidwalker_mob.dm", 268);
        }
        else
        {
            await victim.heal_and_revive(90);
            await victim.adjust_oxy_loss(-100, FALSE);

            conversions_remaining++;

            var wisp = Dm.@new<obj_effect_wisp_mobile>(get_turf(pick(GLOB.voidwalker_void) as atom));
            await victim.forceMove(wisp);
        }
    }

    /// Check if theyre still incapacitated for the kidnap do_after
    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:279
    public virtual object check_incapacitated(mob_living_carbon_human kidnappee = null)
        => kidnappee.incapacitated;

    /// Modding the voidwalker is funny, so setting the home_turf sets everything right for easy of modding
    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:283
    public override async DmTask<object> vv_edit_var(object var_name = null, object var_value = null)
    {
        object dot = await base.vv_edit_var(var_name, var_value);
        // This is all very snowflakey code but like, it's supposed to be. It's just for helping admins mod it
        if (Dm.eq(var_name, nameof(home_turf)))
        {
            var camo = GetComponent(typeof(datum_component_space_camo)) as datum_component_space_camo;
            var dive = GetComponent(typeof(datum_component_space_dive)) as datum_component_space_dive;

            camo.camo_tile = var_value as Type;
            dive.diveable_turf = var_value as Type;
            if (charge is datum_action_cooldown_mob_cooldown_charge_voidwalker charge_voidwalker)
                charge_voidwalker.valid_target_turf = var_value as Type;

            if (!(var_value is Type t && typeof(turf_open_space).IsAssignableFrom(t)))
            {
                qdel(GetComponent(typeof(datum_component_planet_allergy)) as datum);
                remove_movespeed_modifier(speed_modifier);
                speed_modifier = null;
            }
        }
        return dot;
    }

    ///
    /// Wall Conversion
    ///

    /// Attempt to convert a wall into passable voidwalker windows
    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:306
    public virtual async DmTask<object> try_convert_wall(turf_closed_wall our_wall = null)
    {
        if (!Dm.truthy(conversions_remaining))
        {
            balloon_alert(this, I18n.T("need more kidnaps!"));
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }

        if (!(wall_conversion <= world.time)) // COOLDOWN_FINISHED
        {
            balloon_alert(this, I18n.T("must wait []!", DisplayTimeText(wall_conversion - world.time)));
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }

        if (!Dm.truthy(check_wall_validity(our_wall, silent: FALSE)))
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        playsound(our_wall, Dm.resource("sound/effects/magic/blind.ogg"), 100, TRUE);
        Dm.@new<obj_effect_temp_visual_transmute_tile_flash>(our_wall);

        var particles = Dm.@new<obj_effect_abstract_particle_holder>(our_wall, typeof(particles_void_wall));

        balloon_alert(this, I18n.T("opening window..."));
        if (!Dm.truthy(await do_after(this, 8 * SECONDS, our_wall, cog_icon: null)))
        {
            qdel(particles);
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }
        if (!Dm.truthy(conversions_remaining))
        {
            qdel(particles);
            return COMPONENT_CANCEL_ATTACK_CHAIN;
        }
        qdel(particles);

        DmList target_walls = Dm.list();
        Dm.append(ref target_walls, our_wall);
        foreach (turf_closed_wall adjacent_wall in Dm.each<turf_closed_wall>(orange(1, our_wall)))
        {
            if (Dm.truthy(check_wall_validity(adjacent_wall)))
                Dm.append(ref target_walls, adjacent_wall);
        }

        playsound(our_wall, Dm.resource("sound/effects/magic/blind.ogg"), 100, TRUE);

        foreach (turf_closed_wall targeted_wall in Dm.each<turf_closed_wall>(target_walls))
        {
            Dm.@new<obj_effect_temp_visual_transmute_tile_flash>(targeted_wall);
            // TURF-IDENTITY: tg's targeted_wall names the location, so the window and grille go on the turf ScrapeAway leaves
            turf opened = await targeted_wall.ScrapeAway() as turf ?? targeted_wall;
            Dm.@new<obj_structure_window_fulltile_voidwalker>(opened);
            Dm.@new<obj_structure_grille>(opened);
        }

        conversions_remaining--;
        wall_conversion = world.time + 60 * SECONDS; // COOLDOWN_START
        return null;
    }

    /// Check if the wall is valid for conversion
    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:349
    public virtual object check_wall_validity(turf_closed_wall wall_to_check = null, float? silent = null)
    {
        silent ??= TRUE;
        if (Dm.num(wall_to_check.hardness) < WALL_CONVERT_STRENGTH)
        {
            if (!Dm.truthy(silent))
                balloon_alert(this, I18n.T("too strong!"));
            return FALSE;
        }
        return TRUE;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/antagonists/voidwalker/voidwalker_mob.dm:248  var/static/list/wave_filter = list(type = "wave", x = 2, size = 4)
    internal DmList mob_living_basic_voidwalker__kidnap__wave_filter = Dm.list(Dm.kv("type", "wave"), Dm.kv("x", 2), Dm.kv("size", 4));
}
