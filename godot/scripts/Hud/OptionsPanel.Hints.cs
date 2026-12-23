using Godot;
using Anomaly.Client.Shared;
using Tx = Anomaly.Client.Texts.client_Hud_OptionsPanel_Hints;

namespace Anomaly.Client.Hud;

public partial class OptionsPanel
{
    // DV760: hints beside the crosshair and over the hands, under HUD.
    private void AddHintRows(VBoxContainer ui, PlayOptions options)
    {
        var hintMode = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        hintMode.AddItem(Tx.off_the_name_only.Text, (int)HintMode.Off);
        hintMode.AddItem(Tx.classic_tgs_keyed_actions.Text, (int)HintMode.Classic);
        hintMode.AddItem(Tx.basic_the_main_actions.Text, (int)HintMode.Basic);
        hintMode.AddItem(Tx.all_every_action.Text, (int)HintMode.All);
        hintMode.Selected = hintMode.GetItemIndex((int)options.Hints);
        hintMode.ItemSelected += index => Apply(() => options.Hints = (HintMode)hintMode.GetItemId((int)index));
        ui.AddChild(Row(Tx.actions_listed_beside_the_crosshair.Text, hintMode));
        ui.AddChild(Check(Tx.hints_beside_the_crosshair.Text, options.CrosshairHints, v => options.CrosshairHints = v));
        ui.AddChild(Check(Tx.held_items_hint_strip_over_the_hands.Text, options.HeldStrip, v => options.HeldStrip = v));
        ui.AddChild(Check(Tx.show_the_keys.Text, options.HintKeys, v => options.HintKeys = v));
        ui.AddChild(Check(Tx.text_only_no_chips_boxes_or_backgrounds.Text, options.HintTextOnly, v => options.HintTextOnly = v));
        ui.AddChild(Slider(Tx.hint_opacity.Text, 10, 100, 5, options.HintOpacityPercent, v => options.HintOpacityPercent = (int)v, "%"));
    }
}
