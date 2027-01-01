using System.Linq;
using System.Numerics;
using Anomaly.Client.Shared.Icons;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared.World;

/// <summary>
/// DEVIATION(DV1747): the golf cart as one body two tiles long. tg draws it as one flat picture over both tiles, the parts of the bed a tile aside
/// or up; standing in 3D and turned to the eye that picture came apart. Here tg's own pictures of its four sides (golfcart_split.dmi, the hotrod's
/// too) are the faces of a body that stands in the cart's own direction and turns only with the cart. Nothing here knows where the eye is.
/// Engine-free: no Godot API here.
/// </summary>
public static class GolfCart
{
    public const string FrontType = "/obj/vehicle/ridden/golfcart", BedType = "/obj/golfcart_rear";

    /// <summary>The body's size in metres: from the tail to the bumper, over the bed's sides, up to the roof.</summary>
    public static float Length = 3.5f, Width = 1.4f, Height = 1.85f;

    /// <summary>The height of the bed's floor (metres), on which the cargo and the passengers stand.</summary>
    public static float BedHeight = 0.65f;

    /// <summary>Where the driver's feet are: metres before the cart's middle and over the floor.</summary>
    public static float SeatForward = 0.3f, SeatHeight = 0f;

    /// <summary>Where the bed's load stands: metres behind the cart's middle; how far two passengers stand from its middle line.</summary>
    public static float BedBack = 0.97f, PassengerAside = 0.35f;

    /// <summary>How far the own eye goes with the own body in first person: 0 it stays over the tile's middle, 1 it is over the seat or the bed.</summary>
    public static float RiderEye = 0f;

    /// <summary>The share of the way from the tile's middle to its place on the cart that the own eye goes: none but in first person, whose eye it is.</summary>
    public static float EyeShare(bool firstPerson) => firstPerson ? RiderEye : 0f;

    public static bool IsFront(string path) => path != null && PropKinds.Is(path, FrontType);

    public static bool IsBed(string path) => path != null && PropKinds.Is(path, BedType);

    /// <summary>The numbers the body is built from: it is built again when one of them changes.</summary>
    public static (float Length, float Width, float Height, float BedHeight) Shape => (Length, Width, Height, BedHeight);

    /// <summary>The middle of the cart in tiles and its heading, radians clockwise from north.</summary>
    public readonly record struct Place(double X, double Y, double Heading)
    {
        /// <summary>The point <paramref name="forward"/> and <paramref name="right"/> metres from the middle, in tiles.</summary>
        public (double X, double Y) At(double forward, double right)
        {
            (double sin, double cos) = Math.SinCos(Heading);
            return (X + (forward * sin + right * cos) / TileSpace.TileSize, Y + (forward * cos - right * sin) / TileSpace.TileSize);
        }
    }

    /// <summary>The step from the bed's tile to the front's for a cart facing <paramref name="dir"/>.</summary>
    public static (int X, int Y) Ahead(byte dir) => ByondDir.Index(dir, 4) switch // (a diagonal shows its side picture)
    {
        1 => (0, 1),
        2 => (1, 0),
        3 => (-1, 0),
        _ => (0, -1),
    };

    /// <summary>
    /// Where the body stands, from where its two halves are drawn: midway between them, along the line from the bed to the front, so it swings round
    /// as they glide round a corner. Without the bed, or while the two are too close together to give a line, by <paramref name="dir"/>.
    /// </summary>
    public static Place PlaceOf(byte dir, double frontX, double frontY, (double X, double Y)? bed)
    {
        if (bed is { } b)
        {
            double dx = frontX - b.X, dy = frontY - b.Y, apart = Math.Sqrt(dx * dx + dy * dy);
            if (apart is > 0.5 and < 1.5)
                return new Place((frontX + b.X) / 2, (frontY + b.Y) / 2, Math.Atan2(dx, dy));
        }
        (int aheadX, int aheadY) = Ahead(dir);
        return new Place(frontX - aheadX / 2.0, frontY - aheadY / 2.0, Math.Atan2(aheadX, aheadY));
    }

