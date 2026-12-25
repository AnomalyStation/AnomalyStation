using System.Linq;
using Godot;
using Anomaly.Client.Shared;
using I18n = Anomaly.Core.DmShim.I18n;
using Tx = Anomaly.Client.Texts.client_Hud_OptionsPanel_Sizes;

namespace Anomaly.Client.Hud;

public partial class OptionsPanel
{
    private event Action SizesEdited;
    private int _sizesPreviewHeight = 1080;
    private Action _refreshSizeRows;
    private Button _chatSizeLink, _developerSizeLink;

    // A preview resolution change only updates measurements. It never saves an option or ends a comparison.
    private void SetSizesPreviewHeight(int height)
    {
        if (height <= 0 || height == _sizesPreviewHeight)
            return;
        _sizesPreviewHeight = height;
        _refreshSizeRows?.Invoke();
    }

    private void EditSizes(Action edit) => Apply(() => ChangeSize(edit));

    // Slider and Choice already call Apply. Exit the 1.25 comparison once for either kind of edit.
    private void ChangeSize(Action edit)
    {
        edit();
        SizesEdited?.Invoke();
    }

    private static Label SizeNote(string text) => new()
    {
        Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill,
    };

    private readonly System.Collections.Generic.List<(FontRole Role, OptionButton Pick)> _fontPicks = new();
    private OptionButton _fontPreset;

    // Accessibility's Fonts group: a font for each kind of interface text, grouped by where it shows (the Sizes page's refresh keeps them in step)
    private void AddFontRows(VBoxContainer page, PlayOptions options)
    {
        VBoxContainer body = Group(page, "access.fonts", Tx.fonts.Text, false);
        (string Heading, (FontRole Role, string Label)[] Rows)[] sections =
        {
            (Tx.hud.Text, new[]
            {
                (FontRole.Hotbar, Tx.hotbar_and_slot_labels.Text), (FontRole.KeyCaps, Tx.key_caps.Text), (FontRole.ActionBar, Tx.action_bar.Text),
                (FontRole.ThingsGrid, Tx.things_here.Text), (FontRole.Radial, Tx.radial_menus.Text), (FontRole.Screentips, Tx.hover_names.Text),
                (FontRole.Tooltips, Tx.tooltips.Text), (FontRole.Balloons, Tx.balloon_alerts.Text), (FontRole.ProgressBars, Tx.progress_bars.Text),
                (FontRole.Minimap, Tx.minimap_labels.Text), (FontRole.HudText, Tx.hud_text_stat_panel_button_cursor_mode.Text),
            }),
            (Tx.chat.Text, new[] { (FontRole.ChatLog, Tx.chat_log.Text), (FontRole.ChatOverlay, Tx.chat_lines_over_the_view.Text), (FontRole.ChatTabs, Tx.chat_tabs_and_buttons.Text) }),
            (Tx.guidebook.Text, new[] { (FontRole.GuidebookHeadings, Tx.headings.Text), (FontRole.Guidebook, Tx.text.Text) }),
            (Tx.esc_menu.Text, new[] { (FontRole.EscHeadings, Tx.headings_and_buttons.Text), (FontRole.EscText, Tx.text.Text) }),
            (Tx.settings.Text, new[] { (FontRole.SettingsHeadings, Tx.headings_and_tabs.Text), (FontRole.SettingsButtons, Tx.buttons.Text), (FontRole.SettingsText, Tx.text.Text) }),
            (Tx.game_windows.Text, new[] { (FontRole.TguiTitles, Tx.titles.Text), (FontRole.TguiText, Tx.text.Text) }),
            (Tx.hud_windows_stat_panel_say_bar_popups.Text, new[] { (FontRole.HudWindowTitles, Tx.titles.Text), (FontRole.HudWindowText, Tx.text.Text) }),
            (Tx.character_preferences_and_late_join.Text, new[] { (FontRole.LobbyTitles, Tx.titles.Text), (FontRole.LobbyText, Tx.text.Text) }),
        };
        _fontPicks.Clear();
        // presets set every row at once: Default (each row's default) or Plain (Verdana everywhere, without the pixel faces); Custom marks rows picked apart
        string[] presetFonts = { FontRoles.Default, FontRoles.Verdana };
        Control presets = Choice(Tx.preset.Text, new[] { (Tx.@default.Text, 0), (Tx.plain.Text, 1), (Tx.custom.Text, 2) }, PresetOf(options), v =>
        {
            if (v >= presetFonts.Length)
                return;
            foreach (FontRole role in FontRoles.All)
                options.SetFont(role, presetFonts[v]);
            MenuStyle.SetFonts(options);
            RefreshFontPicks(options);
        });
        _fontPreset = presets.GetChild<OptionButton>(1);
        _fontPreset.TooltipText = Tx.default_pixel_fonts_for_hud_labels_tabs.Text;
        body.AddChild(presets);
        foreach ((string heading, (FontRole Role, string Label)[] rows) in sections)
        {
            body.AddChild(Heading(heading));
            foreach ((FontRole role, string label) in rows)
            {
                // "Default" names the font it stands for, so the list shows what the row draws in now
                var choices = FontRoles.Fonts.Select((name, i) => (name == FontRoles.Default ? Tx.@default.Text + " (" + FontRoles.DefaultOf(role) + ")" : name, i)).ToArray();
                Control row = Choice(label, choices, Array.IndexOf(FontRoles.Fonts, options.FontOf(role)), v =>
                {
                    options.SetFont(role, FontRoles.Fonts[v]);
                    MenuStyle.SetFonts(options); // measure the new face before the preview's Changed callback
                    _fontPreset.Selected = PresetOf(options);
                });
                _fontPicks.Add((role, row.GetChild<OptionButton>(1)));
                body.AddChild(row);
            }
        }
    }

