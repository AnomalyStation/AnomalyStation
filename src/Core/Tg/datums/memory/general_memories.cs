// Translated from tgstation (snapshot 1d99bd7f): code/datums/memory/general_memories.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_memory_general_memories;

namespace Anomaly.Core.Tg;

// Gaps package G4 (D291): the whole file. The var blocks are generated (but good_food's food and witnessed_russian_roulette's result,
// which the generator typed as typepaths). Every name, start and mood is player-visible (the memory panel, the stories).

// tg: code/datums/memory/general_memories.dm:2
public partial class datum_memory_surgery : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:9
    [DmParams("memorizer_mind", "protagonist", "deuteragonist", "antagonist", "surgery_type")]
    public override async DmTask New(params object[] __extra)
    {
        datum_mind memorizer_mind = Dm.arg<datum_mind>(__extra, 0);
        object protagonist = Dm.arg(__extra, 1);
        object deuteragonist = Dm.arg(__extra, 2);
        object antagonist = Dm.arg(__extra, 3);
        object surgery_type = Dm.arg(__extra, 4);
        this.surgery_type = surgery_type;
        await base.New(Dm.forward(__extra, memorizer_mind, protagonist, deuteragonist, antagonist, surgery_type));
    }

    // tg: code/datums/memory/general_memories.dm:19
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_of_by, surgery_type, deuteragonist_name, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:22
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.carefully_performing_on, protagonist_name, surgery_type, deuteragonist_name),
            I18n.Kept(Tx.using_a_bone_saw_on, protagonist_name, deuteragonist_name),
            I18n.Kept(Tx.being_operated_on_by, deuteragonist_name, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:29
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.after_finishing, protagonist_name, mood_verb, surgery_type),
            I18n.Kept(Tx.as_a_blood_splatter_lands_on_s, protagonist_name, mood_verb, protagonist_name),
            I18n.Kept(Tx.as_the_continues, protagonist_name, mood_verb, surgery_type),
            I18n.Kept(Tx.as_they_pick_apart, protagonist_name, mood_verb, deuteragonist_name),
            I18n.Kept(Tx.as_they_tear_into, protagonist_name, mood_verb, deuteragonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:39
public partial class datum_memory_bomb_planted : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:44
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_arming_of_by, antagonist_name, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:47
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.pressing_an_ominous_button_causing_to_be, protagonist_name, antagonist_name),
            I18n.Kept(Tx.slapping_down, protagonist_name, antagonist_name),
            I18n.Kept(Tx.being_armed_by, antagonist_name, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:54
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.and_begins_to_walk_away_from_it, protagonist_name, mood_verb),
            I18n.Kept(Tx.as_it_begins_to_tick, protagonist_name, mood_verb),
            I18n.Kept(Tx.with_it_winding_down, protagonist_name, mood_verb),
            I18n.Kept(Tx.beep_beep, protagonist_name, mood_verb));
    }

    // tg: code/datums/memory/general_memories.dm:62
    public override object get_happy_moods()
    {
        return Dm.list(I18n.Kept(Tx.feels_too_cool_to_look_at, antagonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:74
public partial class datum_memory_high_five : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:81
    [DmParams("memorizer_mind", "protagonist", "deuteragonist", "antagonist", "high_five_type", "high_ten")]
    public override async DmTask New(params object[] __extra)
    {
        datum_mind memorizer_mind = Dm.arg<datum_mind>(__extra, 0);
        object protagonist = Dm.arg(__extra, 1);
        object deuteragonist = Dm.arg(__extra, 2);
        object antagonist = Dm.arg(__extra, 3);
        object high_five_type = Dm.arg(__extra, 4);
        object high_ten = Dm.arg(__extra, 5);
        high_ten ??= FALSE;
        this.high_five_type = high_five_type;
        this.story_value = Dm.truthy(high_ten) ? STORY_VALUE_OKAY : STORY_VALUE_MEH;
        await base.New(Dm.forward(__extra, memorizer_mind, protagonist, deuteragonist, antagonist, high_five_type, high_ten));
    }

    // tg: code/datums/memory/general_memories.dm:93
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_between_and, high_five_type, protagonist_name, deuteragonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:96
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.and_having_a_legendary, protagonist_name, deuteragonist_name, high_five_type),
            I18n.Kept(Tx.giving_a, protagonist_name, deuteragonist_name, high_five_type),
            I18n.Kept(Tx.and_giving_each_other_a, protagonist_name, deuteragonist_name, high_five_type));
    }

    // tg: code/datums/memory/general_memories.dm:103
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_the_connects, protagonist_name, mood_verb, high_five_type),
            I18n.Kept(Tx.at_all_the_compatriotism_going_on, protagonist_name, mood_verb),
            I18n.Kept(Tx.what_a, high_five_type, protagonist_name, mood_verb),
            I18n.Kept(Tx.wow, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:112
public partial class datum_memory_was_cyborged : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:117
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_borging_of, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:120
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.having_their_brain_put_into_a_robot, protagonist_name),
            I18n.Kept(Tx.getting_turned_into_a_bucket_of_bolts, protagonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:127
public partial class datum_memory_witnessed_death : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:132
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_death_of, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:135
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.having_perished, protagonist_name),
            I18n.Kept(Tx.seizing_up_and_falling_limp_their_eyes, protagonist_name),
            I18n.Kept(Tx.s_heart_stopping, protagonist_name),
            I18n.Kept(Tx.the_death_of_2, protagonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:144
public partial class datum_memory_witnessed_creampie : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:149
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_creaming_of, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:152
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.s_face_being_covered_in_cream, protagonist_name),
            I18n.Kept(Tx.getting_cream_pied, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:158
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_the_cream_drips_off_their_face, protagonist_name, mood_verb),
            I18n.Kept(Tx.because_of_their_now_expanded_laundry_ta, protagonist_name, mood_verb),
            I18n.Kept(Tx.as_they_lick_off_some_of_the, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:166
public partial class datum_memory_witnessed_inking : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:171
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_inking_of, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:174
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.s_face_being_covered_in_squid_ink, protagonist_name),
            I18n.Kept(Tx.getting_squid_inked, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:180
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_ink_drips_off_their_face, protagonist_name, mood_verb),
            I18n.Kept(Tx.because_of_their_now_expanded_laundry_ta, protagonist_name, mood_verb),
            I18n.Kept(Tx.as_they_wipe_the_ink_off_their, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:188
public partial class datum_memory_was_slipped : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:193
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_slipping_of, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:196
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.not_being_able_to_keep_standing_when, protagonist_name, antagonist_name),
            I18n.Kept(Tx.tumbling_right_over, protagonist_name, antagonist_name),
            I18n.Kept(Tx.which_took_down_a_notch, antagonist_name, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:203
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_they_crawl_up_from_the_ground, protagonist_name, mood_verb),
            I18n.Kept(Tx.while_on_the_ground, protagonist_name, mood_verb));
    }

    // tg: code/datums/memory/general_memories.dm:209
    public override object get_sad_moods()
    {
        return Dm.list(I18n.T(Tx.doesnt_even_want_to_get_up_and));
    }

    // tg: code/datums/memory/general_memories.dm:212
    public override object build_story_character(object character = null)
    {
        // We can slip on turfs, so we should account for it
        if (isturf(character))
        {
            turf place = character as turf;
            return I18n.Kept(Tx.the, prob(50) ? I18n.T(Tx.perilous) : "", pick(I18n.T(Tx.wet), I18n.T(Tx.lubed), I18n.T(Tx.slippery), I18n.T(Tx.cold)), place.name);
        }

        return base.build_story_character(character);
    }
}

