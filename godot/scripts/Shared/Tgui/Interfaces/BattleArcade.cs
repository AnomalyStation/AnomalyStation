using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_BattleArcade;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/BattleArcade.tsx: the battle arcade's player stats and
// gear above one of its panels: the inn's shop and rest, the world map, the battle with the enemy's picture and the attacks, the
// campfire between fights and the game over. The pictures are tg's (icons/ui/arcade/). Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class BattleArcade
{
    // tg: BattleArcade.tsx:38
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        IReadOnlyList<UiValue> gear = data.Arr("equipped_gear");
        var stats = new UiNode(UiKind.Section) { Key = "stats", Align = "center", TextAlign = "center" }.With(
            new UiNode(UiKind.Box) { Key = "title", Text = Tx.player_stats.Text },
            new UiNode(UiKind.Box) { Key = "numbers" }.With(
                new UiNode(UiKind.Box) { Key = "hp", Text = Loc.T(Tx.hp, TguiFormat.JsNumber(data.Num("player_current_hp")), TguiFormat.JsNumber(data.Num("max_hp"))), Color = "#c91212" },
                new UiNode(UiKind.Box) { Key = "mp", Text = Loc.T(Tx.mp, TguiFormat.JsNumber(data.Num("player_current_mp")), TguiFormat.JsNumber(data.Num("max_mp"))), Color = "#0783b5" },
                new UiNode(UiKind.Box) { Key = "gold", Text = TguiFormat.JsNumber(data.Num("player_gold")) + "G", Color = "#b8c10b" }));
        if (gear.Count == 0)
            stats.Children.Add(new UiNode(UiKind.Box) { Key = "no-gear", Text = Tx.no_gear_equipped.Text });
        for (int i = 0; i < gear.Count; i++)
            stats.Children.Add(new UiNode(UiKind.Box) { Key = "gear:" + i, Text = gear[i].Str("slot") + ": " + gear[i].Str("name") });

        UiNode panel = data.Str("ui_panel") switch
        {
            "Shop" => ShopPanel(c, data),
            "World Map" => WorldMapPanel(c, data),
            "Battle" => BattlePanel(c, data),
            "Between Battle" => BetweenBattlePanel(c),
            _ => GameOverPanel(c),
        };
        return c.Window(420, 415, null, stats, panel);
    }

    private static UiNode Wide(string key, string icon, string text, Action click, string tooltip = null) =>
        new UiNode(UiKind.Button) { Key = key, Icon = icon, Width = "100%", Text = text, Tooltip = tooltip, OnClick = click };

    // tg: BattleArcade.tsx:84
    private static UiNode ShopPanel(TguiContext c, UiValue data)
    {
        double cost = data.Num("cost_of_items");
        double modifier = data.Num("unlocked_world_modifier");
        var section = new UiNode(UiKind.Section) { Key = "shop", Align = "center", TextAlign = "center" }.With(
            new UiNode(UiKind.Box) { Key = "welcome", Text = Tx.welcome_to_the_inn.Text },
            new UiNode(UiKind.Box) { Key = "shopkeeper", DmIcon = "icons/ui/arcade/shopkeeper.png", Width = "8em", Height = "8em" },
            new UiNode(UiKind.Box)
            {
                Key = "blurb",
                Text = Tx.feel_free_to_browse_our_wares_or.Text,
            });
        IReadOnlyList<UiValue> items = data.Arr("shop_items");
        for (int i = 0; i < items.Count; i++)
        {
            string item = items[i].AsStr();
            section.Children.Add(Wide("item:" + i, "shield", item + ": " + TguiFormat.JsNumber(cost * modifier) + "G", () => c.Act("buy_item", ("purchasing_item", item))));
        }
        section.Children.Add(Wide("sleep", "bed", Loc.T(Tx.rest_g, TguiFormat.JsNumber(cost / 2)), () => c.Act("sleep")));
        section.Children.Add(Wide("leave", "arrow-left", Tx.leave_inn.Text, () => c.Act("leave")));
        return section;
    }

    // tg: BattleArcade.tsx:118
    private static UiNode WorldMapPanel(TguiContext c, UiValue data)
    {
        double unlocked = data.Num("latest_unlocked_world_position");
        var section = new UiNode(UiKind.Section) { Key = "world-map", Align = "center", TextAlign = "center" }.With(
            new UiNode(UiKind.Box) { Key = "title", Text = Tx.world_map.Text, Icon = "map" },
            new UiNode(UiKind.Box) { Key = "blurb", Text = Tx.the_further_down_you_go_the_harder.Text },
            Wide("enter-inn", "house", Tx.enter_inn.Text, () => c.Act("enter_inn")));
        IReadOnlyList<UiValue> worlds = data.Arr("all_worlds");
        for (int i = 0; i < worlds.Count; i++)
        {
            string world = worlds[i].AsStr();
            UiNode button = Wide("world:" + i, "fist-raised", world, () => c.Act("start_fight", ("selected_arena", world)));
            button.Disabled = i >= unlocked;
            section.Children.Add(button);
        }
        return section;
    }

    // tg: BattleArcade.tsx:150
    private static UiNode BattlePanel(TguiContext c, UiValue data)
    {
        string enemy = data.Str("enemy_name");
        var section = new UiNode(UiKind.Section) { Key = "battle", Align = "center", TextAlign = "center" };
        string feedback = data.Str("feedback_message");
        if (!string.IsNullOrEmpty(feedback))
            section.Children.Add(new UiNode(UiKind.Box) { Key = "feedback", Text = feedback });
        section.Children.Add(new UiNode(UiKind.Box) { Key = "enemy-hp", Text = Loc.T(Tx.s_hp, enemy, TguiFormat.JsNumber(data.Num("enemy_hp")), TguiFormat.JsNumber(data.Num("enemy_max_hp"))) });
        section.Children.Add(new UiNode(UiKind.Box) { Key = "enemy-mp", Text = Loc.T(Tx.s_mp, enemy, TguiFormat.JsNumber(data.Num("enemy_mp"))) });
        section.Children.Add(new UiNode(UiKind.Box) { Key = "enemy-image", DmIcon = "icons/ui/arcade/" + data.Str("enemy_icon_id"), Width = "10em", Height = "10em" });
        IReadOnlyList<UiValue> attacks = data.Arr("attack_types");
        for (int i = 0; i < attacks.Count; i++)
        {
            string name = attacks[i].Str("name");
            section.Children.Add(Wide("attack:" + i, "fist-raised", name, () => c.Act(name), attacks[i].Str("tooltip")));
        }
        section.Children.Add(c.ButtonConfirm("flee", Wide("flee", "shoe-prints", Tx.flee_lose_half_your_gold.Text, () => c.Act("flee"))));
        return section;
    }

    // tg: BattleArcade.tsx:192
    private static UiNode BetweenBattlePanel(TguiContext c) =>
        new UiNode(UiKind.Section) { Key = "between", Align = "center", TextAlign = "center" }.With(
            new UiNode(UiKind.Box) { Key = "fireplace", DmIcon = "icons/ui/arcade/fireplace.png", Width = "10em", Height = "10em" },
            new UiNode(UiKind.Box)
            {
                Key = "blurb",
                Text = Tx.as_night_sets_you_can_choose_to.Text,
            },
            Wide("rest", "bed", Tx.attempt_to_sleep.Text, () => c.Act("continue_with_rest")),
            Wide("no-rest", "fire", Tx.leave_without_sleeping.Text, () => c.Act("continue_without_rest")),
            Wide("abandon", "shoe-prints", Tx.abandon_quest.Text, () => c.Act("abandon_quest")));

    // tg: BattleArcade.tsx:224
    private static UiNode GameOverPanel(TguiContext c) =>
        new UiNode(UiKind.Section) { Key = "game-over", Align = "center", TextAlign = "center" }.With(
            new UiNode(UiKind.Box) { Key = "title", Color = "red", FontSize = "32px", Text = Tx.game_over.Text },
            new UiNode(UiKind.Button) { Key = "restart", Fluid = true, Icon = "arrow-left", Text = Tx.main_menu.Text, OnClick = () => c.Act("restart") });
}
