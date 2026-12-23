using System.Globalization;
using System.Linq;
using System.Text;
using Tx = Anomaly.Client.Texts.client_Shared_Play_HudSizes;

namespace Anomaly.Client.Shared;

// DEVIATION(DV1098): a shared set of client HUD size controls, with separate picture sizes inside the cells.
/// <summary>Percentages above the player's base sizes. Only a full reset also replaces the old base.</summary>
public sealed class HudSizes
{
    public const int Minimum = 60, MaxOverall = 150, MaxFine = 160, Step = 5;
    public const int MinMenu = 70, MaxMenu = 160, MaxLabels = 175, MaxChat = 200;
    private readonly Action _resetAdvanced;
    private readonly Dictionary<string, int> _icons = new(StringComparer.Ordinal);
    private int _overall = 100, _actions = 100, _inventory = 100, _minimap = 100, _chat = 100;
    private int _menuText = 100, _hudLabels = 100;
    private bool? _legacy;
    private bool? _calibrated;

    public HudSizes() { }

    internal HudSizes(Action resetAdvanced) => _resetAdvanced = resetAdvanced;

    /// <summary>Keep the pre-v13 measurements, including each element's original height cap.</summary>
    public bool Legacy => _legacy == true;

    // The shipped starter file still needs the older key migrations. It opts into the new base explicitly.
    internal void UpgradeTo13() => _legacy ??= !_calibrated.HasValue;

    // Earlier modern saves used 64 px cells. Keep a tuned setup on that basis until
    // Reset sizes. Record the decision so later edits cannot switch bases on reload.
    internal bool Calibrated => !Legacy && _calibrated != false;
    internal void ResolveCalibration(PlayOptions options)
    {
        _calibrated ??= Overall == 100 && Inventory == 100 && Actions == 100 && Chat == 100
            && Minimap == 100 && HudLabels == 100 && _icons.Count == 0 && options.HasDefaultSizeBases;
    }

    public int Overall { get => _overall; set => _overall = Snap(value, MaxOverall); }
    public int Actions { get => _actions; set => _actions = Snap(value); }
    public int Inventory { get => _inventory; set => _inventory = Snap(value); }
    public int Minimap { get => _minimap; set => _minimap = Snap(value); }
    public int Chat { get => _chat; set => _chat = Snap(value, MaxChat); }

    // DEVIATION(DV1102): menu fonts and gameplay labels have independent adjustments.
    public int MenuText { get => _menuText; set => _menuText = Snap(value, MaxMenu, MinMenu); }
    public int HudLabels { get => _hudLabels; set => _hudLabels = Snap(value, MaxLabels); }

    /// <summary>Scale an original menu font size once, independently of window scale and HUD measurements.</summary>
    public int MenuPixels(int basePixels) => Math.Max(1, (basePixels * MenuText + 50) / 100);

    private static int Snap(int value, int max = MaxFine, int min = Minimum) => (Math.Clamp(value, min, max) + Step / 2) / Step * Step;

    /// <summary>Stable file keys, in the order shown on the Sizes page. Labels may change independently.</summary>
    public static IReadOnlyList<(string Id, string Group, string Label)> Icons { get; } = BuildIcons();

