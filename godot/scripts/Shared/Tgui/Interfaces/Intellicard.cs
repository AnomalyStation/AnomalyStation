using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_Intellicard;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/Intellicard.jsx (silicons SI4, D326). tgui-core's
// BlockQuote is a box.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class Intellicard
{
    private static readonly (string, double, double)[] IntegrityRanges =
    {
        ("good", 70, double.PositiveInfinity),
        ("average", 50, 70),
        ("bad", double.NegativeInfinity, 50),
    };

    // tg: Intellicard.jsx:12
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        string name = data.Str("name");
        bool isDead = data.Truthy("isDead"), isBraindead = data.Truthy("isBraindead");
        bool wireless = data.Truthy("wireless"), radio = data.Truthy("radio"), wiping = data.Truthy("wiping");
        IReadOnlyList<UiValue> laws = data.Get("laws")?.Items ?? Array.Empty<UiValue>();
        bool offline = isDead || isBraindead;
        bool named = !string.IsNullOrEmpty(name);
        return c.Window(500, 500, null,
            new UiNode(UiKind.Section)
            {
                Title = named ? name : Tx.empty_card.Text,
                Buttons = named ? new UiNode(UiKind.Button) { Key = "wipe", Icon = "trash", Text = wiping ? Tx.stop_wiping.Text : Tx.wipe.Text, Disabled = isDead, OnClick = () => c.Act("wipe") } : null,
            }.With(named
                ? new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Label = Tx.status.Text, Color = offline ? "bad" : "good", Text = offline ? Tx.offline.Text : Tx.operation.Text },
                    new UiNode(UiKind.LabeledItem) { Label = Tx.software_integrity.Text }.With(
                        new UiNode(UiKind.ProgressBar) { Value = data.Num("health"), MinValue = 0, MaxValue = 100, Ranges = IntegrityRanges }),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.settings.Text }.With(
                        new UiNode(UiKind.Button) { Key = "wireless", Icon = "signal", Text = Tx.wireless_activity.Text, Selected = wireless, OnClick = () => c.Act("wireless") },
                        new UiNode(UiKind.Button) { Key = "radio", Icon = "microphone", Text = Tx.subspace_radio.Text, Selected = radio, OnClick = () => c.Act("radio") }),
                    new UiNode(UiKind.LabeledItem) { Label = Tx.laws.Text }.With(
                        laws.Select(law => new UiNode(UiKind.Box) { Key = law.AsStr(), Text = law.AsStr() })))
                : null));
    }
}
