using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_NtosCouponMaster;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/NtosCouponMaster.tsx (gaps P4b, D298: the Coupon Master
// app): the code field, the redeemed and the printed coupons. tgui's placeholder is the field's Tooltip (the kit's Input shows its
// Tooltip as one). Engine-free (compiled into the tests too).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class NtosCouponMaster
{
    // tg: NtosCouponMaster.tsx:18
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        if (!data.Truthy("valid_id"))
            return NtosWindow.Render(c, 400, 400, null, new UiNode(UiKind.NoticeBox) { Key = "no-id", Color = "danger", Text = Tx.no_valid_bank_account_detected_insert_a.Text });

        UiNode Coupons(string key, string title, string field)
        {
            var section = new UiNode(UiKind.Section) { Key = key, Title = title };
            int index = 0;
            foreach (UiValue coupon in data.Get(field).Items)
                section.With(new UiNode(UiKind.Box) { Key = "coupon:" + index++, Candystripe = true, Text = Loc.T(Tx.off, coupon.Str("goody"), coupon.Str("discount")) });
            return section;
        }

        return NtosWindow.Render(c, 400, 400, null,
            new UiNode(UiKind.NoticeBox) { Key = "info", Color = "info", Text = Tx.you_can_print_redeemed_coupons_by_right.Text },
            new UiNode(UiKind.Input)
            {
                Key = "code",
                FontSize = 1.2,
                Tooltip = Tx.insert_your_coupon_code_here.Text,
                TextValue = "",
                OnCommit = value => c.Act("redeem", ("code", value)),
            },
            Coupons("redeemed", Tx.redeemed_coupons.Text, "redeemed_coupons"),
            Coupons("printed", Tx.printed_coupons.Text, "printed_coupons"));
    }
}