// tg: code/datums/memory/general_memories.dm:221
public partial class datum_memory_lost_spaghetti : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:226
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.s_spaghetti_blunder, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:229
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.s_spaghetti_pouring_out_of_their_pockets, protagonist_name),
            I18n.Kept(Tx.s_pockets_not_being_able_to_contain, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:235
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_the_spaghetti_poured_out, protagonist_name, mood_verb),
            I18n.Kept(Tx.as_they_try_to_pick_up_the, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:242
public partial class datum_memory_kissed : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:249
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_kiss_blown_to, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:252
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.s_receiving_a_blown_kiss_from, protagonist_name, deuteragonist_name),
            I18n.Kept(Tx.blowing_a_kiss_to, deuteragonist_name, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:258
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_the_kiss_lands_on_their_cheek, protagonist_name, mood_verb),
            I18n.Kept(Tx.as_it_happen, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:265
public partial class datum_memory_good_food : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:269  var/food (types-converter.md 3.5 typed it Type, from the parameter's name; it holds the food's
    // name, text: hand-declared, so the constructor is hand-written too)
    public object food;

    // tg: code/datums/memory/general_memories.dm:266
    public datum_memory_good_food()
    {
        story_value = STORY_VALUE_MEH;
    }

    // tg: code/datums/memory/general_memories.dm:271
    [DmParams("memorizer_mind", "protagonist", "deuteragonist", "antagonist", "food")]
    public override async DmTask New(params object[] __extra)
    {
        datum_mind memorizer_mind = Dm.arg<datum_mind>(__extra, 0);
        object protagonist = Dm.arg(__extra, 1);
        object deuteragonist = Dm.arg(__extra, 2);
        object antagonist = Dm.arg(__extra, 3);
        obj_item food = Dm.arg<obj_item>(__extra, 4);
        this.food = food.name;
        await base.New(Dm.forward(__extra, memorizer_mind, protagonist, deuteragonist, antagonist, food));
    }

    // tg: code/datums/memory/general_memories.dm:281
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.a_delicious_ate, food, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:284
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.changing_s_outlook_on_food, food, protagonist_name),
            I18n.Kept(Tx.is_leaving_round_and_full, food, protagonist_name),
            I18n.Kept(Tx.leaving_a_long_lasting_impression_on, food, protagonist_name),
            I18n.Kept(Tx.enjoying_an_incredibly_good, protagonist_name, food),
            I18n.Kept(Tx.producing_a_slice_of_life_anime_reaction, protagonist_name, food));
    }

    // tg: code/datums/memory/general_memories.dm:293
    public override object get_moods()
    {
        return Dm.list(I18n.Kept(Tx.as_they_take_another_bite, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:297
public partial class datum_memory_good_drink : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:303
    [DmParams("memorizer_mind", "protagonist", "deuteragonist", "antagonist", "drink")]
    public override async DmTask New(params object[] __extra)
    {
        datum_mind memorizer_mind = Dm.arg<datum_mind>(__extra, 0);
        object protagonist = Dm.arg(__extra, 1);
        object deuteragonist = Dm.arg(__extra, 2);
        object antagonist = Dm.arg(__extra, 3);
        datum_reagent drink = Dm.arg<datum_reagent>(__extra, 4);
        this.drink = drink.name;
        await base.New(Dm.forward(__extra, memorizer_mind, protagonist, deuteragonist, antagonist, drink));
    }

    // tg: code/datums/memory/general_memories.dm:313
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.a_delicious_consumed, drink, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:316
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.changing_s_outlook_on_classy_drinking, drink, protagonist_name),
            I18n.Kept(Tx.leaving_a_long_lasting_impression_on, drink, protagonist_name),
            I18n.Kept(Tx.enjoying_an_incredibly_good, protagonist_name, drink),
            I18n.Kept(Tx.slurping_some_tasty, protagonist_name, drink));
    }

    // tg: code/datums/memory/general_memories.dm:324
    public override object get_moods()
    {
        return Dm.list(I18n.Kept(Tx.as_they_take_another_sip, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:328
public partial class datum_memory_was_burning : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:332
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_burning_of, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:335
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.bursting_into_flames, protagonist_name),
            I18n.Kept(Tx.turning_into_a_human_torch, protagonist_name),
            I18n.Kept(Tx.the_fire_that_engulfed, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:342
    public override object get_moods()
    {
        return Dm.list(I18n.Kept(Tx.as_their_skin_melts, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:346
public partial class datum_memory_was_dismembered : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:352
    [DmParams("memorizer_mind", "protagonist", "deuteragonist", "antagonist", "lost_limb")]
    public override async DmTask New(params object[] __extra)
    {
        datum_mind memorizer_mind = Dm.arg<datum_mind>(__extra, 0);
        object protagonist = Dm.arg(__extra, 1);
        object deuteragonist = Dm.arg(__extra, 2);
        object antagonist = Dm.arg(__extra, 3);
        obj_item_bodypart lost_limb = Dm.arg<obj_item_bodypart>(__extra, 4);
        this.lost_limb = lost_limb.plaintext_zone;
        await base.New(Dm.forward(__extra, memorizer_mind, protagonist, deuteragonist, antagonist, lost_limb));
    }

    // tg: code/datums/memory/general_memories.dm:362
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_loss_of_s, protagonist_name, lost_limb));
    }

    // tg: code/datums/memory/general_memories.dm:365
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.becoming_eligible_for_handicapped_parkin, protagonist_name),
            I18n.Kept(Tx.s_being_shot_into_the_abyss, protagonist_name, lost_limb),
            I18n.Kept(Tx.s_flinging_away, protagonist_name, lost_limb));
    }

    // tg: code/datums/memory/general_memories.dm:372
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.after_losing, protagonist_name, mood_verb, lost_limb),
            I18n.Kept(Tx.without, lost_limb, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:379
public partial class datum_memory_pet_died : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:385
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_death_of, deuteragonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:388
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.honoring_the_stations_pet, deuteragonist_name),
            I18n.Kept(Tx.s_funeral_which_is_attended_by_a, deuteragonist_name),
            I18n.Kept(Tx.a_shallow_hole_with_inside, deuteragonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:395
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.without_2, protagonist_name, mood_verb, deuteragonist_name),
            I18n.Kept(Tx.without, deuteragonist_name, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:403
public partial class datum_memory_revolution_rev_victory : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:408
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_revolution_of_by, station_name(), protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:411
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.raising_the_flag_of_the_revolution_over, protagonist_name),
            I18n.Kept(Tx.a_flag_waving_above_a_pile_of, protagonist_name),
            I18n.Kept(Tx.a_poster_that_says_with_a_cross, station_name()),
            I18n.Kept(Tx.a_statue_of_the_former_captain_toppled, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:419
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.at_the_fall_of, protagonist_name, mood_verb, station_name()),
            I18n.Kept(Tx.at_the_idea_of_the_new_era, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:426
public partial class datum_memory_revolution_heads_defeated : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:431
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_defeat_of_at_the_hands_of, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:434
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.fleeing_in_shame_due_to_the_success, protagonist_name, station_name()),
            I18n.Kept(Tx.looking_at_a_camera_feed_of_rampaging, protagonist_name),
            I18n.Kept(Tx.a_poster_with_s_face_stratched_out, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:441
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.at_the_fall_of, protagonist_name, mood_verb, station_name()),
            I18n.Kept(Tx.at_their_defeat, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:448
public partial class datum_memory_revolution_rev_defeat : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:453
    public override object get_names()
    {
        return Dm.list(
            I18n.Kept(Tx.the_defeat_of_at_the_hands_of_2, protagonist_name),
            I18n.Kept(Tx.the_end_of_s_glorious_revolution, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:459
    public override object get_starts()
    {
        return Dm.list(I18n.Kept(Tx.fleeing_in_shame_due_to_the_failure, protagonist_name, station_name()));
    }

    // tg: code/datums/memory/general_memories.dm:462  (tg defines get_moods twice on this type; the later one, :480, wins: rules 7.5)
    public object get_moods__d0()
    {
        return Dm.list(I18n.Kept(Tx.at_their_defeat, protagonist_name, mood_verb));
    }

    // tg: code/datums/memory/general_memories.dm:480
    public override object get_moods()
    {
        return Dm.list(I18n.Kept(Tx.over_the_defeat_of_the_revolution_by, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:466
public partial class datum_memory_revolution_heads_victory : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:471
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_success_of_and_nanotrasen_over_the, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:474
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.dusting_off_their_hands_in_victory_over, protagonist_name),
            I18n.Kept(Tx.the_banner_of_nanotrasen_flying_on_the, station_name(), protagonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:484
public partial class datum_memory_received_medal : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:494
    [DmParams("memorizer_mind", "protagonist", "deuteragonist", "antagonist", "medal_type", "medal_text")]
    public override async DmTask New(params object[] __extra)
    {
        datum_mind memorizer_mind = Dm.arg<datum_mind>(__extra, 0);
        object protagonist = Dm.arg(__extra, 1);
        object deuteragonist = Dm.arg(__extra, 2);
        object antagonist = Dm.arg(__extra, 3);
        obj_item medal_type = Dm.arg<obj_item>(__extra, 4);
        object medal_text = Dm.arg(__extra, 5);
        this.medal_type = medal_type.name;
        this.medal_text = medal_text;
        await base.New(Dm.forward(__extra, memorizer_mind, protagonist, deuteragonist, antagonist, medal_type, medal_text));
    }

    // tg: code/datums/memory/general_memories.dm:506
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_award_ceremony_of_to, medal_type, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:509
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.accepting_a_inscribed_with_from, protagonist_name, medal_type, medal_text, deuteragonist_name),
            I18n.Kept(Tx.receiving_a_with_the_inscription, protagonist_name, medal_type, medal_text),
            I18n.Kept(Tx.a_with_the_inscription_being_awarded_to, medal_type, medal_text, protagonist_name, deuteragonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:516
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_they_receive_their_medal, protagonist_name, mood_verb),
            I18n.Kept(Tx.with_their_newly_received_award, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:523
public partial class datum_memory_megafauna_slayer : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:528
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_slaughter_of, antagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:531
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.performing_the_final_strike_on_taking_it, protagonist_name, antagonist_name),
            I18n.Kept(Tx.standing_with_the_head_of_in_their, protagonist_name, antagonist_name),
            I18n.Kept(Tx.the_killing_of_the_dangerous_megafauna_b, antagonist_name, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:538
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_the_blood_lust_fades_from_their, protagonist_name, mood_verb),
            I18n.Kept(Tx.as_they_search_the_corpse_for_valuables, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:545
public partial class datum_memory_held_at_gunpoint : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:552
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.being_held_at_gunpoint, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:555
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.with_pressed_to_their_skull_by, protagonist_name, antagonist_name, deuteragonist_name),
            I18n.Kept(Tx.whipping_out_and_pointing_it_at, deuteragonist_name, antagonist_name, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:561
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_they_are_faced_with_the_situation, protagonist_name, mood_verb),
            I18n.Kept(Tx.as_they_stare_down_s_barrel, protagonist_name, mood_verb, antagonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:568
public partial class datum_memory_won_jackpot : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:571
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.winning_it_big, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:574
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.hits_s_lever_with_money_symbols_in, protagonist_name, deuteragonist_name),
            I18n.Kept(Tx.plays_a_jingle_as_pulls_the_lever, deuteragonist_name, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:580
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_they_collect_the_money_from_the, protagonist_name, mood_verb, deuteragonist_name),
            I18n.Kept(Tx.as_starts_spitting_out_money_with_a, protagonist_name, mood_verb, deuteragonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:587
public partial class datum_memory_witness_gib : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:592
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.exploding_into_bits, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:595
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.exploding_into_little_fleshy_bits, protagonist_name),
            I18n.Kept(Tx.becoming_flesh_paste_in_the_blink_of, protagonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:602
public partial class datum_memory_witness_vendor_crush : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:608
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.being_crushed_by, protagonist_name, antagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:611
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.being_crushed_by_the, protagonist_name, antagonist_name),
            I18n.Kept(Tx.the_that_crashed_on_top_of, antagonist_name, protagonist_name),
            I18n.Kept(Tx.the_fall_of_onto, antagonist_name, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:618
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_they_lie_under_the_machine, protagonist_name, mood_verb),
            I18n.Kept(Tx.as_a_goodie_falls_out_of_the, protagonist_name, mood_verb, antagonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:625
public partial class datum_memory_witness_supermatter_dusting : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:631
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_dusting_of_by_the, protagonist_name, antagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:634
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.turning_into_a_pile_of_bones_after, protagonist_name, antagonist_name),
            I18n.Kept(Tx.the_turning_into_ash, antagonist_name, protagonist_name),
            I18n.Kept(Tx.the_dusting_of_after_they_got_too, protagonist_name, antagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:641
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_they_faded_way, protagonist_name, mood_verb),
            I18n.Kept(Tx.as_they_are_reduced_to_atoms, protagonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:648
public partial class datum_memory_playing_cards : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:660
    [DmParams("memorizer_mind", "protagonist", "deuteragonist", "antagonist", "game", "protagonist_held_card", "other_players")]
    public override async DmTask New(params object[] __extra)
    {
        datum_mind memorizer_mind = Dm.arg<datum_mind>(__extra, 0);
        object protagonist = Dm.arg(__extra, 1);
        object deuteragonist = Dm.arg(__extra, 2);
        object antagonist = Dm.arg(__extra, 3);
        object game = Dm.arg(__extra, 4);
        obj_item protagonist_held_card = Dm.arg<obj_item>(__extra, 5);
        DmList other_players = Dm.arg<DmList>(__extra, 6);
        this.game = game;
        this.protagonist_held_card = protagonist_held_card.name;

        DmList story_players = Dm.list();
        foreach (mob_living player in Dm.each_cast<mob_living>(other_players))
        {
            // This will result in some strange structure sometimes -
            // "The assistant, the assistant, and the assistant playing a game",
            // but meh. Someone can improve upon it in the future
            Dm.append(ref story_players, build_story_character(player));
        }

        this.formatted_players_list = english_list(story_players, nothing_text: I18n.T(Tx.no_one));
        await base.New(Dm.forward(__extra, memorizer_mind, protagonist, deuteragonist, antagonist, game, protagonist_held_card, other_players));
    }

    // tg: code/datums/memory/general_memories.dm:682
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.the_of_with, game, protagonist_name, formatted_players_list));
    }

    // tg: code/datums/memory/general_memories.dm:685
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.waiting_for_to_start_the, formatted_players_list, protagonist_name, game),
            I18n.Kept(Tx.the_has_been_setup_by, game, deuteragonist_name),
            I18n.Kept(Tx.starts_shuffling_the_deck_for_the, deuteragonist_name, game));
    }

    // tg: code/datums/memory/general_memories.dm:692
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_they_hold_the_for_the, protagonist_name, mood_verb, protagonist_held_card, game),
            I18n.Kept(Tx.as_they_pickup_the, protagonist_name, mood_verb, protagonist_held_card),
            I18n.Kept(Tx.as_they_put_down_the, protagonist_name, mood_verb, protagonist_held_card));
    }
}