    private void RefreshFontPicks(PlayOptions options)
    {
        foreach ((FontRole role, OptionButton pick) in _fontPicks)
            pick.Selected = Math.Max(0, Array.IndexOf(FontRoles.Fonts, options.FontOf(role)));
        if (_fontPreset != null)
            _fontPreset.Selected = PresetOf(options);
    }

    // the preset the rows match: 0 Default, 1 Plain, 2 Custom
    private static int PresetOf(PlayOptions options) =>
        FontRoles.All.All(r => FontRoles.Resolve(r, options.FontOf(r)) == FontRoles.DefaultOf(r)) ? 0
        : FontRoles.All.All(r => FontRoles.Resolve(r, options.FontOf(r)) == FontRoles.Verdana) ? 1 : 2;

    private void BuildSizesTab(VBoxContainer page, PlayOptions options)
    {
        HudSizes sizes = options.Sizes;
        var selection = new HudSizeSelection();
        var rows = new List<Action<HudSizeReadout>>();
        var fill = new StyleBoxFlat { ContentMarginTop = 3, ContentMarginBottom = 3 };
        fill.SetCornerRadiusAll(3);
        Label AddSlider(VBoxContainer parent, string title, Func<int> read, Action<int> write,
            Func<HudSizeReadout, int> pixels = null, int max = HudSizes.MaxFine, int min = HudSizes.Minimum)
        {
            var header = new HBoxContainer();
            var value = new Label();
            var reset = new Button { Text = "↺", TooltipText = Loc.T(Tx.reset_to_100, title), CustomMinimumSize = new Vector2(30, 26) };
            var caption = SizeNote(title);
            header.AddChild(caption);
            header.AddChild(value);
            header.AddChild(reset);
            parent.AddChild(header);
            var slider = new HSlider
            {
                MinValue = min, MaxValue = max, Step = HudSizes.Step, Scrollable = false,
                CustomMinimumSize = new Vector2(0, 24), SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = title,
            };
            slider.AddThemeStyleboxOverride("grabber_area", fill);
            slider.AddThemeStyleboxOverride("grabber_area_highlight", fill);
            parent.AddChild(slider);
            Describe(slider, title, SliderRange(min, max, HudSizes.Step, "%"));
            slider.ValueChanged += v => EditSizes(() => write((int)v));
            reset.Pressed += () => EditSizes(() => write(100));
            rows.Add(measured =>
            {
                int percent = read();
                slider.SetValueNoSignal(percent);
                value.Text = pixels == null ? $"{percent}%" : Loc.T(Tx.px, percent, pixels(measured));
                value.AddThemeColorOverride("font_color", fill.BgColor);
            });
            return caption;
        }

        AddSlider(page, Tx.overall_size.Text, () => sizes.Overall, v => sizes.Overall = v, max: HudSizes.MaxOverall);
        var help = SizeNote("");
        page.AddChild(help);
        AddSlider(page, Tx.right_click_list_wheel_and_things_here.Text, () => options.RadialScalePercent, v => options.RadialScalePercent = v, max: 200, min: 50);
        AddSlider(page, Tx.settings_and_menu_text.Text, () => sizes.MenuText, v => sizes.MenuText = v, max: HudSizes.MaxMenu, min: HudSizes.MinMenu);
        AddSlider(page, Tx.hud_labels.Text, () => sizes.HudLabels, v => sizes.HudLabels = v, max: HudSizes.MaxLabels);
        var chat = AddSlider(page, Tx.chat_text.Text, () => sizes.Chat, v => sizes.Chat = v, p => p.Chat, HudSizes.MaxChat);
        page.AddChild(BaseSlider(Tx.windows_and_tooltips_scale_ctrl_ctrl.Text, PlayOptions.MinWindowScale, PlayOptions.MaxWindowScale, 5,
            () => options.WindowScalePercent, v => options.WindowScalePercent = v, "%"));

        var icons = Group(page, "sizes.icons", Tx.icon_presets.Text, true);
        Action refreshIcons = AddIconPresets(icons, options, selection);
        var fine = Group(page, "sizes.fine", Tx.fine_adjustments_for_actions_inventory_a.Text, false);
        AddSlider(fine, Tx.action_buttons.Text, () => sizes.Actions, v => sizes.Actions = v, p => p.Actions);
        AddSlider(fine, Tx.hands_and_inventory.Text, () => sizes.Inventory, v => sizes.Inventory = v, p => p.Inventory);
        AddSlider(fine, Tx.minimap.Text, () => sizes.Minimap, v => sizes.Minimap = v, p => p.Minimap);
        AddLayoutSizes(page, options, fine);
        Action refreshChat = AddChatSizes(page, options);
        AddDetailSizes(page, options);

        page.AddChild(new HSeparator());
        page.AddChild(SizeNote(Tx.reset_includes_hud_and_chat_bases_it.Text));
        var footer = new HFlowContainer();
        var resetPage = new Button
        {
            Text = Tx.reset_sizes.Text,
            TooltipText = Tx.restores_overall_size_menu_text_hud_labe.Text,
        };
        var controls = new Button { Text = Tx.inspect_keys.Text };
        resetPage.Pressed += () => EditSizes(() => selection.Reset(sizes));
        controls.Pressed += () => ShowSettingsPage("Controls");
        footer.AddChild(resetPage);
        footer.AddChild(controls);
        page.AddChild(footer);

        _refreshSizeRows = () =>
        {
            fill.BgColor = MenuStyle.ColorsOf(options.Theme).Accent;
            RefreshFontPicks(options);
            refreshChat();
            HudSizeReadout measured = HudSizeReadout.For(options, _sizesPreviewHeight);
            chat.Text = ChatPlacement.UsesWindow(options.Hud)
                ? Loc.T(Tx.chat_text_floating_window_base, options.ChatScalePercent)
                : Loc.T(Tx.chat_text_docked_log_base, options.Hud.ChatText);
            foreach (var update in rows)
                update(measured);
            help.Text = Loc.T(Tx.scale_the_whole_interface_together_the_h, _sizesPreviewHeight)
                + (!sizes.Calibrated ? " " + Tx.percentages_use_your_earlier_sizes_until.Text : "");
        };
        Changed += _refreshSizeRows;
        Changed += refreshIcons;
        _refreshSizeRows();
        refreshIcons();
    }

