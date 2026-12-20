using System.Linq;
using System.Threading.Tasks;
using Godot;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Speech;
using Anomaly.Client.Speech;

namespace Anomaly.Client.Hud;

// D467: the first-run setup's pages, made with this window's own rows, so each setting is the same control and setting as in Settings and the
// two follow each other (_refreshHandSettings runs on every change).
public partial class OptionsPanel
{
    private FirstSetupWindow _setup;
    private Label _setupHeard;

    /// <summary>D467: the setup's chat translation try: the scene's translator, null when it gave no translation.</summary>
    public Func<string, Task<string>> TranslateSample { get; set; }

    /// <summary>D467: the setup's speech to text try, held (true) and let go (false); the scene answers with <see cref="ShowHeard"/>.</summary>
    public event Action<bool> SetupMicHeld;

    /// <summary>D467: what the setup's speech to text try heard, or what it is doing ("Listening...").</summary>
    public void ShowHeard(string text)
    {
        if (_setupHeard != null)
            Show(_setupHeard, text);
    }

    /// <summary>D467: the first-run setup, made once; <paramref name="finished"/> runs on its last page's Finish.</summary>
    public FirstSetupWindow BuildFirstSetup(Action finished)
    {
        PlayOptions options = _options;
        _setup = new FirstSetupWindow(() => options.Bindings, options.Sizes) { Finished = finished, ScaleFor = options.WindowScaleFor };
        _refreshHandSettings += _setup.Restyle; // a new menu text size
        (_describeTab, _describeGroup) = ("", ""); // the guidebook lists Settings' own rows only

        VBoxContainer controls = _setup.PageOf(FirstSetupPage.Controls);
        controls.AddChild(Row("Control preset", PresetPick(options)));
        var keys = new GridContainer { Columns = 4 }; // two actions a row, so the page fits a 720p screen
        keys.AddThemeConstantOverride("h_separation", 24);
        controls.AddChild(keys);
        string shown = null;
        void ShowKeys()
        {
            (string Action, string Keys)[] rows = FirstSetup.KeyRows(options.Bindings).ToArray();
            string now = string.Join("\n", rows);
            if (now == shown)
                return;
            shown = now;
            foreach (Node child in keys.GetChildren())
                child.QueueFree();
            foreach ((string action, string bound) in rows)
            {
                keys.AddChild(new Label { Text = action, SizeFlagsHorizontal = SizeFlags.ExpandFill });
                var key = new Label { Text = bound };
                key.AddThemeColorOverride("font_color", MenuStyle.Accent);
                keys.AddChild(key);
            }
        }
        ShowKeys();
        _refreshHandSettings += ShowKeys;

        VBoxContainer ui = _setup.PageOf(FirstSetupPage.Interface);
        AddThemeRows(ui, options);
        HudOptions hud = options.Hud;
        ui.AddChild(HudPair("HUD layout", "Upstream", "Docked", () => hud.Layout == HudLayoutKind.Docked,
            dock => hud.Layout = dock ? HudLayoutKind.Docked : HudLayoutKind.Upstream, true));
        ui.AddChild(BaseSlider("Interface size", HudSizes.Minimum, HudSizes.MaxOverall, HudSizes.Step, () => options.Sizes.Overall, v => options.Sizes.Overall = v, "%"));

        VBoxContainer translation = _setup.PageOf(FirstSetupPage.Translation);
        translation.AddChild(TranslationSwitch(options));
        translation.AddChild(Row("Translate the chat into", TranslationPick(options)));
        Label translationStatus = Note(translation);
        Label sample = Result(translation);
        translation.AddChild(SetupButton("Translate a sample line", async () =>
        {
            if (!options.ChatTranslation || !SpeechStore.IsInstalled(ChatTranslation.Model))
            {
                Show(sample, options.ChatTranslation ? "The translator is still downloading." : "Turn the translation on first.");
                return;
            }
            string line = options.ChatTranslationLanguage == "en" ? "Привет! Кто-нибудь знает, где медбей?" : "Hello! Does anyone know where the medbay is?";
            Show(sample, "Translating...");
            string translated = TranslateSample == null ? null : await TranslateSample(line);
            if (IsInstanceValid(sample))
                Show(sample, translated == null ? "No translation this time; try again in a moment." : $"{line}\n→ {translated}");
        }));
        translation.MoveChild(sample, -1); // the result under the button

        VBoxContainer tts = _setup.PageOf(FirstSetupPage.TextToSpeech);
        tts.AddChild(TextToSpeechSwitch(options));
        Label ttsStatus = Note(tts);
        Label ttsNote = Result(tts);
        var tests = new HBoxContainer();
        void Test(bool radio)
        {
            Show(ttsNote, !options.TextToSpeech ? "Turn text to speech on first."
                : !SpeechStore.IsInstalled(SpeechModel.Tts) ? "The voices are still downloading." : "");
            if (ttsNote.Text.Length == 0)
                VoiceTested?.Invoke(radio);
        }
        tests.AddChild(SetupButton("Test voice", () => Test(false)));
        tests.AddChild(SetupButton("Test over the radio", () => Test(true)));
        tts.AddChild(tests);
        tts.MoveChild(ttsNote, -1); // the result under the buttons

        VBoxContainer stt = _setup.PageOf(FirstSetupPage.SpeechToText);
        stt.AddChild(SpeechToTextSwitch(options));
        stt.AddChild(Row("Microphone", Microphones(options)));
        stt.AddChild(Row("Speech to text language", RecognitionPick(options)));
        Label sttStatus = Note(stt);
        var hold = new Button { Text = "Hold here and speak", FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        hold.ButtonDown += () => SetupMicHeld?.Invoke(true);
        hold.ButtonUp += () => SetupMicHeld?.Invoke(false);
        stt.AddChild(hold);
        _setupHeard = Result(stt);

        _setup.PageOf(FirstSetupPage.Done).AddChild(SetupButton("Open Settings", () => Visible = true));

        _setup.Tick = () =>
        {
            translationStatus.Text = SpeechDownloads.Status(ChatTranslation.Model);
            ttsStatus.Text = SpeechDownloads.Status(SpeechModel.Tts);
            sttStatus.Text = SpeechDownloads.Status(SpeechModel.SttFor(options.RecognitionLanguages()));
        };
        _setup.Restyle();
        return _setup;
    }

    // Settings' and the setup's twins: each made the same way and kept in step with the option (_refreshHandSettings)

    private CheckButton TextToSpeechSwitch(PlayOptions options) => HudSwitch("Text to speech: voice what characters say", () => options.TextToSpeech, v =>
    {
        options.TextToSpeech = v;
        if (v)
            SpeechDownloads.Ensure(SpeechModel.Tts);
    });

    private CheckButton SpeechToTextSwitch(PlayOptions options) => HudSwitch("Speech to text: hold the push to talk key and speak to type", () => options.SpeechToText, v =>
    {
        options.SpeechToText = v;
        if (v)
            SpeechDownloads.Ensure(SpeechModel.SttFor(options.RecognitionLanguages()));
    });

    private CheckButton TranslationSwitch(PlayOptions options) => HudSwitch(
        "Translate other players' chat lines, the original under the translation (Tencent's Hy-MT3 model, Apache-2.0)", () => options.ChatTranslation, v =>
        {
            options.ChatTranslation = v;
            if (v)
                EnsureTranslation();
        });

    private OptionButton TranslationPick(PlayOptions options)
    {
        var pick = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach ((string code, string name) in ChatTranslation.Targets)
        {
            pick.AddItem(name);
            pick.SetItemMetadata(pick.ItemCount - 1, code);
        }
        void Show()
        {
            for (int i = 0; i < pick.ItemCount; i++)
            {
                if (pick.GetItemMetadata(i).AsString() == options.ChatTranslationLanguage)
                    pick.Selected = i;
            }
        }
        Show();
        pick.ItemSelected += index => Apply(() => options.ChatTranslationLanguage = pick.GetItemMetadata((int)index).AsString());
        _refreshHandSettings += Show;
        return pick;
    }

    // D313: speech to text in one chosen language, or the closest picked one
    private OptionButton RecognitionPick(PlayOptions options)
    {
        var pick = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        pick.ItemSelected += index => Apply(() => options.SpeechToTextLanguage = pick.GetItemMetadata((int)index).AsString());
        _recognitionPicks.Add(pick);
        FillRecognitionLanguages(options);
        _refreshHandSettings += () =>
        {
            int chosen = Enumerable.Range(0, pick.ItemCount).FirstOrDefault(i => pick.GetItemMetadata(i).AsString() == options.SpeechToTextLanguage);
            pick.Selected = chosen;
        };
        return pick;
    }

    private OptionButton Microphones(PlayOptions options) => Devices(AudioServer.GetInputDeviceList(), () => options.InputDevice, v => options.InputDevice = v);

    private static Label Note(VBoxContainer page)
    {
        var label = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        page.AddChild(label);
        return label;
    }

    // a try's result line: no empty line under the button until it has something to say
    private static Label Result(VBoxContainer page)
    {
        Label label = Note(page);
        label.Visible = false;
        return label;
    }

    private static void Show(Label result, string text)
    {
        result.Text = text;
        result.Visible = text.Length > 0;
    }

    private static Button SetupButton(string text, Action pressed)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        button.Pressed += pressed;
        return button;
    }
}
