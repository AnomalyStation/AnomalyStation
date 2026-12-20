using System;
using System.Linq;
using Anomaly.Client.Shared;
using static Anomaly.Server.Tests.Client.Play.OldKeyFiles;

namespace Anomaly.Server.Tests.Client.Play;

public class ControlsEditorTests
{
    private static PlayAction Wave => TgKeybindings.All.Single(k => k.Name == "wave").Action;

    private static bool Found(ControlsEditor editor, string query, PlayAction action)
    {
        editor.Search(query);
        BindingGroup group = ControlsEditor.Groups.Single(g => g.Actions.Contains(action));
        return editor.Matches(group, action);
    }

    [Fact]
    public void EveryCurrentActionHasOneGroupIncludingAllTgCategoriesAndTheTenBlobActionsInOrder()
    {
        var groups = ControlsEditor.Groups;
        Assert.Equal(KeyBindings.AllActions.Where(a => HotbarModel.CellOf(a) == 0).OrderBy(a => a), groups.SelectMany(g => g.Actions).OrderBy(a => a));
        Assert.All(groups, group => Assert.NotEmpty(group.Actions));
        var blob = groups.Single(g => g.Title == "Blob");
        Assert.Equal(Enum.GetValues<PlayAction>().TakeLast(10), blob.Actions);
        foreach (var category in TgKeybindings.All.GroupBy(kb => kb.Category))
            Assert.Equal(category.Select(kb => kb.Action), groups.Single(g => g.Title == TgKeybindings.CategoryTitle(category.Key)).Actions);
    }

