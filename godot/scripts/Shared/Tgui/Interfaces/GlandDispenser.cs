using Anomaly.Protocol;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/GlandDispenser.tsx: the abductors' replacement organ
// storage, one coloured button per gland kind showing how many are left. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class GlandDispenser
{
    // tg: GlandDispenser.tsx:19
    public static UiNode Render(TguiContext c)
    {
        c.WindowTheme = "abductor";
        var section = new UiNode(UiKind.Section) { Key = "glands" };
        foreach (UiValue gland in c.Data.Arr("glands"))
        {
            string id = gland.Str("id");
            double amount = gland.Num("amount");
            section.With(new UiNode(UiKind.Button)
            {
                Key = "gland-" + id,
                Width = "60px",
                Height = "60px",
                TextAlign = "center",
                Icon = "eject",
                Background = gland.Str("color"),
                Text = amount != 0 ? TguiFormat.JsNumber(amount) : "0",
                Disabled = amount == 0,
                OnClick = () => c.Act("dispense", ("gland_id", id)),
            });
        }
        return c.Window(300, 338, null, section);
    }
}
