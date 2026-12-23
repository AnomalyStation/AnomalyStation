using System.Collections.Generic;
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_DeathmatchLobby;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/DeathmatchLobby.tsx: a deathmatch lobby. The players with
// their loadouts and ready boxes, the observers, the host's controls (the map, its info, the modifiers' menu, the loadout's
// description), and the buttons that start the game, leave or switch between playing and observing. Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class DeathmatchLobby
{
    private static readonly string[] HostFunctions = { Tx.kick.Text, Tx.transfer_host.Text, Tx.toggle_observe.Text };

    // tg: DeathmatchLobby.tsx:62
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        bool admin = data.Truthy("admin");
        bool fullAccess = data.Truthy("host") || admin;
        bool showMenu = fullAccess && data.Truthy("mod_menu_open");
        string self = data.Str("self");
        bool allReady = data.Arr("players").All(player => player.Truthy("ready"));
        bool isObserver = data.Arr("observers").Any(observer => observer.Str("key") == self);

        var buttons = new UiNode(UiKind.StackItem) { Key = "buttons" }.With(
            new UiNode(UiKind.Button) { Key = "observe", Color = "caution", Text = isObserver ? Tx.join.Text : Tx.observe.Text, OnClick = () => c.Act("observe") },
            new UiNode(UiKind.Button) { Key = "leave", Color = "bad", Text = Tx.leave_game.Text, OnClick = () => c.Act("leave_game") },
            new UiNode(UiKind.Button) { Key = "start", Color = "good", Text = Tx.start_game.Text, Disabled = !allReady, OnClick = () => c.Act("start_game") });
        UiNode force = admin
            ? new UiNode(UiKind.Button) { Key = "force", Icon = "exclamation", Color = "caution", Text = Tx.force_start.Text, OnClick = () => c.Act("admin", ("func", "Force start")) }
            : null;

        return c.Window(560, 480, Tx.deathmatch_lobby.Text,
            showMenu ? ModSelector(c) : null,
            new UiNode(UiKind.Stack) { Key = "lobby", Fill = true, Vertical = true }.With(
                new UiNode(UiKind.StackItem) { Key = "main", Grow = 1 }.With(new UiNode(UiKind.Stack) { Key = "main-row", Fill = true }.With(
                    new UiNode(UiKind.StackItem) { Key = "players", Grow = 4 }.With(PlayerColumn(c)),
                    new UiNode(UiKind.StackItem) { Key = "host-controls", Grow = 3 }.With(HostControls(c)))),
                new UiNode(UiKind.StackItem) { Key = "bottom" }.With(new UiNode(UiKind.Section) { Key = "bottom-section" }.With(
                    new UiNode(UiKind.Stack) { Key = "bottom-row", Fill = true }.With(
                        new UiNode(UiKind.StackItem) { Key = "force-item", Grow = 1 }.With(force),
                        buttons)))));
    }

    // tg: DeathmatchLobby.tsx:119
    private static UiNode PlayerColumn(TguiContext c)
    {
        UiValue data = c.Data;
        bool host = data.Truthy("host");
        bool fullAccess = host || data.Truthy("admin");
        string self = data.Str("self");
        IReadOnlyList<UiValue> players = data.Arr("players");
        IReadOnlyList<UiValue> observers = data.Arr("observers");
        IReadOnlyList<string> loadouts = data.Arr("loadouts").Select(l => l.Text).ToList();
        bool allReady = players.All(player => player.Truthy("ready"));

        UiNode HostMenu(string key, string name) => new UiNode(UiKind.Dropdown)
        {
            Key = "menu:" + key,
            Width = "9rem",
            Options = HostFunctions,
            TextValue = name,
            OnSelected = value => c.Act("host", ("id", name), ("func", value)),
        };

        var table = new UiNode(UiKind.Table) { Key = "players-table" }.With(new UiNode(UiKind.TableRow) { Key = "header", Bold = true }.With(
            new UiNode(UiKind.TableCell) { Key = "h-icon" },
            new UiNode(UiKind.TableCell) { Key = "h-name", Text = Tx.name.Text },
            new UiNode(UiKind.TableCell) { Key = "h-loadout", Text = Tx.loadout.Text },
            new UiNode(UiKind.TableCell) { Key = "h-ready", TextAlign = "center" }.With(new UiNode(UiKind.Icon)
            {
                Key = "h-ready-icon",
                Icon = allReady ? "check-circle" : "check",
                Color = allReady ? "green" : null,
                Tooltip = allReady ? Tx.press_start.Text : Tx.players_are_preparing.Text,
            })));

        foreach (UiValue player in players)
        {
            string key = player.Str("key");
            bool isHost = player.Truthy("host");
            bool isSelf = key == self;
            bool canBoot = fullAccess && !isSelf;
            var marks = new UiNode(UiKind.TableCell) { Key = "marks:" + key, TextAlign = "center" };
            if (isHost)
                marks.With(new UiNode(UiKind.Icon) { Key = "host-icon:" + key, Icon = "star", Color = "gold", Tooltip = Tx.host.Text });
            if (!host && isSelf)
                marks.With(new UiNode(UiKind.Icon) { Key = "self-icon:" + key, Icon = "arrow-right", Color = "green", Tooltip = Tx.you.Text });
            UiNode ready = isSelf
                ? new UiNode(UiKind.Button) { Key = "ready:" + key, Checkbox = player.Truthy("ready"), OnClick = () => c.Act("ready") }
                : player.Truthy("ready") ? new UiNode(UiKind.Icon) { Key = "ready-icon:" + key, Icon = "check" } : null;
            table.With(new UiNode(UiKind.TableRow) { Key = "player:" + key, Candystripe = true }.With(
                marks,
                new UiNode(UiKind.TableCell) { Key = "name:" + key }.With(canBoot ? HostMenu(key, key) : new UiNode(UiKind.Box) { Key = "name-box:" + key, Color = "label", Text = key }),
                new UiNode(UiKind.TableCell) { Key = "loadout:" + key }.With(!isSelf
                    ? new UiNode(UiKind.Box) { Key = "loadout-box:" + key, Color = "label", Text = player.Str("loadout") }
                    : new UiNode(UiKind.Dropdown)
                    {
                        Key = "loadout-menu:" + key,
                        Width = "10rem",
                        Options = loadouts,
                        TextValue = player.Str("loadout"),
                        OnSelected = value => c.Act("change_loadout", ("player", key), ("loadout", value)),
                    }),
                new UiNode(UiKind.TableCell) { Key = "ready-cell:" + key, TextAlign = "center" }.With(ready)));
        }

        foreach (UiValue observer in observers)
        {
            string key = observer.Str("key");
            bool isHost = observer.Truthy("host");
            bool canBoot = fullAccess && key != self;
            table.With(new UiNode(UiKind.TableRow) { Key = "observer:" + key }.With(
                new UiNode(UiKind.TableCell) { Key = "o-icon:" + key }.With(new UiNode(UiKind.Icon) { Key = "o-icon-icon:" + key, Icon = isHost ? "star" : "eye", Tooltip = isHost ? "host" : null }),
                new UiNode(UiKind.TableCell) { Key = "o-name:" + key }.With(canBoot ? HostMenu("o:" + key, key) : new UiNode(UiKind.Box) { Key = "o-name-box:" + key, Bold = true, Text = key }),
                new UiNode(UiKind.TableCell) { Key = "o-state:" + key, Color = "label", Text = Tx.observing.Text }));
        }

        return new UiNode(UiKind.Section) { Key = "players-section", Fill = true, Scrollable = players.Count > 30 }.With(table);
    }

    // tg: DeathmatchLobby.tsx:276
    private static UiNode HostControls(TguiContext c)
    {
        UiValue data = c.Data;
        bool fullAccess = data.Truthy("host") || data.Truthy("admin");
        var section = new UiNode(UiKind.Section) { Key = "host-section", Fill = true, Scrollable = true }.With(
            MapInfo(c),
            new UiNode(UiKind.Divider) { Key = "d1" },
            new UiNode(UiKind.Box) { Key = "active-mods", TextAlign = "center", Color = "average", Text = data.Str("active_mods") });
        if (fullAccess)
        {
            section.With(
                new UiNode(UiKind.Divider) { Key = "d2" },
                new UiNode(UiKind.Button) { Key = "mods", TextAlign = "center", Fluid = true, Text = Tx.toggle_modifiers.Text, OnClick = () => c.Act("open_mod_menu") });
        }
        section.With(
            new UiNode(UiKind.Divider) { Key = "d3" },
            new UiNode(UiKind.NoticeBox) { Key = "loadout-title", Color = "info", TextAlign = "center", Text = Tx.loadout_description.Text },
            new UiNode(UiKind.Box) { Key = "loadout-desc", TextAlign = "center", Text = data.Str("loadoutdesc") });
        if (data.Truthy("playing"))
        {
            section.With(
                new UiNode(UiKind.Divider) { Key = "d4" },
                new UiNode(UiKind.Box) { Key = "in-progress", TextAlign = "center", Text = Tx.the_game_is_currently_in_progress_or.Text });
        }
        return section;
    }

    // tg: DeathmatchLobby.tsx:319
    private static UiNode ModSelector(TguiContext c)
    {
        var modal = new UiNode(UiKind.Modal) { Key = "mod-menu" }.With(
            new UiNode(UiKind.Button) { Key = "go-back", Fluid = true, Color = "bad", Text = Tx.go_back.Text, OnClick = () => c.Act("exit_mod_menu") });
        foreach (UiValue mod in c.Data.Arr("modifiers"))
        {
            string modpath = mod.Str("modpath");
            bool selected = mod.Truthy("selected");
            modal.With(new UiNode(UiKind.Button)
            {
                Key = "mod:" + modpath,
                Checkbox = selected,
                Tooltip = mod.Str("desc"),
                Color = selected ? "green" : "blue",
                Disabled = !selected && !mod.Truthy("selectable"),
                Text = mod.Str("name"),
                OnClick = () => c.Act("toggle_modifier", ("modpath", modpath)),
            });
        }
        return modal;
    }

    // tg: DeathmatchLobby.tsx:356
    private static UiNode MapInfo(TguiContext c)
    {
        UiValue data = c.Data;
        bool host = data.Truthy("host");
        UiValue map = data.Get("map");
        string name = map?.Str("name") ?? "";
        if (!host && name.Length == 0)
            return new UiNode(UiKind.NoticeBox) { Key = "no-map", TextAlign = "center", Text = Tx.no_map_selected.Text };

        UiNode chooser = !host
            ? new UiNode(UiKind.NoticeBox) { Key = "map-name", Color = "danger", Text = name }
            : new UiNode(UiKind.Fragment) { Key = "map-chooser" }.With(
                new UiNode(UiKind.Dropdown)
                {
                    Key = "map-menu",
                    Color = "average",
                    Fluid = true,
                    Options = data.Arr("maps").Select(m => m.Text).ToList(),
                    TextValue = name,
                    OnSelected = value => c.Act("host", ("func", "change_map"), ("map", value)),
                },
                new UiNode(UiKind.Divider) { Key = "map-divider" });
        return new UiNode(UiKind.Fragment) { Key = "map-info" }.With(
            chooser,
            new UiNode(UiKind.Box) { Key = "map-desc", Text = map.Str("desc") },
            new UiNode(UiKind.Divider) { Key = "map-divider2" },
            new UiNode(UiKind.LabeledList) { Key = "map-list" }.With(
                new UiNode(UiKind.LabeledItem) { Key = "time", Label = Tx.max_play_time.Text, Text = Loc.T(Tx.min, TguiFormat.JsNumber(map.Num("time") / 600)) },
                new UiNode(UiKind.LabeledItem) { Key = "min", Label = Tx.min_players.Text, Text = TguiFormat.JsNumber(map.Num("min_players")) },
                new UiNode(UiKind.LabeledItem) { Key = "max", Label = Tx.max_players.Text, Text = TguiFormat.JsNumber(map.Num("max_players")) },
                new UiNode(UiKind.LabeledItem) { Key = "current", Label = Tx.current_players.Text, Text = TguiFormat.JsNumber(data.Arr("players").Count) }));
    }
}
