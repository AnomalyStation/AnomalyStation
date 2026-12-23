using System.Linq;
using Anomaly.Protocol;
using Tx = Anomaly.Client.Texts.client_Shared_Tgui_Interfaces_InstrumentEditor;

namespace Anomaly.Client.Shared.Tgui.Interfaces;

// Translated from tgstation (snapshot 1d99bd7f): tgui/packages/tgui/interfaces/InstrumentEditor.tsx (silicons SI6c, D326). The ID label's
// dotted underline and its tooltip are the label's tooltip; the Divider between the two columns is the kit's.
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.

public static class InstrumentEditor
{
    // tg: InstrumentEditor.tsx:52
    public static UiNode Render(TguiContext c) => c.Window(750, 500, null,
        Settings(c),
        new UiNode(UiKind.Collapsible) { Key = "editor", Open = true, Title = Tx.music_editor.Text, Icon = "pencil" }.With(Editing(c)),
        new UiNode(UiKind.Collapsible) { Key = "help", Title = Tx.help_section.Text, Icon = "question" }.With(Help(c)));

    private static UiNode Number(string key, double value, double min, double max, Action<double> change, bool disabled = false) => new UiNode(UiKind.NumberInput)
    {
        Key = key,
        Value = value,
        MinValue = min,
        MaxValue = max,
        Step = 1,
        Disabled = disabled,
        OnChange = change,
    };

