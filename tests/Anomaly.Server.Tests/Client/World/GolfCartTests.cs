using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Play;
using Anomaly.Client.Shared.World;
using Anomaly.Server.Tests.Client.Interaction;

namespace Anomaly.Server.Tests.Client.World;

/// <summary>DV1747: the golf cart as one body two tiles long that turns only with the cart, its load and its people on it.</summary>
public class GolfCartTests
{
    private const long Front = 7, Bed = 8, Rider = 9;

    public static readonly TheoryData<byte> Directions = new() { ByondDir.North, ByondDir.South, ByondDir.East, ByondDir.West };

    private static string Source(string file, [CallerFilePath] string here = "")
    {
        string dir = Path.GetDirectoryName(here);
        while (dir != null && !File.Exists(Path.Combine(dir, "AnomalyStation.sln")))
            dir = Path.GetDirectoryName(dir);
        Assert.NotNull(dir);
        return File.ReadAllText(Path.Combine(dir, "godot", file));
    }

    // the cart with its front on (x, y)
    private static GolfCart.Place Stand(byte dir, double x = 5, double y = 5)
    {
        (int aheadX, int aheadY) = GolfCart.Ahead(dir);
        return GolfCart.PlaceOf(dir, x, y, (x - aheadX, y - aheadY));
    }

    // a point of tile coordinates in the body's own frame: metres ahead of its middle and right of it
    private static (double Ahead, double Right) InBody(in GolfCart.Place cart, (double X, double Y) at)
    {
        (double sin, double cos) = Math.SinCos(cart.Heading);
        double east = (at.X - cart.X) * TileSpace.TileSize, north = (at.Y - cart.Y) * TileSpace.TileSize;
        return (east * sin + north * cos, east * cos - north * sin);
    }

    [Theory]
    [MemberData(nameof(Directions))]
    public void The_body_stands_over_both_tiles_in_the_carts_own_direction(byte dir)
    {
        (int aheadX, int aheadY) = GolfCart.Ahead(dir);
        GolfCart.Place cart = Stand(dir);
        Assert.Equal((5 - aheadX / 2.0, 5 - aheadY / 2.0), (cart.X, cart.Y));
        (double x, double y) = cart.At(1, 0);
        Assert.Equal((aheadX, aheadY), ((int)Math.Round((x - cart.X) * TileSpace.TileSize), (int)Math.Round((y - cart.Y) * TileSpace.TileSize)));
        // the same without its bed (not sent yet, or on another level)
        GolfCart.Place alone = GolfCart.PlaceOf(dir, 5, 5, null);
        Assert.Equal((cart.X, cart.Y), (alone.X, alone.Y));
        Assert.Equal(0, Math.Sin(cart.Heading - alone.Heading), 9);
    }

    [Theory]
    [MemberData(nameof(Directions))]
    public void The_load_keeps_its_place_on_the_bed_while_the_cart_drives_and_turns(byte dir)
    {
        (int aheadX, int aheadY) = GolfCart.Ahead(dir);
        (int turnX, int turnY) = (aheadY, -aheadX); // a right turn
        GolfCart.Place last = Stand(dir);
        for (int step = 0; step <= 40; step++)
        {
            // a tile straight on, then a tile round the corner; the bed goes to where the front was
            double t = Math.Min(1, step / 20.0), u = Math.Max(0, step / 20.0 - 1);
            (double X, double Y) front = (5 + t * aheadX + u * turnX, 5 + t * aheadY + u * turnY);
            (double X, double Y) bed = (5 + (t + u - 1) * aheadX, 5 + (t + u - 1) * aheadY);
            GolfCart.Place cart = GolfCart.PlaceOf(dir, front.X, front.Y, bed);
            (double ahead, double right) = InBody(cart, GolfCart.Bed(cart));
            Assert.Equal(-GolfCart.BedBack, ahead, 6);
            Assert.Equal(0, right, 6);
            Assert.Equal(GolfCart.SeatForward, InBody(cart, GolfCart.Seat(cart)).Ahead, 6);
            // no jump and no swing back: a twentieth of a tile and a twentieth of a corner at a time
            Assert.True(Math.Abs(cart.X - last.X) + Math.Abs(cart.Y - last.Y) < 0.11, $"step {step}: from {last} to {cart}");
            double turned = Math.Atan2(Math.Sin(cart.Heading - last.Heading), Math.Cos(cart.Heading - last.Heading));
            Assert.InRange(turned, -1e-9, 0.11);
            last = cart;
        }
        Assert.Equal(GolfCart.Ahead(dir) switch { (0, 1) => (1, 0), (1, 0) => (0, -1), (0, -1) => (-1, 0), _ => (0, 1) },
            ((int)Math.Round(Math.Sin(last.Heading)), (int)Math.Round(Math.Cos(last.Heading))));
    }

