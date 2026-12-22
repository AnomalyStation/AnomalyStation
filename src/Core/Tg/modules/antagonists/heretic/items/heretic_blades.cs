// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/heretic_blades.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The sickly blade every path's starting knowledge makes: it tells the heretic's knowledge when it hits, shatters to teleport its
// owner to safety, and stuns anyone else who tries to use it. The ash blade is data only. The blades of the other paths come with
// their paths.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/items/heretic_blades.dm:3
public partial class obj_item_melee_sickly_blade : obj_item_melee
{
    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:33
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object result = await base.examine(user, __extra);
        if (!Dm.truthy(check_usability(user as mob_living)))
            return result;

        Dm.append(ref result, span_notice(I18n.T("You can shatter the blade to teleport to a random, (mostly) safe location by <b>activating it in-hand</b>.")));
        return result;
    }

    /// Checks if the passed mob can use this blade without being stunned
    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:41
    public virtual object check_usability(mob_living user = null) => IS_HERETIC_OR_MONSTER(user) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:44
    public override async DmTask<object> pre_attack(atom target = null, mob_living user = null, DmList modifiers = null, DmList attack_modifiers = null)
    {
        object dot = await base.pre_attack(target, user, modifiers, attack_modifiers);
        if (Dm.truthy(dot))
            return dot;
        if (!Dm.truthy(check_usability(user)))
        {
            to_chat(user, span_danger(I18n.T("You feel a pulse of alien intellect lash out at your mind!")));
            var human_user = (mob_living_carbon_human)user;
            await human_user.AdjustParalyzed(5 * SECONDS);
            return TRUE;
        }
        if (Dm.truthy(Dm.bitand(user.SEND_SIGNAL(COMSIG_HERETIC_BLADE_PREATTACK, Dm.list(user, target, this)), COMPONENT_CANCEL_ATTACK_CHAIN)))
            return TRUE;

        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:58
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        var heretic_datum = GET_HERETIC(user);
        if (heretic_datum != null && Dm.truthy(heretic_datum.unlimited_blades))
            return null;
        if (HAS_TRAIT(user, TRAIT_ELDRITCH_ARENA_PARTICIPANT))
        {
            user.balloon_alert(user, I18n.T("can't escape!"));
            if (escape_attempts > 2)
            {
                to_chat(user, span_hypnophrase(span_big(I18n.T("Cowardly sheep will be slaughtered!"))));
                playsound(this, SFX_SHATTER, 70, TRUE);
                var to_remove = ((mob_living_carbon)user).get_active_hand() as obj_item_bodypart;
                await to_remove.dismember();
                deltimer(escape_timer);
                qdel(this);
                return null;
            }
            escape_attempts++;
            escape_timer = _addtimer(Dm.@new<datum_callback>(this, nameof(reset_attempts)), 2 * SECONDS, TIMER_STOPPABLE, file: "code/modules/antagonists/heretic/items/heretic_blades.dm", line: 71);
            return null;
        }
        if (HAS_TRAIT(user, TRAIT_NO_TELEPORT))
        {
            user.balloon_alert(user, I18n.T("can't break!"));
            return null;
        }
        await seek_safety(user as mob_living);
        return null;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:80
    public virtual void reset_attempts()
    {
        escape_attempts = 0;
        deltimer(escape_timer);
    }

    /// Attempts to teleport the passed mob to somewhere safe on the station, if they can use the blade.
    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:85
    public virtual async DmTask seek_safety(mob_living user = null)
    {
        var safe_turf = find_safe_turf(z, extended_safety_checks: TRUE) as turf;
        if (Dm.truthy(check_usability(user)))
        {
            if (Dm.truthy(await do_teleport(user, safe_turf, channel: TELEPORT_CHANNEL_MAGIC)))
                to_chat(user, span_warning(I18n.T("As you shatter [], you feel a gust of energy flow through your body. []", this, after_use_message)));
            else
                to_chat(user, span_warning(I18n.T("You shatter [], but your plea goes unanswered.", this)));
        }
        else
            to_chat(user, span_warning(I18n.T("You shatter [].", this)));
        playsound(this, SFX_SHATTER, 70, TRUE); //copied from the code for smashing a glass sheet onto the ground to turn it into a shard
        qdel(this);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:97
    public override async DmTask afterattack(atom target = null, mob user = null, DmList modifiers = null, DmList attack_modifiers = null)
    {
        user.SEND_SIGNAL(COMSIG_HERETIC_BLADE_ATTACK, Dm.list(user, target, this));
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:100
    public override async DmTask<object> ranged_interact_with_atom(atom interacting_with = null, mob_living user = null, DmList modifiers = null)
    {
        user.SEND_SIGNAL(COMSIG_HERETIC_RANGED_BLADE_ATTACK, Dm.list(user, interacting_with, this));
        await DmTask.CompletedTask;
        return ITEM_INTERACT_BLOCKING;
    }
}

// Path of Flesh's blade
// tg: code/modules/antagonists/heretic/items/heretic_blades.dm:124
public partial class obj_item_melee_sickly_blade_flesh : obj_item_melee_sickly_blade
{
    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:132
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        Waiting.NoSleep(AddComponent(
            typeof(datum_component_blood_walk),
            Dm.named("blood_type", typeof(obj_effect_decal_cleanable_blood)),
            Dm.named("blood_spawn_chance", 66.6f),
            Dm.named("max_blood", INFINITY)));

        Waiting.NoSleep(AddComponent(
            typeof(datum_component_bloody_spreader),
            Dm.named("blood_dna", Dm.list(Dm.kv("Alien DNA", get_blood_type(typeof(datum_blood_type_xeno)))))));
        return dot;
    }
}

// Path of the Blade's... blade.
// Opting for /dark instead of /blade to avoid "sickly_blade/blade".
// tg: code/modules/antagonists/heretic/items/heretic_blades.dm:158
public partial class obj_item_melee_sickly_blade_dark : obj_item_melee_sickly_blade
{
    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:169
    public override async DmTask afterattack(atom target = null, mob user = null, DmList modifiers = null, DmList attack_modifiers = null)
    {
        await base.afterattack(target, user, modifiers, attack_modifiers);
        if (!Dm.truthy(infused) || target == user || target is not mob_living living_target || QDELETED(target))
            return;
        if (GET_HERETIC(user) is not datum_antagonist_heretic heretic_datum)
            return;

        // Apply our heretic mark
        if (heretic_datum.get_knowledge(typeof(datum_heretic_knowledge_limited_amount_starting_base_blade)) is not datum_heretic_knowledge_limited_amount_starting_base_blade mark_to_apply)
            return;
        await mark_to_apply.create_mark(user as mob_living, living_target);
        infused = FALSE;
        update_appearance(UPDATE_ICON);
        await user.update_held_items();

        if (!Dm.truthy(check_behind(user, living_target)))
            return;
        // We're officially behind them, apply effects
        await mark_to_apply.backstab(user as mob_living, living_target);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:195
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        if (Dm.truthy(infused))
        {
            infused = FALSE;
            update_appearance(UPDATE_ICON);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:201
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        object dot = await base.update_icon_state(__extra);
        if (Dm.truthy(infused))
        {
            icon_state = Dm.text("[]_infused", base_icon_state);
            inhand_icon_state = Dm.text("[]_infused", base_icon_state);
        }
        else
        {
            icon_state = Dm.str(base_icon_state);
            inhand_icon_state = Dm.str(base_icon_state);
        }
        return dot;
    }
}

// What!? This blade is given to cultists as an altar item when they sacrifice a heretic.
// It is also given to the heretic themself if they sacrifice a cultist.
// tg: code/modules/antagonists/heretic/items/heretic_blades.dm:243
public partial class obj_item_melee_sickly_blade_cursed : obj_item_melee_sickly_blade
{
    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:255
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);

        string examine_text = I18n.T("Allows the scribing of blood runes of the cult of Nar'Sie.\nThe combination of eldritch power and Nar'Sie's might allows for vastly increased rune drawing speed,\nalongside the vicious strength of the blade being more powerful than usual.\n\n<b>It can also be shattered in-hand by cultists (via right-click), teleporting them to relative safety.<b>");

        Waiting.NoSleep(AddComponent(typeof(datum_component_cult_ritual_item), span_cult(examine_text), Dm.named("turfs_that_boost_us", typeof(turf)))); // Always fast to draw!
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:265
    public override async DmTask<object> attack_self_secondary(mob user = null, object modifiers = null)
    {
        await seek_safety(user as mob_living, secondary_attack: true);
        return null;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:268
    public override async DmTask seek_safety(mob_living user = null)
        => await seek_safety(user, secondary_attack: false);

    public virtual async DmTask seek_safety(mob_living user, bool secondary_attack)
    {
        if (Dm.truthy(IS_CULTIST(user)) && !secondary_attack)
            return;
        await base.seek_safety(user);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:273
    public override object check_usability(mob_living user = null)
    {
        if (IS_HERETIC_OR_MONSTER(user) || Dm.truthy(IS_CULTIST(user)))
            return TRUE;
        if (Dm.truthy(prob(15)))
        {
            to_chat(user, span_cult_large((string)pick(I18n.T("\"An untouched mind? Amusing.\""), I18n.T("\" I suppose it isn't worth the effort to stop you.\""), I18n.T("\"Go ahead. I don't care.\""), I18n.T("\"You'll be mine soon enough.\""))));
            var human_user = user;
            Waiting.NoSleep(human_user.apply_damage(5, BURN, ((mob_living_carbon)user).get_active_hand()));
            playsound(this, SFX_SEAR, 25, TRUE);
            to_chat(user, span_danger(I18n.T("Your hand sizzles."))); // Nar nar might not care but their essence still doesn't like you
        }
        else if (Dm.truthy(prob(15)))
        {
            to_chat(user, span_big(span_hypnophrase(I18n.T("LW'NAFH'NAHOR UH'ENAH'YMG EPGOKA AH NAFL MGEMPGAH'EHYE"))));
            to_chat(user, span_danger(I18n.T("Horrible, unintelligible utterances flood your mind!")));
            Waiting.NoSleep(user.adjust_organ_loss(ORGAN_SLOT_BRAIN, 15)); // This can kill you if you ignore it
        }
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:287
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (IS_HERETIC_OR_MONSTER(user))
            after_use_message = "The Mansus hears your call...";
        else if (Dm.truthy(IS_CULTIST(user)))
            after_use_message = "Nar'Sie hears your call...";
        else
            after_use_message = null;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:296
    public override async DmTask<object> interact_with_atom(atom target = null, mob_living user = null, DmList modifiers = null)
    {
        await base.interact_with_atom(target, user, modifiers);

        var heretic_datum = GET_HERETIC(user);
        if (heretic_datum == null)
            return NONE;

        // Can only carve runes with it if off combat mode.
        if (isopenturf(target) && !Dm.truthy(user.combat_mode))
        {
            heretic_datum.try_draw_rune(user, (turf)target, drawing_time: 14 * SECONDS); // Faster than pen, slower than cicatrix
            return ITEM_INTERACT_BLOCKING;
        }
        return NONE;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:309
    public override async DmTask<object> hit_reaction(mob_living_carbon_human owner = null, atom_movable hitby = null, string attack_text = null, float? final_block_chance = null, float? damage = null, float? attack_type = null, string damage_type = null)
    {
        if (attack_type == OVERWHELMING_ATTACK)
            return FALSE;
        return await base.hit_reaction(owner, hitby, attack_text, final_block_chance, damage, attack_type, damage_type);
    }
}

// Weaker blade variant given to people so they can participate in the heretic arena spell
// tg: code/modules/antagonists/heretic/items/heretic_blades.dm:315
public partial class obj_item_melee_sickly_blade_training : obj_item_melee_sickly_blade
{
    // tg: code/modules/antagonists/heretic/items/heretic_blades.dm:322
    public override object check_usability(mob_living user = null)
    {
        return TRUE; // If you can hold this, you can use it
    }
}
