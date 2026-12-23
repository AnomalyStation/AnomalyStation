using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_MatrixMathTester;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/MatrixMathTester.tsx: View Variables' "Test Matrices"
// window (admin/view_variables/nobody_wants_to_learn_matrix_math.dm ui_data): the transform's six components as number inputs
// (change_var), the fixed third column, and the Scale, Translate, Shear and Rotate rows whose amounts are the window's local
// state (useState) until their button sends them; PET toggles the atom's PIXEL_SCALE. The kit has no margin (the second
// table's mt={3}); a header row is drawn bold, as AbandonedCrate's. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class MatrixMathTester
{
    // tg: MatrixMathTester.tsx:14  MatrixMathTesterInput
    private static UiNode ComponentInput(TguiContext c, double value, string varName) => new(UiKind.NumberInput)
    {
        Key = "var:" + varName,
        MinValue = double.NegativeInfinity,
        MaxValue = double.PositiveInfinity,
        Value = value,
        Step = 0.005,
        Format = v => TguiFormat.ToFixed(v, 3),
        Fluid = true,
        OnChange = v => c.Act("change_var", ("var_name", varName), ("var_value", v)),
    };

    // a NumberInput kept in the window's local state (React's useState)
    private static UiNode StateInput(TguiContext c, string key, double initial, double step, int digits, double min = double.NegativeInfinity, double max = double.PositiveInfinity) => new(UiKind.NumberInput)
    {
        Key = "state:" + key,
        MinValue = min,
        MaxValue = max,
        Value = c.UseState(key, initial),
        Step = step,
        Format = v => TguiFormat.ToFixed(v, digits),
        Fluid = true,
        OnChange = v => c.SetState(key, v),
    };

    private static UiNode Cell(string key, params UiNode[] children) => new UiNode(UiKind.TableCell) { Key = key }.With(children);

    private static UiNode Fixed(string key, string placeholder) =>
        Cell(key, new UiNode(UiKind.Input) { Key = key + ":input", Disabled = true, Tooltip = placeholder, Fluid = true }); // the kit draws an Input's Tooltip as its placeholder

    // tg: MatrixMathTester.tsx:42
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        double scaleX = c.UseState("scaleX", 1.0), scaleY = c.UseState("scaleY", 1.0);
        double translateX = c.UseState("translateX", 0.0), translateY = c.UseState("translateY", 0.0);
        double shearX = c.UseState("shearX", 0.0), shearY = c.UseState("shearY", 0.0);
        double angle = c.UseState("angle", 0.0);

        var components = new UiNode(UiKind.Table) { Key = "components" }.With(
            new UiNode(UiKind.TableRow) { Key = "header", Bold = true }.With(
                new UiNode(UiKind.TableCell) { Key = "h-x", Width = "30%", Text = "X" },
                new UiNode(UiKind.TableCell) { Key = "h-y", Width = "30%", Text = "Y" },
                new UiNode(UiKind.TableCell) { Key = "h-z", Width = "40%", Text = "Z" }),
            new UiNode(UiKind.TableRow) { Key = "row1" }.With(
                Cell("a", ComponentInput(c, data.Num("matrix_a"), "a")),
                Cell("d", ComponentInput(c, data.Num("matrix_d"), "d")),
                Fixed("z1", Tx.n0_fixed_value.Text)),
            new UiNode(UiKind.TableRow) { Key = "row2" }.With(
                Cell("b", ComponentInput(c, data.Num("matrix_b"), "b")),
                Cell("e", ComponentInput(c, data.Num("matrix_e"), "e")),
                Fixed("z2", Tx.n0_fixed_value.Text)),
            new UiNode(UiKind.TableRow) { Key = "row3" }.With(
                Cell("c", ComponentInput(c, data.Num("matrix_c"), "c")),
                Cell("f", ComponentInput(c, data.Num("matrix_f"), "f")),
                Fixed("z3", Tx.n1_fixed_value.Text)));

        var actions = new UiNode(UiKind.Table) { Key = "actions" }.With(
            new UiNode(UiKind.TableRow) { Key = "header", Bold = true }.With(
                new UiNode(UiKind.TableCell) { Key = "h-action", Text = Tx.action.Text },
                new UiNode(UiKind.TableCell) { Key = "h-x", Text = "X" },
                new UiNode(UiKind.TableCell) { Key = "h-y", Text = "Y" }),
            new UiNode(UiKind.TableRow) { Key = "scale" }.With(
                Cell("scale-button", new UiNode(UiKind.Button)
                {
                    Key = "scale", Icon = "up-right-and-down-left-from-center", Fluid = true, Text = Tx.scale.Text,
                    OnClick = () => c.Act("scale", ("x", scaleX), ("y", scaleY)),
                }),
                Cell("scale-x", StateInput(c, "scaleX", 1, 0.05, 2)),
                Cell("scale-y", StateInput(c, "scaleY", 1, 0.05, 2))),
            new UiNode(UiKind.TableRow) { Key = "translate" }.With(
                Cell("translate-button", new UiNode(UiKind.Button)
                {
                    Key = "translate", Icon = "arrow-right", Fluid = true, Text = Tx.translate.Text,
                    OnClick = () => c.Act("translate", ("x", translateX), ("y", translateY)),
                }),
                Cell("translate-x", StateInput(c, "translateX", 0, 1, 0)),
                Cell("translate-y", StateInput(c, "translateY", 0, 1, 0))),
            new UiNode(UiKind.TableRow) { Key = "shear" }.With(
                Cell("shear-button", new UiNode(UiKind.Button)
                {
                    Key = "shear", Icon = "maximize", Fluid = true, Text = Tx.shear.Text,
                    OnClick = () => c.Act("shear", ("x", shearX), ("y", shearY)),
                }),
                Cell("shear-x", StateInput(c, "shearX", 0, 0.005, 3)),
                Cell("shear-y", StateInput(c, "shearY", 0, 0.005, 3))),
            new UiNode(UiKind.TableRow) { Key = "turn" }.With(
                Cell("turn-button", new UiNode(UiKind.Button)
                {
                    Key = "turn", Icon = "rotate-right", Fluid = true, Text = Tx.rotate.Text,
                    OnClick = () => c.Act("turn", ("angle", angle)),
                }),
                Cell("turn-angle", StateInput(c, "angle", 0, 0.5, 1, -360, 360)),
                Cell("pet", new UiNode(UiKind.Button)
                {
                    Key = "pet", Icon = "dog", Color = "bad", Selected = data.Truthy("pixelated"), Tooltip = Tx.pixel_enhanced_transforming.Text,
                    Fluid = true, Text = Tx.pet.Text, OnClick = () => c.Act("toggle_pixel"),
                })));

        // tg: MatrixMathTester.tsx:61  <Window title="Nobody Wants to Learn Matrix Math" width={290} height={270}>
        return c.Window(290, 270, Tx.nobody_wants_to_learn_matrix_math.Text,
            new UiNode(UiKind.Section) { Key = "main", Fill = true }.With(components, actions));
    }
}
