using Godot;
using Anomaly.Client.Shared;

namespace Anomaly.Client.Hud;

/// <summary>
/// ui-overhaul.md section 10: the slot keys' scroll strip under the crosshair while a slot key is held on a storage (<see cref="SlotKeys"/>): one row
/// of the bottom bar's own cells (tg's slot picture, the item in the cell's picture square, <see cref="LiveHudView.DrawCellOn"/>), the highlighted one
/// with the rim a drag over a cell gets, and a small line under the row with the highlighted item's name ("empty" or "Locked" where nothing can
/// be drawn). No panel round it. It only draws; <see cref="HudLayer"/> fills it each frame.
/// </summary>
public partial class SlotStripView : Control
{
    private readonly List<LiveHudView.CellScene> _cells = new();
    private readonly StyleBoxFlat _frame = new() { DrawCenter = false };
    private string _label;
    private Vector2 _labelAt;
    private float _unit;
    private int _labelPercent;
    private bool _shown;

    public SlotStripView()
    {
        TextureFilter = TextureFilterEnum.Nearest; // HUD text is drawn 1:1 (MenuStyle): its pixel faces' whole-step scaling stays sharp
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    /// <summary>The strip this frame: its cells (each drawn as a bar cell), the label and where its middle top stands, at <paramref name="unit"/>.</summary>
    public void Show(IReadOnlyList<LiveHudView.CellScene> cells, string label, Vector2 labelAt, float unit, int labelPercent)
    {
        _cells.Clear();
        _cells.AddRange(cells);
        (_label, _labelAt, _unit, _shown) = (label, labelAt, unit, true);
        _labelPercent = labelPercent;
        QueueRedraw();
    }

    /// <summary>No strip.</summary>
    public void HideStrip()
    {
        if (!_shown)
            return;
        _shown = false;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!_shown)
            return;
        Font font = MenuStyle.FontOf(FontRole.Hotbar);
        foreach (LiveHudView.CellScene cell in _cells)
            LiveHudView.DrawCellOn(this, font, cell, _unit, _frame, _labelPercent);
        if (string.IsNullOrEmpty(_label))
            return;
        int outline = Math.Max(1, (int)Math.Round(2f * _unit));
        int size = LiveHudView.HeadingFont(font, UiTokens.PromptFont * _unit * UiTokens.HintShare, _labelPercent, Size.Y - _labelAt.Y - outline);
        float Measure(string value) => font.GetStringSize(value, HorizontalAlignment.Left, -1, size).X;
        float room = 2 * (Math.Min(_labelAt.X, Size.X - _labelAt.X) - outline);
        string shown = Loc.T(_label);
        string label = _labelPercent != 100 && Measure(shown) > room ? LiveHud.HintName(shown, room, Measure) : shown;
        if (string.IsNullOrEmpty(label))
            return;
        float width = Measure(label);
        var at = new Vector2(_labelAt.X - width / 2f, _labelAt.Y + font.GetAscent(size));
        MenuStyle.DrawOutline(this, font, at, label, HorizontalAlignment.Left, -1, size, outline, new Color(0f, 0f, 0f, 0.8f));
        DrawString(font, at, label, HorizontalAlignment.Left, -1, size, ChatLines.Rgba(UiTokens.LocalText));
    }
}
