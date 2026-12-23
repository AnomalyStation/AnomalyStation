using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_NtosShipping;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/NtosShipping.tsx (gaps P4d, D298: the GrandArk Exporter
// app): the current user, the inserted card, the paper, the profit on sale, and the shipping options. Engine-free (compiled into the
// tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class NtosShipping
{
    // tg: NtosShipping.tsx:15
    public static UiNode Render(TguiContext c) => NtosWindow.Render(c, 450, 350, null, ShippingHub(c), ShippingOptions(c));

    /** Returns information about the current user, available paper, etc */
    // tg: NtosShipping.tsx:27
    private static UiNode ShippingHub(TguiContext c)
    {
        UiValue data = c.Data;
        string currentUser = data.Str("current_user", null);
        string cardOwner = data.Str("card_owner", null);
        return new UiNode(UiKind.Section)
        {
            Key = "hub",
            Title = Tx.ntos_shipping_hub.Text,
            Buttons = new UiNode(UiKind.Button) { Key = "ejectid", Icon = "eject", Text = Tx.eject_id.Text, OnClick = () => c.Act("ejectid") },
        }.With(new UiNode(UiKind.LabeledList) { Key = "hubList" }.With(
            new UiNode(UiKind.LabeledItem) { Key = "user", Label = Tx.current_user.Text, Text = string.IsNullOrEmpty(currentUser) ? Tx.n_a.Text : currentUser },
            new UiNode(UiKind.LabeledItem) { Key = "card", Label = Tx.inserted_card.Text, Text = string.IsNullOrEmpty(cardOwner) ? Tx.n_a.Text : cardOwner },
            new UiNode(UiKind.LabeledItem) { Key = "paper", Label = Tx.available_paper.Text, Text = data.Str("paperamt") },
            new UiNode(UiKind.LabeledItem) { Key = "split", Label = Tx.profit_on_sale.Text, Text = data.Str("barcode_split") + "%" }));
    }

    /** Returns shipping options */
    // tg: NtosShipping.tsx:59
    private static UiNode ShippingOptions(TguiContext c)
    {
        UiValue data = c.Data;
        return new UiNode(UiKind.Section) { Key = "options", Title = Tx.shipping_options.Text }.With(
            new UiNode(UiKind.Box) { Key = "selectBox" }.With(new UiNode(UiKind.Button) { Key = "selectid", Icon = "id-card", Tooltip = Tx.the_currently_id_card_will_become_the.Text, Disabled = !data.Truthy("has_id_slot"), Text = Tx.set_current_id.Text, OnClick = () => c.Act("selectid") }),
            new UiNode(UiKind.Box) { Key = "printBox" }.With(new UiNode(UiKind.Button) { Key = "print", Icon = "print", Tooltip = Tx.print_a_barcode_to_use_on_a.Text, Disabled = !data.Truthy("current_user"), Text = Tx.print_barcode.Text, OnClick = () => c.Act("print") }),
            new UiNode(UiKind.Box) { Key = "splitBox" }.With(new UiNode(UiKind.Button) { Key = "setsplit", Icon = "tags", Tooltip = Tx.set_how_much_profit_youd_like_on.Text, Text = Tx.set_profit_margin.Text, OnClick = () => c.Act("setsplit") }),
            new UiNode(UiKind.Box) { Key = "resetBox" }.With(new UiNode(UiKind.Button) { Key = "resetid", Icon = "sync-alt", Text = Tx.reset_id.Text, OnClick = () => c.Act("resetid") }));
    }
}
