// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/items/heretic_necks.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The amber focus, the eldritch medallions and the moon amulet. The crimson medallion is the cult archives' product.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/items/heretic_necks.dm:1
public partial class obj_item_clothing_neck_heretic_focus : obj_item_clothing_neck
{
    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:12
    [DmParams("user", "slot")]
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!Dm.truthy(Dm.bitand(slot, ITEM_SLOT_NECK)) || !IS_HERETIC(user))
            return;
        START_PROCESSING(SSobj, this);
        spell_recharge_cd = world.time + cooldown_period; // COOLDOWN_START(src, spell_recharge_cd, cooldown_period)
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:19
    [DmParams("user")]
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        STOP_PROCESSING(SSobj, this);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:23
    public override object process(object seconds_per_tick = null, params object[] __extra)
    {
        if (!(spell_recharge_cd <= world.time)) // !COOLDOWN_FINISHED(src, spell_recharge_cd)
            return null;

        if (loc is not mob_living wearer || !IS_HERETIC(wearer))
            return PROCESS_KILL;

        datum_antagonist_heretic our_heretic = GET_HERETIC(wearer);
        foreach (datum_heretic_knowledge_spell spell in Dm.each<datum_heretic_knowledge_spell>(our_heretic?.get_researched_knowledge()))
            Waiting.Detach(spell.add_charges(Dm.ceil(spell.max_charges * spell.focus_recharge_amount)));

        spell_recharge_cd = world.time + cooldown_period; // COOLDOWN_START(src, spell_recharge_cd, cooldown_period)
        return null;
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_necks.dm:36
public partial class obj_item_clothing_neck_heretic_focus_crimson_medallion : obj_item_clothing_neck_heretic_focus
{
    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:46
    [DmParams("user", "slot")]
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!Dm.truthy(Dm.bitand(slot, ITEM_SLOT_NECK)))
            return;

        string team_color = COLOR_ADMIN_PINK;
        if (Dm.truthy(IS_CULTIST(user)))
        {
            var magic_holder = Dm.locate_type(typeof(datum_action_innate_cult_blood_magic), user.actions) as datum_action_innate_cult_blood_magic;
            team_color = COLOR_CULT_RED;
            magic_holder.magic_enhanced = TRUE;
        }
        else if (Dm.truthy(IS_HERETIC_OR_MONSTER(user)) && !Dm.truthy(active))
        {
            foreach (datum_action_cooldown_spell spell_action in Dm.each<datum_action_cooldown_spell>(user.actions))
            {
                spell_action.cooldown_time *= 0.5f;
                active = TRUE;
            }
            team_color = COLOR_GREEN;
        }
        else
            team_color = (string)pick(COLOR_CULT_RED, COLOR_GREEN);

        user.add_traits(Dm.list(TRAIT_MANSUS_TOUCHED, TRAIT_BLOOD_FOUNTAIN), REF(this));
        to_chat(user, span_alert(I18n.T("Your heart takes on a strange yet soothing irregular rhythm, and your blood feels significantly less viscous than it used to be. You're not sure if that's a good thing.")));
        component = await user.AddComponent(
            typeof(datum_component_aura_healing),
            3, FALSE, 1, 1, null, 5, null, 2, null, null, 0.6f, TRAIT_MANSUS_TOUCHED, team_color) as datum_component;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:80
    [DmParams("user")]
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);

        if (user is not mob_living)
            return dot;

        if (HAS_TRAIT_FROM(user, TRAIT_MANSUS_TOUCHED, REF(this)))
            to_chat(user, span_notice(I18n.T("Your heart and blood return to their regular old rhythm and flow.")));

        if (Dm.truthy(IS_HERETIC_OR_MONSTER(user)) && Dm.truthy(active))
        {
            foreach (datum_action_cooldown_spell spell_action in Dm.each<datum_action_cooldown_spell>(user.actions))
            {
                spell_action.cooldown_time *= 2;
                active = FALSE;
            }
        }
        QDEL_NULL(ref component);
        user.remove_traits(Dm.list(TRAIT_MANSUS_TOUCHED, TRAIT_BLOOD_FOUNTAIN), REF(this));

        // If boosted enable is set, to prevent false dropped() calls from repeatedly nuking the max spells.
        var magic_holder = Dm.locate_type(typeof(datum_action_innate_cult_blood_magic), user.actions) as datum_action_innate_cult_blood_magic;
        // Remove the last spell if over new limit, as we will reduce our max spell amount. Done beforehand as it causes a index out of bounds runtime otherwise.
        if (magic_holder != null && Dm.truthy(magic_holder.magic_enhanced))
        {
            qdel(magic_holder.spells[ENHANCED_BLOODCHARGE]);
            magic_holder.spells[ENHANCED_BLOODCHARGE] = null;
        }
        if (magic_holder != null)
            magic_holder.magic_enhanced = FALSE;
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:104
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        object dot = await base.attack_self(user, modifiers, __extra);
        to_chat(user, span_danger(I18n.T("You start tightly squeezing []...", this)));
        if (!Dm.truthy(await do_after(user, 1.25f * SECONDS, this)))
            return dot;
        to_chat(user, span_danger(I18n.T("[] explodes into a shower of gore and blood, drenching your arm. You can feel the blood seeping into your skin. You inmediately feel better, but soon, the feeling turns hollow as your veins itch.", this)));
        Dm.@new<obj_effect_gibspawner_generic>(get_turf(this));
        var living = (mob_living)user;
        float heal_amt = Dm.num(await living.adjust_brute_loss(-50));
        await living.adjust_fire_loss(-(50 - Math.Abs(heal_amt))); // no double dipping

        // I want it to poison the user but I also think it'd be neat if they got their juice as well. But that cancels most of the damage out. So I dunno.
        var reagents = living.reagents as datum_reagents;
        if (reagents != null)
        {
            await reagents.add_reagent(typeof(datum_reagent_fuel_unholywater), rand(6, 10));
            await reagents.add_reagent(typeof(datum_reagent_eldritch), rand(6, 10));
        }
        qdel(this);
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:119
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);

        bool magic_dude = false;
        if (Dm.truthy(IS_CULTIST(user)))
        {
            Dm.append(ref dot, span_cult_bold(I18n.T("This focus will allow you to store one extra spell and halve the empowering time, alongside providing a small regenerative effect.")));
            magic_dude = true;
        }
        if (Dm.truthy(IS_HERETIC_OR_MONSTER(user)))
            magic_dude = true;

        if (magic_dude)
            Dm.append(ref dot, span_red(I18n.T("You can also squeeze it to recover a large amount of health quickly, at a cost...")));
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/items/heretic_necks.dm:133
public partial class obj_item_clothing_neck_eldritch_amulet : obj_item_clothing_neck
{
    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:144
    [DmParams("user", "slot")]
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!Dm.truthy(Dm.bitand(slot, ITEM_SLOT_NECK)))
            return;
        if (!ishuman(user) || !IS_HERETIC_OR_MONSTER(user))
            return;

        ADD_TRAIT(user, heretic_only_trait, Dm.text("[]_[]", CLOTHING_TRAIT, REF(this)));
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:153
    [DmParams("user")]
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        object dot = await base.dropped(user, silent, __extra);
        REMOVE_TRAIT(user, heretic_only_trait, Dm.text("[]_[]", CLOTHING_TRAIT, REF(this)));
        return dot;
    }
}

