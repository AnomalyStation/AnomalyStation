using System.Collections.Generic;
using System.Linq;
using Anomaly.Client.Shared;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>
/// DV1755: the climb key sends the wheel's Climb only where the server offers it, its keys in each preset, the up-a-level key's switch, and what
/// Space and Shift+Space do where Space already changes level or nothing is climbable.
/// </summary>
public class ClimbKeyTests
{
    private static ContextHintsMessage Hints(params ContextHint[] hints)
    {
        var message = new ContextHintsMessage { TargetKind = TargetKind.Entity, Target = 7, Name = "railing" };
        message.Hints.AddRange(hints);
        return message;
    }

    private static readonly ContextHint Climb = new(ClickButton.Left, ClickModifiers.None, ClimbKey.ClimbLabel, ContextHintAction.DropSelf);
    private static readonly ContextHint Buckle = new(ClickButton.Left, ClickModifiers.None, InteractToSit.BuckleLabel, ContextHintAction.DropSelf);
    private static readonly ContextHint Flip = new(ClickButton.Left, ClickModifiers.None, "Flip", ContextHintAction.Extra);

    // ---- the target ----

    [Fact]
    public void ClimbsOnlyWhatTheServerOffersClimbFor()
    {
        Assert.True(ClimbKey.Offers(Hints(Climb)));
        Assert.True(ClimbKey.Offers(Hints(new ContextHint(ClickButton.Right, ClickModifiers.None, "Rotate"), Flip, Climb)));
        Assert.False(ClimbKey.Offers(null)); // no answer yet, or the hover moved on
        Assert.False(ClimbKey.Offers(Hints())); // out of reach: the server sends no wheel extras
        Assert.False(ClimbKey.Offers(Hints(Flip)));
        // the same drop also climbs into a machine or a closet (DV639) and carries a grabber (DV891): never by this key
        Assert.False(ClimbKey.Offers(Hints(new ContextHint(ClickButton.Left, ClickModifiers.None, "Climb in", ContextHintAction.DropSelf))));
        Assert.False(ClimbKey.Offers(Hints(new ContextHint(ClickButton.Left, ClickModifiers.None, "Climb on", ContextHintAction.DropSelf))));
        Assert.False(ClimbKey.Offers(Hints(new ContextHint(ClickButton.Left, ClickModifiers.None, "Piggyback", ContextHintAction.DropSelf))));
        // a label "Climb" that is a click of tg's screentip, not the wheel's drop
        Assert.False(ClimbKey.Offers(Hints(new ContextHint(ClickButton.Left, ClickModifiers.None, ClimbKey.ClimbLabel))));
    }

    [Fact]
    public void NeverClimbsWhereTheSameDropWouldBuckle()
    {
        Assert.False(ClimbKey.Offers(Hints(Buckle, Climb)));
        Assert.False(ClimbKey.Offers(Hints(Climb, Buckle)));
        Assert.Equal(ClimbKey.Press.Nothing, ClimbKey.OnPress(false, Hints(Climb, Buckle), null));
        Assert.False(ClimbKey.UpKeyClimbs(true, false, Hints(Climb, Buckle)));
    }

    [Fact]
    public void ATurfOrAHudEntryIsNeverClimbed()
    {
        ContextHintsMessage turf = Hints(Climb);
        turf.TargetKind = TargetKind.Turf;
        Assert.False(ClimbKey.Offers(turf));
        ContextHintsMessage screen = Hints(Climb);
        screen.TargetKind = TargetKind.Screen;
        Assert.False(ClimbKey.Offers(screen));
    }

    // ---- what changes level, as far as the client knows ----

    [Theory]
    [InlineData(false, false, false, false, false)]
    [InlineData(true, false, false, false, true)] // a ghost or an admin's noclip
    [InlineData(false, true, false, false, true)] // weightless
    [InlineData(false, false, true, false, true)] // on a ladder's tile
    [InlineData(false, false, false, true, true)] // looking through a camera eye (the AI's, an advanced camera console's)
    public void TheClientsPartOfTheLevelKeyRule(bool noClip, bool weightless, bool onLadder, bool cameraEye, bool changes)
        => Assert.Equal(changes, ClimbKey.ChangesLevel(noClip, weightless, onLadder, cameraEye));

    // ---- the climb key's press ----

