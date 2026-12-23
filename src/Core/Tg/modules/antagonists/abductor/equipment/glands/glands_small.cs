// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/equipment/glands/*.dm (access, blood, chem, egg,
// electric, plasma, slime, spider, transform, trauma, ventcrawl and viral; heal, mindshock and quantum have files of their own).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_abductor_equipment_glands_glands_small;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/abductor/equipment/glands/access.dm:1
public partial class obj_item_organ_heart_gland_access : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/access.dm:10
    public override async DmTask activate()
    {
        to_chat(owner, span_notice(I18n.T(Tx.you_feel_like_a_vip_for_some)));
        await owner.AddComponent(typeof(datum_component_simple_access), SSid_access.get_region_access_list(Dm.list(REGION_ALL_GLOBAL)), this);
    }
}

// tg: code/modules/antagonists/abductor/equipment/glands/blood.dm:1
public partial class obj_item_organ_heart_gland_blood : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/blood.dm:13
    public override async DmTask activate()
    {
        if (!ishuman(owner) || (owner as mob_living_carbon_human).dna.species == null)
            return;
        var owner_mob = owner as mob_living_carbon_human;
        to_chat(owner_mob, span_warning(I18n.T(Tx.you_feel_your_blood_heat_up_for)));
        Type new_blood_reagent = get_random_reagent_id() as Type;
        // Try to find a corresponding blood type for this reagent
        datum_blood_type new_blood_type = get_blood_type(new_blood_reagent) as datum_blood_type;
        if (new_blood_type == null) // this blood type doesn't exist yet in the global list, so make a new one
        {
            new_blood_type = Dm.@new<datum_blood_type_random_chemical>(new_blood_reagent);
            // tg keys it by the declared type's initial id (null); the new datum's own id (the reagent) is the key get_blood_type looks up.
            GLOB.blood_types[new_blood_type.id] = new_blood_type;
        }
        owner_mob.set_blood_type(new_blood_type);
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/antagonists/abductor/equipment/glands/chem.dm:1
public partial class obj_item_organ_heart_gland_chem : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/chem.dm:11
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        DmList possible_reagents = TgState.Current.obj_item_organ_heart_gland_chem__possible_reagents;
        if (possible_reagents == null || possible_reagents.len == 0)
        {
            possible_reagents = Dm.list();
            foreach (object reagent_path in Dm.each(subtypesof(typeof(datum_reagent_drug))))
                Dm.append(possible_reagents, reagent_path);
            foreach (object reagent_path in Dm.each(subtypesof(typeof(datum_reagent_medicine))))
                Dm.append(possible_reagents, reagent_path);
            foreach (object reagent_path in Dm.each(typesof(typeof(datum_reagent_toxin))))
                Dm.append(possible_reagents, reagent_path);
            TgState.Current.obj_item_organ_heart_gland_chem__possible_reagents = possible_reagents;
        }
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/chem.dm:19
    public override async DmTask activate()
    {
        object chem_to_add = pick(TgState.Current.obj_item_organ_heart_gland_chem__possible_reagents);
        await (owner.reagents as datum_reagents).add_reagent(chem_to_add, 2);
        await owner.adjust_tox_loss(-5, forced: TRUE);
        await base.activate();
    }
}

public sealed partial class TgState
{
    internal DmList obj_item_organ_heart_gland_chem__possible_reagents;
}

