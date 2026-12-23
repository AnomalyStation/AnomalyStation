using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_NtosCursor;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/NtosCursor.tsx (gaps S4c, D327): the NtOS Cursor Replacer,
// its one option (tg's cool sword, drawn from its icon) and the notice that counts the clicks. Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class NtosCursor
{
    // tg: NtosCursor.tsx:20
    public static UiNode Render(TguiContext c)
    {
        UiValue dmi = c.Data.Get("dmi");
        int numClicked = c.UseState("numClicked", 0);
        string noticeBoxText = numClicked <= 2 ? Tx.theres_only_one_option_its_the_sword.Text
            : numClicked == 3 ? Tx.you_clicked_the_sword_its_still_the.Text
            : numClicked == 4 ? Tx.you_clicked_the_sword_again_its_still.Text
            : numClicked == 5 ? Tx.trying_to_click_the_sword_again_its.Text
            : Loc.T(Tx.you_clicked_the_sword_times_its_still, numClicked);
        return NtosWindow.Render(c, 350, 300, null, new UiNode(UiKind.Box) { Scrollable = true, Fill = true }.With(
            new UiNode(UiKind.Section) { Title = Tx.select_cursor.Text }.With(new UiNode(UiKind.Stack) { Vertical = true }.With(
                new UiNode(UiKind.StackItem) { Key = "sword", Align = "center" }.With(new UiNode(UiKind.Button)
                {
                    Key = "sword",
                    Height = "100px",
                    Width = "100px",
                    Color = numClicked >= 1 ? "green" : null,
                    OnClick = () => c.SetState("numClicked", numClicked + 1),
                }.With(new UiNode(UiKind.Box) { DmIcon = dmi?.Str("icon"), DmIconState = dmi?.Str("icon_state"), Size = 3 })),
                new UiNode(UiKind.StackItem) { Key = "notice" }.With(new UiNode(UiKind.NoticeBox) { Text = noticeBoxText })))));
    }
}
