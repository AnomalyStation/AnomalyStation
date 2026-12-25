using System;
using System.Collections.Generic;
using System.Linq;
using Anomaly.Client.Shared;
using Anomaly.Protocol;
using static Anomaly.Server.Tests.Client.Play.OldKeyFiles;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>DV720, DV721: the control presets. Default is the port's own keys, untouched; Classic TG (tg's own default keys) is loaded by choice.</summary>
public class ControlPresetTests
{
    [Fact]
    public void ANewPlayerHasTheDefaultKeysAndNoPresetLines()
    {
        var options = new PlayOptions();
        Assert.Equal(ControlPreset.Default, options.ControlPreset);
        Assert.False(options.FreeCursorHold);
        Assert.Equal(KeysById(KeyBindings.Defaults()), KeysById(options.Bindings));
        Assert.Equal(KeysById(KeyBindings.Defaults()), KeysById(KeyBindings.Preset(ControlPreset.Default)));
        Assert.Empty(options.Bindings.KeysOf(PlayAction.Point));
        string text = options.ToText();
        Assert.DoesNotContain("control_preset", text);
        Assert.DoesNotContain("free_cursor", text);
    }

    [Fact]
    public void AProfileSavedBeforeThePresetsKeepsItsKeysAndStaysDefault()
    {
        // such a file has every bind.* line of its time and no preset line; the player's own key is among them
        var before = new PlayOptions();
        before.Bindings.Bind(PlayAction.Rest, "Apostrophe");
        string saved = OldKeyFiles.Of(before, ControlPreset.Default).Replace("bind.point=\n", string.Empty);
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse(saved, errors);
        Assert.Empty(errors);
        Assert.Equal(ControlPreset.Default, read.ControlPreset);
        Assert.Equal(KeysById(before.Bindings), KeysById(read.Bindings));
        Assert.Equal(before.ToText(), read.ToText());
    }

    // tg's own default keys (code/datums/keybinding/*.dm at tgstation 1d99bd7f) for every action the game has a counterpart for, written by action.
    // A key tg binds with a modifier is written as the port names it (Shift_E, Ctrl_Key1).
    private static readonly (PlayAction Action, string[] Keys)[] TgKeys =
    {
        (PlayAction.MoveForward, new[] { "W", "Up" }), (PlayAction.MoveBack, new[] { "S", "Down" }),
        (PlayAction.MoveLeft, new[] { "A", "Left" }), (PlayAction.MoveRight, new[] { "D", "Right" }),
        (PlayAction.MoveUpLevel, new[] { "Pageup" }), (PlayAction.MoveDownLevel, new[] { "Pagedown" }), // zlevel_upwards, zlevel_downwards
        (PlayAction.Rest, new[] { "U" }), (PlayAction.ToggleMoveIntent, new[] { "C" }), (PlayAction.ToggleCombatMode, new[] { "F" }),
        (PlayAction.ThrowMode, new[] { "R" }), (PlayAction.HoldThrow, new[] { "Space" }), (PlayAction.ViewPetCommands, new[] { "Shift" }),
        (PlayAction.Resist, new[] { "B" }), (PlayAction.StopPulling, new[] { "H", "Delete" }),
        (PlayAction.SwapHand, new[] { "X" }), (PlayAction.ActivateInHand, new[] { "Z" }), (PlayAction.DropItem, new[] { "Q" }),
        (PlayAction.QuickEquip, new[] { "E" }), (PlayAction.QuickEquipBelt, new[] { "Shift_E" }), (PlayAction.QuickEquipBag, new[] { "Shift_B" }),
        (PlayAction.QuickEquipSuitStorage, new[] { "Shift_Q" }), (PlayAction.QuickEquipLeftPocket, new[] { "Ctrl_Key1" }),
        (PlayAction.QuickEquipRightPocket, new[] { "Ctrl_Key2" }),
        (PlayAction.Say, new[] { "T" }), (PlayAction.Radio, new[] { "Y" }), (PlayAction.Ooc, new[] { "O" }), (PlayAction.Me, new[] { "M" }),
        (PlayAction.Pray, new[] { "P" }),
        (PlayAction.Fullscreen, new[] { "F12" }), (PlayAction.HideInterface, new[] { "F2" }), (PlayAction.CloseWindows, new[] { "Home" }),
        // tg's clicks with a modifier: examine on Shift, pull on Ctrl (click.dm lines 87 to 112)
        (PlayAction.Examine, new[] { "Shift_MouseLeft" }), (PlayAction.Pull, new[] { "Ctrl_MouseLeft" }),
    };

