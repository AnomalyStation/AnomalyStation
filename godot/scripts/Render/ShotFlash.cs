using Godot;
using Anomaly.Client.Shared;

namespace Anomaly.Client.Render;

// D176: a shot's flash in the world, once, where tg shows a muzzle or an impact effect: tg's firing effect (temp_visual/dir_setting/firing_effect,
// miscellaneous.dm:60-93) and a hitscan's muzzle (/obj/effect/projectile/muzzle) are a flame on the gun that fired, which moves with it, and a short light;
// an impact (temp_visual/impact_effect, /obj/effect/projectile/impact) a short light by HitBurst's burst. Both fade out and free themselves.

/// <summary>A short-lived flame or star and light (<see cref="ShotVisual.MaxLights"/> counts the light).</summary>
public partial class ShotFlash : Node3D
{
    private static ShaderMaterial _starMaterial, _flameMaterial, _heldMaterial;
    private static QuadMesh _quad;
    private static ArrayMesh _flameMesh;

    private MeshInstance3D _star;
    private Func<Transform3D?> _gun;
    private bool _flame;
    private OmniLight3D _light;
    private float _energy;
    private double _age;
    private double _life;

    /// <summary>
    /// A flash at <paramref name="at"/> (world space) under <paramref name="parent"/>: a star <paramref name="starMetres"/> across (0: none) and a light
    /// of <paramref name="lightMetres"/> range and <paramref name="lightEnergy"/> (0: none), in <paramref name="colour"/>, over <paramref name="life"/> seconds.
    /// </summary>
    public static ShotFlash Spawn(Node parent, Vector3 at, Color colour, float starMetres, float lightMetres, float lightEnergy, double life)
    {
        var flash = new ShotFlash { Name = "ShotFlash", _life = life, _energy = lightEnergy };
        if (starMetres > 0f)
        {
            _starMaterial ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/shot_star.gdshader") };
            flash._star = new MeshInstance3D
            {
                Mesh = _quad ??= new QuadMesh { Size = Vector2.One },
                MaterialOverride = _starMaterial,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Scale = new Vector3(starMetres, starMetres, 1f),
            };
            flash._star.SetInstanceShaderParameter("tint", colour);
            flash._star.SetInstanceShaderParameter("turn", (float)GD.RandRange(0.0, Math.PI / 2));
            flash.AddChild(flash._star);
        }
        flash.Lit(colour, lightMetres);
        parent.AddChild(flash);
        flash.GlobalPosition = at;
        return flash;
    }

    /// <summary>
    /// The flame of a gun that fires, <paramref name="metres"/> across in pixels of <paramref name="pixel"/> metres, with a light as <see cref="Spawn"/>'s. It stays at the end of the
    /// barrel for as long as it burns: <paramref name="gun"/> gives that place in the world and the barrel's way (-Z) every frame, null when the gun is gone.
    /// </summary>
    public static ShotFlash Flame(Node parent, Func<Transform3D?> gun, Color colour, float metres, float pixel, float lightMetres = 0f, float lightEnergy = 0f)
    {
        ShotFlash flash = Burning(colour, metres, pixel, _flameMaterial ??= FlameMaterial(false));
        (flash._gun, flash._energy) = (gun, lightEnergy);
        flash.Lit(colour, lightMetres);
        parent.AddChild(flash);
        if (gun() is Transform3D at)
            flash.GlobalTransform = at;
        return flash;
    }

    /// <summary>The same flame on the own gun in first person: a part of its node, at <paramref name="muzzle"/> in the space of its mesh, so it kicks, sways and turns with it.</summary>
    public static ShotFlash OnHeld(MeshInstance3D gun, Transform3D muzzle, Color colour, float metres, float pixel, float fov)
    {
        ShotFlash flash = Burning(colour, metres, pixel, _heldMaterial ??= FlameMaterial(true));
        _heldMaterial.SetShaderParameter("view_fov", fov);
        flash._star.Layers = gun.Layers;
        gun.AddChild(flash);
        flash.Transform = muzzle;
        return flash;
    }

    private static ShotFlash Burning(Color colour, float metres, float pixel, ShaderMaterial material)
    {
        var flash = new ShotFlash { Name = "MuzzleFlash", _life = ShotLook.FlashSeconds, _flame = true };
        flash._star = new MeshInstance3D
        {
            Mesh = _flameMesh ??= FlameMesh(),
            MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Scale = Vector3.One * metres,
        };
        flash._star.SetInstanceShaderParameter("tint", colour);
        flash._star.SetInstanceShaderParameter("seed", GD.Randf());
        flash._star.SetInstanceShaderParameter("cells", Mathf.Round(metres / pixel / 2f) * 2f);
        flash.AddChild(flash._star);
        return flash;
    }

    private static ShaderMaterial FlameMaterial(bool held)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/muzzle_flash.gdshader") };
        material.SetShaderParameter("held", held);
        return material;
    }

    // A star one metre across a little before the barrel's end, and the tongue ahead of it: two crossed planes 1.2 m long and half a metre wide (muzzle_flash.gdshader).
    private static ArrayMesh FlameMesh()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        void Quad(Vector3 corner, Vector3 u, Vector3 v, Vector2 uv, Vector2 size, float tongue)
        {
            foreach ((float a, float b) in new[] { (0f, 0f), (1f, 0f), (1f, 1f), (0f, 0f), (1f, 1f), (0f, 1f) })
            {
                tool.SetUV(uv + size * new Vector2(a, b));
                tool.SetUV2(new Vector2(tongue, 0f));
                tool.AddVertex(corner + u * a + v * b);
            }
        }
        Quad(new Vector3(-0.5f, -0.5f, -0.04f), Vector3.Right, Vector3.Up, -Vector2.One, Vector2.One * 2f, 0f);
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 across = new Vector3(side, 1f, 0f).Normalized() * 0.5f;
            Quad(-across / 2f, Vector3.Forward * 1.2f, across, new Vector2(0f, -1f), new Vector2(1f, 2f), 1f);
        }
        return tool.Commit();
    }

    private void Lit(Color colour, float metres)
    {
        if (metres <= 0f || _energy <= 0f || !ShotVisual.TakeLight())
            return;
        _light = new OmniLight3D
        {
            ShadowEnabled = false,
            LightSpecular = 0.2f,
            LightVolumetricFogEnergy = 0f,
            OmniRange = metres,
            LightEnergy = _energy,
            LightColor = colour,
        };
        AddChild(_light);
    }

    /// <summary>The flash in another colour (D285: the colour of the shot it fired, which came after it).</summary>
    public void Recolour(Color colour)
    {
        _star?.SetInstanceShaderParameter("tint", colour);
        if (_light != null)
            _light.LightColor = colour;
    }

    public override void _Process(double delta)
    {
        _age += delta;
        float f = ShotLook.Fade(_age, _life);
        if (f <= 0f)
        {
            QueueFree();
            return;
        }
        if (_gun?.Invoke() is Transform3D at)
            GlobalTransform = at;
        _star?.SetInstanceShaderParameter(_flame ? "age" : "strength", _flame ? (float)(_age / _life) : f);
        if (_light != null)
            _light.LightEnergy = _energy * f;
    }

    public override void _ExitTree()
    {
        if (_light != null)
            ShotVisual.GiveLight();
        _light = null;
    }
}
