using System.Collections.Generic;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_DeathmatchPanel;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/DeathmatchPanel.tsx: the list of the open deathmatch
// lobbies (host, map, players, join or spectate), the admin's close and view menu, and the button that opens a lobby. Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class DeathmatchPanel
{
    // tg: DeathmatchPanel.tsx:28
    public static UiNode Render(TguiContext c)
    {
        bool hosting = c.Data.Truthy("hosting");
        return c.Window(360, 400, Tx.deathmatch_lobbies.Text, new UiNode(UiKind.Stack) { Key = "panel", Fill = true, Vertical = true }.With(
            new UiNode(UiKind.StackItem) { Key = "warning" }.With(new UiNode(UiKind.NoticeBox)
            {
                Key = "warning-box",
                Color = "danger",
                Text = Tx.if_you_play_you_can_still_possibly.Text,
            }),
            new UiNode(UiKind.StackItem) { Key = "lobbies", Grow = 1 }.With(LobbyPane(c)),
            new UiNode(UiKind.StackItem) { Key = "create" }.With(new UiNode(UiKind.Button)
            {
                Key = "host",
                Disabled = hosting,
                Fluid = true,
                TextAlign = "center",
                Color = "good",
                Text = Tx.create_lobby.Text,
                OnClick = () => c.Act("host"),
            })));
    }

    // tg: DeathmatchPanel.tsx:63
    private static UiNode LobbyPane(TguiContext c)
    {
        IReadOnlyList<UiValue> lobbies = c.Data.Arr("lobbies");
        var table = new UiNode(UiKind.Table) { Key = "table" }.With(new UiNode(UiKind.TableRow) { Key = "header", Bold = true }.With(
            new UiNode(UiKind.TableCell) { Key = "h-host", Text = Tx.host.Text },
            new UiNode(UiKind.TableCell) { Key = "h-map", Text = Tx.map.Text },
            new UiNode(UiKind.TableCell) { Key = "h-players" }.With(new UiNode(UiKind.Icon) { Key = "h-players-icon", Icon = "users", Tooltip = Tx.players.Text }),
            new UiNode(UiKind.TableCell) { Key = "h-admin", TextAlign = "center" }.With(new UiNode(UiKind.Icon) { Key = "h-admin-icon", Icon = "hammer" })));
        if (lobbies.Count == 0)
        {
            table.With(new UiNode(UiKind.TableRow) { Key = "none" }.With(new UiNode(UiKind.TableCell) { Key = "none-cell" }.With(
                new UiNode(UiKind.NoticeBox) { Key = "none-box", TextAlign = "center", Text = Tx.no_lobbies_found_start_one.Text })));
        }
        for (int i = 0; i < lobbies.Count; i++)
            table.With(Lobby(c, lobbies[i], i));
        return new UiNode(UiKind.Section) { Key = "lobbies-section", Fill = true, Scrollable = true }.With(table);
    }

    // tg: DeathmatchPanel.tsx:105
    private static UiNode Lobby(TguiContext c, UiValue lobby, int index)
    {
        bool admin = c.Data.Truthy("admin");
        string playing = c.Data.Str("playing");
        bool hosting = c.Data.Truthy("hosting");
        string name = lobby.Str("name");
        bool isActive = (hosting || playing.Length > 0) && playing != name;

        UiNode host = admin
            ? new UiNode(UiKind.Dropdown)
            {
                Key = "admin:" + index,
                Width = "10rem",
                Options = new[] { Tx.close.Text, Tx.view.Text },
                TextValue = name,
                OnSelected = value => c.Act("admin", ("id", name), ("func", value)),
            }
            : new UiNode(UiKind.Box) { Key = "host:" + index, Text = name };
        UiNode join = lobby.Truthy("playing")
            ? new UiNode(UiKind.Button) { Key = "spectate:" + index, Disabled = isActive, Color = "good", Text = Tx.spectate.Text, OnClick = () => c.Act("spectate", ("id", name)) }
            : new UiNode(UiKind.Button)
            {
                Key = "join:" + index,
                Disabled = isActive,
                Color = "good",
                Fluid = true,
                TextAlign = "center",
                Text = playing == name ? Tx.view.Text : Tx.join.Text,
                OnClick = () => c.Act("join", ("id", name)),
            };
        return new UiNode(UiKind.TableRow) { Key = "lobby:" + index, Candystripe = true }.With(
            new UiNode(UiKind.TableCell) { Key = "host-cell:" + index }.With(host),
            new UiNode(UiKind.TableCell) { Key = "map-cell:" + index, Text = lobby.Str("map") },
            new UiNode(UiKind.TableCell) { Key = "players-cell:" + index, Text = TguiFormat.JsNumber(lobby.Num("players")) + "/" + TguiFormat.JsNumber(lobby.Num("max_players")) },
            new UiNode(UiKind.TableCell) { Key = "join-cell:" + index }.With(join));
    }
}