    [Fact]
    public void ClassicTgHasTgsOwnKeysAndNoKeyServesTwoActions()
    {
        KeyBindings classic = KeyBindings.ClassicTg();
        foreach ((PlayAction action, string[] keys) in TgKeys)
            Assert.True(keys.SequenceEqual(classic.KeysOf(action)), $"{action}: expected '{string.Join(',', keys)}', got '{string.Join(',', classic.KeysOf(action))}'");
        foreach (PlayAction action in Enum.GetValues<PlayAction>())
            foreach (string key in classic.KeysOf(action))
                Assert.True(KeyBindings.IsValidKeyName(key), $"{action}: '{key}' is not a key name");
        // the port's actions on the keys tg uses for something else are left for the player to bind (tg's L and K); the default layout's moves
        // of world interact, crafting and navigate onto modifier keys tg has free come with it
        foreach (PlayAction freed in new[] { PlayAction.LanguageMenu, PlayAction.ActionsMenu })
            Assert.Empty(classic.KeysOf(freed));
        Assert.Equal(new[] { "Ctrl_E" }, classic.KeysOf(PlayAction.WorldInteract));
        Assert.Equal(new[] { "Shift_G" }, classic.KeysOf(PlayAction.CraftingMenu));
        Assert.Equal(new[] { "Shift_M" }, classic.KeysOf(PlayAction.Navigate));
        // the number row stays the hotbar's and the slots' (tg has combat mode there, whose datums stay unbound), the action buttons on Shift; the keypad
        // is tg's target keys (DV1321) but its 0
        Assert.Equal(new[] { "Key1" }, classic.KeysOf(PlayAction.Hotbar1));
        Assert.Equal(new[] { "Key0", "Kp0" }, classic.KeysOf(PlayAction.Hotbar10));
        Assert.Equal(new[] { "Shift_Key1" }, classic.KeysOf(PlayAction.ActionButton1));
        Assert.Equal(new[] { "Alt_E" }, classic.KeysOf(PlayAction.AltInteract));
        Assert.Equal(new[] { "Ctrl_MouseLeft" }, classic.KeysOf(PlayAction.QuickTransfer));
        var seen = new Dictionary<string, PlayAction>();
        foreach (PlayAction action in KeyBindings.AllActions)
            foreach (string key in classic.KeysOf(action))
                Assert.True(seen.TryAdd(key, action) || KeyBindings.SharesKeys(seen[key], action), key + " is bound twice"); // DV918: a blob key may share a body key
        // Ctrl+1 is the left pocket, plain 1 is suit storage even under a stale flag.
        classic.SlotKeysLive = false;
        Assert.Equal(PlayAction.QuickEquipLeftPocket, classic.ActionOfPress("Key1", shift: false, ctrl: true));
        Assert.Equal(PlayAction.SlotSuitStorage, classic.ActionOfPress("Key1", shift: false));
        Assert.Equal(PlayAction.Examine, classic.ActionOfPress("MouseLeft", shift: true));
        Assert.Equal(PlayAction.PrimaryClick, classic.ActionOfPress("MouseLeft", shift: false));
    }

    // DV722
    [Fact]
    public void PointIsItsOwnKeyAndTakesTheMiddleButtonFromTheSwapOfHandsWhenBoundThere()
    {
        KeyBindings keys = KeyBindings.Defaults();
        Assert.Empty(keys.KeysOf(PlayAction.Point));
        Assert.Equal(PlayAction.MiddleClick, keys.ActionOf("MouseMiddle"));
        Assert.Equal(new[] { PlayAction.MiddleClick }, keys.Bind(PlayAction.Point, "MouseMiddle"));
        Assert.Equal(PlayAction.Point, keys.ActionOf("MouseMiddle"));
        Assert.Equal(new[] { "X" }, keys.KeysOf(PlayAction.SwapHand));
        Assert.Equal("point", KeyBindings.IdOf(PlayAction.Point));
        var options = new PlayOptions();
        options.Bindings.Bind(PlayAction.Point, "MouseMiddle");
        PlayOptions read = PlayOptions.Parse(options.ToText());
        Assert.Equal(PlayAction.Point, read.Bindings.ActionOf("MouseMiddle"));
        Assert.Empty(read.Bindings.KeysOf(PlayAction.MiddleClick));
    }

    // DV1754
    [Fact]
    public void SearchThisTileIsUnboundInEveryPresetAndKeepsTheKeyItIsGiven()
    {
        foreach (KeyBindings preset in new[] { KeyBindings.Defaults(), KeyBindings.ClassicTg(), KeyBindings.Ss14() })
            Assert.Empty(preset.KeysOf(PlayAction.SearchTile));
        Assert.StartsWith("Search this tile", KeyBindings.TitleOf(PlayAction.SearchTile));
        var options = new PlayOptions();
        options.LoadControlPreset(ControlPreset.Ss14);
        options.Bindings.Bind(PlayAction.SearchTile, "Alt_Q");
        PlayOptions read = PlayOptions.Parse(options.ToText());
        Assert.Equal(PlayAction.SearchTile, read.Bindings.ActionOfPress("Q", shift: false, ctrl: false, alt: true));
    }

