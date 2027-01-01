using System.Linq;
using System.Threading.Tasks;
using Godot;
using Anomaly.Client.Light;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Client.Render;

/// <summary>
/// The station and the ruins beyond the draw distance (docs/ai/specs/endless-space.md 3.8, <see cref="FarHull"/>): a mesh for each piece of 64 m, made on another core, all of them with one
/// material, so a piece is one draw call. far_hull.gdshader leaves out what the camera sees in full and puts the rest behind it, so both can be there at once and nothing has to change over.
/// </summary>
public partial class FarHullLayer : Node3D
{
    private const int TasksAtOnce = 2;
    private const double RestSeconds = 0.5; // between two meshes of one piece
    private const float InsideMargin = 16f; // metres round a structure's box in which the viewer is taken to be in it
    private const int FirstLayers = 256;
    private const float ChunkSide = ObjectRange.ChunkTiles * TileSpace.TileSize;
    private const float TrailSeconds = 0.5f;

    private sealed class Piece
    {
        public FarPiece At;
        public MeshInstance3D Node, Openings; // (its windows and doors alone, null if it has none)
        public bool Dirty = true;
        public double Rest;
        public Task<FarMesh> Making;
        public Aabb Box;
        public float Share = -1f;
        public bool Across;
    }

    private sealed class Structure
    {
        public Aabb Box;
        public readonly List<Piece> Pieces = new();
    }

    private readonly TileKit _kit;
    private readonly FarTiles _tiles;
    private readonly TileGrid _grid;
    private readonly Vector3 _round;
    private readonly ShaderMaterial _material, _openings;
    private readonly Dictionary<(int X, int Y, int Z), FarTile[]> _chunks = new();
    private readonly Dictionary<FarPiece, Piece> _pieces = new();
    private readonly List<Structure> _structures = new();
    private readonly Dictionary<ushort, int> _layers = new();
    private readonly List<Image> _images = new();
    private Texture2DArray _pictures;
    private int _room, _filled;
    private bool _regroup;
    private float _farPlane = -1f;
    private Vector3 _told = new(0f, 0f, -1f), _trail; // (the shader's number, and where the viewer was a moment ago)
    private int _making;

    /// <summary>Whether this machine draws it: the depth of what lies behind the far plane needs the depth buffer of the Forward+ renderer.</summary>
    public static bool IsPossible => RenderingServer.GetCurrentRenderingMethod() == "forward_plus" && System.Environment.GetEnvironmentVariable("ANOMALY_FAR_HULL") != "0";

    public FarHullLayer(ReplicaWorld replica, TileKit kit, TileGrid grid)
    {
        Name = "FarHull";
        (_kit, _grid) = (kit, grid);
        (int page, int layer) = kit.LayerOf(ChunkPlanner.UnderLevelAbove(0, 0, 0, -1), replica.TurfTypes);
        _tiles = new FarTiles(replica, grid, FarPicture.Of(page, layer));
        System.Numerics.Vector3 round = FarHull.RoundOf(grid);
        _round = new Vector3(round.X, round.Y, round.Z);
        _material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/far_hull.gdshader") };
        _material.SetShaderParameter("reach", new Vector2(FarHull.Reach - FarHull.Fade, FarHull.Reach));
        _openings = (ShaderMaterial)_material.Duplicate();
        _openings.SetShaderParameter("only_openings", true);
        // the plain colours of FarPicture, by their numbers
        foreach (uint colour in new uint[] { 0x000000FF, 0x5A6068FF, 0x1A2230FF, 0x08090BFF, 0x4A4E54FF, 0x141E46FF, 0x000000FF, 0x000000FF })
            _images.Add(AppearanceTextures.ToImage(Raster.Solid(AppearanceCompositor.DefaultIconSize, AppearanceCompositor.DefaultIconSize, colour)));
        foreach (Image image in _images)
            image.GenerateMipmaps();
    }

    /// <summary>How many pieces there are, how many draw calls they take now and how many faces they have together, for the debug panel and the logs.</summary>
    public (int Pieces, int Drawn, int Faces) Count
        => (_pieces.Count, _pieces.Values.Sum(p => (p.Node is { Visible: true } ? 1 : 0) + (p.Openings is { Visible: true } ? 1 : 0)), _faces);

    private int _faces;

    /// <summary>What the map draws in a chunk was made (again): its walls, floors and ceilings with their pictures, the roofs and the undersides.</summary>
    public void Take((int X, int Y, int Z) chunk, List<(TileCell Tile, int Page, int Layer, int Side, Color Faces)> tiles)
    {
        FarTile[] made = _tiles.Of(chunk, tiles.Select(FaceOf));
        bool empty = Array.TrueForAll(made, t => t.Kind == FarKind.Space);
        if (!_chunks.TryGetValue(chunk, out FarTile[] was) ? empty : was.AsSpan().SequenceEqual(made))
            return;
        Put(chunk, made);
    }

