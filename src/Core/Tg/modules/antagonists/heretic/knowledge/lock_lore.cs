// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/lock_lore.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The Path of Knock: the starting knowledge whose grasp opens doors, terminals and exosuits, the Eldritch Card, the Opening Blade, the
// Caretaker's refuge and the ascension that tears a rift to the Labyrinth. The column, Concierge's Rite, the Shifting Guise and
// Burglar's Finesse are data only and live from the generated block (their items and spells are in their own files).
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_knowledge_lock_lore;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:50
public partial class datum_heretic_knowledge_limited_amount_starting_base_lock : datum_heretic_knowledge_limited_amount_starting
{
    // tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:70
    public override async DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_gain(user, our_heretic);
        RegisterSignal(user, COMSIG_HERETIC_MANSUS_GRASP_ATTACK_SECONDARY, nameof(on_secondary_mansus_grasp));
        var grasp_spell = Dm.locate<datum_action_cooldown_spell_touch_mansus_grasp>(user.actions);
        if (grasp_spell != null)
        {
            grasp_spell.invocation_type = INVOCATION_NONE;
            grasp_spell.sound = null;
        }
    }

    // tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:77
    public override async DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_lose(user, our_heretic);
        UnregisterSignal(user, COMSIG_HERETIC_MANSUS_GRASP_ATTACK_SECONDARY);
    }

    // tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:82
    public override object on_mansus_grasp(mob_living source = null, mob_living target = null)
    {
        object dot = base.on_mansus_grasp(source, target);

        // tg reads can_adjust of a victim with no jumpsuit and runtimes; the grasp just does nothing more then.
        if (target.get_item_by_slot(ITEM_SLOT_ICLOTHING) is not obj_item_clothing_under suit)
            return dot;
        if (!Dm.truthy(suit.can_adjust))
            return dot;
        if (Dm.eq(suit.adjusted, NORMAL_STYLE))
        {
            suit.toggle_jumpsuit_adjust();
            suit.update_appearance();
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:93
    [SignalHandler]
    public virtual object on_secondary_mansus_grasp(mob_living source = null, atom target = null)
    {
        if (ismecha(target))
        {
            var mecha = (obj_vehicle_sealed_mecha)target;
            mecha.dna_lock = null;
            Dm.mask(ref mecha.mecha_flags, Dm.bitnot(ID_LOCK_ON));
            foreach (mob_living occupant in Dm.each_cast<mob_living>(mecha.occupants))
            {
                if (isAI(occupant))
                    continue;
                Waiting.NoSleep(mecha.mob_exit(occupant, randomstep: TRUE));
                Waiting.NoSleep(occupant.Paralyze(5 * SECONDS));
            }
        }
        else if (target is obj_machinery_door_airlock door)
        {
            door.unbolt();
        }
        else if (target is obj_machinery_computer computer)
        {
            computer.authenticated = TRUE;
            computer.balloon_alert(source, I18n.T(Tx.unlocked));
        }
        else if (target is obj_machinery_turretid turretcontrol)
        {
            turretcontrol.locked = FALSE;
            turretcontrol.balloon_alert(source, I18n.T(Tx.unlocked));
        }

        var target_turf = get_turf(target);
        target_turf.SEND_SIGNAL(COMSIG_ATOM_MAGICALLY_UNLOCKED, Dm.list(target_turf, this, source));
        Dm.output_to(source, Dm.resource("sound/effects/magic/hereticknock.ogg")); // SEND_SOUND (DIRECT_OUTPUT, rules 12)

        if (HAS_TRAIT(source, TRAIT_LOCK_GRASP_UPGRADED))
        {
            var grasp = Dm.locate<datum_action_cooldown_spell_touch_mansus_grasp>(source.actions);
            if (grasp != null)
            {
                grasp.next_use_time -= round(Dm.num(grasp.cooldown_time) * 0.75f);
                Waiting.NoSleep(grasp.build_all_button_icons());
            }
            return null;
        }

        return COMPONENT_USE_HAND;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:132
public partial class datum_heretic_knowledge_key_ring : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:148
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        var id = Dm.locate<obj_item_card_id_advanced>(selected_atoms);
        if (id == null)
            return FALSE;
        var result_item = Dm.@new<obj_item_card_id_advanced_heretic>(loc);
        if (result_item == null)
            return FALSE;
        Dm.remove(selected_atoms, id);
        result_item.eat_card(id);
        result_item.shapeshift(id);
        await DmTask.CompletedTask;
        return TRUE;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:206
public partial class datum_heretic_knowledge_blade_upgrade_flesh_lock : datum_heretic_knowledge_blade_upgrade_flesh
{
    // tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:214
    public override async DmTask do_melee_effects(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        if (prob(chance))
            await base.do_melee_effects(source, target, blade);
    }
}

// tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:219
public partial class datum_heretic_knowledge_spell_caretaker_refuge : datum_heretic_knowledge_spell
{
    // tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:231
    public override object has_charges(mob_living user = null)
        => user.has_status_effect(typeof(datum_status_effect_caretaker_refuge)) != null ? TRUE : base.has_charges(user);

    // tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:234
    public override object should_deduct_charge(mob_living user = null)
        => user.has_status_effect(typeof(datum_status_effect_caretaker_refuge)) == null ? TRUE : FALSE;
}

// tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:237
public partial class datum_heretic_knowledge_ultimate_lock_final : datum_heretic_knowledge_ultimate
{
    // tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:253
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
        if (!Dm.truthy(dot))
            return FALSE;

        foreach (mob_living_carbon_human body in Dm.each<mob_living_carbon_human>(atoms))
        {
            if (body.stat != DEAD)
                continue;
            if (Dm.num(LAZYLEN(body.get_organs_for_zone(BODY_ZONE_CHEST))) > 0)
            {
                to_chat(user, span_hierophant_warning(I18n.T(Tx.has_organs_in_their_chest, body)));
                continue;
            }

            Dm.append(selected_atoms, body);
        }

        if (Dm.num(LAZYLEN(selected_atoms)) == 0)
        {
            loc.balloon_alert(user, I18n.T(Tx.ritual_failed_not_enough_valid_bodies));
            return FALSE;
        }
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/lock_lore.dm:273
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.on_finished_recipe(user, selected_atoms, loc);
        // buffs
        var transform_spell = Dm.@new<datum_action_cooldown_spell_shapeshift_eldritch_ascension>(user.mind);
        await transform_spell.Grant(user);

        var heretic_datum = GET_HERETIC(user) as datum_antagonist_heretic;
        var blade_upgrade = heretic_datum.get_knowledge(typeof(datum_heretic_knowledge_blade_upgrade_flesh_lock)) as datum_heretic_knowledge_blade_upgrade_flesh_lock;
        blade_upgrade.chance += 30;
        Dm.@new<obj_structure_lock_tear>(loc, user.mind);
        return dot;
    }
}
