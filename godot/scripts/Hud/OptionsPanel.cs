using System.Globalization;
using System.Linq;
using Godot;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Audio;
using Anomaly.Client.Shared.Speech;
using Anomaly.Client.Shared.World;
using Anomaly.Client.Speech;
using I18n = Anomaly.Core.DmShim.I18n;
using Tx = Anomaly.Client.Texts.client_Hud_OptionsPanel;

namespace Anomaly.Client.Hud;

/// <summary>
/// The Settings window (D70, D53; D282: the client's own options only, in tabs, opened by F10, the Esc menu and the lobby's Settings):
/// HUD, Sizes and Controls share a live preview. The other tabs cover Gameplay, Graphics, Audio, TTS/STT, Chat,
/// Accessibility (the colourblind palette of the health HUD, zone labels and hatching, the strength
/// limit of fullscreen effects) and Developer, as most games group them (the owner, 2026-11-08). Changes apply at once and are announced with
/// <see cref="Changed"/> so that the scene can save the file. It is moved, resized and closed as every window (<see cref="WindowChrome"/>).
/// </summary>
public partial class OptionsPanel : PanelContainer
{
    private PlayOptions _options;
    private readonly ModifierTap _modifierCapture = new(); // ui-overhaul.md section 5: a Shift or Ctrl binds itself only when it was alone
    // the rows whose explanation names a key: rewritten when the bindings change (RefreshKeyTips)
    private (Control Eat, Control Sit, Control Climb, Control Walk, Control Preset, Control Cursor, Control ActionRow) _keyTipRows;
    private Label _ttsStatus;
    private Label _sttStatus;
    private Button _ttsDelete;
    private Button _sttDelete;
    private Label _translationStatus;
    private Button _translationDelete;
    private bool _building;
    private readonly List<Action> _groupHeaders = new();

    /// <summary>An option or a binding changed.</summary>
    public event Action Changed;

    /// <summary>D309: Test pressed; true: as heard over the radio.</summary>
    public event Action<bool> VoiceTested;

    /// <summary>The achievement sound was picked: play it once (tg's sound_achievement apply_to_client_updated).</summary>
    public event Action<string> AchievementSoundTested;

    /// <summary>D310: the player asked to delete a model's downloaded files (the scene lets its engine go, then deletes them).</summary>
    public event Action<SpeechModel> ModelDeleteRequested;

    /// <summary>Reset all settings was confirmed: the scene deletes the player's settings and starts the game again.</summary>
    public event Action ResetRequested;

    public bool IsOpen => Visible;