// tg: code/modules/antagonists/abductor/equipment/glands/egg.dm:1
public partial class obj_item_organ_heart_gland_egg : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/egg.dm:12
    public override async DmTask activate()
    {
        owner.visible_message(span_alertalien(I18n.T(Tx.text, owner, pick(Dm.list(I18n.T(Tx.lays_an_egg), I18n.T(Tx.squats_down_and_croons), I18n.T(Tx.begins_making_a_huge_racket), I18n.T(Tx.begins_clucking_raucously))))));
        object T = owner.drop_location();
        Dm.@new<obj_item_food_egg_gland>(T);
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/antagonists/abductor/equipment/glands/electric.dm:1
public partial class obj_item_organ_heart_gland_electric : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/electric.dm:11
    public override async DmTask<object> on_mob_insert(mob_living_carbon gland_owner = null, float? special = null, object movement_flags = null)
    {
        object dot = await base.on_mob_insert(gland_owner, special, movement_flags);
        ADD_TRAIT(gland_owner, TRAIT_SHOCKIMMUNE, ABDUCTOR_GLAND_TRAIT);
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/electric.dm:15
    public override async DmTask on_mob_remove(object organ_owner = null, float? special = null, object movement_flags = null)
    {
        await base.on_mob_remove(organ_owner, special, movement_flags);
        REMOVE_TRAIT(organ_owner as mob_living_carbon, TRAIT_SHOCKIMMUNE, ABDUCTOR_GLAND_TRAIT);
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/electric.dm:19
    public override async DmTask activate()
    {
        owner.visible_message(span_danger(I18n.T(Tx.s_skin_starts_emitting_electric_arcs, owner)),
            span_warning(I18n.T(Tx.you_feel_electric_energy_building_up_ins)));
        playsound(get_turf(owner), SFX_SPARKS, 100, TRUE, -1, SHORT_RANGE_SOUND_EXTRARANGE);
        _addtimer(Dm.@new<datum_callback>(this, nameof(zap)), rand(3 * SECONDS, 10 * SECONDS), file: "code/modules/antagonists/abductor/equipment/glands/electric.dm", line: 24);
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/electric.dm:26
    public virtual async DmTask zap()
    {
        await tesla_zap(source: owner, zap_range: 4, power: 8e3f, cutoff: 1e3f, zap_flags: Dm.bitor(Dm.bitor(ZAP_MOB_DAMAGE, ZAP_OBJ_DAMAGE), ZAP_MOB_STUN));
        playsound(get_turf(owner), "sound/effects/magic/lightningshock.ogg", 50, TRUE);
    }
}

// tg: code/modules/antagonists/abductor/equipment/glands/plasma.dm:1
public partial class obj_item_organ_heart_gland_plasma : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/plasma.dm:10
    public override async DmTask activate()
    {
        to_chat(owner, span_warning(I18n.T(Tx.you_feel_bloated)));
        _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.to_chat), owner, span_userdanger(I18n.T(Tx.a_massive_stomachache_overcomes_you))), 15 * SECONDS, file: "code/modules/antagonists/abductor/equipment/glands/plasma.dm", line: 12);
        _addtimer(Dm.@new<datum_callback>(this, nameof(vomit_plasma)), 20 * SECONDS, file: "code/modules/antagonists/abductor/equipment/glands/plasma.dm", line: 13);
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/plasma.dm:15
    public virtual async DmTask vomit_plasma()
    {
        if (owner == null)
            return;
        owner.visible_message(span_danger(I18n.T(Tx.vomits_a_cloud_of_plasma, owner)));
        if (get_turf(owner) is turf_open T)
            T.atmos_spawn_air(Dm.text("[]=50;[]", GAS_PLASMA, TURF_TEMPERATURE(T20C)));
        await owner.vomit(VOMIT_CATEGORY_DEFAULT);
    }
}

