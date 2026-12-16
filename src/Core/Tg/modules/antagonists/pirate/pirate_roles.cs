// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/pirate/pirate_roles.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the pirates' sleepers on their ships. A ghost woken in one becomes a space pirate named by its rank and the
// gang's name pool, and the sleeper leaves an old pod behind. The skeletons rise from bones, the silverscales are named after their
// house, the Interdyne pharmacists and the IRS agents by first name; the medieval footsoldiers cannot use guns, cannot be broken and
// can dodge, and their warlord is a superhuman giant; the Siren Shimai wake hungover in a cloning pod with a carp heart, fish lungs,
// an abyssal tail, angler horns, frills and a matching look. The var blocks are generated.

// tg: code/modules/antagonists/pirate/pirate_roles.dm:3
public partial class obj_effect_mob_spawn_ghost_role_human_pirate : obj_effect_mob_spawn_ghost_role_human
{
    // tg: code/modules/antagonists/pirate/pirate_roles.dm:31
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        Waiting.NoSleep(spawned_mob.fully_replace_character_name(spawned_mob.real_name, generate_pirate_name(spawned_mob.gender)));
        Waiting.NoSleep(spawned_mob.mind.add_antag_datum(typeof(datum_antagonist_pirate)));
    }

    // tg: code/modules/antagonists/pirate/pirate_roles.dm:36
    public virtual string generate_pirate_name(object spawn_gender = null)
    {
        object beggings = strings(PIRATE_NAMES_FILE, name_beginnings);
        object endings = strings(PIRATE_NAMES_FILE, name_endings);
        return Dm.text("[][][]", Dm.truthy(rank) ? rank + " " : "", pick(beggings), pick(endings));
    }

    // tg: code/modules/antagonists/pirate/pirate_roles.dm:41
    public override object create(mob mob_possessor = null, object newname = null, object apply_prefs = null)
    {
        if (fluff_spawn != null)
            Dm.@new(fluff_spawn, drop_location());
        return base.create(mob_possessor, newname, apply_prefs);
    }
}

// tg: code/modules/antagonists/pirate/pirate_roles.dm:71
public partial class obj_effect_mob_spawn_ghost_role_human_pirate_silverscale : obj_effect_mob_spawn_ghost_role_human_pirate
{
    // tg: code/modules/antagonists/pirate/pirate_roles.dm:82
    public override string generate_pirate_name(object spawn_gender = null)
    {
        object first_name;
        switch (Dm.str(spawn_gender))
        {
            case MALE:
                first_name = pick(GLOB.lizard_names_male);
                break;
            case FEMALE:
                first_name = pick(GLOB.lizard_names_female);
                break;
            default:
                first_name = pick(Dm.add(GLOB.lizard_names_male, GLOB.lizard_names_female));
                break;
        }

        return Dm.text("[] []-Silverscale", rank, first_name);
    }
}

// tg: code/modules/antagonists/pirate/pirate_roles.dm:104
public partial class obj_effect_mob_spawn_ghost_role_human_pirate_interdyne : obj_effect_mob_spawn_ghost_role_human_pirate
{
    // tg: code/modules/antagonists/pirate/pirate_roles.dm:117
    public override string generate_pirate_name(object spawn_gender = null)
    {
        return Dm.text("[] []", rank, pick_first_name(spawn_gender));
    }

    /// The first name of tg's Interdyne and IRS naming (pirate_roles.dm:119, :170): by gender, from either list otherwise.
    internal static object pick_first_name(object spawn_gender)
    {
        switch (Dm.str(spawn_gender))
        {
            case MALE:
                return pick(GLOB.first_names_male);
            case FEMALE:
                return pick(GLOB.first_names_female);
            default:
                return pick(GLOB.first_names);
        }
    }
}

// tg: code/modules/antagonists/pirate/pirate_roles.dm:155
public partial class obj_effect_mob_spawn_ghost_role_human_pirate_irs : obj_effect_mob_spawn_ghost_role_human_pirate
{
    // tg: code/modules/antagonists/pirate/pirate_roles.dm:168
    public override string generate_pirate_name(object spawn_gender = null)
    {
        return Dm.text("[] []", rank, obj_effect_mob_spawn_ghost_role_human_pirate_interdyne.pick_first_name(spawn_gender));
    }
}

