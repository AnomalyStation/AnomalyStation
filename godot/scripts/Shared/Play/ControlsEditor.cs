using System;
using System.Collections.Generic;
using System.Linq;

namespace Anomaly.Client.Shared;

/// <summary>One group of the Controls page. A search temporarily opens all matching groups.</summary>
public sealed record BindingGroup(string Id, string Title, PlayAction[] Actions);

public enum BindingInput { Pass, Handled, Changed }

/// <summary>DEVIATION(DV1099): edit the current preset, keeping conflicting assignments intact until the player frees them.</summary>
public sealed class ControlsEditor
{
    private readonly PlayOptions _options;
    private KeyBindings Keys => _options.Bindings;
    public ModifierTap Modifier { get; }
    public PlayAction? Capturing { get; private set; }
    public string Message { get; private set; } = "";
    public string Query { get; private set; } = "";
    public static IReadOnlyList<BindingGroup> Groups { get; } = BuildGroups();

    public ControlsEditor(PlayOptions options, ModifierTap modifier = null)
        => (_options, Modifier) = (options, modifier ?? new ModifierTap());

    private static IReadOnlyList<BindingGroup> BuildGroups()
    {
        var groups = new List<BindingGroup>();
        var remaining = new HashSet<PlayAction>(KeyBindings.AllActions.Where(a => HotbarModel.CellOf(a) == 0));
        void Add(string id, string title, Func<PlayAction, bool> includes)
        {
            PlayAction[] actions = KeyBindings.AllActions.Where(a => includes(a) && remaining.Remove(a)).ToArray();
            groups.Add(new BindingGroup("controls." + id, title, actions));
        }

        Add("actions", "Actions", a => a is >= PlayAction.ActionButton1 and <= PlayAction.ActionButton20
            or PlayAction.PreviousAbilityPage or PlayAction.NextAbilityPage or PlayAction.ActionsMenu);
        Add("equipment", "Equipment", a => SlotKeys.CellOf(a) != 0);
        Add("movement", "Movement and interaction", a => a is PlayAction.MoveForward or PlayAction.MoveBack or PlayAction.MoveLeft
            or PlayAction.MoveRight or PlayAction.MoveUpLevel or PlayAction.MoveDownLevel or PlayAction.Climb or PlayAction.Rest or PlayAction.ToggleMoveIntent
            or PlayAction.ToggleCombatMode or PlayAction.Resist or PlayAction.PrimaryClick or PlayAction.SecondaryClick or PlayAction.MiddleClick
            or PlayAction.CursorMode or PlayAction.Examine or PlayAction.Point or PlayAction.Pull or PlayAction.StopPulling or PlayAction.MovePulled
            or PlayAction.WorldInteract or PlayAction.AltInteract or PlayAction.Navigate);
        Add("hands", "Hands and inventory", a => a is PlayAction.Inventory or PlayAction.CraftingMenu or PlayAction.DropItem
            or PlayAction.ThrowMode or PlayAction.HoldThrow or PlayAction.SwapHand or PlayAction.SwapHeldItems or PlayAction.ActivateInHand or PlayAction.AltUseInHand
            or PlayAction.QuickEquip or PlayAction.QuickTransfer or PlayAction.QuickEquipBag or PlayAction.QuickEquipBelt
            or PlayAction.QuickEquipLeftPocket or PlayAction.QuickEquipRightPocket or PlayAction.QuickEquipSuitStorage
            or PlayAction.OpenBackpack or PlayAction.OpenBelt);
        Add("chat", "Chat and speech", a => a is PlayAction.Say or PlayAction.Radio or PlayAction.Me or PlayAction.Ooc
            or PlayAction.Pray or PlayAction.EmoteWheel or PlayAction.LanguageMenu or PlayAction.PushToTalk
            or PlayAction.PushToTalkTyping or PlayAction.Whisper or PlayAction.ChatCommand or PlayAction.CycleChannel or PlayAction.ChannelWheel);
        Add("view", "View and windows", a => !KeyBindings.IsBlob(a) && TgKeybindings.Of(a) == null);
        Add("blob", "Blob", KeyBindings.IsBlob);
        foreach (string category in TgKeybindings.All.Select(k => k.Category).Distinct())
            Add("tg." + category.ToLowerInvariant(), TgKeybindings.CategoryTitle(category), a => TgKeybindings.Of(a)?.Category == category);
        return groups;
    }

