using Godot;
using Anomaly.Client.Shared;
using Anomaly.Protocol;

namespace Anomaly.Client.Hud;

/// <summary>
/// DEVIATION(DV1765): the first-person view through what is worn over the eyes: each worn thing's picture (<see cref="VisorLooks"/>) over the 3D
/// view and the screen effects, under the HUD, sliding or fading on and off.
/// </summary>
public partial class VisorOverlay : Control
{
    public const string LooksPath = "res://assets/visor_looks.json", PicturesFolder = "res://assets/ui/visors/";

    // a picture narrower than this is pixel art, drawn with hard pixels
    private const int PixelArtBelow = 1280;

    private readonly VisorView _view = new();
    private readonly VisorSway _sway = new();
    private bool _sways;
    private readonly Dictionary<string, Texture2D> _pictures = new();
    private VisorLooks _looks;
    private Rect2 _area;

    /// <summary>The compass's light (<see cref="VisorView.Compass"/>).</summary>
    public Color Compass => _view.Compass is var (r, g, b, a) ? new Color(r, g, b, a) : default;

    /// <summary>How much higher the held things are, in screen heights (<see cref="VisorView.Hands"/>).</summary>
    public float Hands => Visible ? _view.Hands : 0f;

    public override void _Ready()
    {
        Name = "Visor";
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.Linear;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var errors = new List<string>();
        _looks = VisorLooks.Parse(FileAccess.FileExists(LooksPath) ? FileAccess.GetFileAsString(LooksPath) : null, errors);
        // loaded here, so that the first helmet put on does not wait for its picture
        foreach (string name in _looks.Pictures)
        {
            if (ResourceLoader.Exists(PicturesFolder + name))
            {
                var picture = GD.Load<Texture2D>(PicturesFolder + name);
                _pictures[name] = picture.GetWidth() < PixelArtBelow ? new CanvasTexture { DiffuseTexture = picture, TextureFilter = TextureFilterEnum.Nearest } : picture;
            }
            else
                errors.Add($"there is no picture '{name}' in assets/ui/visors");
        }
        foreach (string error in errors)
            GD.PrintErr($"[anomaly] visor_looks.json: {error}");
    }

    /// <summary>Each frame, also while the view is not the eyes' (<paramref name="throughEyes"/>), so that a visor is in its place when it is again.
    /// <paramref name="area"/>: the part of the screen the visor is fitted to, the crosshair in its middle; <paramref name="sways"/>: the visor
    /// lags behind the view's turns (<paramref name="yaw"/>, <paramref name="pitch"/>).</summary>
    public void Update(ReplicaWorld replica, bool throughEyes, Rect2 area, float yaw, float pitch, bool sways, float strength, float delta)
    {
        (_area, _sways) = (area, sways);
        _sway.Update(yaw, pitch, delta);
        _view.Update(replica, _looks, delta);
        Visible = throughEyes && strength > 0f;
        Modulate = new Color(1f, 1f, 1f, strength);
        if (Visible)
            QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 sway = _sways ? new Vector2(_sway.X, _sway.Y) : Vector2.Zero;
        for (int i = _view.Outermost; i < _view.Slots.Length; i++)
        {
            VisorView.Slot slot = _view.Slots[i];
            if (slot.Shown <= 0f || slot.Look?.Picture is not string name || !_pictures.TryGetValue(name, out Texture2D picture))
                continue;
            // a picture as large as the view has nothing beyond its edges to show
            Vector2 shift = (slot.Look.Size > 1f ? sway : Vector2.Zero) + new Vector2(0f, slot.Offset);
            Vector2 size = _area.Size * slot.Look.Size;
            DrawTextureRect(picture, new Rect2(_area.GetCenter() - size / 2f + shift * _area.Size.Y, size), false, new Color(1f, 1f, 1f, slot.Alpha));
        }
    }
}
