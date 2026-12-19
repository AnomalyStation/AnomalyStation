using System.Linq;
using Godot;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;

namespace Anomaly.Client.Hud;

/// <summary>
/// DEVIATION(DV1723): tg's data HUD images (health, status, job, implants, antagonist icons) drawn on the screen over their hosts: each host's
/// images together in tg's arrangement in its icon square, the square's middle over the host's drawn top and the lowest image just above it
/// (<see cref="DataHudPlacement"/>), shrinking with distance between the screen limits. Being UI, no light, shadow or ceiling touches them;
/// <see cref="EntityLayer.DataHuds"/> says which are shown.
/// </summary>
public sealed partial class DataHudView : Control
{
    private readonly Dictionary<long, List<DataHudPiece>> _byHost = new();
    private readonly List<long> _hosts = new();
    private readonly Dictionary<Raster, ImageTexture> _textures = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Raster> _used = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<long, float> _heights = new();

    /// <summary>The HUD's scale option.</summary>
    public float HudScale { get; set; } = 1f;

    public override void _Ready()
    {
        Name = "DataHud";
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.Nearest;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    /// <summary>How far a host's HUD reaches up from its anchor, screen pixels (0 without one): its runechat starts over it.</summary>
    public float HeightOver(long host) => _heights.TryGetValue(host, out float height) ? height : 0f;

    /// <summary>Per frame: the HUDs <paramref name="entities"/> found shown, placed as <paramref name="camera"/> sees them.</summary>
    public void Update(Camera3D camera, EntityLayer entities)
    {
        foreach (List<DataHudPiece> list in _byHost.Values)
            list.Clear();
        _hosts.Clear();
        _heights.Clear();
        _draws.Clear();
        _used.Clear();
        if (camera != null && entities != null)
        {
            foreach (DataHudPiece piece in entities.DataHuds)
            {
                if (!_byHost.TryGetValue(piece.Host, out List<DataHudPiece> list))
                    _byHost[piece.Host] = list = new List<DataHudPiece>();
                if (list.Count == 0)
                    _hosts.Add(piece.Host);
                list.Add(piece);
            }
            foreach (long host in _hosts)
                Place(camera, _byHost[host]);
        }
        // an animated image composes a new picture as it plays: the textures of pictures no longer shown are let go
        if (_textures.Count > _used.Count)
        {
            foreach (Raster old in _textures.Keys.Where(r => !_used.Contains(r)).ToList())
                _textures.Remove(old);
        }
        QueueRedraw();
    }

    private readonly List<(Texture2D Texture, Rect2 Rect)> _draws = new();

    private void Place(Camera3D camera, List<DataHudPiece> pieces)
    {
        var point = new Vector3(pieces[0].Anchor.X, pieces[0].Anchor.Y, pieces[0].Anchor.Z);
        if (camera.IsPositionBehind(point))
            return;
        Vector2 anchor = camera.UnprojectPosition(point);
        float scale = DataHudPlacement.Scale(camera.UnprojectPosition(point + camera.GlobalBasis.Y).DistanceTo(anchor), Size.Y, HudScale);
        int bottom = int.MinValue, top = int.MaxValue;
        foreach (DataHudPiece piece in pieces)
        {
            bottom = Math.Max(bottom, piece.Bottom);
            top = Math.Min(top, piece.Top);
        }
        foreach (DataHudPiece piece in pieces)
        {
            (float x, float y) = DataHudPlacement.TopLeft(piece, bottom, anchor.X, anchor.Y, scale);
            _draws.Add((TextureOf(piece.Image), new Rect2(x, y, piece.Image.Width * scale, piece.Image.Height * scale)));
        }
        _heights[pieces[0].Host] = DataHudPlacement.Height(top, bottom, scale);
    }

    private ImageTexture TextureOf(Raster image)
    {
        _used.Add(image);
        if (!_textures.TryGetValue(image, out ImageTexture texture))
            _textures[image] = texture = ImageTexture.CreateFromImage(AppearanceTextures.ToImage(image));
        return texture;
    }

    public override void _Draw()
    {
        foreach ((Texture2D texture, Rect2 rect) in _draws)
            DrawTextureRect(texture, rect, false);
    }
}