    [Fact]
    public void RetiredChordsAreFreeForCurrentBindingsAndStayReassignedOnReload()
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        editor.SelectPreset(ControlPreset.Ss14);
        editor.Begin(PlayAction.NextAbilityPage);
        Assert.Equal(BindingInput.Changed, editor.Keyboard("Key3", true, shift: true));
        var keys = PlayOptions.Parse(options.ToText()).Bindings;
        Assert.Equal(PlayAction.NextAbilityPage, keys.ActionOfPress("Key3", shift: true));
        Assert.Equal(PlayAction.ActionButton3, keys.ActionOfPress("Key3", shift: false));
    }

    [Fact]
    public void SearchIncludesAlternativesLabelsRawKeysAndUnboundRowsButNeverRetiredCells()
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        editor.Search("hotbar1");
        Assert.False(editor.Matches(ControlsEditor.Groups.First(), PlayAction.Hotbar1));
        editor.Begin(PlayAction.Hotbar1);
        Assert.Null(editor.Capturing);
        Assert.True(Found(editor, "", PlayAction.SlotBelt));
        Assert.True(Found(editor, "  mOvE fOrWard  ", PlayAction.MoveForward));
        Assert.True(Found(editor, "Up", PlayAction.MoveForward));
        Assert.True(Found(editor, "Ctrl + LMB", PlayAction.Pull));
        Assert.True(Found(editor, "Ctrl_MouseLeft", PlayAction.QuickTransfer));
        Assert.True(Found(editor, "Num 1", PlayAction.SlotSuitStorage));
        Assert.True(Found(editor, "Kp1", PlayAction.SlotSuitStorage));
        Assert.True(Found(editor, "Wave", Wave));
        Assert.True(Found(editor, "Unbound", Wave));
        Assert.True(Found(editor, "ability 4", PlayAction.ActionButton4));
        Assert.True(Found(editor, "Shift+4", PlayAction.ActionButton4));
        editor.SelectPreset(ControlPreset.Ss14);
        Assert.False(editor.Matches(ControlsEditor.Groups.First(), PlayAction.Hotbar4));
        Assert.False(Found(editor, "Shift+4", PlayAction.ActionButton4));
        Assert.True(Found(editor, "Equipment", PlayAction.SlotId));
        Assert.False(Found(editor, "no such action", PlayAction.MoveForward));
    }

    [Theory]
    [InlineData(ControlPreset.Default, "Shift+1–0", "1–6")]
    [InlineData(ControlPreset.ClassicTg, "Shift+1–0", "1–6")]
    [InlineData(ControlPreset.Ss14, "1–0", "Num 1–6")]
    public void TheSummaryUsesActualKeysIncludingTheMiddleOfEachRow(ControlPreset preset, string actions, string equipment)
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        editor.SelectPreset(preset);
        Assert.Equal(actions, editor.NumberRow(PlayAction.ActionButton1));
        Assert.Equal(equipment, editor.NumberRow(PlayAction.SlotSuitStorage));
        editor.Clear(PlayAction.SlotRightPocket);
        Assert.Equal("Custom", editor.NumberRow(PlayAction.SlotSuitStorage));
        Assert.Equal(actions, editor.NumberRow(PlayAction.ActionButton1));
        Assert.Equal(BindingInput.Changed, editor.Restore(PlayAction.SlotRightPocket));
        Assert.Equal(equipment, editor.NumberRow(PlayAction.SlotSuitStorage));
    }

    [Fact]
    public void InventorySummaryFollowsTheLiveModeAcrossPresetChanges()
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        foreach (bool slots in new[] { true, false })
        {
            options.Bindings.SlotKeysLive = slots;
            foreach (ControlPreset preset in new[] { ControlPreset.Ss14, ControlPreset.ClassicTg, ControlPreset.Default })
            {
                editor.SelectPreset(preset);
                string before = options.ToText();
                bool ss14 = preset == ControlPreset.Ss14;
                var summary = editor.InventorySummary();
                Assert.True(options.Bindings.SlotKeysLive);
                Assert.Equal(ss14 ? "1–0" : "Shift+1–0", editor.NumberRow(PlayAction.ActionButton1));
                Assert.Equal("Equipment slots", summary.Title);
                Assert.Equal(ss14 ? "Num 1–6" : "1–6", summary.Range);
                Assert.DoesNotContain("inactive", summary.Detail);
                if (ss14)
                    Assert.Contains("Worn belt · Num 3. Pockets · Num 5 and Num 6. ID · Num 2.", summary.Detail);
                Assert.Equal(before, options.ToText());
            }
        }
    }

    [Fact]
    public void SwappingKeypadAndNumberRowThroughTheEditorPreservesOverridesAndClears()
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        editor.SelectPreset(ControlPreset.Ss14);
        editor.Begin(PlayAction.ActionButton1);
        Assert.Equal(BindingInput.Handled, editor.Keyboard("Kp1", true));
        Assert.Contains("Num 1 is already used", editor.Message);
        Assert.Equal(BindingInput.Changed, editor.Clear(PlayAction.SlotSuitStorage));
        editor.Begin(PlayAction.ActionButton1);
        Assert.Equal(BindingInput.Changed, editor.Keyboard("Kp1", true));
        editor.Begin(PlayAction.SlotSuitStorage);
        Assert.Equal(BindingInput.Changed, editor.Keyboard("Key1", true));
        editor.Begin(PlayAction.SlotLeftPocket);
        Assert.Equal(BindingInput.Changed, editor.Keyboard("Kp8", true, ctrl: true, alt: true));
        Assert.Equal(BindingInput.Changed, editor.Clear(PlayAction.SlotRightPocket));
        Assert.Equal(BindingInput.Changed, editor.Clear(PlayAction.SlotBelt));
        editor.SelectPreset(ControlPreset.Default);
        Assert.Equal(KeysById(KeyBindings.Defaults()), KeysById(options.Bindings));
        editor.SelectPreset(ControlPreset.ClassicTg);
        Assert.Equal(KeysById(KeyBindings.ClassicTg()), KeysById(options.Bindings));
        editor.SelectPreset(ControlPreset.Ss14);

        PlayOptions read = PlayOptions.Parse(options.ToText());
        Assert.Equal(KeysById(options.Bindings), KeysById(read.Bindings));
        var restored = new ControlsEditor(read);
        KeyBindings keys = read.Bindings;
        Assert.Equal("Custom", restored.NumberRow(PlayAction.ActionButton1));
        Assert.Equal("Num 1", ActionsMenu.SlotLabel(read, 1));
        Assert.Equal("Num 1 to 0", SettingsHints.ActionRowKeys(keys));
        Assert.Equal(PlayAction.ActionButton1, keys.ActionOfPress("Kp1", shift: false));
        Assert.Equal(PlayAction.SlotSuitStorage, keys.ActionOfPress("Key1", shift: false));
        Assert.Equal("1", LiveHud.SlotLook(1, keys, false).Cap);
        Assert.Null(LiveHud.SlotLook(3, keys, false).Cap);
        Assert.Equal("Custom", restored.InventorySummary().Range);
        Assert.Contains("Worn belt · Unbound", restored.InventorySummary().Detail);
        keys.SlotKeysLive = false;
        Assert.Equal(PlayAction.SlotSuitStorage, keys.ActionOfPress("Key1", shift: false));
        Assert.Equal(PlayAction.ActionButton1, keys.ActionOfPress("Kp1", shift: false));
        Assert.Equal(PlayAction.SlotLeftPocket, keys.ActionOfPress("Kp8", shift: false, ctrl: true, alt: true));
        Assert.Equal("Custom", restored.InventorySummary().Range);
        Assert.Contains("Pockets · Ctrl+Alt+Num 8 and Unbound", restored.InventorySummary().Detail);
    }

    [Fact]
    public void AConflictReportsLiveOwnersWithoutEndingCapture()
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        string before = options.ToText();
        editor.Begin(Wave);
        Assert.Equal(BindingInput.Handled, editor.Keyboard("Key3", true));
        Assert.DoesNotContain(KeyBindings.TitleOf(PlayAction.Hotbar3), editor.Message);
        foreach (PlayAction taken in new[] { PlayAction.SlotBelt, PlayAction.BlobFactory })
            Assert.Contains(KeyBindings.TitleOf(taken), editor.Message);
        Assert.Equal(before, options.ToText());
        Assert.Equal(Wave, editor.Capturing);
        Assert.Equal(BindingInput.Changed, editor.Keyboard("F8", true, ctrl: true, shift: true));
        Assert.Null(editor.Capturing);
        Assert.Equal(new[] { "Ctrl_Shift_F8" }, PlayOptions.Parse(options.ToText()).Bindings.KeysOf(Wave));
    }

    [Fact]
    public void RestoringARowIsAtomicWhenItsSecondKeyIsTaken()
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        editor.Clear(PlayAction.MoveForward);
        editor.Begin(Wave);
        Assert.Equal(BindingInput.Changed, editor.Keyboard("Up", true));
        Assert.Equal(BindingInput.Handled, editor.Restore(PlayAction.MoveForward));
        Assert.Contains("Wave", editor.Message);
        Assert.Empty(options.Bindings.KeysOf(PlayAction.MoveForward));
        Assert.True(options.Bindings.Has(Wave, "Up"));
        editor.Clear(Wave);
        Assert.Equal(BindingInput.Changed, editor.Restore(PlayAction.MoveForward));
        Assert.Equal(new[] { "W", "Up" }, options.Bindings.KeysOf(PlayAction.MoveForward));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SharedKeysRemainEditableWithLegacyFlags(bool slots)
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        options.Bindings.SlotKeysLive = slots;
        editor.Clear(PlayAction.SlotBelt);
        Assert.Equal(BindingInput.Changed, editor.Restore(PlayAction.SlotBelt));
        editor.Clear(PlayAction.BlobFactory);
        editor.Begin(PlayAction.BlobFactory);
        Assert.Equal(BindingInput.Changed, editor.Keyboard("Key3", true));
        Assert.Equal(PlayAction.SlotBelt, options.Bindings.LiveActionOf("Key3"));
        Assert.Equal(PlayAction.BlobFactory, options.Bindings.LiveActionOf("Key3", overmind: true));
        editor.Clear(PlayAction.QuickTransfer);
        editor.Begin(PlayAction.QuickTransfer);
        Assert.Equal(BindingInput.Changed, editor.Mouse("MouseLeft", true, ctrl: true));
        Assert.True(options.Bindings.Has(PlayAction.Pull, "Ctrl_MouseLeft"));
        Assert.True(options.Bindings.Has(PlayAction.QuickTransfer, "Ctrl_MouseLeft"));
    }

    [Fact]
    public void QuickTransferKeepsAnExistingMouseChordAndReportsRealConflictsBeforeAcceptingAnother()
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        editor.Begin(PlayAction.QuickTransfer);
        Assert.Equal(BindingInput.Handled, editor.Mouse("MouseLeft", true, ctrl: true));
        Assert.Null(editor.Capturing);
        Assert.Empty(editor.Message);

        editor.Begin(PlayAction.QuickTransfer);
        Assert.Equal(BindingInput.Handled, editor.Mouse("MouseLeft", true, shift: true));
        Assert.Equal(PlayAction.QuickTransfer, editor.Capturing);
        Assert.Contains(KeyBindings.TitleOf(PlayAction.Examine), editor.Message);
        Assert.True(options.Bindings.Has(PlayAction.Examine, "Shift_MouseLeft"));
        Assert.True(options.Bindings.Has(PlayAction.QuickTransfer, "Ctrl_MouseLeft"));

        Assert.Equal(BindingInput.Changed, editor.Mouse("MouseLeft", true, shift: true, ctrl: true));
        Assert.Null(editor.Capturing);
        KeyBindings read = PlayOptions.Parse(options.ToText()).Bindings;
        Assert.True(InventoryRules.IsQuickTransfer(read, "Ctrl_Shift_MouseLeft", alt: false));
        Assert.False(InventoryRules.IsQuickTransfer(read, "Ctrl_MouseLeft", alt: false));
        Assert.True(read.Has(PlayAction.Pull, "Ctrl_MouseLeft"));
    }

    [Fact]
    public void QuickTransferRefusesKeyboardTabAndUnsupportedMousePressesWhileWaiting()
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        editor.SelectPreset(ControlPreset.Ss14);
        editor.Clear(PlayAction.CursorMode); // Tab is free, but cannot trigger an inventory click
        editor.Clear(PlayAction.MoveDownLevel); // the same applies to a lone Ctrl
        editor.Begin(PlayAction.QuickTransfer);
        Assert.Equal(BindingInput.Handled, editor.Keyboard("F8", true));
        Assert.Equal(BindingInput.Handled, editor.BindTab(PlayAction.QuickTransfer));
        editor.Keyboard("Ctrl", true, ctrl: true);
        Assert.Equal(BindingInput.Handled, editor.Keyboard("Ctrl", false));
        Assert.Equal(BindingInput.Handled, editor.Mouse("MouseLeft", true));
        Assert.Equal(BindingInput.Handled, editor.Mouse("MouseRight", true, ctrl: true));
        Assert.Equal(BindingInput.Handled, editor.Mouse("MouseLeft", true, ctrl: true, alt: true));
        Assert.Equal(PlayAction.QuickTransfer, editor.Capturing);
        Assert.Empty(options.Bindings.KeysOf(PlayAction.QuickTransfer));
        editor.Keyboard("Ctrl", true, ctrl: true);
        Assert.Equal(BindingInput.Changed, editor.Mouse("MouseLeft", true, ctrl: true));
        Assert.Null(editor.Modifier.Waiting);
        Assert.True(options.Bindings.Has(PlayAction.Pull, "Ctrl_MouseLeft"));
    }

    [Fact]
    public void CancellationBeforeMouseCaptureProtectsSearchNavigationAndOtherRows()
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        editor.Clear(PlayAction.PrimaryClick);
        string before = options.ToText();
        editor.Begin(PlayAction.PrimaryClick);
        Assert.Equal(BindingInput.Pass, editor.Mouse("MouseLeft", onBinding: false));
        Assert.Null(editor.Capturing);
        editor.Begin(PlayAction.PrimaryClick);
        editor.Keyboard("Shift", true, shift: true);
        editor.Search("left");
        Assert.Null(editor.Modifier.Waiting);
        Assert.Equal(BindingInput.Pass, editor.Mouse("MouseLeft", onBinding: true));
        editor.Begin(PlayAction.PrimaryClick);
        editor.Cancel();
        Assert.Equal(BindingInput.Pass, editor.Keyboard("Backspace", true));
        Assert.Equal(before, options.ToText());
        editor.Begin(PlayAction.PrimaryClick);
        Assert.Equal(BindingInput.Changed, editor.Mouse("MouseLeft", onBinding: true));
    }

    [Fact]
    public void NavigationAndMouseOnlyActionsKeepTheirWorkingKeys()
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        editor.Begin(PlayAction.MoveForward);
        Assert.Equal(BindingInput.Handled, editor.Keyboard("Up", true));
        Assert.Equal(new[] { "W", "Up" }, options.Bindings.KeysOf(PlayAction.MoveForward));
        editor.Begin(PlayAction.PrimaryClick);
        Assert.Equal(BindingInput.Handled, editor.Keyboard("F8", true));
        Assert.Equal(PlayAction.PrimaryClick, editor.Capturing);
        Assert.True(options.Bindings.Has(PlayAction.PrimaryClick, "MouseLeft"));
        Assert.Equal(BindingInput.Pass, editor.Keyboard("Tab", true));
        Assert.Null(editor.Capturing);
        editor.Begin(PlayAction.Rest);
        Assert.Equal(BindingInput.Handled, editor.BindTab(PlayAction.Rest));
        Assert.True(options.Bindings.Has(PlayAction.CursorMode, "Tab"));
        editor.Clear(PlayAction.CursorMode);
        editor.Begin(PlayAction.Rest);
        Assert.Equal(BindingInput.Changed, editor.BindTab(PlayAction.Rest));
        Assert.True(options.Bindings.Has(PlayAction.Rest, "Tab"));
    }

    [Fact]
    public void ShiftTabPassesBackwardsNavigationAndDropsTheArmedModifierWithoutRebinding()
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        options.Bindings.Set(PlayAction.MoveForward, "Up", "W");
        string before = options.ToText();
        editor.Begin(PlayAction.MoveForward);
        Assert.Equal(BindingInput.Handled, editor.Keyboard("Shift", true, shift: true));
        Assert.Equal("Shift", editor.Modifier.Waiting);
        Assert.Equal(BindingInput.Pass, editor.Keyboard("Tab", true, shift: true));
        Assert.Null(editor.Capturing);
        Assert.Null(editor.Modifier.Waiting);
        Assert.Equal(BindingInput.Pass, editor.Keyboard("Tab", false, shift: true));
        Assert.Equal(BindingInput.Pass, editor.Keyboard("Shift", false));
        Assert.Equal(before, options.ToText());
        Assert.Equal(new[] { "Up", "W" }, PlayOptions.Parse(before).Bindings.KeysOf(PlayAction.MoveForward));
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void ModifiedTabAlwaysLeavesCaptureForNavigation(bool ctrl, bool alt, bool meta)
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        editor.Begin(PlayAction.Rest);
        Assert.Equal(BindingInput.Pass, editor.Keyboard("Tab", true, ctrl: ctrl, alt: alt, meta: meta));
        Assert.Null(editor.Capturing);
        Assert.Equal(new[] { "U" }, options.Bindings.KeysOf(PlayAction.Rest));
    }

    [Fact]
    public void OnlyALoneModifierBindsAndInvalidGesturesDoNotFallThrough()
    {
        var options = new PlayOptions();
        var editor = new ControlsEditor(options);
        editor.Clear(PlayAction.ViewPetCommands); // Shift's action in the default layout
        editor.Begin(PlayAction.Rest);
        editor.Keyboard("Shift", true, shift: true);
        Assert.Equal(BindingInput.Handled, editor.Mouse("MouseRight", true, shift: true));
        editor.Keyboard("Shift", false);
        Assert.Equal(PlayAction.Rest, editor.Capturing);
        Assert.Equal(BindingInput.Handled, editor.Keyboard("Key0", true, ctrl: true));
        Assert.Equal(BindingInput.Handled, editor.Keyboard("M", true, meta: true));
        Assert.True(options.Bindings.Has(PlayAction.Rest, "U"));
        editor.Keyboard("Shift", true, shift: true);
        Assert.Equal(BindingInput.Changed, editor.Keyboard("Shift", false));
        Assert.Equal(new[] { "Shift" }, options.Bindings.KeysOf(PlayAction.Rest));
    }

    [Fact]
    public void ResetIsScopedAndFullAndSparseLayoutsKeepExplicitChangesAcrossSwitches()
    {
        var options = new PlayOptions();
        options.Bindings.SlotKeysLive = false;
        var editor = new ControlsEditor(options);
        editor.Begin(PlayAction.Say);
        Assert.Equal(BindingInput.Handled, editor.Keyboard("Escape", true));
        Assert.Null(editor.Capturing);
        Assert.True(options.Bindings.Has(PlayAction.Say, "T"));
        editor.Begin(PlayAction.Say);
        Assert.Equal(BindingInput.Changed, editor.Keyboard("Backspace", true));
        editor.SelectPreset(ControlPreset.ClassicTg);
        editor.Begin(Wave);
        Assert.Equal(BindingInput.Changed, editor.Keyboard("F8", true, ctrl: true));
        editor.SelectPreset(ControlPreset.Ss14);
        editor.Clear(PlayAction.SlotId);
        editor.Begin(PlayAction.Rest);
        editor.SelectPreset(ControlPreset.Default);
        Assert.Null(editor.Capturing);
        Assert.Empty(options.Bindings.KeysOf(PlayAction.Say));
        editor.SelectPreset(ControlPreset.Ss14);
        Assert.Empty(options.Bindings.KeysOf(PlayAction.SlotId));
        Assert.Equal(LayoutsOf(options), LayoutsOf(PlayOptions.Parse(OldKeyFiles.Of(options))));
        Assert.Equal(LayoutsOf(options), LayoutsOf(PlayOptions.Parse(options.ToText())));
        editor.Search("belt");
        editor.Begin(PlayAction.SlotId);
        editor.ResetPreset();
        Assert.Empty(editor.Query);
        Assert.Null(editor.Capturing);
        Assert.True(options.Bindings.SlotKeysLive);
        Assert.Equal(KeysById(KeyBindings.Ss14()), KeysById(options.Bindings));
        PlayOptions read = PlayOptions.Parse(options.ToText());
        read.LoadControlPreset(ControlPreset.Default);
        Assert.Empty(read.Bindings.KeysOf(PlayAction.Say));
        read.LoadControlPreset(ControlPreset.ClassicTg);
        Assert.Equal(new[] { "Ctrl_F8" }, read.Bindings.KeysOf(Wave));
    }
}
