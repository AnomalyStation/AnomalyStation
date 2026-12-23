using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_MinigamesMenu;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/MinigamesMenu.tsx (gaps S4d, D327): the ghost's
// Minigames menu: CTF, Mafia, Basketball and Deathmatch. Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class MinigamesMenu
{
    // tg: MinigamesMenu.tsx:6
    public static UiNode Render(TguiContext c)
    {
        UiNode Game(string action, string text) => new UiNode(UiKind.StackItem) { Key = action, Grow = 1 }.With(new UiNode(UiKind.Button)
        {
            Key = "play:" + action,
            Text = text,
            Fluid = true,
            FontSize = 3,
            TextAlign = "center",
            OnClick = () => c.Act(action),
        });
        return c.Window(530, 320, Tx.minigames_menu.Text, new UiNode(UiKind.Section) { Key = "games", Title = Tx.select_minigame.Text, TextAlign = "center", Fill = true }.With(
            new UiNode(UiKind.Stack) { Key = "row1" }.With(Game("ctf", Tx.ctf.Text), Game("mafia", Tx.mafia.Text)),
            new UiNode(UiKind.Divider) { Key = "divider" },
            new UiNode(UiKind.Stack) { Key = "row2" }.With(Game("basketball", Tx.basketball.Text), Game("deathmatch", Tx.deathmatch.Text))));
    }
}