    // DV722: the Settings capture's rule (what OptionsPanel asks of a mouse press, not Bind): Point takes the middle button, plain or with Shift
    // (SS14's key), never the left or right one, which are the primary and secondary clicks, nor Ctrl with the middle button
    [Fact]
    public void TheCaptureTakesTheMiddleButtonWithOrWithoutShiftForPointAndNoOtherButton()
    {
        Assert.Equal("MouseMiddle", KeyBindings.MouseBindingName(PlayAction.Point, "MouseMiddle", shift: false, ctrl: false));
        Assert.Null(KeyBindings.MouseBindingName(PlayAction.Point, "MouseLeft", shift: false, ctrl: false));
        Assert.Null(KeyBindings.MouseBindingName(PlayAction.Point, "MouseRight", shift: false, ctrl: false));
        Assert.Equal("Shift_MouseMiddle", KeyBindings.MouseBindingName(PlayAction.Point, "MouseMiddle", shift: true, ctrl: false));
        Assert.Null(KeyBindings.MouseBindingName(PlayAction.Point, "MouseMiddle", shift: false, ctrl: true));
        Assert.Null(KeyBindings.MouseBindingName(PlayAction.Point, "MouseMiddle", shift: true, ctrl: true));
        Assert.Equal("MouseMiddle", KeyBindings.MouseBindingName(PlayAction.MiddleClick, "MouseMiddle", shift: false, ctrl: false)); // as before
        Assert.Empty(KeyBindings.Defaults().KeysOf(PlayAction.Point)); // still unbound by default
    }

    [Fact]
    public void OnlyCurrentActionsAreListedEvenWithLegacyFlags()
    {
        KeyBindings keys = KeyBindings.Defaults();
        keys.SlotKeysLive = false;
        foreach (PlayAction action in KeyBindings.AllActions)
        {
            bool visible = HotbarModel.CellOf(action) == 0;
            Assert.Equal(visible, keys.Listed(action, bothModes: false));
            Assert.Equal(visible, keys.Listed(action, bothModes: true));
        }
    }

    // DV722: Point on Shift with the middle button, in any preset the player binds it and in SS14 faithful by default; the plain middle click stays the swap of hands
    [Fact]
    public void PointOnShiftMiddleLeavesThePlainMiddleClickToTheSwapOfHandsAndSurvivesTheFile()
    {
        KeyBindings keys = KeyBindings.Defaults();
        Assert.Empty(keys.Bind(PlayAction.Point, "Shift_MouseMiddle"));
        Assert.Equal(PlayAction.MiddleClick, keys.ActionOf("MouseMiddle"));
        (PlayAction? shifted, bool ownShift, bool ownCtrl) = keys.MatchPress("MouseMiddle", shift: true);
        Assert.Equal(PlayAction.Point, shifted);
        Assert.True(ownShift);
        Assert.False(ownCtrl);
        Assert.Equal(PlayAction.MiddleClick, keys.MatchPress("MouseMiddle", shift: false).Action);

        var options = new PlayOptions();
        options.Bindings.Bind(PlayAction.Point, "Shift_MouseMiddle");
        PlayOptions read = PlayOptions.Parse(options.ToText());
        Assert.Equal(new[] { "Shift_MouseMiddle" }, read.Bindings.KeysOf(PlayAction.Point));

        KeyBindings ss14 = KeyBindings.Ss14();
        Assert.Equal(new[] { "Shift_MouseMiddle" }, ss14.KeysOf(PlayAction.Point));
        Assert.Equal(new[] { "MouseMiddle" }, ss14.KeysOf(PlayAction.MiddleClick));
        Assert.Equal(new[] { "Shift_MouseLeft" }, ss14.KeysOf(PlayAction.Examine)); // SS14's ExamineEntity
        Assert.Empty(ss14.KeysOf(PlayAction.QuickTransfer)); // SS14 has no quick transfer: Ctrl+click is only its pull
        Assert.Equal(new[] { "Ctrl_MouseLeft" }, ss14.KeysOf(PlayAction.Pull));
        Assert.Equal(new[] { "Ctrl_MouseLeft" }, KeyBindings.ClassicTg().KeysOf(PlayAction.QuickTransfer)); // the other presets keep it
        Assert.Equal(new[] { "Ctrl_MouseLeft" }, KeyBindings.Defaults().KeysOf(PlayAction.QuickTransfer));
        Assert.Empty(KeyBindings.ClassicTg().KeysOf(PlayAction.Point)); // the other presets keep Shift with the middle click as tg's own point
    }

