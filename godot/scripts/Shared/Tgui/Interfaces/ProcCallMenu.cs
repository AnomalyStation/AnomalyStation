using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_ProcCallMenu;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/ProcCallMenu.tsx: the admin window of the proc call
// circuit component, where its expected output type, the weakref resolving and its argument ports are set. Engine-free (compiled
// into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class ProcCallMenu
{
    // tg: ProcCallMenu.tsx:28
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        IReadOnlyList<string> possible_types = data.Arr("possible_types").Select(t => t.AsStr()).ToList();
        string expected_output = data.Str("expected_output");
        string expected_output_color = data.Str("expected_output_color");
        bool resolve_weakref = data.Truthy("resolve_weakref");
        IReadOnlyList<UiValue> input_ports = data.Arr("input_ports");

        UiNode options = new UiNode(UiKind.Section) { Key = "options", Title = Tx.options.Text, Fill = true }.With(
            new UiNode(UiKind.Stack) { Key = "options", Vertical = true, Width = "180px" }.With(
                new UiNode(UiKind.StackItem) { Key = "output_label", Color = "label", Text = Tx.expected_output.Text },
                new UiNode(UiKind.StackItem) { Key = "output" }.With(new UiNode(UiKind.Dropdown)
                {
                    Key = "expected_output",
                    Width = "100%",
                    TextValue = expected_output,
                    Options = possible_types,
                    Color = expected_output_color,
                    OnSelected = value => c.Act("set_expected_output", ("datatype", value)),
                }),
                new UiNode(UiKind.Divider) { Key = "divider" },
                new UiNode(UiKind.StackItem) { Key = "weakref" }.With(new UiNode(UiKind.Button)
                {
                    Key = "resolve_weakref",
                    Checkbox = resolve_weakref,
                    Text = Tx.resolve_weakref.Text,
                    TextAlign = "center",
                    Fluid = true,
                    OnClick = () => c.Act("resolve_weakref"),
                }),
                new UiNode(UiKind.StackItem) { Key = "weakref_info" }.With(new UiNode(UiKind.NoticeBox) { Key = "info", Color = "info", Width = "100%", Text = Tx.this_determines_whether_we_automatically.Text })));

        UiNode arguments = new UiNode(UiKind.Section) { Key = "arguments", Title = Tx.arguments.Text, Fill = true }.With(
            new UiNode(UiKind.Stack) { Key = "list", Vertical = true }.With(
                input_ports.Select((val, index) => PortEntry(c, "argument" + index, val.Str("name"), val.Str("datatype"), val.Str("color"), possible_types,
                        onRemove: () => c.Act("remove_argument", ("index", index + 1)),
                        onSetType: type => c.Act("set_argument_datatype", ("index", index + 1), ("datatype", type)),
                        onEnter: value => c.Act("rename_argument", ("index", index + 1), ("name", value))))
                    .Append(new UiNode(UiKind.StackItem) { Key = "add" }.With(new UiNode(UiKind.Button)
                    {
                        Key = "add_argument",
                        Fluid = true,
                        Text = Tx.add_argument.Text,
                        Color = "good",
                        Icon = "plus",
                        OnClick = () => c.Act("add_argument"),
                    }))));

        // <Window width={500} height={400}><Window.Content scrollable>
        return c.Window(500, 400, null, new UiNode(UiKind.Stack) { Key = "root", Fill = true, Scrollable = true }.With(
            new UiNode(UiKind.StackItem) { Key = "options" }.With(options),
            new UiNode(UiKind.StackItem) { Key = "arguments", Grow = 1 }.With(arguments)));
    }

    // tg: ProcCallMenu.tsx:134  PortEntry
    private static UiNode PortEntry(TguiContext c, string key, string name, string datatype, string color, IReadOnlyList<string> datatypeOptions,
        System.Action onRemove, System.Action<string> onSetType, System.Action<string> onEnter)
    {
        return new UiNode(UiKind.StackItem) { Key = key }.With(new UiNode(UiKind.Stack) { Key = "entry" }.With(
            new UiNode(UiKind.StackItem) { Key = "name", Grow = 1 }.With(new UiNode(UiKind.Input)
            {
                Key = "name",
                Tooltip = Tx.name.Text,
                TextValue = name,
                Fluid = true,
                OnCommit = onEnter,
            }),
            new UiNode(UiKind.StackItem) { Key = "datatype" }.With(new UiNode(UiKind.Dropdown)
            {
                Key = "datatype",
                TextValue = datatype,
                Options = datatypeOptions,
                OnSelected = onSetType,
                Color = color,
            }),
            new UiNode(UiKind.StackItem) { Key = "remove" }.With(new UiNode(UiKind.Button)
            {
                Key = "remove",
                Icon = "times",
                Color = "red",
                OnClick = onRemove,
            })));
    }
}
