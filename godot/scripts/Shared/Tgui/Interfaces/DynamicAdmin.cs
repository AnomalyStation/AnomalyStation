using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_DynamicAdmin;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/DynamicAdmin.tsx (syndicate package A3, D316): the Dynamic
// panel, from /datum/dynamic_panel's ui_data (dynamic_admin.dm:29): the status (the tier, the ruleset counts, the start times, the
// cooldowns and chances), the rulesets (queued, active, every tg ruleset with its queue or execute and disable buttons, the search) and the
// config. Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class DynamicAdmin
{
    // tg: DynamicAdmin.tsx:75 formatTime: deciseconds as "Hh Mm Ss", or "never" when negative
    internal static string FormatTime(double seconds)
    {
        seconds /= 10;
        if (seconds < 0)
            return "never";
        double hours = Math.Floor(seconds / 3600);
        double minutes = Math.Floor((seconds % 3600) / 60);
        double secs = Math.Round(seconds % 60, MidpointRounding.AwayFromZero);
        return string.Create(CultureInfo.InvariantCulture, $"{hours}h {minutes}m {secs}s");
    }

    // tg: DynamicAdmin.tsx:88 getPlayerString
    internal static string PlayerString(IReadOnlyList<UiValue> players)
    {
        if (players.Count == 0)
            return Tx.no_one.Text;
        if (players.Count == 1)
            return players[0].Str("key");
        if (players.Count == 2)
            return Loc.T(Tx.and, players[0].Str("key"), players[1].Str("key"));
        string playerString = "";
        for (int i = 0; i < players.Count; i++)
        {
            playerString += players[i].Str("key");
            if (i < players.Count - 1)
                playerString += ", ";
            if (i == players.Count - 2)
                playerString += "and ";
        }
        return playerString;
    }

    // tg: DynamicAdmin.tsx:108 readableRulesesetCategory: underlines to spaces, every word capitalized
    internal static string ReadableCategory(string category)
        => string.Join(" ", category.Replace('_', ' ').Split(' ').Select(word => word.Length == 0 ? word : char.ToUpperInvariant(word[0]) + word[1..]));

    private static UiNode Item(string label, params UiNode[] content) => new UiNode(UiKind.LabeledItem) { Key = label, Label = label }.With(content);

    private static UiNode Flex(string key, params UiNode[] items)
        => new UiNode(UiKind.Stack) { Key = key }.With(items.Where(i => i != null).Select((i, n) => new UiNode(UiKind.StackItem) { Key = key + ":" + n }.With(i)));

    // tg: DynamicAdmin.tsx:117 StatusPanel
    private static UiNode StatusPanel(TguiContext c)
    {
        UiValue data = c.Data;
        UiValue currentTier = data.Get("current_tier");
        bool roundstarted = data.Truthy("roundstarted");
        if (currentTier == null || currentTier.Kind == UiValueKind.Null)
        {
            return new UiNode(UiKind.LabeledList) { Key = "status" }.With(Item(Tx.current_tier.Text,
                new UiNode(UiKind.Button) { Key = "set_tier", Text = Tx.click_to_set.Text, OnClick = () => c.Act("set_tier") }));
        }

        var list = new UiNode(UiKind.LabeledList) { Key = "status" };
        list.With(Item(Tx.current_tier.Text,
            Flex("tier",
                new UiNode(UiKind.Box) { Key = "tier", Text = currentTier.Num("number").ToString(CultureInfo.InvariantCulture) + " (" + currentTier.Str("name") + ")" },
                roundstarted ? null : new UiNode(UiKind.Button) { Key = "change_tier", Text = "(Change)", OnClick = () => c.Act("set_tier") })));
        foreach (KeyValuePair<string, UiValue> entry in data.Obj("ruleset_count"))
        {
            string name = entry.Key;
            double count = entry.Value.AsNum();
            bool editable = name != "roundstart" || !roundstarted;
            list.With(Item(Loc.T(Tx.ruleset_count, ReadableCategory(name)), Flex("count:" + name,
                new UiNode(UiKind.Box) { Key = "count", Text = count.ToString(CultureInfo.InvariantCulture) },
                editable ? new UiNode(UiKind.Button)
                {
                    Key = "add:" + name, Icon = "plus", Tooltip = Tx.add_one_max_ruleset_of_this_type.Text,
                    OnClick = () => c.Act("add_ruleset_category_count", ("ruleset_category", name)),
                } : null,
                editable ? new UiNode(UiKind.Button)
                {
                    Key = "zero:" + name, Icon = "times", Disabled = count == 0, Tooltip = Tx.set_max_ruleset_of_this_type_to.Text,
                    OnClick = () => c.Act("set_ruleset_category_count", ("ruleset_category", name), ("ruleset_count", 0)),
                } : null)));
        }
        MidroundRows(c, list, Tx.light.Text, "lights", "light_start_now", "light_midround_chance", "max_light_chance", "light_chance_maxxed");
        MidroundRows(c, list, Tx.heavy.Text, "heavies", "heavy_start_now", "heavy_midround_chance", "max_heavy_chance", "heavy_chance_maxxed");

        double untilLatejoins = data.Num("time_until_latejoins");
        if (untilLatejoins > 0)
        {
            list.With(Item(Tx.latejoin_start.Text, Flex("latejoin_start",
                new UiNode(UiKind.Box) { Key = "time", Text = FormatTime(untilLatejoins) },
                new UiNode(UiKind.Button) { Key = "latejoin_start_now", Text = Tx.start_now.Text, OnClick = () => c.Act("latejoin_start_now") })));
        }
        else
        {
            double nextLatejoin = data.Num("time_until_next_latejoin");
            list.With(Item(Tx.latejoin_cooldown.Text, Flex("latejoin_cooldown",
                new UiNode(UiKind.Box) { Key = "time", Text = nextLatejoin != 0 ? FormatTime(nextLatejoin) : Tx.next_latejoin.Text },
                new UiNode(UiKind.Button) { Key = "reset_latejoin_cooldown", Text = Tx.reset_cooldown.Text, Disabled = nextLatejoin <= 0, OnClick = () => c.Act("reset_latejoin_cooldown") })));
            list.With(Item(Tx.latejoin_chance.Text, Flex("latejoin_chance",
                new UiNode(UiKind.Box)
                {
                    Key = "chance", Underline = true,
                    Text = Loc.T(Tx.failed_attempts, Num(data.Num("latejoin_chance")), Num(data.Num("failed_latejoins"))),
                    Tooltip = Tx.chance_the_next_person_who_joins_the.Text,
                },
                new UiNode(UiKind.Button) { Key = "max_latejoin_chance", Text = data.Truthy("latejoin_chance_maxxed") ? Tx.reset.Text : Tx.set_to_100.Text, OnClick = () => c.Act("max_latejoin_chance") })));
        }
        return list;
    }

    private static string Num(double value) => value.ToString(CultureInfo.InvariantCulture);

    // tg: DynamicAdmin.tsx:207-308 the light and heavy midround rows (the same JSX twice)
    private static void MidroundRows(TguiContext c, UiNode list, string kind, string until, string startNow, string chanceKey, string maxAction, string maxxed)
    {
        UiValue data = c.Data;
        double untilStart = data.Num("time_until_" + until);
        if (untilStart > 0)
        {
            list.With(Item(Loc.T(Tx.midround_start, kind), Flex(until + "_start",
                new UiNode(UiKind.Box) { Key = "time", Text = FormatTime(untilStart) },
                new UiNode(UiKind.Button) { Key = startNow, Text = Tx.start_now.Text, OnClick = () => c.Act(startNow) })));
            return;
        }
        double nextMidround = data.Num("time_until_next_midround");
        list.With(Item(Loc.T(Tx.midround_cooldown, kind), Flex(until + "_cooldown",
            new UiNode(UiKind.Box) { Key = "time", Text = nextMidround > 0 ? FormatTime(nextMidround) : Loc.T(Tx.next_dynamic_tick, FormatTime(data.Num("next_dynamic_tick"))) },
            new UiNode(UiKind.Button) { Key = "reset_midround_cooldown", Text = Tx.reset_cooldown.Text, Disabled = nextMidround <= 0, OnClick = () => c.Act("reset_midround_cooldown") })));
        list.With(Item(Loc.T(Tx.midround_chance, kind), Flex(until + "_chance",
            new UiNode(UiKind.Box)
            {
                Key = "chance", Underline = true, Text = Num(data.Num(chanceKey)) + "%",
                Tooltip = Loc.T(Tx.chance_of_a_midround_ruleset_being_selec, kind.ToLowerInvariant()),
            },
            new UiNode(UiKind.Button) { Key = maxAction, Text = data.Truthy(maxxed) ? Tx.reset.Text : Tx.set_to_100.Text, OnClick = () => c.Act(maxAction) })));
    }

    // tg: DynamicAdmin.tsx:400 ConfigPanel: reports the entire config
    private static UiNode ConfigPanel(TguiContext c)
    {
        IReadOnlyList<KeyValuePair<string, UiValue>> config = c.Data.Obj("full_config");
        if (config.Count == 0)
            return new UiNode(UiKind.NoticeBox) { Key = "no_config", Text = Tx.no_config_loaded_refer_to_repo_defaults.Text };
        string shown = c.UseState("shownConfig", config[0].Key);
        UiValue shownConfig = config.FirstOrDefault(e => e.Key == shown).Value ?? config[0].Value;
        var entries = new UiNode(UiKind.LabeledList) { Key = "entries" };
        foreach (KeyValuePair<string, UiValue> entry in shownConfig.Fields)
            entries.With(Item(entry.Key, new UiNode(UiKind.Box) { Key = "value", Wrap = true, Text = entry.Value.ToJson() }));
        return new UiNode(UiKind.Stack) { Key = "config", Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "notice" }.With(new UiNode(UiKind.NoticeBox)
            {
                Text = Tx.this_is_the_current_config_read_by.Text,
            }),
            new UiNode(UiKind.StackItem) { Key = "pick" }.With(new UiNode(UiKind.Dropdown)
            {
                Key = "shown", Options = config.Select(e => e.Key).ToArray(), TextValue = shown, OnSelected = key => c.SetState("shownConfig", key),
            }),
            new UiNode(UiKind.StackItem) { Key = "values", Height = "180px" }.With(new UiNode(UiKind.Section) { Fill = true, Scrollable = true }.With(entries)));
    }

    // tg: DynamicAdmin.tsx:460 RulesetsPanel: the queued and active rulesets and every ruleset to queue or execute
    private static UiNode RulesetsPanel(TguiContext c)
    {
        UiValue data = c.Data;
        IReadOnlyList<KeyValuePair<string, UiValue>> allRulesets = data.Obj("all_rulesets");
        bool roundstarted = data.Truthy("roundstarted");
        bool anyDisabled = allRulesets.Any(e => e.Value.Items.Any(r => r.Truthy("admin_disabled")));
        bool allDisabled = allRulesets.All(e => e.Value.Items.All(r => r.Truthy("admin_disabled")));
        string searchText = c.UseState("searchText", "");
        Func<UiValue, bool> searchFilter = TguiFormat.CreateSearch<UiValue>(searchText, ruleset => ruleset.Str("name"));

        IReadOnlyList<UiValue> queued = data.Arr("queued_rulesets");
        var queuedStack = new UiNode(UiKind.Stack) { Key = "queued", Vertical = true };
        if (queued.Count == 0)
            queuedStack.With(new UiNode(UiKind.StackItem) { Key = "none", Grow = 1 }.With(new UiNode(UiKind.NoticeBox) { TextAlign = "center", Text = Tx.no_rulesets_queued.Text }));
        foreach (UiValue ruleset in queued)
        {
            double index = ruleset.Num("index");
            queuedStack.With(new UiNode(UiKind.StackItem) { Key = "queued:" + Num(index) }.With(Flex("row",
                new UiNode(UiKind.Button) { Key = "remove", Icon = "times", Tooltip = Tx.remove_from_queue.Text, OnClick = () => c.Act("remove_queued_ruleset", ("ruleset_index", index)) },
                new UiNode(UiKind.Box) { Key = "name", Text = ruleset.Str("name") + " (" + ruleset.Str("id") + ")" })));
        }

        IReadOnlyList<UiValue> active = data.Arr("active_rulesets");
        var activeStack = new UiNode(UiKind.Stack) { Key = "active", Vertical = true };
        if (active.Count == 0)
            activeStack.With(new UiNode(UiKind.StackItem) { Key = "none", Grow = 1 }.With(new UiNode(UiKind.NoticeBox) { TextAlign = "center", Text = Tx.no_rulesets_active.Text }));
        foreach (UiValue ruleset in active)
        {
            double index = ruleset.Num("index");
            bool hidden = ruleset.Truthy("hidden");
            activeStack.With(new UiNode(UiKind.StackItem) { Key = "active:" + Num(index) }.With(
                Flex("row",
                    // tg's line-through for a hidden ruleset is drawn as a dimmed name (the kit has no strike-through)
                    new UiNode(UiKind.Box) { Key = "name", Text = ruleset.Str("name") + " (" + ruleset.Str("id") + ")", Opacity = hidden ? 0.5 : null },
                    new UiNode(UiKind.Button)
                    {
                        Key = "hide", Checkbox = hidden, Icon = "times", Tooltip = Tx.if_checked_this_ruleset_will_not_show.Text,
                        OnClick = () => c.Act("hide_ruleset", ("ruleset_index", index)),
                    }),
                new UiNode(UiKind.Box) { Key = "selected", Text = Loc.T(Tx.selected, PlayerString(ruleset.Arr("selected_players"))) }));
        }

        var columns = new UiNode(UiKind.Stack) { Key = "columns" };
        foreach (KeyValuePair<string, UiValue> entry in allRulesets)
        {
            string category = entry.Key;
            bool queueable = category is "roundstart" or "latejoin";
            bool locked = category == "roundstart" && roundstarted;
            var column = new UiNode(UiKind.Stack) { Key = "list", Vertical = true }.With(
                new UiNode(UiKind.StackItem) { Key = "title", Align = "center" }.With(new UiNode(UiKind.Box) { Bold = true, Text = ReadableCategory(category) }));
            foreach (UiValue ruleset in entry.Value.Items.Where(searchFilter).OrderBy(r => r.Str("name"), StringComparer.Ordinal))
            {
                string typepath = ruleset.Str("typepath");
                bool disabled = ruleset.Truthy("admin_disabled");
                column.With(new UiNode(UiKind.StackItem) { Key = "ruleset:" + ruleset.Str("id") }.With(Flex("row",
                    queueable
                        ? new UiNode(UiKind.Button)
                        {
                            Key = "queue", Icon = "plus", Tooltip = locked ? Tx.round_already_started.Text : Tx.add_to_queue.Text, Disabled = locked,
                            OnClick = () => c.Act("add_queued_ruleset", ("ruleset_type", typepath)),
                        }
                        : new UiNode(UiKind.Button)
                        {
                            Key = "execute", Icon = "play", Tooltip = Tx.execute_this_ruleset.Text,
                            OnClick = () => c.Act("execute_ruleset", ("ruleset_type", typepath)),
                        },
                    locked ? null : new UiNode(UiKind.Button)
                    {
                        Key = "disable", Checkbox = disabled, Color = disabled ? "bad" : "grey", Tooltip = Tx.if_checked_this_ruleset_will_never_run.Text,
                        OnClick = () => c.Act("disable_ruleset", ("ruleset_type", typepath)),
                    },
                    new UiNode(UiKind.Box) { Key = "name", Underline = true, Text = ruleset.Str("name"), Tooltip = Loc.T(Tx.id, ruleset.Str("id")) })));
            }
            columns.With(new UiNode(UiKind.StackItem) { Key = "category:" + category, Grow = 1 }.With(column));
        }

        return new UiNode(UiKind.Stack) { Key = "rulesets", Vertical = true, Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "queued" }.With(new UiNode(UiKind.Section) { Title = Tx.queued_rulesets.Text }.With(queuedStack)),
            new UiNode(UiKind.Divider) { Key = "divider1" },
            new UiNode(UiKind.StackItem) { Key = "active" }.With(new UiNode(UiKind.Section) { Title = Tx.active_rulesets.Text }.With(activeStack)),
            new UiNode(UiKind.Divider) { Key = "divider2" },
            new UiNode(UiKind.StackItem) { Key = "available", Height = "330px" }.With(new UiNode(UiKind.Section)
            {
                Title = Tx.available_rulesets.Text, Fill = true, Scrollable = true,
                Buttons = new UiNode(UiKind.Fragment).With(
                    new UiNode(UiKind.Input) { Key = "search", Tooltip = Tx.search_for_ruleset.Text, TextValue = searchText, OnInput = value => c.SetState("searchText", value) },
                    new UiNode(UiKind.Button) { Key = "disable_all", Text = Tx.disable_all.Text, Disabled = allDisabled, OnClick = () => c.Act("disable_all") },
                    new UiNode(UiKind.Button) { Key = "enable_all", Text = Tx.enable_all.Text, Disabled = !anyDisabled, OnClick = () => c.Act("enable_all") }),
            }.With(columns)));
    }

    // tg: DynamicAdmin.tsx:665 DynamicAdmin: the Status, Rulesets and Config tabs (Config only with a loaded config)
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        string[] tabs = new[] { "Status", "Rulesets", "Config" }.Where(tab => tab != "Config" || data.Truthy("config_even_enabled")).ToArray();
        string currentTab = c.UseState("tab", tabs[0]);
        UiNode shown = currentTab switch
        {
            "Config" => ConfigPanel(c),
            "Rulesets" => RulesetsPanel(c),
            _ => StatusPanel(c),
        };
        bool wide = currentTab == "Rulesets";
        return c.Window(wide ? 800 : 500, wide ? 600 : 400, Tx.dynamic_admin_panel.Text,
            new UiNode(UiKind.Section)
            {
                Key = "panel", Title = " ", Height = "100%", Width = "100%",
                Buttons = new UiNode(UiKind.Fragment).With(
                    new UiNode(UiKind.Button)
                    {
                        Key = "antag_events", Text = Tx.antag_events.Text, Checkbox = data.Truthy("antag_events_enabled"),
                        Tooltip = Tx.if_checked_random_events_that_spawn_anta.Text, OnClick = () => c.Act("toggle_antag_events"),
                    },
                    new UiNode(UiKind.Button) { Key = "vv", Text = Tx.vv.Text, Tooltip = Tx.opens_the_dynamic_subsystem_vv_panel.Text, OnClick = () => c.Act("dynamic_vv") }),
            }.With(
                new UiNode(UiKind.Tabs) { Key = "tabs" }.With(tabs.Select(tab => new UiNode(UiKind.Tab)
                {
                    Key = "tab:" + tab, Text = tab, Selected = currentTab == tab, OnClick = () => c.SetState("tab", tab),
                })),
                shown));
    }
}
