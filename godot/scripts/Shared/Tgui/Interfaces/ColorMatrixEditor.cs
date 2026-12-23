using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_ColorMatrixEditor;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/ColorMatrixEditor.tsx: View Variables' colour matrix
// editor (admin/view_variables/color_matrix_editor.dm ui_data): the matrix's twenty entries as number inputs in four columns (rr to
// cr, rg to cg, rb to cb, ra to ca), each change sending the whole matrix (transition_color), the Confirm button (Button.Confirm:
// a second click sends confirm), and the preview (the proxy map view: a screen object with no turfs, so drawn as a picture,
// MapPicture, as MODpaint's). Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class ColorMatrixEditor
{
    // tg: ColorMatrixEditor.tsx:19
    private static readonly string[] Prefixes = { "r", "g", "b", "a", "c" };

    // tg: ColorMatrixEditor.tsx:21
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        string mapRef = data.Str("mapRef");
        double[] currentColor = data.Arr("currentColor").Select(v => v.AsNum()).ToArray();

        var columns = new UiNode(UiKind.Stack) { Key = "columns" };
        for (int col = 0; col < 4; col++)
        {
            var column = new UiNode(UiKind.Stack) { Key = "col:" + col, Vertical = true };
            for (int row = 0; row < 5; row++)
            {
                int index = row * 4 + col;
                column.With(new UiNode(UiKind.StackItem) { Key = "entry:" + index }.With(
                    new UiNode(UiKind.Box) { Color = "label", Width = "2.1rem", Text = Prefixes[row] + Prefixes[col] + ":" },
                    new UiNode(UiKind.NumberInput)
                    {
                        Key = "input:" + index,
                        MinValue = double.NegativeInfinity,
                        MaxValue = double.PositiveInfinity,
                        Value = index < currentColor.Length ? currentColor[index] : 0,
                        Step = 0.01,
                        Width = "50px",
                        Format = value => TguiFormat.ToFixed(value, 2),
                        OnChange = value =>
                        {
                            double[] retColor = (double[])currentColor.Clone();
                            if (index < retColor.Length)
                                retColor[index] = value;
                            c.Act("transition_color", ("color", UiValue.ListOf(retColor.Select(v => UiValue.Of(v)))));
                        },
                    }));
            }
            columns.With(new UiNode(UiKind.StackItem) { Key = "column:" + col }.With(column));
        }

        // tg: ColorMatrixEditor.tsx:27  <Window title="Color Matrix Editor" width={600} height={220}>
        return c.Window(600, 220, Tx.color_matrix_editor.Text, new UiNode(UiKind.Stack) { Key = "content", Fill = true }.With(
            new UiNode(UiKind.StackItem) { Key = "editor", Align = "center" }.With(
                new UiNode(UiKind.Stack) { Key = "editor_column", Fill = true, Vertical = true }.With(
                    new UiNode(UiKind.StackItem) { Key = "top", Grow = 1 },
                    new UiNode(UiKind.StackItem) { Key = "matrix" }.With(new UiNode(UiKind.Section) { Key = "matrix_section" }.With(columns)),
                    new UiNode(UiKind.StackItem) { Key = "bottom", Grow = 1 },
                    new UiNode(UiKind.StackItem) { Key = "confirm_item", Align = "left" }.With(
                        c.ButtonConfirm("confirm", new UiNode(UiKind.Button) { Text = Tx.confirm.Text, OnClick = () => c.Act("confirm") })))),
            new UiNode(UiKind.StackItem) { Key = "preview", Grow = 1 }.With(new UiNode(UiKind.ByondUi)
            {
                Key = "map:" + mapRef,
                MapRef = mapRef,
                MapPicture = true,
                Height = "100%",
            })));
    }
}
