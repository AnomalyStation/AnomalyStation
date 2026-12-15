// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the space dragon, its swallowing of corpses and fish, its shark form, and the subtype the midround spawns. The var
// blocks are generated. The see-through component it adds stays inert, as for the other big mobs: a client image over the big sprite
// for its own top-down view, which a first-person view does not need.

/**
 * Advanced stage of the space carp life cycle, spawned as a midround antagonist
 * Can eat corpses to heal, blow people back with its wings, and obviously as a dragon it breathes fire. It can even tear through walls.
 * The midround even version also creates rifts which summon carp, and heals when near them.
 */
// tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:11
public partial class mob_living_basic_space_dragon : mob_living_basic
{
    /// You can't make a dragon darker than this, it'd be hard to see
    private const float REJECT_DARK_COLOUR_THRESHOLD = 20;
    /// Any interactions executed by the space dragon
    public const string DOAFTER_SOURCE_SPACE_DRAGON_INTERACTION = "space dragon interaction";

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:76
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        add_traits(Dm.list(TRAIT_SPACEWALK, TRAIT_FREE_HYPERSPACE_MOVEMENT, TRAIT_NO_FLOATING_ANIM, TRAIT_HEALS_FROM_CARP_RIFTS), INNATE_TRAIT);
        Waiting.NoSleep(AddElement(typeof(datum_element_simple_flying)));
        Waiting.NoSleep(AddElement(typeof(datum_element_content_barfer)));
        Waiting.NoSleep(AddElement(typeof(datum_element_wall_tearer), Dm.named("tear_time", 4 * SECONDS), Dm.named("reinforced_multiplier", 3), Dm.named("do_after_key", DOAFTER_SOURCE_SPACE_DRAGON_INTERACTION)));
        Waiting.NoSleep(AddElement(typeof(datum_element_door_pryer), Dm.named("pry_time", 4 * SECONDS), Dm.named("interaction_key", DOAFTER_SOURCE_SPACE_DRAGON_INTERACTION)));
        Waiting.NoSleep(AddComponent(typeof(datum_component_seethrough_mob)));
        Waiting.NoSleep(AddComponent(typeof(datum_component_profound_fisher), Dm.@new<obj_item_fishing_rod_mob_fisher_dragon>(this)));
        RegisterSignal(this, COMSIG_HOSTILE_PRE_ATTACKINGTARGET, nameof(pre_attack));
        RegisterSignal(this, COMSIG_MOB_STATCHANGE, nameof(on_stat_changed));
        RegisterSignal(this, COMSIG_ATOM_PRE_EX_ACT, nameof(on_exploded));

        fire_breath = Dm.@new<datum_action_cooldown_mob_cooldown_fire_breath_carp>(this);
        Waiting.NoSleep(fire_breath.Grant(this));

