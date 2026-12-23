using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_BankMachine;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/BankMachine.tsx (gaps P4a, D327: the vault's bank
// machine): the station's vault balance and the siphon button. tgui-core's AnimatedNumber renders as its text. Engine-free.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class BankMachine
{
    // tg: BankMachine.tsx:20
    public static UiNode Render(TguiContext c)
    {
        double current_balance = c.Data.Num("current_balance");
        bool siphoning = c.Data.Truthy("siphoning");
        string station_name = c.Data.Str("station_name");
        return c.Window(350, 155, null,
            new UiNode(UiKind.NoticeBox) { Key = "authorized", Color = "danger", Text = Tx.authorized_personnel_only.Text },
            new UiNode(UiKind.Section) { Key = "vault", Title = Loc.T(Tx.vault, station_name) }.With(new UiNode(UiKind.LabeledList).With(
                new UiNode(UiKind.LabeledItem)
                {
                    Key = "balance",
                    Label = Tx.current_balance.Text,
                    Buttons = new UiNode(UiKind.Button)
                    {
                        Key = "siphon",
                        Icon = siphoning ? "times" : "sync",
                        Text = siphoning ? Tx.stop_siphoning.Text : Tx.siphon_credits.Text,
                        Selected = siphoning,
                        OnClick = () => c.Act(siphoning ? "halt" : "siphon"),
                    },
                    Text = Loc.T(Tx.cr, TguiFormat.FormatMoney(current_balance)),
                })));
    }
}