// tg: code/modules/antagonists/pirate/pirate_roles.dm:208
public partial class obj_effect_mob_spawn_ghost_role_human_pirate_medieval : obj_effect_mob_spawn_ghost_role_human_pirate
{
    // tg: code/modules/antagonists/pirate/pirate_roles.dm:221
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        if (rank == "Footsoldier")
        {
            spawned_mob.add_traits(Dm.list(TRAIT_NOGUNS, TRAIT_TOSS_GUN_HARD), INNATE_TRAIT);
            Waiting.NoSleep(spawned_mob.AddComponent(typeof(datum_component_unbreakable)));
            var dodge = Dm.@new<datum_action_cooldown_mob_cooldown_dash>(spawned_mob);
            Waiting.NoSleep(dodge.Grant(spawned_mob));
        }
    }
}

// tg: code/modules/antagonists/pirate/pirate_roles.dm:229
public partial class obj_effect_mob_spawn_ghost_role_human_pirate_medieval_warlord : obj_effect_mob_spawn_ghost_role_human_pirate_medieval
{
    // tg: code/modules/antagonists/pirate/pirate_roles.dm:234
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        var carbon = (mob_living_carbon)spawned_mob;
        Waiting.NoSleep(carbon.dna.add_mutation(typeof(datum_mutation_hulk_superhuman), MUTATION_SOURCE_GHOST_ROLE));
        Waiting.NoSleep(carbon.dna.add_mutation(typeof(datum_mutation_gigantism), MUTATION_SOURCE_GHOST_ROLE));
    }
}

// tg: code/modules/antagonists/pirate/pirate_roles.dm:239
public partial class obj_effect_mob_spawn_ghost_role_human_pirate_siren : obj_effect_mob_spawn_ghost_role_human_pirate
{
    // tg: code/modules/antagonists/pirate/pirate_roles.dm:271  #define COLOR_AMP_BRIGHT 1.5 (and :272-273; #undef at :347-349)
    private const float COLOR_AMP_BRIGHT = 1.5f;
    private const float COLOR_AMP_BRIGHTER = 3.5f;
    private const float COLOR_AMP_DARKER = 0.33f;

    // tg: code/modules/antagonists/pirate/pirate_roles.dm:259
    public override string generate_pirate_name(object spawn_gender = null)
    {
        return Dm.text("[] []", rank, pick(GLOB.first_names_female));
    }

    // tg: code/modules/antagonists/pirate/pirate_roles.dm:262
    public override void check_uses()
    {
        base.check_uses();
        if (!Dm.truthy(uses))
            icon_state = "pod_0";
    }

    // tg: code/modules/antagonists/pirate/pirate_roles.dm:275
    public override void equip(mob_living spawned_mob = null)
    {
        base.equip(spawned_mob);
        if (Dm.eq(rank, Dm.initial(typeof(obj_effect_mob_spawn_ghost_role_human_pirate_siren), (obj_effect_mob_spawn_ghost_role_human_pirate p) => p.rank)))
        {
            Waiting.NoSleep(spawned_mob.add_mood_event("hungover", typeof(datum_mood_event_normal_hangover)));
            Waiting.NoSleep(spawned_mob.adjust_drunk_effect(15));
        }
    }

    // tg: code/modules/antagonists/pirate/pirate_roles.dm:281
    public override void special(mob_living spawned_mob = null, mob mob_possessor = null, object apply_prefs = null)
    {
        base.special(spawned_mob, mob_possessor, apply_prefs);
        datum_language_holder language_holder = spawned_mob.get_language_holder();
        language_holder.selected_language = typeof(datum_language_common); //sing for them
        Waiting.NoSleep(spawned_mob.add_personalities(Dm.list(
            //some sugar
            typeof(datum_personality_creative),
            typeof(datum_personality_brave),
            typeof(datum_personality_extrovert),
            //some salt
            typeof(datum_personality_apathetic),
            typeof(datum_personality_pessimistic))));
        spawned_mob.add_traits(Dm.list(TRAIT_TRUE_NIGHT_VISION, TRAIT_LUMINESCENT_EYES), SPECIES_TRAIT);
        var siren = (mob_living_carbon_human)spawned_mob;
        Waiting.NoSleep(load_features(siren));
        Waiting.NoSleep(load_identity(siren));
    }

    /// One channel (1 red, 2 green, 3 blue) of the fish tail's colour, scaled by <paramref name="amp"/> and capped at 255.
    private static float tail_channel(mob_living_carbon_human siren, int channel, float amp)
    {
        string hex = copytext(Dm.str(siren.dna.features[FEATURE_TAIL_FISH_COLOR]), 2);
        int start = 1 + (channel - 1) * 2;
        return Math.Min(255, Dm.num(hex2num(copytext(hex, start, start + 2))) * amp);
    }

    private static object tail_color(mob_living_carbon_human siren, float amp)
    {
        return sanitize_hexcolor(rgb(tail_channel(siren, 1, amp), tail_channel(siren, 2, amp), tail_channel(siren, 3, amp)));
    }

