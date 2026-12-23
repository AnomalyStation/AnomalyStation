using System.Collections.Generic;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_PreferencesMenu_GameFeatures;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/PreferencesMenu/preferences/features/game_preferences/*.tsx:
// each game preference's name, category, description and input kind (the feature objects' name, category, description and component).
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
public static partial class PreferencesMenu
{
    // check: CheckboxInput, checkinv: CheckboxInputInverse, color: FeatureColorInput, number: slider or number input, dropdown: a dropdown, other: a component the page shows as text
    private static readonly Dictionary<string, (string Name, string Category, string Description, string Kind)> GameFeatures = new(StringComparer.Ordinal)
    {
        ["darkened_flash"] = (Tx.enable_darkened_flashes.Text, Tx.accessibility.Text, Tx.when_toggled_being_flashed_will_show_a.Text, "check"), // accessibility
        ["screen_shake_darken"] = (Tx.darken_screen_shake.Text, Tx.accessibility.Text, Tx.when_toggled_experiencing_screen_shake_w.Text, "check"), // accessibility
        ["remove_double_click"] = (Tx.remove_double_click.Text, Tx.accessibility.Text, Tx.when_toggled_actions_that_require_a_doub.Text, "check"), // accessibility
        ["min_recoil_multiplier"] = (Tx.cosmetic_recoil_strength.Text, Tx.accessibility.Text, Tx.modifies_the_strength_of_cosmetic_recoil.Text, "number"), // accessibility
        ["stair_indicator"] = (Tx.enable_stair_indicator.Text, Tx.accessibility.Text, Tx.when_toggled_staircases_will_have_a_visu.Text, "check"), // accessibility
        ["twelve_hour"] = (Tx.twelve_hour_clock.Text, Tx.accessibility.Text, Tx.when_toggled_will_replace_many_instances.Text, "check"), // accessibility
        ["asaycolor"] = (Tx.admin_chat_color.Text, Tx.admin.Text, Tx.the_color_of_your_messages_in_adminsay.Text, "color"), // admin
        ["brief_outfit"] = (Tx.brief_outfit.Text, Tx.admin.Text, Tx.the_outfit_to_gain_when_spawning_as.Text, "dropdown"), // admin
        ["bypass_deadmin_in_centcom"] = (Tx.bypass_deadmin_options_when_in_centcom.Text, Tx.admin.Text, Tx.whether_or_not_to_always_remain_an.Text, "check"), // admin
        ["fast_mc_refresh"] = (Tx.enable_fast_mc_stat_panel_refreshes.Text, Tx.admin.Text, Tx.whether_or_not_the_mc_tab_of.Text, "check"), // admin
        ["ghost_roles_as_admin"] = (Tx.get_ghost_roles_while_adminned.Text, Tx.admin.Text, Tx.if_you_de_select_this_you_will.Text, "check"), // admin
        ["comms_notification"] = (Tx.enable_comms_console_sound.Text, Tx.admin.Text, null, "check"), // admin
        ["auto_deadmin_on_ready_or_latejoin"] = (Tx.auto_deadmin_ready_or_latejoin.Text, Tx.admin.Text, Tx.when_enabled_you_will_automatically_dead.Text, "check"), // admin
        ["ambientocclusion"] = (Tx.enable_ambient_occlusion.Text, Tx.gameplay.Text, Tx.enable_ambient_occlusion_light_shadows_a.Text, "check"), // ambient_occlusion
        ["auto_fit_viewport"] = (Tx.auto_fit_viewport.Text, Tx.ui.Text, null, "check"), // auto_fit_viewport
        ["broadcast_login_logout"] = (Tx.broadcast_login_logout.Text, Tx.gameplay.Text, Tx.when_enabled_disconnecting_and_reconnect.Text, "check"), // broadcast_login_logout
        ["buttons_locked"] = (Tx.lock_action_buttons.Text, Tx.gameplay.Text, Tx.when_enabled_action_buttons_will_be_lock.Text, "check"), // buttons_locked
        ["emissive_bloom"] = (Tx.emissive_bloom_strength.Text, Tx.gameplay.Text, Tx.how_strong_the_bloom_on_emissive_objects.Text, "number"), // emissive_bloom
        ["clientfps"] = (Tx.fps.Text, Tx.gameplay.Text, null, "other"), // fps
        ["ghost_accs"] = (Tx.ghost_accessories.Text, Tx.ghost.Text, Tx.determines_what_adjustments_your_ghost_w.Text, "dropdown"), // ghost
        ["ghost_form"] = (Tx.ghosts_form.Text, Tx.ghost.Text, Tx.the_appearance_of_your_ghost_requires_by.Text, "other"), // ghost
        ["ghost_hud"] = (Tx.ghost_hud.Text, Tx.ghost.Text, Tx.enable_hud_buttons_for_ghosts.Text, "check"), // ghost
        ["ghost_orbit"] = (Tx.ghost_orbit.Text, Tx.ghost.Text, Tx.the_shape_in_which_your_ghost_will.Text, "other"), // ghost
        ["ghost_others"] = (Tx.ghosts_of_others.Text, Tx.ghost.Text, Tx.do_you_want_the_ghosts_of_others.Text, "dropdown"), // ghost
        ["inquisitive_ghost"] = (Tx.ghost_inquisitiveness.Text, Tx.ghost.Text, Tx.clicking_on_something_as_a_ghost_will.Text, "check"), // ghost
        ["ghost_roles"] = (Tx.get_ghost_roles.Text, Tx.ghost.Text, Tx.if_you_de_select_this_you_will_2.Text, "check"), // ghost
        ["ghost_lighting"] = (Tx.ghost_lighting.Text, Tx.ghost.Text, Tx.effects_the_brightness_of_lights_for_gho.Text, "dropdown"), // ghost_lighting
        ["hotkeys"] = (Tx.classic_hotkeys.Text, Tx.gameplay.Text, Tx.when_enabled_will_revert_to_the_legacy.Text, "checkinv"), // hotkeys
        ["itemoutline_pref"] = (Tx.item_outlines.Text, Tx.gameplay.Text, Tx.when_enabled_hovering_over_items_will_ou.Text, "check"), // item_outlines
        ["chat_bankcard"] = (Tx.enable_income_updates.Text, Tx.chat.Text, Tx.receive_notifications_for_your_bank_acco.Text, "check"), // legacy_chat_toggles
        ["chat_dead"] = (Tx.enable_deadchat.Text, Tx.admin.Text, null, "check"), // legacy_chat_toggles
        ["chat_ghostears"] = (Tx.hear_all_messages.Text, Tx.ghost.Text, Tx.when_enabled_you_will_be_able_to.Text, "check"), // legacy_chat_toggles
        ["chat_ghostlaws"] = (Tx.enable_law_change_updates.Text, Tx.ghost.Text, Tx.when_enabled_be_notified_of_any_new.Text, "check"), // legacy_chat_toggles
        ["chat_ghostpda"] = (Tx.enable_pda_notifications.Text, Tx.ghost.Text, Tx.when_enabled_be_notified_of_any_pda.Text, "check"), // legacy_chat_toggles
        ["chat_ghostradio"] = (Tx.enable_radio.Text, Tx.ghost.Text, Tx.when_enabled_be_notified_of_any_radio.Text, "check"), // legacy_chat_toggles
        ["chat_ghostsight"] = (Tx.see_all_emotes.Text, Tx.ghost.Text, Tx.when_enabled_see_all_emotes_as_a.Text, "check"), // legacy_chat_toggles
        ["chat_ghostwhisper"] = (Tx.see_all_whispers.Text, Tx.ghost.Text, Tx.when_enabled_you_will_be_able_to_2.Text, "check"), // legacy_chat_toggles
        ["chat_login_logout"] = (Tx.see_login_logout_messages.Text, Tx.ghost.Text, Tx.when_enabled_be_notified_when_a_player.Text, "check"), // legacy_chat_toggles
        ["chat_ooc"] = (Tx.enable_ooc.Text, Tx.chat.Text, null, "check"), // legacy_chat_toggles
        ["chat_prayer"] = (Tx.listen_to_prayers.Text, Tx.admin.Text, null, "check"), // legacy_chat_toggles
        ["chat_pullr"] = (Tx.enable_pull_request_notifications.Text, Tx.chat.Text, Tx.be_notified_when_a_pull_request_is.Text, "check"), // legacy_chat_toggles
        ["admin_ignore_cult_ghost"] = (Tx.prevent_being_summoned_as_a_cult_ghost.Text, Tx.admin.Text, Tx.when_enabled_and_observing_prevents_spir.Text, "check"), // legacy_toggles
        ["announce_login"] = (Tx.announce_login.Text, Tx.admin.Text, Tx.admins_will_be_notified_when_you_login.Text, "check"), // legacy_toggles
        ["combohud_lighting"] = (Tx.enable_fullbright_combo_hud.Text, Tx.admin.Text, null, "check"), // legacy_toggles
        ["deadmin_always"] = (Tx.auto_deadmin_always.Text, Tx.admin.Text, Tx.when_enabled_you_will_automatically_dead_2.Text, "check"), // legacy_toggles
        ["deadmin_antagonist"] = (Tx.auto_deadmin_antagonist.Text, Tx.admin.Text, Tx.when_enabled_you_will_automatically_dead_3.Text, "check"), // legacy_toggles
        ["deadmin_position_head"] = (Tx.auto_deadmin_head_of_staff.Text, Tx.admin.Text, Tx.when_enabled_you_will_automatically_dead_4.Text, "check"), // legacy_toggles
        ["deadmin_position_security"] = (Tx.auto_deadmin_security.Text, Tx.admin.Text, Tx.when_enabled_you_will_automatically_dead_5.Text, "check"), // legacy_toggles
        ["deadmin_position_silicon"] = (Tx.auto_deadmin_silicon.Text, Tx.admin.Text, Tx.when_enabled_you_will_automatically_dead_6.Text, "check"), // legacy_toggles
        ["disable_arrivalrattle"] = (Tx.notify_for_new_arrivals.Text, Tx.ghost.Text, Tx.when_enabled_you_will_be_notified_as.Text, "checkinv"), // legacy_toggles
        ["disable_deathrattle"] = (Tx.notify_for_deaths.Text, Tx.ghost.Text, Tx.when_enabled_you_will_be_notified_as_2.Text, "checkinv"), // legacy_toggles
        ["member_public"] = (Tx.publicize_byond_membership.Text, Tx.chat.Text, Tx.when_enabled_a_byond_logo_will_be.Text, "check"), // legacy_toggles
        ["sound_adminhelp"] = (Tx.enable_adminhelp_sounds.Text, Tx.admin.Text, null, "check"), // legacy_toggles
        ["sound_prayers"] = (Tx.enable_prayer_sound.Text, Tx.admin.Text, null, "check"), // legacy_toggles
        ["split_admin_tabs"] = (Tx.split_admin_tabs.Text, Tx.admin.Text, Tx.when_enabled_will_split_the_admin_panel.Text, "check"), // legacy_toggles
        ["disable_lobby_transparency"] = (Tx.disable_lobby_menu_transparency.Text, Tx.ui.Text, Tx.prevent_admins_from_making_the_lobby_scr.Text, "check"), // lobby_menu
        ["mod_select"] = (Tx.mod_active_module_key.Text, Tx.gameplay.Text, Tx.the_key_you_need_to_use_an.Text, "dropdown"), // mod_select
        ["multiz_parallax"] = (Tx.enable_multi_z_parallax.Text, Tx.gameplay.Text, Tx.enable_multi_z_parallax_for_a_3d.Text, "check"), // multiz_parallax
        ["multiz_performance"] = (Tx.multi_z_depth.Text, Tx.gameplay.Text, Tx.how_many_multi_z_levels_are_rendered.Text, "dropdown"), // multiz_performance
        ["ooccolor"] = (Tx.ooc_color.Text, Tx.chat.Text, Tx.the_color_of_your_ooc_messages.Text, "color"), // ooc
        ["parallax"] = (Tx.parallax_fancy_space.Text, Tx.gameplay.Text, null, "dropdown"), // parallax
        ["particle_weather"] = (Tx.enable_fancy_particle_weather_amd_gpu_in.Text, Tx.gameplay.Text, Tx.enable_fancy_particle_weather_incompatib.Text, "check"), // particle_weather
        ["pixel_size"] = (Tx.pixel_scaling.Text, Tx.ui.Text, null, "dropdown"), // pixel_size
        ["preferred_map"] = (Tx.preferred_map.Text, Tx.gameplay.Text, Tx.during_map_rotation_prefer_this_map_be.Text, "dropdown"), // preferred_map
        ["chat_on_map"] = (Tx.enable_runechat.Text, Tx.runechat.Text, Tx.chat_messages_will_show_above_heads.Text, "check"), // runechat
        ["see_chat_non_mob"] = (Tx.enable_runechat_on_objects.Text, Tx.runechat.Text, Tx.chat_messages_will_show_above_objects_wh.Text, "check"), // runechat
        ["chat_on_ghosts"] = (Tx.enable_runechat_on_ghosts.Text, Tx.runechat.Text, Tx.chat_messages_will_show_above_ghosts_whe.Text, "check"), // runechat
        ["see_rc_emotes"] = (Tx.enable_runechat_emotes.Text, Tx.runechat.Text, Tx.emotes_will_show_above_heads.Text, "check"), // runechat
        ["max_chat_length"] = (Tx.max_chat_length.Text, Tx.runechat.Text, Tx.the_maximum_length_a_runechat_message_wi.Text, "number"), // runechat
        ["scaling_method"] = (Tx.scaling_method.Text, Tx.ui.Text, null, "dropdown"), // scaling_method
        ["widescreenpref"] = (Tx.enable_widescreen.Text, Tx.ui.Text, null, "check"), // screen_size
        ["fullscreen_mode"] = (Tx.toggle_fullscreen.Text, Tx.ui.Text, Tx.toggles_fullscreen_for_the_game_can_also.Text, "check"), // screen_size
        ["screentip_color"] = (Tx.screentips_screentips_color.Text, Tx.ui.Text, Tx.the_color_of_screen_tips_the_text.Text, "color"), // screentips
        ["screentip_images"] = (Tx.screentips_allow_images.Text, Tx.ui.Text, Tx.when_enabled_screentip_hints_use_images.Text, "check"), // screentips
        ["screentip_pref"] = (Tx.screentips_enable_screentips.Text, Tx.ui.Text, Tx.enables_screen_tips_the_text_you_see.Text, "dropdown"), // screentips
        ["sound_ambience_volume"] = (Tx.ambience_volume.Text, Tx.sound.Text, Tx.ambience_refers_to_the_more_noticeable_a.Text, "number"), // sounds
        ["sound_breathing"] = (Tx.enable_breathing_sounds.Text, Tx.sound.Text, Tx.when_enabled_hear_breathing_sounds_when.Text, "check"), // sounds
        ["sound_announcements"] = (Tx.enable_announcement_sounds.Text, Tx.sound.Text, Tx.when_enabled_hear_sounds_for_command_rep.Text, "check"), // sounds
        ["sound_ghost_poll_prompt"] = (Tx.ghost_poll_prompt.Text, Tx.sound.Text, Tx.choose_which_sound_prompt_to_play_on.Text, "dropdown"), // sounds
        ["sound_ghost_poll_prompt_volume"] = (Tx.ghost_poll_prompt_volume.Text, Tx.sound.Text, Tx.the_volume_that_ghost_poll_prompts_will.Text, "number"), // sounds
        ["sound_combatmode"] = (Tx.enable_combat_mode_sound.Text, Tx.sound.Text, Tx.when_enabled_hear_sounds_when_toggling_c.Text, "check"), // sounds
        ["sound_instruments"] = (Tx.instruments_volume.Text, Tx.sound.Text, Tx.volume_of_instruments.Text, "number"), // sounds
        ["sound_jukebox"] = (Tx.jukebox_volume.Text, Tx.sound.Text, Tx.volume_of_jukebox_tracks.Text, "number"), // sounds
        ["sound_tts"] = (Tx.enable_tts.Text, Tx.sound.Text, Tx.when_enabled_be_able_to_hear_text.Text, "dropdown"), // sounds
        ["sound_tts_radio"] = (Tx.enable_tts_over_radio.Text, Tx.sound.Text, Tx.when_enabled_be_able_to_hear_text_2.Text, "dropdown"), // sounds
        ["sound_tts_hear_self_radio"] = (Tx.enable_tts_hear_self_over_radio.Text, Tx.sound.Text, Tx.when_enabled_hear_yourself_over_the_radi.Text, "check"), // sounds
        ["sound_tts_volume"] = (Tx.tts_volume.Text, Tx.sound.Text, Tx.the_volume_that_the_text_to_speech.Text, "number"), // sounds
        ["sound_tts_radio_volume"] = (Tx.tts_radio_volume.Text, Tx.sound.Text, Tx.the_volume_that_radio_text_to_speech.Text, "number"), // sounds
        ["sound_lobby_volume"] = (Tx.lobby_music_volume.Text, Tx.sound.Text, null, "number"), // sounds
        ["sound_midi"] = (Tx.admin_music_volume.Text, Tx.sound.Text, Tx.volume_of_admin_musics.Text, "number"), // sounds
        ["sound_ship_ambience_volume"] = (Tx.ship_ambience_volume.Text, Tx.sound.Text, Tx.ship_ambience_refers_to_the_low_ambient.Text, "number"), // sounds
        ["sound_achievement"] = (Tx.achievement_unlock_sound.Text, Tx.sound.Text, Tx.the_sound_thats_played_when_unlocking_an.Text, "dropdown"), // sounds
        ["sound_radio_noise"] = (Tx.radio_sound_volume.Text, Tx.sound.Text, Tx.volume_of_the_bloops_that_play_when.Text, "number"), // sounds
        ["sound_ai_vox"] = (Tx.ai_vox_announcements_volume.Text, Tx.sound.Text, Tx.volume_of_vocal_ai_announcements_also_kn.Text, "number"), // sounds
        ["status_bar"] = (Tx.enable_status_bar.Text, Tx.ui.Text, Tx.when_toggled_a_bar_at_the_bottom.Text, "check"), // status_bar
        ["tgui_input"] = (Tx.input_enable_tgui.Text, Tx.ui.Text, Tx.renders_input_boxes_in_tgui.Text, "check"), // tgui
        ["tgui_input_large"] = (Tx.input_larger_buttons.Text, Tx.ui.Text, Tx.makes_tgui_buttons_less_traditional_more.Text, "check"), // tgui
        ["tgui_input_swapped"] = (Tx.input_swap_submit_cancel_buttons.Text, Tx.ui.Text, Tx.makes_tgui_buttons_less_traditional_more.Text, "check"), // tgui
        ["tgui_lock"] = (Tx.lock_tgui_to_main_monitor.Text, Tx.ui.Text, Tx.locks_tgui_windows_to_your_main_monitor.Text, "check"), // tgui
        ["tgui_unlimited_windows"] = (Tx.uncap_tgui_window_limit.Text, Tx.ui.Text, Tx.disables_the_window_limit_for_tgui_windo.Text, "check"), // tgui
        ["ui_scale"] = (Tx.toggle_ui_scaling.Text, Tx.ui.Text, Tx.if_uis_should_scale_up_to_match.Text, "check"), // tgui
        ["tgui_say_light_mode"] = (Tx.say_light_mode.Text, Tx.ui.Text, Tx.sets_tgui_say_to_use_a_light.Text, "check"), // tgui
        ["enable_tips"] = (Tx.enable_tooltips.Text, Tx.tooltips.Text, Tx.do_you_want_to_see_tooltips_when.Text, "check"), // tooltips
        ["tip_delay"] = (Tx.tooltip_delay_in_milliseconds.Text, Tx.tooltips.Text, Tx.how_long_should_it_take_to_see.Text, "number"), // tooltips
        ["typingIndicator"] = (Tx.enable_typing_indicators_for_self.Text, Tx.gameplay.Text, Tx.enable_typing_indicators_that_show_youre.Text, "check"), // typing_indicator
        ["UI_style"] = (Tx.ui_style.Text, Tx.ui.Text, null, "other"), // ui_style
        ["windowflashing"] = (Tx.enable_window_flashing.Text, Tx.ui.Text, Tx.when_toggled_some_important_events_will.Text, "check"), // window_flashing
    };
}
