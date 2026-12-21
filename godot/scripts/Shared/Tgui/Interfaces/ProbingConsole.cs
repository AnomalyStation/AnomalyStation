using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/ProbingConsole.jsx: the abductors' experiment machine,
// its report, the open/close button and, with a subject inside, the probe, dissect and analyze experiments. Engine-free (compiled
// into the tests too). Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class ProbingConsole
{
    // tg: ProbingConsole.jsx:6
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        bool open = data.Truthy("open"), occupant = data.Truthy("occupant");
        double status = data.Num("occupant_status");
        c.WindowTheme = "abductor";
        return c.Window(330, 207, null,
            new UiNode(UiKind.Section) { Key = "report" }.With(
                new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Label = "Machine Report", Text = data.Str("feedback") })),
            new UiNode(UiKind.Section)
            {
                Key = "scanner",
                Title = "Scanner",
                Buttons = new UiNode(UiKind.Button) { Key = "door", Icon = open ? "sign-out-alt" : "sign-in-alt", Text = open ? "Close" : "Open", OnClick = () => c.Act("door") },
            }.With(occupant
                ? new UiNode(UiKind.LabeledList).With(
                    new UiNode(UiKind.LabeledItem) { Label = "Name", Text = data.Str("occupant_name") },
                    new UiNode(UiKind.LabeledItem) { Label = "Status", Color = status == 3 ? "bad" : status == 2 ? "average" : "good", Text = status == 3 ? "Deceased" : status == 2 ? "Unconscious" : "Conscious" },
                    new UiNode(UiKind.LabeledItem) { Label = "Experiments" }.With(
                        new UiNode(UiKind.Button) { Key = "probe", Icon = "thermometer", Text = "Probe", OnClick = () => c.Act("experiment", ("experiment_type", 1)) },
                        new UiNode(UiKind.Button) { Key = "dissect", Icon = "brain", Text = "Dissect", OnClick = () => c.Act("experiment", ("experiment_type", 2)) },
                        new UiNode(UiKind.Button) { Key = "analyze", Icon = "search", Text = "Analyze", OnClick = () => c.Act("experiment", ("experiment_type", 3)) }))
                : new UiNode(UiKind.NoticeBox) { Key = "nosubject", Text = "No Subject" }));
    }
}
