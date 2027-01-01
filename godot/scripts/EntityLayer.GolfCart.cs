using Godot;
using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Play;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;

namespace Anomaly.Client;

// DEVIATION(DV1747): the golf cart as one body (GolfCart, GolfCartBody). tg's cart and its bed are two entities a tile apart; the body stands
// between the places the two are drawn at, and the load and the people on the cart are placed from it, so all of it moves as one.
public partial class EntityLayer
{
    private sealed class Cart
    {
        public Entry Front, Bed;
        public GolfCartBody Body;
        public GolfCart.Place Place;
        public float Floor; // metres, under its middle
        public bool Placed, Loaded;
        public bool Drawn, Shown; // its body stands for both halves; in sight

        // The half a mob rides: the one he is buckled to.
        public bool Carries(in EntityState mob, out bool onBed)
        {
            long seat = RiderPose.MountId(mob);
            onBed = Bed != null && seat == Bed.Entity.Id;
            return Placed && (onBed || seat == Front.Entity.Id);
        }

        // DV1769: whether this bed says that it hangs on this cart, wherever the two stand.
        public bool Tows(Entry bed) => bed.Entity.State.Mount == Front.Entity.Id;
    }

    private readonly List<Cart> _carts = new();
    private readonly List<Entry> _cartBeds = new();

    /// <summary>Where the own body's feet are on the golf cart it rides, for the first-person eye (<see cref="GolfCart.RiderEye"/>); null off a cart.</summary>
    public Vector3? OwnCartSpot { get; private set; }

    private void NoteCart(Entry e)
    {
        if (GolfCart.IsFront(e.Entity.TypePath))
            _carts.Add(e.Cart = new Cart { Front = e });
        else if (GolfCart.IsBed(e.Entity.TypePath))
            _cartBeds.Add(e);
    }

    private void ForgetCart(Entry e)
    {
        if (e.Cart is Cart cart)
        {
            if (e == cart.Front)
            {
                cart.Body?.QueueFree();
                MapHost?.DropCargo(e.Entity.Id);
                _carts.Remove(cart);
                if (cart.Bed != null)
                    cart.Bed.Cart = null;
            }
            else
                cart.Bed = null;
        }
        _cartBeds.Remove(e);
    }

    // Before the frame's entities: where each cart is now, whatever order its halves and its riders come in.
    private void PlaceCarts(double renderTick)
    {
        OwnCartSpot = null;
        foreach (Cart cart in _carts)
        {
            EntityState front = cart.Front.Entity.State;
            (int aheadX, int aheadY) = GolfCart.Ahead(front.Dir);
            if (cart.Bed == null || !cart.Tows(cart.Bed) && cart.Bed.Entity.State is var had && (had.Z != front.Z || Math.Abs(had.X - front.X) + Math.Abs(had.Y - front.Y) > 2))
            {
                if (cart.Bed != null)
                    cart.Bed.Cart = null;
                cart.Bed = _cartBeds.Find(b => b.Cart == null && cart.Tows(b))
                    ?? _cartBeds.Find(b => b.Cart == null && (b.Entity.State.X, b.Entity.State.Y, b.Entity.State.Z) == (front.X - aheadX, front.Y - aheadY, front.Z));
                if (cart.Bed != null)
                    cart.Bed.Cart = cart;
            }
            cart.Placed = TryPose(cart.Front.Entity, renderTick, out RenderPose pose);
            if (!cart.Placed)
            {
                HideCart(cart);
                continue;
            }
            cart.Floor = FloorUnder(pose);
            (double, double)? behind = null;
            if (cart.Bed != null && TryPose(cart.Bed.Entity, renderTick, out RenderPose bed))
            {
                behind = (bed.X, bed.Y);
                cart.Floor = (cart.Floor + FloorUnder(bed)) / 2; // on a flight the body stands level, midway between the heights of its two ends
            }
            cart.Place = GolfCart.PlaceOf(pose.Dir, pose.X, pose.Y, behind);
        }
    }

    // The height of the floor or of the flight that a half of a cart stands on.
    private float FloorUnder(in RenderPose half)
        => TileSpace.WorldY(half.Z) + half.Rise + (RampOn != null && RampOn(half.X, half.Y, half.Z, out float ramp) ? ramp : 0f);

    // The cart a mob is buckled to, and where its feet are on it: in the seat, or on the bed.
    private Cart CartUnder(Entry e, in RenderPose pose, out Vector3 feet, out bool onBed)
    {
        feet = default;
        onBed = false;
        if (_carts.Count == 0 || !e.Entity.IsMob() || !PostureBits.IsBuckled(e.Entity.State.Posture))
            return null;
        EntityState at = e.Entity.State;
        foreach (Cart cart in _carts)
        {
            if (!cart.Carries(at, out onBed))
                continue;
            int side = 0;
            if (onBed && !PostureBits.IsLying(pose.Posture) && _tables.TryGetAppearance(at.Appearance, out AppearanceEntry look))
                side = GolfCart.PassengerSide(cart.Front.Entity.State.Dir, look.PixelX);
            (double x, double y) = onBed ? GolfCart.Bed(cart.Place, side) : GolfCart.Seat(cart.Place);
            feet = new Vector3(GolfCartBody.TileX(x), cart.Floor + (onBed ? GolfCart.BedHeight : GolfCart.SeatHeight), GolfCartBody.TileZ(y));
            return cart;
        }
        return null;
    }