    private Action AddChatSizes(VBoxContainer parent, PlayOptions options)
    {
        var page = Group(parent, "sizes.chat", Tx.chat_text_sizes.Text, false, out var expand);
        HudOptions hud = options.Hud;
        Label scale = HudNote("");
        page.AddChild(scale);
        Action refreshSizes = null;
        Control AddSize(string title, int min, int max, int step, Func<int> read, Action<int> set, string unit,
            bool docked = false, bool window = false)
        {
            Control row = BaseSlider(title, min, max, step, read, set, unit);
            page.AddChild(row);
            Label label = row.GetChild<Label>(0);
            refreshSizes += () =>
            {
                int pixels = HudSizeReadout.ChatPixels(options, _sizesPreviewHeight, docked, window);
                label.Text = Loc.T(Tx.px_base, title, pixels, read() + unit);
            };
            return row;
        }
        var first = AddSize(Tx.docked_log.Text, HudOptions.MinChatText, HudOptions.MaxChatText, 1,
            () => hud.ChatText, v => hud.ChatText = v, "", docked: true);
        _chatSizeLink = SizeLink(Tx.chat_text_sizes_2.Text, expand, first);
        AddSize(Tx.floating_window.Text, PlayOptions.MinWindowScale, PlayOptions.MaxWindowScale, 5,
            () => options.ChatScalePercent, v => options.ChatScalePercent = v, "%", window: true);
        AddSize(Tx.recent_lines_when_closed.Text, PlayOptions.MinChatLinesScale, PlayOptions.MaxChatLinesScale, 5,
            () => options.ChatLinesScalePercent, v => options.ChatLinesScalePercent = v, "%");
        return () =>
        {
            scale.Text = Loc.T(Tx.at_p_with_overall_size_and_chat, _sizesPreviewHeight, options.Sizes.Overall, options.Sizes.Chat);
            refreshSizes();
        };
    }

