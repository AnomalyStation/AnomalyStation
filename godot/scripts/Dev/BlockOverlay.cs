using System.Runtime.InteropServices;
using Godot;
using Anomaly.Client.Shared;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Client.Dev;

// The dev menu's drawing of the blocks the world is kept in (docs/ai/specs/endless-space.md 3.1): a frame round each block of 16 x 16 tiles near the camera as the server's
// DevBlockReport has them, in the colour of what keeps it, and over each column of blocks a label with its place and how many of its tiles are real. A dev view.

/// <summary>Frames and labels of the blocks of tiles in the newest <see cref="DevBlockReport"/>.</summary>
public partial class BlockOverlay : MeshInstance3D
{
    private const float Inset = 0.05f; // between a frame and its block's borders, metres: two neighbours' frames are both seen
    private const float OtherLevels = 0.35f; // how strong the frames over and under the camera's level are
    private const float Faces = 0.02f; // how strong a block's floor and top are: against black space a little is seen well

    private readonly ArrayMesh _mesh = new();
    private readonly StandardMaterial3D _material = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableFog = true, RenderPriority = 10,
    };
    private readonly List<Label3D> _labels = new();
    private bool _dirty;

    /// <summary>The newest report (null before the first).</summary>
    public DevBlockReport Report { get; private set; }

    /// <summary>When the newest report came (seconds, the app clock).</summary>
    public double ReportAt { get; private set; }

    public bool ThroughWalls
    {
        get => _material.NoDepthTest;
        set
        {
            _material.NoDepthTest = value;
            foreach (Label3D label in _labels)
                label.NoDepthTest = value;
        }
    }

    /// <summary>The colour of a block, and in words what keeps it.</summary>
    public static (Color Colour, string Words) KindOf(DevBlockKind kind) => kind switch
    {
        DevBlockKind.Whole => (new Color(0.8f, 0.8f, 0.85f), "on a level that is kept whole"),
        DevBlockKind.Built => (new Color(0.35f, 1f, 0.4f), "something is built in it"),
        DevBlockKind.Rim => (new Color(0.4f, 0.65f, 1f), "only the rim of what is built beside it"),
        _ => (new Color(1f, 0.7f, 0.2f), "made for what is there now, gone soon after it"),
    };

    public override void _Ready()
        => (Name, Mesh, MaterialOverride, CastShadow, Layers) = ("BlockOverlay", _mesh, _material, ShadowCastingSetting.Off, Light.LightLayer.MainViewLayer); // (not in a mirror)

    /// <summary>Takes a new report (drawn on the next frame).</summary>
    public void Take(DevBlockReport report, double now) => (Report, ReportAt, _dirty) = (report, now, true);

    /// <summary>Hides everything until the next report.</summary>
    public void Clear() => (Report, _dirty) = (null, true);

    public override void _Process(double delta)
    {
        if (!_dirty)
            return;
        _dirty = false;
        _mesh.ClearSurfaces();
        int labels = 0;
        if (Report is { Blocks.Count: > 0 })
        {
            Draw(Report);
            foreach (DevBlock block in NearestOfEachColumn(Report))
                Label(block, labels++);
        }
        for (int i = labels; i < _labels.Count; i++)
            _labels[i].Visible = false;
    }

    // One label for the blocks over each other, on the one nearest to the camera's level: those of all levels would hide each other.
    private static IEnumerable<DevBlock> NearestOfEachColumn(DevBlockReport report)
    {
        var nearest = new Dictionary<(int, int), DevBlock>();
        foreach (DevBlock block in report.Blocks)
            if (!nearest.TryGetValue((block.At.X, block.At.Y), out DevBlock other) || Math.Abs(block.At.Z - report.Middle.Z) < Math.Abs(other.At.Z - report.Middle.Z))
                nearest[(block.At.X, block.At.Y)] = block;
        return nearest.Values;
    }

    // The block's south-west corner on its floor and its north-east one under its top.
    private static (Vector3 From, Vector3 To) BoxOf(BlockAt at)
    {
        const float half = TileSpace.TileSize / 2f - Inset;
        return (new Vector3(TileSpace.WorldX(at.West) - half, TileSpace.WorldY(at.Z) + Inset, TileSpace.WorldZ(at.South) + half),
            new Vector3(TileSpace.WorldX(at.East) + half, TileSpace.WorldY(at.Z + 1) - Inset, TileSpace.WorldZ(at.North) - half));
    }

    private void Draw(DevBlockReport report)
    {
        List<Vector3> ends = new(), corners = new();
        List<Color> lines = new(), faces = new();
        foreach (DevBlock block in report.Blocks)
        {
            (Vector3 from, Vector3 to) = BoxOf(block.At);
            Color colour = KindOf(block.Kind).Colour;
            float share = block.At.Z == report.Middle.Z ? 1f : OtherLevels;
            Color line = new(colour, share), face = new(colour, share * Faces);
            Vector3 Corner(int i) => new((i & 1) == 0 ? from.X : to.X, (i & 2) == 0 ? from.Y : to.Y, (i & 4) == 0 ? from.Z : to.Z);
            for (int i = 0; i < 8; i++)
            {
                for (int axis = 1; axis <= 4; axis <<= 1)
                {
                    if ((i & axis) != 0)
                        continue;
                    ends.Add(Corner(i));
                    ends.Add(Corner(i | axis));
                    lines.Add(line);
                    lines.Add(line);
                }
            }
            if (block.At == report.Middle)
                continue; // (from inside, its floor and top would lie over the whole view)
            foreach (int level in stackalloc[] { 0, 2 })
            {
                foreach (int corner in stackalloc[] { 0, 1, 5, 0, 5, 4 })
                {
                    corners.Add(Corner(level | corner));
                    faces.Add(face);
                }
            }
        }
        Add(Mesh.PrimitiveType.Lines, ends, lines);
        Add(Mesh.PrimitiveType.Triangles, corners, faces);

        void Add(Mesh.PrimitiveType shape, List<Vector3> places, List<Color> colours)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = Variant.CreateFrom(CollectionsMarshal.AsSpan(places));
            arrays[(int)Mesh.ArrayType.Color] = Variant.CreateFrom(CollectionsMarshal.AsSpan(colours));
            _mesh.AddSurfaceFromArrays(shape, arrays);
        }
    }

    private void Label(in DevBlock block, int index)
    {
        if (index == _labels.Count)
        {
            var made = new Label3D
            {
                // as large in the world as its block has room for: those far away on the camera's own level would else lie over each other
                CastShadow = ShadowCastingSetting.Off, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = ThroughWalls, PixelSize = 0.025f, FontSize = 28,
                OutlineSize = 8, OutlineModulate = new Color(0f, 0f, 0f, 0.9f), Shaded = false, RenderPriority = 12, OutlineRenderPriority = 11, Layers = Light.LightLayer.MainViewLayer,
            };
            _labels.Add(made);
            AddChild(made);
        }
        (Vector3 from, Vector3 to) = BoxOf(block.At);
        Label3D label = _labels[index];
        (label.Position, label.Text, label.Modulate, label.Visible) = ((from + to) / 2f, TextOf(block), KindOf(block.Kind).Colour, true);
    }

    /// <summary>A block's place and its tiles in words.</summary>
    public static string TextOf(in DevBlock block)
        => FormattableString.Invariant($"x {block.At.West}..{block.At.East}, y {block.At.South}..{block.At.North}, level {block.At.Z}\n{block.Tiles} of {BlockAt.Cells} tiles are real, built on {block.Built}");
}