    // The body, and the load on its bed; the bed itself is part of it. False: the body has no pictures yet (its icon still loads) or never (an icon
    // that is not the cart's), and both halves are drawn as any thing is.
    private bool UpdateCart(Entry e, Cart cart, double now)
    {
        if (e == cart.Bed)
        {
            if (cart.Drawn && e.Billboard != null)
                e.Billboard.Shown = false;
            return cart.Drawn;
        }
        if (Textures == null || !_tables.TryGetAppearance(e.Entity.State.Appearance, out AppearanceEntry look))
            return HideCart(cart);
        if (Textures.Library.TryGetIcon(_tables.ResolveResource(look.Icon), out IIcon icon))
        {
            cart.Body ??= GolfCartBody.Create(this);
            if (!cart.Body.Show(icon, now, look.Rgba, GolfCart.HoodOpen(_tables, look)))
                return HideCart(cart);
        }
        else if (!cart.Drawn)
            return false; // (a drawn one keeps its pictures until the new icon is in)
        bool seen = Sees(InSight, e) || cart.Bed != null && Sees(InSight, cart.Bed);
        bool viewOnly = !seen && InMapView != null && (Sees(InMapView, e) || cart.Bed != null && Sees(InMapView, cart.Bed));
        cart.Drawn = true;
        cart.Shown = seen || viewOnly;
        Transform3D at = GolfCartBody.At(cart.Place, cart.Floor);
        cart.Body.Transform = at;
        cart.Body.Visible = cart.Shown;
        bool driving = _entries.TryGetValue(_ownId, out Entry own) && PostureBits.IsBuckled(own.Entity.State.Posture) && cart.Carries(own.Entity.State, out bool onBed) && !onBed;
        cart.Body.ShowGlass(!(driving && _hideOwn)); // his eye is at the windshield
        MapViewSight.Apply(cart.Body, viewOnly);

        TableRef load = GolfCart.Load(_tables, look);
        cart.Loaded = !load.IsNone;
        bool modelled = false;
        if (cart.Loaded)
            modelled = MapHost?.ShowCargo(e.Entity.Id, _tables, load, at.TranslatedLocal(new Vector3(0f, GolfCart.BedHeight, GolfCart.BedBack)), cart.Shown, viewOnly) == true;
        else
            MapHost?.DropCargo(e.Entity.Id);
        ShowLoadPicture(cart, load, !cart.Loaded || modelled ? null : now);
        return true;
    }

    private static bool Sees(Func<float, float, int, bool> sight, Entry e)
        => sight == null || sight(e.Entity.State.X, e.Entity.State.Y, e.Entity.State.Z);

    private bool HideCart(Cart cart)
    {
        cart.Drawn = cart.Shown = false;
        if (cart.Body != null)
            cart.Body.Visible = false;
        MapHost?.DropCargo(cart.Front.Entity.Id);
        return false;
    }

    // A load no model draws is tg's picture of it, standing on the bed; the cart's own node carries it, as nothing else of the cart is a picture.
    private void ShowLoadPicture(Cart cart, TableRef load, double? now)
    {
        Entry e = cart.Front;
        if (now is not double seconds || e.Billboard == null && !EnsureBillboard(e) || !Textures.TryGet(_tables, load, ByondDir.South, seconds, out ComposedRaster raster, out GodotPicture picture))
        {
            if (e.Billboard != null)
                e.Billboard.Shown = false;
            return;
        }
        (double x, double y) = GolfCart.Bed(cart.Place);
        e.Billboard.LiesFlat = false;
        e.Billboard.FacesEye = false;
        e.Billboard.SetPicture(raster, picture, false, restAtTileScale: true); // on its lowest pixels: tg's lift of the load is in the picture
        e.Billboard.SetDepthRank(0f, false);
        e.Billboard.At = new Vector3(GolfCartBody.TileX(x), cart.Floor + GolfCart.BedHeight, GolfCartBody.TileZ(y)) - e.LastPosition;
        e.Billboard.Shown = true;
    }

    // Where the burst of a hit on a thing starts from: its picture, or the half of a cart, which may have none, in sight or not.
    private static Vector3 HitOrigin(Entry e) => e.Cart is { Drawn: true } ? e.LastPosition : e.Billboard.GlobalPosition;

    // What a click on the cart or on its bed hits: that half of the body.
    private static PickShape CartShape(Entry e)
    {
        Cart cart = e.Cart;
        return GolfCart.ClickBox(e.Entity.Id, e == cart.Bed, cart.Place, cart.Loaded, ((int)Math.Round(e.Pose.X), (int)Math.Round(e.Pose.Y), e.Pose.Z), cart.Floor - TileSpace.WorldY(e.Pose.Z));
    }

    /// <summary>The part of a drawn body that belongs to entity <paramref name="id"/> and the picture on it, for the aim's outline; null for any other thing.</summary>
    internal MeshInstance3D BodyPart(long id, out Texture2D picture)
    {
        picture = null;
        if (!_entries.TryGetValue(id, out Entry e) || e.Cart is not { Shown: true, Body: { } body } cart)
            return null;
        picture = body.Picture;
        return body.PartOf(e == cart.Bed);
    }
}
