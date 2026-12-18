// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// Tier 4 knowledge: combat. Space Phase with its recharge on a crushed bluespace crystal, the Crimson Cleaver's blood check, and the
// Lionhunter's ammunition. The Unfathomable Curio, the Rust Sower and the rifle itself are data only and live from the generated
// block (the curio belt and the rust sower grenade come with their paths).
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:5
public partial class datum_heretic_knowledge_spell_space_phase : datum_heretic_knowledge_spell
{
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:22
    public override object has_charges(mob_living user = null) => HAS_TRAIT(user, TRAIT_MAGICALLY_PHASED) || Dm.truthy(base.has_charges(user)) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:25
    public override object should_deduct_charge(mob_living user = null) => !HAS_TRAIT(user, TRAIT_MAGICALLY_PHASED) ? TRUE : FALSE;

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:28
    public override async DmTask on_gain(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_gain(user, our_heretic);
        RegisterSignal(user, COMSIG_MOB_CRUSHED_BLUESPACE_CRYSTAL, nameof(on_crystal_crushed));
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:32
    public override async DmTask on_lose(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        await base.on_lose(user, our_heretic);
        UnregisterSignal(user, COMSIG_MOB_CRUSHED_BLUESPACE_CRYSTAL);
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:36
    [SignalHandler]
    public virtual void on_crystal_crushed(mob_living source = null, obj_item crystal = null)
    {
        obj_effect_heretic_rune rune = Dm.locate<obj_effect_heretic_rune>(view(1, source));
        if (rune == null)
            return;

        rune.ritual_animation();
        Waiting.NoSleep(add_charges(1));
    }
}

// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:89
public partial class datum_heretic_knowledge_crimson_cleave : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:107
    public override async DmTask prepare_atom_for_ritual_test(atom what = null)
    {
        await base.prepare_atom_for_ritual_test(what);
        await what.add_blood_DNA(Dm.list(Dm.kv("Test DNA", get_blood_type(typeof(datum_blood_type_human_o_minus)))));
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:111
    public override object get_extra_requirements() => I18n.T("some blood - either a pool or droplets, bloodied rags or bandages, a beaker or vial, or even the cleaver itself stained in blood");

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:114
    public override DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        foreach (obj_item_knife_butcher cleaver in Dm.each<obj_item_knife_butcher>(atoms))
        {
            Dm.append(selected_atoms, cleaver);
            if (GET_ATOM_BLOOD_DNA_LENGTH(cleaver) > 0)
                return DmTask<object>.FromResult(TRUE); // two for one deal
            break;
        }

        foreach (obj_effect_decal_cleanable_blood blood in Dm.each<obj_effect_decal_cleanable_blood>(atoms))
        {
            Dm.append(selected_atoms, blood); // blood is blood
            return DmTask<object>.FromResult(TRUE);
        }

        foreach (obj_item_rag rag in Dm.each<obj_item_rag>(atoms))
        {
            if (GET_ATOM_BLOOD_DNA_LENGTH(rag) > 0)
            {
                Dm.append(selected_atoms, rag);
                return DmTask<object>.FromResult(TRUE);
            }
        }

        foreach (obj_item_stack_medical_wrap_gauze medwrap in Dm.each<obj_item_stack_medical_wrap_gauze>(atoms))
        {
            if (GET_ATOM_BLOOD_DNA_LENGTH(medwrap) > 0)
            {
                Dm.append(selected_atoms, medwrap);
                return DmTask<object>.FromResult(TRUE);
            }
        }

        foreach (obj_item_reagent_containers container in Dm.each<obj_item_reagent_containers>(atoms))
        {
            foreach (datum_reagent reagent_content in Dm.each<datum_reagent>((container.reagents as datum_reagents)?.reagent_list))
            {
                if (Dm.truthy(LAZYACCESS(reagent_content.data as DmList, BLOOD_DATA_DNA)))
                {
                    Dm.append(selected_atoms, container);
                    return DmTask<object>.FromResult(TRUE);
                }
            }
        }

        loc.balloon_alert(user, I18n.T("ritual failed, no blood!"));
        to_chat(user, span_mansus(I18n.T("You are missing blood in order to complete the ritual \"[]\".", name)));
        return DmTask<object>.FromResult(FALSE);
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:145
    public override async DmTask cleanup_atoms(DmList selected_atoms = null)
    {
        foreach (obj_item_reagent_containers container in Dm.each<obj_item_reagent_containers>(selected_atoms))
        {
            foreach (datum_reagent reagent_content in Dm.each<datum_reagent>((container.reagents as datum_reagents)?.reagent_list))
            {
                if (Dm.truthy(LAZYACCESS(reagent_content.data as DmList, BLOOD_DATA_DNA)))
                    await ((datum_reagents)container.reagents).del_reagent(reagent_content.type);
            }
            Dm.remove(selected_atoms, container);
        }

        foreach (obj_item_stack_medical_wrap_gauze medwrap in Dm.each<obj_item_stack_medical_wrap_gauze>(selected_atoms))
        {
            await medwrap.use(1);
            Dm.remove(selected_atoms, medwrap);
        }

        await base.cleanup_atoms(selected_atoms);
    }
}

// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:177
public partial class datum_heretic_knowledge_rifle_ammo : datum_heretic_knowledge
{
    /// A list of calibers that the ritual will deny. Only ballistic calibers are allowed.
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:192 (var/static/list: constant, so a fresh list each read)
    public static DmList caliber_blacklist => Dm.list(
        CALIBER_LASER,
        CALIBER_ENERGY,
        CALIBER_FOAM,
        CALIBER_ARROW,
        CALIBER_HARPOON,
        CALIBER_HOOK);

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:201
    public override async DmTask<object> pre_research(mob user = null, datum_antagonist_heretic our_heretic = null)
    {
        if (!Dm.truthy(our_heretic.get_knowledge(typeof(datum_heretic_knowledge_rifle))))
        {
            await tgui_alert(user, I18n.T("You must research the Lionhunter's Rifle knowledge before you can research its ammunition."));
            return FALSE;
        }

        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_four.dm:208
    public override DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        DmList blacklist = caliber_blacklist;
        foreach (obj_item_ammo_casing casing in Dm.each<obj_item_ammo_casing>(atoms))
        {
            if (!Dm.@in(casing.caliber, blacklist))
                continue;

            // Remove any casings in the caliber_blacklist list from atoms
            Dm.remove(atoms, casing);
        }
        // We removed any invalid casings from the atoms list,
        // return to allow the ritual to fill out selected atoms with the new list
        return DmTask<object>.FromResult(TRUE);
    }
}
