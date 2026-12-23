using System.Collections.Generic;
using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_MineBot;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/MineBot.tsx: the minebot's settings window
// (modules/mob/living/basic/minebots/minebot.dm ui_data): its name, picture and colour, health, mode, the repair, mine and
// auto-protect toggles and the distance it keeps. The picture is tg's sprite drawn from the icon and state the server sends
// (DV496). Engine-free (compiled into the tests too). Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class MineBot
{
    // tg: MineBot.tsx:35
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        string botName = data.Str("bot_name");
        bool botMode = data.Truthy("bot_mode");

        // tg: MineBot.tsx:55  possibleColorList / selectedColor (useState(possibleColorList[bot_color]))
        var colors = new List<(string Name, string Value)>();
        foreach (UiValue color in data.Arr("possible_colors"))
            colors.Add((color.Str("color_name"), color.Get("color_value") is { IsNull: false } value ? value.Text : null));
        string selectedName = c.UseState("color", data.Str("bot_color"));
        UiValue picture = data.Get("bot_icon");

        UiNode appearance = new UiNode(UiKind.Section)
        {
            Key = "appearance",
            TextAlign = "center",
            Title = botName,
            // tg: MineBot.tsx:78  <Button.Input buttonText="Rename" ...>
            Buttons = new UiNode(UiKind.Input)
            {
                Key = "rename", Tooltip = Tx.rename.Text, TextValue = botName,
                OnCommit = value => c.Act("set_name", ("chosen_name", value ?? "")),
            },
        }.With(new UiNode(UiKind.Stack) { Key = "appearance-body", Vertical = true }.With(
            new UiNode(UiKind.StackItem) { Key = "picture" }.With(picture is { IsNull: false }
                ? new UiNode(UiKind.Box) { Key = "icon", DmIcon = picture.Str("icon"), DmIconState = picture.Str("icon_state"), Width = "160px", Height = "160px" }
                : null),
            new UiNode(UiKind.StackItem) { Key = "color-picker" }.With(new UiNode(UiKind.Dropdown)
            {
                Key = "color", Width = "65%", TextValue = selectedName, Options = colors.Select(x => x.Name).ToList(),
                OnSelected = selected => c.SetState("color", selected),
            }),
            new UiNode(UiKind.StackItem) { Key = "apply", TextAlign = "center" }.With(new UiNode(UiKind.Button)
            {
                Key = "apply-color", TextAlign = "center", Width = "50%", Text = Tx.apply_color.Text,
                OnClick = () => c.Act("set_color", ("chosen_color", colors.Find(x => x.Name == selectedName).Value))
            })));

        UiNode toggle(string key, string action, string text) => new UiNode(UiKind.Button)
        {
            Key = key, TextAlign = "center", Width = "50%", Text = text, OnClick = () => c.Act(action),
        };
        UiNode configuration = new UiNode(UiKind.Section) { Key = "configuration", Title = Tx.configurations.Text }.With(new UiNode(UiKind.LabeledList).With(
            new UiNode(UiKind.LabeledItem) { Key = "health", Label = Tx.health.Text }.With(new UiNode(UiKind.ProgressBar)
            {
                Key = "health-bar", Value = data.Num("bot_health"), MinValue = 0, MaxValue = data.Num("bot_maxhealth"), Color = "white",
            }),
            new UiNode(UiKind.LabeledItem) { Key = "mode", Label = Tx.mode.Text }.With(toggle("toggle-mode", "toggle_mode", botMode ? Tx.combat.Text : Tx.safe.Text)),
            new UiNode(UiKind.LabeledItem) { Key = "repair", Label = Tx.repair_node_drones.Text }.With(toggle("toggle-repair", "toggle_repair", data.Truthy("repair_node_drone") ? Tx.repair.Text : Tx.ignore.Text)),
            new UiNode(UiKind.LabeledItem) { Key = "mines", Label = Tx.plant_mines.Text }.With(toggle("toggle-mines", "toggle_mines", data.Truthy("plant_mines") ? Tx.on.Text : Tx.off.Text)),
            new UiNode(UiKind.LabeledItem) { Key = "defend", Label = Tx.auto_protect.Text }.With(toggle("toggle-defend", "toggle_defend", data.Truthy("auto_defend") ? Tx.on.Text : Tx.off.Text)),
            new UiNode(UiKind.LabeledItem) { Key = "distance", Label = Tx.distance_to_maintain.Text }.With(new UiNode(UiKind.NumberInput)
            {
                Key = "distance-input", Width = "50%", Value = data.Num("bot_maintain_distance"), MinValue = 0, MaxValue = 5, Step = 1,
                OnChange = value => c.Act("change_min_distance", ("distance", value)),
            })));

        // tg: MineBot.tsx:50  <Window title="Minebot Settings" width={625} height={328} theme="hackerman">
        c.WindowTheme = "hackerman";
        return c.Window(625, 328, Tx.minebot_settings.Text, new UiNode(UiKind.Stack) { Key = "body" }.With(
            new UiNode(UiKind.StackItem) { Key = "appearance-item", Width = "50%" }.With(appearance),
            new UiNode(UiKind.StackItem) { Key = "configuration-item", Width = "50%", TextAlign = "center" }.With(configuration)));
    }
}
