using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_OutfitEditor;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Ported from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/OutfitEditor.jsx, the Outfit-O-Tron 9000: the outfit's name
// with its rename, view-variables and save or delete buttons, and the slots of the outfit with the item in each (a click picks an item
// that fits the slot, Ctrl-click any item, the cross clears it). DEVIATION: the TSX draws the admin's dummy dimmed under the slots (a
// base64 picture); the client has none. An item's sprite is its icon file and state, drawn as a tg icon.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class OutfitEditor
{
    // tg: OutfitEditor.jsx:6
    public static UiNode Render(TguiContext c)
    {
        UiValue outfit = c.Data.Field("outfit");
        bool saveable = c.Data.Truthy("saveable");

        // tg: OutfitEditor.jsx:107 OutfitSlot
        UiNode OutfitSlot(string name, string icon, string slot)
        {
            UiValue currItem = outfit?.Field(slot);
            bool hasItem = currItem != null && currItem.Kind == UiValueKind.Object;
            return new UiNode(UiKind.StackItem) { Key = "slot:" + slot, Grow = 1, Width = "0px" }.With(new UiNode(UiKind.Stack) { Vertical = true }.With(
                new UiNode(UiKind.StackItem) { Key = "button" }.With(new UiNode(UiKind.Button)
                {
                    Key = "button-" + slot, Fluid = true, Bold = true, Icon = icon, Text = name,
                    Tooltip = Tx.click_to_pick_an_item_for_the.Text,
                    OnClickWith = click => c.Act(click.Ctrl ? "ctrlClick" : "click", ("slot", slot)),
                }),
                new UiNode(UiKind.StackItem) { Key = "sprite" }.With(new UiNode(UiKind.Stack) { Align = "center", Justify = "center" }.With(
                    hasItem ? new UiNode(UiKind.StackItem) { Key = "image" }.With(new UiNode(UiKind.Box)
                    {
                        Key = "image-" + slot, DmIcon = currItem.Str("icon"), DmIconState = currItem.Str("icon_state"), Tooltip = currItem.Str("desc"),
                    }) : new UiNode(UiKind.StackItem) { Key = "image" }.With(new UiNode(UiKind.Box) { Key = "no-image-" + slot, Height = "32px", Text = " " }),
                    hasItem ? new UiNode(UiKind.StackItem) { Key = "clear" }.With(new UiNode(UiKind.Button)
                    {
                        Key = "clear-" + slot, Icon = "times", Color = "transparent", Tooltip = Tx.clear_the_slot.Text, OnClick = () => c.Act("clear", ("slot", slot)),
                    }) : null)),
                new UiNode(UiKind.StackItem) { Key = "label" }.With(new UiNode(UiKind.Box)
                {
                    Key = "label-" + slot, Color = "label", TextAlign = "center", Tooltip = hasItem ? currItem.Str("path") : null,
                    Text = hasItem && currItem.Str("name").Length > 0 ? currItem.Str("name") : Tx.empty.Text,
                })));
        }

        UiNode SlotRow(string key, params UiNode[] slots) => new UiNode(UiKind.Stack) { Key = "row:" + key }.With(slots);

        // tg: OutfitEditor.jsx:19  the title: rename and the name, then the info, VV and save or delete buttons
        UiNode title = new UiNode(UiKind.Stack) { Align = "center" }.With(
            new UiNode(UiKind.StackItem) { Key = "rename", Grow = 1 }.With(new UiNode(UiKind.Stack) { Align = "center" }.With(
                new UiNode(UiKind.StackItem) { Key = "rename-button" }.With(new UiNode(UiKind.Button) { Key = "rename", Color = "transparent", Icon = "pencil-alt", Tooltip = Tx.rename_this_outfit.Text, OnClick = () => c.Act("rename") }),
                new UiNode(UiKind.StackItem) { Key = "name" }.With(new UiNode(UiKind.Box) { Text = outfit?.Str("name") ?? "" }))),
            new UiNode(UiKind.StackItem) { Key = "tools" }.With(new UiNode(UiKind.Stack).With(
                new UiNode(UiKind.StackItem) { Key = "info" }.With(new UiNode(UiKind.Button) { Key = "info", Color = "transparent", Icon = "info", Tooltip = Tx.ctrl_click_a_button_to_select_any.Text }),
                new UiNode(UiKind.StackItem) { Key = "vv" }.With(new UiNode(UiKind.Button) { Key = "vv", Icon = "code", Tooltip = Tx.edit_this_outfit_on_a_vv_window.Text, OnClick = () => c.Act("vv") }),
                new UiNode(UiKind.StackItem) { Key = "save" }.With(new UiNode(UiKind.Button)
                {
                    Key = "save", Color = saveable ? null : "bad", Icon = saveable ? "save" : "trash-alt",
                    Tooltip = saveable ? Tx.save_this_outfit_to_the_custom_outfit.Text : Tx.remove_this_outfit_from_the_custom_outfi.Text,
                    OnClick = () => c.Act(saveable ? "save" : "delete"),
                }))));

        return c.Window(380, 600, Tx.outfit_o_tron_9000.Text,
            new UiNode(UiKind.Section) { Key = "editor", Fill = true, Scrollable = true }.With(
                title,
                new UiNode(UiKind.Divider),
                new UiNode(UiKind.Stack) { Vertical = true }.With(
                    SlotRow("a", OutfitSlot(Tx.headgear.Text, "hard-hat", "head"), OutfitSlot(Tx.glasses.Text, "glasses", "glasses"), OutfitSlot(Tx.ears.Text, "headphones-alt", "ears")),
                    SlotRow("b", OutfitSlot(Tx.neck.Text, "stethoscope", "neck"), OutfitSlot(Tx.mask.Text, "theater-masks", "mask")),
                    SlotRow("c", OutfitSlot(Tx.uniform.Text, "tshirt", "uniform"), OutfitSlot(Tx.suit.Text, "user-tie", "suit"), OutfitSlot(Tx.gloves.Text, "mitten", "gloves")),
                    SlotRow("d", OutfitSlot(Tx.suit_storage.Text, "briefcase-medical", "suit_store"), OutfitSlot(Tx.back.Text, "shopping-bag", "back"), OutfitSlot(Tx.id.Text, "id-card-o", "id")),
                    SlotRow("e", OutfitSlot(Tx.belt.Text, "band-aid", "belt"), OutfitSlot(Tx.left_hand.Text, "hand-paper", "l_hand"), OutfitSlot(Tx.right_hand.Text, "hand-paper", "r_hand")),
                    SlotRow("f", OutfitSlot(Tx.shoes.Text, "socks", "shoes"), OutfitSlot(Tx.left_pocket.Text, "envelope-open-o", "l_pocket"), OutfitSlot(Tx.right_pocket.Text, "envelope-open-o", "r_pocket")))));
    }
}