    // tg: InstrumentEditor.tsx:70
    private static UiNode Settings(TguiContext c)
    {
        UiValue d = c.Data;
        bool playing = d.Truthy("playing"), canSwitch = d.Truthy("can_switch_instrument"), ready = d.Truthy("instrument_ready"), sustain = d.Truthy("sustain_indefinitely");
        IReadOnlyList<UiValue> instruments = d.Arr("possible_instruments");
        IReadOnlyList<UiValue> lines = d.Arr("lines");
        var section = new UiNode(UiKind.Section) { Key = "settings", Title = Tx.settings.Text };
        if (lines.Count > 0)
            section.With(new UiNode(UiKind.Box) { Key = "play", FontSize = "16px" }.With(
                new UiNode(UiKind.Button) { Key = "play_music", Text = playing ? Tx.stop_music.Text : Tx.start_playing.Text, OnClick = () => c.Act("play_music") }));
        section.With(
            new UiNode(UiKind.Stack) { Key = "id" }.With(
                new UiNode(UiKind.StackItem) { Text = Tx.id.Text, Tooltip = Tx.all_nearby_instruments_with_the_same_id.Text, Underline = true },
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Input) { Key = "id_input", MaxLength = 20, TextValue = d.Str("id"), CommitOnly = true, OnInput = value => c.Act("set_instrument_id", ("id", value)) })),
            new UiNode(UiKind.Stack) { Key = "repeats" }.With(
                new UiNode(UiKind.StackItem) { Text = Tx.repeats_left.Text },
                new UiNode(UiKind.StackItem).With(Number("repeat", d.Num("repeat"), 0, d.Num("max_repeats"), v => c.Act("set_repeat_amount", ("amount", v)), playing))),
            !canSwitch ? null : new UiNode(UiKind.Stack) { Key = "instrument", Fill = true }.With(
                new UiNode(UiKind.StackItem) { Text = Tx.instrument_using.Text },
                new UiNode(UiKind.StackItem) { Grow = 1 }.With(new UiNode(UiKind.Dropdown)
                {
                    Key = "instrument_pick",
                    Width = "40%",
                    TextValue = d.Str("using_instrument"),
                    Options = instruments.Select(i => i.Str("name")).ToArray(),
                    OnSelected = name => c.Act("change_instrument", ("new_instrument", instruments.FirstOrDefault(i => i.Str("name") == name)?.Str("id"))),
                })),
            new UiNode(UiKind.Stack) { Key = "columns" }.With(
                new UiNode(UiKind.StackItem) { Key = "playback" }.With(new UiNode(UiKind.Stack) { Vertical = true }.With(
                    new UiNode(UiKind.Box) { Text = Tx.playback_settings.Text },
                    new UiNode(UiKind.Stack) { Key = "shift" }.With(
                        new UiNode(UiKind.StackItem).With(Number("note_shift", d.Num("note_shift"), d.Num("note_shift_min"), d.Num("note_shift_max"), v => c.Act("set_note_shift", ("amount", v)))),
                        new UiNode(UiKind.StackItem) { Text = Loc.T(Tx.keys_octaves, d.Num("octaves").ToString(System.Globalization.CultureInfo.InvariantCulture)) }),
                    new UiNode(UiKind.Stack) { Key = "mode" }.With(
                        new UiNode(UiKind.StackItem) { Text = Tx.mode.Text },
                        new UiNode(UiKind.StackItem) { Grow = 1 }.With(new UiNode(UiKind.Dropdown)
                        {
                            Key = "sustain_mode",
                            Width = "100%",
                            TextValue = d.Str("sustain_mode"),
                            Options = d.Arr("sustain_modes").Select(m => m.AsStr()).ToArray(),
                            OnSelected = mode => c.Act("set_sustain_mode", ("new_mode", mode)),
                        })),
                    new UiNode(UiKind.Stack) { Key = "sustain" }.With(
                        new UiNode(UiKind.StackItem) { Text = d.Str("sustain_mode_button") + ":" },
                        new UiNode(UiKind.StackItem).With(Number("sustain_value", d.Num("sustain_mode_duration"), d.Num("sustain_mode_min"), d.Num("sustain_mode_max"), v => c.Act("edit_sustain_mode", ("amount", v))))))),
                new UiNode(UiKind.Divider) { Key = "divider", Vertical = true },
                new UiNode(UiKind.StackItem) { Key = "status" }.With(new UiNode(UiKind.Stack) { Vertical = true }.With(
                    new UiNode(UiKind.Stack) { Key = "ready" }.With(
                        new UiNode(UiKind.StackItem) { Text = Tx.status.Text },
                        new UiNode(UiKind.StackItem) { Color = ready ? "#5EFB6E" : "#FF0000", Text = ready ? Tx.ready.Text : Tx.instrument_definition_error.Text }),
                    new UiNode(UiKind.Stack) { Key = "volume" }.With(
                        new UiNode(UiKind.StackItem) { Text = Tx.volume.Text },
                        new UiNode(UiKind.StackItem).With(Number("volume_input", d.Num("volume"), d.Num("min_volume"), d.Num("max_volume"), v => c.Act("set_volume", ("amount", v))))),
                    new UiNode(UiKind.Stack) { Key = "dropoff" }.With(
                        new UiNode(UiKind.StackItem) { Text = Tx.volume_dropoff_threshold.Text },
                        new UiNode(UiKind.StackItem).With(Number("dropoff_input", d.Num("volume_dropoff_threshold"), 1, 100, v => c.Act("set_dropoff_volume", ("amount", v))))),
                    new UiNode(UiKind.Button)
                    {
                        Key = "sustain_hold",
                        Text = sustain ? Tx.sustaining_last_held_note_indefinitely.Text : Tx.not_sustaining_last_held_note_indefinite.Text,
                        OnClick = () => c.Act("toggle_sustain_hold_indefinitely"),
                    }))));
        return section;
    }

    // tg: InstrumentEditor.tsx:277
    private static UiNode Editing(TguiContext c)
    {
        IReadOnlyList<UiValue> lines = c.Data.Arr("lines");
        var list = new UiNode(UiKind.Box) { Key = "lines" };
        for (int index = 0; index < lines.Count; index++)
        {
            UiValue line = lines[index];
            double count = line.Num("line_count");
            list.With(new UiNode(UiKind.Stack) { Key = "line" + index, FontSize = "11px" }.With(
                new UiNode(UiKind.StackItem) { Text = Loc.T(Tx.line, index) },
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Button) { Key = "edit", Text = Tx.edit.Text, OnClick = () => c.Act("modify_line", ("line_editing", count)) }),
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Button) { Key = "delete", Text = "X", OnClick = () => c.Act("delete_line", ("line_deleted", count)) }),
                new UiNode(UiKind.StackItem) { Text = line.Str("line_text") }));
        }
        return new UiNode(UiKind.Section) { Key = "editing" }.With(
            new UiNode(UiKind.Stack) { Key = "song" }.With(
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Button) { Key = "new", Text = Tx.start_a_new_song.Text, OnClick = () => c.Act("start_new_song") }),
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Button) { Key = "import", Text = Tx.import_a_song.Text, OnClick = () => c.Act("import_song") })),
            new UiNode(UiKind.Stack) { Key = "tempo" }.With(
                new UiNode(UiKind.StackItem) { Text = Tx.tempo.Text },
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Button) { Key = "faster", Text = "-", OnClick = () => c.Act("tempo", ("tempo_change", "increase_speed")) }),
                new UiNode(UiKind.StackItem) { Text = Loc.T(Tx.bpm, c.Data.Num("bpm").ToString(System.Globalization.CultureInfo.InvariantCulture)) },
                new UiNode(UiKind.StackItem).With(new UiNode(UiKind.Button) { Key = "slower", Text = "+", OnClick = () => c.Act("tempo", ("tempo_change", "decrease_speed")) })),
            list,
            new UiNode(UiKind.Box) { Key = "add" }.With(new UiNode(UiKind.Button) { Key = "add_line", Text = Tx.add_line.Text, OnClick = () => c.Act("add_new_line") }));
    }

    // tg: InstrumentEditor.tsx:322
    private static UiNode Help(TguiContext c) => new UiNode(UiKind.Section) { Key = "help_text" }.With(new UiNode(UiKind.Box)
    {
        Wrap = true,
        Text = Loc.T(Tx.lines_are_a_series_of_chords_separated, c.Data.Num("max_line_chars"), c.Data.Num("max_lines")),
    });
}
