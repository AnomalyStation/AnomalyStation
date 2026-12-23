using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_OutfitManager;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Ported from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/OutfitManager.jsx, the Outfit Manager: the custom outfits with
// their edit, save-to-file and delete buttons, and the load, copy and new buttons.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class OutfitManager
{
    // tg: OutfitManager.jsx:6
    public static UiNode Render(TguiContext c)
    {
        UiNode HeaderButton(string key, string icon, string tooltip, string action) => new UiNode(UiKind.Button)
        {
            Key = key, Icon = icon, Tooltip = tooltip, OnClick = () => c.Act(action),
        };

        var rows = new List<UiNode>();
        foreach (UiValue outfit in c.Data.Arr("outfits"))
        {
            string reference = outfit.Str("ref");
            rows.Add(new UiNode(UiKind.StackItem) { Key = "outfit:" + reference }.With(new UiNode(UiKind.Stack).With(
                new UiNode(UiKind.StackItem) { Key = "edit", Grow = 1 }.With(new UiNode(UiKind.Button)
                {
                    Key = "edit-button", Fluid = true, Text = outfit.Str("name"), OnClick = () => c.Act("edit", ("outfit", reference)),
                }),
                new UiNode(UiKind.StackItem) { Key = "save" }.With(new UiNode(UiKind.Button)
                {
                    Key = "save-button", Icon = "save", Tooltip = Tx.save_this_outfit_to_a_file.Text, OnClick = () => c.Act("save", ("outfit", reference)),
                }),
                new UiNode(UiKind.StackItem) { Key = "delete" }.With(new UiNode(UiKind.Button)
                {
                    Key = "delete-button", Icon = "trash-alt", Color = "bad", Tooltip = Tx.delete_this_outfit.Text, OnClick = () => c.Act("delete", ("outfit", reference)),
                }))));
        }

        return c.Window(300, 300, Tx.outfit_manager.Text,
            new UiNode(UiKind.Section)
            {
                Key = "manager", Fill = true, Scrollable = true, Title = Tx.custom_outfit_manager.Text,
                Buttons = new UiNode(UiKind.Fragment).With(
                    HeaderButton("load", "file-upload", Tx.load_an_outfit_from_its_json_text.Text, "load"),
                    HeaderButton("copy", "copy", Tx.copy_an_already_existing_outfit.Text, "copy"),
                    HeaderButton("new", "plus", Tx.create_a_new_outfit.Text, "new")),
            }.With(new UiNode(UiKind.Stack) { Vertical = true }.With(rows)));
    }
}