    [Fact]
    public void Nothing_that_draws_the_body_knows_the_eye()
    {
        // its place comes from the cart's two halves alone (PlaceOf); its shaders keep the mesh where the node stands, and move no corner to the camera
        foreach (string shader in new[] { "foam_volume.gdshader", "foam_volume_translucent.gdshader", "foam_volume.gdshaderinc" })
            Assert.DoesNotContain("MODELVIEW_MATRIX", Source("shaders/" + shader));
        foreach (string file in new[] { "scripts/Render/GolfCartBody.cs", "scripts/EntityLayer.GolfCart.cs", "scripts/Shared/World/GolfCart.cs" })
        {
            string code = Source(file);
            Assert.All(new[] { "Camera", "_eyeWorld", "viewer", "ChooseDir" }, word => Assert.DoesNotContain(word, code));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_faces_make_a_closed_cart_of_tgs_pictures(bool hoodOpen)
    {
        List<GolfCart.Face> faces = GolfCart.Faces(hoodOpen).ToList();
        Assert.Equal(hoodOpen, faces.Any(f => f.State == "hood"));
        Assert.Single(faces, f => f.Part == GolfCart.Part.Glass);
        foreach (GolfCart.Face face in faces)
        {
            foreach (Vector3 corner in new[] { face.LowerLeft, face.LowerRight, face.UpperRight, face.UpperLeft }.Select(GolfCart.Metres))
            {
                Assert.InRange(Math.Abs(corner.X), 0, GolfCart.Width / 2 + 1e-4);
                Assert.InRange(corner.Y, 0, GolfCart.Height + 1e-4);
                Assert.InRange(Math.Abs(corner.Z), 0, GolfCart.Length * 0.6);
            }
            (float left, float top, float right, float bottom) = GolfCart.Uv(face);
            Assert.True(0 <= left && left < right && right <= 1 && 0 <= top && top < bottom && bottom <= 1, face.ToString());
        }
        // each side has its own picture, seen from outside: the cart faces right on its right side and left on its left one
        Assert.All(faces.Where(f => f.Dir == ByondDir.East), f => Assert.True(f.LowerLeft.X > 0 && f.LowerRight.Z > f.LowerLeft.Z));
        Assert.All(faces.Where(f => f.Dir == ByondDir.West), f => Assert.True(f.LowerLeft.X < 0 && f.LowerRight.Z < f.LowerLeft.Z));
        // the bed's floor is a level face where the load stands, wide and long enough for a crate's model (1.0 by 0.78 m)
        GolfCart.Face floor = Assert.Single(faces, f => f.Part == GolfCart.Part.Bed && f.LowerLeft.Y == f.UpperLeft.Y && f.LowerLeft.Z < f.UpperLeft.Z);
        Vector3 from = GolfCart.Metres(floor.LowerLeft), to = GolfCart.Metres(floor.UpperRight);
        Assert.Equal(GolfCart.BedHeight, from.Y, 4);
        Assert.True(from.Z < -GolfCart.BedBack - 0.5 && to.Z > -GolfCart.BedBack + 0.5 && to.X - from.X > 1.0, $"{from} to {to}");
    }

    [Theory]
    [InlineData("icons/obj/toys/golfcart_split.dmi", false)]
    [InlineData("icons/obj/toys/golfcart_split.dmi", true)]
    [InlineData("icons/obj/toys/golfcart_hotrod_split.dmi", false)]
    [InlineData("icons/obj/toys/golfcart_hotrod_split.dmi", true)]
    public void Its_faces_meet_without_a_gap_and_nothing_stands_free(string file, bool hoodOpen)
    {
        string root = Anomaly.Server.Tests.M3Maps.I1d.MetaPictureTests.IconRoot();
        if (root == null)
            return; // no tg icons here
        Assert.True(new IconLibrary(new DirectoryIconFiles(root)).TryGetIcon(file, out IIcon icon));
        Raster sheet = GolfCart.Sheet(icon, 0);
        Assert.NotNull(sheet);
        List<GolfCart.Face> faces = GolfCart.Faces(hoodOpen).Where(f => f.Part != GolfCart.Part.Glass).ToList();
        float half = faces.Max(f => f.LowerLeft.X);

        // what is drawn at a point of a face: u from its left to its right, v from its lower to its upper edge
        bool Drawn(in GolfCart.Face face, float u, float v)
        {
            (float left, float top, float right, float bottom) = GolfCart.Uv(face);
            int x = (int)((left + (right - left) * u) * sheet.Width), y = (int)((bottom + (top - bottom) * v) * sheet.Height);
            return sheet.Pixels[(y * sheet.Width + x) * 4 + 3] > 127;
        }

        foreach (float side in new[] { half, -half })
        {
            // the cart seen exactly from this side, four cells to a pixel: where one of the side's own faces is drawn
            const int cells = 4, width = 64 * cells, height = 40 * cells;
            var seen = new bool[width, height];
            foreach (GolfCart.Face face in faces.Where(f => f.LowerLeft.X == side && f.LowerRight.X == side))
            {
                for (int y = 0; y < height; y++)
                {
                    float v = ((y + 0.5f) / cells - face.LowerLeft.Y) / (face.UpperLeft.Y - face.LowerLeft.Y);
                    if (v is < 0 or >= 1)
                        continue;
                    float left = face.LowerLeft.Z + (face.UpperLeft.Z - face.LowerLeft.Z) * v, right = face.LowerRight.Z + (face.UpperRight.Z - face.LowerRight.Z) * v;
                    for (int x = 0; x < width; x++)
                    {
                        float u = ((x + 0.5f) / cells - 32 - left) / (right - left);
                        seen[x, y] |= u is >= 0 and < 1 && Drawn(face, u, v);
                    }
                }
            }

            // a face across the cart is drawn up to its edge on this side, and the side is drawn there too, less than a pixel away
            foreach (GolfCart.Face face in faces.Where(f => f.LowerLeft.X != f.LowerRight.X && (f.LowerLeft.X == side || f.LowerRight.X == side)))
            {
                bool first = face.LowerLeft.X == side;
                (Vector3 low, Vector3 high) = first ? (face.LowerLeft, face.UpperLeft) : (face.LowerRight, face.UpperRight);
                for (float v = 0.02f; v < 1; v += 0.04f)
                {
                    Vector3 at = Vector3.Lerp(low, high, v);
                    Assert.True(Drawn(face, first ? 0.001f : 0.999f, v), $"{face} is not drawn at its edge, {at}");
                    int x = (int)((at.Z + 32) * cells), y = (int)(at.Y * cells);
                    bool beside = Enumerable.Range(-cells + 1, 2 * cells - 1).Any(dx => Enumerable.Range(-cells + 1, 2 * cells - 1)
                        .Any(dy => x + dx is >= 0 and < width && y + dy is >= 0 and < height && seen[x + dx, y + dy]));
                    Assert.True(beside, $"{face} has a gap to the side at {at}");
                }
            }

            // and all of the side hangs together: no pixel of a post, the wheel or the hood is left standing by itself
            var parts = new List<int>();
            var stack = new Stack<(int X, int Y)>();
            for (int i = 0; i < width * height; i++)
            {
                if (!seen[i % width, i / width])
                    continue;
                int size = 0;
                stack.Push((i % width, i / width));
                seen[i % width, i / width] = false;
                while (stack.TryPop(out (int X, int Y) at))
                {
                    size++;
                    foreach ((int x, int y) in new[] { (at.X + 1, at.Y), (at.X - 1, at.Y), (at.X, at.Y + 1), (at.X, at.Y - 1) })
                    {
                        if (x < 0 || y < 0 || x >= width || y >= height || !seen[x, y])
                            continue;
                        seen[x, y] = false;
                        stack.Push((x, y));
                    }
                }
                parts.Add(size);
            }
            Assert.True(parts.Count == 1, $"the side is in {parts.Count} parts, of {string.Join(", ", parts)} cells");
        }
    }

    [Fact]
    public void Its_people_turn_with_the_body_at_any_angle()
    {
        for (int degrees = 0; degrees < 360; degrees += 15)
        {
            double heading = degrees * Math.PI / 180;
            GolfCart.Place cart = GolfCart.PlaceOf(ByondDir.North, 5, 5, (5 - Math.Sin(heading), 5 - Math.Cos(heading)));
            Assert.Equal(0, Math.Sin(cart.Heading - heading), 9);
            Assert.Equal(5 - Math.Sin(heading) / 2, cart.X, 9);
            Assert.Equal(5 - Math.Cos(heading) / 2, cart.Y, 9);
            // tg's quarter for this heading, whichever of two it is at a diagonal: who faces ahead does, who faces back does
            foreach (byte dir in new[] { ByondDir.North, ByondDir.East, ByondDir.South, ByondDir.West })
            {
                double ahead = GolfCart.RiderYaw(cart, dir, dir) / 256.0 * Math.Tau;
                Assert.InRange(Math.Cos(ahead - heading), Math.Cos(0.03), 1);
                double back = GolfCart.RiderYaw(cart, dir, Opposite(dir)) / 256.0 * Math.Tau;
                Assert.InRange(Math.Cos(back - heading), -1, -Math.Cos(0.03));
            }
        }

        static byte Opposite(byte dir) => dir switch { ByondDir.North => ByondDir.South, ByondDir.South => ByondDir.North, ByondDir.East => ByondDir.West, _ => ByondDir.East };
    }

    [Theory]
    [MemberData(nameof(Directions))]
    public void The_own_eye_goes_with_the_seat_in_first_person_only(byte dir)
    {
        GolfCart.Place cart = Stand(dir);
        (double X, double Y) seat = GolfCart.Seat(cart), tile = (5, 5); // tg keeps the driver on the front's tile, over whose middle the eye is
        float before = GolfCart.RiderEye;
        try
        {
            double Back(float value, bool firstPerson) // how many metres behind the middle of the tile the eye is
            {
                GolfCart.RiderEye = value;
                double share = GolfCart.EyeShare(firstPerson);
                (double ahead, double right) = InBody(cart, (tile.X + (seat.X - tile.X) * share, tile.Y + (seat.Y - tile.Y) * share));
                Assert.Equal(0, right, 6);
                return InBody(cart, tile).Ahead - ahead;
            }
            Assert.Equal(0, Back(0, true), 6);
            Assert.Equal(0.35, Back(0.5f, true), 5);
            Assert.Equal(0.7, Back(1, true), 5);
            Assert.Equal(0, Back(1, false), 6);
        }
        finally
        {
            GolfCart.RiderEye = before;
        }

        // the seat is known in the frame the eye is placed in, and finding it asks nowhere whether the own body is drawn: in first person it is not
        string layer = Source("scripts/EntityLayer.cs"), scene = Source("scripts/GameScene.cs"), carts = Source("scripts/EntityLayer.GolfCart.cs");
        string upToTheSeat = Between(layer, "        PlaceCarts(renderTick);", "OwnCartSpot = position;");
        Assert.Contains("foreach (Entry e in _list)", upToTheSeat);
        Assert.DoesNotContain("hideOwn", upToTheSeat, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hideOwn", Between(carts, "private Cart CartUnder(", "return null;\n    }\n"), StringComparison.OrdinalIgnoreCase);
        string upToTheEye = Between(scene, "_entities.Update(", "_rig.UpdateRig(");
        Assert.Contains("_entities.OwnCartSpot is Vector3 rides", upToTheEye);
        Assert.Contains("feet = feet.Lerp(rides, GolfCart.EyeShare(_rig.Mode == CameraMode.FirstPerson));", upToTheEye);

        static string Between(string code, string from, string to)
        {
            int start = code.IndexOf(from, StringComparison.Ordinal), end = start < 0 ? -1 : code.IndexOf(to, start, StringComparison.Ordinal);
            Assert.True(end > start, $"no \"{from}\" with \"{to}\" after it");
            return code[start..end];
        }
    }

    [Theory]
    [MemberData(nameof(Directions))]
    public void A_click_hits_the_half_it_is_aimed_at_and_the_people_on_it(byte dir)
    {
        (int aheadX, int aheadY) = GolfCart.Ahead(dir);
        GolfCart.Place cart = Stand(dir);
        (int X, int Y) bedTile = (5 - aheadX, 5 - aheadY);
        PickShape front = GolfCart.ClickBox(Front, false, cart, false, (5, 5, 1), 0), bed = GolfCart.ClickBox(Bed, true, cart, false, (bedTile.X, bedTile.Y, 1), 0);

        long Hit(double ahead, double up, double fromAhead, double fromRight, params PickShape[] shapes)
        {
            var world = new PickFixture();
            world.Moving.AddRange(shapes);
            (double x, double y) = cart.At(ahead, 0);
            (double eyeX, double eyeY) = cart.At(fromAhead, fromRight);
            double toEast = (x - 0.5) * 2, toNorth = (y - 0.5) * 2, east = (eyeX - 0.5) * 2, north = (eyeY - 0.5) * 2;
            double de = toEast - east, dn = toNorth - north, du = up - 1.3, length = Math.Sqrt(de * de + dn * dn + du * du);
            return new WorldPicker(world).Pick(new PickRay(east, north, 1.3, 1, de / length, dn / length, du / length, 12), 0).Id;
        }

        foreach (double side in new[] { -3.0, 3.0 })
        {
            Assert.Equal(Front, Hit(1, 0.5, 1, side, front, bed)); // beside the wheel
            Assert.Equal(Bed, Hit(-1, 0.5, -1, side, front, bed));
        }
        Assert.Equal(Front, Hit(1.6, 0.5, 5, 0, front, bed)); // from before it
        Assert.Equal(Bed, Hit(-1.8, 0.5, -5, 0, front, bed)); // from behind
        // over the low bed the click passes, but for a load
        Assert.NotEqual(Bed, Hit(-1, 1.1, -1, 3, front, bed));
        PickShape loaded = GolfCart.ClickBox(Bed, true, cart, true, (bedTile.X, bedTile.Y, 1), 0);
        Assert.Equal(Bed, Hit(-1, 1.1, -1, 3, front, loaded));

        // the driver in the seat and a passenger on the bed take the click from the body around them
        PickShape Person((double X, double Y) at, (int X, int Y) tile, double up)
            => PickShape.StandingPicture(Rider, PickSurface.Billboard, tile.X, tile.Y, 1, (at.X - 0.5) * 2, (at.Y - 0.5) * 2, up,
                SpriteRect.Of(32, 32, 0, 0).AsItem(WorldScale.MobScale, 0), Raster.Solid(32, 32, 0xFFFFFFFF), 0, 0);
        Assert.Equal(Rider, Hit(GolfCart.SeatForward, 1.2, GolfCart.SeatForward, 3, front, bed, Person(GolfCart.Seat(cart), (5, 5), GolfCart.SeatHeight)));
        Assert.Equal(Rider, Hit(-GolfCart.BedBack, 1.2, -GolfCart.BedBack, 3, front, bed, Person(GolfCart.Bed(cart), bedTile, GolfCart.BedHeight)));
    }

    [Theory] // golfcart_rear.dm, passenger_offsets: the first passenger's and the second's pixel_x for each way the bed faces
    [InlineData(ByondDir.North, -4, 4)]
    [InlineData(ByondDir.South, 4, -4)]
    [InlineData(ByondDir.East, 4, -8)]
    [InlineData(ByondDir.West, -4, 8)]
    public void Two_passengers_stand_side_by_side_whichever_way_the_cart_faces(byte dir, int first, int second)
    {
        Assert.Equal((-1, 1), (GolfCart.PassengerSide(dir, first), GolfCart.PassengerSide(dir, second)));
        GolfCart.Place cart = Stand(dir);
        (double ahead, double right) = InBody(cart, GolfCart.Bed(cart, 1));
        Assert.Equal(-GolfCart.BedBack, ahead, 6);
        Assert.Equal(GolfCart.PassengerAside, right, 6);
    }

    [Theory]
    [InlineData("/obj/vehicle/ridden/golfcart", true, false)]
    [InlineData("/obj/vehicle/ridden/golfcart/loaded", true, false)]
    [InlineData("/obj/golfcart_rear", false, true)]
    [InlineData("/obj/vehicle/ridden/scooter", false, false)]
    [InlineData(null, false, false)]
    public void Only_the_cart_is_drawn_so_and_never_in_the_batch(string path, bool front, bool bed)
    {
        Assert.Equal((front, bed), (GolfCart.IsFront(path), GolfCart.IsBed(path)));
        if (front || bed)
            Assert.False(StaticPropRule.IsCandidate(path, hasPos: false));
    }
}
