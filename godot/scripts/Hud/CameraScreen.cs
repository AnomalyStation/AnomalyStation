using Anomaly.Client.Hud.Tgui;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Maptext;
using Anomaly.Client.Shared.Tgui;
using Anomaly.Protocol;
using Godot;
using Tx = Anomaly.Client.Texts.client_Hud_CameraScreen;

namespace Anomaly.Client.Hud;

/// <summary>
/// DEVIATION(DV1737): the monitor of every camera window (the consoles', the telescreens', the AI's): it turns the lens
/// (<see cref="CameraLook"/>), draws the picture at a tape's rate and look, lights the dark by night vision and puts the stick, the
/// buttons, the camera's name and the round's clock over it. A swipe over the picture drags it, which turns the lens too.
/// </summary>
internal sealed class CameraScreen
{
    private const double FrameSeconds = 1.0 / 18, TurnSeconds = 1.0 / 40, BurstSeconds = 0.45;
    private const float PictureLines = 480f, FogStart = 16f, FogEnd = CameraViewPose.DrawnReach * TileSpace.TileSize - 2f;

    private const float Fov = 70f, SwipeStart = 4f; // pixels the pointer goes before a press is a swipe and not a click
    private const float PanelHeight = 410f; // the picture's height at which the stick and the buttons have their own size, the console window's first

    private static Shader _shader;
    private static readonly Queue<CameraScreen> Waiting = new();
    private static double _nextTurn;
    private ulong _asked;

    /// <summary>The frame a monitor's picture lies in: 4 by 3 whatever the window's shape, so no window shows more than another.</summary>
    internal static AspectRatioContainer Framed(Control view)
    {
        var frame = new AspectRatioContainer
        {
            Ratio = 4f / 3f, AlignmentVertical = AspectRatioContainer.AlignmentMode.Begin, MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        frame.AddChild(view);
        return frame;
    }

    private readonly SubViewportContainer _view;
    private readonly SubViewport _viewport;
    private readonly Camera3D _camera;
    private readonly ShaderMaterial _tape;
    private readonly Godot.Environment _air = new()
    {
        ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
        AmbientLightColor = Colors.White,
        FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth, FogLightColor = Colors.Black, FogDensity = 1f, FogSkyAffect = 0f, FogSunScatter = 0f,
        FogDepthCurve = 1f, FogDepthBegin = FogStart, FogDepthEnd = FogEnd,
    };
    private readonly OmniLight3D _lens = new() { OmniRange = 26f, OmniAttenuation = 0.8f, LightEnergy = 1.6f, LightSpecular = 0f, Visible = false };
    private readonly Label _name, _clock;
    private readonly HBoxContainer _panel = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly CameraStick _stick = new();
    private readonly Dictionary<long, CameraLook> _looks = new(); // each camera of the window as it was left, a lock with it
    private Button _lock, _night;
    private CameraLook _look;
    private long _camId = -1;
    private double _due, _burst;
    private Vector2 _drawnSize;
    private bool _live;
    private Vector2? _swipeAt;

    /// <summary>The last press on the picture was a swipe, so its release is no click.</summary>
    internal bool Swiped { get; private set; }

    internal CameraScreen(SubViewportContainer view, SubViewport viewport, Camera3D camera, ColorRect blank)
    {
        (_view, _viewport, _camera) = (view, viewport, camera);
        _shader ??= GD.Load<Shader>("res://shaders/camera_screen.gdshader");
        float seed = GD.Randf();
        _tape = new ShaderMaterial { Shader = _shader };
        _tape.SetShaderParameter("seed", seed);
        _view.Material = _tape;
        if (_view.MouseFilter == Control.MouseFilterEnum.Ignore)
            _view.MouseFilter = Control.MouseFilterEnum.Pass;
        _view.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
                (_swipeAt, Swiped) = (_view.GetGlobalMousePosition(), false);
        };
        var noise = new ShaderMaterial { Shader = _shader };
        noise.SetShaderParameter("seed", seed);
        noise.SetShaderParameter("signal", 0f);
        blank.Material = noise;
        _camera.AddChild(_lens);
        _viewport.Msaa3D = Viewport.Msaa.Msaa2X;
        _due = GD.Randf() * FrameSeconds; // several windows do not draw in the same frame
        _name = Caption(Control.LayoutPreset.TopLeft, HorizontalAlignment.Left);
        _clock = Caption(Control.LayoutPreset.TopRight, HorizontalAlignment.Right);
        BuildPanel();
    }