    [Fact]
    public void TheClimbKeyClimbsWhereOfferedAndOtherwiseIsTheUpKeysPress()
    {
        Assert.Equal(ClimbKey.Press.Climb, ClimbKey.OnPress(false, Hints(Climb), PlayAction.MoveUpLevel));
        // the server decides whether the mob goes up (a flyer, the AI, a blob) or nothing happens (DV1091)
        Assert.Equal(ClimbKey.Press.UpLevel, ClimbKey.OnPress(false, null, PlayAction.MoveUpLevel));
        Assert.Equal(ClimbKey.Press.UpLevel, ClimbKey.OnPress(false, Hints(Flip), PlayAction.MoveUpLevel));
        Assert.Equal(ClimbKey.Press.UpLevel, ClimbKey.OnPress(false, Hints(Climb, Buckle), PlayAction.MoveUpLevel));
        // Classic TG's Space, or a key of its own: never a throw or another action from the climb key
        Assert.Equal(ClimbKey.Press.Nothing, ClimbKey.OnPress(false, null, PlayAction.HoldThrow));
        Assert.Equal(ClimbKey.Press.Nothing, ClimbKey.OnPress(false, null, null));
    }

    [Fact]
    public void ChangingLevelComesFirstWhereThePlainKeyIsTheUpKey()
    {
        // on a ladder, weightless, noclip or through a camera eye, Shift+Space goes up as plain Space would
        Assert.Equal(ClimbKey.Press.UpLevel, ClimbKey.OnPress(true, Hints(Climb), PlayAction.MoveUpLevel));
        Assert.Equal(ClimbKey.Press.UpLevel, ClimbKey.OnPress(true, null, PlayAction.MoveUpLevel));
        // the climb key rebound away from the up key's key: it climbs, and is no level key
        Assert.Equal(ClimbKey.Press.Climb, ClimbKey.OnPress(true, Hints(Climb), PlayAction.CraftingMenu));
        Assert.Equal(ClimbKey.Press.Nothing, ClimbKey.OnPress(true, null, null));
    }

    // ---- the up-a-level key with the switch ----

    [Fact]
    public void TheUpKeyClimbsOnlyWithTheSwitchWhereTheMobStaysOnItsLevel()
    {
        Assert.True(ClimbKey.UpKeyClimbs(true, false, Hints(Climb)));
        Assert.False(ClimbKey.UpKeyClimbs(false, false, Hints(Climb))); // switch off: Space does exactly what it did
        Assert.False(ClimbKey.UpKeyClimbs(true, true, Hints(Climb))); // up a level comes first
        Assert.False(ClimbKey.UpKeyClimbs(true, false, Hints(Flip))); // nothing climbable: the up press, the server's to judge
        Assert.False(ClimbKey.UpKeyClimbs(true, false, null));
    }

    // ---- the keys of each preset ----

    [Fact]
    public void TheDefaultPresetClimbsOnShiftSpaceAndKeepsSpace()
    {
        KeyBindings keys = KeyBindings.Defaults();
        Assert.Equal(new[] { "Shift_Space" }, keys.KeysOf(PlayAction.Climb));
        Assert.Equal(PlayAction.Climb, keys.ActionOfPress("Space", shift: true));
        Assert.Equal(PlayAction.MoveUpLevel, keys.ActionOfPress("Space", shift: false));
        Assert.Equal(PlayAction.Climb, keys.ActionOf("Shift_Space")); // the only action on the chord
        Assert.Single(KeyBindings.AllActions, a => keys.Has(a, "Shift_Space"));
    }

    [Fact]
    public void Ss14FaithfulKeepsShiftSpaceSoSpaceClimbsWhileWalking()
    {
        KeyBindings keys = KeyBindings.Ss14();
        Assert.Equal(new[] { "Shift_Space" }, keys.KeysOf(PlayAction.Climb));
        Assert.Equal(PlayAction.MoveUpLevel, keys.ActionOfPress("Space", shift: false));
        Assert.Equal(PlayAction.Climb, keys.ActionOfPress("Space", shift: true)); // Shift held to walk
    }

