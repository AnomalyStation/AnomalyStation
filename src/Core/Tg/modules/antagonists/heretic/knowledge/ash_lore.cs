// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/ash_lore.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// The Path of Ash: its starting knowledge with the mark and the eye burn, the Nightwatcher's Lantern's candle check, the fiery blade
// and the Ashlord's Rite. The column, Ashen Passage, Volcano Blast, the Scorched Mantle and Nightwatcher's Rebirth are data only
// and live from the generated block.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_knowledge_ash_lore;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/knowledge/ash_lore.dm:49
public partial class datum_heretic_knowledge_limited_amount_starting_base_ash : datum_heretic_knowledge_limited_amount_starting
{
    // tg: code/modules/antagonists/heretic/knowledge/ash_lore.dm:65
    public override object on_mansus_grasp(mob_living source = null, mob_living target = null)
    {
        object dot = base.on_mansus_grasp(source, target);

        if (Dm.truthy(target.is_blind()))
            return dot;

        if (target.get_organ_slot(ORGAN_SLOT_EYES) == null)
            return dot;

        to_chat(target, span_danger(I18n.T(Tx.a_bright_green_light_burns_your_eyes)));
        Waiting.NoSleep(target.adjust_organ_loss(ORGAN_SLOT_EYES, 15));
        Waiting.NoSleep(target.set_eye_blur_if_lower(20 * SECONDS));
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/ash_lore.dm:78
    public override async DmTask<object> trigger_mark(mob_living source = null, mob_living target = null)
    {
        object dot = await base.trigger_mark(source, target);
        if (!Dm.truthy(dot))
            return dot;

        // Also refunds 75% of charge!
        var grasp = Dm.locate<datum_action_cooldown_spell_touch_mansus_grasp>(source.actions);
        if (grasp != null)
        {
            grasp.next_use_time -= round(Dm.num(grasp.cooldown_time) * 0.75f);
            await grasp.build_all_button_icons();
        }
        return dot;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/ash_lore.dm:136
public partial class datum_heretic_knowledge_nightwatchers_lantern : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/ash_lore.dm:147
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
        foreach (obj_item_flashlight_flare_candle candle in Dm.each<obj_item_flashlight_flare_candle>(atoms))
        {
            if (!Dm.truthy(candle.light_on))
                Dm.remove(atoms, candle);
        }
        return dot;
    }

    // tg: code/modules/antagonists/heretic/knowledge/ash_lore.dm:153
    public override async DmTask prepare_atom_for_ritual_test(atom what = null)
    {
        await base.prepare_atom_for_ritual_test(what);
        if (what is obj_item_flashlight_flare_candle)
            await what.set_light_on(TRUE);
    }
}

// tg: code/modules/antagonists/heretic/knowledge/ash_lore.dm:164
public partial class datum_heretic_knowledge_blade_upgrade_ash : datum_heretic_knowledge_blade_upgrade
{
    // tg: code/modules/antagonists/heretic/knowledge/ash_lore.dm:167
    public override async DmTask do_melee_effects(mob_living source = null, mob_living target = null, obj_item_melee_sickly_blade blade = null)
    {
        if (source == target || !isliving(target))
            return;

        await target.adjust_fire_stacks(1);
        target.ignite_mob();
    }
}

// tg: code/modules/antagonists/heretic/knowledge/ash_lore.dm:200
public partial class datum_heretic_knowledge_ultimate_ash_final : datum_heretic_knowledge_ultimate
{
    /// All traits we apply on ascension (tg: a static list; it is never changed, so it is built on use).
    // tg: code/modules/antagonists/heretic/knowledge/ash_lore.dm:208
    private static DmList traits_to_apply() => Dm.list(
        TRAIT_BOMBIMMUNE,
        TRAIT_NOBREATH,
        TRAIT_NOFIRE,
        TRAIT_RESISTCOLD,
        TRAIT_RESISTHEAT,
        TRAIT_RESISTHIGHPRESSURE,
        TRAIT_RESISTLOWPRESSURE);

    // tg: code/modules/antagonists/heretic/knowledge/ash_lore.dm:215
    public override object is_valid_sacrifice(mob_living_carbon_human sacrifice = null)
    {
        object dot = base.is_valid_sacrifice(sacrifice);
        if (!Dm.truthy(dot))
            return dot;

        if (Dm.truthy(sacrifice.on_fire))
            return TRUE;
        if (HAS_TRAIT_FROM(sacrifice, TRAIT_HUSK, BURN))
            return TRUE;
        return FALSE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/ash_lore.dm:226
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        object dot = await base.on_finished_recipe(user, selected_atoms, loc);
        var circle_spell = Dm.@new<datum_action_cooldown_spell_fire_sworn>(user.mind);
        await circle_spell.Grant(user);

        var screen_wide_fire_spell = Dm.@new<datum_action_cooldown_spell_fire_cascade_big>(user.mind);
        await screen_wide_fire_spell.Grant(user);

        var existing_beam_spell = Dm.locate<datum_action_cooldown_spell_charged_beam_fire_blast>(user.actions);
        if (existing_beam_spell != null)
        {
            existing_beam_spell.max_beam_bounces *= 2; // Double beams
            existing_beam_spell.beam_duration *= 0.66f; // Faster beams
            existing_beam_spell.cooldown_time *= 0.66f; // Lower cooldown
        }

        var fiery_rebirth = Dm.locate<datum_action_cooldown_spell_aoe_fiery_rebirth>(user.actions);
        if (fiery_rebirth != null)
            fiery_rebirth.cooldown_time *= 0.16f;

        user.add_traits(traits_to_apply(), type);
        return dot;
    }
}
