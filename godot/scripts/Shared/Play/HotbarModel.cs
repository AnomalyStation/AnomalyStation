using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>DEVIATION(DV693): expose only held names and the human HUD flag, even from a historical feed.</summary>
public sealed class HotbarModel
{
    /// <summary>The own mob has the bar (a human, tg's human HUD).</summary>
    public bool Bar { get; private set; }

    public bool BeltWorn => false;
    public bool SlotKeys => true;
    public IReadOnlyList<HotbarCell> Cells => HotbarMessage.None.Cells;

    /// <summary>The name of the item in the left hand, null when it is empty.</summary>
    public string LeftHand { get; private set; }

    /// <summary>The name of the item in the right hand, null when it is empty.</summary>
    public string RightHand { get; private set; }

    // Retain the read API for older views, without exposing any cells or refusal flashes.
    public int RefusedCell => 0;
    public double RefusedAt => double.NegativeInfinity;
    public HotbarCellState StateOf(int cell) => HotbarCellState.Empty;

    public void Apply(HotbarMessage message, int refusals, int refusedCell, double now)
    {
        message ??= HotbarMessage.BeforeFirst;
        Bar = message.Bar;
        LeftHand = message.LeftHand;
        RightHand = message.RightHand;
    }

    /// <summary>The cell (1 to 10) a hotbar key presses, 0 for any other action.</summary>
    public static int CellOf(PlayAction action) => action is >= PlayAction.Hotbar1 and <= PlayAction.Hotbar10 ? action - PlayAction.Hotbar1 + 1 : 0;
}