    public static string Title(PlayAction action) => action switch
    {
        >= PlayAction.ActionButton1 and <= PlayAction.ActionButton10 => "Action " + (action - PlayAction.ActionButton1 + 1),
        >= PlayAction.ActionButton11 and <= PlayAction.ActionButton20 => "Second row action " + (action - PlayAction.ActionButton11 + 1),
        _ => KeyBindings.TitleOf(action),
    };

    public static string KeysText(KeyBindings bindings, PlayAction action)
    {
        IReadOnlyList<string> keys = bindings.KeysOf(action);
        return keys.Count == 0 ? "Unbound" : string.Join(" / ", keys.Select(KeyChips.Label));
    }

    public string NumberRow(PlayAction first)
    {
        string start = Keys.KeysOf(first).FirstOrDefault();
        if (start is not ("Key1" or "Shift_Key1" or "Kp1" or "Shift_Kp1"))
            return "Custom";
        string prefix = start[..^1];
        int count = first == PlayAction.SlotSuitStorage ? SlotKeys.Count : ActionSlots.Count;
        for (int i = 1; i < count; ++i)
        {
            if (Keys.KeysOf(first + (byte)i).FirstOrDefault() != prefix + (i + 1) % 10)
                return "Custom";
        }
        return KeyChips.Label(start) + "–" + count % 10;
    }

    public (string Title, string Range, string Detail) InventorySummary()
    {
        string Bound(PlayAction action) => KeysText(Keys, action);
        return ("Equipment slots", NumberRow(PlayAction.SlotSuitStorage),
            $"Worn belt · {Bound(PlayAction.SlotBelt)}. Pockets · {Bound(PlayAction.SlotLeftPocket)} and {Bound(PlayAction.SlotRightPocket)}. ID · {Bound(PlayAction.SlotId)}.");
    }

    public void Search(string query)
    {
        Cancel();
        Query = query.Trim();
    }

    public bool Matches(BindingGroup group, PlayAction action)
    {
        if (!Keys.Listed(action, bothModes: false))
            return false;
        if (Query.Length == 0)
            return true;
        string words = $"{group.Title} {Title(action)} {KeyBindings.TitleOf(action)} {KeyBindings.IdOf(action)}";
        if (action is >= PlayAction.ActionButton1 and <= PlayAction.ActionButton20)
            words += " ability " + (action - PlayAction.ActionButton1 + 1);
        if (words.Contains(Query, StringComparison.OrdinalIgnoreCase))
            return true;
        string key = Query.Replace(" ", "");
        return KeysText(Keys, action).Replace(" ", "").Contains(key, StringComparison.OrdinalIgnoreCase)
            || Keys.KeysOf(action).Any(k => k.Contains(key, StringComparison.OrdinalIgnoreCase));
    }

    public void SelectPreset(ControlPreset preset)
    {
        Cancel();
        _options.LoadControlPreset(preset);
    }

    public void ResetPreset()
    {
        Search("");
        _options.Bindings = KeyBindings.Preset(_options.ControlPreset);
    }

    public void Begin(PlayAction action)
    {
        Cancel();
        if (!Keys.Listed(action, bothModes: false))
            return;
        Capturing = action;
        Message = action switch
        {
            PlayAction.PrimaryClick or PlayAction.SecondaryClick or PlayAction.MiddleClick => "Click this binding again with a mouse button.",
            PlayAction.QuickTransfer => "Use Ctrl or Shift with the left mouse button on this binding.",
            _ => "Press a key or use a supported mouse button on this binding.",
        };
        Message += " Escape cancels. Backspace clears.";
    }

    public void Cancel()
    {
        Modifier.Drop();
        Capturing = null;
        Message = "";
    }

    private BindingInput Refuse(string message)
    {
        Message = message;
        return BindingInput.Handled;
    }