// tg: code/modules/antagonists/abductor/equipment/glands/slime.dm:1
public partial class obj_item_organ_heart_gland_slime : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/slime.dm:10
    public override async DmTask<object> on_mob_insert(mob_living_carbon gland_owner = null, float? special = null, object movement_flags = null)
    {
        object dot = await base.on_mob_insert(gland_owner, special, movement_flags);
        gland_owner.add_faction(FACTION_SLIME);
        gland_owner.grant_language(typeof(datum_language_slime), source: LANGUAGE_GLAND);
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/slime.dm:15
    public override async DmTask on_mob_remove(object organ_owner = null, float? special = null, object movement_flags = null)
    {
        await base.on_mob_remove(organ_owner, special, movement_flags);
        var gland_owner = organ_owner as mob_living_carbon;
        gland_owner.remove_faction(FACTION_SLIME);
        gland_owner.remove_language(typeof(datum_language_slime), source: LANGUAGE_GLAND);
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/slime.dm:20
    public override async DmTask activate()
    {
        to_chat(owner, span_warning(I18n.T(Tx.you_feel_nauseated)));
        await owner.vomit(VOMIT_CATEGORY_DEFAULT, lost_nutrition: 20);

        var new_baby_slime = Dm.@new<mob_living_basic_slime>(get_turf(owner), typeof(datum_slime_type_grey));
        await new_baby_slime.befriend(owner);
    }
}

// tg: code/modules/antagonists/abductor/equipment/glands/spider.dm:1
public partial class obj_item_organ_heart_gland_spiderman : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/spider.dm:9
    public override async DmTask activate()
    {
        to_chat(owner, span_warning(I18n.T(Tx.you_feel_something_crawling_in_your_skin)));
        owner.add_faction(FACTION_SPIDER);
        var spider = Dm.@new<mob_living_basic_spider_growing_spiderling>(owner.drop_location());
        spider.directive = Dm.text("Protect your nest inside [].", owner.real_name);
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/antagonists/abductor/equipment/glands/transform.dm:1
public partial class obj_item_organ_heart_gland_transform : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/transform.dm:11
    public override async DmTask activate()
    {
        to_chat(owner, span_notice(I18n.T(Tx.you_feel_unlike_yourself)));
        await randomize_human(owner as mob_living_carbon_human);
        Type species = pick(Dm.list(typeof(datum_species_human), typeof(datum_species_lizard), typeof(datum_species_moth), typeof(datum_species_fly))) as Type;
        (owner as mob_living_carbon_human).set_species(species);
    }
}

// tg: code/modules/antagonists/abductor/equipment/glands/trauma.dm:1
public partial class obj_item_organ_heart_gland_trauma : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/trauma.dm:10
    public override async DmTask activate()
    {
        to_chat(owner, span_warning(I18n.T(Tx.you_feel_a_spike_of_pain_in)));
        if (prob(33))
            await owner.gain_trauma_type(typeof(datum_brain_trauma_special), rand(TRAUMA_RESILIENCE_BASIC, TRAUMA_RESILIENCE_LOBOTOMY));
        else if (prob(20))
            await owner.gain_trauma_type(typeof(datum_brain_trauma_severe), rand(TRAUMA_RESILIENCE_BASIC, TRAUMA_RESILIENCE_LOBOTOMY));
        else
            await owner.gain_trauma_type(typeof(datum_brain_trauma_mild), rand(TRAUMA_RESILIENCE_BASIC, TRAUMA_RESILIENCE_LOBOTOMY));
    }
}

// tg: code/modules/antagonists/abductor/equipment/glands/ventcrawl.dm:1
public partial class obj_item_organ_heart_gland_ventcrawling : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/ventcrawl.dm:10
    public override async DmTask activate()
    {
        to_chat(owner, span_notice(I18n.T(Tx.you_feel_very_stretchy)));
        ADD_TRAIT(owner, TRAIT_VENTCRAWLER_ALWAYS, GetType());
        await DmTask.CompletedTask;
    }
}

// tg: code/modules/antagonists/abductor/equipment/glands/viral.dm:1
public partial class obj_item_organ_heart_gland_viral : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/viral.dm:10
    public override async DmTask activate()
    {
        to_chat(owner, span_warning(I18n.T(Tx.you_feel_sick)));
        var A = await random_virus(pick(2, 6), 6);
        A.carrier = TRUE;
        await owner.ForceContractDisease(A, FALSE, TRUE);
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/viral.dm:17
    public virtual async DmTask<datum_disease_advance> random_virus(object max_symptoms = null, object max_level = null)
    {
        if (Dm.gt(max_symptoms, VIRUS_SYMPTOM_LIMIT))
            max_symptoms = VIRUS_SYMPTOM_LIMIT;
        var A = Dm.@new<datum_disease_advance>();
        DmList possible_symptoms = Dm.list();
        foreach (object symptom in Dm.each(subtypesof(typeof(datum_symptom))))
        {
            Type S = (Type)symptom;
            if (Dm.gt(Dm.initial(S, (datum_symptom p) => p.level), max_level))
                continue;
            if (Dm.num(Dm.initial(S, (datum_symptom p) => p.level)) <= 0) //unobtainable symptoms
                continue;
            Dm.append(possible_symptoms, S);
        }
        for (float i = 1, i__end = Dm.num(max_symptoms); i <= i__end; i++)
        {
            Type chosen_symptom = pick_n_take(possible_symptoms) as Type;
            if (chosen_symptom != null)
            {
                datum_symptom S = (datum_symptom)Dm.@new(chosen_symptom);
                Dm.append(A.symptoms, S);
            }
        }
        await A.Refresh(); //just in case someone already made and named the same disease
        return A;
    }
}
