using Tx = Anomaly.Client.Texts.client_Shared_Play_HudSizeSelection;

namespace Anomaly.Client.Shared;

/// <summary>The Sizes page keeps its selection locally. Only applying a preset or resetting the page changes the saved sizes.</summary>
internal sealed class HudSizeSelection
{
    public const string All = "all", Custom = "custom";
    public const string Bottom = "Bottom row", Corner = "Corner controls", Status = "Status panel";

    // Keys identify sets, not button positions. Switching layouts changes the available buttons, never a set's members.
    public static IReadOnlyList<string> Areas { get; } = new[] { All, Tx.action_bar.Text, Bottom, Tx.wearables.Text, Tx.status_icons.Text, Corner, Status, "zone" };

    public static string AreaLabel(string area, HudOptions hud)
    {
        bool docked = hud.Layout == HudLayoutKind.Docked;
        bool left = docked && hud.BarSide == DockSide.Left;
        return area switch
        {
            All => Tx.all_icons.Text,
            "Action bar" => Tx.top_actions.Text,
            Bottom or "Wearables" => area,
            "Status icons" => docked ? null : Tx.right_vitals.Text,
            Corner => docked ? null : Tx.bottom_right.Text,
            Status => !docked ? null : left ? Tx.left_status_panel.Text : Tx.right_status_panel.Text,
            "zone" => !docked ? Tx.targeting.Text : left ? Tx.left_targeting.Text : Tx.right_targeting.Text,
            _ => null,
        };
    }

    /// <summary>An area, custom selection, group or single icon. Hidden icons are still adjustable.</summary>
    public string Scope { get; set; } = All;
    public bool CombineAreas { get; set; }

    private readonly HashSet<string> _chosen = new(StringComparer.Ordinal);

    public bool HasCustom => _chosen.Count != 0;
    public bool IsChosen(string id) => _chosen.Contains(id);

    public string Label(HudOptions hud)
    {
        if (Scope == Custom && _chosen.Count == 1)
            foreach (var icon in HudSizes.Icons)
                if (IsChosen(icon.Id))
                    return icon.Label;
        if (AreaLabel(Scope, hud) is string label)
            return label;
        return Scope switch
        {
            Custom => Tx.custom.Text,
            Corner => Tx.upstream_corner.Text,
            Status => Tx.docked_status_panel.Text,
            _ => Scope,
        };
    }

    public void SelectArea(string area)
    {
        if (!CombineAreas || area == All || Scope == All)
        {
            Scope = area;
            return;
        }
        var selected = new HashSet<string>(Targets(Scope));
        Choose(area, !selected.IsSupersetOf(Targets(area)));
    }

    /// <summary>Start with the current targets so the first checkbox edit keeps the rest of the selection.</summary>
    public void Choose(string key, bool selected)
    {
        if (Scope != Custom)
        {
            _chosen.Clear();
            _chosen.UnionWith(Targets(Scope));
            Scope = Custom;
        }
        if (selected)
            _chosen.UnionWith(Targets(key));
        else
            _chosen.ExceptWith(Targets(key));
    }

    public void ChooseAll(bool selected)
    {
        Scope = Custom;
        _chosen.Clear();
        if (selected)
            _chosen.UnionWith(Targets(All));
    }

    // The zone selector, floor and utilities share one scale outside the dock's Status panel.
    // Throw, Drop and Swap have no Upstream corner buttons. They remain in the full shortcuts group.
    public IEnumerable<string> Targets(string key)
    {
        foreach (var (id, group, _) in HudSizes.Icons)
        {
            bool included = key switch
            {
                All => true,
                Custom => IsChosen(id),
                Bottom => group is "Equipment" or "Hands",
                Corner => id is "combat" or "move" or "pull" or "rest" or "resist",
                Status => group is "Status icons" or "Status shortcuts" || id is "combat" or "move",
                _ => key == group || key == id,
            };
            if (included)
                yield return id;
        }
    }

    /// <summary>Zero targets disables the presets. A nonempty selection without a common percentage is mixed.</summary>
    public (int Count, int? Percent) Summary(HudSizes sizes)
    {
        int count = 0;
        int? common = null;
        foreach (string id in Targets(Scope))
        {
            int value = sizes.IconPercent(id);
            if (count == 0)
                common = value;
            else if (common != value)
                common = null;
            count++;
        }
        return (count, common);
    }

    public void Apply(HudSizes sizes, int percent)
    {
        foreach (string id in Targets(Scope))
            sizes.SetIconPercent(id, percent);
    }

    public void Reset(HudSizes sizes)
    {
        sizes.Reset();
        Scope = All;
        CombineAreas = false;
        _chosen.Clear();
    }
}