    [Fact]
    public void ClassicTgListsClimbWithNoKeyAndSpaceStillHoldsThrow()
    {
        KeyBindings keys = KeyBindings.ClassicTg();
        Assert.Empty(keys.KeysOf(PlayAction.Climb));
        Assert.Equal(PlayAction.HoldThrow, keys.ActionOfPress("Space", shift: false));
        Assert.Equal(PlayAction.HoldThrow, keys.ActionOfPress("Space", shift: true)); // as before: Shift held out of habit falls back to Space
        Assert.Contains(ControlsEditor.Groups, g => g.Id == "controls.movement" && g.Actions.Contains(PlayAction.Climb));
        Assert.Equal("Unbound", ControlsEditor.KeysText(keys, PlayAction.Climb));
    }

    [Fact]
    public void ShiftSpaceDoesNotAlsoSwitchWalkAndRun()
    {
        var tap = new ModifierTap();
        KeyBindings keys = KeyBindings.Ss14(); // SS14 faithful has walk and run on a lone Shift
        tap.AnyPress("Shift");
        Assert.True(tap.Wait("Shift", keys.ActionOfPress("Shift", shift: true), false, false, 0)); // the walk switch waits for Shift's release
        tap.AnyPress("Space");
        Assert.False(tap.Wait("Space", keys.ActionOfPress("Space", shift: true), false, false, 0)); // the climb acts on the press
        Assert.Null(tap.Release("Shift", false)); // Space went down meanwhile: no walk switch
    }

    // ---- saved keys ----

    [Fact]
    public void APlayersOwnShiftSpaceBindingIsKeptAndClimbGoesUnbound()
    {
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse("options_version=13\nbind.rest=Shift_Space\n", errors);
        Assert.Empty(errors);
        Assert.Equal(new[] { "Shift_Space" }, read.Bindings.KeysOf(PlayAction.Rest));
        Assert.Empty(read.Bindings.KeysOf(PlayAction.Climb));
        PlayOptions again = PlayOptions.Parse(read.ToText(), errors);
        Assert.Empty(errors);
        Assert.Equal(read.ToText(), again.ToText());
        Assert.Equal(new[] { "Shift_Space" }, again.Bindings.KeysOf(PlayAction.Rest));
        Assert.Empty(again.Bindings.KeysOf(PlayAction.Climb));
    }

    [Fact]
    public void APlayersOwnShiftSpaceInEachLayoutIsKept()
    {
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse("options_version=13\nss14_bind.crafting_menu=Shift_Space\nclassic_tg_bind.rest=Shift_Space\ncontrol_preset=ss14\n", errors);
        Assert.Empty(errors);
        Assert.Equal(new[] { "Shift_Space" }, read.Bindings.KeysOf(PlayAction.CraftingMenu));
        Assert.Empty(read.Bindings.KeysOf(PlayAction.Climb));
        read.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.Equal(new[] { "Shift_Space" }, read.Bindings.KeysOf(PlayAction.Rest));
        Assert.Empty(read.Bindings.KeysOf(PlayAction.Climb));
        read.LoadControlPreset(ControlPreset.Default);
        Assert.Equal(new[] { "Shift_Space" }, read.Bindings.KeysOf(PlayAction.Climb)); // the default layout was never changed
    }

    [Fact]
    public void AnOldFileWithNoClimbLineGetsTheNewKeyAndWritesNoLineForIt()
    {
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse("options_version=13\nbind.rest=Apostrophe\n", errors);
        Assert.Empty(errors);
        Assert.Equal(new[] { "Shift_Space" }, read.Bindings.KeysOf(PlayAction.Climb));
        Assert.DoesNotContain("climb", read.ToText());
    }

    [Fact]
    public void TheClimbKeyRebindsAndReadsBack()
    {
        var options = new PlayOptions();
        options.Bindings.Bind(PlayAction.Climb, "V");
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse(options.ToText(), errors);
        Assert.Empty(errors);
        Assert.Equal(new[] { "V" }, read.Bindings.KeysOf(PlayAction.Climb));
        Assert.Contains("bind.climb=V\n", options.ToText());
    }

    // ---- the switch ----

    [Fact]
    public void TheSwitchIsOffInTheDefaultPresetAndClassicTgAndOnInSs14Faithful()
    {
        var player = new PlayOptions();
        Assert.False(player.UpKeyClimbs); // a new player, the default preset
        Assert.DoesNotContain("up_key_climbs", player.ToText());
        player.LoadControlPreset(ControlPreset.Ss14);
        Assert.True(player.UpKeyClimbs);
        player.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.False(player.UpKeyClimbs);
        Assert.False(PlayOptions.UpKeyClimbsOf(ControlPreset.Default));
        Assert.True(PlayOptions.UpKeyClimbsOf(ControlPreset.Ss14));
        Assert.False(PlayOptions.UpKeyClimbsOf(ControlPreset.ClassicTg));
    }

