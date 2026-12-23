using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_ImplantChair;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/ImplantChair.jsx (gaps DV2): the mindshield implanter's
// occupant, its door, the implanting with its recharge cog and the implants left with the replenishing spinner
// (items/implants/implantchair.dm:39 ui_data). Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class ImplantChair
{
    // tg: ImplantChair.jsx:6
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        UiValue occupant = data.Get("occupant");
        string occupantName = occupant?.Str("name");
        double stat = occupant?.Num("stat") ?? 0;
        bool open = data.Truthy("open");
        bool ready = data.Truthy("ready");
        string specialName = data.Str("special_name");
        // tg: ImplantChair.jsx:9  <Window width={375} height={280}>
        return c.Window(375, 280, null,
            new UiNode(UiKind.Section) { Key = "occupant", Title = Tx.occupant_information.Text, TextAlign = "center" }.With(
                new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Key = "name", Label = Tx.name.Text, Text = string.IsNullOrEmpty(occupantName) ? Tx.no_occupant.Text : occupantName },
                    data.Truthy("occupied")
                        ? new UiNode(UiKind.LabeledItem)
                        {
                            Key = "status",
                            Label = Tx.status.Text,
                            Color = stat == 0 ? "good" : stat == 1 ? "average" : "bad",
                            Text = stat == 0 ? Tx.conscious.Text : stat == 1 ? Tx.unconscious.Text : Tx.dead.Text,
                        }
                        : null)),
            new UiNode(UiKind.Section) { Key = "operations", Title = Tx.operations.Text, TextAlign = "center" }.With(
                new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Key = "door_row", Label = Tx.door.Text }.With(new UiNode(UiKind.Button)
                    {
                        Key = "door",
                        Icon = open ? "unlock" : "lock",
                        Color = open ? "default" : "red",
                        Text = open ? Tx.open.Text : Tx.closed.Text,
                        OnClick = () => c.Act("door"),
                    }),
                    new UiNode(UiKind.LabeledItem) { Key = "implant_row", Label = Tx.implant_occupant.Text }.With(
                        new UiNode(UiKind.Button)
                        {
                            Key = "implant",
                            Icon = "code-branch",
                            Text = ready ? (string.IsNullOrEmpty(specialName) ? Tx.implant.Text : specialName) : Tx.recharging.Text,
                            OnClick = () => c.Act("implant"),
                        },
                        // tg: data.ready === 0
                        data.Num("ready", 1) == 0 ? new UiNode(UiKind.Icon) { Key = "cog", Icon = "cog", Color = "orange", Spin = true } : null),
                    new UiNode(UiKind.LabeledItem) { Key = "remaining_row", Label = Tx.implants_remaining.Text, Text = TguiFormat.JsNumber(data.Num("ready_implants")) }.With(
                        // tg: data.replenishing === 1
                        data.Num("replenishing") == 1 ? new UiNode(UiKind.Icon) { Key = "sync", Icon = "sync", Color = "red", Spin = true } : null))));
    }
}
