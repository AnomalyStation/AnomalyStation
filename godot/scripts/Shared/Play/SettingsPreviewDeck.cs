using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

/// <summary>Pixel geometry for the original lobby picture and the current minimap. No stored map data.</summary>
internal readonly record struct SettingsPreviewDeck(HudRect Source, HudRect Destination, float PixelsPerTile,
    float CenterX, float CenterY, float PlayerX, float PlayerY)
{
    /// <summary>Centered source crop for an aspect-preserving cover of the space beside the HUD.</summary>
    public static HudRect Cover(float width, float height, HudRect target)
    {
        if (width <= 0 || height <= 0 || target.Width <= 0 || target.Height <= 0)
            return default;
        float scale = Math.Min(width / target.Width, height / target.Height);
        float w = target.Width * scale, h = target.Height * scale;
        return new HudRect((width - w) / 2, (height - h) / 2, w, h);
    }

    // Follow retains the last texture while hidden. A cached level by itself never grants a preview.
    public static bool Available(MinimapMessage map, int level, bool visible, float x, float y, float heading) =>
        visible && level > 0 && map is { Width: > 0, Height: > 0, PixelRuns.Count: > 0, Colours.Count: > 0 } && map.Z == level
        && float.IsFinite(heading) && x >= map.MinX - 0.5f && x < map.MinX + map.Width - 0.5f
        && y >= map.MinY - 0.5f && y < map.MinY + map.Height - 0.5f;

    /// <summary>Clip the existing north-up texture to the panel. Tile coordinates address pixel centers.</summary>
    public static SettingsPreviewDeck Project(MinimapMessage map, float x, float y, HudRect panel, float pixelsPerTile)
    {
        if (map == null || panel.Width <= 0 || panel.Height <= 0 || pixelsPerTile <= 0)
            return default;
        float cx = panel.Left + panel.Width / 2, cy = panel.Top + panel.Height / 2;
        float originX = cx + (map.MinX - 0.5f - x) * pixelsPerTile;
        float originY = cy + (y - (map.MinY + map.Height - 0.5f)) * pixelsPerTile;
        float left = Math.Max(panel.Left, originX), top = Math.Max(panel.Top, originY);
        float right = Math.Min(panel.Right, originX + map.Width * pixelsPerTile);
        float bottom = Math.Min(panel.Bottom, originY + map.Height * pixelsPerTile);
        if (right <= left || bottom <= top)
            return default;
        var destination = new HudRect(left, top, right - left, bottom - top);
        var source = new HudRect((left - originX) / pixelsPerTile, (top - originY) / pixelsPerTile,
            destination.Width / pixelsPerTile, destination.Height / pixelsPerTile);
        return new SettingsPreviewDeck(source, destination, pixelsPerTile, cx, cy, x, y);
    }

    public (float X, float Y) ToPanel(float x, float y) =>
        (CenterX + (x - PlayerX) * PixelsPerTile, CenterY + (PlayerY - y) * PixelsPerTile);
}
