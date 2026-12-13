using System.Linq;
using Godot;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Maptext;
using Anomaly.Protocol;
using I18n = Anomaly.Core.DmShim.I18n;

namespace Anomaly.Client.Hud;

// chat.md 7.3: the Settings window's Chat tab, tg's chat panel's Text Highlights (TextHighlight.tsx: TextHighlightSettings and
// TextHighlightSetting) where tg has them, the chat's settings: each setting's switches (Enabled, Whole message, Exact, Case, Sound), its sound,
// volume and colour, its Characters and Jobs filters, its words and Delete; Add Highlight Setting with tg's warning from ten settings; and Apply
// now, which highlights the kept lines again. Under them, Starlight's automatic name and job entry: its switch, its colour and its words, read only.
public partial class OptionsPanel
{
    private VBoxContainer _highlightList;
    private Label _highlightWarning, _autoWords;
    private PlayerInfoMessage _autoWordsOf;
    private bool _autoWordsShown;

    /// <summary>The player info the server last sent (protocol 105), for the character filter's names and the automatic entry's words; set by the scene.</summary>
    public Func<PlayerInfoMessage> PlayerInfo { get; set; }

    /// <summary>tg's "Apply now": the chat's kept lines are to be highlighted again with the settings.</summary>
    public event Action HighlightsApplied;

