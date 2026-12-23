// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/knowledge/side_knowledge/tier_two.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
// Tier 2 knowledge: defensive tools and curses. The knowledges with no procs (the Greaves of the Prophet, Wave of
// Desperation, the Carving Knife and the Ether of the Newborn) are data only and live from the generated block; this file
// holds the ones with procs.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_heretic_knowledge_side_knowledge_tier_two;

namespace Anomaly.Core.Tg;

/**
 * Codex Morbus, an upgrade to the base codex
 * Functionally an upgraded version of the codex, but it also has the ability to cast curses by right clicking at a rune.
 * Requires you to have the blood of your victim in your off-hand
 */
// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_two.dm:10
public partial class datum_heretic_knowledge_codex_morbus : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_two.dm:30
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        await base.on_finished_recipe(user, selected_atoms, loc);
        var to_fuck_up = Dm.locate<mob_living_carbon_human>(selected_atoms);
        foreach (obj_item_bodypart limb in Dm.each<obj_item_bodypart>(to_fuck_up.get_bodyparts()))
            await limb.force_wound_upwards(typeof(datum_wound_slash_flesh_critical));
        foreach (obj_item_bodypart limb in Dm.each<obj_item_bodypart>(to_fuck_up.get_bodyparts()))
            await to_fuck_up.cause_wound_of_type_and_severity(WOUND_BLUNT, limb, WOUND_SEVERITY_CRITICAL);
        return TRUE;
    }
}

// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_two.dm:115
public partial class datum_heretic_knowledge_painting : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_two.dm:139
    public override DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        // The extra atom picks the painting: the first of these found among the rune's atoms wins.
        (System.Type extra, System.Type painting)[] recipes =
        {
            (typeof(obj_item_organ_eyes), typeof(obj_item_wallframe_painting_eldritch_weeping)),
            (typeof(obj_item_bodypart), typeof(obj_item_wallframe_painting_eldritch_desire)),
            (typeof(obj_item_food_grown), typeof(obj_item_wallframe_painting_eldritch_vines)),
            (typeof(obj_item_clothing_gloves), typeof(obj_item_wallframe_painting_eldritch_beauty)),
            (typeof(obj_item_trash), typeof(obj_item_wallframe_painting_eldritch_rust)),
        };
        foreach (var (extra, painting) in recipes)
        {
            if (Dm.locate_type(extra, atoms) == null)
                continue;
            result_atoms = Dm.list(painting);
            required_atoms = Dm.list(
                Dm.kv(typeof(obj_item_canvas), 1),
                Dm.kv(extra, 1));
            return DmTask<object>.FromResult(TRUE);
        }

        user.balloon_alert(user, I18n.T(Tx.no_additional_atom_present));
        return DmTask<object>.FromResult(FALSE);
    }
}

// tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_two.dm:183
public partial class datum_heretic_knowledge_hypnosis_ritual : datum_heretic_knowledge
{
    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_two.dm:203
    public override async DmTask<object> recipe_snowflake_check(mob_living user = null, DmList atoms = null, DmList selected_atoms = null, turf loc = null)
    {
        foreach (mob_living_carbon_human victim in Dm.each<mob_living_carbon_human>(atoms))
        {
            if (victim.stat == DEAD || IS_HERETIC(victim) || Dm.truthy(victim.has_trauma_type(typeof(datum_brain_trauma_hypnosis))))
                Dm.remove(atoms, victim);
        }

        bool has_paper = false;
        bool has_written_text = false;
        foreach (obj_item_paper paper in Dm.each<obj_item_paper>(atoms))
        {
            has_paper = true;
            if (length(paper.raw_text_inputs) > 0)
                has_written_text = true;
        }

        if (!has_written_text && has_paper)
        {
            loc.balloon_alert(user, I18n.T(Tx.write_your_hypnosis_on_the_paper));
            return FALSE;
        }

        return await base.recipe_snowflake_check(user, atoms, selected_atoms, loc);
    }

    // tg: code/modules/antagonists/heretic/knowledge/side_knowledge/tier_two.dm:221
    public override async DmTask<object> on_finished_recipe(mob_living user = null, DmList selected_atoms = null, turf loc = null)
    {
        string hypnosis_text = "";
        foreach (obj_item_paper paper in Dm.each<obj_item_paper>(selected_atoms))
        {
            foreach (datum_paper_input text in Dm.each_cast<datum_paper_input>(paper.raw_text_inputs))
                hypnosis_text += Dm.text("[] ", STRIP_HTML_FULL(text.raw_text, MAX_MESSAGE_LEN));
            await paper.burn__proc();
            Dm.remove(selected_atoms, paper);
        }

        hypnosis_text = Dm.str(trim(hypnosis_text, MAX_MESSAGE_LEN));
        foreach (mob_living_carbon_human victim in Dm.each<mob_living_carbon_human>(selected_atoms))
        {
            object specific_hypnosis_text = (HAS_TRAIT(victim, TRAIT_UNCONVERTABLE) || !Dm.truthy(hypnosis_text))
                ? pick_list(HERETIC_INFLUENCE_FILE, "hypnosis")
                : hypnosis_text;
            foreach (obj_item_implant_mindshield shield in Dm.each<obj_item_implant_mindshield>(victim.implants))
            {
                await shield.removed(victim, silent: FALSE);
                await shield.forceMove(victim.drop_location() as atom);
                await shield.burn__proc();
            }

            Dm.remove(selected_atoms, victim);
            // lobotomy resistance because it might be a bit rough to make this permanent aye
            // future note: if people just spam hypnosis to make an army to rush ascension, make it so hypnosis is broken by witnessing sacrifices
            var trauma = Dm.@new<datum_brain_trauma_hypnosis>(specific_hypnosis_text);
            await victim.gain_trauma(trauma, TRAUMA_RESILIENCE_LOBOTOMY);
        }

        return TRUE;
    }
}