// tg: code/datums/memory/general_memories.dm:700
public partial class datum_memory_playing_card_pickup : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:707
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.tricking_into_playing_52_pickup_with, protagonist_name, deuteragonist_name, antagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:710
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.tossing_the_at_spilling_cards_all_over, protagonist_name, antagonist_name, deuteragonist_name),
            I18n.Kept(Tx.a_thrown_by_splatters_across_face, antagonist_name, protagonist_name, deuteragonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:716
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_they_taunt, protagonist_name, mood_verb, deuteragonist_name),
            I18n.Kept(Tx.as_they_shamefully_pickup_the_cards, deuteragonist_name, mood_verb));
    }
}

// tg: code/datums/memory/general_memories.dm:723
public partial class datum_memory_witnessed_russian_roulette : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:732  var/result (types-converter.md 3.5 typed it Type, from its name; it holds "won" or "lost":
    // hand-declared, so the constructor is hand-written too)
    public object result;

    // tg: code/datums/memory/general_memories.dm:724
    public datum_memory_witnessed_russian_roulette()
    {
        memory_flags = MEMORY_CHECK_BLINDNESS;
    }

    // tg: code/datums/memory/general_memories.dm:734
    [DmParams("memorizer_mind", "protagonist", "deuteragonist", "antagonist", "aimed_at", "rounds_loaded", "result")]
    public override async DmTask New(params object[] __extra)
    {
        datum_mind memorizer_mind = Dm.arg<datum_mind>(__extra, 0);
        object protagonist = Dm.arg(__extra, 1);
        object deuteragonist = Dm.arg(__extra, 2);
        object antagonist = Dm.arg(__extra, 3);
        object aimed_at = Dm.arg(__extra, 4);
        object rounds_loaded = Dm.arg(__extra, 5);
        object result = Dm.arg(__extra, 6);
        rounds_loaded ??= 0f;
        this.aimed_at = aimed_at;
        this.rounds_loaded = rounds_loaded;
        this.result = result;

        if (Dm.eq(result, "won"))
            // The more bullets, the better the story.
            story_value = max(STORY_VALUE_NONE, Dm.num(rounds_loaded));
        else
            story_value = STORY_VALUE_SHIT;

        await base.New(Dm.forward(__extra, memorizer_mind, protagonist, deuteragonist, antagonist, aimed_at, rounds_loaded, result));
    }

    // tg: code/datums/memory/general_memories.dm:755
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.playing_a_game_of_russian_roulette, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:758
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.aiming_at_their_right_before_they_pull, protagonist_name, aimed_at),
            I18n.Kept(Tx.the_revolver_has_rounds_loaded_in_the, rounds_loaded),
            I18n.Kept(Tx.is_gambling_their_life_as_they_spin, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:765
    public override object get_moods()
    {
        return Dm.list(I18n.Kept(Tx.as_they_the_deadly_game_of_roulette, protagonist_name, mood_verb, result));
    }
}

