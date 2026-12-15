// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the revenant, a spirit invisible to the living and seen by ghosts (INVISIBILITY_REVENANT is on the observer
// layer), whose essence is its health and the price of its spells; revealed, it can be hurt, and at no essence it dies into its
// ectoplasm, which reforms it a minute later unless someone scatters it. Its harvest is revenant_harvest.cs, its statuses
// revenant_effects.cs, its ectoplasm revenant_items.cs. The var block is generated (D111).

/// Revenants: "Ghosts" that are invisible and move like ghosts, cannot take damage while invisible
/// Can hear deadchat, but are NOT normal ghosts and do NOT have x-ray vision
/// Admin-spawn or random event
// tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:8
public partial class mob_living_basic_revenant : mob_living_basic
{
    /// Source for a trait we get when we're stunned
    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:2  #define REVENANT_STUNNED_TRAIT
    public const string REVENANT_STUNNED_TRAIT = "revenant_got_stunned";

    /// List of action ability datums to grant on Initialize. Keep in mind that anything with the `/aoe/revenant` subtype starts locked by default.
    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:71  var/static/list/datum/action/abilities (rules 10.6)
    public static DmList abilities => TgState.Current.mob_living_basic_revenant__abilities ??= Dm.list(
        typeof(datum_action_cooldown_spell_aoe_revenant_blight),
        typeof(datum_action_cooldown_spell_aoe_revenant_defile),
        typeof(datum_action_cooldown_spell_aoe_revenant_haunt_object),
        typeof(datum_action_cooldown_spell_aoe_revenant_malfunction),
        typeof(datum_action_cooldown_spell_aoe_revenant_overload),
        typeof(datum_action_cooldown_spell_aoe_revenant_vortex),
        typeof(datum_action_cooldown_spell_aoe_revenant_vortex_scatter),
        typeof(datum_action_cooldown_spell_list_target_telepathy_revenant));

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:102
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_simple_flying)));
        add_traits(Dm.list(
            TRAIT_COMBAT_MODE_LOCK,
            TRAIT_SPACEWALK,
            TRAIT_SIXTHSENSE,
            TRAIT_FREE_HYPERSPACE_MOVEMENT,
            TRAIT_SEE_BLESSED_TILES,
            TRAIT_IGNORE_ELEVATION,
            TRAIT_GHOSTLY_MOB), INNATE_TRAIT);

        grant_actions_by_list(abilities);

        RegisterSignal(this, COMSIG_LIVING_BANED, nameof(on_baned));
        RegisterSignal(this, COMSIG_MOVABLE_PRE_MOVE, nameof(on_move));
        RegisterSignal(this, COMSIG_LIVING_LIFE, nameof(on_life));
        RegisterSignal(this, COMSIG_REFLECTION_UPDATED, nameof(on_reflect));
        RegisterSignals(this, Dm.list(
            SIGNAL_ADDTRAIT(TRAIT_REVENANT_REVEALED),
            SIGNAL_REMOVETRAIT(TRAIT_REVENANT_REVEALED),
            SIGNAL_ADDTRAIT(TRAIT_REVENANT_INHIBITED),
            SIGNAL_REMOVETRAIT(TRAIT_REVENANT_INHIBITED),
            SIGNAL_ADDTRAIT(TRAIT_NO_TRANSFORM),
            SIGNAL_REMOVETRAIT(TRAIT_NO_TRANSFORM)), nameof(update_revenant_appearance));
        name = Dm.str(generate_random_mob_name());

        Dm.combine(GLOB.revenant_relay_mobs, this); // GLOB.revenant_relay_mobs |= src
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:133
    public override object Destroy(float? force = null)
    {
        GLOB.revenant_relay_mobs?.Remove(this);
        return base.Destroy(force);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:137
    public override async DmTask<object> Login()
    {
        object dot = await base.Login();
        if (!Dm.truthy(dot) || client == null)
            return FALSE;

        // tg's var/static/cached_string: a proc-level static of text only, built again per login (the text is the same)
        to_chat(this, boxed_message(jointext(create_login_string(), "\n")), type: MESSAGE_TYPE_INFO);

        if (Dm.truthy(generated_objectives_and_spells))
            return TRUE;

        generated_objectives_and_spells = TRUE;
        mind.set_assigned_role(SSjob.get_job_type(typeof(datum_job_revenant)) as datum_job);
        Dm.output_to(this, sound(Dm.resource("sound/effects/ghost.ogg"))); // SEND_SOUND (DIRECT_OUTPUT, rules 12)
        await mind.add_antag_datum(typeof(datum_antagonist_revenant));
        return TRUE;
    }

    /// Signal Handler Injection to handle Life() stuff for revenants
    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:158
    [SignalHandler]
    public virtual object on_life(object seconds_per_tick = null)
    {
        if (Dm.truthy(dormant))
            return COMPONENT_LIVING_CANCEL_LIFE_PROCESSING;

        if (HAS_TRAIT(this, TRAIT_REVENANT_REVEALED) && essence <= 0)
        {
            Waiting.NoSleep(death());
            return COMPONENT_LIVING_CANCEL_LIFE_PROCESSING;
        }

        if (Dm.truthy(essence_regenerating) && !HAS_TRAIT(this, TRAIT_REVENANT_INHIBITED) && essence < max_essence) //While inhibited, essence will not regenerate
        {
            float change_in_time = DELTA_WORLD_TIME(SSmobs);
            essence = Dm.min(essence + (essence_regen_amount * change_in_time), max_essence);
            update_ability_status(); //because we update something required by our spells in life, we need to update our buttons
        }

        update_health_hud();
        return null;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:175
    [SignalHandler]
    public virtual void update_revenant_appearance()
    {
        update_appearance(UPDATE_ICON);
        update_ability_status();
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:180
    public override async DmTask AltClickOn(atom target = null)
    {
        // CAN_I_SEE(target), view.dm:41 (DEFAULT_SIGHT_DISTANCE is 7)
        if (Dm.@in(this, viewers(7, target)) || Dm.truthy(in_range(target, this)))
            await client.loot_panel.open(get_turf(target));
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:184
    public override object get_status_tab_items()
    {
        object dot = base.get_status_tab_items();
        dot = Dm.add(dot, I18n.T("Current Essence: [] E", essence >= max_essence ? essence : Dm.text("[] / []", essence, max_essence)));
        dot = Dm.add(dot, I18n.T("Total Essence Stolen: [] SE", essence_accumulated));
        dot = Dm.add(dot, I18n.T("Unused Stolen Essence: [] SE", essence_excess));
        dot = Dm.add(dot, I18n.T("Perfect Souls Stolen: []", perfectsouls));
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:191
    public override object update_health_hud(object healthpercent = null)
    {
        if (hud_used == null)
            return null;

        string essencecolor = "#8F48C6";
        if (essence > max_essence)
            essencecolor = "#9A5ACB"; //oh boy you've got a lot of essence
        else if (essence <= 0)
            essencecolor = "#1D2953"; //oh jeez you're dying
        if (hud_used.screen_objects[HUD_MOB_HEALTH] is atom_movable_screen health_screen)
            health_screen.maptext = MAPTEXT(Dm.text("<div align='center' valign='middle' style='position:relative; top:0px; left:6px'><font color='[]'>[]E</font></div>", essencecolor, essence));
        return null;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:202
    public override async DmTask<object> say(object message = null, object bubble_type = null, DmList spans = null, float? sanitize = null, object language = null, float? ignore_spam = null, object forced = null, float? filterproof = null, float? message_range = null, datum_saymode saymode = null, DmList message_mods = null)
    {
        sanitize ??= TRUE;
        if (!Dm.truthy(message))
            return null;

        if (client != null)
        {
            // tg: :218-220  if(client.prefs.muted & MUTE_IC): the admin mutes are the admin tools'; nobody is muted
            if (!(Dm.truthy(ignore_spam) || Dm.truthy(forced)) && Dm.truthy(client.handle_spam_prevention(message, MUTE_IC)))
                return null;
        }

        if (Dm.truthy(sanitize))
            message = trim(copytext_char(GlobalProcs.sanitize(message), 1, MAX_MESSAGE_LEN));

        log_talk(message, LOG_SAY);
        string rendered = span_deadsay(I18n.T("<b>UNDEAD: []</b> says, \"[]\"", this, message));
        relay_to_list_and_observers(rendered, GLOB.revenant_relay_mobs, this);
        await DmTask.CompletedTask;
        return null;
    }

    //revenants can't interact with the world directly, so we gotta do some wacky override stuff
    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:232
    public override async DmTask ClickOn(atom A = null, object @params = null)
    {
        DmList modifiers = params2list(@params);
        if (Dm.truthy(LAZYACCESS(modifiers, SHIFT_CLICK)))
        {
            await ShiftClickOn(A);
            return;
        }
        if (Dm.truthy(LAZYACCESS(modifiers, ALT_CLICK)))
        {
            await base_click_alt(A);
            return;
        }
        if (Dm.truthy(LAZYACCESS(modifiers, RIGHT_CLICK)))
        {
            await ranged_secondary_attack(A, modifiers);
            return;
        }

        if (ishuman(A) && Dm.truthy(in_range(this, A)))
        {
            await attempt_harvest(A as mob_living_carbon_human);
            return;
        }

        // This is probably the most cringe place I could put this but whatever -
        // Revenants can click on spirit boards for seances like ghosts
        if (A is obj_structure_spirit_board board
            && !HAS_TRAIT(this, TRAIT_REVENANT_REVEALED)
            && !HAS_TRAIT(this, TRAIT_NO_TRANSFORM)
            && !HAS_TRAIT(this, TRAIT_REVENANT_INHIBITED))
        {
            await board.spirit_board_pick_letter(this);
            return;
        }
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:259
    public override async DmTask<object> ranged_secondary_attack(atom target = null, object modifiers = null)
    {
        if (HAS_TRAIT(this, TRAIT_REVENANT_INHIBITED) || HAS_TRAIT(this, TRAIT_REVENANT_REVEALED) || HAS_TRAIT(this, TRAIT_NO_TRANSFORM) || !Dm.truthy(await Adjacent(target)) || !incorporeal_move_check(target))
            return null;

        DmList icon_dimensions = get_icon_dimensions(target.icon);
        float orbitsize = (Dm.num(icon_dimensions["width"]) + Dm.num(icon_dimensions["height"])) * 0.5f;
        orbitsize -= (orbitsize / ICON_SIZE_ALL) * (ICON_SIZE_ALL * 0.25f);
        await orbit(target, orbitsize);
        return null;
    }

    // Prevents damage from adjust_x_loss while in a host, because that damage would be nullified by the next [proc/sync_health] call. Adjust host blood volume instead.
    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:269
    public override object can_adjust_brute_loss(object amount = null, object forced = null, object required_bodytype = null)
    {
        if (!Dm.truthy(forced) && Dm.num(amount) > 0 && !HAS_TRAIT(this, TRAIT_REVENANT_REVEALED))
            return FALSE;
        return base.can_adjust_brute_loss(amount, forced, required_bodytype);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:274
    public override object can_adjust_fire_loss(object amount = null, object forced = null, object required_bodytype = null)
    {
        if (!Dm.truthy(forced) && Dm.num(amount) > 0 && !HAS_TRAIT(this, TRAIT_REVENANT_REVEALED))
            return FALSE;
        return base.can_adjust_fire_loss(amount, forced, required_bodytype);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:279
    public override object can_adjust_tox_loss(object amount = null, object forced = null, float? required_biotype = null)
    {
        if (!Dm.truthy(forced) && Dm.num(amount) > 0 && !HAS_TRAIT(this, TRAIT_REVENANT_REVEALED))
            return FALSE;
        return base.can_adjust_tox_loss(amount, forced, required_biotype);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:284
    public override object can_adjust_oxy_loss(object amount = null, object forced = null, object required_bodytype = null)
    {
        if (!Dm.truthy(forced) && Dm.num(amount) > 0 && !HAS_TRAIT(this, TRAIT_REVENANT_REVEALED))
            return FALSE;
        return base.can_adjust_oxy_loss(amount, forced, required_bodytype);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:289
    public override async DmTask on_damage_loss_changed(object amount = null, object updating_health = null, object forced = null, object damage_type = null)
    {
        bruteloss = 0; //reset brute loss, detract amount of damage from essence instead..
        //negative amount means that damage has been healed, positive means damage has been received
        essence = Dm.clamp(essence - Dm.num(amount), 0, max_essence);
        await base.on_damage_loss_changed(amount, updating_health, forced, damage_type);
        if (essence == 0)
            await death();
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:297
    public override async DmTask<object> orbit(atom A = null, float? radius = null, float? clockwise = null, float? rotation_speed = null, float? rotation_segments = null, float? pre_rotation = null, params object[] __extra)
    {
        await setDir(SOUTH); // reset dir so the right directional sprites show up
        return await base.orbit(A, radius, clockwise, rotation_speed, rotation_segments, pre_rotation, __extra);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:301
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);

        if (HAS_TRAIT(this, TRAIT_REVENANT_REVEALED))
        {
            icon_state = icon_reveal;
            return dot;
        }

        if (HAS_TRAIT(this, TRAIT_NO_TRANSFORM))
        {
            if (Dm.truthy(draining))
                icon_state = icon_drain;
            else
                icon_state = icon_stun;

            return dot;
        }

        icon_state = icon_idle;
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:318
    public override void med_hud_set_health()
    {
        return; //we use no hud
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:321
    public override object med_hud_set_status()
    {
        return null; //we use no hud
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:324
    public override async DmTask dust(object just_ash = null, object drop_items = null, object give_moodlet = null, object force = null)
    {
        await death();
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:327
    public override async DmTask gib(float? drop_bitflags = null)
    {
        await death();
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:330
    public override async DmTask<object> can_perform_action(atom target = null, object action_bitflags = null)
    {
        await DmTask.CompletedTask;
        return FALSE;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:333
    public override object ex_act(object severity = null, object target = null, params object[] __extra)
    {
        return FALSE; //Immune to the effects of explosions.
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:336
    public override async DmTask<object> blob_act(obj_structure_blob attacking_blob = null)
    {
        await DmTask.CompletedTask;
        return null; //blah blah blobs aren't in tune with the spirit world, or something.
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:339
    public override async DmTask<object> singularity_act()
    {
        await DmTask.CompletedTask;
        return null; //don't walk into the singularity expecting to find corpses, okay?
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:342
    public override async DmTask<object> narsie_act(params object[] __extra)
    {
        await DmTask.CompletedTask;
        return null; //most humans will now be either bones or harvesters, but we're still un-alive.
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:345
    public override async DmTask<object> projectile_hit(obj_projectile hitting_projectile = null, object def_zone = null, float? piercing_hit = null, object blocked = null)
    {
        if (!HAS_TRAIT(this, TRAIT_REVENANT_REVEALED) || Dm.truthy(dormant))
            return BULLET_ACT_FORCE_PIERCE;
        return await base.projectile_hit(hitting_projectile, def_zone, piercing_hit, blocked);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:350
    public override async DmTask<object> death(object gibbed = null, params object[] __extra)
    {
        if (!HAS_TRAIT(this, TRAIT_REVENANT_REVEALED) || Dm.truthy(dormant)) //Revenants cannot die if they aren't revealed //or are already dead
            return null;
        ADD_TRAIT(this, TRAIT_NO_TRANSFORM, REVENANT_STUNNED_TRAIT);
        dormant = TRUE;
        update_ability_status();

        visible_message(
            span_warning(I18n.T("[] lets out a waning screech as violet mist swirls around its dissolving body!", this)),
            span_revendanger(I18n.T("NO! No... it's too late, you can feel your essence []...", pick(I18n.T("breaking apart"), I18n.T("drifting away")))));

        SetInvisibility(INVISIBILITY_NONE, GetType());
        icon_state = "revenant_draining";
        playsound(this, Dm.resource("sound/effects/screech.ogg"), 100, TRUE);

        animate(this, Dm.named("alpha", 0), Dm.named("time", 3 * SECONDS));
        _addtimer(Dm.@new<datum_callback>(this, nameof(move_to_ectoplasm)), 3 * SECONDS, file: "code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm", line: 367);
        await DmTask.CompletedTask;
        return null;
    }

    /// Forces the mob, once dormant, to move inside ectoplasm until it can regenerate.
    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:370
    public virtual void move_to_ectoplasm()
    {
        if (QDELETED(this) || !Dm.truthy(dormant)) // something fucky happened, abort. we MUST be dormant to go inside the ectoplasm.
            return;

        visible_message(span_danger(I18n.T("[]'s body breaks apart into a fine pile of blue dust.", this)));

        Dm.@new<obj_item_ectoplasm_revenant>(get_turf(this), this); // the ectoplasm will handle moving us out of dormancy
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:378
    [SignalHandler]
    public virtual object on_move(datum source = null, atom entering_loc = null)
    {
        if (HAS_TRAIT(this, TRAIT_NO_TRANSFORM)) // just in case it occurs, need to provide some feedback
        {
            balloon_alert(this, I18n.T("can't move!"));
            return null;
        }

        if (orbiting == null || incorporeal_move_check(entering_loc))
            return null;

        // we're about to go somewhere we aren't meant to, end the orbit and block the move. feedback will be given in `incorporeal_move_check()`
        Waiting.NoSleep(orbiting.end_orbit(this));
        return COMPONENT_MOVABLE_BLOCK_PRE_MOVE;
    }

    /// Generates the information the player needs to know how to play their role, and returns it as a list.
    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:392
    public virtual DmList create_login_string()
    {
        DmList returnable_list = Dm.list();
        returnable_list.Add(span_deadsay(span_boldbig(I18n.T("You are a revenant."))));
        returnable_list.Add(span_bold(I18n.T("Your formerly mundane spirit has been infused with alien energies and empowered into a revenant.")));
        returnable_list.Add(span_bold(I18n.T("You are not dead, not alive, but somewhere in between. You are capable of limited interaction with both worlds.")));
        returnable_list.Add(span_bold(I18n.T("You are invincible and invisible to everyone but other ghosts. Most abilities will reveal you, rendering you vulnerable.")));
        returnable_list.Add(span_bold(I18n.T("To function, you are to drain the life essence from humans. This essence is a resource, as well as your health, and will power all of your abilities.")));
        returnable_list.Add(span_bold(I18n.T("<i>You do not remember anything of your past lives, nor will you remember anything about this one after your death.</i>")));
        returnable_list.Add(span_bold(I18n.T("Be sure to read <a href=\"https://tgstation13.org/wiki/Revenant\">the wiki page</a> to learn more.")));
        return returnable_list;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:404
    public override object generate_random_mob_name(object unique = null)
    {
        DmList built_name_strings = Dm.list();
        built_name_strings.Add(pick(strings(REVENANT_NAME_FILE, "spirit_type")));
        built_name_strings.Add(" of ");
        built_name_strings.Add(pick(strings(REVENANT_NAME_FILE, "adverb")));
        built_name_strings.Add(pick(strings(REVENANT_NAME_FILE, "theme")));
        return built_name_strings.Join("");
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:412
    // tg declares no source argument: the signal's source (the revenant) arrives as weapon, and the weapon as user
    [SignalHandler]
    public virtual void on_baned(object weapon = null, object user = null)
    {
        visible_message(
            span_warning(I18n.T("[] violently flinches!", this)),
            span_revendanger(I18n.T("As [] passes through you, you feel your essence draining away!", weapon)));
        Waiting.NoSleep(apply_status_effect(typeof(datum_status_effect_revenant_inhibited), 3 * SECONDS));
    }

    /// Incorporeal move check: blocked by holy-watered tiles and salt piles.
    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:421
    public virtual bool incorporeal_move_check(atom destination = null)
    {
        turf step_turf = get_turf(destination) as turf;
        if (step_turf == null)
            return true; // what? whatever let it happen

        if (Dm.truthy(Dm.bitand(step_turf.turf_flags, NOJAUNT)))
        {
            to_chat(this, span_warning(I18n.T("Some strange aura is blocking the way.")));
            return false;
        }

        if (Dm.locate_type(typeof(obj_effect_decal_cleanable_food_salt), step_turf) != null)
        {
            balloon_alert(this, I18n.T("blocked by salt!"));
            Waiting.NoSleep(apply_status_effect(typeof(datum_status_effect_revenant_revealed), 2 * SECONDS));
            Waiting.NoSleep(apply_status_effect(typeof(datum_status_effect_incapacitating_paralyzed_revenant), 2 * SECONDS));
            return false;
        }

        if (HAS_TRAIT(step_turf, TRAIT_TURF_BLESSED))
        {
            to_chat(this, span_warning(I18n.T("Holy energies block your path!")));
            return false;
        }

        return true;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:442
    public virtual void update_ability_status()
    {
        // Perform a shared check for all of our abilities
        ability_density_locked = turf_density_check(silent: true) ? TRUE : FALSE;
        Waiting.NoSleep(update_mob_action_buttons(UPDATE_BUTTON_STATUS));
        ability_density_locked = null;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:448
    public virtual object cast_check(float essence_cost, float? deduct_essence = null, float? silent = null)
    {
        deduct_essence ??= TRUE;
        silent ??= FALSE;
        if (QDELETED(this))
            return FALSE;

        essence_cost = Dm.abs(essence_cost) * -1;
        if (-essence_cost > essence)
        {
            if (!Dm.truthy(silent))
                to_chat(this, span_revenwarning(I18n.T("You lack the essence to use that ability!")));
            return FALSE;
        }

        if (Dm.truthy(dormant))
        {
            if (!Dm.truthy(silent))
                to_chat(this, span_revenwarning(I18n.T("Your powers lie dormant right now!")));
            return SPELL_CANCEL_CAST;
        }

        if (HAS_TRAIT(this, TRAIT_REVENANT_INHIBITED))
        {
            if (!Dm.truthy(silent))
                to_chat(this, span_revenwarning(I18n.T("Your powers have been suppressed by a nullifying energy!")));
            return FALSE;
        }

        if (Dm.truthy(ability_density_locked))
            return FALSE;

        // Don't run turf checks more than once if checking from a forced update
        if (ability_density_locked == null && turf_density_check(Dm.truthy(silent)))
            return FALSE;

        if (Dm.truthy(deduct_essence))
            change_essence_amount(essence_cost, silent: true);
        return TRUE;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:479
    public virtual bool turf_density_check(bool silent = false)
    {
        turf current = get_turf(this) as turf;
        if (isclosedturf(current))
        {
            if (!silent)
                to_chat(this, span_revenwarning(I18n.T("You cannot use abilities from inside of a wall.")));
            return true;
        }

        foreach (obj thing in Dm.each<obj>(current))
        {
            if (!Dm.truthy(thing.density) || Dm.truthy(Waiting.NoSleep(thing.CanPass(this, get_dir(current, this)))))
                continue;
            if (!silent)
                to_chat(this, span_revenwarning(I18n.T("You cannot use abilities inside of a dense object.")));
            return true;
        }
        return false;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:494
    public virtual bool unlock(float essence_cost)
    {
        if (essence_excess < essence_cost)
            return false;
        essence_excess -= essence_cost;
        update_ability_status();
        return true;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:501
    public virtual async DmTask death_reset()
    {
        REMOVE_TRAIT(this, TRAIT_NO_TRANSFORM, REVENANT_STUNNED_TRAIT);
        await forceMove(get_turf(this));
        // clean slate, so no more debilitating effects
        remove_status_effect(typeof(datum_status_effect_revenant_revealed));
        remove_status_effect(typeof(datum_status_effect_incapacitating_paralyzed_revenant));
        remove_status_effect(typeof(datum_status_effect_revenant_inhibited));
        draining = FALSE;
        dormant = FALSE;
        incorporeal_move = INCORPOREAL_MOVE_JAUNT;
        RemoveInvisibility(GetType());
        alpha = 255;
        update_ability_status();
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:515
    public virtual bool change_essence_amount(float essence_to_change_by, bool silent = false, object source = null)
    {
        if (QDELETED(this))
            return false;

        if ((essence + essence_to_change_by) < 0)
            return false;

        essence = Dm.max(0, essence + essence_to_change_by);
        update_health_hud();

        if (essence_to_change_by > 0)
        {
            essence_accumulated = Dm.max(0, essence_accumulated + essence_to_change_by);
            essence_excess = Dm.max(0, essence_excess + essence_to_change_by);
        }

        update_ability_status();
        if (!silent)
        {
            object from = Dm.truthy(source) ? I18n.T("from []", source) : "";
            if (essence_to_change_by > 0)
                to_chat(this, span_revennotice(I18n.T("Gained []E [].", essence_to_change_by, from)));
            else
                to_chat(this, span_revenminor(I18n.T("Lost []E [].", essence_to_change_by, from)));
        }
        return true;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:537
    public override object mob_negates_gravity()
    {
        return TRUE; // i don't gotta explain shit
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:540
    public override async DmTask<object> vv_edit_var(object vname = null, object vval = null)
    {
        object dot = await base.vv_edit_var(vname, vval);
        if (Dm.eq(vname, nameof(essence)) || Dm.eq(vname, nameof(max_essence)) || Dm.eq(vname, nameof(essence_excess)))
        {
            update_health_hud();
            update_ability_status();
        }
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:546
    public override async DmTask<object> Moved(atom old_loc = null, object movement_dir = null, object forced = null, DmList old_locs = null, float? momentum_change = null)
    {
        object dot = await base.Moved(old_loc, movement_dir, forced, old_locs, momentum_change);
        update_ability_status();
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:550
    [SignalHandler]
    public virtual void on_reflect(datum source = null, atom_movable reflecting_in = null, obj_effect_abstract reflection = null)
    {
        // powers are inhibited and we're not revealed so we can't project a reflect
        if (HAS_TRAIT(this, TRAIT_REVENANT_INHIBITED) && !HAS_TRAIT(this, TRAIT_REVENANT_REVEALED))
            return;

        // otherwise revenants are always visible in reflections even if otherwise invisible
        reflection.clear_filters();
        reflection.SetInvisibility(0);

        // but if we're (actually) invisible we look all wibbly and ghostly (unless the mirror is magic)
        if (!HAS_TRAIT(this, TRAIT_REVENANT_REVEALED) && !istype(reflecting_in, typeof(obj_structure_mirror_magic)))
            apply_wibbly_filters(reflection);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:564
    public virtual async DmTask get_new_user()
    {
        message_admins("A poll for the reforming revenant was created.");
        mob chosen_one = await SSpolling.poll_ghosts_for_target(I18n.T("Do you want to be [] (reforming)?", span_notice(name)), check_jobban: ROLE_REVENANT, role: ROLE_REVENANT, poll_time: 5 * SECONDS, checked_target: this, alert_pic: this, role_name_text: "reforming revenant", chat_text_border_icon: this) as mob;
        if (chosen_one == null)
        {
            message_admins("No candidates were found for the new revenant.");
            visible_message(span_revenwarning(I18n.T("A blue dust appears from thin air and settles down.")));
            Dm.@new<obj_item_ectoplasm_revenant>(get_turf(this)); // inert
            qdel(this);
            return;
        }

        PossessByPlayer(chosen_one.key);
        message_admins(Dm.text("[] has been made into the reformed revenant via poll.", chosen_one.key));
        qdel(chosen_one);
    }

    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:578
    public virtual async DmTask<bool> reform(object cause = null)
    {
        if (QDELETED(this))
            return false;

        await death_reset();
        if (client == null)
        {
            Waiting.Detach(get_new_user()); // INVOKE_ASYNC(src, PROC_REF(get_new_user))
            return true;
        }

        message_admins(Dm.text("[] has been remade into a revenant.", client.ckey));
        log_message("was remade as a revenant.", LOG_GAME);
        return true;
    }
}

public sealed partial class TgState
{
    // tg: code/modules/mob/living/basic/space_fauna/revenant/_revenant.dm:71  /mob/living/basic/revenant's var/static/list/abilities
    internal DmList mob_living_basic_revenant__abilities;
}
