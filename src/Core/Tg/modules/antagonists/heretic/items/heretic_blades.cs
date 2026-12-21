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