    private Action AddIconPresets(VBoxContainer page, PlayOptions options, HudSizeSelection selection)
    {
        HudSizes sizes = options.Sizes;
        var areas = new HFlowContainer();
        var areaButtons = new Dictionary<string, Button>();
        var combine = new CheckBox
        {
            Text = Tx.combine_areas.Text,
            TooltipText = Tx.click_an_area_to_add_it_or.Text,
        };
        var summary = SizeNote("");
        var presets = new HFlowContainer();
        var buttons = new Dictionary<int, Button>();
        var refine = new Button { Text = Tx.groups_and_icons.Text, ToggleMode = true };
        var clear = new Button { Text = Tx.clear.Text };
        var custom = new Button { Text = Tx.custom.Text, ToggleMode = true, TooltipText = Tx.return_to_your_custom_selection.Text };
        var list = new VBoxContainer { Visible = false };
        var groups = HudSizes.Icons.GroupBy(icon => icon.Group).ToList();
        var groupChecks = new Dictionary<string, CheckBox>();
        var checks = new Dictionary<string, CheckBox>();

        void Refresh()
        {
            var selected = selection.Targets(selection.Scope).ToHashSet();
            foreach ((string key, Button button) in areaButtons)
            {
                string label = HudSizeSelection.AreaLabel(key, options.Hud);
                button.Visible = label != null;
                if (label == null)
                    continue;
                button.Text = label;
                button.SetPressedNoSignal(key == selection.Scope || selection.CombineAreas && selection.Scope != HudSizeSelection.All && key != HudSizeSelection.All
                    && selected.IsSupersetOf(selection.Targets(key)));
            }
            combine.SetPressedNoSignal(selection.CombineAreas);
            custom.SetPressedNoSignal(selection.Scope == HudSizeSelection.Custom);
            custom.Disabled = !selection.HasCustom;
            clear.Disabled = selected.Count == 0;
            if (list.Visible)
            {
                foreach (var group in groups)
                {
                    int n = group.Count(icon => selected.Contains(icon.Id));
                    CheckBox check = groupChecks[group.Key];
                    check.Text = $"{group.Key} · {n}/{group.Count()}";
                    check.SetPressedNoSignal(n == group.Count());
                }
                foreach ((string id, CheckBox check) in checks)
                    check.SetPressedNoSignal(selected.Contains(id));
            }

            (int total, int? percent) = selection.Summary(sizes);
            foreach ((int value, Button button) in buttons)
            {
                button.Disabled = total == 0;
                button.SetPressedNoSignal(percent == value);
            }
            string state = percent is int common ? buttons[common].Text : Tx.mixed_sizes.Text;
            summary.Text = total == 0 ? Tx.n0_icons_selected_choose_an_area_group.Text
                : selection.Label(options.Hud) + " · " + (total == 1 ? Tx.n1_icon.Text : Loc.T(Tx.icons, total)) + " · " + state;
        }

        page.AddChild(SizeNote(Tx.choose_an_area_then_a_size_hidden.Text));
        page.AddChild(areas);
        Describe(areas, Tx.apply_icon_preset_to.Text, () => Loc.T(Tx.all_icons_hud_areas_groups_or_individual));
        foreach (string key in HudSizeSelection.Areas)
        {
            var button = new Button { ToggleMode = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var members = selection.Targets(key).ToHashSet();
            button.TooltipText = key == HudSizeSelection.All ? Tx.every_hud_icon_including_hidden_icons.Text
                : string.Join("\n", HudSizes.Icons.Where(icon => members.Contains(icon.Id)).Select(icon => icon.Label));
            button.Pressed += () =>
            {
                selection.SelectArea(key);
                Refresh();
            };
            areas.AddChild(button);
            areaButtons.Add(key, button);
        }
        var tools = new HFlowContainer();
        combine.Toggled += enabled => { selection.CombineAreas = enabled; Refresh(); };
        tools.AddChild(combine);
        custom.Pressed += () => { selection.Scope = HudSizeSelection.Custom; Refresh(); };
        clear.Pressed += () => { selection.ChooseAll(false); Refresh(); };
        tools.AddChild(custom);
        tools.AddChild(clear);
        page.AddChild(tools);
        page.AddChild(summary);
        page.AddChild(presets);
        foreach ((int percent, string title) in new[] { (75, Tx.compact.Text), (100, Tx.standard.Text), (125, Tx.large.Text) })
        {
            var button = new Button
            {
                Text = title, TooltipText = Loc.T(Tx.of_the_base_icon_size, percent),
                ToggleMode = true, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };
            button.Pressed += () => EditSizes(() => selection.Apply(sizes, percent));
            presets.AddChild(button);
            buttons.Add(percent, button);
        }
        Describe(presets, Tx.icon_presets.Text, () => Loc.T(Tx.compact_75_standard_100_large_125));

        // Use the page's own scroll so a narrow settings column can still reach every group.
        refine.Toggled += open => { list.Visible = open; Refresh(); };
        page.AddChild(refine);
        page.AddChild(list);
        list.AddChild(SizeNote(Tx.check_groups_or_icons_to_adjust_the.Text));
        foreach (var group in groups)
        {
            list.AddChild(new HSeparator());
            var header = new HBoxContainer();
            var groupCheck = new CheckBox
            {
                AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = HorizontalAlignment.Left,
            };
            groupCheck.Toggled += selected => { selection.Choose(group.Key, selected); Refresh(); };
            groupChecks.Add(group.Key, groupCheck);
            header.AddChild(groupCheck);
            var only = new Button { Text = Tx.only.Text, TooltipText = Loc.T(Tx.select_only, group.Key) };
            only.Pressed += () => { selection.Scope = group.Key; Refresh(); };
            header.AddChild(only);
            list.AddChild(header);
            var grid = new GridContainer();
            grid.Resized += () => grid.Columns = Math.Clamp((int)(grid.Size.X / 144), 1, group.Count());
            list.AddChild(grid);
            foreach (var icon in group)
            {
                var check = new CheckBox
                {
                    Text = icon.Label, AutowrapMode = TextServer.AutowrapMode.WordSmart,
                    SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = HorizontalAlignment.Left,
                };
                check.Toggled += selected =>
                {
                    selection.Choose(icon.Id, selected);
                    Refresh();
                };
                grid.AddChild(check);
                checks.Add(icon.Id, check);
            }
        }
        var done = new Button { Text = Tx.back_to_icon_presets.Text };
        done.Pressed += () => { refine.ButtonPressed = false; refine.GrabFocus(); };
        list.AddChild(done);
        return Refresh;
    }
}
