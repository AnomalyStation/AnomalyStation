// Translated from tgstation (snapshot 1d99bd7f): code/modules/cards/deck/wizoff.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_cards_deck_wizoff;

namespace Anomaly.Core.Tg;

// The whole file (syndicate G3d, D316).

//It's Wiz-Off, the wizard themed card game! It's modular too, in case you might want to make it Syndie, Sec and Clown themed or something stupid like that.
// tg: code/modules/cards/deck/wizoff.dm:2
public partial class obj_item_toy_cards_deck_wizoff : obj_item_toy_cards_deck
{
    // tg: code/modules/cards/deck/wizoff.dm:9
    public override void initialize_cards()
    {
        object card_list = strings("wizoff.json", "wizard");
        initial_cards.Add(Dm.@new<datum_deck_card_of_type>(typeof(obj_item_toy_singlecard_wizoff_ruleset))); // ruleset should be the top card
        foreach (object card in Dm.each(card_list))
            initial_cards.Add(card);
    }
}

// tg: code/modules/cards/deck/wizoff.dm:15
public partial class obj_item_toy_singlecard_wizoff_ruleset : obj_item_toy_singlecard
{
    // tg: code/modules/cards/deck/wizoff.dm:22
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        DmList dot = await base.examine(user, __extra) as DmList;
        dot.Add(span_notice(I18n.T(Tx.remember_the_rules_of_wiz_off)));
        dot.Add(span_info(I18n.T(Tx.each_player_draws_5_cards)));
        dot.Add(span_info(I18n.T(Tx.there_are_five_rounds_each_round_a)));
        dot.Add(span_info(I18n.T(Tx.defensive_beats_offensive)));
        dot.Add(span_info(I18n.T(Tx.offensive_beats_utility)));
        dot.Add(span_info(I18n.T(Tx.utility_beats_defensive)));
        dot.Add(span_info(I18n.T(Tx.if_both_players_play_the_same_type)));
        dot.Add(span_info(I18n.T(Tx.the_player_who_wins_the_most_of)));
        dot.Add(span_notice(I18n.T(Tx.now_get_ready_to_battle_for_the)));
        return dot;
    }
}