// The amulet conversion tool used by moon heretics
// tg: code/modules/antagonists/heretic/items/heretic_necks.dm:171
public partial class obj_item_clothing_neck_moon_amulet : obj_item_clothing_neck
{
    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:187
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        if (IS_HERETIC(user))
            Dm.append(ref dot, span_notice(I18n.T("Wearing this amulet increases your healing speed by 50%.")));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:192
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        var living_user = user as mob_living;
        if (!IS_HERETIC(user) && Dm.truthy(Dm.bitand(slot_flags, slot)))
        {
            await channel_amulet(user, null);
            return; // Equipping the amulet as a non-heretic will give you a fat mood debuff and nothing else
        }
        if (!Dm.truthy(Dm.bitand(slot_flags, slot)))
        {
            on_amulet_deactivate(living_user);
            return;
        }
        on_amulet_activate(living_user);
    }

    /// Modifies any blades you hold/pickup/drop when the amulet is enabled
    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:203
    public virtual void on_amulet_activate(mob_living user = null)
    {
        RegisterSignal(user, COMSIG_HERETIC_BLADE_ATTACK, nameof(blade_channel));
        RegisterSignal(user, COMSIG_MOB_EQUIPPED_ITEM, nameof(on_equip_item));
        RegisterSignal(user, COMSIG_MOB_DROPPED_ITEM, nameof(on_dropped_item));
        // Just make sure we pacify blades potentially in our hands when we put on the amulet
        on_equip_item(user, user.get_active_held_item() as obj_item, ITEM_SLOT_HANDS);
        on_equip_item(user, user.get_inactive_held_item() as obj_item, ITEM_SLOT_HANDS);
        ADD_TRAIT(user, TRAIT_THERMAL_VISION, REF(this));
        // If the equipper is a moon heretic, we buff their passive
        var moon_passive = user.has_status_effect(typeof(datum_status_effect_heretic_passive_moon)) as datum_status_effect_heretic_passive_moon;
        if (moon_passive != null)
            moon_passive.amulet_equipped = TRUE;
    }

    /// Modifies any blades you hold/pickup/drop when the amulet is disabled
    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:216
    public virtual void on_amulet_deactivate(mob_living user = null)
    {
        // Make sure to restore the values of any blades we might be holding when our amulet is deactivated
        on_dropped_item(user, user.get_active_held_item() as obj_item);
        on_dropped_item(user, user.get_inactive_held_item() as obj_item);
        UnregisterSignal(user, Dm.list(COMSIG_HERETIC_BLADE_ATTACK, COMSIG_MOB_EQUIPPED_ITEM, COMSIG_MOB_DROPPED_ITEM));
        REMOVE_TRAIT(user, TRAIT_THERMAL_VISION, REF(this));
        var moon_passive = user.has_status_effect(typeof(datum_status_effect_heretic_passive_moon)) as datum_status_effect_heretic_passive_moon;
        if (moon_passive != null)
            moon_passive.amulet_equipped = FALSE;
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:225
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        on_amulet_deactivate(user as mob_living);
        return await base.dropped(user, silent, __extra);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:229
    public override async DmTask<object> attack__proc(mob_living target = null, mob_living user = null, DmList modifiers = null, object attack_modifiers = null, params object[] __extra)
    {
        if (Dm.truthy(await channel_amulet(user, target)))
            return null;
        return await base.attack__proc(target, user, modifiers, attack_modifiers, __extra);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:234
    [SignalHandler]
    public virtual void blade_channel(mob_living attacker = null, mob_living victim = null)
    {
        Waiting.NoSleep(channel_amulet(attacker, victim));
    }

    /// Makes whoever the target is a bit more insane. If they are insane enough, they will be zombified into a moon zombie
    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:239
    public virtual async DmTask<object> channel_amulet(mob user = null, atom target = null)
    {
        if (!isliving(user))
            return FALSE;
        var living_user = (mob_living)user;
        if (!IS_HERETIC_OR_MONSTER(living_user))
        {
            living_user.balloon_alert(living_user, I18n.T("you feel a presence watching you"));
            await living_user.add_mood_event("Moon Amulet Insanity", typeof(datum_mood_event_amulet_insanity));
            await living_user.mob_mood.adjust_sanity(-50);
            return FALSE;
        }
        if (!isliving(target))
            return FALSE;
        var living_target = (mob_living)target;

        if (!ishuman(target))
        {
            await living_target.adjust_fire_loss(30);
            return TRUE;
        }
        var human_target = (mob_living_carbon_human)target;
        if (IS_HERETIC_OR_MONSTER(human_target))
        {
            living_user.balloon_alert(living_user, I18n.T("resists effects!"));
            return FALSE;
        }
        if (human_target.has_status_effect(typeof(datum_status_effect_moon_slept)) != null || human_target.has_status_effect(typeof(datum_status_effect_moon_converted)) != null)
        {
            human_target.balloon_alert(living_user, I18n.T("causing damage!"));
            await human_target.adjust_organ_loss(ORGAN_SLOT_BRAIN, 25);
            return FALSE;
        }
        if (Dm.truthy(human_target.can_block_magic(MAGIC_RESISTANCE_MOON)))
            return FALSE;
        if (human_target.mob_mood == null)
            return FALSE;
        if (Dm.num(human_target.mob_mood.sanity_level) < sanity_threshold)
        {
            human_target.balloon_alert(living_user, I18n.T("their mind is too strong!"));
            await human_target.add_mood_event("Moon Amulet Insanity", typeof(datum_mood_event_amulet_insanity));
            await human_target.mob_mood.adjust_sanity(-sanity_damage);
        }
        else
        {
            if (HAS_TRAIT(target, TRAIT_MINDSHIELD))
            {
                human_target.balloon_alert(living_user, I18n.T("their mind almost bends but something protects it!"));
                await human_target.apply_status_effect(typeof(datum_status_effect_moon_slept));
                return TRUE;
            }
            user.SEND_SIGNAL(COMSIG_MOB_APPLIED_MOONLIGHT_AMULET, Dm.list(user, target));
            human_target.balloon_alert(living_user, I18n.T("their mind bends to see the truth!"));
            await human_target.apply_status_effect(typeof(datum_status_effect_moon_converted));
            living_user.log_message(Dm.text("made [] insane.", human_target), LOG_GAME);
            human_target.log_message(Dm.text("was driven insane by []", living_user), LOG_GAME);
        }
        return TRUE;
    }

    /// Modifies any blades that we equip while wearing the amulet
    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:285
    [SignalHandler]
    public virtual void on_equip_item(mob user = null, obj_item blade = null, object slot = null)
    {
        if (blade == null || !valid_weapon_type.IsInstanceOfType(blade))
            return; // We only care about modifying blades
        if (Dm.truthy(Dm.bitand(slot, ITEM_SLOT_HANDS)))
        {
            blade.force = 0;
            blade.wound_bonus = 0;
            blade.exposed_wound_bonus = 0;
            blade.armour_penetration = 200;
            RegisterSignal(blade, COMSIG_SEND_ITEM_ATTACK_MESSAGE_OBJECT, nameof(modify_attack_message));
            return;
        }
        restore_blade(blade);
    }

    // The blade's own numbers, as they were before the amulet changed them
    void restore_blade(obj_item blade)
    {
        blade.force = Dm.num(Dm.initial(blade, (obj_item p) => p.force));
        blade.wound_bonus = Dm.num(Dm.initial(blade, (obj_item p) => p.wound_bonus));
        blade.exposed_wound_bonus = Dm.num(Dm.initial(blade, (obj_item p) => p.exposed_wound_bonus));
        blade.armour_penetration = Dm.num(Dm.initial(blade, (obj_item p) => p.armour_penetration));
        UnregisterSignal(blade, COMSIG_SEND_ITEM_ATTACK_MESSAGE_OBJECT);
    }

    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:302
    [SignalHandler]
    public virtual object modify_attack_message(obj_item weapon = null, mob_living victim = null, mob_living attacker = null)
    {
        DmList attack_list = Dm.list(
            I18n.T("You sweep [] towards [], splitting [] image in two.", weapon, victim, victim.p_Their()),
            I18n.T("You strike [] with [], spilling forth a cascade from within. Immaculate.", victim, weapon),
            I18n.T("As it bite deep, your [] unburdens [] of unneeded thought.", weapon, victim));
        to_chat(attacker, span_danger(Dm.str(pick(attack_list))));

        DmList victim_list = Dm.list(
            I18n.T("You are struck by [], but the [] tears away something more than parts of your body.", attacker, weapon),
            I18n.T("You see an arch of light as []'s [] twists towards you, and you see the world briefly in tetrachrome.", attacker, weapon),
            I18n.T("As [] carves into you with [], you lose something deep within. The agony is worse than any wound.", attacker, weapon));
        to_chat(victim, span_userdanger(Dm.str(pick(victim_list))));
        playsound(attacker, pick(possible_sounds), 40, TRUE);
        return SIGNAL_MESSAGE_MODIFIED;
    }

    /// Modifies any blades that we drop while wearing the amulet
    // tg: code/modules/antagonists/heretic/items/heretic_necks.dm:322
    [SignalHandler]
    public virtual void on_dropped_item(mob user = null, obj_item dropped_item = null)
    {
        if (dropped_item == null || !valid_weapon_type.IsInstanceOfType(dropped_item))
            return; // We only care about modifying blades
        restore_blade(dropped_item);
    }
}
