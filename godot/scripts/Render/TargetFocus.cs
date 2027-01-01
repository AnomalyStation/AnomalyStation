using Anomaly.Client.Hud;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Protocol;
using Godot;
using I18n = Anomaly.Core.DmShim.I18n;

namespace Anomaly.Client.Render;

/// <summary>DV1105. Depth-tested copies of the currently drawn mesh, never a pick box or a second world view.</summary>
internal sealed class TargetFocus
{
    // Reserved for local feedback. Mirrors, photos and secondary views exclude this layer.
    internal const uint Layer = 1u << 19;

    private readonly Node3D _scene;
    private readonly Crosshair _crosshair;
    private readonly Label _part;
    private MeshInstance3D _sprite, _body;
    private ShaderMaterial _picture, _prop, _bodyInk;
    private readonly List<MultiMeshInstance3D> _pieces = new();
    private int _used;
    public bool Active { get; private set; }
    private Raster _mask;
    private byte[] _zones;
    private ImageTexture _zoneTexture;
    private bool _zonesChanged;
    private static readonly string[] AtlasParameters = { "atlas", "metrics", "atlas_size", "item_scale", "wall_height" };

    public TargetFocus(Node3D scene, Crosshair crosshair)
    {
        _scene = scene;
        _crosshair = crosshair;
        _part = new Label
        {
            Name = "AimedPart", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        _part.AddThemeColorOverride("font_color", new Color(1f, 0.77f, 0.72f));
        _part.AddThemeColorOverride("font_outline_color", Colors.Black);
        _part.AddThemeConstantOverride("outline_size", 5);
        crosshair.AddChild(_part);
    }

    public void Hide()
    {
        Active = false;
        if (_sprite != null)
            _sprite.Visible = false;
        if (_body != null)
            _body.Visible = false;
        _part.Visible = false;
        HideParts();
    }

    public void Show(PickShape shape, ClickTarget hover, EntityLayer entities, MapRenderer map, TargetInk ink)
    {
        Active = true;
        if (entities?.BodyPart(shape.EntityId, out Texture2D paint) is MeshInstance3D half)
        {
            Hide();
            Active = true;
            ShowBody(half, paint, ink);
            return;
        }
        if (_body != null)
            _body.Visible = false;
        if (shape.Surface == PickSurface.Billboard)
        {
            HideParts();
            if (entities == null || !entities.FocusPicture(shape, out Billboard picture, out MeshInstance3D source,
                    out BodyZoneMap zones, out Affine back) || !ShowPicture(shape, hover, picture, source, zones, back, ink))
                Hide();
            return;
        }

        if (_sprite != null)
            _sprite.Visible = false;
        _part.Visible = false;
        int previous = _used;
        _used = 0;
        map?.FocusProp(shape, this);
        if (_used > 0)
            SetInk(_prop, ink);
        for (int i = _used; i < previous; ++i)
            _pieces[i].Visible = false;
    }

    // DV1747: half of a golf cart's body, the mesh as it is drawn
    private void ShowBody(MeshInstance3D half, Texture2D paint, TargetInk ink)
    {
        if (_body == null)
        {
            _bodyInk = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/target_body.gdshader") };
            _body = new MeshInstance3D
            {
                Name = "TargetBody", MaterialOverride = _bodyInk, Layers = Layer, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            _scene.AddChild(_body);
        }
        _body.Mesh = half.Mesh;
        _body.GlobalTransform = half.GlobalTransform;
        _bodyInk.SetShaderParameter("picture", paint);
        SetInk(_bodyInk, ink);
        _body.Visible = half.IsVisibleInTree();
    }

    private static void SetInk(ShaderMaterial material, TargetInk ink)
    {
        material.SetShaderParameter("focus_hologram", ink.Hologram);
        material.SetShaderParameter("focus_outline", ink.Outline);
    }

    private void HideParts()
    {
        while (_used > 0)
            _pieces[--_used].Visible = false;
    }

    private bool ShowPicture(PickShape shape, ClickTarget hover, Billboard picture, MeshInstance3D source, BodyZoneMap zones, Affine back, TargetInk ink)
    {
        if (zones != null)
        {
            // A body's cached hit mask changes with the frame, direction, appearance or source image.
            if (!ReferenceEquals(_mask, shape.HitMask))
            {
                _zones = TargetFocusMask.Zones(shape, zones, back);
                _mask = shape.HitMask;
                _zonesChanged = true;
            }
            if (!TargetFocusMask.HasZone(shape, _zones, hover))
                return false;
        }
        if (ink.PartName != null && zones != null)
            ShowName(ink.PartName);
        else
            _part.Visible = false;

        // Label only. Keep the same live pixel checks without drawing or uploading a mask.
        if (!ink.Hologram && !ink.Outline)
        {
            if (_sprite != null)
                _sprite.Visible = false;
            return _part.Visible;
        }

        if (_sprite == null)
        {
            _picture = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/target_picture.gdshader") };
            _sprite = new MeshInstance3D
            {
                Name = "TargetPicture", MaterialOverride = _picture, Layers = Layer, Visible = false,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            _scene.AddChild(_sprite);
        }

        if (zones != null && _zonesChanged)
        {
            using var image = Image.CreateFromData(shape.Image.Width, shape.Image.Height, false, Image.Format.R8, _zones);
            if (_zoneTexture == null)
                _zoneTexture = ImageTexture.CreateFromImage(image);
            else if (_zoneTexture.GetWidth() == image.GetWidth() && _zoneTexture.GetHeight() == image.GetHeight())
                _zoneTexture.Update(image);
            else
                _zoneTexture.SetImage(image);
            _picture.SetShaderParameter("zone_map", _zoneTexture);
            _zonesChanged = false;
        }

        // Share the live quad or extruded silhouette with all its original UVs, including side walls.
        if (_sprite.Mesh != source.Mesh)
            _sprite.Mesh = source.Mesh;
        _sprite.GlobalTransform = source.GlobalTransform;
        SetInk(_picture, ink);
        _picture.SetShaderParameter("picture", picture.PictureTexture);
        _picture.SetShaderParameter("selected_zone", zones == null ? 0 : (int)hover.Aim);
        _picture.SetShaderParameter("face_eye", picture.FacesEye);
        _picture.SetShaderParameter("face_back", picture.FacesBack);
        _picture.SetShaderParameter("lie_flat", picture.LiesFlat);
        _picture.SetShaderParameter("flat_yaw", picture.FlatYaw);
        _picture.SetShaderParameter("depth_snap", source.GetInstanceShaderParameter("depth_snap"));
        _picture.SetShaderParameter("depth_rank", source.GetInstanceShaderParameter("depth_rank"));
        _picture.SetShaderParameter("volume", shape.SpriteDepth > 0);
        _picture.SetShaderParameter("blended", shape.SpriteBlended);
        _picture.SetShaderParameter("opacity", shape.SpriteOpacity);
        Affine t = shape.SpritePlacement;
        _picture.SetShaderParameter("affine", new Vector4((float)t.A, (float)t.B, (float)t.D, (float)t.E));
        _picture.SetShaderParameter("offset", new Vector2((float)t.C, (float)t.F));
        _sprite.Visible = true;
        return true;
    }

    private void ShowName(string name)
    {
        Vector2 view = _crosshair.GetViewportRect().Size;
        int pixels = Math.Clamp(Mathf.RoundToInt(18 * view.Y / 1080), 14, 36);
        if (_part.GetThemeFontSize("font_size") != pixels)
            _part.AddThemeFontSizeOverride("font_size", pixels);
        _part.Text = I18n.T(name);
        Vector2 size = _part.GetCombinedMinimumSize();
        _part.Size = size;
        // The crosshair already carries the dock's lens shift. Leave prompts to its right unobstructed.
        _part.Position = (view / 2 - new Vector2(size.X / 2, size.Y + _crosshair.Extent + 6)).Round();
        _part.Visible = true;
    }

    internal void UseAtlas(ShaderMaterial atlas)
    {
        _prop ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/target_prop.gdshader") };
        // A growing atlas can replace a texture even while this item stays under the crosshair.
        foreach (string key in AtlasParameters)
            _prop.SetShaderParameter(key, atlas.GetShaderParameter(key));
    }

    internal void AddPart(MultiMeshInstance3D source, PropInstance part)
    {
        // A single instance of the real batch mesh carries the same frame, door slide, tint and support transform.
        if (_used == _pieces.Count)
        {
            var node = new MultiMeshInstance3D
            {
                Name = "TargetProp", MaterialOverride = _prop, Layers = Layer, Visible = false,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Multimesh = new MultiMesh
                {
                    TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                    UseColors = true, UseCustomData = true, InstanceCount = 1,
                },
            };
            _scene.AddChild(node);
            _pieces.Add(node);
        }
        MultiMeshInstance3D copy = _pieces[_used++];
        MultiMesh multi = copy.Multimesh;
        if (multi.Mesh != source.Multimesh.Mesh)
            multi.Mesh = source.Multimesh.Mesh;
        copy.GlobalTransform = source.GlobalTransform;
        copy.VisibilityRangeEnd = source.VisibilityRangeEnd;
        copy.CustomAabb = multi.CustomAabb = source.CustomAabb;
        multi.SetInstanceTransform(0, part.Transform);
        multi.SetInstanceColor(0, part.Color);
        multi.SetInstanceCustomData(0, part.Custom);
        copy.Visible = true;
    }
}
