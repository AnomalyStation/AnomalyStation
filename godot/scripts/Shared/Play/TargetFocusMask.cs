using Anomaly.Client.Shared.Icons;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

/// <summary>DV1105. Independent effects on the existing pick. Only bodies supply a part name.</summary>
internal readonly record struct TargetInk(bool Hologram, bool Outline, string PartName)
{
    public bool Visible => Hologram || Outline || PartName != null;

    public static TargetInk For(PlayOptions options, PickShape shape, AimZone zone, bool inReach)
    {
        if (shape == null)
            return default;
        // EntityLayer supplies this mask only for a body with targetable parts, irrespective of posture or health.
        bool body = shape.Surface == PickSurface.Billboard && shape.HitMask != null;
        bool Includes(TargetScope scope) => scope == TargetScope.All || scope == TargetScope.Bodies && body;
        return new TargetInk(Includes(options.TargetHologram), inReach && Includes(options.TargetOutline),
            options.TargetPartName && body ? TabInventory.PartName(zone) : null);
    }
}

// DEVIATION(DV1105): visual feedback for the existing pick. No target selection or hit testing here.
internal static class TargetFocusMask
{
    public static bool Matches(in PickHit hit, PickShape shape, in ClickTarget hover, VisionState vision)
        => (vision.Sight & SightFlags.Blind) == 0 && hit.Kind == TargetKind.Entity && hit.Id != 0
            && hit.Surface is PickSurface.Billboard or PickSurface.StaticProp or PickSurface.Piece
            && shape != null && shape.EntityId == hit.Id && shape.Surface == hit.Surface
            && shape.SpriteOpacity * 255 >= BillboardMath.PickAlpha
            && (shape.TileX, shape.TileY, shape.TileZ) == (hit.X, hit.Y, hit.Z)
            && hover.Kind == hit.Kind && hover.Id == hit.Id && hover.Picture == hit.Picture
            && hover.IconX == hit.IconX && hover.IconY == hit.IconY;

    // One byte per source texel, from the top. The same unclamped pixel centres and inverse root placement
    // as BodyZoneAim.ZoneAtPixel, including turned bodies. No paint on clear pixels or absent limbs.
    public static byte[] Zones(PickShape shape, BodyZoneMap map, Affine back)
    {
        Raster image = shape.Image;
        var zones = new byte[image.Width * image.Height];
        for (int row = 0; row < image.Height; ++row)
        for (int col = 0; col < image.Width; ++col)
        {
            int i = row * image.Width + col;
            if (image.Pixels[i * 4 + 3] < BillboardMath.PickAlpha)
                continue;
            var (x, y) = back.Apply(col - shape.OriginX + 0.5, image.Height - row - shape.OriginY - 0.5);
            int sx = (int)Math.Floor(x) + 1, sy = (int)Math.Floor(y) + 1;
            if (!map.IsAbsent(sx, sy))
                zones[i] = (byte)map.At(sx, sy);
        }
        return zones;
    }

    public static bool HasZone(PickShape shape, byte[] zones, in ClickTarget hover)
    {
        if (TabInventory.PartName(hover.Aim) == null || hover.Picture is not (int x, int y))
            return false;
        int col = x + shape.OriginX - 1, row = shape.Image.Height - y - shape.OriginY;
        if ((uint)col >= shape.Image.Width || (uint)row >= shape.Image.Height)
            return false;
        int index = row * shape.Image.Width + col;
        int threshold = shape.SpriteBlended || shape.SpriteOpacity < 0.999f ? BillboardMath.PickAlpha : BillboardMath.SpriteEdgeAlpha;
        return zones[index] == (byte)hover.Aim && shape.Image.Pixels[index * 4 + 3] * shape.SpriteOpacity >= threshold;
    }
}