    public void Bind(PlayOptions options, WindowChrome chrome)
    {
        _options = options;
        Name = "Settings";
        Visible = false;
        _building = true;
        AddThemeStyleboxOverride("panel", PanelStyle.Dark());
        Theme = MenuStyle.Theme; // the Esc menu's look (the owner, 2026-10-28)
        chrome.MinSize = new Vector2(SettingsLayout.MinimumWidth, SettingsLayout.MinimumHeight);
        var column = new VBoxContainer();
        AddChild(column);
        column.AddChild(_titleBar = MenuStyle.Restyle(chrome.TitleBar(Tx.settings.Text, () => Visible = false))); // DV740: retinted with the theme
        TabContainer tabs = SettingsNavigation(column, options);
        column.AddChild(ResetRow());
        column.AddChild(chrome.Grip());
        AddHudRows(Tab(tabs, Tx.hud.Text), options);
        BuildSizesTab(Tab(tabs, Tx.sizes.Text), options);

        // the owner (2026-11-08): the tabs of most games, each setting in its own one
        VBoxContainer gameplay = Tab(tabs, Tx.gameplay.Text);
        gameplay.AddChild(LanguageRow(options));
        VBoxContainer camera = Group(gameplay, "gameplay.camera", Tx.camera.Text, true);
        camera.AddChild(Slider(Tx.field_of_view.Text, PlayOptions.MinFov, PlayOptions.MaxFov, 1, options.FovDegrees, v => options.FovDegrees = (float)v, Tx.deg.Text));
        camera.AddChild(Check(Tx.head_bob.Text, options.HeadBob, v => options.HeadBob = v));
        camera.AddChild(Check(Tx.camera_shake.Text, options.CameraShake, v => options.CameraShake = v));
        camera.AddChild(Check(Tx.reduce_screen_effects_double_vision_wave.Text, options.ReduceScreenEffects, v => options.ReduceScreenEffects = v));
        VBoxContainer views = Group(gameplay, "gameplay.zero_gravity", Tx.zero_gravity_and_third_person.Text, false);
        views.AddChild(Level(Tx.zero_gravity_the_eye_floats.Text, options.ZeroGBob, v => options.ZeroGBob = v));
        views.AddChild(Level(Tx.zero_gravity_the_view_leans_into_a.Text, options.ZeroGRoll, v => options.ZeroGRoll = v));
        views.AddChild(Check(Tx.third_person_shade_what_your_character_c.Text, options.ThirdPersonFov, v => options.ThirdPersonFov = v));
        views.AddChild(Slider(Tx.third_person_free_look_face_the_aim.Text, 0, PlayOptions.MaxAimFacingSeconds, 0.1, options.AimFacingSeconds, v => options.AimFacingSeconds = (float)v, " s"));
        VBoxContainer highlights = Group(gameplay, "gameplay.highlights", Tx.highlights.Text, true);
        highlights.AddChild(Check(Tx.outline_the_floor_tile_under_the_crossha.Text, options.HighlightTile, v => options.HighlightTile = v));
        highlights.AddChild(Check(Tx.show_a_translucent_box_around_the_target.Text, options.HighlightThing, v => options.HighlightThing = v));
        var scopes = new[]
        {
            (Tx.off.Text, (int)TargetScope.Off),
            (Tx.bodies.Text, (int)TargetScope.Bodies),
            (Tx.all_targets.Text, (int)TargetScope.All),
        };
        string bodiesTip = Tx.choose_bodies_for_characters_with_target.Text;
        highlights.AddChild(Tip(Choice(Tx.red_hologram.Text, scopes, (int)options.TargetHologram,
            v => options.TargetHologram = (TargetScope)v),
            Tx.shade_the_target_in_red_on_a.Text + "\n" + bodiesTip));
        highlights.AddChild(Tip(Choice(Tx.inverted_target_outline.Text, scopes, (int)options.TargetOutline,
            v => options.TargetOutline = (TargetScope)v),
            Tx.trace_the_visible_edge_of_targets_within.Text + "\n" + bodiesTip));
        highlights.AddChild(Tip(Check(Tx.show_body_part_name.Text, options.TargetPartName, v => options.TargetPartName = v),
            Tx.show_the_name_of_the_body_part.Text));

        VBoxContainer controls = Tab(tabs, Tx.controls.Text);
        BuildControlsTab(controls, options);

        // D288: a preset sets every setting under it; changing one of them makes the player's own set, custom
        VBoxContainer graphics = Tab(tabs, Tx.graphics.Text);
        VBoxContainer display = Group(graphics, "graphics.display", Tx.display.Text, true);
        display.AddChild(Row(Tx.fullscreen_resolution.Text, Resolutions(options)));
        display.AddChild(Choice(Tx.vertical_sync.Text, new[] { ("off", 0), ("on", 1), ("adaptive", 2) }, options.VSync, v => options.VSync = v));
        display.AddChild(Choice(Tx.frame_rate_cap.Text, new[] { ("unlimited", 0), ("30", 30), ("60", 60), ("120", 120), ("144", 144), ("165", 165), ("240", 240) },
            options.MaxFps, v => options.MaxFps = v));
        string[] qualityNames = RenderPreset.All.Select(p => p.Name).Append(RenderPreset.CustomName).ToArray();
        var quality = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string name in qualityNames)
            quality.AddItem(RenderPreset.TryParse(name, out RenderPreset named) ? named.Label : name);
        quality.Selected = Math.Max(0, Array.IndexOf(qualityNames, options.Quality));
        VBoxContainer qualityGroup = Group(graphics, "graphics.quality", Tx.quality.Text, true);
        qualityGroup.AddChild(Row(Tx.preset.Text, quality));
        // shown under the preset while the top one is chosen: it is not meant to run smoothly
        var extremeWarning = new Label
        {
            Text = Tx.extreme_is_every_setting_at_its_highest.Text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        extremeWarning.AddThemeColorOverride("font_color", ExtremeWarningColor);
        qualityGroup.AddChild(extremeWarning);
        void ShowWarning() => extremeWarning.Visible = RenderPreset.TryParse(options.Quality, out RenderPreset chosen) && chosen.WarnsOfFrameRate;
        ShowWarning();
        VBoxContainer details = Group(graphics, "graphics.quality_details", Tx.quality_details.Text, false);
        // its own group so players find it: the render scale is what buys frames, the upscaler only picks how the smaller picture is enlarged
        VBoxContainer upscaling = Group(graphics, "graphics.upscaling", Tx.upscaling_fsr_more_fps_for_a_softer.Text, true);
        var picks = new List<(GraphicsSetting Setting, OptionButton Pick)>();
        void ShowSettings()
        {
            foreach ((GraphicsSetting setting, OptionButton pick) in picks)
                pick.Selected = Math.Max(0, Array.FindIndex(setting.Choices, c => c.Value == setting.Get(options.Graphics)));
        }
        foreach (GraphicsSetting setting in GraphicsSetting.All)
        {
            var pick = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            foreach ((string label, int _) in setting.Choices)
                pick.AddItem(label);
            pick.ItemSelected += index => Apply(() =>
            {
                options.SetGraphics(setting, setting.Choices[(int)index].Value);
                quality.Selected = qualityNames.Length - 1;
                ShowWarning();
            });
            picks.Add((setting, pick));
            (setting.Id is "render_scale" or "upscaler" ? upscaling : details).AddChild(Row(setting.Title, pick));
        }
        ShowSettings();
        quality.ItemSelected += index => Apply(() =>
        {
            options.Quality = qualityNames[(int)index];
            ShowSettings();
            ShowWarning();
        });
        // D298: the post-processing look, a style beside the preset
        VBoxContainer picture = Group(graphics, "graphics.picture", Tx.picture.Text, true);
        picture.AddChild(Choice(Tx.tonemapping.Text, PostLook.Tonemaps, options.Tonemap, v => options.Tonemap = v));
        picture.AddChild(Slider(Tx.bloom_strength.Text, 0, 300, 10, options.BloomPercent, v => options.BloomPercent = (int)v, "%"));
        picture.AddChild(Check(Tx.station_ai_fade_walls_at_the_camera.Text, options.AiWallCrossing, v => options.AiWallCrossing = v));
        picture.AddChild(Check(Tx.station_ai_dim_binary_meson_walls.Text, options.AiBinaryMesons, v => options.AiBinaryMesons = v));
        VBoxContainer effects = Group(graphics, "graphics.effects", Tx.color_and_effects.Text, false);
        effects.AddChild(Slider(Tx.saturation.Text, 0, 200, 5, options.SaturationPercent, v => options.SaturationPercent = (int)v, "%"));
        effects.AddChild(Slider(Tx.contrast.Text, 50, 150, 5, options.ContrastPercent, v => options.ContrastPercent = (int)v, "%"));
        effects.AddChild(Slider(Tx.cool_shadows_warm_lights.Text, 0, 100, 5, options.SplitTonePercent, v => options.SplitTonePercent = (int)v, "%"));
        effects.AddChild(Choice(Tx.darkness_in_the_distance.Text, PostLook.Fogs, options.FogTiles, v => options.FogTiles = v));
        effects.AddChild(Slider(Tx.film_grain.Text, 0, 100, 5, options.GrainPercent, v => options.GrainPercent = (int)v, "%"));
        effects.AddChild(Slider(Tx.vignette.Text, 0, 100, 5, options.VignettePercent, v => options.VignettePercent = (int)v, "%"));
        effects.AddChild(Choice(Tx.bloom_threshold.Text, PostLook.BloomThresholds, options.BloomThresholdPercent, v => options.BloomThresholdPercent = v));
        effects.AddChild(Choice(Tx.edge_outlines.Text, PostLook.Outlines, options.OutlineWidth, v => options.OutlineWidth = v));
        effects.AddChild(Slider(Tx.edge_outline_strength.Text, 0, 100, 5, options.OutlinePercent, v => options.OutlinePercent = (int)v, "%"));

        VBoxContainer audio = Tab(tabs, Tx.audio.Text);
        audio.AddChild(Heading(Tx.volume.Text));
        VBoxContainer volume = Framed(audio);
        volume.AddChild(Slider(Tx.master.Text, 0, 100, 5, options.MasterVolumePercent, v => options.MasterVolumePercent = (int)v, "%"));
        volume.AddChild(Slider(Tx.effects_steps_doors_weapons_machines.Text, 0, 100, 5, options.EffectsVolumePercent, v => options.EffectsVolumePercent = (int)v, "%"));
        volume.AddChild(Slider(Tx.ambience_the_areas_tracks_and_odd_noises.Text, 0, 100, 5, options.AmbienceVolumePercent, v => options.AmbienceVolumePercent = (int)v, "%"));
        volume.AddChild(Slider(Tx.ship_hum.Text, 0, 100, 5, options.ShipHumVolumePercent, v => options.ShipHumVolumePercent = (int)v, "%"));
        volume.AddChild(Slider(Tx.music.Text, 0, 100, 5, options.MusicVolumePercent, v => options.MusicVolumePercent = (int)v, "%"));
        volume.AddChild(Slider(Tx.@interface.Text, 0, 100, 5, options.InterfaceVolumePercent, v => options.InterfaceVolumePercent = (int)v, "%"));
        volume.AddChild(Slider(Tx.ooc_message_ping_0_off.Text, 0, 100, 5, options.OocPingVolumePercent, v => options.OocPingVolumePercent = (int)v, "%"));
        volume.AddChild(Check(Tx.room_echo_reverb.Text, options.Reverb, v => options.Reverb = v));
        var achievement = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string choice in AchievementSounds.Choices)
            achievement.AddItem(choice);
        achievement.Selected = Math.Max(0, Array.IndexOf(AchievementSounds.Choices, options.AchievementSound));
        achievement.ItemSelected += index => Apply(() =>
        {
            options.AchievementSound = AchievementSounds.Choices[index];
            AchievementSoundTested?.Invoke(options.AchievementSound);
        });
        volume.AddChild(Row(Tx.achievement_sound.Text, achievement));
        audio.AddChild(Heading(Tx.devices.Text));
        VBoxContainer devices = Framed(audio);
        devices.AddChild(Row(Tx.output_device.Text, Devices(AudioServer.GetOutputDeviceList(), () => options.OutputDevice, v => options.OutputDevice = v)));
        devices.AddChild(Row(Tx.microphone_speech_to_text.Text, Microphones(options)));