    /// <summary>
    /// The way someone on the cart faces, 256 to a turn clockwise from north: tg turns him in quarters with the cart (<paramref name="dir"/>, the
    /// cart's <paramref name="cartDir"/>), and here he turns with the body between them.
    /// </summary>
    public static byte RiderYaw(in Place cart, byte cartDir, byte dir)
    {
        (int x, int y) = Ahead(cartDir);
        double turn = BillboardMath.YawOfDir(dir) / 256.0 * Math.Tau - Math.Atan2(x, y);
        return (byte)((int)Math.Round((cart.Heading + turn) / Math.Tau * 256) & 255);
    }

    /// <summary>Where the driver's feet are.</summary>
    public static (double X, double Y) Seat(in Place cart) => cart.At(SeatForward, 0);

    /// <summary>Where the cargo stands, and a passenger: <paramref name="side"/> -1 left of the middle line, 1 right of it, 0 on it.</summary>
    public static (double X, double Y) Bed(in Place cart, int side = 0) => cart.At(-BedBack, side * PassengerAside);

    /// <summary>
    /// The side of the bed a standing passenger is on: tg's pixel offset (golfcart_rear.dm, <c>passenger_offsets</c>) is the first one's or the
    /// second one's for the way the bed faces.
    /// </summary>
    public static int PassengerSide(byte dir, int pixelX) => pixelX == 0 ? 0 : dir switch
    {
        ByondDir.North or ByondDir.West => pixelX < 0 ? -1 : 1,
        _ => pixelX > 0 ? -1 : 1,
    };

    /// <summary>
    /// One face: a part of one of tg's pictures (pixels from its left and lower edge) and its corners, in pixels: right of the cart's middle, up from
    /// the floor, ahead of the middle.
    /// </summary>
    public readonly record struct Face(string State, byte Dir, int Left, int Bottom, int Right, int Top,
        Vector3 LowerLeft, Vector3 LowerRight, Vector3 UpperRight, Vector3 UpperLeft, Part Part = Part.Front);

    /// <summary>What a face belongs to: tg's cart, tg's bed behind it, or the windshield, which is seen through.</summary>
    public enum Part
    {
        Front,
        Bed,
        Glass,
    }

    private const byte N = ByondDir.North, S = ByondDir.South, E = ByondDir.East, W = ByondDir.West;

    // tg's side view, both tiles of it, in pixels from its left edge: the bed's end, the bumper, the middle between the tiles; from the floor: the roof
    // and the bed's rim; and half the width of its view from behind
    private const float Middle = 32f, Tail = 2f, Bumper = 59f, Top = 37f, Rim = 14f, Half = 13f;