    private static IReadOnlyList<(string, string, string)> BuildIcons()
    {
        var icons = new List<(string, string, string)>();
        for (int i = 0; i < ActionsMenu.Columns * ActionsMenu.FloatingRows; i++)
            icons.Add(($"a{i}", Tx.action_bar.Text, $"Action {i + 1}"));
        icons.AddRange(new[]
        {
            ("g0", Tx.equipment.Text, Tx.suit_storage.Text),
            ("g1", Tx.equipment.Text, Tx.id.Text),
            ("g2", Tx.equipment.Text, Tx.worn_belt.Text),
            ("g3", Tx.equipment.Text, Tx.backpack.Text),
            ("g4", Tx.equipment.Text, Tx.left_pocket.Text),
            ("g5", Tx.equipment.Text, Tx.right_pocket.Text),
            ("left", Tx.hands.Text, Tx.left_hand.Text),
            ("right", Tx.hands.Text, Tx.right_hand.Text),
            ("wear", Tx.wearables.Text, Tx.wearables_button_and_slots.Text),
            ("move", Tx.movement_and_targeting.Text, Tx.run_walk.Text),
            ("zone", Tx.movement_and_targeting.Text, Tx.target_zone_and_utilities.Text),
            ("combat", Tx.movement_and_targeting.Text, Tx.combat_mode.Text),
            ("pull", Tx.status_shortcuts.Text, Tx.pull.Text),
            ("throw", Tx.status_shortcuts.Text, Tx.@throw.Text),
            ("rest", Tx.status_shortcuts.Text, Tx.rest.Text),
            ("resist", Tx.status_shortcuts.Text, Tx.resist.Text),
            ("drop", Tx.status_shortcuts.Text, Tx.drop.Text),
            ("swap", Tx.status_shortcuts.Text, Tx.swap_hands.Text),
            ("doll", Tx.status_icons.Text, Tx.health_doll.Text),
            ("health", Tx.status_icons.Text, Tx.health.Text),
            ("mood", Tx.status_icons.Text, Tx.mood.Text),
            ("stamina", Tx.status_icons.Text, Tx.stamina.Text),
        });
        return icons.AsReadOnly();
    }

    public int IconPercent(string id) => id != null && _icons.TryGetValue(id, out int value) ? value : 100;

    public void SetIconPercent(string id, int percent) => TrySetIcon(id, percent);

    private bool TrySetIcon(string id, int percent)
    {
        if (percent is not (75 or 100 or 125) || !Icons.Any(icon => icon.Id == id))
            return false;
        if (percent == 100)
            _icons.Remove(id);
        else
            _icons[id] = percent;
        return true;
    }

    public void Reset()
    {
        Overall = Actions = Inventory = Minimap = Chat = MenuText = HudLabels = 100;
        _icons.Clear();
        _legacy = false;
        _calibrated = true;
        _resetAdvanced?.Invoke();
    }

    internal void AppendTo(StringBuilder sb)
    {
        sb.Append(Legacy ? "sizes.legacy=true\n" : "sizes.legacy=false\n");
        if (!Legacy)
            sb.Append(Calibrated ? "sizes.calibrated=true\n" : "sizes.calibrated=false\n");
        Write("overall", Overall);
        Write("actions", Actions);
        Write("inventory", Inventory);
        Write("minimap", Minimap);
        Write("chat", Chat);
        Write("menu_text", MenuText);
        Write("hud_labels", HudLabels);
        foreach (var icon in Icons)
            if (_icons.TryGetValue(icon.Id, out int percent))
                Write("icon." + icon.Id, percent);

        void Write(string name, int percent)
        {
            if (percent != 100)
                sb.Append("sizes.").Append(name).Append('=').Append(percent.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }
    }

    internal bool TrySet(string name, string value, out string problem)
    {
        problem = null;
        if (name == "legacy")
            return PlayOptions.TryBool(value, v => _legacy = v, out problem);
        if (name == "calibrated")
            return PlayOptions.TryBool(value, v => _calibrated = v, out problem);
        bool number = int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int percent);
        if (name.StartsWith("icon.", StringComparison.Ordinal))
        {
            // DV1094: accept old belt cell sizes without adding them to the editor or the next save.
            if (name.Length == 7 && name[5] == 'b' && name[6] is >= '0' and <= '6')
                return true;
            if (number && TrySetIcon(name[5..], percent))
                return true;
            problem = "expected a known HUD icon and 75, 100 or 125";
            return false;
        }
        int min = name == "menu_text" ? MinMenu : Minimum;
        int max = name switch
        {
            "overall" => MaxOverall,
            "chat" => MaxChat,
            "menu_text" => MaxMenu,
            "hud_labels" => MaxLabels,
            _ => MaxFine,
        };
        if (!number || percent != Snap(percent, max, min))
        {
            problem = $"expected {min} to {max} in steps of {Step}";
            return false;
        }
        switch (name)
        {
            case "overall": Overall = percent; return true;
            case "actions": Actions = percent; return true;
            case "inventory": Inventory = percent; return true;
            case "minimap": Minimap = percent; return true;
            case "chat": Chat = percent; return true;
            case "menu_text": MenuText = percent; return true;
            case "hud_labels": HudLabels = percent; return true;
            default:
                problem = "unknown HUD size";
                return false;
        }
    }
}
