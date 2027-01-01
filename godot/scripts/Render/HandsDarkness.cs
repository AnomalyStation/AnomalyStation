using Godot;

namespace Anomaly.Client.Render;

/// <summary>
/// tg's darkening of the view (a welding mask's tint) drawn half as strong over the things in the own hands, so that they stay
/// readable. A picture each, filling the view (hands_darkness.gdshader).
/// </summary>
public partial class HandsDarkness : Node3D
{
    private readonly List<ShaderMaterial> _materials = new();
    private int _used;

    /// <summary>One frame's pictures follow.</summary>
    public void Begin() => _used = 0;

    /// <summary>Darkens the view by a picture's alpha; <paramref name="place"/> in shares of the screen.</summary>
    public void Add(Texture2D picture, Rect2 place, float strength)
    {
        if (_used == _materials.Count)
        {
            var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/hands_darkness.gdshader"), RenderPriority = (int)Material.RenderPriorityMax - 2 };
            var over = (ShaderMaterial)material.Duplicate(); // the part over the held things, after their glow
            over.RenderPriority = (int)Material.RenderPriorityMax;
            over.SetShaderParameter("over_hands", true);
            material.NextPass = over;
            _materials.Add(material);
            AddChild(new MeshInstance3D
            {
                Layers = TargetFocus.Layer, // the main view's alone
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Mesh = new QuadMesh { Size = new Vector2(2f, 2f) },
                MaterialOverride = material,
                CustomAabb = new Aabb(new Vector3(-1e5f, -1e5f, -1e5f), new Vector3(2e5f, 2e5f, 2e5f)), // placed by its shader: never culled
            });
        }
        ShaderMaterial behind = _materials[_used++];
        foreach (ShaderMaterial part in new[] { behind, (ShaderMaterial)behind.NextPass })
        {
            part.SetShaderParameter("picture", picture);
            part.SetShaderParameter("place", new Vector4(place.Position.X, place.Position.Y, place.Size.X, place.Size.Y));
            part.SetShaderParameter("strength", strength);
        }
    }

    /// <summary>The pictures left from the last frame are hidden.</summary>
    public void End()
    {
        for (int i = 0; i < _materials.Count; i++)
            GetChild<MeshInstance3D>(i).Visible = i < _used;
    }
}
