using System;
using System.Linq;

namespace Anomaly.Client.Shared;

/// <summary>
/// DEVIATION(DV1112): the kinds of interface text whose font the player picks apart (Settings → Accessibility → Fonts). The stats corner and the
/// version line keep Grand9K Pixel and are not among them.
/// </summary>
public enum FontRole : byte
{
    Hotbar, KeyCaps, ActionBar, ThingsGrid, Radial, Screentips, Tooltips, Balloons, ProgressBars, Minimap, HudText,
    ChatLog, ChatOverlay, ChatTabs, Guidebook,
    EscHeadings, EscText,
    SettingsHeadings, SettingsButtons, SettingsText,
    TguiTitles, TguiText, LobbyTitles, LobbyText, HudWindowTitles, HudWindowText, GuidebookHeadings,
}

/// <summary>The fonts on offer for a <see cref="FontRole"/>, each role's default and its options file key.</summary>
public static class FontRoles
{
    public const string Default = "default", Grand9K = "Grand9K", Pixellari = "Pixellari", Verdana = "Verdana";

    /// <summary>"default" (the role's own), tg's two pixel faces, then tg's chat panel's system fonts (tgui-panel settings/constants.ts FONTS).</summary>
    public static readonly string[] Fonts =
    {
        Default, Grand9K, Pixellari, Verdana, "Arial", "Arial Black", "Comic Sans MS", "Impact", "Lucida Sans Unicode", "Tahoma", "Trebuchet MS",
        "Courier New", "Lucida Console",
    };

    public static readonly FontRole[] All = Enum.GetValues<FontRole>();

    /// <summary>
    /// The font a role draws in when the player left it on "default": tg's pixel faces for the HUD's labels, the chat's tabs and buttons and the
    /// windows' titles (Pixellari; Grand9K for the character and job windows' and the HUD's own windows' titles); tg's Verdana (tgui's base font and the chat's default) for
    /// what is read at length (the chat, the guidebook, the windows' text, the HUD's own windows, hover tooltips); the Esc menu as tg's (Pixellari headings
    /// and buttons, Grand9K text); Settings, the guidebook's headings and the HUD's own short text (the Stat Panel button, the cursor mode hint, the balloon alerts under the crosshair) in Grand9K.
    /// </summary>
    public static string DefaultOf(FontRole role) => role switch
    {
        FontRole.Hotbar or FontRole.KeyCaps or FontRole.ActionBar or FontRole.ThingsGrid or FontRole.Radial or FontRole.Screentips
            or FontRole.ProgressBars or FontRole.Minimap or FontRole.ChatTabs or FontRole.EscHeadings or FontRole.TguiTitles => Pixellari,
        FontRole.LobbyTitles or FontRole.HudWindowTitles or FontRole.GuidebookHeadings or FontRole.HudText or FontRole.Balloons or FontRole.EscText or FontRole.SettingsHeadings or FontRole.SettingsButtons or FontRole.SettingsText => Grand9K,
        _ => Verdana,
    };

    /// <summary>The role's options file key, after "font.": its name in snake case.</summary>
    public static string IdOf(FontRole role) => role switch
    {
        FontRole.Hotbar => "hotbar", FontRole.KeyCaps => "key_caps", FontRole.ActionBar => "action_bar", FontRole.ThingsGrid => "things_grid",
        FontRole.Radial => "radial", FontRole.Screentips => "screentips", FontRole.Tooltips => "tooltips", FontRole.Balloons => "balloons",
        FontRole.ProgressBars => "progress_bars", FontRole.Minimap => "minimap", FontRole.HudText => "hud_text", FontRole.ChatLog => "chat_log", FontRole.ChatOverlay => "chat_overlay", FontRole.ChatTabs => "chat_tabs",
        FontRole.Guidebook => "guidebook", FontRole.EscHeadings => "esc_headings", FontRole.EscText => "esc_text",
        FontRole.SettingsHeadings => "settings_headings", FontRole.SettingsButtons => "settings_buttons", FontRole.SettingsText => "settings_text",
        FontRole.TguiTitles => "window_titles", FontRole.TguiText => "window_text", FontRole.LobbyTitles => "lobby_titles", FontRole.LobbyText => "lobby_text",
        FontRole.HudWindowTitles => "hud_window_titles", FontRole.HudWindowText => "hud_window_text", FontRole.GuidebookHeadings => "guidebook_headings",
        _ => role.ToString().ToLowerInvariant(),
    };

    private static readonly System.Collections.Generic.Dictionary<string, FontRole> ById = All.ToDictionary(IdOf);

    /// <summary>The role an options file key (after "font.") names.</summary>
    public static bool TryParse(string id, out FontRole role) => ById.TryGetValue(id, out role);

    /// <summary>The font the role draws in: the player's choice, or the role's default.</summary>
    public static string Resolve(FontRole role, string choice) => string.IsNullOrEmpty(choice) || choice == Default ? DefaultOf(role) : choice;
}