        buffet = Dm.@new<datum_action_cooldown_mob_cooldown_wing_buffet>(this);
        Waiting.NoSleep(buffet.Grant(this));
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:95
    public override object Destroy(float? force = null)
    {
        fire_breath = null;
        buffet = null;
        return base.Destroy(force);
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:100
    public override async DmTask<object> Login()
    {
        object dot = await base.Login();
        if (chosen_colour != null)
            return dot;
        if (Dm.truthy(client.get_award_status(typeof(datum_award_achievement_misc_sharkdragon))))
        {
            if (Dm.eq(await tgui_alert(this, I18n.T("Shall you take the dragon form or the shark form?"), I18n.T("Shark Form Unlocked"), Dm.list(I18n.T("Dragon"), I18n.T("Shark"))), I18n.T("Shark")))
                sharkify();
        }
        await rename_dragon();
        await select_colour();
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:110
    public override async DmTask mind_initialize()
    {
        await base.mind_initialize();
        if (Dm.truthy(shark_form) && Dm.lt(mind.get_skill_level(typeof(datum_skill_fishing)), SKILL_LEVEL_APPRENTICE))
            mind.set_level(typeof(datum_skill_fishing), SKILL_LEVEL_APPRENTICE, TRUE);
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:115
    public virtual void sharkify()
    {
        if (Dm.truthy(shark_form))
            return;
        pixel_z -= 3;
        base_pixel_z -= 3;
        do_jitter_animation(150);
        shark_form = TRUE;
        desc = I18n.T("A piscine mutation of the fearsome leviathan whose flight defies modern physics. Said to be the other ultimate stage in the life cycle of the Space Carp.");
        icon_state = Dm.eq(icon_state, icon_living) ? "sharkdragon" : "sharkdragon_dead";
        icon_living = "sharkdragon";
        icon_dead = "sharkdragon_dead";
        if (mind != null && Dm.lt(mind.get_skill_level(typeof(datum_skill_fishing)), SKILL_LEVEL_APPRENTICE))
            mind.set_level(typeof(datum_skill_fishing), SKILL_LEVEL_APPRENTICE, TRUE);
        client?.give_award(typeof(datum_award_achievement_misc_sharkdragon), this);
        update_appearance();
    }

    /// Allows the space dragon to pick a funny name
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:132
    public virtual async DmTask rename_dragon()
    {
        object chosen_name = await sanitize_name(reject_bad_text(await tgui_input_text(this, I18n.T("What would you like your name to be?"), I18n.T("Choose Your Name"), real_name, MAX_NAME_LEN)));
        if (!Dm.truthy(chosen_name)) // Null or empty or rejected
        {
            to_chat(this, span_warning(I18n.T("Not a valid name, please try again.")));
            await rename_dragon();
            return;
        }
        to_chat(this, span_notice(I18n.T("Your name is now [], the feared Space Dragon.", span_name(Dm.text("[]", chosen_name)))));
        await fully_replace_character_name(null, chosen_name, log_new_name: TRUE);
    }

    /// Select scale colour with the colour picker
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:142
    public virtual async DmTask select_colour()
    {
        chosen_colour = await tgui_color_picker(this, I18n.T("What colour would you like to be?"), I18n.T("Colour Selection"), COLOR_WHITE);
        if (!Dm.truthy(chosen_colour)) // Redo proc until we get a color
        {
            to_chat(this, span_warning(I18n.T("Not a valid colour, please try again.")));
            await select_colour();
            return;
        }
        DmList skin_hsv = rgb2hsv(chosen_colour);
        if (Dm.lt(skin_hsv[3], REJECT_DARK_COLOUR_THRESHOLD))
        {
            to_chat(this, span_danger(I18n.T("Invalid colour. Your colour is not bright enough.")));
            await select_colour();
            return;
        }
        await add_atom_colour(chosen_colour, FIXED_COLOUR_PRIORITY);
        update_appearance(UPDATE_OVERLAYS);
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:156
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);
        if (stat == DEAD)
            return dot;
        if (!HAS_TRAIT(this, TRAIT_WING_BUFFET))
        {
            icon_state = icon_living;
            return dot;
        }
        if (HAS_TRAIT(this, TRAIT_WING_BUFFET_TIRED))
        {
            icon_state = Dm.text("[]_gust_2", icon_living);
            return dot;
        }
        icon_state = Dm.text("[]_gust", icon_living);
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:168
    public override async DmTask<object> update_overlays(params object[] __extra)
    {
        DmList dot = await base.update_overlays(__extra) as DmList;
        string overlay_state = "overlay_base";
        if (stat == DEAD)
            overlay_state = "overlay_dead";
        else if (HAS_TRAIT(this, TRAIT_WING_BUFFET_TIRED))
            overlay_state = "overlay_gust_2";
        else if (HAS_TRAIT(this, TRAIT_WING_BUFFET))
            overlay_state = "overlay_gust";

        mutable_appearance overlay = mutable_appearance(icon, Dm.text("[]_[]", icon_living, overlay_state), appearance_flags: Dm.bitor(RESET_COLOR, KEEP_APART)) as mutable_appearance;
        Dm.append(ref dot, overlay);
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:181
    public override async DmTask<object> melee_attack(atom target = null, DmList modifiers = null, float? ignore_cooldown = null)
    {
        object dot = await base.melee_attack(target, modifiers, ignore_cooldown);
        if (!Dm.truthy(dot) || !ismecha(target))
            return dot;
        await ((obj_vehicle_sealed_mecha)target).take_damage(obj_damage, BRUTE, MELEE);
        return dot;
    }

    /// Before we attack something, check if we want to do something else instead
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:188
    [SignalHandler]
    public virtual object pre_attack(mob_living source = null, atom target = null)
    {
        if (target == this)
            return COMPONENT_HOSTILE_NO_ATTACK; // Easy to misclick yourself, let's not
        if (Dm.truthy(DOING_INTERACTION(source, DOAFTER_SOURCE_SPACE_DRAGON_INTERACTION)))
        {
            source.balloon_alert(source, I18n.T("busy!"));
            return COMPONENT_HOSTILE_NO_ATTACK;
        }
        if (isfish(target))
            Waiting.Detach(try_eat(target as atom_movable)); // INVOKE_ASYNC
        if (!isliving(target))
            return null;
        mob_living living_target = (mob_living)target;
        if (living_target.stat != DEAD)
            return null;
        Waiting.Detach(try_eat(living_target)); // INVOKE_ASYNC
        return COMPONENT_HOSTILE_NO_ATTACK;
    }

    /// Try putting something inside us
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:206
    public virtual async DmTask try_eat(atom_movable food = null)
    {
        balloon_alert(this, I18n.T("swallowing..."));
        if (Dm.truthy(await do_after(this, 3 * SECONDS, target: food)))
        {
            if (isliving(food))
                await eat((mob_living)food);
            else if (isfish(food))
                await eat_fish((obj_item_fish)food);
        }
    }

    /// Succeed in putting something inside us
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:215
    public virtual async DmTask<object> eat(mob_living food = null)
    {
        float health_recovered = Dm.num(food.maxHealth) * 0.25f;
        if (Dm.truthy(shark_form))
        {
            if (food is mob_living_basic_carp)
                health_recovered *= 1.75f; // plus 7.5 points when eating advanced space carps (from the rift)
            else
                health_recovered *= 0.75f; // minus 7.5 points when eating a human for example.
        }
        await adjust_brute_loss(round(-health_recovered, 1));
        if (QDELETED(food) || food.loc == this)
            return FALSE;
        playsound(this, Dm.resource("sound/effects/magic/demon_attack1.ogg"), 60, TRUE);
        visible_message(span_boldwarning(I18n.T("[] swallows [] whole!", this, food)));
        food.extinguish_mob(); // It's wet in there, and our food is likely to be on fire. Let's be decent and not husk them.
        await food.forceMove(this);
        return TRUE;
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:231
    public virtual async DmTask eat_fish(obj_item_fish fish = null)
    {
        //a standard fish weights about 500 units on average, rarely exceeds 2000 units, the amount healed is less than a one fiftyth of our total on average.
        float health_recovered = Dm.num(fish.weight) * 0.014f;
        if (Dm.truthy(shark_form))
            health_recovered *= 2;
        else
        {
            fish_left -= Dm.num(fish.weight);
            if (fish_left <= 0)
            {
                _addtimer(Dm.@new<datum_callback>(this, nameof(begin_sharkify)), 2 * SECONDS, file: "code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm", line: 239);
                fish_left = Dm.initial(this, (mob_living_basic_space_dragon p) => p.fish_left); //prevent begin_sharkify from being called again by eating another fish.
            }
        }
        await adjust_brute_loss(round(-health_recovered, 1));
        playsound(this, Dm.resource("sound/effects/magic/demon_attack1.ogg"), 40, TRUE);
        visible_message(span_boldwarning(I18n.T("[] swallows [] whole!", this, fish)));
        if (HAS_TRAIT(fish, TRAIT_YUCKY_FISH))
        {
            balloon_alert(this, I18n.T("disgusting!"));
            to_chat(this, span_warning(I18n.T("that [] tasted awful, you feel like you're about to throw up...", fish.name)));
            _addtimer(Dm.@new<datum_callback>(this, nameof(barf_contents)), 3 * SECONDS, file: "code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm", line: 247);
        }
        qdel(fish);
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:250
    public virtual void begin_sharkify()
    {
        do_jitter_animation(300);
        _addtimer(Dm.@new<datum_callback>(this, nameof(sharkify)), 1.2f * SECONDS, file: "code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm", line: 252);
        visible_message(span_warning(I18n.T("[] begins mutating!", this)));
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:255
    public virtual async DmTask barf_contents()
    {
        if (stat == DEAD)
            return;
        Dm.@new<obj_effect_decal_cleanable_vomit>(loc);
        playsound(this, Dm.resource("sound/effects/splat.ogg"), vol: 50, vary: TRUE);
        visible_message(span_danger(I18n.T("[] vomits up everything it ate so far!", this)));
        foreach (atom_movable eaten in Dm.each<atom_movable>(this))
        {
            if (HAS_TRAIT(eaten, TRAIT_NOT_BARFABLE))
                continue;
            await eaten.forceMove(eaten.loc);
            if (prob(90))
                await step(eaten, Dm.num(pick(GLOB.alldirs)));
        }
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:268
    public override async DmTask<object> Entered(atom_movable arrived = null, atom old_loc = null, DmList old_locs = null)
    {
        object dot = await base.Entered(arrived, old_loc, old_locs);
        if (isliving(arrived))
            RegisterSignal(arrived, COMSIG_MOB_STATCHANGE, nameof(eaten_stat_changed));
        return dot;
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:273
    public override async DmTask<object> Exited(atom_movable gone = null, object direction = null)
    {
        object dot = await base.Exited(gone, direction);
        if (isliving(gone))
            UnregisterSignal(gone, COMSIG_MOB_STATCHANGE);
        return dot;
    }

    /// Release consumed mobs if they transition from dead to alive
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:279
    [SignalHandler]
    public virtual void eaten_stat_changed(mob_living eaten = null)
    {
        if (eaten.stat == DEAD)
            return;
        Dm.@new<obj_effect_decal_cleanable_vomit>(loc);
        playsound(this, Dm.resource("sound/effects/splat.ogg"), vol: 50, vary: TRUE);
        visible_message(span_danger(I18n.T("[] vomits up []!", this, eaten)));
        Waiting.NoSleep(eaten.forceMove(loc));
        Waiting.NoSleep(eaten.Paralyze(5 * SECONDS));
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:289
    public override async DmTask<object> RangedAttack(atom A = null, object modifiers = null)
    {
        await fire_breath.Trigger(null, null, A); // Trigger(target = target)
        return null;
    }

    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:292
    public override async DmTask<object> ranged_secondary_attack(atom target = null, object modifiers = null)
    {
        await buffet.Trigger();
        return null;
    }

    /// When our stat changes, make sure we are using the correct overlay
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:296
    [SignalHandler]
    public virtual void on_stat_changed()
    {
        update_appearance(UPDATE_OVERLAYS);
    }

    /// We take devastating bomb damage as a random percentage of our maximum health instead of being gibbed
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:301
    [SignalHandler]
    public virtual object on_exploded(mob_living source = null, object severity = null, object target = null, object origin = null)
    {
        if (!Dm.eq(severity, EXPLODE_DEVASTATE))
            return null;
        // DEVIATION(DV1479): tg's rand(devastation_damage_min_percentage, devastation_damage_max_percentage) draws an integer
        // between 0.4 and 0.75, always 0, so a devastating blast would leave the dragon unharmed; the coefficient is drawn as a
        // real number in that range, the 40 to 75 percent of its health that tg's vars describe.
        float damage_coefficient = rand() * (devastation_damage_max_percentage - devastation_damage_min_percentage) + devastation_damage_min_percentage;
        Waiting.NoSleep(adjust_brute_loss(Dm.num(Dm.initial(this, (mob_living_basic_space_dragon p) => p.maxHealth)) * damage_coefficient));
        return COMPONENT_CANCEL_EX_ACT; // we handled it
    }
}

/// Subtype used by the midround/event
// tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:310
public partial class mob_living_basic_space_dragon_spawn_with_antag : mob_living_basic_space_dragon
{
    // tg: code/modules/mob/living/basic/space_fauna/space_dragon/space_dragon.dm:312
    public override async DmTask mind_initialize()
    {
        await base.mind_initialize();
        await mind.add_antag_datum(typeof(datum_antagonist_space_dragon));
    }
}