// tg: code/datums/memory/general_memories.dm:769
public partial class datum_memory_heretic_knowledge_ritual : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:773
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.absorbing_boundless_knowledge_through_el, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:776
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.laying_out_a_circle_of_green_tar, protagonist_name),
            I18n.Kept(Tx.multiple_books_around_flipping_open, protagonist_name),
            I18n.Kept(Tx.green_and_purple_energy_surrounding, protagonist_name),
            I18n.Kept(Tx.eyes_wide_open_and_unblinking_reading_a, protagonist_name),
            I18n.T(Tx.a_pile_of_gore_and_viscera_on),
            I18n.Kept(Tx.a_wide_strange_looking_circle_with_sketc, protagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:786
    public override object get_moods()
    {
        return Dm.list(I18n.Kept(Tx.as_their_hand_glows_with_power, protagonist_name, mood_verb));
    }

    // tg: code/datums/memory/general_memories.dm:789
    public override object get_happy_moods()
    {
        return Dm.list(I18n.T(Tx.cackling_madly));
    }

    // tg: code/datums/memory/general_memories.dm:792
    public override object get_neutral_moods()
    {
        return Dm.list(I18n.T(Tx.staring_blankly_with_a_wide_grin));
    }

    // tg: code/datums/memory/general_memories.dm:795
    public override object get_sad_moods()
    {
        return Dm.list(I18n.T(Tx.cackling_insanely));
    }
}