    /// <summary>
    /// Advances the monitor one frame. <paramref name="draw"/> readies the feed's world and is asked only for a frame that is drawn; false
    /// shows the noise. Returns whether there is a picture.
    /// </summary>
    internal bool Show(long camera, string name, (float X, float Y, float Z, float Yaw, float Pitch) rest, CameraFeed feed, Func<bool> draw, long tick, double delta)
    {
        if (camera != _camId)
        {
            _camId = camera;
            if (!_looks.TryGetValue(camera, out _look))
                _looks[camera] = _look = new CameraLook(Mathf.RadToDeg(rest.Pitch));
            (_due, _burst) = (0, BurstSeconds);
            Mark();
        }
        _look.Steer(_stick.Value.X, -_stick.Value.Y);
        Swipe();
        _look.Advance(delta);
        _burst = Math.Max(0, _burst - delta);
        _due -= delta;
        Vector2 size = _view.Size;
        if (size != _drawnSize)
            _due = 0;
        if (_due <= 0 && MyTurn())
        {
            _due = FrameSeconds;
            _drawnSize = size;
            _live = draw();
            if (_live)
                Draw(rest, feed, size);
        }
        if (!_live)
            return false;
        _panel.Visible = _name.Visible = _clock.Visible = true;
        // the same part of the picture in a window of any size, and faint until the pointer comes
        _panel.Scale = Vector2.One * (size.Y / PanelHeight);
        _panel.PivotOffset = _panel.Size;
        _panel.Modulate = new Color(1f, 1f, 1f, new Rect2(Vector2.Zero, size).HasPoint(_view.GetLocalMousePosition()) ? 1f : 0.7f);
        bool night = _look.Night.On;
        _look.Night.Advance(feed.Light, delta);
        if (night != _look.Night.On)
            Mark();
        _tape.SetShaderParameter("burst", (float)(_burst / BurstSeconds));
        _name.Text = name;
        long seconds = tick / 20;
        _clock.Text = $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}";
        return true;
    }

    /// <summary>No picture: the noise alone.</summary>
    internal void Hide()
    {
        _panel.Visible = _name.Visible = _clock.Visible = false;
        _viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
    }

    // The picture goes with the pointer. Read each frame, not from motion events: a window's rebuild takes the view out of the tree and
    // the events of a held button with it.
    private void Swipe()
    {
        if (_swipeAt is not Vector2 from)
            return;
        if (!Input.IsMouseButtonPressed(MouseButton.Left))
        {
            _swipeAt = null;
            return;
        }
        Vector2 at = _view.GetGlobalMousePosition(), moved = at - from;
        if (!Swiped && moved.Length() < SwipeStart)
            return;
        (_swipeAt, Swiped) = (at, true);
        float degrees = Fov / Math.Max(1f, _view.GetGlobalRect().Size.Y);
        _look.Turn(-moved.X * degrees, moved.Y * degrees);
    }

    // The monitors take turns, the one that waits the longest first, never two in a frame: many open windows get slower, the game does not.
    private bool MyTurn()
    {
        ulong frame = Engine.GetProcessFrames();
        _asked = frame;
        if (!Waiting.Contains(this))
            Waiting.Enqueue(this);
        while (Waiting.Peek()._asked + 1 < frame) // closed since it asked
            Waiting.Dequeue();
        double now = Time.GetTicksMsec() / 1000.0;
        if (now < _nextTurn || Waiting.Peek() != this)
            return false;
        Waiting.Dequeue();
        _nextTurn = now + TurnSeconds;
        return true;
    }

    private void Draw((float X, float Y, float Z, float Yaw, float Pitch) rest, CameraFeed feed, Vector2 size)
    {
        int shrink = Math.Max(1, Mathf.RoundToInt(size.Y / PictureLines));
        if (_view.StretchShrink != shrink)
            _view.StretchShrink = shrink;
        _tape.SetShaderParameter("lines", Math.Clamp(MathF.Floor(size.Y / 3f), 40f, PictureLines / 2f));
        _tape.SetShaderParameter("night", _look.Night.On ? 1f : 0f);
        if (Quality.Environment is { } sky)
        {
            _air.BackgroundMode = sky.BackgroundMode;
            _air.BackgroundColor = sky.BackgroundColor;
            if (_air.Sky != sky.Sky)
                _air.Sky = sky.Sky;
        }
        _air.AmbientLightSource = _look.Night.On ? Godot.Environment.AmbientSource.Color : Godot.Environment.AmbientSource.Disabled;
        _air.AmbientLightEnergy = 0.12f;
        _lens.Visible = _look.Night.On;
        _camera.Environment = _air;
        _camera.Projection = Camera3D.ProjectionType.Perspective;
        _camera.Fov = Fov;
        _camera.Far = FogEnd + 4f;
        _camera.Position = new Vector3(rest.X, rest.Y, rest.Z);
        _camera.Rotation = new Vector3(rest.Pitch + Mathf.DegToRad(_look.Pitch), rest.Yaw - Mathf.DegToRad(_look.Yaw), 0f);
        if (!_camera.Current)
            _camera.MakeCurrent();
        _viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }

    private Label Caption(Control.LayoutPreset corner, HorizontalAlignment side)
    {
        var label = new Label { HorizontalAlignment = side, MouseFilter = Control.MouseFilterEnum.Ignore, ClipText = side == HorizontalAlignment.Left, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        label.AddThemeFontOverride("font", Maptext.MaptextRenderer.Shared.Fonts.Get(MaptextFont.VcrOsdMono, false, false));
        label.AddThemeFontSizeOverride("font_size", 16);
        label.AddThemeColorOverride("font_color", new Color(0.92f, 0.95f, 0.92f, 0.85f));
        label.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.7f));
        _view.AddChild(label);
        label.SetAnchorsAndOffsetsPreset(side == HorizontalAlignment.Left ? Control.LayoutPreset.TopWide : corner);
        (label.OffsetLeft, label.OffsetTop) = (side == HorizontalAlignment.Left ? 14f : -100f, 10f);
        label.OffsetRight = side == HorizontalAlignment.Left ? -106f : -14f;
        return label;
    }

    // The stick, and to its right the centre button, the night vision and the lock.
    private void BuildPanel()
    {
        var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.End, MouseFilter = Control.MouseFilterEnum.Ignore };
        Button centre = Key("crosshairs", Tx.centre_the_camera.Text, false);
        centre.Pressed += () => _look?.Centre();
        column.AddChild(centre);
        _panel.AddThemeConstantOverride("separation", 6);
        _panel.AddChild(_stick);
        _panel.AddChild(column);
        _view.AddChild(_panel);
        _panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
        (_panel.GrowHorizontal, _panel.GrowVertical) = (Control.GrowDirection.Begin, Control.GrowDirection.Begin);
        (_panel.OffsetLeft, _panel.OffsetRight, _panel.OffsetTop, _panel.OffsetBottom) = (-12f, -12f, -12f, -12f);
        Mark();
    }

    // The two switches again, lit as they stand.
    private void Mark()
    {
        Node column = _panel.GetChild(1);
        _lock?.QueueFree();
        _night?.QueueFree();
        bool locked = _look?.Locked == true;
        _night = Key("moon", Tx.night_vision.Text, _look?.Night.On == true);
        _night.Pressed += () => { _look?.Night.Toggle(); Mark(); };
        _lock = Key(locked ? "lock" : "lock-open", locked ? Tx.let_the_camera_sweep_again.Text : Tx.lock_the_camera_where_it_looks.Text, locked);
        _lock.Pressed += () => { _look?.ToggleLock(); Mark(); };
        column.AddChild(_night);
        column.AddChild(_lock);
    }

    private static Button Key(string icon, string tip, bool on)
        => (Button)TguiRender.Build(new UiNode(UiKind.Button) { Icon = icon, Tooltip = tip, Selected = on, Width = "48px", Height = "48px", FontSize = "24px" }, new TguiRenderEnv());
}
