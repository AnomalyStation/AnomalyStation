using Anomaly.Client.Shared;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>The texts that name a key (the Settings explanations, the chat's tooltip, the radial's chords, the console's help) follow the player's bindings.</summary>
public class SettingsHintsTests
{
    [Fact]
    public void TheExplanationsNameTheKeysOfTheBindingsInUse()
    {
        KeyBindings stock = KeyBindings.Defaults(), classic = KeyBindings.ClassicTg();
        Assert.Contains("use-in-hand key (Z)", SettingsHints.UseInHand(stock));
        Assert.Contains("alt use-in-hand key (Alt+Z)", SettingsHints.UseInHand(stock));
        Assert.Contains("interact key (Ctrl+E)", SettingsHints.InteractToSit(stock));
        Assert.Contains("interact key (Ctrl+E)", SettingsHints.InteractToSit(classic)); // E is quick equip there: world interact has its own key in every set
        Assert.Equal("Shift+1 to Shift+0", SettingsHints.ActionRowKeys(stock));
        Assert.Equal("Shift+1 to Shift+0", SettingsHints.ActionRowKeys(classic)); // tg has no keys there: the action row keeps Shift
        Assert.Equal("1 to 0", SettingsHints.ActionRowKeys(KeyBindings.Ss14()));
        var own = KeyBindings.Defaults();
        own.Set(PlayAction.ActivateInHand, "Apostrophe");
        own.Set(PlayAction.CursorMode);
        own.Set(PlayAction.ActionButton1, "F7");
        own.Set(PlayAction.ActionButton10); // the row ends on the tenth button
        Assert.Contains("use-in-hand key (')", SettingsHints.UseInHand(own));
        Assert.Contains("cursor-mode key (unbound)", SettingsHints.FreeCursor(own));
        Assert.Equal("F7 to unbound", SettingsHints.ActionRowKeys(own));
        Assert.StartsWith("Type here; Enter sends, Tab or Esc returns to the game, Shift+Tab or Ctrl+T: channel", SettingsHints.ChatPlaceholder(stock));
        Assert.StartsWith("Radio: Type here;", SettingsHints.ChatPlaceholder(stock, "Radio"));
        Assert.StartsWith("Type here; Enter sends, unbound or Esc", SettingsHints.ChatPlaceholder(own));
        own.Unbind(PlayAction.CycleChannel);
        Assert.EndsWith("Shift+Tab: channel", SettingsHints.ChatPlaceholder(own));
        Assert.Contains("Alt does it too", SettingsHints.Mic(stock));
        own.Set(PlayAction.PushToTalkTyping, "F8");
        Assert.Contains("F8 does it too", SettingsHints.Mic(own));
    }

    [Fact]
    public void ThePresetBlurbReadsClassicTgsKeysFromTheLayout()
    {
        string text = SettingsHints.Presets();
        Assert.Contains("Num 1 to Num 6 select equipment slots", text);
        Assert.DoesNotContain("belt hotbar", text);
        Assert.Contains("Page Up and Page Down fly up and down, Space held throws, the keypad aims at body zones; the F keys are the same in every set", text);
    }

    [Fact]
    public void ARadialClickEntryShowsTheKeyThatDoesIt()
    {
        KeyBindings stock = KeyBindings.Defaults(), classic = KeyBindings.ClassicTg();
        var examine = new RadialEntry(RadialKind.Examine, "Examine", ClickButton.Left, ClickModifiers.Shift);
        var pull = new RadialEntry(RadialKind.Hint, "Pull", ClickButton.Left, ClickModifiers.Ctrl);
        var open = new RadialEntry(RadialKind.Hint, "Open", ClickButton.Right);
        var altRight = new RadialEntry(RadialKind.Hint, "Alt use", ClickButton.Right, ClickModifiers.Alt);
        Assert.Equal("Shift-LMB", RadialWheel.ChordOf(examine, null));
        Assert.Equal("Shift+LMB", RadialWheel.ChordOf(examine, stock));
        Assert.Equal("Ctrl+LMB", RadialWheel.ChordOf(pull, stock));
        Assert.Equal("RMB", RadialWheel.ChordOf(open, stock));
        Assert.Equal("Alt-RMB", RadialWheel.ChordOf(altRight, stock)); // no action of its own: tg's words
        var own = KeyBindings.Defaults();
        own.Set(PlayAction.Examine, "V");
        own.Set(PlayAction.Pull);
        Assert.Equal("V", RadialWheel.ChordOf(examine, own));
        Assert.Equal(string.Empty, RadialWheel.ChordOf(pull, own)); // unbound: no key shown
        Assert.Equal("Shift+LMB", RadialWheel.ChordOf(examine, classic)); // Classic TG has tg's clicks
    }
}
