using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_GhostMenu;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/GhostMenu.tsx (silicons SI6, D326). DEVIATION(DV390):
// the Extra View Distance input is left out (a 2D client's wider view; the first-person client has none).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class GhostMenu
{
    // tg: GhostMenu.tsx:41
    public static UiNode Render(TguiContext c)
    {
        UiValue data = c.Data;
        bool hasFun = data.Truthy("has_fun"), canBoo = data.Truthy("can_boo");
        // tg: GhostMenu.tsx:48  the window's title bar buttons (Boo! and Possess): a row over the content here
        UiNode fun = !hasFun ? null : new UiNode(UiKind.Stack) { Key = "fun" }.With(
            new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Button) { Key = "boo", Disabled = !canBoo, Text = Tx.boo.Text, Tooltip = Tx.haunts_things_near_you_with_a_cooldown.Text, OnClick = () => c.Act("boo") }),
            new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Button) { Key = "possess", Text = Tx.possess.Text, Tooltip = Tx.allows_you_to_possess_any_non_sentient.Text, OnClick = () => c.Act("possess") }));
        return c.Window(500, 630, Tx.ghost_menu.Text, fun,
            new UiNode(UiKind.Stack) { Key = "main", Fill = true }.With(
                new UiNode(UiKind.StackItem) { Key = "left", Width = "40%" }.With(
                    new UiNode(UiKind.Section) { Key = "round", Title = Tx.player_round_info.Text }.With(RoundSection(c)),
                    new UiNode(UiKind.Section) { Key = "huds", Title = Tx.huds.Text }.With(HudSection(c)),
                    new UiNode(UiKind.Section) { Key = "settings", Title = Tx.ghost_settings.Text }.With(GhostSettingsSection(c))),
                new UiNode(UiKind.StackItem) { Key = "right", Width = "60%" }.With(NotificationPreferences(c))));
    }

    // tg: GhostMenu.tsx:90
    private static UiNode RoundSection(TguiContext c)
    {
        string bodyName = c.Data.Field("body_name") is { Kind: UiValueKind.String } b ? b.AsStr() : null;
        return new UiNode(UiKind.Fragment).With(
            string.IsNullOrEmpty(bodyName) ? null : new UiNode(UiKind.ImageButton)
            {
                Key = "return_to_body",
                Fluid = true,
                DmIcon = "icons/mob/simple/mob.dmi",
                DmIconState = "ghost",
                Tooltip = Tx.click_to_re_enter_your_corpse.Text,
                OnClick = () => c.Act("return_to_body"),
                Buttons = c.ButtonConfirm("dnr", new UiNode(UiKind.Button) { Icon = "ghost", Tooltip = Tx.become_unable_to_be_resusitated_permanen.Text, OnClick = () => c.Act("DNR") }),
            }.With(new UiNode(UiKind.Box) { FontSize = "11px", Text = Loc.T(Tx.re_enter, bodyName) }),
            new UiNode(UiKind.ImageButton) { Key = "crew_manifest", Fluid = true, DmIcon = "icons/obj/machines/wallmounts.dmi", DmIconState = "newscaster_off", OnClick = () => c.Act("crew_manifest") }.With(new UiNode(UiKind.Box) { FontSize = "11px", Text = Tx.view_crew_manifest.Text }),
            new UiNode(UiKind.ImageButton) { Key = "signup_pai", Fluid = true, DmIcon = "icons/obj/aicards.dmi", DmIconState = "pai", OnClick = () => c.Act("signup_pai") }.With(new UiNode(UiKind.Box) { FontSize = "11px", Text = Tx.sign_up_as_pai.Text }));
    }

    // tg: GhostMenu.tsx:136
    private static UiNode HudSection(TguiContext c)
    {
        var stack = new UiNode(UiKind.Stack) { Vertical = true };
        foreach (UiValue hud in c.Data.Arr("hud_info"))
        {
            bool enabled = hud.Truthy("enabled");
            double flag = hud.Num("flag");
            stack.With(new UiNode(UiKind.StackItem) { Key = hud.Str("name") }.With(new UiNode(UiKind.Button)
            {
                Fluid = true,
                Icon = enabled ? "check" : "times",
                Color = enabled ? "good" : "bad",
                Tooltip = hud.Str("tooltip"),
                Text = hud.Str("name"),
                OnClick = () => c.Act("toggle_visibility", ("toggling", flag)),
            }));
        }
        if (!c.Data.Truthy("lag_switch_on"))
            stack.With(new UiNode(UiKind.Button) { Key = "tray", Text = Tx.t_ray_scan.Text, Tooltip = Tx.performs_a_t_ray_scan_where_you.Text, OnClick = () => c.Act("tray_scan") });
        return stack;
    }

    // tg: GhostMenu.tsx:166
    private static UiNode GhostSettingsSection(TguiContext c)
    {
        string current = c.Data.Str("current_darkness");
        string[] levels = c.Data.Arr("darkness_levels").Select(v => v.AsStr()).ToArray();
        return new UiNode(UiKind.Stack) { Vertical = true }.With(
            new UiNode(UiKind.StackItem) { Key = "darkness" }.With(new UiNode(UiKind.Dropdown)
            {
                Key = "darkness",
                Options = levels,
                TextValue = current,
                OnSelected = value => c.Act("darkness", ("darkness_level", value)),
            }),
            new UiNode(UiKind.StackItem) { Key = "restore" }.With(new UiNode(UiKind.Button)
            {
                Fluid = true,
                Text = Tx.restore_ghost_character.Text,
                Tooltip = Tx.restores_your_ghost_characters_appearanc.Text,
                OnClick = () => c.Act("restore_appearance"),
            }));
    }

    // tg: GhostMenu.tsx:217
    private static UiNode NotificationPreferences(TguiContext c)
    {
        IReadOnlyList<UiValue> notifications = c.Data.Arr("notification_data");
        if (notifications.Count == 0)
            return new UiNode(UiKind.Box) { Text = Tx.no_notifications.Text };
        var ignores = notifications.OrderBy(n => Loc.T(n.Str("desc")).ToLowerInvariant(), StringComparer.Ordinal).ToList();
        return new UiNode(UiKind.Section)
        {
            Key = "notifications",
            Scrollable = true,
            Fill = true,
            Title = Tx.ghost_role_notifications.Text,
            Buttons = new UiNode(UiKind.Fragment).With(
                new UiNode(UiKind.Button) { Key = "turn_all_on", Icon = "check", Color = "good", Tooltip = Tx.enable_all_notifications.Text, OnClick = () => c.Act("turn_all_on") },
                new UiNode(UiKind.Button) { Key = "turn_all_off", Icon = "times", Color = "bad", Tooltip = Tx.disable_all_notifications.Text, OnClick = () => c.Act("turn_all_off") }),
        }.With(ignores.Select(ignore =>
        {
            bool enabled = ignore.Truthy("enabled");
            string key = ignore.Str("key");
            return new UiNode(UiKind.Button)
            {
                Key = "notify:" + key,
                Fluid = true,
                Icon = enabled ? "times" : "check",
                Color = enabled ? "bad" : "good",
                Text = ignore.Str("desc"),
                OnClick = () => c.Act("change_notification", ("key", key)),
            };
        }));
    }
}
