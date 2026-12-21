// Translated from tgstation (snapshot 1d99bd7f): code/modules/deathmatch/deathmatch_loadouts.dm (the base loadout's pre_equip)
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The deathmatch loadouts are also the escape shuttle's nuclear operative's outfit (shuttle_events/humans.dm).
// tg: code/modules/deathmatch/deathmatch_loadouts.dm:1
public partial class datum_outfit_deathmatch_loadout
{
    // tg: code/modules/deathmatch/deathmatch_loadouts.dm:15
    public override async DmTask pre_equip(mob_living_carbon_human user = null, float? visuals_only = null)
    {
        visuals_only ??= FALSE;
        await base.pre_equip(user, visuals_only);
        if (isdummy(user))
            return;

        if (species_override != null)
            user.set_species(species_override);
        await ((datum_species)user.dna.species).give_important_for_life(user); //i think its worth it to let plasmemes play DM at the cost of outfits

        foreach (Type act in Dm.each<Type>(spells_to_add))
        {
            var new_ability = (datum_action)Dm.@new(act, user);
            if (new_ability is datum_action_cooldown_spell new_spell)
                new_spell.spell_requirements = NONE;
            await new_ability.Grant(user);
        }

        foreach (object mutation in Dm.each(mutations_to_add))
            await user.dna.add_mutation(mutation, MUTATION_SOURCE_GHOST_ROLE);
    }
}

// The loadouts that change their outfit when it is worn: tg: code/modules/deathmatch/deathmatch_loadouts.dm:917
public partial class datum_outfit_deathmatch_loadout_lattice_battles
{
    // tg: code/modules/deathmatch/deathmatch_loadouts.dm:917
    public override async DmTask pre_equip(mob_living_carbon_human user = null, float? visuals_only = null)
    {
        await base.pre_equip(user, visuals_only);
        ADD_TRAIT(user, TRAIT_PACIFISM, REF(this));
    }
}

public partial class datum_outfit_deathmatch_loadout_cultish
{
    // tg: code/modules/deathmatch/deathmatch_loadouts.dm:923
    public override async DmTask pre_equip(mob_living_carbon_human user = null, float? visuals_only = null)
    {
        await base.pre_equip(user, visuals_only);
        ADD_TRAIT(user, TRAIT_ACT_AS_CULTIST, REF(this));
        await user.apply_status_effect(typeof(datum_status_effect_cult_halo), 0);
        await user.AddElement(typeof(datum_element_cult_eyes), Dm.named("initial_delay", 0));
    }
}

public partial class datum_outfit_deathmatch_loadout_cultish_artificer
{
    // tg: code/modules/deathmatch/deathmatch_loadouts.dm:993
    public override async DmTask post_equip(mob_living_carbon_human user = null, float? visuals_only = null)
    {
        await base.post_equip(user, visuals_only);
        // tg looks the spell up in user.get_all_contents(); the actions live in the user's actions list
        var magick = Dm.locate<datum_action_innate_cult_blood_spell_manipulation>(user.actions);
        if (magick != null)
            magick.charges = 300;
    }
}

public partial class datum_outfit_deathmatch_loadout_heresy
{
    // tg: code/modules/deathmatch/deathmatch_loadouts.dm:1002
    public override async DmTask pre_equip(mob_living_carbon_human user = null, float? visuals_only = null)
    {
        await base.pre_equip(user, visuals_only);
        ADD_TRAIT(user, TRAIT_ACT_AS_HERETIC, REF(this));
        await user.AddElement(typeof(datum_element_rust_healing));

        // Creates the knowledge as an isolated datum inside the target, allowing passive knowledges to work still.
        foreach (Type knowhow_type in Dm.each<Type>(knowledge_to_grant))
        {
            var knowhow = (datum_heretic_knowledge)Dm.@new(knowhow_type, user);
            await knowhow.on_gain(user, null);
        }
    }
}

