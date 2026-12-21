// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/cult/blood_magic.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The blood magic action that prepares blood spells and the spells themselves; the hands' items are further down this file.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/cult/blood_magic.dm:9
public partial class datum_action_innate_cult_blood_magic : datum_action_innate_cult
{
    // tg: code/modules/antagonists/cult/blood_magic.dm:19
    public override async DmTask Remove(mob remove_from = null)
    {
        foreach (var X in Dm.each(spells))
            qdel(X);
        await base.Remove(remove_from);
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:24
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (!Dm.truthy(IS_CULTIST(owner)))
            return FALSE;
        return await base.IsAvailable(feedback);
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:29
    public virtual async DmTask Positioning()
    {
        foreach (datum_hud hud in Dm.each<datum_hud>(viewers))
        {
            object our_view = hud.mymob?.canon_client?.view ?? "15x15";
            var button = viewers[hud] as atom_movable_screen_movable_action_button;
            DmList position = screen_loc_to_offset(button.screen_loc);
            DmList position_list = Dm.list();
            for (int possible_position = 1; possible_position <= (Dm.truthy(magic_enhanced) ? ENHANCED_BLOODCHARGE : MAX_BLOODCHARGE); possible_position++)
                Dm.append(ref position_list, possible_position);
            foreach (datum_action_innate_cult_blood_spell blood_spell in Dm.each<datum_action_innate_cult_blood_spell>(spells))
            {
                if (Dm.truthy(blood_spell.positioned))
                {
                    Dm.remove(position_list, blood_spell.positioned);
                    continue;
                }
                var moving_button = blood_spell.viewers[hud] as atom_movable_screen_movable_action_button;
                if (moving_button == null)
                    continue;
                float first_available_slot = Dm.num(position_list[1]);
                float our_x = Dm.num(position[1]) + first_available_slot * ICON_SIZE_X; // Offset any new buttons into our list
                await hud.position_action(moving_button, offset_to_screen_loc(our_x, position[2], our_view));
                blood_spell.positioned = first_available_slot;
            }
        }
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:52
    public override async DmTask<object> Activate()
    {
        bool rune = false;
        float limit = RUNELESS_MAX_BLOODCHARGE;
        foreach (obj_effect_rune_empower R in Dm.each<obj_effect_rune_empower>(range(1, owner)))
        {
            rune = true;
            break;
        }
        if (rune)
            limit = Dm.truthy(magic_enhanced) ? ENHANCED_BLOODCHARGE : MAX_BLOODCHARGE;
        if (Dm.length(spells) >= limit)
        {
            if (rune)
                to_chat(owner, span_cult_italic(I18n.T("You cannot store more than [] spells. <b>Pick a spell to remove.</b>", limit)));
            else
                to_chat(owner, span_cult_bold_italic(I18n.T("<u>You cannot store more than [] spells without an empowering rune! Pick a spell to remove.</u>", RUNELESS_MAX_BLOODCHARGE)));
            object nullify_spell = await tgui_input_list(owner, "Spell to remove", "Current Spells", spells);
            if (nullify_spell == null)
                return null;
            qdel(nullify_spell);
        }
        DmList possible_spells = Dm.list();
        foreach (Type I in Dm.each<Type>(subtypesof(typeof(datum_action_innate_cult_blood_spell))))
        {
            string cult_name = Dm.initial(I, (datum_action_innate_cult_blood_spell p) => p.name) as string;
            possible_spells[cult_name] = I;
        }
        Dm.append(ref possible_spells, "(REMOVE SPELL)");
        object entered_spell_name = await tgui_input_list(owner, "Blood spell to prepare", "Spell Choices", possible_spells);
        if (entered_spell_name == null)
            return null;
        if (Dm.eq(entered_spell_name, "(REMOVE SPELL)"))
        {
            object nullify_spell = await tgui_input_list(owner, "Spell to remove", "Current Spells", spells);
            if (nullify_spell == null)
                return null;
            qdel(nullify_spell);
        }
        var BS = possible_spells[entered_spell_name] as Type;
        if (QDELETED(this) || Dm.truthy(owner.incapacitated) || BS == null
            || (rune && Dm.locate<obj_effect_rune_empower>(range(1, owner)) == null) || Dm.length(spells) >= limit)
            return null;
        to_chat(owner, span_warning(I18n.T("You begin to carve unnatural symbols into your flesh!")));
        Dm.output_to(owner, sound(Dm.resource("sound/items/weapons/slice.ogg"), 0, 1, 10)); // SEND_SOUND
        if (!Dm.truthy(channeling))
            channeling = TRUE;
        else
        {
            to_chat(owner, span_cult_italic(I18n.T("You are already invoking blood magic!")));
            return null;
        }
        float spell_carving_timer = 10 * SECONDS;
        if (rune)
            spell_carving_timer = 4 * SECONDS;
        if (Dm.truthy(magic_enhanced))
            spell_carving_timer *= 0.5f;
        if (Dm.truthy(await do_after(owner, spell_carving_timer, target: owner)))
        {
            if (owner is mob_living_carbon_human human_owner)
                await human_owner.bleed(rune ? 8 : 40);
            var new_spell = Dm.@new(BS, owner.mind) as datum_action_innate_cult_blood_spell;
            await new_spell.Grant(owner, this);
            Dm.append(ref spells, new_spell);
            await Positioning();
            to_chat(owner, span_warning(I18n.T("Your wounds glow with power, you have prepared a [] invocation!", new_spell.name)));
        }
        channeling = FALSE;
        return null;
    }
}

// tg: code/modules/antagonists/cult/blood_magic.dm:108
public partial class datum_action_innate_cult_blood_spell : datum_action_innate_cult
{
    // tg: code/modules/antagonists/cult/blood_magic.dm:123
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        if (health_cost != 0)
            desc += Dm.text("<br>Deals <u>[] damage</u> to your arm per use.", health_cost);
        base_desc = desc;
        desc += Dm.text("<br><b><u>Has [] use[] remaining</u></b>.", charges, charges == 1 ? "" : "s");
        all_magic = __extra.Length > 0 ? __extra[0] as datum_action_innate_cult_blood_magic : null;
        return await base.Grant(grant_to);
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:131
    public override async DmTask Remove(mob remove_from = null)
    {
        if (all_magic != null)
            Dm.remove(all_magic.spells, this);
        if (hand_magic != null)
        {
            qdel(hand_magic);
            hand_magic = null;
        }
        await base.Remove(remove_from);
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:139
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (!Dm.truthy(IS_CULTIST(owner)) || Dm.truthy(owner.incapacitated) || (charges == 0 && Dm.truthy(deletes_on_empty)))
            return FALSE;
        return await base.IsAvailable(feedback);
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:144
    public override async DmTask<object> Activate()
    {
        if (magic_path == null) // only concerned with spells that flow from the hand
            return null;
        if (hand_magic != null)
        {
            qdel(hand_magic);
            hand_magic = null;
            to_chat(owner, span_warning(I18n.T("You snuff out the spell, saving it for later.")));
            return null;
        }
        hand_magic = Dm.@new(magic_path, owner, this) as obj_item_melee_blood_magic;
        if (!Dm.truthy(await owner.put_in_hands(hand_magic)))
        {
            qdel(hand_magic);
            hand_magic = null;
            to_chat(owner, span_warning(I18n.T("You have no empty hand for invoking blood magic!")));
            return null;
        }
        to_chat(owner, span_notice(I18n.T("Your wounds glow as you invoke the [].", name)));
        return null;
    }

    /// The shared tail of a spell cast from the action itself: a charge is spent and the spell goes when it is empty.
    protected void spend_charge(string spell_name)
    {
        charges--;
        SSblackbox.record_feedback("tally", "cult_spell_invoke", 1, spell_name);
        if (charges <= 0)
            qdel(this);
    }

    /// desc = base_desc + "Has [charges] use(s) remaining" then build_all_button_icons()
    protected async DmTask refresh_charges_desc()
    {
        desc = base_desc;
        desc += Dm.text("<br><b><u>Has [] use[] remaining</u></b>.", charges, charges == 1 ? "" : "s");
        await build_all_button_icons();
    }
}

// tg: code/modules/antagonists/cult/blood_magic.dm:194
public partial class datum_action_innate_cult_blood_spell_emp : datum_action_innate_cult_blood_spell
{
    // tg: code/modules/antagonists/cult/blood_magic.dm:202
    public override async DmTask<object> Activate()
    {
        await owner.whisper(invocation, language: typeof(datum_language_common), forced: "cult invocation");
        owner.visible_message(span_warning(I18n.T("[]'s hand flashes a bright blue!", owner)),
            span_cult_italic(I18n.T("You speak the cursed words, emitting an EMP blast from your hand.")));
        await empulse(owner, 2, 5, emp_source: this);
        spend_charge(name);
        return null;
    }
}

// tg: code/modules/antagonists/cult/blood_magic.dm:239
public partial class datum_action_innate_cult_blood_spell_dagger : datum_action_innate_cult_blood_spell
{
    // tg: code/modules/antagonists/cult/blood_magic.dm:246
    public override async DmTask<object> Activate()
    {
        turf owner_turf = get_turf(owner);
        await owner.whisper(invocation, language: typeof(datum_language_common), forced: "cult invocation");
        owner.visible_message(span_warning(I18n.T("[]'s hand glows red for a moment.", owner)),
            span_cult_italic(I18n.T("Your plea for aid is answered, and light begins to shimmer and take form within your hand!")));
        var summoned_blade = Dm.@new(summoned_type, owner_turf) as obj_item;
        if (Dm.truthy(await owner.put_in_hands(summoned_blade)))
            to_chat(owner, span_warning(I18n.T("A [] appears in your hand!", summoned_blade)));
        else
            owner.visible_message(span_warning(I18n.T("A [] appears at []'s feet!", summoned_blade, owner)),
                span_cult_italic(I18n.T("A [] materializes at your feet.", summoned_blade)));
        Dm.output_to(owner, sound(Dm.resource("sound/effects/magic.ogg"), FALSE, 0, 25)); // SEND_SOUND
        spend_charge(name);
        return null;
    }
}

// tg: code/modules/antagonists/cult/blood_magic.dm:273
public partial class datum_action_innate_cult_blood_spell_horror : datum_action_innate_cult_blood_spell
{
    // tg: code/modules/antagonists/cult/blood_magic.dm:281
    public override async DmTask<object> InterceptClickOn(mob_living clicker = null, object @params = null, atom clicked_on = null)
    {
        turf caller_turf = get_turf(clicker);
        if (caller_turf == null)
            return FALSE;

        if (!(clicked_on is mob_living_carbon_human) || Dm.num(get_dist(clicker, clicked_on)) > 7)
            return FALSE;

        var human_clicked = clicked_on as mob_living_carbon_human;
        if (Dm.truthy(IS_CULTIST(human_clicked)))
            return FALSE;

        return await base.InterceptClickOn(clicker, @params, clicked_on);
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:293
    public override async DmTask<object> do_ability(mob_living clicker = null, atom clicked_on = null)
    {
        var human = clicked_on as mob_living_carbon_human;
        await human.set_hallucinations_if_lower(240 * SECONDS);
        Dm.output_to(clicker, sound(Dm.resource("sound/effects/ghost.ogg"), FALSE, TRUE, 50)); // SEND_SOUND

        image sparkle_image = Dm.image(Dm.resource("icons/effects/cult.dmi"), human, "bloodsparkles", ABOVE_MOB_LAYER);
        human.add_alt_appearance(typeof(datum_atom_hud_alternate_appearance_basic_has_antagonist_cult), "cult_apoc", sparkle_image, NONE);

        _addtimer(Dm.@new<datum_callback>(human, "remove_alt_appearance", "cult_apoc", TRUE), 4 * MINUTES, Dm.bitor(TIMER_OVERRIDE, TIMER_UNIQUE), file: "code/modules/antagonists/cult/blood_magic.dm", line: 290);
        to_chat(clicker, span_cult_bold(I18n.T("[] has been cursed with living nightmares!", human)));

        charges--;
        await refresh_charges_desc();
        SSblackbox.record_feedback("tally", "cult_spell_invoke", 1, name);
        if (charges <= 0)
        {
            to_chat(clicker, span_cult(I18n.T("You have exhausted the spell's power!")));
            qdel(this);
        }

        return TRUE;
    }
}

// tg: code/modules/antagonists/cult/blood_magic.dm:313
public partial class datum_action_innate_cult_blood_spell_veiling : datum_action_innate_cult_blood_spell
{
    // tg: code/modules/antagonists/cult/blood_magic.dm:322
    public override async DmTask<object> Activate()
    {
        if (!Dm.truthy(revealing))
        {
            owner.visible_message(span_warning(I18n.T("Thin grey dust falls from []'s hand!", owner)),
                span_cult_italic(I18n.T("You invoke the veiling spell, hiding nearby runes.")));
            charges--;
            Dm.output_to(owner, sound(Dm.resource("sound/effects/magic/smoke.ogg"), 0, 1, 25)); // SEND_SOUND
            await owner.whisper(invocation, language: typeof(datum_language_common), forced: "cult invocation");
            foreach (obj_effect_rune R in Dm.each<obj_effect_rune>(range(5, owner)))
                R.conceal();
            foreach (obj_structure_destructible_cult S in Dm.each<obj_structure_destructible_cult>(range(5, owner)))
                S.conceal();
            foreach (turf_open_floor_engine_cult T in Dm.each<turf_open_floor_engine_cult>(range(5, owner)))
            {
                if (T.realappearance == null)
                    continue;
                T.realappearance.alpha = 0;
            }
            foreach (obj_machinery_door_airlock_cult AL in Dm.each<obj_machinery_door_airlock_cult>(range(5, owner)))
                AL.conceal();
            revealing = TRUE;
            name = "Reveal Runes";
            button_icon_state = "back";
        }
        else
        {
            owner.visible_message(span_warning(I18n.T("A flash of light shines from []'s hand!", owner)),
                span_cult_italic(I18n.T("You invoke the counterspell, revealing nearby runes.")));
            charges--;
            await owner.whisper(invocation, language: typeof(datum_language_common), forced: "cult invocation");
            Dm.output_to(owner, sound(Dm.resource("sound/effects/magic/enter_blood.ogg"), 0, 1, 25)); // SEND_SOUND
            foreach (obj_effect_rune R in Dm.each<obj_effect_rune>(range(7, owner))) //More range in case you weren't standing in exactly the same spot
                R.reveal();
            foreach (obj_structure_destructible_cult S in Dm.each<obj_structure_destructible_cult>(range(6, owner)))
                S.reveal();
            foreach (turf_open_floor_engine_cult T in Dm.each<turf_open_floor_engine_cult>(range(6, owner)))
            {
                if (T.realappearance == null)
                    continue;
                T.realappearance.alpha = Dm.initial(T.realappearance, (atom p) => p.alpha) as float? ?? 255;
            }
            foreach (obj_machinery_door_airlock_cult AL in Dm.each<obj_machinery_door_airlock_cult>(range(6, owner)))
                AL.reveal();
            revealing = FALSE;
            name = "Conceal Runes";
            button_icon_state = "gone";
        }
        SSblackbox.record_feedback("tally", "cult_spell_invoke", 1, "Conceal Runes");
        if (charges <= 0)
            qdel(this);
        await refresh_charges_desc();
        return null;
    }
}

// tg: code/modules/antagonists/cult/blood_magic.dm:341
public partial class obj_item_melee_blood_magic : obj_item_melee
{
    protected const int USES_TO_BLOOD = 2; // tg: blood_magic.dm:2
    protected const int BLOOD_DRAIN_GAIN = 50; // tg: blood_magic.dm:4
    protected const float SELF_HEAL_PENALTY = 1.65f; // tg: blood_magic.dm:6

    /// The spell action this hand belongs to (tg's `source`, which the generated field types as a typepath).
    public datum_action_innate_cult_blood_spell spell_source;

    // tg: code/modules/antagonists/cult/blood_magic.dm:364
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (__extra.Length > 0 && __extra[0] is datum_action_innate_cult_blood_spell spell)
        {
            spell_source = spell;
            uses = spell_source.charges;
            health_cost = spell_source.health_cost;
        }
        return dot;
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:370
    public override object Destroy(float? force = null)
    {
        if (!QDELETED(spell_source))
        {
            if (uses <= 0 && Dm.truthy(spell_source.deletes_on_empty))
            {
                spell_source.hand_magic = null;
                qdel(spell_source);
                spell_source = null;
            }
            else
            {
                spell_source.hand_magic = null;
                spell_source.charges = uses;
                spell_source.desc = spell_source.base_desc;
                spell_source.desc += Dm.text("<br><b><u>Has [] use[] remaining</u></b>.", uses, uses == 1 ? "" : "s");
                Waiting.NoSleep(spell_source.build_all_button_icons());
            }
        }
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:385
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        await cast_spell(user, user as mob_living_carbon);
        return null;
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:388
    public override async DmTask<object> attack__proc(mob_living target_mob = null, mob_living user = null, DmList modifiers = null, object attack_modifiers = null, params object[] __extra)
    {
        if (!Dm.truthy(await cast_spell(target_mob, user as mob_living_carbon)))
            return null;
        log_combat(user, target_mob, "used a cult spell on", this, "");
        SSblackbox.record_feedback("tally", "cult_spell_invoke", 1, name);
        target_mob.lastattacker = user.real_name;
        target_mob.lastattackerckey = user.ckey;
        await user.do_attack_animation(target_mob);
        return null;
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:397
    public override async DmTask<object> interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        if (!(user is mob_living_carbon) || !Dm.truthy(IS_CULTIST(user)))
        {
            uses = 0;
            qdel(this);
            return ITEM_INTERACT_BLOCKING;
        }

        if (interacting_with is mob_living)
            return ITEM_INTERACT_SKIP_TO_ATTACK;

        string spell_name = spell_source.name; // Spell action is deleted in cast_spell() if we're out of charges

        if (!Dm.truthy(await cast_spell(interacting_with, user as mob_living_carbon)))
            return ITEM_INTERACT_BLOCKING;

        await user.do_attack_animation(interacting_with);
        log_combat(user, interacting_with, "used a cult spell on", spell_name);
        SSblackbox.record_feedback("tally", "cult_spell_invoke", 1, name);
        return ITEM_INTERACT_SUCCESS;
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:415
    public virtual async DmTask<object> cast_spell(atom target = null, mob_living_carbon user = null)
    {
        if (Dm.truthy(invocation))
            await user.whisper(invocation, language: typeof(datum_language_common), forced: "cult invocation");
        if (health_cost != 0)
        {
            if (user.active_hand_index == 1)
                await user.apply_damage(health_cost, BRUTE, BODY_ZONE_L_ARM, wound_bonus: CANT_WOUND);
            else
                await user.apply_damage(health_cost, BRUTE, BODY_ZONE_R_ARM, wound_bonus: CANT_WOUND);
        }
        if (uses <= 0)
        {
            qdel(this);
            return TRUE;
        }
        if (spell_source != null)
        {
            spell_source.desc = spell_source.base_desc;
            spell_source.desc += Dm.text("<br><b><u>Has [] use[] remaining</u></b>.", uses, uses == 1 ? "" : "s");
            await spell_source.build_all_button_icons();
        }
        return TRUE;
    }

    /// check_menu of the construction aura and the blood rite aura: the user must be a mob, awake and next to the hand.
    public async DmTask<object> check_menu_adjacent(mob user = null)
    {
        if (user == null)
            throw Dm.CRASH("The cult radial menu was accessed by something other than a valid user.");
        if (Dm.truthy(user.incapacitated) || !Dm.truthy(await user.Adjacent(this)))
            return FALSE;
        return TRUE;
    }
}

// tg: code/modules/antagonists/cult/blood_magic.dm:434
public partial class obj_item_melee_blood_magic_stun : obj_item_melee_blood_magic
{
    // tg: code/modules/antagonists/cult/blood_magic.dm:441
    public override async DmTask<object> cast_spell(atom target_atom = null, mob_living_carbon user = null)
    {
        var target = target_atom as mob_living;
        if (target == null || Dm.truthy(IS_CULTIST(target)))
            return null;
        datum_antagonist_cult cultist = GET_CULTIST(user);
        datum_team_cult cult_team = cultist?.get_team() as datum_team_cult;
        float effect_coef = 1;
        if (cult_team != null && Dm.truthy(cult_team.cult_ascendent))
            effect_coef = 0.1f;
        else if (cult_team != null && Dm.truthy(cult_team.cult_risen))
            effect_coef = 0.4f;
        if (Dm.truthy(IS_CULTIST(user)) && GET_CULTIST(user) == null)
            effect_coef = 0.2f;
        user.visible_message(
            span_warning(I18n.T("[] holds up [] hand, which explodes in a flash of red light!", user, user.p_their())),
            span_cult_italic(I18n.T("You attempt to stun [] with the spell!", target)),
            visible_message_flags: ALWAYS_SHOW_SELF_MESSAGE);
        user.mob_light(range: 1.1f, power: 2, color: LIGHT_COLOR_BLOOD_MAGIC, duration: 0.2f * SECONDS);
        uses--;
        // Heretics are momentarily disoriented by the stunning aura. Enough for both parties to go 'oh shit' but only a mild combat ability.
        // Heretics have an identical effect on their grasp. The cultist's worse spell preparation is offset by their extra gear and teammates.
        if (Dm.truthy(IS_HERETIC(target)))
        {
            await target.AdjustKnockdown(0.5f * SECONDS);
            await target.adjust_confusion_up_to(1.5f * SECONDS, 3 * SECONDS);
            await target.adjust_dizzy_up_to(1.5f * SECONDS, 3 * SECONDS);
            ADD_TRAIT(target, TRAIT_NO_SIDE_KICK, REF(this)); // We don't want this to be a good stunning tool, just minor disorientation
            _addtimer(TRAIT_CALLBACK_REMOVE(target, TRAIT_NO_SIDE_KICK, REF(this)), 1 * SECONDS, file: "code/modules/antagonists/cult/blood_magic.dm", line: 478);

            object old_color = target.color;
            target.color = COLOR_HERETIC_GREEN;
            animate(target, Dm.named("color", old_color), Dm.named("time", 4 * SECONDS), Dm.named("easing", (int)SINE_EASING | (int)EASE_IN));
            target.mob_light(range: 1.5f, power: 2.5f, color: COLOR_HERETIC_GREEN, duration: 0.5f * SECONDS);
            playsound(target, "sound/effects/magic/magic_block_mind.ogg", 150, TRUE); // insanely quiet

            to_chat(user, span_warning(I18n.T("An eldritch force intervenes as you touch [], absorbing most of the effects!", target)));
            to_chat(target, span_warning(I18n.T("As [] touches you with vile magicks, the Mansus absorbs most of the effects!", user)));
            target.balloon_alert_to_viewers(I18n.T("absorbed!"));
            return await base.cast_spell(target_atom, user);
        }

        if (Dm.truthy(target.can_block_magic()))
        {
            to_chat(user, span_warning(I18n.T("The spell had no effect!")));
            return await base.cast_spell(target_atom, user);
        }

        to_chat(user, span_cult_italic(I18n.T("In a brilliant flash of red, [] falls to the ground!", target)));
        await target.Paralyze(16 * SECONDS * effect_coef);
        await target.flash_act(1, TRUE);
        if (target is mob_living_silicon silicon_target)
            await silicon_target.emp_act(EMP_HEAVY);
        else if (target is mob_living_carbon carbon_target)
        {
            await carbon_target.adjust_silence(12 * SECONDS * effect_coef);
            await carbon_target.adjust_stutter(30 * SECONDS * effect_coef);
            await carbon_target.adjust_timed_status_effect(30 * SECONDS * effect_coef, typeof(datum_status_effect_speech_slurring_cult));
            await carbon_target.set_jitter_if_lower(30 * SECONDS * effect_coef);
        }
        return await base.cast_spell(target_atom, user);
    }
}

// tg: code/modules/antagonists/cult/blood_magic.dm:499
public partial class obj_item_melee_blood_magic_teleport : obj_item_melee_blood_magic
{
    // tg: code/modules/antagonists/cult/blood_magic.dm:505
    public override async DmTask<object> cast_spell(atom target_atom = null, mob_living_carbon user = null)
    {
        var target = target_atom as mob_living;
        if (target == null || !Dm.truthy(IS_CULTIST(target)))
        {
            to_chat(user, span_warning(I18n.T("You can only teleport cultists with this spell!")));
            return null;
        }

        DmList potential_runes = Dm.list();
        DmList teleportnames = Dm.list();
        foreach (obj_effect_rune_teleport teleport_rune in Dm.each<obj_effect_rune_teleport>(GLOB.teleport_runes))
            potential_runes[avoid_assoc_duplicate_keys(teleport_rune.listkey, teleportnames)] = teleport_rune;

        if (Dm.length(potential_runes) == 0)
        {
            to_chat(user, span_warning(I18n.T("There are no valid runes to teleport to!")));
            return null;
        }
        turf T = get_turf(this);
        if (Dm.truthy(is_away_level(T.z)))
        {
            to_chat(user, span_cult_italic(I18n.T("You are not in the right dimension!")));
            return null;
        }
        object input_rune_key = await tgui_input_list(user, "Rune to teleport to", "Teleportation Target", potential_runes); //we know what key they picked
        if (input_rune_key == null)
            return null;
        if (potential_runes[input_rune_key] == null)
        {
            to_chat(user, span_warning(I18n.T("You must pick a valid rune!")));
            return null;
        }
        var actual_selected_rune = potential_runes[input_rune_key] as obj_effect_rune_teleport; //what rune does that key correspond to?
        if (QDELETED(this) || user == null || !Dm.truthy(user.is_holding(this)) || Dm.truthy(user.incapacitated) || actual_selected_rune == null)
            return null;
        turf dest = get_turf(actual_selected_rune);
        if (Dm.truthy(await dest.is_blocked_turf(TRUE)))
        {
            to_chat(user, span_warning(I18n.T("The target rune is blocked. You cannot teleport there.")));
            return null;
        }
        uses--;
        turf origin = get_turf(user);
        if (Dm.truthy(await do_teleport(target, dest, channel: TELEPORT_CHANNEL_CULT)))
        {
            origin.visible_message(
                span_warning(I18n.T("Dust flows from []'s hand, and [] disappear[] with a sharp crack!", user, user.p_they(), user.p_s())),
                span_cult_italic(I18n.T("You speak the words of the talisman and find yourself somewhere else!")),
                span_hear(I18n.T("You hear a sharp crack.")));
            dest.visible_message(
                span_warning(I18n.T("There is a boom of outrushing air as something appears above the rune!")),
                null,
                span_hear(I18n.T("You hear a boom.")));
            playsound(origin, SFX_PORTAL_ENTER, 50, TRUE, SILENCED_SOUND_EXTRARANGE);
            playsound(dest, SFX_PORTAL_ENTER, 50, TRUE, SILENCED_SOUND_EXTRARANGE);
        }
        return await base.cast_spell(target_atom, user);
    }
}

// tg: code/modules/antagonists/cult/blood_magic.dm:555
public partial class obj_item_melee_blood_magic_shackles : obj_item_melee_blood_magic
{
    // tg: code/modules/antagonists/cult/blood_magic.dm:561
    public override async DmTask<object> cast_spell(atom target = null, mob_living_carbon user = null)
    {
        if (target is not mob_living_carbon C)
            return null;
        if (Dm.truthy(IS_CULTIST(C)))
            return null;
        if (!Dm.truthy(C.canBeHandcuffed()))
        {
            user.visible_message(span_cult_italic(I18n.T("This victim doesn't have enough arms to complete the restraint!")));
            return null;
        }
        await CuffAttack(C, user);
        return await base.cast_spell(target, user);
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:572
    public virtual async DmTask CuffAttack(mob_living_carbon C = null, mob_living user = null)
    {
        if (!Dm.truthy(C.handcuffed))
        {
            playsound(loc as atom, "sound/items/weapons/cablecuff.ogg", 30, TRUE, -2);
            C.visible_message(span_danger(I18n.T("[] begins restraining [] with dark magic!", user, C)),
                span_userdanger(I18n.T("[] begins shaping dark magic shackles around your wrists!", user)));
            if (Dm.truthy(await do_after(user, 3 * SECONDS, C)))
            {
                if (!Dm.truthy(C.handcuffed))
                {
                    await C.equip_to_slot_or_del(Dm.@new<obj_item_restraints_handcuffs_cult>(), ITEM_SLOT_HANDCUFFED, indirect_action: TRUE);
                    await C.adjust_silence(10 * SECONDS);
                    to_chat(user, span_notice(I18n.T("You shackle [].", C)));
                    log_combat(user, C, "shackled");
                    uses--;
                }
                else
                    to_chat(user, span_warning(I18n.T("[] is already bound.", C)));
            }
            else
                to_chat(user, span_warning(I18n.T("You fail to shackle [].", C)));
        }
        else
            to_chat(user, span_warning(I18n.T("[] is already bound.", C)));
    }
}

// tg: code/modules/antagonists/cult/blood_magic.dm:598
public partial class obj_item_melee_blood_magic_construction : obj_item_melee_blood_magic
{
    // tg: code/modules/antagonists/cult/blood_magic.dm:697
    public virtual async DmTask<object> check_menu(mob user = null)
    {
        return await check_menu_adjacent(user);
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:605
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        var lines = dot as DmList ?? Dm.list();
        Dm.append(ref lines, I18n.T("<u>A sinister spell used to convert:</u>\n\tPlasteel into runed metal\n\t[] iron into a construct shell\n\tLiving cyborgs into constructs after a delay\n\tCyborg shells into construct shells\n\tPurified soulstones (and any shades inside) into cultist soulstones\n\tAirlocks into brittle runed airlocks after a delay (harm intent)", IRON_TO_CONSTRUCT_SHELL_CONVERSION));
        return lines;
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:615
    public override async DmTask<object> cast_spell(atom target = null, mob_living_carbon user = null)
    {
        if (Dm.truthy(channeling))
        {
            to_chat(user, span_cult_italic(I18n.T("You are already invoking twisted construction!")));
            return null;
        }

        turf T = get_turf(target);
        if (target is obj_item_stack_sheet_iron iron_candidate)
        {
            if (!Dm.truthy(await iron_candidate.use(IRON_TO_CONSTRUCT_SHELL_CONVERSION)))
            {
                to_chat(user, span_warning(I18n.T("You need [] iron to produce a construct shell!", IRON_TO_CONSTRUCT_SHELL_CONVERSION)));
                return null;
            }
            uses--;
            to_chat(user, span_warning(I18n.T("A dark cloud emanates from your hand and swirls around the iron, twisting it into a construct shell!")));
            Dm.@new<obj_structure_constructshell>(T);
            Dm.output_to(user, sound(Dm.resource("sound/effects/magic.ogg"), 0, 1, 25)); // SEND_SOUND
            return await base.cast_spell(target, user);
        }

        if (target is obj_item_stack_sheet_plasteel plasteel_candidate)
        {
            float quantity = Dm.num(plasteel_candidate.amount);
            if (!Dm.truthy(await plasteel_candidate.use(quantity)))
                return null;

            uses--;
            Dm.@new<obj_item_stack_sheet_runed_metal>(T, quantity);
            to_chat(user, span_warning(I18n.T("A dark cloud emanates from you hand and swirls around the plasteel, transforming it into runed metal!")));
            Dm.output_to(user, sound(Dm.resource("sound/effects/magic.ogg"), 0, 1, 25)); // SEND_SOUND
            return await base.cast_spell(target, user);
        }

        if (target is mob_living_silicon_robot robot_candidate)
        {
            if (robot_candidate.mmi != null || Dm.truthy(robot_candidate.shell))
            {
                channeling = TRUE;
                user.visible_message(span_danger(I18n.T("A dark cloud emanates from []'s hand and swirls around []!", user, robot_candidate)));
                playsound(T, Dm.resource("sound/machines/airlock/airlock_alien_prying.ogg"), 80, TRUE);
                object prev_color = robot_candidate.color;
                robot_candidate.color = "black";
                if (!Dm.truthy(await do_after(user, 9 * SECONDS, target: robot_candidate)))
                {
                    channeling = FALSE;
                    robot_candidate.color = prev_color;
                    return null;
                }
                await robot_candidate.undeploy();
                await robot_candidate.emp_act(EMP_HEAVY);
                object construct_class = await show_radial_menu(user, this, GLOB.construct_radial_images, custom_check: Dm.@new<datum_callback>(this, nameof(check_menu), user), require_near: TRUE, tooltips: TRUE);
                if (!Dm.truthy(await check_menu(user)) || Dm.truthy(QDELETED(robot_candidate)))
                {
                    channeling = FALSE;
                    robot_candidate.color = prev_color;
                    return null;
                }
                robot_candidate.grab_ghost();
                user.visible_message(span_danger(I18n.T("The dark cloud recedes from what was formerly [], revealing a []!", robot_candidate, construct_class)));
                await make_new_construct_from_class(construct_class, THEME_CULT, robot_candidate, user, FALSE, T);
                uses--;
                qdel(robot_candidate);
                channeling = FALSE;
                return await base.cast_spell(target, user);
            }

            uses--;
            to_chat(user, span_warning(I18n.T("A dark cloud emanates from you hand and swirls around [] - twisting it into a construct shell!", robot_candidate)));
            Dm.@new<obj_structure_constructshell>(T);
            Dm.output_to(user, sound(Dm.resource("sound/effects/magic.ogg"), 0, 1, 25)); // SEND_SOUND
            qdel(robot_candidate);
            return await base.cast_spell(target, user);
        }

        if (target is obj_machinery_door_airlock)
        {
            channeling = TRUE;
            playsound(T, "sound/machines/airlock/airlockforced.ogg", 50, TRUE);
            do_sparks(5, TRUE, target);
            if (!Dm.truthy(await do_after(user, 5 * SECONDS, target: user)) && !QDELETED(target))
            {
                channeling = FALSE;
                return null;
            }

            await target.narsie_act();
            uses--;
            user.visible_message(span_warning(I18n.T("Black ribbons suddenly emanate from []'s hand and cling to the airlock - twisting and corrupting it!", user)));
            Dm.output_to(user, sound(Dm.resource("sound/effects/magic.ogg"), 0, 1, 25)); // SEND_SOUND
            channeling = FALSE;
            return await base.cast_spell(target, user);
        }

        if (target is obj_item_soulstone soulstone_candidate)
        {
            if (!Dm.truthy(await soulstone_candidate.corrupt()))
                return null;

            uses--;
            to_chat(user, span_warning(I18n.T("You corrupt []!", soulstone_candidate)));
            Dm.output_to(user, sound(Dm.resource("sound/effects/magic.ogg"), 0, 1, 25)); // SEND_SOUND
            return await base.cast_spell(target, user);
        }

        to_chat(user, span_warning(I18n.T("The spell will not work on []!", target)));
        return null;
    }
}

// tg: code/modules/antagonists/cult/blood_magic.dm:700
public partial class obj_item_melee_blood_magic_armor : obj_item_melee_blood_magic
{
    // tg: code/modules/antagonists/cult/blood_magic.dm:706
    public override async DmTask<object> cast_spell(atom target = null, mob_living_carbon user = null)
    {
        if (target is not mob_living_carbon carbon_target || !Dm.truthy(IS_CULTIST(target)))
            return null;
        uses--;
        carbon_target.visible_message(span_warning(I18n.T("Otherworldly armor suddenly appears on []!", carbon_target)));
        await carbon_target.equip_to_slot_or_del(Dm.@new<obj_item_clothing_under_color_black>(), ITEM_SLOT_ICLOTHING);
        await carbon_target.equip_to_slot_or_del(Dm.@new<obj_item_clothing_suit_hooded_cultrobes_alt>(user), ITEM_SLOT_OCLOTHING);
        await carbon_target.equip_to_slot_or_del(Dm.@new<obj_item_clothing_shoes_cult_alt>(user), ITEM_SLOT_FEET);
        await carbon_target.equip_to_slot_or_del(Dm.@new<obj_item_storage_backpack_cultpack>(user), ITEM_SLOT_BACK);
        if (carbon_target == user)
            qdel(this); //Clears the hands
        await carbon_target.put_in_hands(Dm.@new<obj_item_melee_cultblade_dagger>(user));
        await carbon_target.put_in_hands(Dm.@new<obj_item_restraints_legcuffs_bola_cult>(user));
        return await base.cast_spell(target, user);
    }
}

// tg: code/modules/antagonists/cult/blood_magic.dm:724
public partial class obj_item_melee_blood_magic_manipulator : obj_item_melee_blood_magic
{
    // tg: code/modules/antagonists/cult/blood_magic.dm:958
    public virtual async DmTask<object> check_menu(mob user = null)
    {
        return await check_menu_adjacent(user);
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:729
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        var lines = dot as DmList ?? Dm.list();
        Dm.append(ref lines, I18n.T("Bloody halberd, blood bolt barrage, and blood beam cost [], [], and [] charges respectively.", BLOOD_HALBERD_COST, BLOOD_BARRAGE_COST, BLOOD_BEAM_COST));
        return lines;
    }

    // tg: code/modules/antagonists/cult/blood_magic.dm:743
    public override async DmTask<object> cast_spell(atom target = null, mob_living_carbon user = null)
    {
        if (target is mob_living_basic_construct || isshade(target))
        {
            if (Dm.truthy(await heal_construct(target, user as mob_living_carbon_human)))
                return await base.cast_spell(target, user);
            return null;
        }
        if (target is obj_effect_decal_cleanable_blood || target is turf)
        {
            await blood_draw(target, user as mob_living_carbon_human);
            return await base.cast_spell(target, user);
        }
        if (target is not mob_living_carbon_human human_bloodbag)
            return null;
        if (!Dm.truthy(CAN_HAVE_BLOOD(human_bloodbag)))
        {
            human_bloodbag.balloon_alert(user, I18n.T("no blood!"));
            return null;
        }
        if (human_bloodbag.stat == DEAD)
        {
            human_bloodbag.balloon_alert(user, I18n.T("dead!"));
            return null;
        }
        if (Dm.truthy(IS_CULTIST(human_bloodbag)) && !Dm.truthy(await heal_cultist(human_bloodbag, user as mob_living_carbon_human)))
            return null;
        if (!Dm.truthy(IS_CULTIST(human_bloodbag)) && !Dm.truthy(drain_victim(human_bloodbag, user as mob_living_carbon_human)))
            return null;
        return await base.cast_spell(target, user);
    }

    /// handles blood rites usage on constructs; only returns TRUE if some amount of healing is done
    // tg: code/modules/antagonists/cult/blood_magic.dm:769
    public virtual async DmTask<object> heal_construct(atom target = null, mob_living_carbon_human user = null)
    {
        var construct_thing = target as mob_living;
        if (!Dm.truthy(IS_CULTIST(construct_thing)))
            return FALSE;
        float missing_health = construct_thing.maxHealth - construct_thing.health;
        if (missing_health == 0)
        {
            to_chat(user, span_cult(I18n.T("That cultist doesn't require healing!")));
            return FALSE;
        }
        if (uses <= 0)
        {
            construct_thing.balloon_alert(user, I18n.T("out of blood!"));
            return FALSE;
        }
        if (uses > missing_health)
        {
            await construct_thing.adjust_brute_loss(-missing_health);
            construct_thing.visible_message(span_warning(I18n.T("[] is fully healed by []'s blood magic!", construct_thing, user)));
            uses -= missing_health;
        }
        else
        {
            await construct_thing.adjust_brute_loss(-uses);
            construct_thing.visible_message(span_warning(I18n.T("[] is partially healed by []'s blood magic!", construct_thing, user)));
            uses = 0;
        }
        playsound(get_turf(construct_thing), "sound/effects/magic/staff_healing.ogg", 25);
        user.Beam(construct_thing, icon_state: "sendbeam", time: 1 * SECONDS);
        return TRUE;
    }

    /// handles blood rites usage on human cultists: first restores blood, then heals damage (more expensive on oneself)
    // tg: code/modules/antagonists/cult/blood_magic.dm:798
    public virtual async DmTask<object> heal_cultist(mob_living_carbon_human human_bloodbag = null, mob_living_carbon_human user = null)
    {
        if (uses <= 0)
        {
            human_bloodbag.balloon_alert(user, I18n.T("out of blood!"));
            return FALSE;
        }

        /// used to ensure the proc returns TRUE if we completely restore an undamaged persons blood
        bool blood_donor = false;
        float cached_blood_volume = Dm.num(human_bloodbag.get_blood_volume());
        if (cached_blood_volume < BLOOD_VOLUME_SAFE)
        {
            float blood_needed = BLOOD_VOLUME_SAFE - cached_blood_volume;
            /// how much blood we are capable of restoring, based on spell charges
            float blood_bank = USES_TO_BLOOD * uses;
            if (blood_bank < blood_needed)
            {
                human_bloodbag.adjust_blood_volume(blood_bank);
                to_chat(user, span_danger(I18n.T("You use the last of your blood rites to restore what blood you could!")));
                uses = 0;
                return TRUE;
            }
            blood_donor = true;
            human_bloodbag.set_blood_volume(BLOOD_VOLUME_SAFE);
            uses -= Dm.round(blood_needed / USES_TO_BLOOD);
            to_chat(user, span_warning(I18n.T("Your blood rites have restored [] blood to safe levels!", human_bloodbag == user ? "your" : human_bloodbag.p_their())));
        }

        float overall_damage = Dm.num(human_bloodbag.get_brute_loss()) + Dm.num(human_bloodbag.get_fire_loss()) + Dm.num(human_bloodbag.get_tox_loss()) + Dm.num(human_bloodbag.get_oxy_loss());
        if (overall_damage == 0)
        {
            if (blood_donor)
                return TRUE;
            to_chat(user, span_cult(I18n.T("That cultist doesn't require healing!")));
            return FALSE;
        }
        /// how much damage we can/will heal
        float damage_healed = -1 * Math.Min(uses, overall_damage);
        /// how many spell charges will be consumed to heal said damage
        float healing_cost = damage_healed;
        if (human_bloodbag == user)
        {
            to_chat(user, span_cult(I18n.T("<b>Your blood healing is far less efficient when used on yourself!</b>")));
            damage_healed = -1 * Math.Min(uses * (1 / SELF_HEAL_PENALTY), overall_damage);
            healing_cost = damage_healed * SELF_HEAL_PENALTY;
        }
        uses += Dm.round(healing_cost);
        human_bloodbag.visible_message(span_warning(I18n.T("[] is [] by []blood magic!", human_bloodbag, uses == 0 ? "partially healed" : "fully healed",
            human_bloodbag == user ? human_bloodbag.p_their() + " " : Dm.text("[]'s ", human_bloodbag))));

        bool need_mob_update = false;
        need_mob_update |= Dm.truthy(await human_bloodbag.adjust_oxy_loss(damage_healed * (Dm.num(human_bloodbag.get_oxy_loss()) / overall_damage), updating_health: FALSE));
        need_mob_update |= Dm.truthy(await human_bloodbag.adjust_tox_loss(damage_healed * (Dm.num(human_bloodbag.get_tox_loss()) / overall_damage), updating_health: FALSE));
        need_mob_update |= Dm.truthy(await human_bloodbag.adjust_fire_loss(damage_healed * (Dm.num(human_bloodbag.get_fire_loss()) / overall_damage), updating_health: FALSE));
        need_mob_update |= Dm.truthy(await human_bloodbag.adjust_brute_loss(damage_healed * (Dm.num(human_bloodbag.get_brute_loss()) / overall_damage), updating_health: FALSE));
        if (need_mob_update)
            await human_bloodbag.updatehealth();
        playsound(get_turf(human_bloodbag), "sound/effects/magic/staff_healing.ogg", 25);
        Dm.@new<obj_effect_temp_visual_cult_sparks>(get_turf(human_bloodbag));
        if (user != human_bloodbag) //Dont create beam from the user to the user
            user.Beam(human_bloodbag, icon_state: "sendbeam", time: 15);
        return TRUE;
    }

    /// handles blood rites use on a non-cultist human: TRUE if blood is successfully drained from the victim
    // tg: code/modules/antagonists/cult/blood_magic.dm:845
    public virtual object drain_victim(mob_living_carbon_human human_bloodbag = null, mob_living_carbon_human user = null)
    {
        if (Dm.truthy(human_bloodbag.has_status_effect(typeof(datum_status_effect_speech_slurring_cult))))
        {
            to_chat(user, span_danger(I18n.T("[] blood has been tainted by an even stronger form of blood magic, it's no use to us like this!", human_bloodbag.p_Their())));
            return FALSE;
        }
        if (Dm.num(human_bloodbag.get_blood_volume()) <= BLOOD_VOLUME_SAFE)
        {
            to_chat(user, span_warning(I18n.T("[] missing too much blood - you cannot drain [] further!", human_bloodbag.p_Theyre(), human_bloodbag.p_them())));
            return FALSE;
        }
        human_bloodbag.adjust_blood_volume(-BLOOD_DRAIN_GAIN * USES_TO_BLOOD);
        uses += BLOOD_DRAIN_GAIN;
        user.Beam(human_bloodbag, icon_state: "drainbeam", time: 1 * SECONDS);
        playsound(get_turf(human_bloodbag), "sound/effects/magic/enter_blood.ogg", 50);
        human_bloodbag.visible_message(span_danger(I18n.T("[] drains some of []'s blood!", user, human_bloodbag)));
        to_chat(user, span_cult_italic(I18n.T("Your blood rite gains 50 charges from draining []'s blood.", human_bloodbag)));
        Dm.@new<obj_effect_temp_visual_cult_sparks>(get_turf(human_bloodbag));
        return TRUE;
    }

    /// handles blood rites use on turfs, blood pools, and blood trails
    // tg: code/modules/antagonists/cult/blood_magic.dm:864
    public virtual async DmTask blood_draw(atom target = null, mob_living_carbon_human user = null)
    {
        float blood_to_gain = 0;
        turf our_turf = get_turf(target);
        if (our_turf == null)
            return;
        foreach (obj_effect_decal_cleanable_blood blood_around_us in Dm.each<obj_effect_decal_cleanable_blood>(range(2, our_turf)))
        {
            if (Dm.eq(blood_around_us.decal_reagent, typeof(datum_reagent_blood)) || Dm.truthy((blood_around_us.reagents as datum_reagents)?.has_reagent(typeof(datum_reagent_blood))))
            {
                blood_to_gain += Math.Max(Dm.num(blood_around_us.bloodiness) * 0.6f * BLOOD_TO_UNITS_MULTIPLIER, 1);
                Dm.@new<obj_effect_temp_visual_cult_turf_floor>(get_turf(blood_around_us));
                qdel(blood_around_us);
            }
        }

        if (blood_to_gain == 0)
            return;
        user.Beam(our_turf, icon_state: "drainbeam", time: 15);
        Dm.@new<obj_effect_temp_visual_cult_sparks>(get_turf(user));
        playsound(our_turf, "sound/effects/magic/enter_blood.ogg", 50);
        to_chat(user, span_cult_italic(I18n.T("Your blood rite has gained [] charge[] from blood sources around you!", Dm.round(blood_to_gain), Dm.round(blood_to_gain) == 1 ? "" : "s")));
        uses += Math.Max(1, Dm.round(blood_to_gain));
        await DmTask.CompletedTask;
    }

    /// handles untargeted use of blood rites: the user trades in spell uses for equipment or spells
    // tg: code/modules/antagonists/cult/blood_magic.dm:891
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        DmList spells = Dm.list();
        spells["Bloody Halberd (150)"] = Dm.image(Dm.resource("icons/obj/weapons/spear.dmi"), icon_state: "occultpoleaxe0");
        spells["Blood Bolt Barrage (300)"] = Dm.image(Dm.resource("icons/obj/weapons/guns/ballistic.dmi"), icon_state: "arcane_barrage");
        spells["Blood Beam (500)"] = Dm.image(Dm.resource("icons/obj/weapons/hand.dmi"), icon_state: "disintegrate");
        object choice = await show_radial_menu(user, this, spells, custom_check: Dm.@new<datum_callback>(this, nameof(check_menu), user), require_near: TRUE);
        if (!Dm.truthy(await check_menu(user)))
        {
            to_chat(user, span_cult_italic(I18n.T("You decide against conducting a greater blood rite.")));
            return null;
        }

        if (Dm.eq(choice, "Bloody Halberd (150)"))
        {
            if (uses < BLOOD_HALBERD_COST)
            {
                to_chat(user, span_cult_italic(I18n.T("You need [] charges to perform this rite.", BLOOD_HALBERD_COST)));
                return null;
            }
            uses -= BLOOD_HALBERD_COST;
            turf current_position = get_turf(user);
            qdel(this);
            var halberd_act_granted = Dm.@new<datum_action_innate_cult_halberd>(user);
            var rite = Dm.@new<obj_item_melee_cultblade_halberd>(current_position);
            await halberd_act_granted.Grant(user, rite);
            rite.halberd_act = halberd_act_granted;
            if (Dm.truthy(await user.put_in_hands(rite)))
                to_chat(user, span_cult_italic(I18n.T("A [] appears in your hand!", rite.name)));
            else
                user.visible_message(span_warning(I18n.T("A [] appears at []'s feet!", rite.name, user)),
                    span_cult_italic(I18n.T("A [] materializes at your feet.", rite.name)));
        }
        else if (Dm.eq(choice, "Blood Bolt Barrage (300)"))
        {
            if (uses < BLOOD_BARRAGE_COST)
            {
                to_chat(user, span_cult_italic(I18n.T("You need [] charges to perform this rite.", BLOOD_BARRAGE_COST)));
                return null;
            }
            var rite = Dm.@new<obj_item_gun_magic_wand_arcane_barrage_blood>();
            uses -= BLOOD_BARRAGE_COST;
            qdel(this);
            if (Dm.truthy(await user.put_in_hands(rite)))
                to_chat(user, span_cult(I18n.T("<b>Your hands glow with power!</b>")));
            else
            {
                to_chat(user, span_cult_italic(I18n.T("You need a free hand for this rite!")));
                qdel(rite);
            }
        }
        else if (Dm.eq(choice, "Blood Beam (500)"))
        {
            if (uses < BLOOD_BEAM_COST)
            {
                to_chat(user, span_cult_italic(I18n.T("You need [] charges to perform this rite.", BLOOD_BEAM_COST)));
                return null;
            }
            var rite = Dm.@new<obj_item_blood_beam>();
            uses -= BLOOD_BEAM_COST;
            qdel(this);
            if (Dm.truthy(await user.put_in_hands(rite)))
                to_chat(user, span_cult_large(I18n.T("<b>Your hands glow with POWER OVERWHELMING!!!</b>")));
            else
            {
                to_chat(user, span_cult_italic(I18n.T("You need a free hand for this rite!")));
                qdel(rite);
            }
        }
        return null;
    }
}
