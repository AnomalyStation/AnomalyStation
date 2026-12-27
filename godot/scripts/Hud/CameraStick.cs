using Anomaly.Client.Hud.Tgui;
using Godot;
using Tx = Anomaly.Client.Texts.client_Hud_CameraStick;

namespace Anomaly.Client.Hud;

/// <summary>The round stick of a camera's monitor (<see cref="CameraScreen"/>): the knob goes with the pointer while it is held and springs back.</summary>
internal sealed partial class CameraStick : Control
{
    private const float Side = 148f, Knob = 26f, Reach = Side / 2f - Knob - 4f;

    private bool _held;

    /// <summary>Where the knob is pushed, 1 long at the rim, down positive; zero when let go.</summary>
    internal Vector2 Value { get; private set; }

    public CameraStick()
    {
        CustomMinimumSize = new Vector2(Side, Side);
        SizeFlagsVertical = SizeFlags.ShrinkEnd;
        TooltipText = Tx.turn_the_camera.Text;
    }

    public override bool _HasPoint(Vector2 point) => point.DistanceTo(Size / 2f) <= Side / 2f;

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            _held = true;
    }

    // The button is read each frame: a window's rebuild takes the stick out of the tree, and its release event would be lost.
    public override void _Process(double delta)
    {
        _held &= IsVisibleInTree() && Input.IsMouseButtonPressed(MouseButton.Left);
        Vector2 value = _held ? ((GetLocalMousePosition() - Size / 2f) / Reach).LimitLength() : Vector2.Zero;
        if (value == Value)
            return;
        Value = value;
        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 middle = Size / 2f;
        Color key = TguiTheme.ButtonDefault;
        DrawCircle(middle, Side / 2f - 1f, new Color(0f, 0f, 0f, 0.45f), true, -1f, true);
        DrawArc(middle, Side / 2f - 2f, 0f, Mathf.Tau, 64, key, 2f, true);
        Vector2 knob = middle + Value * Reach;
        DrawCircle(knob, Knob, _held ? key.Lightened(0.2f) : key, true, -1f, true);
        DrawArc(knob, Knob, 0f, Mathf.Tau, 48, new Color(1f, 1f, 1f, 0.6f), 1.5f, true);
    }
}