    [Fact]
    public void ThePlayersOwnSwitchIsKeptAcrossPresetsAndTheFile()
    {
        var options = new PlayOptions { UpKeyClimbs = true };
        Assert.Contains("up_key_climbs=true\n", options.ToText());
        var errors = new List<string>();
        PlayOptions read = PlayOptions.Parse(options.ToText(), errors);
        Assert.Empty(errors);
        Assert.True(read.UpKeyClimbs);
        read.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.True(read.UpKeyClimbs); // set by hand: no preset changes it
        read.UpKeyClimbs = false;
        read.LoadControlPreset(ControlPreset.Ss14);
        Assert.False(read.UpKeyClimbs);
        Assert.False(PlayOptions.Parse("up_key_climbs=false\ncontrol_preset=ss14\n", errors).UpKeyClimbs);
        Assert.Empty(errors);
        PlayOptions.Parse("up_key_climbs=maybe\n", errors);
        Assert.Single(errors);
    }

    [Fact]
    public void TheSwitchsExplanationNamesThePlayersKeys()
    {
        string text = SettingsHints.UpKeyClimbs(KeyBindings.Defaults());
        Assert.Contains("(Space)", text);
        Assert.Contains("(Shift+Space)", text);
        Assert.Contains("(unbound)", SettingsHints.UpKeyClimbs(KeyBindings.ClassicTg()));
    }

    // ---- the prompt ----

    [Fact]
    public void ThePromptNamesTheClimbKeyOnTheClimbLine()
    {
        ContextHintsMessage hints = Hints(Climb);
        Assert.Contains(new PromptLine("Shift+Space", ClimbKey.ClimbLabel), KeyChips.Prompts(hints, KeyBindings.Defaults()));
        Assert.Contains(new PromptLine("Shift+Space", ClimbKey.ClimbLabel), KeyChips.Prompts(hints, KeyBindings.Defaults(), HintMode.All));
        Assert.Contains(new PromptLine("Shift+Space", ClimbKey.ClimbLabel), KeyChips.Prompts(hints, KeyBindings.Defaults(), HintMode.Basic));
        // Classic TG: no key, so the classic prompt has no line and All keeps the wheel's line
        Assert.DoesNotContain(KeyChips.Prompts(hints, KeyBindings.ClassicTg()), l => l.Text == ClimbKey.ClimbLabel);
        Assert.Contains(KeyChips.Prompts(hints, KeyBindings.ClassicTg(), HintMode.All), l => l.Text == ClimbKey.ClimbLabel && l.Key != "Shift+Space");
        // Climb in is still the wheel's
        ContextHintsMessage closet = Hints(new ContextHint(ClickButton.Left, ClickModifiers.None, "Climb in", ContextHintAction.DropSelf));
        Assert.DoesNotContain(KeyChips.Prompts(closet, KeyBindings.Defaults(), HintMode.All), l => l.Key == "Shift+Space");
    }

    [Fact]
    public void ThePromptNamesNoClimbKeyWhereTheSameDropWouldBuckle()
    {
        // an altar offers Buckle and Climb on the same drop: the key sends nothing, so no line names it
        ContextHintsMessage altar = Hints(Buckle, Climb);
        foreach (HintMode mode in new[] { HintMode.Basic, HintMode.All })
            Assert.DoesNotContain(KeyChips.Prompts(altar, KeyBindings.Defaults(), mode), l => l.Key == "Shift+Space");
        Assert.DoesNotContain(KeyChips.Prompts(altar, KeyBindings.Defaults()), l => l.Key == "Shift+Space");
        Assert.Contains(KeyChips.Prompts(altar, KeyBindings.Defaults(), HintMode.All), l => l.Text == ClimbKey.ClimbLabel); // still the wheel's
        Assert.Contains(KeyChips.Prompts(altar, KeyBindings.Defaults(), HintMode.Basic), l => l.Text == InteractToSit.BuckleLabel);
    }
}