    private BindingInput Replace(PlayAction action, params string[] keys)
    {
        if (!Keys.Listed(action, bothModes: false))
            return BindingInput.Handled;
        // Check both keys before restoring. Hidden historical bindings cannot reserve a key.
        foreach (string key in keys)
        {
            if (!KeyBindings.IsValidKeyName(key))
                return Refuse("That key cannot be used here.");
            var owners = KeyBindings.AllActions.Where(other => Keys.Listed(other, bothModes: false)
                && other != action && !KeyBindings.SharesKeys(action, other) && Keys.Has(other, key)).Select(KeyBindings.TitleOf).ToArray();
            if (owners.Length == 0)
                continue;
            return Refuse($"{KeyChips.Label(key)} is already used by {string.Join(", ", owners)}. Clear it there first or choose another key.");
        }
        Cancel();
        if (Keys.KeysOf(action).SequenceEqual(keys))
            return BindingInput.Handled;
        Keys.Claim(action, keys);
        return BindingInput.Changed;
    }

    public BindingInput Restore(PlayAction action)
    {
        Cancel();
        return Replace(action, KeyBindings.Preset(_options.ControlPreset).KeysOf(action).ToArray());
    }

    public BindingInput Clear(PlayAction action) => Replace(action);

    // These paths are only dispatched by GameScene.OnMouseButton. Do not replace a working mouse button with an inert key.
    public static bool MouseOnly(PlayAction action) => action is PlayAction.PrimaryClick or PlayAction.SecondaryClick
        or PlayAction.MiddleClick or PlayAction.QuickTransfer;

    // MouseBindingName has already checked mouse chords, including Quick Transfer's modified left click.
    private BindingInput AssignKeyboard(PlayAction action, string name)
        => MouseOnly(action) ? Refuse("Use a mouse button on this binding.") : Assign(action, name);

    private BindingInput Assign(PlayAction action, string name)
    {
        if (!Keys.Has(action, name))
            return Replace(action, name);
        Cancel(); // choosing the same key keeps any alternatives in their original order
        return BindingInput.Handled;
    }

    // All Tab presses go to focus navigation. Only the explicit button assigns Tab.
    public BindingInput BindTab(PlayAction action) => Capturing == action ? AssignKeyboard(action, "Tab") : BindingInput.Pass;

    public BindingInput Keyboard(string key, bool down, bool shift = false, bool ctrl = false, bool alt = false, bool meta = false)
    {
        if (Capturing is not PlayAction action)
            return BindingInput.Pass;
        if (down)
            Modifier.AnyPress(key);
        if (key is "Shift" or "Ctrl" or "Alt")
        {
            if (down)
                Modifier.Arm(key, ModifierTap.OtherModifiers(key, shift, ctrl, alt, meta), 0);
            if (down || !Modifier.ReleaseAlone(key))
                return BindingInput.Handled;
            return AssignKeyboard(action, key);
        }
        if (!down)
            return BindingInput.Pass;
        if (key is "Escape" or "Tab")
        {
            Cancel();
            return key == "Tab" ? BindingInput.Pass : BindingInput.Handled;
        }
        if (meta || key is "Meta" or "None" || PlayOptions.IsWindowScalePair(key, ctrl))
            return Refuse("This shortcut is reserved. Choose another key.");
        if (key == "Backspace")
            return Clear(action);
        return AssignKeyboard(action, KeyBindings.NameOf(key, shift, ctrl, alt));
    }

    public BindingInput Mouse(string button, bool onBinding, bool shift = false, bool ctrl = false, bool alt = false, bool meta = false)
    {
        if (Capturing is not PlayAction action)
            return BindingInput.Pass;
        Modifier.AnyPress(button);
        if (button is not ("MouseLeft" or "MouseMiddle" or "MouseRight"))
            return BindingInput.Pass;
        if (!onBinding)
        {
            Cancel(); // leave the destination's click for the search field, another row or the tab bar
            return BindingInput.Pass;
        }
        string name = alt || meta ? null : KeyBindings.MouseBindingName(action, button, shift, ctrl);
        return name == null ? Refuse("This action does not support that mouse shortcut. Choose another key.") : Assign(action, name);
    }
}
