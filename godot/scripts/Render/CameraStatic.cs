using System.IO;
using Godot;
using Anomaly.Client.Shared;
using Anomaly.Protocol;

namespace Anomaly.Client.Render;

// DEVIATION(DV386): the AI camera net's static. tg puts a static image (icons/effects/cameravis.dmi's animated state, SScameras'
// obscured_images) on every tile of the camera chunks around a camera eye that no camera sees, in the viewer's client.images, on the
// camera static plane over everything else. The server sends each chunk's obscured tiles as a mask (protocol version 78); the client
// fills each obscured tile, floor to ceiling, with a box showing the same animated static, so nothing on it can be seen from the eye's
// orbit. The boxes are rebuilt when the masks change.

/// <summary>The static over the tiles the own camera eye's cameras do not see (<see cref="ReplicaWorld.StaticChunks"/>).</summary>
public partial class CameraStatic : MultiMeshInstance3D
{
    private const string ShaderCode = @"
shader_type spatial;
render_mode unshaded, cull_back, depth_draw_opaque;
uniform sampler2D sheet : filter_nearest, repeat_disable;
uniform float tile_size = 2.0;
varying vec3 world_pos;
varying vec3 world_normal;
void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    world_normal = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}
void fragment() {
    vec3 n = abs(world_normal);
    vec2 p = n.y > 0.5 ? world_pos.xz : (n.x > 0.5 ? world_pos.zy : world_pos.xy);
    vec2 f = fract(p / tile_size);
    // cameravis.dmi's static: 7 frames of 32 x 32 in a 96 x 96 sheet, a tick (0.1 s) each, looping
    int frame = int(mod(floor(TIME * 10.0), 7.0));
    vec2 cell = vec2(float(frame % 3), float(frame / 3));
    vec4 c = texture(sheet, (cell + vec2(f.x, 1.0 - f.y)) / 3.0);
    ALBEDO = c.rgb;
}
";

    // DV386. The lens can orbit outside the supplied rectangle. A box around the lens would hide
    // covered rooms too. Test the visible surface instead, after the world and before the HUD.
    private const string GuardCode = @"
shader_type spatial;
render_mode unshaded, depth_draw_never, depth_test_disabled, cull_disabled, blend_mix, shadows_disabled, fog_disabled;
uniform sampler2D scene_depth : hint_depth_texture, filter_nearest, repeat_disable;
uniform sampler2D coverage : filter_nearest, repeat_disable;
uniform sampler2D sheet : filter_nearest, repeat_disable;
uniform ivec3 coverage_map; // the chunks each way and the levels the picture has, and the lowest of these
uniform vec2 cell_size;
uniform bool blind = true;
uniform bool inside_solid = false;

