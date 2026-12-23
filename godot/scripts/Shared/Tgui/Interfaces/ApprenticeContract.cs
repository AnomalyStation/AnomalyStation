// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/ApprenticeContract.tsx
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_ApprenticeContract;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

public static class ApprenticeContract
{
    public static UiNode Render(TguiContext c)
    {
        var contract = new UiNode(UiKind.Section).With(new UiNode(UiKind.Box)
        {
            Text = Tx.if_you_cannot_reach_any_of_your.Text,
            Wrap = true,
        });
        foreach (var (school, title, details) in new[]
        {
            ("destruction", Tx.apprentice_of_destruction.Text, Tx.knows_magic_missile_and_fireball.Text),
            ("bluespace", Tx.student_of_translocation.Text, Tx.knows_teleport_and_ethereal_jaunt.Text),
            ("healing", Tx.neophyte_of_restoration.Text, Tx.knows_charge_and_forcewall_and_carries_a.Text),
            ("robeless", Tx.robeless_pupil.Text, Tx.knows_knock_and_mindswap.Text),
        })
        {
            contract.With(new UiNode(UiKind.Section) { Title = title }.With(
                new UiNode(UiKind.Box) { Text = details, Wrap = true },
                new UiNode(UiKind.Button) { Text = Tx.summon.Text, OnClick = () => c.Act("buy", ("school", school)) }));
        }
        return c.Window(620, 600, null, contract);
    }
}
