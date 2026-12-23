using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_HypnoChair;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/HypnoChair.jsx (gaps SG1): the enhanced interrogation
// chamber's information, its occupant, the door, the trigger phrase and the interrogation (machinery/hypnochair.dm:45 ui_data).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class HypnoChair
{
    // tg: HypnoChair.jsx:12
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        UiValue occupant = data.Get("occupant");
        string occupantName = occupant?.Str("name");
        double stat = occupant?.Num("stat") ?? 0;
        bool open = data.Truthy("open");
        bool interrogating = data.Truthy("interrogating");
        // tg: HypnoChair.jsx:15  <Window width={375} height={480}>
        return c.Window(375, 480, null,
            new UiNode(UiKind.Section) { Key = "information", Title = Tx.information.Text, Background = "#450F44" }.With(new UiNode(UiKind.Box)
            {
                Text = Tx.the_enhanced_interrogation_chamber_is_de.Text,
            }),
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
                    new UiNode(UiKind.LabeledItem) { Key = "trigger_row", Label = Tx.trigger_phrase.Text }.With(new UiNode(UiKind.Input)
                    {
                        Key = "set_phrase",
                        TextValue = data.Str("trigger"),
                        OnCommit = value => c.Act("set_phrase", ("phrase", value)),
                    }),
                    new UiNode(UiKind.LabeledItem) { Key = "interrogate_row", Label = Tx.interrogate_occupant.Text }.With(
                        new UiNode(UiKind.Button)
                        {
                            Key = "interrogate",
                            Icon = "code-branch",
                            Text = interrogating ? Tx.interrupt_interrogation.Text : Tx.begin_enhanced_interrogation.Text,
                            OnClick = () => c.Act("interrogate"),
                        },
                        data.Num("interrogating") == 1 ? new UiNode(UiKind.Icon) { Key = "cog", Icon = "cog", Color = "orange", Spin = true } : null))));
    }
}