    private void BuildChatTab(VBoxContainer page, PlayOptions options)
    {
        var common = Group(page, "chat.layout", I18n.T("Layout and appearance"), true);
        AddChatPlacement(common, options);
        common.AddChild(Check("Compact chat layout", options.CompactChat, v => options.CompactChat = v));
        common.AddChild(Check("Channel button in chat (when hidden, the input names the channel)", options.ChatChannelButton, v => options.ChatChannelButton = v));
        common.AddChild(Slider("Chat background opacity", 0, 100, 5, options.ChatOpacityPercent, v => options.ChatOpacityPercent = (int)v, "%"));
        common.AddChild(_chatSizeLink);

        ChatHighlightOptions highlights = options.Highlights;
        VBoxContainer text = Group(page, "chat.highlights", I18n.T("Text highlights"), true);
        _highlightList = new VBoxContainer();
        _highlightList.AddThemeConstantOverride("separation", 8);
        text.AddChild(_highlightList);
        // Describe the stable list once. Individual rule controls are rebuilt when rules change.
        Describe(_highlightList, I18n.T("Highlight rule switches"),
            () => string.Join(" / ", SettingsLayout.HighlightSwitches.Select(flag => I18n.T(flag.Label))));
        var add = new Button { Text = "+ Add highlight setting", FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        add.Pressed += () =>
        {
            Apply(() => highlights.Add());
            FillHighlights(highlights);
        };
        _highlightWarning = new Label { Text = "Large amounts of highlights can potentially cause performance issues!", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _highlightWarning.AddThemeColorOverride("font_color", new Color(1f, 0.35f, 0.35f));
        var addRow = AdaptiveRow();
        addRow.AddChild(add);
        addRow.AddChild(_highlightWarning);
        text.AddChild(addRow);
        var apply = new Button { Text = "Apply now", FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        apply.Pressed += () => HighlightsApplied?.Invoke();
        var applyNote = new Label { Text = "New settings take new lines; Apply now highlights the chat again, newest lines first (half a second at most)." };
        applyNote.AddThemeColorOverride("font_color", MenuStyle.Dim);
        applyNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        applyNote.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var applyRow = AdaptiveRow();
        applyRow.AddChild(apply);
        applyRow.AddChild(applyNote);
        text.AddChild(applyRow);
        FillHighlights(highlights);

        // beyond tg: the character's name and its parts and the job's words, matched only in what is said
        VBoxContainer auto = Group(page, "chat.auto_highlight", I18n.T("Name and job"), true);
        auto.AddChild(Tip(Check("Highlight my name and job", highlights.Auto, v =>
        {
            highlights.Auto = v;
            _autoWordsShown = false;
        }), "Your character's name, its parts and your job's words are highlighted in what others say (not in the speaker's own name)."));
        auto.AddChild(Row("Colour", ColourButton(highlights.AutoColor, ChatHighlightOptions.DefaultAutoColor, c => highlights.AutoColor = c)));
        _autoWords = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _autoWords.AddThemeColorOverride("font_color", MenuStyle.Dim);
        auto.AddChild(_autoWords);
        RefreshAutoWords();
        AddChatTranslation(page, options);
    }

    private void AddChatPlacement(VBoxContainer page, PlayOptions options)
    {
        HudOptions hud = options.Hud;
        var placement = HudPair(I18n.T("Chat placement"), I18n.T("Docked"), I18n.T("Floating"),
            () => hud.FloatChat, floating => hud.FloatChat = floating, label: true);
        page.AddChild(placement);
        Label hint = HudNote("");
        page.AddChild(hint);

        void RefreshChat()
        {
            placement.Visible = hud.Layout == HudLayoutKind.Docked;
            string key = SettingsHints.Key(options.Bindings, PlayAction.ChatWindow);
            hint.Text = !hud.ShowChat ? I18n.T("Show chat is off. Enable it on the HUD page to show your chosen placement.")
                : !placement.Visible ? I18n.T("Chat floats in Upstream. Choose Docked on the HUD page to put chat in the side bar. Chat window key · []", key)
                : !hud.FloatChat ? I18n.T("Chat stays in the side bar. Choose Floating to move and resize it.")
                : I18n.T("Drag the title bar to move chat or an edge to resize it. Chat window key · []", key);
        }
        _refreshHandSettings += RefreshChat;
    }

    // the settings' rows, made again when one is added or deleted
    private void FillHighlights(ChatHighlightOptions highlights)
    {
        foreach (Node child in _highlightList.GetChildren())
        {
            _highlightList.RemoveChild(child);
            child.QueueFree();
        }
        foreach (HighlightSetting setting in highlights.Settings)
            _highlightList.AddChild(HighlightRows(highlights, setting));
        _highlightWarning.Visible = highlights.Settings.Count >= ChatHighlightOptions.WarnAfter;
    }

    // tg's TextHighlightSetting
    private Control HighlightRows(ChatHighlightOptions highlights, HighlightSetting s)
    {
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", MenuStyle.Frame());
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 4);
        frame.AddChild(rows);

        // Flow between complete switches. Wrapping inside each CheckButton lets Godot
        // measure just the toggle, squeezing the text to a tall, unreadable column.
        var switches = new HFlowContainer();
        switches.AddThemeConstantOverride("h_separation", 12);
        switches.AddThemeConstantOverride("v_separation", 6);
        foreach (var flag in SettingsLayout.HighlightSwitches)
        {
            var toggle = new CheckButton
            {
                Text = I18n.T(flag.Label), TooltipText = I18n.T(flag.Tip), ButtonPressed = flag.Read(s),
                AutowrapMode = TextServer.AutowrapMode.Off, SizeFlagsHorizontal = SizeFlags.ShrinkBegin,
            };
            toggle.Toggled += value => Apply(() => flag.Write(s, value));
            switches.AddChild(toggle);
        }
        rows.AddChild(switches);

        var sound = new HFlowContainer();
        var pick = new OptionButton { FocusMode = FocusModeEnum.None };
        foreach ((string label, string _) in ChatHighlightOptions.Sounds)
            pick.AddItem(label);
        pick.Selected = Math.Max(0, Array.FindIndex(ChatHighlightOptions.Sounds, x => x.File == s.SoundFile));
        pick.ItemSelected += index => Apply(() => s.SoundFile = ChatHighlightOptions.Sounds[(int)index].File);
        sound.AddChild(pick);
        var volume = new Label { Text = s.SoundVolumePercent + "%", CustomMinimumSize = new Vector2(44, 0) };
        var slider = new HSlider { MinValue = 0, MaxValue = 100, Step = 1, Value = s.SoundVolumePercent, CustomMinimumSize = new Vector2(120, 24), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        slider.ValueChanged += v =>
        {
            volume.Text = (int)v + "%";
            Apply(() => s.SoundVolumePercent = (int)v);
        };
        var level = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        level.AddChild(slider);
        level.AddChild(volume);
        sound.AddChild(level);
        sound.AddChild(ColourButton(s.Color, HighlightSetting.DefaultColor, c => s.Color = c));
        rows.AddChild(sound);

        var filters = new HFlowContainer();
        filters.AddChild(CharacterFilter(s));
        var jobs = new LineEdit
        {
            Text = s.JobFilter, PlaceholderText = "Job titles, e.g. (Captain, Assistant)", MaxLength = ChatHighlightOptions.MaxJobFilterChars,
            CustomMinimumSize = new Vector2(160, 0),
            SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = "Jobs: empty for all; the setting works only while you play one of these jobs.",
        };
        void CommitJobs()
        {
            string value = ChatHighlightOptions.CleanText(jobs.Text, ChatHighlightOptions.MaxJobFilterChars);
            if (value != s.JobFilter)
                Apply(() => s.JobFilter = value);
        }
        jobs.TextSubmitted += _ => CommitJobs();
        jobs.FocusExited += CommitJobs;
        filters.AddChild(jobs);
        var delete = new Button { Text = "✕ Delete", FocusMode = FocusModeEnum.None };
        delete.Pressed += () =>
        {
            Apply(() => highlights.Remove(s));
            FillHighlights(highlights);
        };
        filters.AddChild(delete);
        rows.AddChild(filters);

        var words = new LineEdit
        {
            Text = s.Text, MaxLength = ChatHighlightOptions.MaxTextChars, SizeFlagsHorizontal = SizeFlags.ExpandFill,
            PlaceholderText = "Put words to highlight here. Separate terms with commas, i.e. (term1, term2, term3)",
        };
        void ShowRegex() => words.AddThemeColorOverride("font_color", s.RegexInvalid ? new Color(1f, 0.35f, 0.35f) : MenuStyle.Text); // tg: a red border
        void CommitWords()
        {
            string value = ChatHighlightOptions.CleanText(words.Text);
            if (value != s.Text)
                Apply(() => s.Text = value);
            ShowRegex();
        }
        words.TextSubmitted += _ => CommitWords();
        words.FocusExited += CommitWords;
        ShowRegex();
        rows.AddChild(words);
        return frame;
    }

    // tg's ColorBox and colour input, as Godot's colour picker; the colour is kept when the picker closes
    private Control ColourButton(string colour, string fallback, Action<string> set)
    {
        if (!MaptextMarkup.TryColor(colour, out uint rgba))
            MaptextMarkup.TryColor(fallback, out rgba);
        var button = new ColorPickerButton { Color = ChatText.ToColor(rgba | 0xFF), EditAlpha = false, CustomMinimumSize = new Vector2(48, 24), FocusMode = FocusModeEnum.None, TooltipText = "Highlight colour" };
        button.PopupClosed += () =>
        {
            string picked = "#" + button.Color.ToHtml(false);
            Apply(() => set(picked));
        };
        return button;
    }

    // tg's Characters: all / N dropdown of the known characters (the saved ones, the current one and any still selected), each checked or not
    private Control CharacterFilter(HighlightSetting s)
    {
        var button = new MenuButton { FocusMode = FocusModeEnum.None, Flat = false };
        void Label() => button.Text = s.CharacterFilter.Count > 0 ? "Characters: " + s.CharacterFilter.Count : "Characters: all";
        Label();
        PopupMenu menu = button.GetPopup();
        menu.HideOnCheckableItemSelection = false;
        var names = new List<string>();
        button.AboutToPopup += () =>
        {
            menu.Clear();
            names.Clear();
            PlayerInfoMessage info = PlayerInfo?.Invoke();
            foreach (string name in (info?.Characters ?? Array.Empty<string>()).Concat(s.CharacterFilter).Append(info?.Character))
            {
                if (ChatHighlightOptions.CleanName(name) is string clean && !names.Contains(clean))
                    names.Add(clean);
            }
            if (names.Count == 0)
                menu.AddItem("No known characters yet. Join the game once to fill this list.");
            foreach (string name in names)
            {
                menu.AddCheckItem(name);
                menu.SetItemChecked(menu.ItemCount - 1, s.CharacterFilter.Contains(name));
            }
        };
        menu.IndexPressed += index =>
        {
            if (index < 0 || index >= names.Count)
                return;
            string name = names[(int)index];
            bool on = !s.CharacterFilter.Contains(name);
            if (on && s.CharacterFilter.Count >= ChatHighlightOptions.MaxCharacters)
                return;
            Apply(() =>
            {
                if (on)
                    s.CharacterFilter.Add(name);
                else
                    s.CharacterFilter.Remove(name);
            });
            menu.SetItemChecked((int)index, on);
            Label();
        };
        return button;
    }

    // the automatic entry's words, read only, again when the server's player info or the switch changes
    private void RefreshAutoWords()
    {
        if (_autoWords == null)
            return;
        PlayerInfoMessage info = PlayerInfo?.Invoke();
        if (_autoWordsShown && ReferenceEquals(info, _autoWordsOf))
            return;
        _autoWordsShown = true;
        _autoWordsOf = info;
        List<(string Word, bool Whole)> words = _options.Highlights.Auto ? AutoHighlight.Words(info?.Character, info?.Job) : new();
        _autoWords.Text = !_options.Highlights.Auto ? "Off."
            : words.Count == 0 ? "Nothing yet: your name and job come when you join the round."
            : "Highlighted: " + string.Join(", ", words.Select(w => w.Whole ? "\"" + w.Word + "\"" : w.Word));
    }
}