    [Theory]
    [InlineData(ControlPreset.ClassicTg, "classic_tg")]
    [InlineData(ControlPreset.Ss14, "ss14")] // DV871
    public void AChosenPresetLoadsItsKeysAndSurvivesTheFile(ControlPreset preset, string id)
    {
        var options = new PlayOptions();
        options.Bindings.Bind(PlayAction.Say, "Apostrophe"); // loading a preset replaces the player's keys, as "Default keys" does
        options.LoadControlPreset(preset);
        Assert.Equal(KeysById(KeyBindings.Preset(preset)), KeysById(options.Bindings));
        string text = options.ToText();
        Assert.Contains("control_preset=" + id + "\n", text);
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse(text, errors);
        Assert.Empty(errors);
        Assert.Equal(preset, read.ControlPreset);
        Assert.Equal(KeysById(options.Bindings), KeysById(read.Bindings));
        Assert.Equal(text, read.ToText());
    }

    [Fact]
    public void ThePlayersOwnChangesOnTopOfAPresetSurviveTheFile()
    {
        var options = new PlayOptions();
        options.LoadControlPreset(ControlPreset.ClassicTg);
        options.Bindings.Bind(PlayAction.Rest, "Apostrophe");
        options.FreeCursorHold = true;
        PlayOptions read = PlayOptions.Parse(options.ToText());
        Assert.Equal(ControlPreset.ClassicTg, read.ControlPreset);
        Assert.Equal(new[] { "Apostrophe" }, read.Bindings.KeysOf(PlayAction.Rest));
        Assert.Equal(new[] { "Shift_MouseLeft" }, read.Bindings.KeysOf(PlayAction.Examine));
        Assert.True(read.FreeCursorHold);
    }

    // DV721
    [Fact]
    public void TheFreeCursorTogglesUnlessThePlayerPicksHold()
    {
        var options = new PlayOptions { FreeCursorHold = true };
        Assert.Contains("free_cursor=hold\n", options.ToText());
        var errors = new List<string>();
        Assert.True(PlayOptions.Parse(options.ToText(), errors).FreeCursorHold);
        Assert.False(PlayOptions.Parse("free_cursor=toggle\n", errors).FreeCursorHold);
        Assert.Empty(errors);
        PlayOptions.Parse("free_cursor=sticky\n", errors);
        Assert.Single(errors);
    }

    // DV723, DV724: the SS14-style preset's fill-ins come with it, and go with Classic TG; a player's own change on top is kept
    [Fact]
    public void TheFillInsFollowThePresetAndThePlayersOwnChangeIsKept()
    {
        var options = new PlayOptions();
        Assert.Equal(PlayOptions.Ss14FillInsByDefault, options.UseInHandOnSelf);
        Assert.Equal(PlayOptions.Ss14FillInsByDefault, options.InteractToSit);
        Assert.DoesNotContain("\nuse_in_hand=", options.ToText());
        Assert.DoesNotContain("interact_to_sit", options.ToText());
        options.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.False(options.UseInHandOnSelf);
        Assert.False(options.InteractToSit);
        options.InteractToSit = true; // the player's own choice on top of Classic TG
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse(options.ToText(), errors);
        Assert.Empty(errors);
        Assert.Equal(ControlPreset.ClassicTg, read.ControlPreset);
        Assert.False(read.UseInHandOnSelf);
        Assert.True(read.InteractToSit);
        read.LoadControlPreset(ControlPreset.Default);
        Assert.Equal(PlayOptions.Ss14FillInsByDefault, read.UseInHandOnSelf); // not set by hand: it follows the preset
        Assert.True(read.InteractToSit); // set by hand (true): it stays as the player set it
        Assert.False(PlayOptions.Parse("use_in_hand=item\n", errors).UseInHandOnSelf);
        Assert.Empty(errors);
        PlayOptions.Parse("use_in_hand=bite\n", errors);
        Assert.Single(errors);
    }

    // a profile saved before this update reads with every setting it had; only the documented new defaults (the fill-ins) are new
    [Fact]
    public void AnExistingProfileChangesOnlyByTheDocumentedFillInDefault()
    {
        var before = new PlayOptions();
        before.Bindings.Bind(PlayAction.Rest, "Apostrophe");
        before.MouseSensitivity = 0.004f;
        string saved = OldKeyFiles.Of(before, ControlPreset.Default).Replace("bind.point=\n", string.Empty);
        PlayOptions read = PlayOptions.Parse(saved);
        Assert.Equal(before.ToText(), read.ToText());
        Assert.Equal(ControlPreset.Default, read.ControlPreset);
        Assert.Equal(PlayOptions.Ss14FillInsByDefault, read.UseInHandOnSelf);
        Assert.Equal(PlayOptions.Ss14FillInsByDefault, read.InteractToSit);
        Assert.False(read.FreeCursorHold); // independent of the preset
    }