public partial class datum_outfit_deathmatch_loadout_syndicate_spaceman
{
    // tg: code/modules/deathmatch/deathmatch_loadouts.dm:1163
    public override async DmTask pre_equip(mob_living_carbon_human user = null, float? visuals_only = null)
    {
        // tg does not call the parent here
        if (Dm.eq(user.jumpsuit_style, PREF_SKIRT))
            uniform = typeof(obj_item_clothing_under_syndicate_skirt);
        // pick a random syndicate spess suit
        suit = pick(GLOB.syndicate_space_suits_to_helmets) as Type;
        head = GLOB.syndicate_space_suits_to_helmets[suit] as Type;
        await DmTask.CompletedTask;
    }

    // tg: code/modules/deathmatch/deathmatch_loadouts.dm:1170
    public override async DmTask post_equip(mob_living_carbon_human syndicate_spaceman = null, float? visuals_only = null)
    {
        await base.post_equip(syndicate_spaceman, visuals_only);
        var id_card = syndicate_spaceman.get_item_by_slot(ITEM_SLOT_ID) as obj_item_card_id;
        var belt = syndicate_spaceman.get_item_by_slot(ITEM_SLOT_BELT) as obj_item_storage_belt;
        if (belt != null)
            Dm.@new<obj_item_gun_ballistic_automatic_pistol_m1911>(belt);
        if (id_card != null)
        {
            await SSid_access.apply_trim_to_card(id_card, typeof(datum_id_trim_syndicom_crew));
            id_card.registered_name = syndicate_spaceman.real_name;
            id_card.update_label();
            id_card.update_appearance();
        }
    }
}

public partial class datum_outfit_deathmatch_loadout_cargo_spaceman
{
    // tg: code/modules/deathmatch/deathmatch_loadouts.dm:1201
    public override async DmTask pre_equip(mob_living_carbon_human cargo_spaceman = null, float? visuals_only = null)
    {
        if (Dm.eq(cargo_spaceman.jumpsuit_style, PREF_SKIRT))
            uniform = typeof(obj_item_clothing_under_rank_cargo_tech_skirt);
        await DmTask.CompletedTask;
    }

    // tg: code/modules/deathmatch/deathmatch_loadouts.dm:1205
    public override async DmTask post_equip(mob_living_carbon_human cargo_spaceman = null, float? visuals_only = null)
    {
        await base.post_equip(cargo_spaceman, visuals_only);
        var id_card = cargo_spaceman.get_item_by_slot(ITEM_SLOT_ID) as obj_item_card_id;
        if (id_card != null)
        {
            await SSid_access.apply_trim_to_card(id_card, typeof(datum_id_trim_job_cargo_technician));
            id_card.registered_name = cargo_spaceman.real_name;
            id_card.update_label();
            id_card.update_appearance();
        }
    }
}

public partial class datum_outfit_deathmatch_loadout_spacetider
{
    // tg: code/modules/deathmatch/deathmatch_loadouts.dm:1235
    public override async DmTask pre_equip(mob_living_carbon_human spacetider = null, float? visuals_only = null)
    {
        if (Dm.eq(spacetider.jumpsuit_style, PREF_SKIRT))
            uniform = typeof(obj_item_clothing_under_color_jumpskirt_grey);
        await DmTask.CompletedTask;
    }

    // tg: code/modules/deathmatch/deathmatch_loadouts.dm:1239
    public override async DmTask post_equip(mob_living_carbon_human spacetider = null, float? visuals_only = null)
    {
        await base.post_equip(spacetider, visuals_only);
        await ((datum_reagents)spacetider.reagents).add_reagent(typeof(datum_reagent_consumable_coffee), 30); //pre prime the coffee
        var id_card = spacetider.get_item_by_slot(ITEM_SLOT_ID) as obj_item_card_id;
        if (id_card == null)
            return;
        await SSid_access.apply_trim_to_card(id_card, typeof(datum_id_trim_job_assistant));
        id_card.registered_name = spacetider.real_name;
        id_card.update_label();
        id_card.update_appearance();
    }
}
