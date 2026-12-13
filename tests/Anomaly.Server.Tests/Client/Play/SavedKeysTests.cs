using System;
using System.Collections.Generic;
using System.Linq;
using Anomaly.Client.Shared;
using static Anomaly.Server.Tests.Client.Play.OldKeyFiles;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>Saved layouts keep the player's changes to each preset. Files with every row still load.</summary>
public class SavedKeysTests
{
    public static IEnumerable<object[]> Presets() => Enum.GetValues<ControlPreset>().Select(p => new object[] { p });

    private static string[] BindLines(string text) => text.Split('\n').Where(IsBindingLine).ToArray();

    private static PlayAction TgAction(string name) => TgKeybindings.All.Single(kb => kb.Name == name).Action;

    [Theory]
    [MemberData(nameof(Presets))]
    public void AnUntouchedPresetWritesNoKeyLines(ControlPreset preset)
    {
        var options = new PlayOptions();
        options.LoadControlPreset(preset);
        Assert.Empty(BindLines(options.ToText()));
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void OnlyTheChangedRowIsWrittenAndItSurvivesTheFile(ControlPreset preset)
    {
        var options = new PlayOptions();
        options.LoadControlPreset(preset);
        Assert.Empty(options.Bindings.Bind(PlayAction.Rest, "Apostrophe"));
        string text = options.ToText();
        Assert.Equal(new[] { PrefixOf(preset) + "rest=Apostrophe" }, BindLines(text));
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse(text, errors);
        Assert.Empty(errors);
        Assert.Equal(preset, read.ControlPreset);
        Assert.Equal(KeysById(options.Bindings), KeysById(read.Bindings));
        Assert.Equal(text, read.ToText());
    }

    [Fact]
    public void Ss14BeltDefaultsRespectIndividualChangesAndResetOnlyThatPreset()
    {
        string text = $"options_version={PlayOptions.FileVersion}\ncontrol_preset=ss14\n"
            + "bind.hotbar3=Apostrophe\nclassic_tg_bind.hotbar3=Semicolon\n"
            + "ss14_bind.previous_ability_page=Shift_Key1\nss14_bind.hotbar2=\nss14_bind.hotbar3=Comma\n";
        var errors = new List<string>();
        PlayOptions options = PlayOptions.Parse(text, errors);
        Assert.Empty(errors);
        PlayOptions read = PlayOptions.Parse(options.ToText(), errors);
        Assert.Empty(errors);
        Assert.Equal(LayoutsOf(options), LayoutsOf(read));
        read.Bindings.SlotKeysLive = false;
        Assert.Equal(PlayAction.PreviousAbilityPage, read.Bindings.ActionOfPress("Key1", shift: true));
        Assert.Empty(read.Bindings.KeysOf(PlayAction.Hotbar1));
        Assert.Empty(read.Bindings.KeysOf(PlayAction.Hotbar2));
        Assert.Equal(PlayAction.Whisper, read.Bindings.ActionOfPress("Comma", shift: false));
        Assert.Null(read.Bindings.ActionOfPress("Key4", shift: true));

        read.Bindings = KeyBindings.Preset(read.ControlPreset); // the Controls page's Default keys
        Assert.Equal(new[] { "bind.hotbar3=Apostrophe", "classic_tg_bind.hotbar3=Semicolon" }, BindLines(read.ToText()));
        PlayOptions reset = PlayOptions.Parse(read.ToText());
        Assert.Equal(KeysById(KeyBindings.Ss14()), KeysById(reset.Bindings));
    }

    [Fact]
    public void AnOldFullSs14LayoutKeepsItsPageKeysAndEmptyBeltBindings()
    {
        var options = new PlayOptions();
        options.LoadControlPreset(ControlPreset.Ss14);
        for (int n = 1; n <= 9; n++)
            options.Bindings.Unbind(PlayAction.Hotbar1 + (byte)(n - 1));
        options.Bindings.Claim(PlayAction.PreviousAbilityPage, "Shift_Key1");
        options.Bindings.Claim(PlayAction.NextAbilityPage, "Shift_Key2");
        var errors = new List<string>();
        PlayOptions old = PlayOptions.Parse(OldKeyFiles.Of(options, ControlPreset.Ss14), errors);
        Assert.Equal(KeysById(options.Bindings), KeysById(old.Bindings));
        PlayOptions read = PlayOptions.Parse(old.ToText(), errors);
        Assert.Empty(errors);
        Assert.Equal(KeysById(options.Bindings), KeysById(read.Bindings));
        read.Bindings.SlotKeysLive = false;
        Assert.Equal(PlayAction.PreviousAbilityPage, read.Bindings.ActionOfPress("Key1", shift: true));
        Assert.Equal(PlayAction.NextAbilityPage, read.Bindings.ActionOfPress("Key2", shift: true));
        Assert.Null(read.Bindings.LiveActionOf("Shift_Key9"));
    }

    [Fact]
    public void ARowThatLostItsKeyToAChangedRowNeedsNoLine()
    {
        var options = new PlayOptions();
        options.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.Equal(new[] { PlayAction.Resist }, options.Bindings.Bind(PlayAction.Rest, "B"));
        string text = options.ToText();
        Assert.Equal(new[] { "classic_tg_bind.rest=B" }, BindLines(text));
        PlayOptions read = PlayOptions.Parse(text);
        Assert.Equal(KeysById(options.Bindings), KeysById(read.Bindings));
        Assert.Empty(read.Bindings.KeysOf(PlayAction.Resist));
    }

    [Fact]
    public void AnUnboundRowAndAReorderedRowAreChangesToo()
    {
        var options = new PlayOptions();
        options.LoadControlPreset(ControlPreset.Ss14);
        options.Bindings.Unbind(PlayAction.Pray);
        options.Bindings.Set(PlayAction.Say, "Period", "T"); // the stock order is T, Period
        string text = options.ToText();
        Assert.Equal(new[] { "ss14_bind.say=Period,T", "ss14_bind.pray=" }, BindLines(text));
        PlayOptions read = PlayOptions.Parse(text);
        Assert.Equal(KeysById(options.Bindings), KeysById(read.Bindings));
    }

    [Fact]
    public void EveryPresetKeepsItsOwnChangesAcrossASwitchAndARestart()
    {
        var options = new PlayOptions();
        options.Bindings.Bind(PlayAction.Rest, "Apostrophe");
        options.LoadControlPreset(ControlPreset.ClassicTg);
        options.Bindings.Bind(PlayAction.Say, "Semicolon");
        options.LoadControlPreset(ControlPreset.Ss14);
        options.Bindings.Bind(PlayAction.Pray, "Comma");
        options.LoadControlPreset(ControlPreset.ClassicTg);
        var before = LayoutsOf(options);

        PlayOptions read = PlayOptions.Parse(options.ToText());
        Assert.Equal(ControlPreset.ClassicTg, read.ControlPreset);
        Assert.Equal(before, LayoutsOf(read));
        read.LoadControlPreset(ControlPreset.Default);
        Assert.Equal(new[] { "Apostrophe" }, read.Bindings.KeysOf(PlayAction.Rest));
        read.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.Equal(new[] { "Semicolon" }, read.Bindings.KeysOf(PlayAction.Say));
        read.LoadControlPreset(ControlPreset.Ss14);
        Assert.Equal(new[] { "Comma" }, read.Bindings.KeysOf(PlayAction.Pray));
        Assert.Equal(new[] { "C" }, read.Bindings.KeysOf(PlayAction.Rest)); // the other presets' changes stay with them
    }

    [Fact]
    public void ATgActionKeepsADifferentKeyInEachPreset()
    {
        PlayAction lookUp = TgAction("look up");
        var options = new PlayOptions();
        options.Bindings.Bind(lookUp, "V");
        options.LoadControlPreset(ControlPreset.ClassicTg);
        options.Bindings.Bind(lookUp, "Ctrl_V");
        options.LoadControlPreset(ControlPreset.Ss14);
        Assert.Equal(new[] { PlayAction.Say }, options.Bindings.Bind(lookUp, "T"));

        // Say comes before the tg rows. Loading the new binding takes T from Say and leaves its other key.
        string text = options.ToText();
        Assert.Equal(new[] { "bind.tg_look_up=V", "classic_tg_bind.tg_look_up=Ctrl_V", "ss14_bind.tg_look_up=T" }, BindLines(text));
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse(text, errors);
        Assert.Empty(errors);
        Assert.Equal(ControlPreset.Ss14, read.ControlPreset);
        Assert.Equal(new[] { "Period" }, read.Bindings.KeysOf(PlayAction.Say));
        Assert.Equal(new[] { "V" }, read.Bindings.KeysOf(PlayAction.OpenBackpack));
        Assert.Equal(LayoutsOf(options), LayoutsOf(read));
        Assert.Equal(text, read.ToText());
    }

    [Fact]
    public void ATgKeyCanDisplaceSharedKeysWithoutPinningTheOtherRows()
    {
        var options = new PlayOptions();
        PlayAction wave = TgAction("wave");
        Assert.Equal(new[] { PlayAction.Hotbar3, PlayAction.SlotBelt, PlayAction.BlobFactory }, options.Bindings.Bind(wave, "Key3"));
        string text = options.ToText();
        Assert.Equal(new[] { "bind.tg_wave=Key3" }, BindLines(text));

        PlayOptions read = PlayOptions.Parse(text);
        Assert.Equal(wave, read.Bindings.ActionOf("Key3"));
        Assert.Equal(new[] { "Kp3" }, read.Bindings.KeysOf(PlayAction.Hotbar3));
        Assert.Equal(new[] { "Kp3" }, read.Bindings.KeysOf(PlayAction.SlotBelt));
        Assert.Empty(read.Bindings.KeysOf(PlayAction.BlobFactory));
        Assert.Equal(KeysById(options.Bindings), KeysById(read.Bindings));
    }

    [Fact]
    public void AnOlderLayoutGetsNewTgKeysWithoutTakingThePlayersKeys()
    {
        // Version 9 predates tg's keybinding datums. The retired Kp8 row cannot block a live target key.
        const string old = "options_version=9\ncontrol_preset=classic_tg\nclassic_tg_bind.hotbar8=Key8,Kp8\n";
        var errors = new List<string>();
        PlayOptions upgraded = PlayOptions.Parse(old, errors);
        Assert.Empty(errors);
        Assert.Equal(PlayOptions.FileVersion, upgraded.ReadVersion);
        string text = upgraded.ToText();
        Assert.Equal(new[] { "classic_tg_bind.hotbar8=Key8,Kp8" }, BindLines(text));

        PlayOptions read = PlayOptions.Parse(text, errors);
        Assert.Empty(errors);
        Assert.Equal(TgAction("target_head_cycle"), read.Bindings.LiveActionOf("Kp8"));
        Assert.Equal(TgAction("target_right_leg"), read.Bindings.ActionOf("Kp1"));
        Assert.Equal(new[] { "Shift_F3" }, read.Bindings.KeysOf(TgAction("Admin")));
        Assert.Equal(new[] { "F7" }, read.Bindings.KeysOf(PlayAction.StatPanel));
        Assert.Equal(KeysById(upgraded.Bindings), KeysById(read.Bindings));
    }

    [Fact]
    public void AFileWithEveryRowReadsAsItDidAndIsWrittenBackAsChangesOnly()
    {
        var options = new PlayOptions();
        options.Bindings.Bind(PlayAction.Rest, "Apostrophe");
        options.LoadControlPreset(ControlPreset.ClassicTg);
        options.Bindings.Bind(PlayAction.Say, "Semicolon");
        options.Bindings.Unbind(TgAction("look up"));
        options.LoadControlPreset(ControlPreset.Ss14);
        options.Bindings.Bind(TgAction("wave"), "Shift_C");
        options.MouseSensitivity = 0.004f;
        string old = OldKeyFiles.Of(options);
        Assert.Equal(3 * KeyBindings.AllActions.Length, BindLines(old).Length);

        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse(old, errors);
        Assert.Empty(errors);
        Assert.Equal(ControlPreset.Ss14, read.ControlPreset);
        Assert.Equal(LayoutsOf(options), LayoutsOf(read));
        Assert.Equal(0.004f, read.MouseSensitivity);
        string saved = read.ToText();
        Assert.Equal(options.ToText(), saved);
        Assert.Equal(new[]
        {
            "bind.rest=Apostrophe", "classic_tg_bind.say=Semicolon", "classic_tg_bind.tg_look_up=", "ss14_bind.tg_wave=Shift_C",
        }, BindLines(saved));
        Assert.Equal(LayoutsOf(options), LayoutsOf(PlayOptions.Parse(saved)));
    }

    [Fact]
    public void AFullFileOfStockRowsIsNoChange()
    {
        var options = new PlayOptions();
        options.LoadControlPreset(ControlPreset.ClassicTg);
        PlayOptions read = PlayOptions.Parse(OldKeyFiles.Of(options));
        Assert.Empty(BindLines(read.ToText()));
        Assert.Equal(LayoutsOf(options), LayoutsOf(read));
    }

    [Theory]
    [MemberData(nameof(Presets))]
    public void RowsTheFileDoesNotNameTakeTheStockKeysOfToday(ControlPreset preset)
    {
        string change = PrefixOf(preset) + "rest=Apostrophe";
        string text = "options_version=" + PlayOptions.FileVersion + "\n"
            + (preset == ControlPreset.Default ? string.Empty : "control_preset=" + PlayOptions.ControlPresetId(preset) + "\n")
            + change + "\n";
        PlayOptions read = PlayOptions.Parse(text);
        KeyBindings expected = KeyBindings.Preset(preset);
        expected.Claim(PlayAction.Rest, "Apostrophe");
        Assert.Equal(KeysById(expected), KeysById(read.Bindings));
        Assert.Equal(change, Assert.Single(BindLines(read.ToText())));
    }

    [Fact]
    public void ARetiredIdIsReadAndIgnoredAndNoActionTakesOne()
    {
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse("control_preset=classic_tg\nbind.give_item=G\nclassic_tg_bind.give_item=G\nclassic_tg_bind.analyzer=Q\nss14_bind.give_item=G\n", errors);
        Assert.Empty(errors);
        Assert.Equal(KeysById(KeyBindings.ClassicTg()), KeysById(read.Bindings));
        Assert.Empty(BindLines(read.ToText()));
        foreach (string id in KeyBindings.RetiredIds)
            Assert.Null(KeyBindings.ActionOfId(id)); // a retired id is never reused for an action
        Assert.Equal(KeyBindings.AllActions.Length, KeyBindings.AllActions.Select(KeyBindings.IdOf).Distinct().Count());
    }

    [Fact]
    public void AnOldNameOfAnActionStillReadsAndIsWrittenUnderTheNewOne()
    {
        PlayOptions read = PlayOptions.Parse("bind.help=MouseMiddle\nbind.shove=MouseLeft\n");
        string text = read.ToText();
        Assert.Contains("bind.primary_click=MouseMiddle\n", text);
        Assert.Contains("bind.secondary_click=MouseLeft\n", text);
        Assert.DoesNotContain("bind.help", text);
    }
}