    // DV723, DV724: the fill-ins are on with the SS14-style preset, which a new player has, and with SS14 faithful, and off with Classic TG
    [Fact]
    public void TheFillInsAreOnForSs14StyleAndANewPlayerAndOffForClassicTg()
    {
        Assert.True(PlayOptions.FillInsOf(ControlPreset.Default));
        Assert.False(PlayOptions.FillInsOf(ControlPreset.ClassicTg));
        var player = new PlayOptions();
        Assert.True(player.UseInHandOnSelf && player.InteractToSit);
        player.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.False(player.UseInHandOnSelf || player.InteractToSit);
        player.LoadControlPreset(ControlPreset.Ss14);
        Assert.True(player.UseInHandOnSelf && player.InteractToSit);
    }

    // DV720: each preset keeps the player's own keys; switching never throws them away
    [Fact]
    public void ARebindOnOnePresetSurvivesASwitchToTheOtherAndBack()
    {
        var options = new PlayOptions();
        options.Bindings.Bind(PlayAction.Point, "MouseMiddle"); // on the default preset
        options.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.Equal(KeysById(KeyBindings.ClassicTg()), KeysById(options.Bindings)); // Classic TG's own stock keys the first time
        options.Bindings.Bind(PlayAction.Rest, "Apostrophe"); // on Classic TG
        options.LoadControlPreset(ControlPreset.Default);
        Assert.Equal(new[] { "MouseMiddle" }, options.Bindings.KeysOf(PlayAction.Point));
        Assert.Equal(new[] { "U" }, options.Bindings.KeysOf(PlayAction.Rest)); // Classic TG's rebind stays on Classic TG
        options.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.Equal(new[] { "Apostrophe" }, options.Bindings.KeysOf(PlayAction.Rest));
        Assert.Empty(options.Bindings.KeysOf(PlayAction.Point));
    }

    [Fact]
    public void BothPresetsRebindsSurviveARestartAndDefaultKeysResetsOnlyOne()
    {
        var options = new PlayOptions();
        options.Bindings.Bind(PlayAction.Point, "MouseMiddle");
        options.LoadControlPreset(ControlPreset.ClassicTg);
        options.Bindings.Bind(PlayAction.Rest, "Apostrophe");
        string text = options.ToText();
        Assert.Contains("bind.point=MouseMiddle\n", text); // the default preset's layout: the bind.* lines, as before the presets
        Assert.Contains("classic_tg_bind.rest=Apostrophe\n", text);
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse(text, errors);
        Assert.Empty(errors);
        Assert.Equal(ControlPreset.ClassicTg, read.ControlPreset);
        Assert.Equal(new[] { "Apostrophe" }, read.Bindings.KeysOf(PlayAction.Rest));
        read.Bindings = KeyBindings.Preset(read.ControlPreset); // "Default keys", on Classic TG
        Assert.Equal(new[] { "U" }, read.Bindings.KeysOf(PlayAction.Rest));
        read.LoadControlPreset(ControlPreset.Default);
        Assert.Equal(new[] { "MouseMiddle" }, read.Bindings.KeysOf(PlayAction.Point)); // the other preset untouched
        Assert.Equal(text.Replace("classic_tg_bind.rest=Apostrophe\n", "").Replace("control_preset=classic_tg\n", ""), read.ToText()); // Rest is back on its stock key
    }

    // DV723, DV724: a switch set by hand stays as the player set it across preset changes; one not touched follows the preset
    [Fact]
    public void ASwitchSetByHandStaysAcrossPresetChanges()
    {
        var options = new PlayOptions();
        options.UseInHandOnSelf = false; // by hand, on SS14-style
        options.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.False(options.UseInHandOnSelf);
        Assert.False(options.InteractToSit); // follows Classic TG
        options.LoadControlPreset(ControlPreset.Default);
        Assert.False(options.UseInHandOnSelf); // still the player's
        Assert.Equal(PlayOptions.Ss14FillInsByDefault, options.InteractToSit); // follows SS14-style again
        PlayOptions read = PlayOptions.Parse(options.ToText());
        Assert.False(read.UseInHandOnSelf);
        read.LoadControlPreset(ControlPreset.ClassicTg);
        read.LoadControlPreset(ControlPreset.Default);
        Assert.False(read.UseInHandOnSelf); // the hand-set value came back from the file as the player's
    }

    [Fact]
    public void AnUnknownPresetIsAnErrorAndLeavesTheKeysAlone()
    {
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse("bind.rest=Apostrophe\ncontrol_preset=goon\n", errors);
        Assert.Single(errors);
        Assert.Equal(ControlPreset.Default, read.ControlPreset);
        Assert.Equal(new[] { "Apostrophe" }, read.Bindings.KeysOf(PlayAction.Rest));
    }

