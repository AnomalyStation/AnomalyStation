using System.Linq;
using Godot;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;

namespace Anomaly.Client.Render;

/// <summary>
/// DEVIATION(DV1747): the golf cart's body in the world (<see cref="GolfCart"/>): its faces with tg's pictures on them, lit by the light grid as
/// every world surface. It stands in the cart's own direction; no shader of it turns anything to the eye.
/// </summary>
public partial class GolfCartBody : Node3D
{
    private static Shader _solid, _seeThrough;

    private readonly MeshInstance3D[] _parts = new MeshInstance3D[Enum.GetValues<GolfCart.Part>().Length];
    private readonly ShaderMaterial _picture = new(), _glass = new();
    private (bool Hood, (float, float, float, float) Shape)? _built;
    private (IIcon Icon, int Frame, uint Rgba) _shown;

    public static GolfCartBody Create(Node3D parent)
    {
        var body = new GolfCartBody { Name = "GolfCart" };
        body._picture.Shader = _solid ??= GD.Load<Shader>("res://shaders/foam_volume.gdshader");
        body._glass.Shader = _seeThrough ??= GD.Load<Shader>("res://shaders/foam_volume_translucent.gdshader");
        for (int i = 0; i < body._parts.Length; i++)
        {
            bool glass = i == (int)GolfCart.Part.Glass;
            body._parts[i] = new MeshInstance3D
            {
                Name = ((GolfCart.Part)i).ToString(),
                MaterialOverride = glass ? body._glass : body._picture,
                CastShadow = glass ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On,
            };
            body.AddChild(body._parts[i]);
        }
        parent.AddChild(body);
        return body;
    }

    /// <summary>The half of the body that a click on the cart or on its bed hits, for the aim's outline.</summary>
    public MeshInstance3D PartOf(bool bed) => _parts[(int)(bed ? GolfCart.Part.Bed : GolfCart.Part.Front)];

    /// <summary>The picture all of the body's faces show.</summary>
    public Texture2D Picture { get; private set; }

    /// <summary>Whether the windshield is drawn.</summary>
    public void ShowGlass(bool shown) => _parts[(int)GolfCart.Part.Glass].Visible = shown;

    /// <summary>
    /// Shows the cart's pictures from <paramref name="icon"/>, <paramref name="seconds"/> into their animation and in tg's color, and builds the faces
    /// again when the hood or one of the body's numbers changed. False: the icon has not the cart's pictures.
    /// </summary>
    public bool Show(IIcon icon, double seconds, uint rgba, bool hoodOpen)
    {
        var look = (icon, GolfCart.FrameAt(icon, seconds), rgba);
        if (Picture == null || _shown != look)
        {
            if (GolfCart.Sheet(icon, seconds, rgba) is not Raster sheet)
                return false;
            _shown = look;
            Picture = ImageTexture.CreateFromImage(AppearanceTextures.ToImage(sheet));
            _picture.SetShaderParameter("picture", Picture);
            _glass.SetShaderParameter("picture", Picture);
        }
        if (_built != (hoodOpen, GolfCart.Shape))
        {
            _built = (hoodOpen, GolfCart.Shape);
            foreach (IGrouping<GolfCart.Part, GolfCart.Face> part in GolfCart.Faces(hoodOpen).GroupBy(f => f.Part))
                _parts[(int)part.Key].Mesh = MeshOf(part);
        }
        return true;
    }

    /// <summary>Puts the body where the cart is: its middle on the floor, its front along the cart's heading.</summary>
    public static Transform3D At(in GolfCart.Place cart, float floor)
        => new(new Basis(Vector3.Up, -(float)cart.Heading), new Vector3(TileX(cart.X), floor, TileZ(cart.Y)));

    /// <summary>A point of tile coordinates in the world.</summary>
    public static float TileX(double x) => TileSpace.WorldX((float)x);

    public static float TileZ(double y) => TileSpace.WorldZ((float)y);

    private static ArrayMesh MeshOf(IEnumerable<GolfCart.Face> faces)
    {
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        foreach (GolfCart.Face face in faces)
        {
            Vector3 ll = Corner(face.LowerLeft), lr = Corner(face.LowerRight), ur = Corner(face.UpperRight), ul = Corner(face.UpperLeft);
            (float left, float top, float right, float bottom) = GolfCart.Uv(face);
            surface.SetNormal((lr - ll).Cross(ul - ll).Normalized());
            foreach ((Vector3 at, Vector2 uv) in new[]
                     {
                         (ll, new Vector2(left, bottom)), (ur, new Vector2(right, top)), (lr, new Vector2(right, bottom)),
                         (ll, new Vector2(left, bottom)), (ul, new Vector2(left, top)), (ur, new Vector2(right, top)),
                     })
            {
                surface.SetUV(uv);
                surface.AddVertex(at);
            }
        }
        return surface.Commit();
    }

    // the front of a node is -Z
    private static Vector3 Corner(System.Numerics.Vector3 corner)
    {
        System.Numerics.Vector3 metres = GolfCart.Metres(corner);
        return new Vector3(metres.X, metres.Y, -metres.Z);
    }
}