    // tg: code/modules/antagonists/pirate/pirate_roles.dm:298
    public virtual async DmTask load_features(mob_living_carbon_human siren = null)
    {
        var species = (datum_species)siren.dna.species;
        species.mutantheart = typeof(obj_item_organ_heart_carp);
        species.mutantlungs = typeof(obj_item_organ_lungs_fish_amphibious);
        species.mutant_organs = Dm.list(
            Dm.kv(typeof(obj_item_organ_tail_fish_cerulean_abyss), Dm.initial(typeof(datum_sprite_accessory_tails_fish_cerulean), (datum_sprite_accessory a) => a.name)),
            Dm.kv(typeof(obj_item_organ_horns), Dm.initial(typeof(datum_sprite_accessory_horns_angler), (datum_sprite_accessory a) => a.name)),
            Dm.kv(typeof(obj_item_organ_frills), Dm.initial(typeof(datum_sprite_accessory_frills_aquatic), (datum_sprite_accessory a) => a.name)));
        siren.dna.features[FEATURE_TAIL_FISH_COLOR] = tail_color(siren, COLOR_AMP_DARKER);
        siren.dna.features[FEATURE_HORNS] = species.mutant_organs[typeof(obj_item_organ_horns)];
        siren.dna.features[FEATURE_FRILLS] = species.mutant_organs[typeof(obj_item_organ_frills)];
        foreach (Type special_organ in new[]
        {
            typeof(obj_item_organ_heart_carp),
            typeof(obj_item_organ_lungs_fish_amphibious),
            typeof(obj_item_organ_tail_fish_cerulean_abyss),
            typeof(obj_item_organ_horns),
            typeof(obj_item_organ_frills),
        })
        {
            var organ = Dm.@new(special_organ) as obj_item_organ;
            await organ.Insert(siren, TRUE, DELETE_IF_REPLACED);
        }
    }

    // tg: code/modules/antagonists/pirate/pirate_roles.dm:322
    public virtual async DmTask load_identity(mob_living_carbon_human siren = null)
    {
        siren.set_facial_hairstyle(Dm.initial(typeof(datum_sprite_accessory_facial_hair_shaved), (datum_sprite_accessory a) => a.name));
        siren.set_hairstyle(pick(Dm.list(
            Dm.initial(typeof(datum_sprite_accessory_hair_sadako), (datum_sprite_accessory a) => a.name),
            Dm.initial(typeof(datum_sprite_accessory_hair_moneypiece), (datum_sprite_accessory a) => a.name),
            Dm.initial(typeof(datum_sprite_accessory_hair_frizzysidecut), (datum_sprite_accessory a) => a.name),
            Dm.initial(typeof(datum_sprite_accessory_hair_coily), (datum_sprite_accessory a) => a.name),
            Dm.initial(typeof(datum_sprite_accessory_hair_wolfcut), (datum_sprite_accessory a) => a.name),
            Dm.initial(typeof(datum_sprite_accessory_hair_shortwavy), (datum_sprite_accessory a) => a.name),
            Dm.initial(typeof(datum_sprite_accessory_hair_sidecutbang), (datum_sprite_accessory a) => a.name)
            //more when i think of it
        )));
        siren.set_haircolor(tail_color(siren, COLOR_AMP_BRIGHTER));
        siren.set_hair_gradient_style(Dm.initial(typeof(datum_sprite_accessory_gradient_reflected_inverse), (datum_sprite_accessory a) => a.name));
        siren.set_hair_gradient_color(tail_color(siren, COLOR_AMP_BRIGHT));
        DmList eyecolors = Dm.list("#ff0000", "#04ff58", "#ffe600", "#d400ff");
        await siren.set_eye_color(pick(eyecolors), pick(eyecolors));
        await siren.update_eyes();
        siren.gender = rand(0, 10) > 3 ? FEMALE : PLURAL; //despite physique always she/her or they/them. why? because they're sisters of course.
        siren.undershirt = Dm.str(Dm.initial(typeof(datum_sprite_accessory_clothing_undershirt_sports_bra), (datum_sprite_accessory a) => a.name));
        siren.underwear = Dm.str(Dm.initial(typeof(datum_sprite_accessory_clothing_underwear_female_lace), (datum_sprite_accessory a) => a.name));
        siren.socks = Dm.str(Dm.initial(typeof(datum_sprite_accessory_clothing_socks_fishnet_knee), (datum_sprite_accessory a) => a.name));
        await siren.set_resting(FALSE, TRUE, TRUE);
    }
}