    // DV871: the SS14 faithful preset
    [Fact]
    public void Ss14FaithfulHasSs14sKeysAndNumbersUseTheAbilityRow()
    {
        KeyBindings b = KeyBindings.Ss14();
        Assert.Equal(new[] { "W" }, b.KeysOf(PlayAction.MoveForward));
        Assert.Equal(new[] { "Shift_F" }, b.KeysOf(PlayAction.QuickEquipLeftPocket));
        Assert.Equal(new[] { "Shift_G" }, b.KeysOf(PlayAction.QuickEquipRightPocket));
        Assert.Equal(new[] { "Shift_H" }, b.KeysOf(PlayAction.QuickEquipSuitStorage));
        Assert.Equal(new[] { "H" }, b.KeysOf(PlayAction.StopPulling));
        Assert.Equal(new[] { "V" }, b.KeysOf(PlayAction.OpenBackpack));
        Assert.Equal(new[] { "Shift_V" }, b.KeysOf(PlayAction.OpenBelt));
        Assert.Empty(b.KeysOf(PlayAction.PreviousAbilityPage));
        Assert.Empty(b.KeysOf(PlayAction.NextAbilityPage));
        for (int n = 1; n <= 9; n++)
        {
            Assert.Equal(PlayAction.ActionButton1 + (byte)(n - 1), b.ActionOf("Key" + n));
            Assert.Equal(new[] { "Key" + n }, b.KeysOf(PlayAction.ActionButton1 + (byte)(n - 1)));
            Assert.Equal(new[] { "Shift_Key" + n }, b.KeysOf(PlayAction.Hotbar1 + (byte)(n - 1)));
        }
        Assert.Empty(b.KeysOf(PlayAction.Hotbar10));
        foreach (string key in new[] { "Shift_F", "Shift_G", "Shift_H", "Shift_V", "V", "H", "Shift_Key1", "Shift_Key2" })
            Assert.Equal(1, Enum.GetValues<PlayAction>().Count(a => !KeyBindings.IsBlob(a) && b.KeysOf(a).Contains(key))); // DV918: a blob key shares a body key
        Assert.True(PlayOptions.FillInsOf(ControlPreset.Ss14));
    }

    // DV871: the SS14 faithful keys after the controls pass: no Delete for the pull release, the dev menu on a key with a modifier, / the chat command
    [Fact]
    public void Ss14FaithfulHasNoDeleteForThePullReleaseTheDevMenuOnCtrlBackslashAndSlashStartsAChatCommand()
    {
        KeyBindings b = KeyBindings.Ss14();
        Assert.Equal(new[] { "H" }, b.KeysOf(PlayAction.StopPulling));
        Assert.Null(b.ActionOf("Delete"));
        Assert.Equal(new[] { "Ctrl_Backslash" }, b.KeysOf(PlayAction.DevMenu));
        Assert.Null(b.ActionOf("Backslash")); // SS14's own key for it is the dead chat, which the game has none of
        Assert.Equal(new[] { "Slash" }, b.KeysOf(PlayAction.ChatCommand));
        Assert.Equal(new[] { "Quoteleft" }, b.KeysOf(PlayAction.Console)); // the console keeps the backquote
        Assert.Equal(PlayAction.ChatCommand, b.MatchPress("Slash", shift: false, ctrl: false, alt: false).Action);
        Assert.Equal(PlayAction.DevMenu, b.MatchPress("Backslash", shift: false, ctrl: true, alt: false).Action);

        // the other presets keep their keys: Delete still releases a pull, the dev menu stays on \, no key starts a chat command
        foreach (KeyBindings other in new[] { KeyBindings.Defaults(), KeyBindings.ClassicTg() })
        {
            Assert.Contains("Delete", other.KeysOf(PlayAction.StopPulling));
            Assert.Equal(new[] { "Backslash" }, other.KeysOf(PlayAction.DevMenu));
            Assert.Empty(other.KeysOf(PlayAction.ChatCommand));
            Assert.DoesNotContain("Slash", other.KeysOf(PlayAction.Console));
        }
        Assert.Equal(new[] { PlayAction.ChatCommand }, KeyBindings.AllActions.Where(a => b.Has(a, "Slash")));

        // the layout is saved and read back with the new action
        var options = new PlayOptions();
        options.LoadControlPreset(ControlPreset.Ss14);
        PlayOptions read = PlayOptions.Parse(options.ToText());
        Assert.Equal(ControlPreset.Ss14, read.ControlPreset);
        Assert.Equal(new[] { "Slash" }, read.Bindings.KeysOf(PlayAction.ChatCommand));
        Assert.Equal(new[] { "Ctrl_Backslash" }, read.Bindings.KeysOf(PlayAction.DevMenu));
    }