        // D307: both are off until the player turns them on; turning one on downloads its model
        VBoxContainer speech = Tab(tabs, Tx.tts_stt.Text);
        VBoxContainer tts = Group(speech, "speech.text_to_speech", Tx.text_to_speech.Text, true);
        tts.AddChild(TextToSpeechSwitch(options));
        tts.AddChild(_ttsStatus = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart });
        tts.AddChild(_ttsDelete = DeleteButton(SpeechModel.Tts));
        tts.AddChild(Slider(Tx.voices_volume.Text, 0, 100, 5, options.SpeechVolumePercent, v => options.SpeechVolumePercent = (int)v, "%"));
        // D309: hear the voice and the radio's effect; the voice and its pitch are the character's (Character Setup, D311)
        tts.AddChild(new Label { Text = Tx.test_your_characters_voice_once_it_has.Text, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        var tests = new HBoxContainer();
        var test = new Button { Text = Tx.test_voice.Text, FocusMode = FocusModeEnum.None };
        test.Pressed += () => VoiceTested?.Invoke(false);
        var testRadio = new Button { Text = Tx.test_over_the_radio.Text, FocusMode = FocusModeEnum.None };
        testRadio.Pressed += () => VoiceTested?.Invoke(true);
        tests.AddChild(test);
        tests.AddChild(testRadio);
        tts.AddChild(tests);
        // D308: tg's radio TTS preferences
        var radio = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        radio.AddItem(Tx.all_channels.Text, (int)RadioSpeech.All);
        radio.AddItem(Tx.departmental_channels_only.Text, (int)RadioSpeech.Departmental);
        radio.AddItem(Tx.off.Text, (int)RadioSpeech.Off);
        radio.Selected = (int)options.RadioSpeech;
        radio.ItemSelected += index => Apply(() => options.RadioSpeech = (RadioSpeech)(int)index);
        VBoxContainer radioVoices = Group(speech, "speech.radio_voices", Tx.radio_voices.Text, false);
        radioVoices.AddChild(Row(Tx.voice_the_radio.Text, radio));
        radioVoices.AddChild(Slider(Tx.radio_voices_volume.Text, 0, 100, 5, options.RadioSpeechVolumePercent, v => options.RadioSpeechVolumePercent = (int)v, "%"));
        radioVoices.AddChild(Check(Tx.hear_your_own_radio_lines.Text, options.HearOwnRadio, v => options.HearOwnRadio = v));
        VBoxContainer stt = Group(speech, "speech.speech_to_text", Tx.speech_to_text.Text, true);
        stt.AddChild(SpeechToTextSwitch(options));
        stt.AddChild(_sttStatus = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart });
        _sttDelete = new Button { Text = Tx.delete_the_downloaded_speech_to_text_fil.Text, FocusMode = FocusModeEnum.None, Visible = false, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        _sttDelete.Pressed += () =>
        {
            foreach (SpeechModel model in SttModels.Where(SpeechDownloads.CanDelete))
                ModelDeleteRequested?.Invoke(model);
        };
        stt.AddChild(_sttDelete);
        stt.AddChild(Row(Tx.speech_to_text_language.Text, RecognitionPick(options)));
        VBoxContainer voiced = Group(speech, "speech.languages", Tx.languages.Text, false);
        voiced.AddChild(new Label { Text = Tx.languages_to_voice_and_recognize_a_line.Text, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        var languages = new GridContainer { Columns = 3 };
        Describe(languages, Tx.languages_to_voice_and_recognize.Text, () => Loc.T(Tx.any_of, string.Join(", ", SpeechLanguages.All.Select(l => Loc.T(l.Name)))));
        foreach ((string code, string name) in SpeechLanguages.All)
        {
            var pick = new CheckBox { Text = name, ButtonPressed = options.SpeechLanguageCodes.Contains(code) };
            pick.Toggled += on => Apply(() =>
            {
                options.SpeechLanguageCodes.Remove(code);
                if (on)
                    options.SpeechLanguageCodes.Add(code);
                FillRecognitionLanguages(options);
            });
            languages.AddChild(pick);
        }
        voiced.AddChild(languages);
        FillRecognitionLanguages(options);

        BuildChatTab(Tab(tabs, Tx.chat.Text), options); // OptionsPanel.Highlights.cs: tg's chat panel settings (chat.md 7.3)

        VBoxContainer access = Tab(tabs, Tx.accessibility.Text);
        AddFontRows(access, options);
        var palette = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        palette.AddItem(Tx.standard_green_to_red.Text, (int)ColorblindMode.Off);
        palette.AddItem(Tx.colourblind_red_green.Text, (int)ColorblindMode.RedGreen);
        palette.AddItem(Tx.colourblind_blue_yellow.Text, (int)ColorblindMode.BlueYellow);
        palette.AddItem(Tx.colourblind_grey.Text, (int)ColorblindMode.Mono);
        palette.Selected = (int)options.Colorblind;
        palette.ItemSelected += index => Apply(() => options.Colorblind = (ColorblindMode)(int)index);
        access.AddChild(Row(Tx.health_hud_colours.Text, palette));
        access.AddChild(Check(Tx.health_doll_text_label_per_zone.Text, options.ZoneLabels, v => options.ZoneLabels = v));
        access.AddChild(Check(Tx.health_doll_hatching_by_level.Text, options.HatchCues, v => options.HatchCues = v));
        access.AddChild(Slider(Tx.fullscreen_effects_strength.Text, 0, 100, 5, options.FullscreenStrengthPercent, v => options.FullscreenStrengthPercent = (int)v, "%"));

        VBoxContainer developer = Tab(tabs, Tx.developer.Text);
        developer.AddChild(Check(Tx.port_status_what_you_aim_at_type.Text, options.PortStatus, v => options.PortStatus = v));
        developer.AddChild(_developerSizeLink);

        AttachSettingsPreview(options);
        ApplyInterfaceTheme(); // DV740: the theme already in use (a later round of the same run raises no change)
        _groupHeaders.ForEach(show => show());
        SetAnchorsPreset(LayoutPreset.TopLeft);
        GetViewport().SizeChanged += PlaceSettings;
        PlaceSettings();
        _building = false;
    }

    // Under the tabs, on every one: back to the shipped settings, after a confirmation, as the game starts again.
    private Control ResetRow()
    {
        var confirm = new ConfirmationDialog
        {
            Title = Tx.reset_all_settings.Text,
            DialogText = Tx.every_setting_and_key_binding_goes_back.Text,
            OkButtonText = Tx.reset_and_restart.Text,
        };
        confirm.Confirmed += () => ResetRequested?.Invoke();
        AddChild(confirm);
        var reset = new Button { Text = Tx.reset_all_settings_2.Text, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        reset.Pressed += () => confirm.PopupCentered();
        var row = new MarginContainer();
        row.AddThemeConstantOverride("margin_left", 8);
        row.AddThemeConstantOverride("margin_top", 4);
        row.AddChild(reset);
        return row;
    }

    private void AddChatTranslation(VBoxContainer page, PlayOptions options)
    {
        // D319: the chat translator, off until turned on; turning it on downloads the chosen language's models
        VBoxContainer chat = Group(page, "gameplay.chat_translation", Tx.chat_translation.Text, false);
        chat.AddChild(TranslationSwitch(options));
        chat.AddChild(Row(Tx.translate_the_chat_into.Text, TranslationPick(options)));
        chat.AddChild(_translationStatus = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart });
        _translationDelete = new Button { Text = Tx.delete_the_downloaded_translation_files.Text, FocusMode = FocusModeEnum.None, Visible = false, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _translationDelete.Pressed += () =>
        {
            if (SpeechDownloads.CanDelete(ChatTranslation.Model))
                ModelDeleteRequested?.Invoke(ChatTranslation.Model);
        };
        chat.AddChild(_translationDelete);
    }

    // A tab of the window: its page scrolls when the window is smaller than it.
    private VBoxContainer Tab(TabContainer tabs, string title)
    {
        (_describeTab, _describeGroup) = (title, ""); // the guidebook's Settings page (OptionsPanel.Guidebook.cs)
        var scroll = new WheelScrollContainer { Name = title.Replace('/', ' '), FollowFocus = true }; // a node name has no '/'
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            margin.AddThemeConstantOverride(side, 8);
        scroll.AddChild(margin);
        var box = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation", 6);
        margin.AddChild(box);
        tabs.AddChild(scroll);
        if (title == Tx.controls.Text)
            tabs.MoveChild(scroll, 2);
        tabs.SetTabTitle(tabs.GetTabIdxFromControl(scroll), title);
        _settingsPages.Add(title, scroll);
        if (!SettingsLayout.HasPreview(title))
            box.AddChild(Heading(I18n.T(title)));
        return box;
    }

    // A named group of rows that folds: the header has the heading's look with ▾ (open) or ▸ (folded), takes a click across its full width and
    // turns gold under the pointer as a button does; folded, it says how many settings are inside. The rows go in the returned box.
    // The window remembers a group the player opened or folded against how it starts (PlayOptions.GroupsOpen, by the id).
    private const string KeyRowMeta = "key_row";

    private VBoxContainer Group(VBoxContainer page, string id, string title, bool startsOpen)
        => Group(page, id, title, startsOpen, out _);

    private VBoxContainer Group(VBoxContainer page, string id, string title, bool startsOpen, out Action expand)
    {
        bool open = _options.GroupsOpen.GetValueOrDefault(id, startsOpen);
        _describeGroup = title;
        if (page.GetChildCount() > 0)
            page.AddChild(new Control()); // one more separation: 12 above a header that follows rows
        var header = new Button
        {
            Flat = true, Alignment = HorizontalAlignment.Left, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseDefaultCursorShape = CursorShape.PointingHand,
        };
        header.AddThemeFontOverride("font", MenuStyle.TitleFont); // a group's heading, not a button's Pixellari
        header.AddThemeFontSizeOverride("font_size", 17);
        page.AddChild(header);
        VBoxContainer body = Framed(page);
        var frame = (Control)body.GetParent();
        int Settings(Node node) => node is CheckButton or CheckBox or Godot.Range or OptionButton || node.HasMeta(KeyRowMeta)
            || node is Control control && _described.ContainsKey(control) ? 1 : node.GetChildren().Sum(Settings);
        void Show()
        {
            header.Text = SettingsGroups.Title(title, open) + (open ? "" : "  " + SettingsGroups.Count(Settings(body)));
            frame.Visible = open;
        }
        // A link can reveal a group. Only an explicit header click saves a fold preference.
        expand = () =>
        {
            open = true;
            Show();
        };
        header.Pressed += () =>
        {
            open = !open;
            if (open == startsOpen)
                _options.GroupsOpen.Remove(id);
            else
                _options.GroupsOpen[id] = open;
            Show();
            Changed?.Invoke();
        };
        _groupHeaders.Add(Show); // the count is known once the rows are in
        return body;
    }

    // rows in the faint frame of a group
    private static VBoxContainer Framed(VBoxContainer page)
    {
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", MenuStyle.Frame());
        var body = new VBoxContainer();
        body.AddThemeConstantOverride("separation", 6);
        frame.AddChild(body);
        page.AddChild(frame);
        return body;
    }

    public void Toggle() => Visible = !Visible;

    /// <summary>
    /// A slider is being dragged or is under the pointer (a click or a wheel turn on it changes it): a window that a size slider rescales waits,
    /// or the slider would move away from under the pointer at every step.
    /// </summary>
    internal static bool SliderInUse(Viewport viewport)
        => Input.IsMouseButtonPressed(MouseButton.Left) || viewport.GuiGetHoveredControl() is Godot.Slider;

    public override void _Process(double delta)
    {
        // ui-overhaul.md section 5: a capture's modifier no longer down (its release went elsewhere, the window lost the focus) is dropped, so the next tap binds
        _modifierCapture.Frame(0, _modifierCapture.Waiting is string waiting && Enum.TryParse(waiting, out Key held) && Input.IsPhysicalKeyPressed(held));
        if (Visible)
            RefreshAutoWords(); // chat.md 7.3: the server's player info may come while the window is open
        // D468: a new window scale or overall size takes the window to its new size once its slider is left
        if (Visible && !SliderInUse(GetViewport()) && !Mathf.IsEqualApprox(_settingsScale, _options.WindowScaleFor(GetViewportRect().Size.Y)))
            PlaceSettings();
        if (!Visible || _ttsStatus == null)
            return;
        _ttsStatus.Text = SpeechDownloads.Status(SpeechModel.Tts);
        _sttStatus.Text = SpeechDownloads.Status(SpeechModel.SttFor(_options.RecognitionLanguages()));
        // D310: a model's files can go once its option is off
        _ttsDelete.Visible = !_options.TextToSpeech && SpeechDownloads.CanDelete(SpeechModel.Tts);
        _sttDelete.Visible = !_options.SpeechToText && SttModels.Any(SpeechDownloads.CanDelete);
        _translationStatus.Text = SpeechDownloads.Status(ChatTranslation.Model);
        _translationDelete.Visible = !_options.ChatTranslation && SpeechDownloads.CanDelete(ChatTranslation.Model);
    }

    private static readonly SpeechModel[] SttModels = { SpeechModel.Stt, SpeechModel.Whisper };

    private static void EnsureTranslation() => SpeechDownloads.Ensure(ChatTranslation.Model);

    private Button DeleteButton(SpeechModel model)
    {
        var button = new Button { Text = Loc.T(Tx.delete_the_downloaded_files, model.Title), FocusMode = FocusModeEnum.None, Visible = false, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        button.Pressed += () => ModelDeleteRequested?.Invoke(model);
        return button;
    }

    private static Button SmallButton(string text, string tip, Action pressed)
    {
        var button = new Button { Text = text, TooltipText = tip, CustomMinimumSize = new Vector2(32, 0), FocusMode = FocusModeEnum.None };
        button.Pressed += pressed;
        return button;
    }

    // DV795: the action row's explanation names its keys (SettingsHints.ActionRowKeys)
    private static string ActionRowTip(KeyBindings bindings)
        => Loc.T(Tx.the_row_of_action_slots_at_the, SettingsHints.ActionRowKeys(bindings));

    // the explanations that name a key follow the bindings (a preset or a rebind changes them)
    private void RefreshKeyTips()
    {
        if (_keyTipRows.Eat == null)
            return;
        SetTip(_keyTipRows.Eat, SettingsHints.UseInHand(_options.Bindings));
        SetTip(_keyTipRows.Sit, SettingsHints.InteractToSit(_options.Bindings));
        SetTip(_keyTipRows.Climb, SettingsHints.UpKeyClimbs(_options.Bindings));
        SetTip(_keyTipRows.Walk, SettingsHints.WalkHold(_options.Bindings));
        SetTip(_keyTipRows.Preset, SettingsHints.Presets());
        SetTip(_keyTipRows.Cursor, SettingsHints.FreeCursor(_options.Bindings));
        if (_keyTipRows.ActionRow != null)
            SetTip(_keyTipRows.ActionRow, ActionRowTip(_options.Bindings));
    }

    private void Apply(Action change)
    {
        if (_building)
            return;
        change();
        Changed?.Invoke();
    }

    private static Label Heading(string text)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 17);
        label.AddThemeColorOverride("font_color", MenuStyle.Heading);
        return label;
    }

    // a short label's explanation as hover text on the whole row and the control in it
    private static T Tip<T>(T row, string text) where T : Control
    {
        SetTip(row, text);
        return row;
    }

    private static void SetTip(Control row, string text)
    {
        row.TooltipText = text;
        foreach (Node child in row.GetChildren())
        {
            if (child is Control control && control is not Label)
                control.TooltipText = text;
        }
    }

    // a switch, which reads as on or off on the dark panel (the theme's empty check box hardly shows there)
    private CheckButton Check(string text, bool value, Action<bool> set)
    {
        var box = new CheckButton { Text = text, ButtonPressed = value, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        box.Toggled += pressed => Apply(() => set(pressed));
        Describe(box, text, () => Loc.T(Tx.on_or_off));
        return box;
    }

    // D313's speech to text language: Settings' and the first-run setup's (D467)
    private readonly List<OptionButton> _recognitionPicks = new();

    // D313: Auto, then each picked language; a chosen language no longer picked shows as Auto (PlayOptions.RecognitionLanguages)
    private void FillRecognitionLanguages(PlayOptions options)
    {
        foreach (OptionButton pick in _recognitionPicks)
        {
            pick.Clear();
            pick.AddItem(Tx.auto_the_closest_of_the_picked_languages.Text);
            pick.SetItemMetadata(0, "");
            pick.Selected = 0;
            foreach ((string code, string name) in SpeechLanguages.All.Where(l => options.SpeechLanguageCodes.Contains(l.Code)))
            {
                pick.AddItem(name);
                pick.SetItemMetadata(pick.ItemCount - 1, code);
                if (code == options.SpeechToTextLanguage)
                    pick.Selected = pick.ItemCount - 1;
            }
        }
    }

    // one label column for the pickers, the sliders and the keys; a longer label wraps inside it
    private static readonly Color ExtremeWarningColor = new(1f, 0.35f, 0.3f);
    private const float LabelWidth = 240;

    private static Label RowLabel(string text) => new() { Text = text, CustomMinimumSize = new Vector2(LabelWidth, 0), AutowrapMode = TextServer.AutowrapMode.WordSmart };

    private Control Row(string text, Control control)
    {
        var row = AdaptiveRow();
        row.AddChild(RowLabel(text));
        row.AddChild(control);
        Describe(row, text, Choices(control));
        return row;
    }

    // The interface language: the system's own, English, or any language folder the game has. It applies at once.
    private Control LanguageRow(PlayOptions options)
    {
        var pick = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var codes = new List<string> { "" };
        pick.AddItem(Tx.system_language.Text);
        foreach ((string code, string name) in LocaleSetup.Languages())
        {
            codes.Add(code);
            pick.AddItem(name);
            // a language's own name is not translated
            pick.SetItemAutoTranslateMode(pick.ItemCount - 1, AutoTranslateModeEnum.Disabled);
        }
        pick.Selected = Math.Max(0, codes.IndexOf(options.Language));
        pick.ItemSelected += index => Apply(() =>
        {
            options.Language = codes[(int)index];
            LocaleSetup.Apply(options.Language);
        });
        return Row(Tx.language.Text, pick);
    }

    // a setting of a few named values on a row (D298)
    private Control Choice(string text, (string Label, int Value)[] choices, int value, Action<int> set)
    {
        var pick = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach ((string label, int _) in choices)
            pick.AddItem(label);
        pick.Selected = Math.Max(0, Array.FindIndex(choices, c => c.Value == value));
        pick.ItemSelected += index => Apply(() => set(choices[(int)index].Value));
        return Row(text, pick);
    }

    // shortcut: the devices plugged in when the window is built; a device plugged in later shows after a restart
    private OptionButton Devices(string[] names, Func<string> read, Action<string> set)
    {
        var pick = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (string name in names)
            pick.AddItem(name);
        void Show() => pick.Selected = Math.Max(0, Array.IndexOf(names, read()));
        Show();
        pick.ItemSelected += index => Apply(() => set(names[(int)index]));
        _refreshHandSettings += Show; // the first-run setup's twin may change it (D467)
        return pick;
    }

    // Godot lists no monitor modes, so the common ones that fit the monitor (the owner, 2026-10-30)
    private static readonly (int Width, int Height)[] CommonResolutions =
    {
        (3840, 2160), (2560, 1600), (2560, 1440), (1920, 1200), (1920, 1080), (1680, 1050), (1600, 900), (1440, 900), (1366, 768), (1280, 800), (1280, 720),
    };

    // The fullscreen resolution: the monitor's own first, then the common ones below it (and a saved one that is not common).
    private OptionButton Resolutions(PlayOptions options)
    {
        Vector2I screen = DisplayServer.ScreenGetSize();
        var choices = new List<(int Width, int Height)> { (0, 0) };
        choices.AddRange(CommonResolutions.Where(r => r.Width <= screen.X && r.Height <= screen.Y && (r.Width, r.Height) != (screen.X, screen.Y)));
        if (!choices.Contains(options.FullscreenResolution))
            choices.Add(options.FullscreenResolution);
        var pick = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach ((int width, int height) in choices)
            pick.AddItem(width == 0 ? Loc.T(Tx.monitors_own_x, screen.X, screen.Y) : $"{width} x {height}");
        pick.Selected = choices.IndexOf(options.FullscreenResolution);
        pick.ItemSelected += index => Apply(() => options.FullscreenResolution = choices[(int)index]);
        return pick;
    }

    // M4c slice 7 (D70): a zero-gravity camera effect's level, off, reduced or on.
    private Control Level(string text, ZeroGLevel value, Action<ZeroGLevel> set)
    {
        var row = AdaptiveRow();
        row.AddChild(RowLabel(text));
        var pick = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        pick.AddItem("off", (int)ZeroGLevel.Off);
        pick.AddItem("reduced", (int)ZeroGLevel.Reduced);
        pick.AddItem("on", (int)ZeroGLevel.On);
        pick.Selected = (int)value;
        pick.ItemSelected += index => Apply(() => set((ZeroGLevel)(int)index));
        row.AddChild(pick);
        Describe(row, text, Choices(pick));
        return row;
    }

    private Control Slider(string text, double min, double max, double step, double value, Action<double> set, string unit)
    {
        var row = AdaptiveRow();
        var label = RowLabel(text);
        label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        string Format(double v) => text + ": " + v.ToString(max <= 60 && step < 1 ? "0.0" : "0", CultureInfo.InvariantCulture) + unit;
        label.Text = Format(value);
        var slider = new HSlider { MinValue = min, MaxValue = max, Step = step, Value = value, CustomMinimumSize = new Vector2(240, 24), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        slider.ValueChanged += v =>
        {
            label.Text = Format(v);
            Apply(() => set(v));
        };
        row.AddChild(label);
        row.AddChild(slider);
        Describe(row, text, SliderRange(min, max, step, unit));
        return row;
    }
}

/// <summary>
/// The crosshair in the middle of the screen: a dot that opens into four ticks over a mob (D49: the ray from the camera), greener when it is within reach.
/// DV96 (the owner, 2026-11-21): with a gun in hand (protocol 92's GunSight) it is a shooter's crosshair, four lines as far apart as the gun's cone
/// looks (<see cref="GunSightGap"/>), opened by each own shot, and a hit marker when one of the own shots hits a living thing.
/// </summary>
public partial class Crosshair : Control
{
    private const double HitSeconds = 0.25;
    private bool _gun;
    private float _cone, _fov = 75f;
    private double _firedAt = -10, _hitAt = -10;
    private bool _target;
    private bool _reach;
    private double _pulseUntil = -1, _now;
    private float _scale = 1f;

    // protocol version 111: tg's mouse pointer icon shown in place of the drawing (GameScene.Pointer.cs), its hotspot in its pixels
    private Texture2D _pointer;
    private Vector2 _pointerHotspot;

    /// <summary>How far right of the middle the crosshair or the gun sight reaches on the screen, a shot's bloom and the shadow included (KeyChips.SightReach): the prompts start past it.</summary>
    public float Extent => _pointer != null
        ? (_pointer.GetWidth() - _pointerHotspot.X) * PointerIcons.PixelScale(GetViewportRect().Size.Y, _scale)
        : KeyChips.SightReach(_gun, _cone, _fov, GetViewportRect().Size.Y, _scale);

    /// <summary>Version 111: tg's pointer icon (one frame of it) to show in place of the crosshair's drawing, its hotspot on the aim; null for none.</summary>
    public void SetPointer(Texture2D texture, Vector2 hotspot)
    {
        if (texture == _pointer && hotspot == _pointerHotspot)
            return;
        _pointer = texture;
        _pointerHotspot = hotspot;
        QueueRedraw();
    }

    /// <summary>The crosshair's size as a multiple of its default (the options' crosshair size).</summary>
    public void SetScale(float scale)
    {
        if (Mathf.IsEqualApprox(scale, _scale))
            return;
        _scale = scale;
        QueueRedraw();
    }

    /// <summary>M4a P7: a click was sent: a short ring (local feedback, nothing is predicted).</summary>
    public void PulseNow(double now)
    {
        _pulseUntil = now + 0.16;
        QueueRedraw();
    }

    /// <summary>M4a P7: call every frame so that the ring animates and ends.</summary>
    public void Animate(double now)
    {
        _now = now;
        if (now < _pulseUntil + 0.02 || now - _firedAt < GunSightGap.BloomSeconds + 0.02 || now - _hitAt < HitSeconds + 0.02)
            QueueRedraw();
    }

    /// <summary>DV96: whether a gun is held, its cone (degrees off the aim) and the camera's vertical field of view.</summary>
    public void SetGun(bool gun, float coneDegrees, float fovDegrees)
    {
        if (gun == _gun && Mathf.IsEqualApprox(coneDegrees, _cone) && Mathf.IsEqualApprox(fovDegrees, _fov))
            return;
        (_gun, _cone, _fov) = (gun, coneDegrees, fovDegrees);
        QueueRedraw();
    }

    private Vector2? _blocked;

    /// <summary>DV2047: where on the screen the next shot ends because something is before the gun but not before the eye; null when its way is free.</summary>
    public void SetBlocked(Vector2? at)
    {
        if (at == _blocked)
            return;
        _blocked = at;
        QueueRedraw();
    }

    /// <summary>DV96: the own gun fired: the lines open and close again.</summary>
    public void Fired(double now)
    {
        _firedAt = now;
        QueueRedraw();
    }

    /// <summary>DV96: one of the own shots hit a living thing: the hit marker shows.</summary>
    public void Hit(double now)
    {
        _hitAt = now;
        QueueRedraw();
    }

    public void Set(bool target, bool inReach)
    {
        if (target == _target && inReach == _reach)
            return;
        _target = target;
        _reach = inReach;
        QueueRedraw();
    }

    public override void _Ready()
    {
        Name = "Crosshair";
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.Nearest; // a pointer icon's pixels
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        GetViewport().SizeChanged += QueueRedraw;
    }

    public override void _Draw()
    {
        // The middle of the window, whatever the size of this control is at the moment.
        Vector2 c = GetViewportRect().Size / 2f;
        if (_pointer != null)
        {
            // tg's pointer icon, sharp pixels at a whole multiple of the screen's height, the hotspot on the middle
            float k = PointerIcons.PixelScale(GetViewportRect().Size.Y, _scale);
            DrawSetTransform(c, 0f, new Vector2(k, k));
            DrawTexture(_pointer, -_pointerHotspot);
            return;
        }
        DrawSetTransform(c, 0f, new Vector2(_scale, _scale));
        c = Vector2.Zero;
        Color color = !_target ? new Color(1, 1, 1, 0.7f) : _reach ? new Color(0.45f, 1f, 0.5f, 0.95f) : new Color(1f, 0.8f, 0.35f, 0.95f);
        var shadow = new Color(0, 0, 0, 0.6f);
        if (_gun)
        {
            DrawGun(color, shadow);
            return;
        }
        DrawCircle(c, 3.5f, shadow);
        DrawCircle(c, 2f, color);
        if (_now < _pulseUntil)
        {
            float k = 1f - (float)((_pulseUntil - _now) / 0.16);
            DrawArc(c, 9f + 14f * k, 0, Mathf.Tau, 32, new Color(1f, 1f, 0.7f, 1f - k), 3f);
        }
        if (_target)
        {
            foreach (Vector2 d in new[] { Vector2.Left, Vector2.Right, Vector2.Up, Vector2.Down })
            {
                DrawLine(c + d * 8f, c + d * GunSightGap.ArmEndPixels, shadow, 4f);
                DrawLine(c + d * 8f, c + d * GunSightGap.ArmEndPixels, color, 2f);
            }
        }
    }

    // DV96: four lines out from the gap (in screen pixels: the drawing is scaled by the options' size, the gap is not), a small dot, and the hit
    // marker's four diagonal ticks, red and fading
    private void DrawGun(Color color, Color shadow)
    {
        float gap = GunSightGap.Pixels(_cone, _fov, GetViewportRect().Size.Y, _now - _firedAt) / _scale;
        const float length = GunSightGap.LinePixels;
        foreach (Vector2 d in new[] { Vector2.Left, Vector2.Right, Vector2.Up, Vector2.Down })
        {
            DrawLine(d * gap, d * (gap + length), shadow, 4f);
            DrawLine(d * gap, d * (gap + length), color, 2f);
        }
        DrawCircle(Vector2.Zero, 2f, shadow);
        DrawCircle(Vector2.Zero, 1f, color);
        if (_blocked is Vector2 blocked)
        {
            Vector2 at = (blocked - GetViewportRect().Size / 2f) / _scale;
            foreach ((float width, Color ink) in new[] { (5f, shadow), (2.5f, new Color(1f, 0.45f, 0.2f)) })
            {
                DrawLine(at - new Vector2(5f, 5f), at + new Vector2(5f, 5f), ink, width);
                DrawLine(at - new Vector2(5f, -5f), at + new Vector2(5f, -5f), ink, width);
            }
        }
        double since = _now - _hitAt;
        if (since < 0 || since >= HitSeconds)
            return;
        var hit = new Color(1f, 0.25f, 0.2f, 1f - (float)(since / HitSeconds));
        foreach (Vector2 d in new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
        {
            Vector2 n = d.Normalized();
            DrawLine(n * 6f, n * 13f, new Color(0, 0, 0, hit.A * 0.6f), 4f);
            DrawLine(n * 6f, n * 13f, hit, 2f);
        }
    }
}