    /// <summary>
    /// The faces of the cart, with its hood open or shut. tg draws one part in several pictures: the windshield's posts in the one from the side, the one
    /// from the front and the bed's. Each part stands here once, on the lines of the side view, and the faces that meet at an edge share it: its
    /// pictures are cut to where they are opaque, so no strip of one stands free beside the other.
    /// </summary>
    public static IEnumerable<Face> Faces(bool hoodOpen)
    {
        float bed = BedHeight / PixelUp;
        foreach (int side in new[] { 1, -1 })
        {
            yield return Side(side, "rear", 3, 10, 31, 14, (Tail, Middle, 10), (Tail, Middle, Rim)) with { Part = Part.Bed };
            yield return Side(side, "rear", 7, 0, 32, 10, (7, Middle, 0), (7, Middle, 10)) with { Part = Part.Bed };
            // the cab up to the door's sill, the side of the seat, the door's edge and the hood
            yield return Side(side, "front", 0, 0, 27, 11, (Middle, Bumper, 0), (Middle, Bumper, 11));
            yield return Side(side, "front", 0, 11, 10, 17, (32, 42, 11), (32, 42, 17));
            yield return Side(side, "front", 0, 17, 8, 19, (32, 40, 17), (32, 40, 19));
            yield return Side(side, "front", 17, 12, 18, 14, (48, 50, 11), (49, 51, 14));
            yield return Side(side, "front", 18, 11, 24, 13, (50, Bumper, 11), (51, 56, 14));
            // the posts before and behind the door, and the roof
            yield return Side(side, "front", 13, 28, 14, 31, (51, 53, 14), (46, 48, 31));
            yield return Side(side, "rear", 28, 28, 29, 31, (32, 34.5f, 19), (28, 30.5f, 31));
            yield return Side(side, "roof", 4, 0, 28, 6, (25, 51, 31), (25, 51, Top));
            yield return Post(side, "front", 3, 26, 6, 32, Windshield(15), Windshield(22));
            yield return Post(side, "rear", 4, 1, 7, 7, Windshield(22), Windshield(31));
        }

        // from the front: the wheels, the bumper and its underside, the lights, the hood, the windshield and the roof
        yield return Ahead("front", 5, 8, 27, 11, (54, 0), (57, 3));
        yield return Ahead("front", 5, 11, 27, 14, (57, 3), (57, 6));
        yield return Ahead("front", 5, 14, 27, 15, (57, 6), (Bumper, 7));
        yield return Ahead("front", 5, 15, 27, 17, (Bumper, 7), (Bumper, 9));
        yield return Ahead("front", 4, 17, 28, 20, (Bumper, 9), (Bumper, 11));
        yield return Ahead("front", 4, 20, 28, 22, (Bumper, 11), (56, 14));
        yield return Ahead("front", 4, 22, 28, 25, (56, 14), (53, 14));
        yield return Ahead("front", 3, 25, 29, 26, Windshield(14), Windshield(15));
        yield return Ahead("front", 6, 26, 26, 31, Windshield(15), Windshield(21), Half - 3) with { Part = Part.Glass };
        yield return Ahead("roof", 7, 6, 25, 7, (51, 31), (51, 33));
        yield return Ahead("roof", 6, 7, 26, 8, (51, 33), (51, 35));
        yield return Ahead("roof", 4, 8, 28, 9, (51, 35), (51, Top));
        yield return Ahead("roof", 4, 9, 28, 15, (51, Top), (25, Top));

        // the seats and the floor under them
        yield return Ahead("floor", 6, 1, 26, 8, (42, 12), (34, 12), Half - 1);
        yield return Ahead("floor", 7, 8, 25, 12, (34, 12), (34, 20), Half - 1);
        yield return Behind("rear", 5, 21, 27, 29, (32, 6), (57, 6));

        // from behind: the roof, the back of the cab, the bed's floor, its tail and the wheels under it
        yield return Behind("front", 4, 21, 28, 23, (25, 31), (25, 34));
        yield return Behind("front", 5, 23, 27, 24, (25, 34), (25, 35.5f));
        yield return Behind("front", 8, 24, 24, 25, (25, 35.5f), (25, Top));
        yield return Behind("front", 5, 0, 27, 7, (32, 13), (32, 19));
        yield return Behind("front", 4, 8, 28, 21, (32, 19), (28, 31));
        yield return Behind("rear", 5, 20, 27, 32, (Tail, bed), (Middle, bed)) with { Part = Part.Bed };
        yield return Behind("rear", 3, 18, 29, 21, (Tail, 10), (Tail, Rim)) with { Part = Part.Bed };
        yield return Behind("rear", 4, 13, 28, 14, (7, 10), (Tail, 10)) with { Part = Part.Bed };
        yield return Behind("rear", 4, 12, 28, 17, (7, 3), (7, 10)) with { Part = Part.Bed };
        yield return Behind("rear", 4, 10, 28, 12, (10, 0), (7, 3)) with { Part = Part.Bed };

        if (!hoodOpen)
            yield break;
        // the open hood: what lies under it, over the shut one's picture, and the lid standing behind it
        yield return Ahead("hood", 8, 20, 24, 22, (Bumper, 11.3f), (56, 14.3f), 8);
        yield return Ahead("hood", 8, 22, 24, 25, (56, 14.3f), (53.5f, 14.3f), 8);
        yield return Ahead("hood", 8, 25, 24, 29, (54, 14), (54, 19), 8);
        yield return Ahead("hood", 8, 29, 24, 32, (54, 19), (56, 22), 8);
        yield return Side(1, "hood", 20, 14, 24, 22, (52, 56, 14), (52, 56, 22), 8);
        yield return Side(-1, "hood", 20, 14, 24, 22, (52, 56, 14), (52, 56, 22), 8);
    }