    [Fact]
    public void OnlySubmittedSs14SayCommandsReachTheConsole()
    {
        var commands = new List<string>();
        var line = new SayOut(SayTypes.Entry, SayChannels.Say, "/help");
        Assert.True(ChatInputModel.HandleChatCommand(ControlPreset.Ss14, line, commands.Add));
        Assert.Equal("help", Assert.Single(commands));
        commands.Clear();
        Assert.True(ChatInputModel.HandleChatCommand(ControlPreset.Ss14, line with { Type = SayTypes.Force }, commands.Add));
        Assert.True(ChatInputModel.HandleChatCommand(ControlPreset.Ss14, line with { Type = SayTypes.Save }, commands.Add));
        Assert.True(ChatInputModel.HandleChatCommand(ControlPreset.Ss14, line with { Entry = "/" }, commands.Add));
        Assert.False(ChatInputModel.HandleChatCommand(ControlPreset.Default, line, commands.Add));
        Assert.False(ChatInputModel.HandleChatCommand(ControlPreset.ClassicTg, line, commands.Add));
        Assert.False(ChatInputModel.HandleChatCommand(ControlPreset.Ss14, line with { Channel = SayChannels.Ooc }, commands.Add));
        Assert.False(ChatInputModel.HandleChatCommand(ControlPreset.Ss14, line with { Entry = "hello" }, commands.Add));
        Assert.Empty(commands);
    }

    [Fact]
    public void Ss14KeepsLevelMovementAndExplicitThrowAsSeparateBindings()
    {
        var options = new PlayOptions();
        options.LoadControlPreset(ControlPreset.Ss14);
        Assert.Equal(PlayAction.MoveUpLevel, options.Bindings.ActionOf("Space"));
        Assert.Equal(PlayAction.MoveDownLevel, options.Bindings.ActionOf("Ctrl"));
        Assert.Equal(PlayAction.ThrowMode, options.Bindings.ActionOfPress("Q", shift: false, ctrl: true));
        Assert.Empty(options.Bindings.KeysOf(PlayAction.HoldThrow));

        options.Bindings.Bind(PlayAction.MoveUpLevel, "Apostrophe");
        options.Bindings.Bind(PlayAction.HoldThrow, "Space");
        PlayOptions read = PlayOptions.Parse(options.ToText());
        Assert.Equal(PlayAction.MoveUpLevel, read.Bindings.ActionOf("Apostrophe"));
        Assert.Equal(PlayAction.HoldThrow, read.Bindings.ActionOf("Space"));
        read.LoadControlPreset(ControlPreset.Default);
        Assert.Equal(PlayAction.MoveUpLevel, read.Bindings.ActionOf("Space"));
        Assert.Empty(read.Bindings.KeysOf(PlayAction.HoldThrow));
        read.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.Equal(PlayAction.MoveUpLevel, read.Bindings.ActionOf("Pageup"));
        Assert.Equal(PlayAction.HoldThrow, read.Bindings.ActionOf("Space"));
    }

    // DV1083: only the SS14 faithful preset asks the server for the tool click fallback
    [Fact]
    public void OnlyTheSs14FaithfulPresetAsksForTheToolClickFallback()
    {
        var options = new PlayOptions();
        Assert.False(options.ToolClickFallback);
        Assert.False(options.UseHeldEquips); // DV1086: the same preset puts on clothing with the use-in-hand key
        options.LoadControlPreset(ControlPreset.Ss14);
        Assert.True(options.ToolClickFallback);
        Assert.True(options.UseHeldEquips);
        options.UseInHandOnSelf = false;
        Assert.False(options.UseHeldEquips);
        Assert.True(options.ToolClickFallback);
        options.UseInHandOnSelf = true;
        options.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.False(options.ToolClickFallback);
        Assert.False(options.UseHeldEquips);
    }

    // the Keybinds page's per-row buttons
    [Fact]
    public void RestoreStockPutsAnActionBackAndTakesTheKeysFromWhoHoldsThemNow()
    {
        KeyBindings b = KeyBindings.Defaults();
        KeyBindings stock = KeyBindings.Defaults();
        string[] pull = stock.KeysOf(PlayAction.Say).ToArray();
        b.Set(PlayAction.Say, "Apostrophe");
        b.Claim(PlayAction.Rest, pull); // another action took Say's keys
        List<PlayAction> losers = b.RestoreStock(PlayAction.Say, stock);
        Assert.Equal(pull, b.KeysOf(PlayAction.Say));
        Assert.Equal(new[] { PlayAction.Rest }, losers);
        Assert.Empty(b.KeysOf(PlayAction.Rest));
        Assert.Empty(b.RestoreStock(PlayAction.Say, stock)); // nothing to take the second time
    }

    [Fact]
    public void UnbindEmptiesOnlyThatAction()
    {
        KeyBindings b = KeyBindings.ClassicTg();
        string[] before = b.KeysOf(PlayAction.Rest).ToArray();
        b.Unbind(PlayAction.Say);
        Assert.Empty(b.KeysOf(PlayAction.Say));
        Assert.Equal(before, b.KeysOf(PlayAction.Rest));
        var options = new PlayOptions();
        options.Bindings.Unbind(PlayAction.Say);
        Assert.Empty(PlayOptions.Parse(options.ToText()).Bindings.KeysOf(PlayAction.Say)); // an unbound action stays unbound in the file
    }