void vertex() {
    POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

bool covered(vec3 world) {
    ivec2 tile = ivec2(floor(vec2(world.x, -world.z) / cell_size.x)) + ivec2(1);
    int level = int(floor((world.y + 0.001) / cell_size.y));
    if (tile.x < 1 || tile.y < 1 || level < coverage_map.z || level >= coverage_map.z + coverage_map.y) {
        return false;
    }
    ivec2 chunk = tile / 8;
    ivec2 within = tile - max(chunk * 8, ivec2(1));
    chunk &= ivec2(coverage_map.x - 1);
    ivec2 at = ivec2(chunk.x * 8 + within.y, (level & (coverage_map.y - 1)) * coverage_map.x + chunk.y);
    int bits = int(round(texelFetch(coverage, at, 0).r * 255.0));
    return (bits & (1 << within.x)) != 0;
}

void fragment() {
    float depth = textureLod(scene_depth, SCREEN_UV, 0.0).r;
    if (!blind && depth > 0.0000001) {
        float ndc = OUTPUT_IS_SRGB ? depth * 2.0 - 1.0 : depth;
        vec4 view = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, ndc, 1.0);
        vec3 world = (INV_VIEW_MATRIX * vec4(view.xyz / view.w, 1.0)).xyz;
        // Nudge vertical faces into their own cell without pushing floor hits down a storey.
        world.xz += normalize(world - CAMERA_POSITION_WORLD).xz * 0.001;
        if (covered(world)) { discard; }
    }
    int frame = int(mod(floor(TIME * 10.0), 7.0));
    vec2 cell = vec2(float(frame % 3), float(frame / 3));
    ALBEDO = texture(sheet, (cell + fract(FRAGCOORD.xy / 64.0)) / 3.0).rgb;
    if (inside_solid) { ALBEDO *= 0.035; }
    ALPHA = 1.0;
}
";

    private MeshInstance3D _guard;
    private ShaderMaterial _guardMaterial;
    private Texture2D _sheet;
    private int _mainLevel;
    private ImageTexture _published;
    private Vector4 _publishedMap;

    // DV386. Static props and mobile pictures don't share the tile kit's material cache.
    // Publish only when the binding changes. Mask replacements update the same texture in place.
    private void Publish(ImageTexture coverage, Vector4 size)
    {
        if (coverage != _published)
        {
            RenderingServer.GlobalShaderParameterSet("anomaly_ai_coverage", coverage);
            _published = coverage;
        }
        if (size != _publishedMap)
        {
            RenderingServer.GlobalShaderParameterSet("anomaly_ai_map", size);
            _publishedMap = size;
        }
    }

    public override void _ExitTree() => Publish(null, Vector4.Zero);

    private ReplicaWorld _replica;
    private int _builtVersion = -1;
    private readonly MultiMesh _multi = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D };

    public override void _Ready()
    {
        var material = new ShaderMaterial { Shader = new Shader { Code = ShaderCode } };
        material.SetShaderParameter("tile_size", TileSpace.TileSize);
        _sheet = LoadSheet();
        if (_sheet != null)
            material.SetShaderParameter("sheet", _sheet);
        // a box a hair over the tile and the level, so a wall's faces do not fight the static's
        _multi.Mesh = new BoxMesh { Size = new Vector3(TileSpace.TileSize * 1.01f, TileSpace.LevelHeight * 1.01f, TileSpace.TileSize * 1.01f), Material = material };
        Multimesh = _multi;
        CastShadow = ShadowCastingSetting.Off;
    }

    internal void SetMainEye(int level, bool canSee, MapRenderer map, bool insideSolid = false)
    {
        if (level == 0 && _mainLevel == 0)
            return;
        bool enabled = level != 0;
        if (_mainLevel != level)
        {
            _mainLevel = level;
            Layers = enabled ? TargetFocus.Layer : 1u;
            _builtVersion = -1;
        }
        if (_guard == null)
        {
            _guardMaterial = new ShaderMaterial { Shader = new Shader { Code = GuardCode }, RenderPriority = MesonLayer.Priority };
            _guardMaterial.SetShaderParameter("cell_size", new Vector2(TileSpace.TileSize, TileSpace.LevelHeight));
            if (_sheet != null)
                _guardMaterial.SetShaderParameter("sheet", _sheet);
            _guard = new MeshInstance3D
            {
                Name = "MainAiCoverage", Mesh = new QuadMesh { Size = new Vector2(2, 2) }, MaterialOverride = _guardMaterial,
                Layers = TargetFocus.Layer, CastShadow = ShadowCastingSetting.Off, IgnoreOcclusionCulling = true,
                CustomAabb = new Aabb(new Vector3(-1e5f, -1e5f, -1e5f), new Vector3(2e5f, 2e5f, 2e5f)),
            };
            // A sibling stays active even when no obscured boxes were supplied.
            GetParent().AddChild(_guard);
        }
        _guard.Visible = enabled;
        ImageTexture coverage = map.CameraCoverage(level);
        if (!enabled)
        {
            Publish(null, Vector4.Zero);
            return;
        }
        var picture = new Vector3I(MesonView.CoverageChunks, MesonView.CoverageLevels, MesonView.CoverageFrom(level) - TileSpace.GroundLevel);
        bool blind = insideSolid || !canSee || coverage == null || _replica.StaticChunks.Count == 0;
        Publish(coverage, new Vector4(picture.X, picture.Y, picture.Z, blind ? -1f : TileSpace.LevelHeight));
        _guardMaterial.SetShaderParameter("coverage_map", picture);
        _guardMaterial.SetShaderParameter("blind", blind);
        _guardMaterial.SetShaderParameter("inside_solid", insideSolid);
        if (coverage != null)
            _guardMaterial.SetShaderParameter("coverage", coverage);
    }

    private ulong Mask((int X, int Y, int Z) key, ulong bits)
        => _mainLevel == 0 ? bits : _replica.SameStack(key.Z, _mainLevel)
            ? AiWallCrossing.ObscuredMask(key.X, key.Y, bits) : 0UL;

    /// <summary>Reads the world's static masks from now on.</summary>
    public void Bind(ReplicaWorld replica)
    {
        _replica = replica;
        _builtVersion = -1;
    }

    public override void _Process(double delta)
    {
        if (_replica == null || _replica.StaticVersion == _builtVersion)
            return;
        _builtVersion = _replica.StaticVersion;
        int count = 0;
        foreach (var pair in _replica.StaticChunks)
            count += System.Numerics.BitOperations.PopCount(Mask(pair.Key, pair.Value));
        _multi.InstanceCount = count;
        int i = 0;
        foreach (KeyValuePair<(int X, int Y, int Z), ulong> chunk in _replica.StaticChunks)
        {
            ulong mask = Mask(chunk.Key, chunk.Value);
            while (mask != 0)
            {
                int bit = System.Numerics.BitOperations.TrailingZeroCount(mask);
                mask &= mask - 1;
                int x = chunk.Key.X + bit % 8, y = chunk.Key.Y + bit / 8;
                var origin = new Vector3(TileSpace.WorldX(x), TileSpace.WorldY(chunk.Key.Z) + TileSpace.LevelHeight * 0.5f, TileSpace.WorldZ(y));
                _multi.SetInstanceTransform(i++, new Transform3D(Basis.Identity, origin));
            }
        }
        Visible = count > 0;
    }

    private static Texture2D LoadSheet()
    {
        string path = Path.Combine(IconPaths.Root, "icons", "effects", "cameravis.png");
        if (!File.Exists(path))
            return null;
        var image = new Image();
        if (image.LoadPngFromBuffer(File.ReadAllBytes(path)) != Error.Ok)
            return null;
        return ImageTexture.CreateFromImage(image);
    }
}
