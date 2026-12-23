// Translated from tgstation (snapshot 1d99bd7f): code/datums/skills/_skill.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.datums_skills__skill;

namespace Anomaly.Core.Tg;

// Gaps SL1 (D333): the whole file: the skill singletons' modifiers, the level up and level down messages and the legendary
// level's status symbol (the skill cape, sent by a supply pod). The var blocks are generated (D111).

public partial class datum_controller_global_vars
{
    // tg: code/datums/skills/_skill.dm:1  GLOBAL_LIST_INIT(skill_types, subtypesof(/datum/skill))
    public DmList skill_types;

    // tg: code/datums/skills/_skill.dm:1  (GLOBAL_MANAGED(skill_types, ...), __DEFINES/__globals.dm:5)
    public virtual void InitGlobalskill_types()
    {
        skill_types = subtypesof(typeof(datum_skill));
        Dm.append(ref gvars_datum_init_order, "skill_types");
    }
}

// tg: code/datums/skills/_skill.dm:3
public partial class datum_skill : datum
{
    // tg: code/datums/skills/_skill.dm:16
    public virtual object get_skill_modifier(object modifier = null, object level = null)
    {
        return ((DmList)modifiers[modifier])[level]; //Levels range from 1 (None) to 7 (Legendary)
    }

    /**
     * new: sets up some lists.
     *
     *Can't happen in the datum's definition because these lists are not constant expressions
     */
    // tg: code/datums/skills/_skill.dm:23
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        levelUpMessages = Dm.list(span_nicegreen(I18n.T(Tx.what_the_hell_is_tell_an_admin, name)), //This first index shouldn't ever really be used
            span_nicegreen(I18n.T(Tx.im_starting_to_figure_out_what_really, name)),
            span_nicegreen(I18n.T(Tx.im_getting_a_little_better_at, name)),
            span_nicegreen(I18n.T(Tx.im_getting_much_better_at, name)),
            span_nicegreen(I18n.T(Tx.i_feel_like_ive_become_quite_proficient, name)),
            span_nicegreen(I18n.T(Tx.after_lots_of_practice_ive_begun_to, name, title)),
            span_nicegreen(I18n.T(Tx.through_incredible_determination_and_eff, name, title)));
        levelDownMessages = Dm.list(span_nicegreen(I18n.T(Tx.i_have_somehow_completely_lost_all_under, name)),
            span_nicegreen(I18n.T(Tx.im_starting_to_forget_what_really_even, name)),
            span_nicegreen(I18n.T(Tx.im_getting_a_little_worse_at_ill, name)),
            span_nicegreen(I18n.T(Tx.im_getting_a_little_worse_at, name)),
            span_nicegreen(I18n.T(Tx.im_losing_my_expertise, name)),
            span_nicegreen(I18n.T(Tx.i_feel_like_im_losing_my_mastery, name)),
            span_nicegreen(I18n.T(Tx.i_feel_as_though_my_legendary_skills, name)));
    }

    /**
     * level_gained: Gives skill levelup messages to the user
     *
     * Only fires if the xp gain isn't silent, so only really useful for messages.
     * Arguments:
     * * mind - The mind that you'll want to send messages
     * * new_level - The newly gained level. Can check the actual level to give different messages at different levels, see defines in skills.dm
     * * old_level - Similar to the above, but the level you had before levelling up.
     * * silent - Silences the announcement if TRUE
     */
    // tg: code/datums/skills/_skill.dm:50
    public virtual void level_gained(datum_mind mind = null, object new_level = null, object old_level = null, object silent = null)
    {
        if (Dm.truthy(silent))
            return;
        to_chat(mind.current, levelUpMessages[new_level]); //new_level will be a value from 1 to 6, so we get appropriate message from the 6-element levelUpMessages list
    }

    /**
     * level_lost: See level_gained, same idea but fires on skill level-down
     */
    // tg: code/datums/skills/_skill.dm:57
    public virtual void level_lost(datum_mind mind = null, object new_level = null, object old_level = null, object silent = null)
    {
        if (Dm.truthy(silent))
            return;
        to_chat(mind.current, levelDownMessages[old_level]); //old_level will be a value from 1 to 6, so we get appropriate message from the 6-element levelUpMessages list
    }

    /**
     * try_skill_reward: Checks to see if a user is eligable for a tangible reward for reaching a certain skill level
     *
     * Currently gives the user a special cloak when they reach a legendary level at any given skill
     * Arguments:
     * * mind - The mind that you'll want to send messages and rewards to
     * * new_level - The current level of the user. Used to check if it meets the requirements for a reward
     */
    // tg: code/datums/skills/_skill.dm:70
    public virtual async DmTask try_skill_reward(datum_mind mind = null, object new_level = null)
    {
        if (!Dm.eq(new_level, SKILL_LEVEL_LEGENDARY))
            return;
        if (!ispath(skill_item_path))
        {
            to_chat(mind.current, span_nicegreen(I18n.T(Tx.my_legendary_skill_is_quite_impressive_t, name, title)));
            return;
        }
        if (Dm.truthy(LAZYFIND(mind.skills_rewarded, type)))
        {
            to_chat(mind.current, span_nicegreen(I18n.T(Tx.it_seems_the_professional_association_wo, title)));
            return;
        }
        await podspawn(Dm.list(
            Dm.kv("target", get_turf(mind.current)),
            Dm.kv("style", typeof(datum_pod_style_advanced)),
            Dm.kv("spawn", skill_item_path),
            Dm.kv("delays", Dm.list(Dm.kv(POD_TRANSIT, 150), Dm.kv(POD_FALLING, 4), Dm.kv(POD_OPENING, 30), Dm.kv(POD_LEAVING, 30)))));
        to_chat(mind.current, span_nicegreen(I18n.T(Tx.my_legendary_skill_has_attracted_the_att, title)));
        LAZYADD(ref mind.skills_rewarded, type);
    }
}