    [Fact]
    public void CtrlTCyclesTheChatChannelInEveryPresetAndTSays()
    {
        foreach (KeyBindings layout in new[] { KeyBindings.Defaults(), KeyBindings.ClassicTg(), KeyBindings.Ss14() })
        {
            Assert.Equal(new[] { "Ctrl_T" }, layout.KeysOf(PlayAction.CycleChannel));
            Assert.Equal(PlayAction.CycleChannel, layout.ActionOfPress("T", shift: false, ctrl: true));
            Assert.Equal(PlayAction.Say, layout.ActionOfPress("T", shift: false));
        }
    }

    // The F row is the same in every preset; SS14 faithful adds U for the escape menu's Character entry
    [Fact]
    public void EveryPresetHasTheSameFKeys()
    {
        KeyBindings stock = KeyBindings.Defaults(), classic = KeyBindings.ClassicTg(), ss14 = KeyBindings.Ss14();
        Assert.Equal(new[] { "F1" }, stock.KeysOf(PlayAction.AdminHelp));
        Assert.Equal(new[] { "F2" }, stock.KeysOf(PlayAction.HideInterface));
        Assert.Equal(new[] { "F12" }, stock.KeysOf(PlayAction.Fullscreen));
        foreach (KeyBindings layout in new[] { classic, ss14 })
            foreach (string key in new[] { "F1", "F2", "F3", "F4", "F5", "F7", "F10", "F11", "F12", "Shift_F1" })
                Assert.Equal(stock.ActionOf(key), layout.ActionOf(key));
        Assert.Empty(stock.KeysOf(PlayAction.EscapeMenu)); // Esc opens it
        Assert.Equal(new[] { "U" }, ss14.KeysOf(PlayAction.CharacterMenu));
        Assert.Equal(new[] { "C" }, ss14.KeysOf(PlayAction.Rest)); // SS14's ToggleKnockdown stays
    }

    [Fact]
    public void AnOlderFileWithTheOldFKeysGetsTodaysAndKeepsThePlayersOwn()
    {
        var errors = new List<string>();
        // a full listing such as the shipped starting file before version 14
        PlayOptions old = PlayOptions.Parse("options_version=7\nbind.camera_mode=F1\nbind.ceiling=F2\nbind.names=F4\nbind.hide_interface=Shift_F4\nbind.fullscreen=F12\nbind.flashlight=U\n", errors);
        Assert.Empty(errors);
        Assert.Equal(new[] { "F1" }, old.Bindings.KeysOf(PlayAction.AdminHelp));
        Assert.Equal(new[] { "Shift_F1" }, old.Bindings.KeysOf(PlayAction.CameraMode));
        Assert.Equal(new[] { "F2" }, old.Bindings.KeysOf(PlayAction.HideInterface));
        Assert.Equal(new[] { "F12" }, old.Bindings.KeysOf(PlayAction.Fullscreen));
        // Classic TG's old F row moves over too
        PlayOptions classic = PlayOptions.Parse("options_version=13\ncontrol_preset=classic_tg\nclassic_tg_bind.fullscreen=F11\nclassic_tg_bind.hide_interface=F12\nclassic_tg_bind.debug_hud=F4\n", errors);
        Assert.Empty(errors);
        Assert.Equal(new[] { "F12" }, classic.Bindings.KeysOf(PlayAction.Fullscreen));
        Assert.Equal(new[] { "F2" }, classic.Bindings.KeysOf(PlayAction.HideInterface));
        Assert.Equal(new[] { "F3" }, classic.Bindings.KeysOf(PlayAction.DebugHud));
        // a key the player chose stays theirs
        PlayOptions own = PlayOptions.Parse("options_version=13\nbind.inventory=F2\n", errors);
        Assert.Empty(errors);
        Assert.Equal(new[] { "F2" }, own.Bindings.KeysOf(PlayAction.Inventory));
        Assert.Empty(own.Bindings.KeysOf(PlayAction.HideInterface));
    }

    [Fact]
    public void TheWalkKeyHoldsInClassicTgAndSs14FaithfulUnlessThePlayerSetsItAndSurvivesTheFile()
    {
        var options = new PlayOptions();
        Assert.False(options.WalkHold);
        options.LoadControlPreset(ControlPreset.Ss14);
        Assert.True(options.WalkHold);
        Assert.DoesNotContain("walk_key", options.ToText()); // it follows the preset until set by hand
        options.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.True(options.WalkHold); // /tg/'s C is a hold
        options.LoadControlPreset(ControlPreset.Default);
        Assert.False(options.WalkHold);
        options.WalkHold = false; // by hand
        options.LoadControlPreset(ControlPreset.Ss14);
        Assert.False(options.WalkHold);
        options.WalkHold = true;
        PlayOptions read = PlayOptions.Parse(options.ToText());
        Assert.True(read.WalkHold);
        var errors = new List<string>();
        PlayOptions.Parse("walk_key=sideways\n", errors);
        Assert.Single(errors);
    }
}
