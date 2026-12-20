using System.Linq;
using Godot;
using Anomaly.Client.Shared;
using I18n = Anomaly.Core.DmShim.I18n;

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
        VBoxContainer body = Group(page, "access.fonts", I18n.T("Fonts"), false);
        (string Heading, (FontRole Role, string Label)[] Rows)[] sections =
        {
            (I18n.T("HUD"), new[]
            {
                (FontRole.Hotbar, I18n.T("Hotbar and slot labels")), (FontRole.KeyCaps, I18n.T("Key caps")), (FontRole.ActionBar, I18n.T("Action bar")),
                (FontRole.ThingsGrid, I18n.T("Things here")), (FontRole.Radial, I18n.T("Radial menus")), (FontRole.Screentips, I18n.T("Hover names")),
                (FontRole.Tooltips, I18n.T("Tooltips")), (FontRole.Balloons, I18n.T("Balloon alerts")), (FontRole.ProgressBars, I18n.T("Progress bars")),
                (FontRole.Minimap, I18n.T("Minimap labels")), (FontRole.HudText, I18n.T("HUD text (Stat Panel button, cursor mode hint)")),
            }),
            (I18n.T("Chat"), new[] { (FontRole.ChatLog, I18n.T("Chat log")), (FontRole.ChatOverlay, I18n.T("Chat lines over the view")), (FontRole.ChatTabs, I18n.T("Chat tabs and buttons")) }),
            (I18n.T("Guidebook"), new[] { (FontRole.GuidebookHeadings, I18n.T("Headings")), (FontRole.Guidebook, I18n.T("Text")) }),
            (I18n.T("Esc menu"), new[] { (FontRole.EscHeadings, I18n.T("Headings and buttons")), (FontRole.EscText, I18n.T("Text")) }),
            (I18n.T("Settings"), new[] { (FontRole.SettingsHeadings, I18n.T("Headings and tabs")), (FontRole.SettingsButtons, I18n.T("Buttons")), (FontRole.SettingsText, I18n.T("Text")) }),
            (I18n.T("Game windows"), new[] { (FontRole.TguiTitles, I18n.T("Titles")), (FontRole.TguiText, I18n.T("Text")) }),
            (I18n.T("HUD windows (Stat Panel, say bar, popups)"), new[] { (FontRole.HudWindowTitles, I18n.T("Titles")), (FontRole.HudWindowText, I18n.T("Text")) }),
            (I18n.T("Character Preferences and Late Join"), new[] { (FontRole.LobbyTitles, I18n.T("Titles")), (FontRole.LobbyText, I18n.T("Text")) }),
        };
        _fontPicks.Clear();
        // presets set every row at once: Default (each row's default) or Plain (Verdana everywhere, without the pixel faces); Custom marks rows picked apart
        string[] presetFonts = { FontRoles.Default, FontRoles.Verdana };
        Control presets = Choice(I18n.T("Preset"), new[] { (I18n.T("Default"), 0), (I18n.T("Plain"), 1), (I18n.T("Custom"), 2) }, PresetOf(options), v =>
        {
            if (v >= presetFonts.Length)
                return;
            foreach (FontRole role in FontRoles.All)
                options.SetFont(role, presetFonts[v]);
            MenuStyle.SetFonts(options);
            RefreshFontPicks(options);
        });
        _fontPreset = presets.GetChild<OptionButton>(1);
        _fontPreset.TooltipText = I18n.T("Default: pixel fonts for HUD labels, tabs and titles, Verdana for chat and window text. Plain: Verdana for all text, no pixel fonts");
        body.AddChild(presets);
        foreach ((string heading, (FontRole Role, string Label)[] rows) in sections)
        {
            body.AddChild(Heading(heading));
            foreach ((FontRole role, string label) in rows)
            {
                // "Default" names the font it stands for, so the list shows what the row draws in now
                var choices = FontRoles.Fonts.Select((name, i) => (name == FontRoles.Default ? I18n.T("Default") + " (" + FontRoles.DefaultOf(role) + ")" : name, i)).ToArray();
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
            var reset = new Button { Text = "↺", TooltipText = I18n.T("Reset [] to 100%", title), CustomMinimumSize = new Vector2(30, 26) };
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
                value.Text = pixels == null ? $"{percent}%" : $"{percent}% · {pixels(measured)} px";
                value.AddThemeColorOverride("font_color", fill.BgColor);
            });
            return caption;
        }

        AddSlider(page, I18n.T("Overall size"), () => sizes.Overall, v => sizes.Overall = v, max: HudSizes.MaxOverall);
        var help = SizeNote("");
        page.AddChild(help);
        AddSlider(page, I18n.T("Right-click list, wheel and Things here"), () => options.RadialScalePercent, v => options.RadialScalePercent = v, max: 200, min: 50);
        AddSlider(page, I18n.T("Settings and menu text"), () => sizes.MenuText, v => sizes.MenuText = v, max: HudSizes.MaxMenu, min: HudSizes.MinMenu);
        AddSlider(page, I18n.T("HUD labels"), () => sizes.HudLabels, v => sizes.HudLabels = v, max: HudSizes.MaxLabels);
        var chat = AddSlider(page, I18n.T("Chat text"), () => sizes.Chat, v => sizes.Chat = v, p => p.Chat, HudSizes.MaxChat);
        page.AddChild(BaseSlider("Windows and tooltips scale (Ctrl+=, Ctrl+-)", PlayOptions.MinWindowScale, PlayOptions.MaxWindowScale, 5,
            () => options.WindowScalePercent, v => options.WindowScalePercent = v, "%"));

        var icons = Group(page, "sizes.icons", I18n.T("Icon presets"), true);
        Action refreshIcons = AddIconPresets(icons, options, selection);
        var fine = Group(page, "sizes.fine", I18n.T("Fine adjustments for actions, inventory and minimap"), false);
        AddSlider(fine, I18n.T("Action buttons"), () => sizes.Actions, v => sizes.Actions = v, p => p.Actions);
        AddSlider(fine, I18n.T("Hands and inventory"), () => sizes.Inventory, v => sizes.Inventory = v, p => p.Inventory);
        AddSlider(fine, I18n.T("Minimap"), () => sizes.Minimap, v => sizes.Minimap = v, p => p.Minimap);
        AddLayoutSizes(page, options, fine);
        Action refreshChat = AddChatSizes(page, options);
        AddDetailSizes(page, options);

        page.AddChild(new HSeparator());
        page.AddChild(SizeNote(I18n.T("Reset includes HUD and chat bases. It keeps your font choice, right-click slider and window scale.")));
        var footer = new HFlowContainer();
        var resetPage = new Button
        {
            Text = I18n.T("Reset sizes"),
            TooltipText = I18n.T("Restores overall size, menu text, HUD labels, chat text, fine percentages and icon presets. Also resets the four HUD bases and three chat text bases. Window scale and other advanced settings stay unchanged."),
        };
        var controls = new Button { Text = I18n.T("Inspect keys →") };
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
                ? I18n.T("Chat text · floating window (base []%)", options.ChatScalePercent)
                : I18n.T("Chat text · docked log (base [])", options.Hud.ChatText);
            foreach (var update in rows)
                update(measured);
            help.Text = I18n.T("Scale the whole interface together: the HUD, minimap, right-click list, chat and every window with its text. Pixels show base sizes at []p before icon presets and layout limits.", _sizesPreviewHeight)
                + (!sizes.Calibrated ? " " + I18n.T("Percentages use your earlier sizes until you reset this page.") : "");
        };
        Changed += _refreshSizeRows;
        Changed += refreshIcons;
        _refreshSizeRows();
        refreshIcons();
    }

    private Action AddChatSizes(VBoxContainer parent, PlayOptions options)
    {
        var page = Group(parent, "sizes.chat", I18n.T("Chat text sizes"), false, out var expand);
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
                label.Text = I18n.T("[] · [] px (base [])", title, pixels, read() + unit);
            };
            return row;
        }
        var first = AddSize(I18n.T("Docked log"), HudOptions.MinChatText, HudOptions.MaxChatText, 1,
            () => hud.ChatText, v => hud.ChatText = v, "", docked: true);
        _chatSizeLink = SizeLink(I18n.T("Chat text sizes →"), expand, first);
        AddSize(I18n.T("Floating window"), PlayOptions.MinWindowScale, PlayOptions.MaxWindowScale, 5,
            () => options.ChatScalePercent, v => options.ChatScalePercent = v, "%", window: true);
        AddSize(I18n.T("Recent lines when closed"), PlayOptions.MinChatLinesScale, PlayOptions.MaxChatLinesScale, 5,
            () => options.ChatLinesScalePercent, v => options.ChatLinesScalePercent = v, "%");
        return () =>
        {
            scale.Text = I18n.T("At []p with overall size []% and chat text []%.", _sizesPreviewHeight, options.Sizes.Overall, options.Sizes.Chat);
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
            Text = I18n.T("Combine areas"),
            TooltipText = I18n.T("Click an area to add it or remove it from the current selection."),
        };
        var summary = SizeNote("");
        var presets = new HFlowContainer();
        var buttons = new Dictionary<int, Button>();
        var refine = new Button { Text = I18n.T("Groups and icons"), ToggleMode = true };
        var clear = new Button { Text = I18n.T("Clear") };
        var custom = new Button { Text = I18n.T("Custom"), ToggleMode = true, TooltipText = I18n.T("Return to your custom selection.") };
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
            string state = percent is int common ? buttons[common].Text : I18n.T("Mixed sizes");
            summary.Text = total == 0 ? I18n.T("0 icons selected. Choose an area, group or icon.")
                : selection.Label(options.Hud) + " · " + (total == 1 ? I18n.T("1 icon") : I18n.T("[] icons", total)) + " · " + state;
        }

        page.AddChild(SizeNote(I18n.T("Choose an area, then a size. Hidden icons in that area are included.")));
        page.AddChild(areas);
        Describe(areas, I18n.T("Apply icon preset to"), () => I18n.T("All icons, HUD areas, groups or individual icons"));
        foreach (string key in HudSizeSelection.Areas)
        {
            var button = new Button { ToggleMode = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var members = selection.Targets(key).ToHashSet();
            button.TooltipText = key == HudSizeSelection.All ? I18n.T("Every HUD icon, including hidden icons.")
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
        foreach ((int percent, string title) in new[] { (75, I18n.T("Compact")), (100, I18n.T("Standard")), (125, I18n.T("Large")) })
        {
            var button = new Button
            {
                Text = title, TooltipText = I18n.T("[]% of the base icon size", percent),
                ToggleMode = true, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };
            button.Pressed += () => EditSizes(() => selection.Apply(sizes, percent));
            presets.AddChild(button);
            buttons.Add(percent, button);
        }
        Describe(presets, I18n.T("Icon presets"), () => I18n.T("Compact 75% / Standard 100% / Large 125%"));

        // Use the page's own scroll so a narrow settings column can still reach every group.
        refine.Toggled += open => { list.Visible = open; Refresh(); };
        page.AddChild(refine);
        page.AddChild(list);
        list.AddChild(SizeNote(I18n.T("Check groups or icons to adjust the selection. Clear first to start with none.")));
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
            var only = new Button { Text = I18n.T("Only"), TooltipText = I18n.T("Select only []", group.Key) };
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
        var done = new Button { Text = I18n.T("Back to icon presets") };
        done.Pressed += () => { refine.ButtonPressed = false; refine.GrabFocus(); };
        list.AddChild(done);
        return Refresh;
    }
}
