// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/items/busts_and_figurines.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_items_busts_and_figurines;

namespace Anomaly.Core.Tg;

// Gaps OD2 (D333): the file whole. The marble bust is art and beauty. The Hippocrates bust gives a medical HUD while held, and in
// hand its holder swears the Hippocratic Oath in four spoken lines (pacifism) or forswears it, once per five minutes; a slip in the
// oath bruises the brain. One in a hundred (every evil one) is the blood-caked Solemn Vow, which attacks slower and takes no oath.
// The Maneki-Neko is a white, gold or dark figurine whose beckoning paw ("maneki-neko-overlay") keeps its own colour. The var blocks
// are generated (D111).

// tg: code/game/objects/items/busts_and_figurines.dm:1
public partial class obj_item_statuebust : obj_item
{
    // tg: code/game/objects/items/busts_and_figurines.dm:14
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_art), impressiveness));
        Waiting.NoSleep(AddElement(typeof(datum_element_beauty), 1000));
        return dot;
    }
}

// tg: code/game/objects/items/busts_and_figurines.dm:19
public partial class obj_item_statuebust_hippocratic : obj_item_statuebust
{
    // tg: code/game/objects/items/busts_and_figurines.dm:34
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (prob(reference_chance))
        {
            name = I18n.T(Tx.solemn_vow);
            desc = I18n.T(Tx.art_lovers_will_cherish_the_bust_of);
            attack_speed = CLICK_CD_SLOW;
            reference = TRUE;
        }
        return dot;
    }

    // tg: code/game/objects/items/busts_and_figurines.dm:42
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        if (Dm.truthy(reference))
        {
            Dm.append(ref dot, span_notice(I18n.T(Tx.you_could_activate_the_bust_in_hand)));
            return dot;
        }
        Dm.append(ref dot, span_notice(I18n.T(Tx.you_can_activate_the_bust_in_hand)));
        return dot;
    }

    // tg: code/game/objects/items/busts_and_figurines.dm:49
    public override async DmTask equipped__proc(mob user = null, object slot = null, float? initial = null)
    {
        await base.equipped__proc(user, slot, initial);
        if (!Dm.truthy(Dm.bitand(slot, ITEM_SLOT_HANDS)))
            return;
        ADD_TRAIT(user, TRAIT_MEDICAL_HUD, type);
    }

    // tg: code/game/objects/items/busts_and_figurines.dm:55
    [DmParams("user")]
    public override async DmTask<object> dropped(mob user = null, float? silent = null, params object[] __extra)
    {
        await base.dropped(user, silent, __extra);
        if (HAS_TRAIT_NOT_FROM(user, TRAIT_MEDICAL_HUD, type))
            return null;
        REMOVE_TRAIT(user, TRAIT_MEDICAL_HUD, type);
        return null;
    }

    // tg: code/game/objects/items/busts_and_figurines.dm:61
    [DmParams("user")]
    public override async DmTask<object> attack_self(mob user = null, object modifiers = null, params object[] __extra)
    {
        if (!iscarbon(user))
        {
            to_chat(user, span_warning(I18n.T(Tx.you_remember_how_the_hippocratic_oath_sp)));
            return null;
        }

        if (Dm.truthy(reference))
        {
            to_chat(user, span_warning(I18n.T(Tx.as_you_prepare_yourself_to_swear_the)));
            return null;
        }

        if (!(oath_cd <= world.time)) // COOLDOWN_FINISHED
        {
            to_chat(user, span_warning(I18n.T(Tx.youve_sworn_or_forsworn_an_oath_too)));
            return null;
        }

        oath_cd = world.time + 5 * MINUTES; // COOLDOWN_START

        if (HAS_TRAIT_FROM(user, TRAIT_PACIFISM, type))
        {
            to_chat(user, span_warning(I18n.T(Tx.youve_already_sworn_a_vow_you_start)));
            if (Dm.truthy(await do_after(user, 5 * SECONDS, target: user)))
            {
                await user.say(I18n.T(Tx.yeah_this_hippopotamus_thing_isnt_workin), forced: "hippocratic hippocrisy");
                REMOVE_TRAIT(user, TRAIT_PACIFISM, type);
            }
        }

        // they can still do it for rp purposes
        if (HAS_TRAIT_NOT_FROM(user, TRAIT_PACIFISM, type))
            to_chat(user, span_warning(I18n.T(Tx.you_already_dont_want_to_harm_people)));


        to_chat(user, span_notice(I18n.T(Tx.you_remind_yourself_of_the_hippocratic_o)));
        if (Dm.truthy(await do_after(user, 4 * SECONDS, target: user)))
            await user.say(I18n.T(Tx.i_swear_to_fulfill_to_the_best), forced: "hippocratic oath");
        else
        {
            await fuck_it_up(user as mob_living_carbon);
            return null;
        }
        if (Dm.truthy(await do_after(user, 2 * SECONDS, target: user)))
            await user.say(I18n.T(Tx.i_will_apply_for_the_benefit_of), forced: "hippocratic oath");
        else
        {
            await fuck_it_up(user as mob_living_carbon);
            return null;
        }
        if (Dm.truthy(await do_after(user, 3 * SECONDS, target: user)))
            await user.say(I18n.T(Tx.i_will_remember_that_i_remain_a), forced: "hippocratic oath");
        else
        {

            await fuck_it_up(user as mob_living_carbon);
            return null;
        }
        if (Dm.truthy(await do_after(user, 3 * SECONDS, target: user)))
            await user.say(I18n.T(Tx.if_i_do_not_violate_this_oath), forced: "hippocratic oath");
        else
        {
            await fuck_it_up(user as mob_living_carbon);
            return null;
        }

        to_chat(user, span_notice(I18n.T(Tx.contentment_understanding_and_purpose_wa)));
        ADD_TRAIT(user, TRAIT_PACIFISM, type);
        return null;
    }

    // Bully the guy for fucking up.
    // tg: code/game/objects/items/busts_and_figurines.dm:110
    public virtual async DmTask fuck_it_up(mob_living_carbon user = null)
    {
        to_chat(user, span_warning(I18n.T(Tx.you_forget_what_comes_next_like_a)));
        await user.adjust_organ_loss(ORGAN_SLOT_BRAIN, 2);
        oath_cd = 0; // COOLDOWN_RESET
    }
}

// tg: code/game/objects/items/busts_and_figurines.dm:115
public partial class obj_item_maneki_neko : obj_item
{
    // tg: code/game/objects/items/busts_and_figurines.dm:128
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        //Not compatible with greyscale configs because it's animated.
        Waiting.NoSleep(add_atom_colour(pick_weight(Dm.list(Dm.kv(COLOR_WHITE, 3), Dm.kv(COLOR_GOLD, 2), Dm.kv(COLOR_DARK, 1))), FIXED_COLOUR_PRIORITY));
        mutable_appearance neko_overlay = mutable_appearance(icon, "maneki-neko-overlay", appearance_flags: Dm.bitor(RESET_COLOR, KEEP_APART)) as mutable_appearance;
        add_overlay(neko_overlay);
        Waiting.NoSleep(AddElement(typeof(datum_element_art), GOOD_ART));
        Waiting.NoSleep(AddElement(typeof(datum_element_beauty), 800));
        return dot;
    }
}
