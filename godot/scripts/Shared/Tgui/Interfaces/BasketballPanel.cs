using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_BasketballPanel;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/BasketballPanel.tsx: the basketball minigame's lobby:
// the signup and start buttons, the count of signed-up players and the lobby's list with each player's status. Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class BasketballPanel
{
    // tg: BasketballPanel.tsx:18
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        double votes = data.Num("total_votes");
        double min = data.Num("players_min");
        var section = new UiNode(UiKind.Section)
        {
            Key = "lobby",
            Fill = true,
            Scrollable = true,
            Title = Tx.lobby.Text,
            Buttons = new UiNode(UiKind.Fragment).With(
                new UiNode(UiKind.Button)
                {
                    Key = "signup",
                    Icon = "clipboard-check",
                    Tooltip = Tx.signs_you_up_for_the_next_game.Text,
                    Text = Tx.sign_up.Text,
                    OnClick = () => c.Act("basketball_signup"),
                },
                new UiNode(UiKind.Button)
                {
                    Key = "start",
                    Icon = "basketball",
                    Text = Tx.start.Text,
                    Disabled = votes < min,
                    OnClick = () => c.Act("basketball_start"),
                }),
        }.With(new UiNode(UiKind.NoticeBox)
        {
            Key = "count",
            Color = "info",
            Text = Loc.T(Tx.the_lobby_has_players_signed_up_the, votes, min, data.Num("players_max")),
        });
        int index = 0;
        foreach (UiValue lobbyist in data.Arr("lobbydata"))
        {
            string status = lobbyist.Str("status");
            section.With(new UiNode(UiKind.Stack) { Key = "lobbyist:" + index++, Candystripe = true, Align = "baseline" }.With(
                new UiNode(UiKind.StackItem) { Key = "name", Grow = 1, Text = lobbyist.Str("ckey") },
                new UiNode(UiKind.StackItem) { Key = "label", Text = Tx.status.Text },
                new UiNode(UiKind.StackItem) { Key = "status", Color = status == "Ready" ? "green" : "red", Text = status }));
        }
        return c.Window(650, 580, Tx.basketball.Text, section);
    }
}
