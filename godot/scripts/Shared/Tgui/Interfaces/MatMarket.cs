using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_MatMarket;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/MatMarket.tsx (gaps P4d, D298: the galactic materials
// market): the balance and order, the cargo budget toggle, each material's elasticity, price, stock, order and trend with its buy
// buttons, the market crash notice and the instructions. Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class MatMarket
{
    private static readonly int[] Quantities = { 1, 5, 10, 25, 50 };

    // tg: MatMarket.tsx:43
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        bool orderingPrive = data.Truthy("orderingPrive");
        double creditBalance = data.Num("creditBalance");
        double orderBalance = data.Num("orderBalance");
        bool catastrophe = data.Truthy("catastrophe");
        // offset cost with crate value if there is currently nothing in the order
        double totalOrderCost = orderBalance != 0 ? orderBalance : data.Num("CARGO_CRATE_VALUE");
        // multiplier of 1.1 for private orders
        double multiplier = orderingPrive ? 1.1 : 1;
        double updateTime = data.Num("updateTime");

        var content = new UiNode(UiKind.Fragment) { Key = "content" };
        if (catastrophe)
            content.With(MarketCrashModal());
        UiNode toggle = data.Truthy("canOrderCargo")
            ? new UiNode(UiKind.Button)
            {
                Key = "toggle",
                Checkbox = orderingPrive,
                Icon = orderingPrive ? "fa-regular fa-square" : "square-check",
                Tooltip = Tx.place_order_from_cargo_budget.Text,
                Color = orderingPrive ? "transparent" : "green",
                Text = orderingPrive ? Tx.order_via_cargo_budget.Text : Tx.ordering_via_cargo_budget.Text,
                OnClick = () => c.Act("toggle_budget"),
            }
            : null;
        content.With(new UiNode(UiKind.Section) { Key = "header", Title = Tx.materials_for_sale.Text, Buttons = toggle }.With(
            new UiNode(UiKind.Section) { Key = "summary" }.With(new UiNode(UiKind.Stack) { Key = "summaryStack" }.With(
                new UiNode(UiKind.StackItem) { Key = "balance", Width = "15%", Text = Loc.T(Tx.balance_cr, TguiFormat.FormatMoney(creditBalance)) },
                new UiNode(UiKind.StackItem) { Key = "order", Width = "15%", Text = Loc.T(Tx.order_cr, TguiFormat.FormatMoney(orderBalance)) },
                new UiNode(UiKind.StackItem) { Key = "update", Width = "20%", Color = updateTime > 150 ? "green" : "#ad7526", Text = Loc.T(Tx.seconds_until_next_update, TguiFormat.JsNumber(Math.Round(updateTime / 10, MidpointRounding.AwayFromZero))) },
                new UiNode(UiKind.StackItem) { Key = "clearItem" }.With(new UiNode(UiKind.Button) { Key = "clear", Icon = "times", Color = "transparent", Text = Tx.clear.Text, OnClick = () => c.Act("clear") })))));

        int index = 0;
        foreach (UiValue material in data.Get("materials").Items.OrderBy(m => m.Num("rarity")))
        {
            string name = material.Str("name");
            string title = TitleCase(name);
            double price = material.Num("price");
            double minThreshold = material.Num("min_threshold");
            double quantity = material.Num("quantity");
            double requested = material.Num("requested");
            double elastic = material.Num("elastic");
            string trend = material.Str("trend");

            var row = new UiNode(UiKind.Stack) { Key = "row" }.With(
                new UiNode(UiKind.StackItem) { Key = "name", Color = string.IsNullOrEmpty(material.Str("color")) ? "white" : material.Str("color"), FontSize = "125%", Width = "15%", Text = title },
                new UiNode(UiKind.StackItem) { Key = "elastic", Width = "10%", Color = elastic < 33 ? "red" : elastic < 66 ? "orange" : "green", Text = Loc.T(Tx.elasticity, TguiFormat.JsNumber(Math.Round(elastic, MidpointRounding.AwayFromZero))) },
                new UiNode(UiKind.StackItem) { Key = "price", Width = "15%", Underline = true, Tooltip = RangeText(minThreshold, material.Num("max_threshold")), Text = Loc.T(Tx.trading_at_cr, TguiFormat.FormatMoney(price)) });
            if (price < minThreshold)
                row.With(new UiNode(UiKind.StackItem) { Key = "stock", Width = "33%", Color = "grey", Text = Tx.material_price_critical_trading_temporar.Text });
            else
            {
                row.With(new UiNode(UiKind.StackItem) { Key = "stock", Width = "33%" }.With(
                    new UiNode(UiKind.Box) { Key = "trading", Color = quantity == 0 ? "grey" : "white", Text = Loc.T(Tx.sheets_of_trading, quantity != 0 ? TguiFormat.JsNumber(quantity) : Tx.zero.Text, name) },
                    new UiNode(UiKind.Box) { Key = "ordered", Bold = requested != 0, Color = requested > 0 ? "lightblue" : "white", Text = Loc.T(Tx.sheets_ordered, requested != 0 ? TguiFormat.JsNumber(requested) : Tx.zero.Text) }));
            }
            row.With(new UiNode(UiKind.StackItem) { Key = "trend", Width = "20%", Color = trend == "up" ? "green" : trend == "down" ? "red" : "white", Text = Loc.T(Tx.is_trending, title, trend) });

            var buttons = new UiNode(UiKind.StackItem) { Key = "buttons" };
            foreach (int amount in Quantities)
            {
                int qty = amount;
                buttons.With(new UiNode(UiKind.Button)
                {
                    Key = "buy:" + qty,
                    Disabled = catastrophe || price < minThreshold || creditBalance - totalOrderCost < price * qty * multiplier || requested + qty > quantity,
                    Tooltip = TguiFormat.JsNumber(price * qty),
                    Text = qty == 1 ? Tx.buy_1.Text : qty.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    OnClick = () => c.Act("buy", ("quantity", qty), ("material", name)),
                });
            }
            content.With(new UiNode(UiKind.Section) { Key = "material:" + index++ }.With(new UiNode(UiKind.Stack) { Key = "materialStack", Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "info", Width = "82%" }.With(row),
                buttons)));
        }

        content.With(new UiNode(UiKind.NoticeBox) { Key = "instructionsBox", Color = "info" }.With(new UiNode(UiKind.Collapsible) { Key = "instructions", Title = Tx.instructions.Text, Color = "blue" }.With(
            new UiNode(UiKind.Box)
            {
                Key = "text",
                Text = Tx.buy_orders_for_material_sheets_placed_he.Text,
            })));
        return c.Window(990, 615, null, content);
    }

    // tg: MatMarket.tsx:310
    private static UiNode MarketCrashModal() => new UiNode(UiKind.Modal) { Key = "crash", TextAlign = "center" }.With(
        new UiNode(UiKind.Box) { Key = "l1", Text = Tx.attention_the_market_has_crashed.Text },
        new UiNode(UiKind.Box) { Key = "l2", Text = Tx.all_materials_are_now_worthless.Text },
        new UiNode(UiKind.Box) { Key = "l3", Text = Tx.trading_circuit_breaker_has_been_engaged.Text },
        new UiNode(UiKind.Box) { Key = "l4", Bold = true, Text = Tx.do_not_panic_we_are_fixing_this.Text });

    // tg: MatMarket.tsx:330  rangeText
    private static string RangeText(double minPrice, double maxPrice) =>
        Loc.T(Tx.this_material_can_be_bought_and_sold, TguiFormat.FormatMoney(minPrice), TguiFormat.FormatMoney(maxPrice));

    // tgui-core's toTitleCase: each word capitalized
    private static string TitleCase(string text) => string.Join(' ', (text ?? "").Split(' ').Select(word => word.Length == 0 ? word : char.ToUpperInvariant(word[0]) + word[1..]));
}
