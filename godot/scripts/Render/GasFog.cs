using Godot;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Light;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Client.Render;

// DEVIATION(DV62): the gases in the beams' fog. One fog volume round the camera, on its level, reads a texture of the level's cells there:
// a cell with a visible gas adds the gas's fog (GasOptics.Cell: its density and the colour it scatters), so a beam through
// steam glows thick and white, through plasma purple; a space cell takes the station air's fog away (a negative density),
// so a beam out of a window into space shows nothing. The client knows only tg's visible gases and the turfs: an invisible
// gas, the air's pressure and a vacuum inside the station are not seen (they would need the protocol's per-cell pressure).
// LightLayer tints and shortens the beams with the same optics (At).

/// <summary>The gases' optics: the fog volume round the camera on its level and the per-cell optics the beams read.</summary>
public partial class GasFog : Node3D
{
    private const string ShaderCode = @"
shader_type fog;
uniform sampler2D gas : filter_linear, repeat_disable;
uniform vec2 corner; // the texture's south-west corner, in tiles from the map's
uniform float cells;
uniform float tile;
void fog() {
	vec2 uv = (vec2(WORLD_POSITION.x, -WORLD_POSITION.z) / tile - corner) / cells;
	vec4 g = texture(gas, uv);
	DENSITY = g.a;
	ALBEDO = g.rgb;
}";

    private const double UploadEvery = 0.2;
    private const int Side = 6 * BlockAt.Tiles; // the tiles the texture has each way: the camera is in one of its middle blocks, and the fog reaches no farther (BeamFog)

    private ReplicaWorld _replica;
    private GasLayer _looks;
    private Camera3D _camera;
    private ILightCells _turfs;
    private int _levels;
    private readonly Dictionary<long, CellOptics> _optics = new();
    private readonly Dictionary<int, GasLook> _kinds = new();
    private FogVolume _volume;
    private ShaderMaterial _material;
    private readonly byte[] _texels = new byte[Side * Side * 8]; // RGBA16F, row by row from the south
    private ImageTexture _texture;
    private BlockAt _corner; // the block of the texture's south-west corner
    private bool _built;
    private bool _dirty;
    private double _uploadIn;

    /// <summary>The level the fog is for when it is not the camera's height (third person hangs above the walls); 0: from the camera.</summary>
    public int ViewLevel { get; set; }

    /// <summary>The number of cells whose gas touches light (for the debug HUD and the tests).</summary>
    public int GasCellCount => _optics.Count;

    /// <summary>Starts following <paramref name="replica"/>'s gases (the colours of <paramref name="looks"/>) for <paramref name="camera"/>'s level.</summary>
    public void Bind(ReplicaWorld replica, GasLayer looks, Camera3D camera)
    {
        _replica = replica;
        _looks = looks;
        _camera = camera;
        _replica.GasChanged += OnGasChanged;
        _replica.CellsChanged += OnCellsChanged;
        _replica.MapGrown += OnMapGrown;
        Reload();
    }

    public override void _ExitTree()
    {
        if (_replica == null) return;
        _replica.GasChanged -= OnGasChanged;
        _replica.CellsChanged -= OnCellsChanged;
        _replica.MapGrown -= OnMapGrown;
    }

    // Version 110: the map grew in the round: its new levels and cells, their gases.
    private void OnMapGrown(MapGrowth growth) => Reload();

    /// <summary>
    /// Starts without a replica (the dev light room): a map of <paramref name="levels"/> levels whose space cells <paramref name="turfs"/> tells; the caller sets the cells' gases
    /// with <see cref="SetCell"/>.
    /// </summary>
    public void AttachCells(int levels, ILightCells turfs, Camera3D camera)
    {
        _levels = levels;
        _turfs = turfs;
        _camera = camera;
        _optics.Clear();
        _built = false;
    }

    /// <summary>Sets a cell's optics (the dev light room; the replica's cells come from its gases).</summary>
    public void SetCell(int x, int y, int z, CellOptics optics)
    {
        if (optics.Any) _optics[TileKey.Of(x, y, z)] = optics;
        else _optics.Remove(TileKey.Of(x, y, z));
        Paint(x, y, z);
    }

    /// <summary>The gases' optics of a cell (clear when it shows no gas).</summary>
    public CellOptics At(int x, int y, int z) => _optics.TryGetValue(TileKey.Of(x, y, z), out CellOptics c) ? c : CellOptics.Clear;

    private void Reload()
    {
        _optics.Clear();
        _kinds.Clear();
        if (_replica?.Map == null) return;
        _levels = _replica.Map.Levels;
        _turfs = new ReplicaLightCells(_replica);
        foreach ((int x, int y, int z, GasLevel[] gases) in _replica.GasCells)
            Take(x, y, z, gases);
        _built = false; // the next frame builds the texture
    }