// tg: code/datums/memory/general_memories.dm:799
public partial class datum_memory_bomb_defuse_failure : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:805
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.failing_to_defuse, protagonist_name, antagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:808
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.cutting_the_wrong_wire_on, protagonist_name, antagonist_name),
            I18n.Kept(Tx.sweating_nervously_and_shielding_their_f, protagonist_name, antagonist_name),
            I18n.Kept(Tx.the_clock_on_suddenly_jumping_to_0, antagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:815
    public override object get_moods()
    {
        return Dm.list(I18n.Kept(Tx.as_they_snip_a_wire_on, protagonist_name, mood_verb, antagonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:819
public partial class datum_memory_bomb_defuse_success : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:827
    [DmParams("memorizer_mind", "protagonist", "deuteragonist", "antagonist", "bomb_time_left")]
    public override async DmTask New(params object[] __extra)
    {
        datum_mind memorizer_mind = Dm.arg<datum_mind>(__extra, 0);
        object protagonist = Dm.arg(__extra, 1);
        object deuteragonist = Dm.arg(__extra, 2);
        object antagonist = Dm.arg(__extra, 3);
        object bomb_time_left = Dm.arg(__extra, 4);
        bomb_time_left ??= -1f;
        this.bomb_time_left = bomb_time_left;
        await base.New(Dm.forward(__extra, memorizer_mind, protagonist, deuteragonist, antagonist, bomb_time_left));
    }

    // tg: code/datums/memory/general_memories.dm:837
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.successfully_defusing, protagonist_name, antagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:840
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.cutting_the_right_wire_on, protagonist_name, antagonist_name),
            I18n.Kept(Tx.sweating_nervously_and_shielding_their_f_2, protagonist_name, antagonist_name),
            I18n.Kept(Tx.the_clock_on_stopping_at, antagonist_name, bomb_time_left));
    }

    // tg: code/datums/memory/general_memories.dm:847
    public override object get_moods()
    {
        return Dm.list(I18n.Kept(Tx.as_they_snip_a_wire_on, protagonist_name, mood_verb, antagonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:851
public partial class datum_memory_helped_up : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:854
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.gentlemanly_helping_up, protagonist_name, deuteragonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:857
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.helping_up, protagonist_name, deuteragonist_name),
            I18n.Kept(Tx.taking_the_hand_offered_graciously_by_to, deuteragonist_name, protagonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:864
public partial class datum_memory_caught_fish : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:867
    public override object get_names()
    {
        return Dm.list(
            I18n.Kept(Tx.catching_an_absolute_honker, protagonist_name),
            I18n.Kept(Tx.caught_a, protagonist_name, deuteragonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:873
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.reels_in_the_line, protagonist_name),
            I18n.Kept(Tx.s_eye_glints_and_they_begin_reeling, protagonist_name),
            I18n.Kept(Tx.in_a_fishing_trance_catches_something, protagonist_name),
            I18n.Kept(Tx.begins_battle_with_a_fish, protagonist_name),
            I18n.T(Tx.a_whole_lot_of_fishing_going_on));
    }

    // tg: code/datums/memory/general_memories.dm:882
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_a_flies_out_of_the_water, protagonist_name, mood_verb, deuteragonist_name),
            I18n.Kept(Tx.as_they_catch_a, protagonist_name, mood_verb, deuteragonist_name),
            I18n.Kept(Tx.as_they_pose_holding_a, protagonist_name, mood_verb, deuteragonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:889
    public override object get_sad_moods()
    {
        return Dm.list(I18n.T(Tx.partakes_in_therapy_fishing));
    }
}

// tg: code/datums/memory/general_memories.dm:893
public partial class datum_memory_dna_infusion : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:898
    [DmParams("memorizer_mind", "protagonist", "deuteragonist", "antagonist", "mutantlike")]
    public override async DmTask New(params object[] __extra)
    {
        datum_mind memorizer_mind = Dm.arg<datum_mind>(__extra, 0);
        object protagonist = Dm.arg(__extra, 1);
        object deuteragonist = Dm.arg(__extra, 2);
        object antagonist = Dm.arg(__extra, 3);
        object mutantlike = Dm.arg(__extra, 4);
        this.mutantlike = mutantlike;
        await base.New(Dm.forward(__extra, memorizer_mind, protagonist, deuteragonist, antagonist, mutantlike));
    }

    // tg: code/datums/memory/general_memories.dm:908
    public override object get_names()
    {
        return Dm.list(
            I18n.Kept(Tx.infusing_with_a, protagonist_name, deuteragonist_name),
            I18n.Kept(Tx.infusing_a_into_themselves, protagonist_name, deuteragonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:914
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.enters_a_creepy_dna_machine, protagonist_name),
            I18n.Kept(Tx.s_partakes_in_some_mad_science, protagonist_name),
            I18n.Kept(Tx.the_dna_infuser_closes_with_inside, protagonist_name),
            I18n.Kept(Tx.a_is_in_the_infusion_slot, deuteragonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:922
    public override object get_moods()
    {
        return Dm.list(
            I18n.Kept(Tx.as_they_infuse_with_a, protagonist_name, mood_verb, deuteragonist_name),
            I18n.Kept(Tx.as_they_become_one_the, protagonist_name, mood_verb, deuteragonist_name),
            I18n.Kept(Tx.as_their_dna_has_folded_into_it, protagonist_name, mood_verb, deuteragonist_name),
            I18n.Kept(Tx.becomes_more_as_they_infuse_with_a, protagonist_name, mutantlike, deuteragonist_name),
            I18n.Kept(Tx.becomes_more_as_they_become_one_the, protagonist_name, mutantlike, deuteragonist_name),
            I18n.Kept(Tx.becomes_more_as_their_dna_has_folded, protagonist_name, mutantlike, deuteragonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:932
    public override object get_happy_moods()
    {
        return Dm.list(
            I18n.T(Tx.endures_the_pain_for_science),
            I18n.T(Tx.confidently_winces_through_the_pain));
    }

    // tg: code/datums/memory/general_memories.dm:938
    public override object get_neutral_moods()
    {
        return Dm.list(
            I18n.T(Tx.screams_with_pain),
            I18n.T(Tx.begins_to_have_second_thoughts));
    }

    // tg: code/datums/memory/general_memories.dm:944
    public override object get_sad_moods()
    {
        return Dm.list(I18n.T(Tx.bitterly_rejects_their_humanity));
    }
}

// tg: code/datums/memory/general_memories.dm:948
public partial class datum_memory_recruited_by_headrev : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:950
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.is_converted_into_a_revolutionary_by, protagonist_name, antagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:953
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.s_mind_sets_itself_on_a_singular, protagonist_name, antagonist_name),
            I18n.Kept(Tx.lifts_an_odd_device_to_s_eyes, antagonist_name, protagonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:960
public partial class datum_memory_recruited_by_blood_brother : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:962
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.is_converted_into_a_blood_brother_by, protagonist_name, antagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:965
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.acts_just_a_bit_too_friendly_with, antagonist_name, protagonist_name),
            I18n.Kept(Tx.is_brought_into_s_life_of_crime, protagonist_name, antagonist_name));
    }
}

// tg: code/datums/memory/general_memories.dm:972
public partial class datum_memory_witnessed_gods_wrath : datum_memory
{
    // tg: code/datums/memory/general_memories.dm:976  (tg's New has no body: it does not call ..(), so the memory gets no names and no name)
    [DmParams("memorizer_mind", "protagonist", "deuteragonist", "antagonist")]
    public override async DmTask New(params object[] __extra)
    {
    }

    // tg: code/datums/memory/general_memories.dm:983
    public override object get_names()
    {
        return Dm.list(I18n.Kept(Tx.suffering_the_wrath_of, protagonist_name, antagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:986
    public override object get_starts()
    {
        return Dm.list(
            I18n.Kept(Tx.burns_and_turns_into_a_fine_red, protagonist_name, deuteragonist_name, antagonist_name, protagonist_name),
            I18n.Kept(Tx.explodes_into_a_million_pieces_for_defil, antagonist_name, protagonist_name, deuteragonist_name),
            I18n.Kept(Tx.angers_by_defiling_and_gets_obliterated, protagonist_name, antagonist_name, deuteragonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:993
    public override object get_moods()
    {
        return Dm.list(I18n.Kept(Tx.as_they_get_annihilated_by, protagonist_name, mood_verb, antagonist_name));
    }

    // tg: code/datums/memory/general_memories.dm:996
    public override object get_happy_moods()
    {
        return Dm.list(
            I18n.T(Tx.cackles_hysterically),
            I18n.T(Tx.laughs_maniacally),
            I18n.T(Tx.grins_widely));
    }

    // tg: code/datums/memory/general_memories.dm:1003
    public override object get_neutral_moods()
    {
        return Dm.list(
            I18n.T(Tx.appears_concerned),
            I18n.T(Tx.reconsiders_their_life_decisions),
            I18n.T(Tx.has_a_blank_expression));
    }

    // tg: code/datums/memory/general_memories.dm:1010
    public override object get_sad_moods()
    {
        return Dm.list(
            I18n.T(Tx.appears_dejected),
            I18n.T(Tx.is_filled_with_regret),
            I18n.T(Tx.winces_in_despair));
    }
}