    // the line the windshield and its posts lean along, from the hood to the roof
    private static (float Along, float Up) Windshield(float up) => (53 - (up - 14) * 5 / 17, up);

    // a part of a side picture on the cart's right (1) or left (-1) side: its lower and its upper edge, along the cart and up from the floor. The part
    // is of the picture that faces right; the left side shows the same part of the one that faces left, which is its mirror image.
    private static Face Side(int side, string state, int left, int bottom, int right, int top,
        (float From, float To, float Up) low, (float From, float To, float Up) high, float half = Half)
    {
        float x = side * half;
        return side > 0
            ? new(state, E, left, bottom, right, top, At(x, low.Up, low.From), At(x, low.Up, low.To), At(x, high.Up, high.To), At(x, high.Up, high.From))
            : new(state, W, Cell - right, bottom, Cell - left, top, At(x, low.Up, low.To), At(x, low.Up, low.From), At(x, high.Up, high.From), At(x, high.Up, high.To));
    }

    // a part of the picture from the front, over the cart's width: its lower edge at one place along the cart and height, its upper at another
    private static Face Ahead(string state, int left, int bottom, int right, int top, (float Along, float Up) low, (float Along, float Up) high, float half = Half)
        => new(state, S, left, bottom, right, top, At(half, low.Up, low.Along), At(-half, low.Up, low.Along), At(-half, high.Up, high.Along), At(half, high.Up, high.Along));

    // the same of the picture from behind
    private static Face Behind(string state, int left, int bottom, int right, int top, (float Along, float Up) low, (float Along, float Up) high)
        => new(state, N, left, bottom, right, top, At(-Half, low.Up, low.Along), At(Half, low.Up, low.Along), At(Half, high.Up, high.Along), At(-Half, high.Up, high.Along));

    // a post of the front view at the cart's edge, as wide as in the picture; the part is the one on the picture's left, the cart's right
    private static Face Post(int side, string state, int left, int bottom, int right, int top, (float Along, float Up) low, (float Along, float Up) high)
    {
        float inner = Half - (right - left), first = side > 0 ? Half : -inner, second = side > 0 ? inner : -Half;
        if (side < 0)
            (left, right) = (Cell - right, Cell - left);
        return new(state, S, left, bottom, right, top, At(first, low.Up, low.Along), At(second, low.Up, low.Along), At(second, high.Up, high.Along), At(first, high.Up, high.Along));
    }

    private static Vector3 At(float right, float up, float along) => new(right, up, along - Middle);

    /// <summary>
    /// tg's pictures the faces show, side by side in one: every (state, direction) of <see cref="Faces"/> at the animation frame of
    /// <paramref name="seconds"/>, in the color <paramref name="rgba"/> tg gives the cart; null when the icon lacks one of them.
    /// </summary>
    public static Raster Sheet(IIcon icon, double seconds, uint rgba = 0xFFFFFFFFu)
    {
        var sheet = new Raster(Pictures.Length * Cell, Cell);
        for (int i = 0; i < Pictures.Length; i++)
        {
            (string state, byte dir) = Pictures[i];
            if (!icon.TryGetState(state, out IIconState s) || s.Width != Cell || s.Height != Cell)
                return null;
            Raster picture = s.Get(ByondDir.Index(dir, s.Dirs), s.FrameAt(seconds));
            for (int y = 0; y < Cell; y++)
                Array.Copy(picture.Pixels, y * Cell * 4, sheet.Pixels, (y * sheet.Width + i * Cell) * 4, Cell * 4);
        }
        for (int i = 0; rgba >> 8 != 0xFFFFFFu && i < sheet.Pixels.Length; i++)
        {
            if (i % 4 != 3)
                sheet.Pixels[i] = (byte)(sheet.Pixels[i] * (rgba >> (24 - 8 * (i % 4)) & 0xFF) / 255);
        }
        return sheet;
    }