    // The colour is the renderer's: the layers of a wall's south, east, north and west sides plus one, 0 for one that has no picture of its own.
    private static FarFace FaceOf((TileCell Tile, int Page, int Layer, int Side, Color Faces) drawn)
    {
        (TileCell tile, int page, int layer, int side, Color faces) = drawn;
        ushort picture = FarPicture.Of(page, layer);
        if (tile.Shape != TileShape.Wall)
            return new FarFace(tile, picture);
        ushort plain = side >= 0 ? FarPicture.Of(page, side) : picture;
        ushort Side(float number) => number > 0.5f ? FarPicture.Of(page, (int)MathF.Round(number) - 1) : plain;
        return new FarFace(tile, picture, Side(faces.R), Side(faces.G), Side(faces.B), Side(faces.A));
    }

    /// <summary>What stands on a tile is another shape now: a window broke, a door opened, somebody laid a lattice.</summary>
    public void ShapeChanged(int x, int y, int z)
    {
        if (z < _grid.Low || z > _grid.High)
            return;
        var block = BlockAt.Of(x, y, z);
        (int, int, int) chunk = (block.X, block.Y, block.Z);
        int cell = BlockAt.CellOf(x, y);
        FarTile was = _chunks.TryGetValue(chunk, out FarTile[] tiles) ? tiles[cell] : default;
        FarTile now = _tiles.Changed(was, x, y, z);
        if (now == was)
            return;
        tiles = tiles == null ? new FarTile[BlockAt.Cells] : (FarTile[])tiles.Clone(); // (a mesh may be in the making from the one before)
        tiles[cell] = now;
        Put(chunk, tiles);
    }

    private void Put((int X, int Y, int Z) chunk, FarTile[] tiles)
    {
        _chunks[chunk] = tiles;
        Dirty(FarPiece.Of(chunk), true);
        // what stands here may hide or show faces of the pieces beside it
        foreach ((int dx, int dy, int dz) in stackalloc (int, int, int)[] { (1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1) })
            Dirty(FarPiece.Of((chunk.X + dx, chunk.Y + dy, chunk.Z + dz)), false);
    }

    private void Dirty(FarPiece at, bool add)
    {
        if (_pieces.TryGetValue(at, out Piece piece))
            piece.Dirty = true;
        else if (add)
        {
            _pieces.Add(at, new Piece { At = at });
            _regroup = true;
        }
    }

