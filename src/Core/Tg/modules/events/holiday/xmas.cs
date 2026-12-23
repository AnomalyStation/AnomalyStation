// Translated from tgstation (snapshot 1d99bd7f): code/modules/events/holiday/xmas.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_events_holiday_xmas;

namespace Anomaly.Core.Tg;

// The whole file: the christmas tree spawner, which Meta maps (gaps G3, D291), and Gaps R3 (D327): the christmas crackers and the
// Santa event (a ghost poll for Santa, who spawns at a blob start with his antagonist datum). The var blocks are generated (D111).

// tg: code/modules/events/holiday/xmas.dm:1
public partial class obj_item_toy_xmas_cracker : obj_item_toy
{
    // tg: code/modules/events/holiday/xmas.dm:10
    public override async DmTask<object> attack__proc(mob_living target = null, mob_living user = null, DmList modifiers = null, object attack_modifiers = null, params object[] __extra)
    {
        if (!Dm.truthy(cracked) && ishuman(target) && !IS_UNCONSCIOUS_OR_CRIT(target) && target.get_active_held_item() == null)
        {
            target.visible_message(span_notice(I18n.T(Tx.and_pop_pop, user, target, this)), span_notice(I18n.T(Tx.you_pull_with_pop, this, target)), span_hear(I18n.T(Tx.you_hear_a_pop)));
            var joke_paper = Dm.@new<obj_item_paper>(user.loc);
            joke_paper.name = I18n.Kept(Tx.joke, pick(I18n.T(Tx.awful), I18n.T(Tx.terrible), I18n.T(Tx.unfunny)));
            joke_paper.add_raw_text(pick(I18n.T(Tx.what_did_one_snowman_say_to_the),
                I18n.T(Tx.why_couldnt_the_snowman_get_laid_he),
                I18n.T(Tx.where_are_santas_helpers_educated_nowher),
                I18n.T(Tx.what_happened_to_the_man_who_stole),
                I18n.T(Tx.what_does_santa_get_when_he_gets),
                I18n.T(Tx.where_do_you_find_chili_beans_the),
                I18n.T(Tx.what_do_you_get_from_eating_tree),
                I18n.T(Tx.what_do_snowmen_wear_on_their_heads),
                I18n.T(Tx.why_is_christmas_just_like_life_on),
                I18n.T(Tx.why_doesnt_santa_have_any_children_becau)));
            joke_paper.update_appearance();
            Dm.@new<obj_item_clothing_head_costume_festive>(target.loc);
            await user.update_icons();
            cracked = TRUE;
            icon_state = "cracker1";
            var other_half = Dm.@new<obj_item_toy_xmas_cracker>(target);
            other_half.cracked = 1;
            other_half.icon_state = "cracker2";
            await target.put_in_active_hand(other_half);
            playsound(user, Dm.resource("sound/effects/snap.ogg"), 50, TRUE);
            return TRUE;
        }
        return await base.attack__proc(target, user, modifiers, attack_modifiers, __extra);
    }
}

// tg: code/modules/events/holiday/xmas.dm:46
public partial class obj_effect_spawner_xmastree : obj_effect_spawner
{
    // tg: code/modules/events/holiday/xmas.dm:58
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (Dm.truthy(check_holidays(CHRISTMAS)) && christmas_tree != null)
            Dm.@new(christmas_tree, get_turf(this));
        else if (Dm.truthy(check_holidays(FESTIVE_SEASON)) && festive_tree != null)
            Dm.@new(festive_tree, get_turf(this));
        return dot;
    }
}

// tg: code/modules/events/holiday/xmas.dm:80
public partial class datum_round_event_ghost_role_santa : datum_round_event_ghost_role
{
    // tg: code/modules/events/holiday/xmas.dm:84
    public override async DmTask announce__proc(object fake = null)
    {
        priority_announce(I18n.T(Tx.santa_is_coming_to_town), I18n.T(Tx.unknown_transmission));
        await DmTask.CompletedTask;
    }

    // tg: code/modules/events/holiday/xmas.dm:87
    public override async DmTask<object> start()
    {
        var chosen_one = await SSpolling.poll_ghost_candidates(I18n.T(Tx.santa_is_coming_to_town_do_you, span_notice(I18n.T(Tx.santa))), poll_time: 15 * SECONDS, alert_pic: typeof(obj_item_clothing_head_costume_santa), role_name_text: I18n.T(Tx.santa), amount_to_pick: 1) as mob;
        if (chosen_one == null)
            return NOT_ENOUGH_PLAYERS;
        santa = Dm.@new<mob_living_carbon_human>(pick(GLOB.blobstart));
        santa.PossessByPlayer(chosen_one.key);
        var A = Dm.@new<datum_antagonist_santa>();
        await santa.mind.add_antag_datum(A);
        return null;
    }
}