    /// <summary>The frame both animated halves show <paramref name="seconds"/> into their animation: the sheet is made again when it changes.</summary>
    public static int FrameAt(IIcon icon, double seconds) => icon.TryGetState("front", out IIconState front) ? front.FrameAt(seconds) : 0;

    private const int Cell = 32;
    private static readonly (string State, byte Dir)[] Pictures = Faces(true).Select(f => (f.State, f.Dir)).Distinct().ToArray();

    /// <summary>A face's picture in <see cref="Sheet"/>: its left, top, right and lower edge, 0 to 1.</summary>
    public static (float Left, float Top, float Right, float Bottom) Uv(in Face face)
    {
        const float inset = 0.01f; // of a pixel: on the very edge the sampler could read the next picture's
        float left = Array.IndexOf(Pictures, (face.State, face.Dir)) * Cell, width = Pictures.Length * Cell;
        return ((left + face.Left + inset) / width, (Cell - face.Top + inset) / Cell, (left + face.Right - inset) / width, (Cell - face.Bottom - inset) / Cell);
    }

    private static float PixelAcross => Width / (2 * Half);
    private static float PixelUp => Height / Top;
    private static float PixelAlong => Length / (Bumper - Tail);

    /// <summary>A corner of a face in metres: right, up, ahead.</summary>
    public static Vector3 Metres(Vector3 corner) => new(corner.X * PixelAcross, corner.Y * PixelUp, corner.Z * PixelAlong);

    /// <summary>
    /// What a click on the cart, or with <paramref name="bed"/> on its bed, hits: a box from the body's middle to its bumper or its tail, as high as
    /// the roof or as the bed and its load, <paramref name="floor"/> metres over its level's floor. It gives the click to the people in it.
    /// </summary>
    public static PickShape ClickBox(long id, bool bed, in Place cart, bool loaded, (int X, int Y, int Z) tile, double floor)
    {
        (double sin, double cos) = Math.SinCos(cart.Heading);
        double end = (bed ? Tail - Middle : Bumper - Middle) * PixelAlong, half = Width / 2;
        double east = end * sin, north = end * cos, aside = Math.Abs(half * cos), along = Math.Abs(half * sin);
        double middleEast = (cart.X - 0.5) * TileSpace.TileSize, middleNorth = (cart.Y - 0.5) * TileSpace.TileSize;
        double top = !bed ? Height : loaded ? BedHeight + LoadHeight : Math.Max(BedHeight, Rim * PixelUp);
        PickShape shape = PickShape.BoxOf(id, PickSurface.Billboard, tile.X, tile.Y, tile.Z,
            middleEast + Math.Min(0, east) - aside, middleNorth + Math.Min(0, north) - along, floor,
            middleEast + Math.Max(0, east) + aside, middleNorth + Math.Max(0, north) + along, floor + top, WorldScale.WallHeight);
        shape.Yields = true;
        return shape;
    }

    // how high a load is clicked over the bed's floor (metres): a crate's model
    private const float LoadHeight = 0.65f;

    /// <summary>
    /// The load tg draws on the bed: the one overlay of the cart's <paramref name="look"/> that is not of the cart's own icon and stands
    /// <see cref="LoadLift"/> pixels up (golfcart.dm, <c>generate_cargo_overlay</c>); none for an empty bed.
    /// </summary>
    public static TableRef Load(IAppearanceSource tables, AppearanceEntry look)
    {
        string own = tables.ResolveResource(look.Icon);
        foreach (TableRef reference in look.Overlays)
        {
            if (tables.TryGetAppearance(reference, out AppearanceEntry overlay) && overlay.PixelZ == LoadLift && tables.ResolveResource(overlay.Icon) != own)
                return reference;
        }
        return default;
    }

    public const int LoadLift = 11;

    /// <summary>Whether <paramref name="look"/> shows the open hood.</summary>
    public static bool HoodOpen(IAppearanceSource tables, AppearanceEntry look)
        => look.Overlays.Any(o => tables.TryGetAppearance(o, out AppearanceEntry overlay) && tables.ResolveString(overlay.IconState) == "hood");
}
