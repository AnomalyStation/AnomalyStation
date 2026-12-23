using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_OrionGame;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/OrionGame.jsx: The Orion Trail's screens: the title,
// the instructions, the journey (the location or event with its response buttons, and the adventure status: the settlers with their
// mood faces and kill buttons, the supplies), the game over and the space port's market. The mood faces are tg's moods sheet: the
// mood states of icons/hud/screen_gen.dmi tinted with the sheet's colours (asset_cache/assets/moods.dm). Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class OrionGame
{
    // tg: OrionGame.jsx:22
    private static readonly Dictionary<string, string> ButtonIcons = new()
    {
        ["Restore Hull"] = "wrench", ["Fix Engine"] = "rocket", ["Repair Electronics"] = "server", ["Wait"] = "clock", ["Continue"] = "arrow-right",
        ["Explore Ship"] = "door-open", ["Leave the Derelict"] = "arrow-right", ["Welcome aboard."] = "user-plus", ["Where did you go?!"] = "user-minus",
        ["A good find."] = "box-open", ["Continue travels."] = "arrow-right", ["Keep Speed"] = "tachometer-alt", ["Slow Down"] = "arrow-left",
        ["Speed Past"] = "tachometer-alt", ["Go Around"] = "redo", ["Oh..."] = "circle", ["Dock"] = "dollar-sign",
    };

    // tg: OrionGame.jsx:50
    private static readonly (string Title, string Blurb)[] LocationInfo =
    {
        (Tx.pluto.Text, Tx.pluto_long_since_occupied_with_long_rang.Text),
        (Tx.asteroid_belt.Text, Tx.at_the_edge_of_the_sol_system.Text),
        (Tx.proxima_centauri.Text, Tx.the_nearest_star_system_to_sol_in.Text),
        (Tx.dead_space.Text, Tx.this_region_of_space_is_particularly_dev.Text),
        (Tx.rigel_prime.Text, Tx.rigel_prime_the_center_of_the_rigel.Text),
        (Tx.tau_ceti_beta.Text, Tx.tau_ceti_beta_has_recently_become_a.Text),
        (Tx.space_bugs.Text, Tx.you_see_some_space_bugs_out_your.Text),
        (Tx.space_outpost_beta_9.Text, Tx.you_have_come_into_range_of_the.Text),
        (Tx.orion_prime.Text, Tx.you_have_made_it_to_orion_congratulation.Text),
    };

    // tg: code/modules/asset_cache/assets/moods.dm:5  the moods sheet's colours, mood1 to mood9
    private static readonly string[] MoodColors = { "#f15d36", "#f38943", "#f38943", "#dfa65b", "#4b96c4", "#86d656", "#2eeb9a", "#2eeb9a", "#2eeb9a" };

    // tg: OrionGame.jsx:625
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        int status = (int)data.Num("gamestatus");
        UiNode screen = data.Str("eventname") == "Space Port Raid" ? Normal(c, data) : status switch
        {
            0 => Start(c, data),
            1 => Instructions(c),
            2 => Normal(c, data),
            3 => GameOver(c, data),
            4 => Market(c, data),
            _ => Start(c, data),
        };
        return c.Window(420, 535, data.Str("gamename"), new UiNode(UiKind.Box) { Key = "content", Scrollable = true }.With(screen));
    }

    // a mood face of the moods sheet (class "moods32x32 mood<n>")
    private static UiNode Mood(string key, int mood)
    {
        int index = Math.Clamp(mood, 1, MoodColors.Length);
        return new UiNode(UiKind.Box) { Key = key, DmIcon = "icons/hud/screen_gen.dmi", DmIconState = "mood" + index, Color = MoodColors[index - 1] };
    }

    private static UiNode Supply(string key, string icon, string text, string color) =>
        new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Button) { Key = key + "-button", Fluid = true, Icon = icon, Text = text, Color = color });

    private static UiNode Supplies(string food, string fuel, string hull, string electronics, string engine) =>
        new UiNode(UiKind.Stack) { Key = "supplies", Vertical = true, Fill = true, Justify = "center" }.With(
            Supply("food", "hamburger", Loc.T(Tx.food_left, food), "green"),
            Supply("fuel", "gas-pump", Loc.T(Tx.fuel_left, fuel), "olive"),
            Supply("hull", "wrench", Loc.T(Tx.hull_parts, hull), "average"),
            Supply("electronics", "server", Loc.T(Tx.electronics, electronics), "blue"),
            Supply("engine", "rocket", Loc.T(Tx.engine_parts, engine), "violet"));

    // tg: OrionGame.jsx:101
    private static UiNode AdventureStatus(TguiContext c, UiValue data)
    {
        bool lingsSuspected = data.Truthy("lings_suspected");
        bool inEvent = !string.IsNullOrEmpty(data.Str("eventname"));
        UiValue moods = data.Field("settlermoods");
        var settlers = new UiNode(UiKind.StackItem) { Key = "settlers", Grow = 1 };
        foreach (UiValue settler in data.Arr("settlers"))
        {
            string who = settler.AsStr();
            settlers.Children.Add(new UiNode(UiKind.Stack) { Key = "settler:" + who, Align = "center" }.With(
                new UiNode(UiKind.StackItem) { Key = "name", Grow = 1, Text = who },
                new UiNode(UiKind.StackItem) { Key = "kill" }.With(new UiNode(UiKind.Button)
                {
                    Key = "kill:" + who, Fluid = true, Color = "red", TextAlign = "center", Icon = "skull", Text = Tx.kill.Text, Disabled = lingsSuspected || inEvent,
                    OnClick = () => c.Act("target_kill", ("who", who)),
                }),
                new UiNode(UiKind.StackItem) { Key = "mood" }.With(Mood("mood:" + who, (int)moods.Num(who) + 1))));
        }
        return new UiNode(UiKind.Section)
        {
            Key = "adventure-status",
            Title = Tx.adventure_status.Text,
            Fill = true,
            Buttons = lingsSuspected
                ? new UiNode(UiKind.Button)
                {
                    Key = "random-kill", Fluid = true, Color = "black", TextAlign = "center", Icon = "skull", Text = Tx.random_kill.Text, Disabled = inEvent,
                    OnClick = () => c.Act("random_kill"),
                }
                : null,
        }.With(new UiNode(UiKind.Stack) { Key = "status-stack", Fill = true }.With(
            settlers,
            new UiNode(UiKind.Divider) { Key = "divider", Vertical = true },
            new UiNode(UiKind.StackItem) { Key = "supplies-item" }.With(Supplies(
                TguiFormat.JsNumber(data.Num("food")), TguiFormat.JsNumber(data.Num("fuel")), TguiFormat.JsNumber(data.Num("hull")),
                TguiFormat.JsNumber(data.Num("electronics")), TguiFormat.JsNumber(data.Num("engine"))))));
    }

    // tg: OrionGame.jsx:188
    private static UiNode Start(TguiContext c, UiValue data) =>
        new UiNode(UiKind.Section) { Key = "start", Fill = true }.With(new UiNode(UiKind.Stack) { Key = "start-stack", Vertical = true, Fill = true, Justify = "center" }.With(
            new UiNode(UiKind.StackItem) { Key = "gap1", Grow = 1 },
            new UiNode(UiKind.StackItem) { Key = "gamename", FontSize = "32px", TextAlign = "center", Text = data.Str("gamename") },
            new UiNode(UiKind.StackItem) { Key = "tagline", Grow = 1, FontSize = "15px", Color = "label", TextAlign = "center", Text = Tx.experience_the_journey_of_your_ancestors.Text },
            new UiNode(UiKind.StackItem) { Key = "begin" }.With(new UiNode(UiKind.Button) { Key = "start_game", Fluid = true, FontSize = "15px", Icon = "play", Text = Tx.begin_game.Text, OnClick = () => c.Act("start_game") }),
            new UiNode(UiKind.StackItem) { Key = "instructions" }.With(new UiNode(UiKind.Button) { Key = "instructions-button", Fluid = true, FontSize = "15px", Icon = "info", Text = Tx.instructions.Text, OnClick = () => c.Act("instructions") }),
            new UiNode(UiKind.StackItem) { Key = "gap2", Grow = 3 }));

    // tg: OrionGame.jsx:224
    private static UiNode Instructions(TguiContext c)
    {
        string[] fakeSettlers = { Tx.john.Text, Tx.william.Text, Tx.alice.Text, Tx.tom.Text };
        var example = new UiNode(UiKind.StackItem) { Key = "example-settlers", Grow = 1 };
        foreach (string settler in fakeSettlers)
        {
            example.Children.Add(new UiNode(UiKind.Stack) { Key = "settler:" + settler, Align = "center" }.With(
                new UiNode(UiKind.StackItem) { Key = "name", Grow = 1, Text = settler },
                new UiNode(UiKind.StackItem) { Key = "kill" }.With(new UiNode(UiKind.Button) { Key = "kill", Fluid = true, Color = "red", TextAlign = "center", Icon = "skull", Text = Tx.kill.Text }),
                new UiNode(UiKind.StackItem) { Key = "mood" }.With(Mood("mood", 5))));
        }
        return new UiNode(UiKind.Fragment) { Key = "instructions-screen" }.With(
            new UiNode(UiKind.Section)
            {
                Key = "objective", Color = "label", Title = Tx.objective.Text,
                Buttons = new UiNode(UiKind.Button) { Key = "back", Text = Tx.back_to_main_menu.Text, OnClick = () => c.Act("back_to_menu") },
            }.With(new UiNode(UiKind.Box)
            {
                Key = "objective-text", Wrap = true, FontSize = "11px",
                Text = Tx.in_the_2200s_the_orion_trail_was.Text,
            }),
            new UiNode(UiKind.Section) { Key = "status-example", Title = Tx.status_example.Text }.With(new UiNode(UiKind.Stack) { Key = "status-stack" }.With(
                example,
                new UiNode(UiKind.Divider) { Key = "divider", Vertical = true },
                new UiNode(UiKind.StackItem) { Key = "status-text" }.With(
                    new UiNode(UiKind.Box) { Key = "p1", Wrap = true, Text = Tx.this_is_the_status_panel_for_your.Text },
                    new UiNode(UiKind.Box) { Key = "p2", Wrap = true, Text = Tx.if_you_run_out_of_food_or.Text }))),
            new UiNode(UiKind.Section) { Key = "resources", Title = Tx.resources.Text }.With(new UiNode(UiKind.Stack) { Key = "resources-stack" }.With(
                new UiNode(UiKind.StackItem) { Key = "resources-text", Grow = 1 }.With(
                    new UiNode(UiKind.Box) { Key = "intro", Wrap = true, Text = Tx.if_you_want_to_make_it_to.Text },
                    new UiNode(UiKind.Box) { Key = "food", Wrap = true, Text = Tx.food_your_crewmembers_consume_it_more_cr.Text, Color = "lightgreen" },
                    new UiNode(UiKind.Box) { Key = "fuel", Wrap = true, Text = Tx.fuel_you_use_5u_of_fuel_with.Text, Color = "olive" },
                    new UiNode(UiKind.Box) { Key = "parts", Wrap = true, Text = Tx.parts_used_to_repair_breakdowns_nobody_l.Text, Color = "yellow" }),
                new UiNode(UiKind.Divider) { Key = "divider", Vertical = true },
                new UiNode(UiKind.StackItem) { Key = "supplies-item" }.With(Supplies("80", "60", "1", "1", "1")))));
    }

    // tg's response buttons are inline blocks 16em wide in the location stack, centred by its textAlign: a row centring its one item
    private static UiNode Centred(string key, UiNode button) =>
        new UiNode(UiKind.Stack) { Key = key, Justify = "center" }.With(new UiNode(UiKind.StackItem) { Key = key + "-item" }.With(button));

    // tg: OrionGame.jsx:334
    private static UiNode Normal(TguiContext c, UiValue data)
    {
        string eventName = data.Str("eventname");
        string eventText = data.Str("eventtext");
        int turns = (int)data.Num("turns");
        (string Title, string Blurb) location = turns >= 1 && turns <= LocationInfo.Length ? LocationInfo[turns - 1] : ("", "");
        var buttons = new UiNode(UiKind.StackItem) { Key = "buttons" };
        IReadOnlyList<UiValue> eventButtons = data.Arr("buttons");
        if (data.Field("buttons") is { IsNull: false })
        {
            foreach (UiValue button in eventButtons)
            {
                string name = button.AsStr();
                buttons.Children.Add(Centred("response:" + name, new UiNode(UiKind.Button)
                {
                    Key = name, Width = "16em", Icon = ButtonIcons.GetValueOrDefault(name), Text = name, OnClick = () => c.Act(name),
                }));
            }
        }
        else
            buttons.Children.Add(Centred("response:continue", new UiNode(UiKind.Button) { Key = "continue", Width = "16em", Icon = "arrow-right", Text = Tx.@continue.Text, OnClick = () => c.Act("continue") }));
        return new UiNode(UiKind.Stack) { Key = "normal", Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "location-item", Grow = 1 }.With(new UiNode(UiKind.Section) { Key = "location", Title = !string.IsNullOrEmpty(eventName) ? Tx.@event.Text : Tx.location.Text, Fill = true }.With(
                new UiNode(UiKind.Stack) { Key = "location-stack", Fill = true, TextAlign = "center", Vertical = true }.With(
                    new UiNode(UiKind.StackItem) { Key = "text", Grow = 1 }.With(
                        new UiNode(UiKind.Box) { Key = "title", Bold = true, FontSize = "15px", TextAlign = "center", Wrap = true, Text = !string.IsNullOrEmpty(eventName) ? eventName : location.Title },
                        new UiNode(UiKind.Box) { Key = "blurb", FontSize = "15px", TextAlign = "center", Wrap = true, Text = !string.IsNullOrEmpty(eventText) ? eventText : location.Blurb }),
                    buttons))),
            new UiNode(UiKind.StackItem) { Key = "status-item" }.With(AdventureStatus(c, data)));
    }

    // tg: OrionGame.jsx:405
    private static UiNode GameOver(TguiContext c, UiValue data) =>
        new UiNode(UiKind.Section) { Key = "gameover", Fill = true }.With(new UiNode(UiKind.Stack) { Key = "gameover-stack", Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "gap1", Grow = 1 },
            new UiNode(UiKind.StackItem) { Key = "title", Color = "red", FontSize = "32px", TextAlign = "center", Text = Tx.game_over.Text },
            new UiNode(UiKind.StackItem) { Key = "reason", Wrap = true, Grow = 1, FontSize = "15px", Color = "label", TextAlign = "center", Text = data.Str("reason") },
            new UiNode(UiKind.StackItem) { Key = "menu" }.With(new UiNode(UiKind.Button) { Key = "back_to_menu", Fluid = true, FontSize = "15px", Icon = "arrow-left", Text = Tx.main_menu.Text, OnClick = () => c.Act("back_to_menu") }),
            new UiNode(UiKind.StackItem) { Key = "gap2", Grow = 3 }));

    private static UiNode MarketButton(TguiContext c, string key, string icon, string text, string color, string action, params (string Key, object Value)[] parameters) =>
        new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Button) { Key = key + "-button", Fluid = true, Icon = icon, Text = text, Color = color, OnClick = () => c.Act(action, parameters) });

    // tg: OrionGame.jsx:436
    private static UiNode Market(TguiContext c, UiValue data)
    {
        bool raided = data.Truthy("spaceport_raided");
        int turns = (int)data.Num("turns");
        var stack = new UiNode(UiKind.Stack) { Key = "market-stack", Fill = true, TextAlign = "center", Vertical = true }.With(
            new UiNode(UiKind.StackItem) { Key = "welcome", Grow = 1 }.With(
                new UiNode(UiKind.Box) { Key = "port", Bold = true, FontSize = "15px", Text = turns == 4 ? Tx.tau_ceti_beta.Text : Tx.small_space_port.Text },
                raided
                    ? new UiNode(UiKind.Box) { Key = "raided", Wrap = true, FontSize = "14px", Color = "red", Text = Tx.you_are_lucky_to_have_escaped_with.Text }
                    : new UiNode(UiKind.Box) { Key = "hello", Wrap = true, FontSize = "14px", Text = Tx.hello_pioneer_we_have_supplies_for_you.Text }));
        if (raided)
        {
            stack.Children.Add(new UiNode(UiKind.StackItem) { Key = "security", Wrap = true, Text = Tx.the_port_is_under_high_security_any.Text });
            stack.Children.Add(new UiNode(UiKind.StackItem) { Key = "gap", Grow = 1 });
        }
        else
        {
            stack.Children.Add(new UiNode(UiKind.StackItem) { Key = "general", Text = Tx.general_markets.Text });
            stack.Children.Add(new UiNode(UiKind.StackItem) { Key = "markets" }.With(new UiNode(UiKind.Stack) { Key = "columns", Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "left", Grow = 1 }.With(new UiNode(UiKind.Stack) { Key = "left-stack", Vertical = true }.With(
                    MarketButton(c, "food-to-fuel", "gas-pump", Tx.n5_food_5_fuel.Text, "green", "trade", ("what", 2)),
                    new UiNode(UiKind.Divider) { Key = "divider" },
                    new UiNode(UiKind.StackItem) { Key = "hangar", Text = Tx.port_hangar_bay.Text },
                    MarketButton(c, "hull", "wrench", Tx.n5_fuel_for_hull_plates.Text, "average", "buyparts", ("part", 2)),
                    MarketButton(c, "electronics", "server", Tx.n5_fuel_for_electronics.Text, "blue", "buyparts", ("part", 3)),
                    MarketButton(c, "engine", "rocket", Tx.n5_fuel_for_engine_parts.Text, "violet", "buyparts", ("part", 1)))),
                new UiNode(UiKind.StackItem) { Key = "right", Grow = 1 }.With(new UiNode(UiKind.Stack) { Key = "right-stack", Vertical = true }.With(
                    MarketButton(c, "fuel-to-food", "hamburger", Tx.n5_fuel_5_food.Text, "olive", "trade", ("what", 1)),
                    new UiNode(UiKind.Divider) { Key = "divider" },
                    new UiNode(UiKind.StackItem) { Key = "bar", Text = Tx.port_bar.Text },
                    MarketButton(c, "buycrew", "user-plus", Tx.n10_food_10_fuel_for_crew.Text, "white", "buycrew"),
                    MarketButton(c, "sellcrew", "user-minus", Tx.crew_for_7_food_7_fuel.Text, "black", "sellcrew"),
                    MarketButton(c, "oddcrew", "meteor", Tx.odd_crew_same_price.Text, "purple", "buycrew", ("odd", 1)))))));
        }
        return new UiNode(UiKind.Stack) { Key = "market", Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "market-item", Grow = 1 }.With(new UiNode(UiKind.Section)
            {
                Key = "market-section", Title = Tx.market.Text, Fill = true,
                Buttons = new UiNode(UiKind.Fragment) { Key = "market-buttons" }.With(
                    new UiNode(UiKind.Button) { Key = "raid", Text = Tx.raid.Text, Icon = "skull", Color = "black", Disabled = raided, OnClick = () => c.Act("raid_spaceport") },
                    new UiNode(UiKind.Button) { Key = "leave", Text = Tx.leave.Text, Icon = "arrow-right", OnClick = () => c.Act("leave_spaceport") }),
            }.With(stack)),
            new UiNode(UiKind.StackItem) { Key = "status-item" }.With(AdventureStatus(c, data)));
    }
}
