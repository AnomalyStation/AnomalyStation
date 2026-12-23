using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_SlotMachine;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/SlotMachine.tsx: the slot machine's banner (its pages
// turned every five seconds, the winning text while a prize shows), the five reels of three symbols that roll while the machine
// spins and stop on the server's result, the jackpot and trap symbols, the balance with its Refund button and the Spin button.
// The symbols are drawn from tg's .dmi files by their icon and state (DV664); the banner's blinking cost is drawn bold. Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class SlotMachine
{
    // tg: SlotMachine.tsx:162
    private static readonly string[] BannerTexts =
    {
        Tx.spin_spin.Text, Tx.warmed_up.Text, Tx.hot_slots.Text, Tx.spin_win.Text, Tx.believe_it.Text, Tx.zero_2_hero.Text, Tx.just_one_more.Text, Tx.spin_of_fate.Text,
        Tx.bonus_time.Text, Tx.born_to_spin.Text, Tx.nice_spin.Text, Tx.no_spin_no_win.Text, Tx.bet_forget.Text, Tx.honk_4_luck.Text, Tx.debt_4_life.Text, Tx.spingularity.Text,
        Tx.spin_city.Text, Tx.burn_earn.Text, Tx.jackpot_soon.Text, Tx.win_the_day.Text, Tx.fortune_calls.Text, Tx.instant_gold.Text, Tx.dream_bigger.Text, Tx.winners_only.Text,
        Tx.spin_is_life.Text, Tx.big_one_soon.Text, Tx.lucky_spin.Text, Tx.cash_out_no.Text,
    };

    // tg: SlotMachine.tsx:193
    private static readonly string[] WinningTexts = { null, Tx.free_spins.Text, Tx.prize.Text, Tx.big_prize.Text, Tx.jackpot.Text };

    // tg: SlotMachine.tsx:153  getBannerPages: title, only a few credits, prize money, title, jackpot, stats
    private const int BannerPages = 6;

    // the strip's symbols change this often while a reel spins (SlotMachine.scss's strip animation)
    private const double RollSeconds = 0.1;

    private static string PluralS(double amount) => amount == 1 ? "" : "s";

    // tg: SlotMachine.tsx:51
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        var symbols = new Dictionary<string, UiValue>();
        foreach (UiValue symbol in data.Arr("symbols"))
            symbols[symbol.Str("id")] = symbol;
        bool spinning = data.Num("working") == 1;
        double cost = data.Num("cost");
        double balance = data.Num("balance");
        symbols.TryGetValue(data.Str("jackpot_id"), out UiValue jackpotSymbol);
        UiValue trapSymbol = null;
        if (!string.IsNullOrEmpty(data.Str("trap_id")))
            symbols.TryGetValue(data.Str("trap_id"), out trapSymbol);

        var reels = new UiNode(UiKind.Stack) { Key = "reels", Justify = "center" };
        IReadOnlyList<UiValue> reelData = data.Arr("reels");
        for (int i = 0; i < reelData.Count; i++)
            reels.Children.Add(new UiNode(UiKind.StackItem) { Key = "reel:" + i }.With(IconStrip(c, i, data.Arr("symbols"), symbols, reelData[i].Arr("symbols"), spinning)));

        var jackpot = new UiNode(UiKind.Section) { Key = "jackpot", Fill = true, Align = "center" }.With(
            new UiNode(UiKind.Box) { Key = "jackpot-label", TextAlign = "center", Color = "good", Bold = true, Text = Tx.jackpot_2.Text });
        if (jackpotSymbol != null)
            jackpot.Children.Add(SymbolBox("jackpot-symbol", jackpotSymbol));
        if (trapSymbol != null)
        {
            jackpot.Children.Add(new UiNode(UiKind.Box) { Key = "trap-label", Color = "bad", Bold = true, Text = Tx.trap.Text });
            jackpot.Children.Add(SymbolBox("trap-symbol", trapSymbol));
        }

        return c.Window(300, 445, null,
            Banner(c, data),
            new UiNode(UiKind.Section) { Key = "reels-section" }.With(reels),
            new UiNode(UiKind.Stack) { Key = "bottom", Vertical = true, Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "jackpot-item" }.With(jackpot),
                new UiNode(UiKind.StackItem) { Key = "controls", Grow = 1 }.With(new UiNode(UiKind.Stack) { Key = "controls-row", Align = "stretch" }.With(
                    new UiNode(UiKind.StackItem) { Key = "balance-item", Grow = 1 }.With(new UiNode(UiKind.Section)
                    {
                        Key = "balance", Fill = true, Title = Tx.balance.Text,
                        Buttons = new UiNode(UiKind.Button) { Key = "refund", Text = Tx.refund.Text, Disabled = balance <= 0, OnClick = () => c.Act("payout") },
                    }.With(new UiNode(UiKind.Box) { Key = "balance-value", TextAlign = "center", FontSize = 2, Text = Loc.T(Tx.cr, TguiFormat.FormatMoney(balance)) })),
                    new UiNode(UiKind.StackItem) { Key = "spin-item", Grow = 1 }.With(new UiNode(UiKind.Section) { Key = "spin-section", Fill = true }.With(
                        new UiNode(UiKind.Button)
                        {
                            Key = "spin", Fluid = true, TextAlign = "center", FontSize = 3, Color = "green", Text = Tx.spin.Text,
                            Disabled = spinning || balance < cost, OnClick = () => c.Act("spin"),
                        }))))));
    }

    private static UiNode SymbolBox(string key, UiValue symbol) =>
        new UiNode(UiKind.Box) { Key = key, DmIcon = symbol.Str("icon"), DmIconState = symbol.Str("icon_state"), Size = 1 };

    // tg: SlotMachine.tsx:201
    private static UiNode Banner(TguiContext c, UiValue data)
    {
        string winningText = (int)data.Num("winning") is int w && w >= 0 && w < WinningTexts.Length ? WinningTexts[w] : null;
        if (winningText != null)
            return new UiNode(UiKind.Section) { Key = "banner-winning", Color = "good" }.With(BannerTitle(c, data, winningText));

        // useEffect's setInterval: the page turns every five seconds
        double now = c.Now;
        double start = c.UseState("banner-start", double.NaN);
        if (double.IsNaN(start))
        {
            start = now;
            c.Local.SetQuiet("banner-start", start);
        }
        int page = (int)((now - start) / 5) % BannerPages;
        c.RenderAgainAt(start + ((int)((now - start) / 5) + 1) * 5);
        UiNode content = page switch
        {
            1 => BannerOnlyFewCreds(c, data),
            2 => BannerPrizeMoney(data),
            4 => BannerJackpot(data),
            5 => BannerStats(data),
            _ => BannerTitle(c, data, null),
        };
        return new UiNode(UiKind.Section) { Key = "banner" }.With(content);
    }

    // tg: SlotMachine.tsx:232
    private static UiNode BannerTitle(TguiContext c, UiValue data, string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            double balance = data.Num("balance");
            if (balance <= 0)
                text = Tx.insert_coin.Text;
            else if (balance <= 5)
                text = Tx.one_last_spin.Text;
            else
            {
                // useRef(pickRandom(BANNER_TEXTS)): picked once for the window
                int pick = c.UseState("banner-text", -1);
                if (pick < 0)
                {
                    pick = Random.Shared.Next(BannerTexts.Length);
                    c.Local.SetQuiet("banner-text", pick);
                }
                text = BannerTexts[pick];
            }
        }
        return new UiNode(UiKind.Box) { Key = "banner-title", TextAlign = "center", FontSize = 2, Bold = true, Text = text };
    }

    // tg: SlotMachine.tsx:254
    private static UiNode BannerOnlyFewCreds(TguiContext c, UiValue data)
    {
        int variant = c.UseState("banner-variant", -1);
        if (variant < 0)
        {
            variant = Random.Shared.Next(2);
            c.Local.SetQuiet("banner-variant", variant);
        }
        double cost = data.Num("cost");
        if (variant == 1)
        {
            return new UiNode(UiKind.Box) { Key = "few-creds", TextAlign = "center" }.With(
                new UiNode(UiKind.Box) { Key = "line1", Text = Loc.T(Tx.for_only_credit, TguiFormat.JsNumber(cost), PluralS(cost)), Bold = true },
                new UiNode(UiKind.Box) { Key = "line2", FontSize = "12px", Text = Tx.you_can_fix_all_your_problems.Text });
        }
        return new UiNode(UiKind.Box) { Key = "few-creds", TextAlign = "center" }.With(
            new UiNode(UiKind.Box) { Key = "line1", Text = Loc.T(Tx.only_credit_for_a_chance, TguiFormat.JsNumber(cost), PluralS(cost)) },
            new UiNode(UiKind.Box) { Key = "line2", Text = Tx.to_win_big.Text });
    }

    // tg: SlotMachine.tsx:287
    private static UiNode BannerPrizeMoney(UiValue data)
    {
        double money = data.Num("money");
        return new UiNode(UiKind.Box) { Key = "prize-money", TextAlign = "center" }.With(
            new UiNode(UiKind.Box) { Key = "line1", Text = Tx.available_prize_money.Text },
            new UiNode(UiKind.Box) { Key = "line2", Bold = true, Text = Loc.T(Tx.credit, TguiFormat.JsNumber(money), PluralS(money)) });
    }

    // tg: SlotMachine.tsx:300
    private static UiNode BannerJackpot(UiValue data)
    {
        double total = data.Num("money") + data.Num("jackpot");
        return new UiNode(UiKind.Box) { Key = "jackpot-banner", TextAlign = "center" }.With(
            new UiNode(UiKind.Box) { Key = "line1", Text = Tx.current_jackpot.Text },
            new UiNode(UiKind.Box) { Key = "line2", Bold = true, Text = Loc.T(Tx.credit_2, TguiFormat.JsNumber(total), PluralS(total)) });
    }

    // tg: SlotMachine.tsx:313
    private static UiNode BannerStats(UiValue data)
    {
        double plays = data.Num("plays");
        double jackpots = data.Num("jackpots");
        return new UiNode(UiKind.Box) { Key = "stats", TextAlign = "center" }.With(
            new UiNode(UiKind.Box) { Key = "line1", FontSize = "13px", Text = Loc.T(Tx.so_far_people_have_spun_time, TguiFormat.JsNumber(plays), PluralS(plays)) },
            new UiNode(UiKind.Box) { Key = "line2", Text = Loc.T(Tx.and_won_jackpot, TguiFormat.JsNumber(jackpots), PluralS(jackpots)) });
    }

    // tg: SlotMachine.tsx:338  IconStrip: the reel's three visible symbols; while it spins they roll through random symbols, and it stops
    // on the symbols the server rolled (symbolsNeeded)
    private static UiNode IconStrip(TguiContext c, int reel, IReadOnlyList<UiValue> all, Dictionary<string, UiValue> symbols, IReadOnlyList<UiValue> needed, bool spinning)
    {
        var strip = new UiNode(UiKind.Stack) { Key = "strip", Vertical = true };
        for (int row = 0; row < 3; row++)
        {
            UiValue symbol = null;
            if (spinning && all.Count > 0)
            {
                int frame = (int)(c.Now / RollSeconds);
                symbol = all[(int)((uint)(frame * 7 + reel * 13 + row * 5) % (uint)all.Count)];
            }
            else if (row < needed.Count)
                symbols.TryGetValue(needed[row].AsStr(), out symbol);
            strip.Children.Add(new UiNode(UiKind.StackItem) { Key = "row:" + row }.With(
                symbol != null ? SymbolBox("symbol", symbol) : new UiNode(UiKind.Box) { Key = "empty", Width = "32px", Height = "32px" }));
        }
        if (spinning)
            c.RenderAgainAt(c.Now + RollSeconds);
        return strip;
    }
}