    private void OnGasChanged(IReadOnlyList<(int X, int Y, int Z)> cells)
    {
        if (_replica.Map == null) return;
        foreach ((int x, int y, int z) in cells)
        {
            Take(x, y, z, _replica.GasAt(x, y, z));
            Paint(x, y, z);
        }
    }

    private void OnCellsChanged(IReadOnlyList<(int X, int Y, int Z)> cells)
    {
        foreach ((int x, int y, int z) in cells)
            Paint(x, y, z); // a breach or a patch: space or not
    }

    private void Take(int x, int y, int z, GasLevel[] gases)
    {
        CellOptics c = GasOptics.Cell(gases, Look, TileSpace.TileSize);
        if (c.Any) _optics[TileKey.Of(x, y, z)] = c;
        else _optics.Remove(TileKey.Of(x, y, z));
    }

    private GasLook Look(int kind)
    {
        if (!_kinds.TryGetValue(kind, out GasLook look))
            _kinds[kind] = look = _looks?.LookOf(kind) ?? new GasLook(null, 0.8f, 0.8f, 0.8f, 0.5f);
        return look;
    }

    // One texel: the gas's fog, less the station air's over space.
    private void Paint(int x, int y, int z)
    {
        int column = x - _corner.West, row = y - _corner.South;
        if (!_built || z != _corner.Z || column < 0 || row < 0 || column >= Side || row >= Side || !_turfs.Holds(x, y, z)) return;
        CellOptics c = At(x, y, z);
        float density = c.FogDensity;
        if (_turfs.IsSpaceTurf(x, y, z))
            density -= Quality.Environment?.VolumetricFogDensity ?? BeamFog.AirDensity;
        Span<Half> texel = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, Half>(_texels.AsSpan((row * Side + column) * 8, 8));
        (texel[0], texel[1], texel[2], texel[3]) = ((Half)c.AlbedoR, (Half)c.AlbedoG, (Half)c.AlbedoB, (Half)density);
        _dirty = true;
    }

    public override void _Process(double delta)
    {
        using var frameProbe = Anomaly.Client.Dev.FrameProbe.Scope("GasFog._Process");
        // Keep gas optics for surface lighting, but skip fog textures and uploads when fog is off.
        if (Quality.Environment?.VolumetricFogEnabled != true) return;
        if (_turfs == null || _camera == null || !IsInstanceValid(_camera)) return;
        Vector3 eye = _camera.GlobalPosition;
        int z = Math.Clamp(ViewLevel > 0 ? ViewLevel : TileSpace.LevelAt(eye.Y), 1, Math.Max(1, _levels));
        const int half = Side / BlockAt.Tiles / 2;
        var corner = new BlockAt(BlockAt.Of(TileSpace.TileAt(eye.X)) - half, BlockAt.Of(TileSpace.TileAt(-eye.Z)) - half, z);
        // (it follows once the camera is a block off the middle)
        if (!_built || corner.Z != _corner.Z || Math.Abs(corner.X - _corner.X) > 1 || Math.Abs(corner.Y - _corner.Y) > 1)
            Build(corner);
        _uploadIn -= delta;
        if (_dirty && _uploadIn <= 0)
            Upload();
    }

    private void Upload()
    {
        _uploadIn = UploadEvery;
        _dirty = false;
        var image = Image.CreateFromData(Side, Side, false, Image.Format.Rgbah, _texels);
        if (_texture == null)
            _texture = ImageTexture.CreateFromImage(image);
        else
            _texture.Update(image);
    }

    private void Build(BlockAt corner)
    {
        (_corner, _built) = (corner, true);
        Array.Clear(_texels);
        for (int y = 0; y < Side; y++)
            for (int x = 0; x < Side; x++)
                Paint(corner.West + x, corner.South + y, corner.Z);
        Upload();
        const float side = Side * TileSpace.TileSize;
        float h = WorldScale.WallHeight;
        if (_volume == null)
        {
            _material = new ShaderMaterial { Shader = new Shader { Code = ShaderCode } };
            _material.SetShaderParameter("gas", _texture);
            _material.SetShaderParameter("cells", (float)Side);
            _material.SetShaderParameter("tile", TileSpace.TileSize);
            _volume = new FogVolume { Name = "GasFog", Shape = RenderingServer.FogVolumeShape.Box, Material = _material, Size = new Vector3(side, h, side) };
            AddChild(_volume);
        }
        float west = corner.X * BlockAt.Tiles, south = corner.Y * BlockAt.Tiles;
        _material.SetShaderParameter("corner", new Vector2(west, south));
        _volume.Position = new Vector3(west * TileSpace.TileSize + side / 2f, TileSpace.WorldY(corner.Z) + h / 2f, -south * TileSpace.TileSize - side / 2f);
    }
}