    /// <summary>Once a frame, after the camera has its far plane: makes what changed anew and shows what is in the picture.</summary>
    /// <param name="open">0 for a viewer indoors, who does not see the structure they are in from outside, to 1 in open space.</param>
    /// <param name="shown">Whether the viewer is in this space at all, and wants no fog.</param>
    /// <param name="things">How far the client is told of the things on the map (chunks of <see cref="ObjectRange.ChunkTiles"/> tiles).</param>
    public void Update(Camera3D camera, float open, bool shown, int things, double delta)
    {
        Visible = shown;
        Make(delta);
        if (!shown || camera == null)
            return;
        if (camera.Far != _farPlane)
            _material.SetShaderParameter("near_end", _farPlane = camera.Far);
        Vector3 eye = camera.GlobalPosition;
        Tell(eye, things, delta);
        Transform3D view = camera.GlobalTransform.AffineInverse();
        Vector2 size = camera.GetViewport().GetVisibleRect().Size;
        float tall = Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2f), wide = tall * size.X / Math.Max(1f, size.Y);
        float corner = camera.Far * MathF.Sqrt(1f + wide * wide + tall * tall); // the farthest point that the camera draws
        foreach (Structure one in _structures)
        {
            Vector3 middle = one.Box.GetCenter();
            System.Numerics.Vector3 turn = FarHull.Nearest(new(middle.X, middle.Y, middle.Z), new(eye.X, eye.Y, eye.Z), new(_round.X, _round.Y, _round.Z));
            var shift = new Vector3(turn.X, turn.Y, turn.Z);
            var box = new Aabb(one.Box.Position + shift, one.Box.Size);
            float away = (eye - eye.Clamp(box.Position, box.End)).Length();
            float share = away > FarHull.Reach ? 0f : FarHull.ShareOf(box.GetLongestAxisSize(), away);
            if (box.Grow(InsideMargin).HasPoint(eye))
                share *= open;
            bool across = shift != Vector3.Zero;
            foreach (Piece piece in one.Pieces)
            {
                if (piece.Openings != null)
                    piece.Openings.Visible = !across && IsBetween(piece.Box, eye, (things - 1) * ChunkSide, corner);
                if (piece.Node == null)
                    continue;
                piece.Node.Visible = share > 0f && IsInPicture(new Aabb(piece.Box.Position + shift, piece.Box.Size), view, wide, tall, across ? 0f : camera.Far - 1f);
                if (!piece.Node.Visible)
                    continue;
                piece.Node.Position = shift;
                if (piece.Share != share)
                    piece.Node.SetInstanceShaderParameter("hull_share", piece.Share = share);
                if (piece.Across != across)
                    piece.Node.SetInstanceShaderParameter("hull_whole", piece.Across = across);
            }
        }
    }

    // Which chunks the client is told of. What is in a chunk that comes near arrives a moment later: the place that counts follows the viewer by half a second.
    private void Tell(Vector3 eye, int things, double delta)
    {
        _trail = _trail.DistanceSquaredTo(eye) > ChunkSide * ChunkSide * 4f ? eye : _trail.Lerp(eye, 1f - MathF.Exp((float)-delta / TrailSeconds));
        var told = new Vector3(MathF.Floor(_trail.X / ChunkSide), MathF.Floor(-_trail.Z / ChunkSide), things);
        if (told == _told)
            return;
        _told = told;
        _material.SetShaderParameter("told", told);
        _openings.SetShaderParameter("told", told);
    }

    // Whether a part of a box is farther than one distance along a side of the map and nearer than another.
    private static bool IsBetween(in Aabb box, Vector3 eye, float from, float to)
    {
        Vector3 far = (eye - box.GetCenter()).Abs() + box.Size / 2;
        return Math.Max(far.X, far.Z) > from && (eye - eye.Clamp(box.Position, box.End)).Length() < to;
    }

    // Whether a part of a box is in the camera's picture and farther away than everything is drawn: the engine's own culling leaves out what lies behind the far plane.
    private static bool IsInPicture(in Aabb box, in Transform3D view, float wide, float tall, float from)
    {
        bool left = true, right = true, under = true, over = true, near = true;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = view * box.GetEndpoint(i);
            float depth = -corner.Z;
            left &= corner.X < -depth * wide;
            right &= corner.X > depth * wide;
            under &= corner.Y < -depth * tall;
            over &= corner.Y > depth * tall;
            near &= corner.LengthSquared() < from * from;
        }
        return !(left || right || under || over || near);
    }

    // Two meshes at a time are worked out elsewhere, and one a frame is taken over.
    private void Make(double delta)
    {
        bool taken = false;
        foreach (Piece piece in _pieces.Values)
        {
            piece.Rest -= delta;
            if (piece.Making is { IsCompleted: true } made && !taken)
            {
                taken = true;
                piece.Making = null;
                _making--;
                Show(piece, made.Result);
            }
            if (piece.Dirty && piece.Rest <= 0 && piece.Making == null && _making < TasksAtOnce)
            {
                (piece.Dirty, piece.Rest) = (false, RestSeconds);
                _making++;
                Dictionary<(int, int, int), FarTile[]> around = Around(piece.At);
                FarPiece at = piece.At;
                piece.Making = Task.Run(() => FarHull.MeshOf(at, around));
            }
        }
        if (!_regroup || _making > 0)
            return;
        _regroup = false;
        _structures.Clear();
        foreach (List<FarPiece> together in FarHull.Structures(_pieces.Where(p => p.Value.Node != null).Select(p => p.Key)))
        {
            var one = new Structure { Box = _pieces[together[0]].Box };
            foreach (FarPiece at in together)
            {
                one.Pieces.Add(_pieces[at]);
                one.Box = one.Box.Merge(_pieces[at].Box);
            }
            _structures.Add(one);
        }
        (int pieces, _, int faces) = Count;
        GD.Print($"[anomaly] far hull: {_structures.Count} structures in {pieces} pieces, {faces} faces, {_layers.Count} pictures");
    }

    // The chunks of a piece and those round it: a list of its own for the other core.
    private Dictionary<(int, int, int), FarTile[]> Around(FarPiece piece)
    {
        var around = new Dictionary<(int, int, int), FarTile[]>();
        for (int z = piece.Z * FarPiece.Side - 1; z <= (piece.Z + 1) * FarPiece.Side; z++)
            for (int y = piece.Y * 2 - 1; y <= piece.Y * 2 + 2; y++)
                for (int x = piece.X * 2 - 1; x <= piece.X * 2 + 2; x++)
                    if (_chunks.TryGetValue((x, y, z), out FarTile[] tiles))
                        around.Add((x, y, z), tiles);
        return around;
    }

    private void Show(Piece piece, FarMesh made)
    {
        if (made.Faces == 0)
        {
            _faces -= FacesOf(piece.Node);
            piece.Node?.QueueFree();
            piece.Openings?.QueueFree();
            _regroup |= piece.Node != null;
            (piece.Node, piece.Openings) = (null, null);
            return;
        }
        Godot.Collections.Array arrays = ArraysOf(made), openings = FarHull.OpeningsOf(made) is { Faces: > 0 } some ? ArraysOf(some) : null;
        Upload();
        if (piece.Node == null)
        {
            piece.Node = NodeOf(piece.At, _material);
            RenderingServer.InstanceSetIgnoreCulling(piece.Node.GetInstance(), true); // (beyond the camera's far plane: IsInPicture)
            _regroup = true;
        }
        var mesh = (ArrayMesh)piece.Node.Mesh;
        _faces += made.Faces - FacesOf(piece.Node);
        mesh.ClearSurfaces();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        if (openings == null)
        {
            piece.Openings?.QueueFree();
            piece.Openings = null;
        }
        else
        {
            piece.Openings ??= NodeOf(piece.At, _openings);
            ((ArrayMesh)piece.Openings.Mesh).ClearSurfaces();
            ((ArrayMesh)piece.Openings.Mesh).AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, openings);
        }
        var box = new Aabb(new Vector3(made.Least.X, made.Least.Y, made.Least.Z), Vector3.Zero);
        box.End = new Vector3(made.Greatest.X, made.Greatest.Y, made.Greatest.Z);
        _regroup |= box != piece.Box;
        piece.Box = box;
    }

    private static int FacesOf(MeshInstance3D node) => node?.Mesh is ArrayMesh mesh && mesh.GetSurfaceCount() > 0 ? mesh.SurfaceGetArrayIndexLen(0) / 6 : 0;

    private MeshInstance3D NodeOf(FarPiece at, ShaderMaterial material)
    {
        var node = new MeshInstance3D
        {
            Name = $"{(material == _material ? "Piece" : "Openings")}_{at.X}_{at.Y}_{at.Z}", Mesh = new ArrayMesh(), MaterialOverride = material, Visible = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, GIMode = GeometryInstance3D.GIModeEnum.Disabled, Layers = LightLayer.MainViewLayer,
        };
        AddChild(node);
        return node;
    }

    private Godot.Collections.Array ArraysOf(FarMesh made)
    {
        int corners = made.Corners.Count;
        var places = new Vector3[corners];
        var normals = new Vector3[corners];
        var uvs = new Vector2[corners];
        var layers = new Vector2[corners];
        var indices = new int[made.Faces * 6];
        for (int i = 0; i < corners; i++)
        {
            (System.Numerics.Vector3 at, System.Numerics.Vector3 normal, System.Numerics.Vector2 uv) = (made.Corners[i], made.Normals[i], made.Uvs[i]);
            (places[i], normals[i], uvs[i], layers[i]) = (new(at.X, at.Y, at.Z), new(normal.X, normal.Y, normal.Z), new(uv.X, uv.Y), new(LayerOf(made.Pictures[i / 4]), 0f));
        }
        for (int face = 0; face < made.Faces; face++)
        {
            int i = face * 4, o = face * 6;
            (indices[o], indices[o + 1], indices[o + 2], indices[o + 3], indices[o + 4], indices[o + 5]) = (i, i + 2, i + 1, i, i + 3, i + 2); // (Godot's front faces are clockwise)
        }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = places;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.TexUV] = uvs;
        arrays[(int)Mesh.ArrayType.TexUV2] = layers;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        return arrays;
    }

    private int LayerOf(ushort picture)
    {
        if (picture < FarPicture.Plain)
            return picture;
        if (_layers.TryGetValue(picture, out int layer))
            return layer;
        (int page, int at) = FarPicture.PlaceOf(picture);
        _images.Add(_kit.PictureOf(page, at));
        _layers.Add(picture, layer = _images.Count - 1);
        return layer;
    }

    private void Upload()
    {
        if (_pictures == null || _images.Count > _room)
        {
            _room = Math.Max(FirstLayers, _images.Count + FirstLayers / 2);
            _pictures = TileKit.ArrayOf(_room, 0x40444AFF, _images.Select((image, layer) => (layer, image)));
            _material.SetShaderParameter("pictures", _pictures);
            _openings.SetShaderParameter("pictures", _pictures);
        }
        else
            for (int layer = _filled; layer < _images.Count; layer++)
                _pictures.UpdateLayer(_images[layer], layer);
        _filled = _images.Count;
    }
}
