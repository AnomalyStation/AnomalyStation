using System.Collections.Generic;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/PreferencesMenu/preferences/features/game_preferences/*.tsx:
// each game preference's name, category, description and input kind (the feature objects' name, category, description and component).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
public static partial class PreferencesMenu
{
    // check: CheckboxInput, checkinv: CheckboxInputInverse, color: FeatureColorInput, number: slider or number input, dropdown: a dropdown, other: a component the page shows as text
    private static readonly Dictionary<string, (string Name, string Category, string Description, string Kind)> GameFeatures = new(StringComparer.Ordinal)
    {
        ["darkened_flash"] = ("Enable darkened flashes", "ACCESSIBILITY", "When toggled, being flashed will show a dark screen rather than a bright one.", "check"), // accessibility
        ["screen_shake_darken"] = ("Darken screen shake", "ACCESSIBILITY", "When toggled, experiencing screen shake will darken your screen.", "check"), // accessibility
        ["remove_double_click"] = ("Remove double click", "ACCESSIBILITY", "When toggled, actions that require a double click will instead offer alternatives, good if you have a not-so-functional mouse.", "check"), // accessibility
        ["min_recoil_multiplier"] = ("Cosmetic Recoil Strength", "ACCESSIBILITY", "Modifies the strength of cosmetic recoil's effect on your camera. 0 will disable cosmetic recoil entirely, though mechanical recoil will be unaffected.", "number"), // accessibility
        ["stair_indicator"] = ("Enable stair indicator", "ACCESSIBILITY", "When toggled, staircases will have a visual indicator showing which direction to walk to transition floors.", "check"), // accessibility
        ["twelve_hour"] = ("Twelve-Hour Clock", "ACCESSIBILITY", "When toggled, will replace many instances of real-world time with AM/PM instead.", "check"), // accessibility
        ["asaycolor"] = ("Admin chat color", "ADMIN", "The color of your messages in Adminsay.", "color"), // admin
        ["brief_outfit"] = ("Brief outfit", "ADMIN", "The outfit to gain when spawning as the briefing officer.", "dropdown"), // admin
        ["bypass_deadmin_in_centcom"] = ("Bypass deadmin options when in CentCom", "ADMIN", "Whether or not to always remain an admin when spawned in CentCom.", "check"), // admin
        ["fast_mc_refresh"] = ("Enable fast MC stat panel refreshes", "ADMIN", "Whether or not the MC tab of the Stat Panel refreshes fast. This is expensive so make sure you need it.", "check"), // admin
        ["ghost_roles_as_admin"] = ("Get ghost roles while adminned", "ADMIN", "If you de-select this, you will not get any ghost role pop-ups while adminned! Every single pop-up WILL never show up for you in an adminned state. However, this does not suppress notifications when you are a regular player (deadminned).", "check"), // admin
        ["comms_notification"] = ("Enable comms console sound", "ADMIN", null, "check"), // admin
        ["auto_deadmin_on_ready_or_latejoin"] = ("Auto deadmin - Ready or Latejoin", "ADMIN", "When enabled, you will automatically deadmin when you click to ready up or latejoin a round.", "check"), // admin
        ["ambientocclusion"] = ("Enable ambient occlusion", "GAMEPLAY", "Enable ambient occlusion, light shadows around characters.", "check"), // ambient_occlusion
        ["auto_fit_viewport"] = ("Auto fit viewport", "UI", null, "check"), // auto_fit_viewport
        ["broadcast_login_logout"] = ("Broadcast login/logout", "GAMEPLAY", "When enabled, disconnecting and reconnecting will announce to deadchat.", "check"), // broadcast_login_logout
        ["buttons_locked"] = ("Lock action buttons", "GAMEPLAY", "When enabled, action buttons will be locked in place.", "check"), // buttons_locked
        ["emissive_bloom"] = ("Emissive Bloom Strength", "GAMEPLAY", "How strong the bloom on emissive objects, such as computer screens, is. This has negligible performance impact.", "number"), // emissive_bloom
        ["clientfps"] = ("FPS", "GAMEPLAY", null, "other"), // fps
        ["ghost_accs"] = ("Ghost accessories", "GHOST", "Determines what adjustments your ghost will have.", "dropdown"), // ghost
        ["ghost_form"] = ("Ghosts form", "GHOST", "The appearance of your ghost. Requires BYOND membership.", "other"), // ghost
        ["ghost_hud"] = ("Ghost HUD", "GHOST", "Enable HUD buttons for ghosts.", "check"), // ghost
        ["ghost_orbit"] = ("Ghost orbit", "GHOST", "The shape in which your ghost will orbit. Requires BYOND membership.", "other"), // ghost
        ["ghost_others"] = ("Ghosts of others", "GHOST", "Do you want the ghosts of others to show up as their own setting, as their default sprites, or always as the default white ghost?", "dropdown"), // ghost
        ["inquisitive_ghost"] = ("Ghost inquisitiveness", "GHOST", "Clicking on something as a ghost will examine it.", "check"), // ghost
        ["ghost_roles"] = ("Get ghost roles", "GHOST", "If you de-select this, you will not get any ghost role pop-ups what-so-ever! Every single type of these pop-ups WILL be muted for you when you are ghosted. Very useful for those who find ghost roles or the pop-ups annoying, use at your own peril.", "check"), // ghost
        ["ghost_lighting"] = ("Ghost Lighting", "GHOST", "Effects the brightness of lights for ghosts", "dropdown"), // ghost_lighting
        ["hotkeys"] = ("Classic hotkeys", "GAMEPLAY", "When enabled, will revert to the legacy hotkeys, using the input bar rather than popups.", "checkinv"), // hotkeys
        ["itemoutline_pref"] = ("Item outlines", "GAMEPLAY", "When enabled, hovering over items will outline them.", "check"), // item_outlines
        ["chat_bankcard"] = ("Enable income updates", "CHAT", "Receive notifications for your bank account.", "check"), // legacy_chat_toggles
        ["chat_dead"] = ("Enable deadchat", "ADMIN", null, "check"), // legacy_chat_toggles
        ["chat_ghostears"] = ("Hear all messages", "GHOST", "When enabled, you will be able to hear all speech as a ghost. When disabled, you will only be able to hear nearby speech.", "check"), // legacy_chat_toggles
        ["chat_ghostlaws"] = ("Enable law change updates", "GHOST", "When enabled, be notified of any new law changes as a ghost.", "check"), // legacy_chat_toggles
        ["chat_ghostpda"] = ("Enable PDA notifications", "GHOST", "When enabled, be notified of any PDA messages as a ghost.", "check"), // legacy_chat_toggles
        ["chat_ghostradio"] = ("Enable radio", "GHOST", "When enabled, be notified of any radio messages as a ghost.", "check"), // legacy_chat_toggles
        ["chat_ghostsight"] = ("See all emotes", "GHOST", "When enabled, see all emotes as a ghost.", "check"), // legacy_chat_toggles
        ["chat_ghostwhisper"] = ("See all whispers", "GHOST", "When enabled, you will be able to hear all whispers as a ghost. When disabled, you will only be able to hear nearby whispers.", "check"), // legacy_chat_toggles
        ["chat_login_logout"] = ("See login/logout messages", "GHOST", "When enabled, be notified when a player logs in or out.", "check"), // legacy_chat_toggles
        ["chat_ooc"] = ("Enable OOC", "CHAT", null, "check"), // legacy_chat_toggles
        ["chat_prayer"] = ("Listen to prayers", "ADMIN", null, "check"), // legacy_chat_toggles
        ["chat_pullr"] = ("Enable pull request notifications", "CHAT", "Be notified when a pull request is made, closed, or merged.", "check"), // legacy_chat_toggles
        ["admin_ignore_cult_ghost"] = ("Prevent being summoned as a cult ghost", "ADMIN", "When enabled and observing, prevents Spirit Realm from forcing you into a cult ghost.", "check"), // legacy_toggles
        ["announce_login"] = ("Announce login", "ADMIN", "Admins will be notified when you login.", "check"), // legacy_toggles
        ["combohud_lighting"] = ("Enable fullbright Combo HUD", "ADMIN", null, "check"), // legacy_toggles
        ["deadmin_always"] = ("Auto deadmin - Always", "ADMIN", "When enabled, you will automatically deadmin.", "check"), // legacy_toggles
        ["deadmin_antagonist"] = ("Auto deadmin - Antagonist", "ADMIN", "When enabled, you will automatically deadmin as an antagonist.", "check"), // legacy_toggles
        ["deadmin_position_head"] = ("Auto deadmin - Head of Staff", "ADMIN", "When enabled, you will automatically deadmin as a head of staff.", "check"), // legacy_toggles
        ["deadmin_position_security"] = ("Auto deadmin - Security", "ADMIN", "When enabled, you will automatically deadmin as a member of security.", "check"), // legacy_toggles
        ["deadmin_position_silicon"] = ("Auto deadmin - Silicon", "ADMIN", "When enabled, you will automatically deadmin as a silicon.", "check"), // legacy_toggles
        ["disable_arrivalrattle"] = ("Notify for new arrivals", "GHOST", "When enabled, you will be notified as a ghost for new crew.", "checkinv"), // legacy_toggles
        ["disable_deathrattle"] = ("Notify for deaths", "GHOST", "When enabled, you will be notified as a ghost whenever someone dies.", "checkinv"), // legacy_toggles
        ["member_public"] = ("Publicize BYOND membership", "CHAT", "When enabled, a BYOND logo will be shown next to your name in OOC.", "check"), // legacy_toggles
        ["sound_adminhelp"] = ("Enable adminhelp sounds", "ADMIN", null, "check"), // legacy_toggles
        ["sound_prayers"] = ("Enable prayer sound", "ADMIN", null, "check"), // legacy_toggles
        ["split_admin_tabs"] = ("Split admin tabs", "ADMIN", "When enabled, will split the 'Admin' panel into several tabs.", "check"), // legacy_toggles
        ["disable_lobby_transparency"] = ("Disable Lobby-menu Transparency", "UI", "Prevent admins from making the lobby screen transparent.", "check"), // lobby_menu
        ["mod_select"] = ("MOD active module key", "GAMEPLAY", "The key you need to use an active MODsuit module.", "dropdown"), // mod_select
        ["multiz_parallax"] = ("Enable multi-z parallax", "GAMEPLAY", "Enable multi-z parallax, for a 3D effect.", "check"), // multiz_parallax
        ["multiz_performance"] = ("Multi-Z Depth", "GAMEPLAY", "How many Multi-Z levels are rendered before they start getting culled. Decrease this to improve performance in case of lag on multi-z maps.", "dropdown"), // multiz_performance
        ["ooccolor"] = ("OOC color", "CHAT", "The color of your OOC messages.", "color"), // ooc
        ["parallax"] = ("Parallax (fancy space)", "GAMEPLAY", null, "dropdown"), // parallax
        ["particle_weather"] = ("Enable fancy (particle) weather (AMD GPU incompatible)", "GAMEPLAY", "Enable fancy particle weather. Incompatible with AMD GPUs and will cause heavy lag on them due to a BYOND bug.", "check"), // particle_weather
        ["pixel_size"] = ("Pixel Scaling", "UI", null, "dropdown"), // pixel_size
        ["preferred_map"] = ("Preferred map", "GAMEPLAY", "During map rotation, prefer this map be chosen. This does not affect the map vote, only random rotation when a vote is not held.", "dropdown"), // preferred_map
        ["chat_on_map"] = ("Enable Runechat", "RUNECHAT", "Chat messages will show above heads.", "check"), // runechat
        ["see_chat_non_mob"] = ("Enable Runechat on objects", "RUNECHAT", "Chat messages will show above objects when they speak.", "check"), // runechat
        ["chat_on_ghosts"] = ("Enable Runechat on ghosts", "RUNECHAT", "Chat messages will show above ghosts when they speak.", "check"), // runechat
        ["see_rc_emotes"] = ("Enable Runechat emotes", "RUNECHAT", "Emotes will show above heads.", "check"), // runechat
        ["max_chat_length"] = ("Max chat length", "RUNECHAT", "The maximum length a Runechat message will show as.", "number"), // runechat
        ["scaling_method"] = ("Scaling method", "UI", null, "dropdown"), // scaling_method
        ["widescreenpref"] = ("Enable widescreen", "UI", null, "check"), // screen_size
        ["fullscreen_mode"] = ("Toggle Fullscreen", "UI", "Toggles Fullscreen for the game, can also be toggled with F11.", "check"), // screen_size
        ["screentip_color"] = ("Screentips: Screentips color", "UI", "The color of screen tips, the text you see when hovering over something.", "color"), // screentips
        ["screentip_images"] = ("Screentips: Allow images", "UI", "When enabled, screentip hints use images for the mouse button rather than LMB/RMB.", "check"), // screentips
        ["screentip_pref"] = ("Screentips: Enable screentips", "UI", "Enables screen tips, the text you see when hovering over something. When set to \"Only with tips\", will only show when there is more information than just the name, such as what right-clicking it does.", "dropdown"), // screentips
        ["sound_ambience_volume"] = ("Ambience volume", "SOUND", "Ambience refers to the more noticeable ambient sounds that play on occasion.", "number"), // sounds
        ["sound_breathing"] = ("Enable breathing sounds", "SOUND", "When enabled, hear breathing sounds when using internals.", "check"), // sounds
        ["sound_announcements"] = ("Enable announcement sounds", "SOUND", "When enabled, hear sounds for command reports, notices, etc.", "check"), // sounds
        ["sound_ghost_poll_prompt"] = ("Ghost poll prompt", "SOUND", "Choose which sound prompt to play on getting ghost polls.", "dropdown"), // sounds
        ["sound_ghost_poll_prompt_volume"] = ("Ghost poll prompt volume", "SOUND", "The volume that ghost poll prompts will play at.", "number"), // sounds
        ["sound_combatmode"] = ("Enable combat mode sound", "SOUND", "When enabled, hear sounds when toggling combat mode.", "check"), // sounds
        ["sound_instruments"] = ("Instruments volume", "SOUND", "Volume of instruments.", "number"), // sounds
        ["sound_jukebox"] = ("Jukebox volume", "SOUND", "Volume of jukebox tracks.", "number"), // sounds
        ["sound_tts"] = ("Enable TTS", "SOUND", "When enabled, be able to hear text-to-speech sounds in game. When set to \"Blips\", text to speech will be replaced with blip sounds based on the voice.", "dropdown"), // sounds
        ["sound_tts_radio"] = ("Enable TTS Over Radio", "SOUND", "When enabled, be able to hear text-to-speech sounds in game over radio channels. When set to \"Departmental Radio Only\", text to speech over the radio will only play for departmental radio channels. Anything that isn't Common. When disabled, text to speech will not play over radio sources.", "dropdown"), // sounds
        ["sound_tts_hear_self_radio"] = ("Enable TTS Hear Self Over Radio", "SOUND", "When enabled, hear yourself over the radio when Text to Speech and TTS Over Radio is enabled.", "check"), // sounds
        ["sound_tts_volume"] = ("TTS Volume", "SOUND", "The volume that the text-to-speech sounds will play at.", "number"), // sounds
        ["sound_tts_radio_volume"] = ("TTS Radio Volume", "SOUND", "The volume that radio text-to-speech sounds will play at. This is independent of regular TTS volume.", "number"), // sounds
        ["sound_lobby_volume"] = ("Lobby music volume", "SOUND", null, "number"), // sounds
        ["sound_midi"] = ("Admin music volume", "SOUND", "Volume of admin musics.", "number"), // sounds
        ["sound_ship_ambience_volume"] = ("Ship ambience volume", "SOUND", "Ship ambience refers to the low ambient buzz that plays on loop.", "number"), // sounds
        ["sound_achievement"] = ("Achievement unlock sound", "SOUND", "The sound that's played when unlocking an achievement. If disabled, no sound will be played.", "dropdown"), // sounds
        ["sound_radio_noise"] = ("Radio sound volume", "SOUND", "Volume of the bloops that play when a radio message is said or received.", "number"), // sounds
        ["sound_ai_vox"] = ("AI VOX announcements volume", "SOUND", "Volume of vocal AI announcements (also known as \"VOX\").", "number"), // sounds
        ["status_bar"] = ("Enable status bar", "UI", "When toggled, a bar at the bottom left of the screen will display the name of what your mouse cursor is hovering over.", "check"), // status_bar
        ["tgui_input"] = ("Input: Enable TGUI", "UI", "Renders input boxes in TGUI.", "check"), // tgui
        ["tgui_input_large"] = ("Input: Larger buttons", "UI", "Makes TGUI buttons less traditional, more functional.", "check"), // tgui
        ["tgui_input_swapped"] = ("Input: Swap Submit/Cancel buttons", "UI", "Makes TGUI buttons less traditional, more functional.", "check"), // tgui
        ["tgui_lock"] = ("Lock TGUI to main monitor", "UI", "Locks TGUI windows to your main monitor.", "check"), // tgui
        ["tgui_unlimited_windows"] = ("Uncap TGUI window limit", "UI", "Disables the window limit for TGUI windows. Having more than 5 windows open can tank performance on lower end computers.", "check"), // tgui
        ["ui_scale"] = ("Toggle UI scaling", "UI", "If UIs should scale up to match your monitor scaling.", "check"), // tgui
        ["tgui_say_light_mode"] = ("Say: Light mode", "UI", "Sets TGUI Say to use a light mode.", "check"), // tgui
        ["enable_tips"] = ("Enable tooltips", "TOOLTIPS", "Do you want to see tooltips when hovering over items?", "check"), // tooltips
        ["tip_delay"] = ("Tooltip delay (in milliseconds)", "TOOLTIPS", "How long should it take to see a tooltip when hovering over items?", "number"), // tooltips
        ["typingIndicator"] = ("Enable typing indicators for self", "GAMEPLAY", "Enable typing indicators that show you're typing a message.", "check"), // typing_indicator
        ["UI_style"] = ("UI Style", "UI", null, "other"), // ui_style
        ["windowflashing"] = ("Enable window flashing", "UI", "When toggled, some important events will make your game icon flash on your task tray.", "check"), // window_flashing
    };
}
