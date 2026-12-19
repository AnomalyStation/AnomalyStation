using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.World;

namespace Anomaly.Client.Shared;

/// <summary>One data HUD image of a host this frame, its picture placed in the host's 32-pixel icon square.</summary>
/// <param name="Host">The entity it is drawn over.</param>
/// <param name="Anchor">The world point over the host's drawn picture where the HUD stands (x, y, z in Godot's metres).</param>
/// <param name="Image">The image's composed picture.</param>
/// <param name="Left">Where the picture's left column falls in the icon square, pixels from the square's left.</param>
/// <param name="Top">Where the picture's top row falls in the icon square, pixels from the square's top.</param>
/// <param name="Bottom">The row under the picture's lowest drawn pixel, in the icon square's rows from its top.</param>
public readonly record struct DataHudPiece(long Host, System.Numerics.Vector3 Anchor, Raster Image, int Left, int Top, int Bottom);

/// <summary>
/// DEVIATION(DV1723): tg's data HUD images (icons/mob/huds/hud.dmi and antag_hud.dmi: health, status, job, implants, antagonist icons) are drawn
/// on the screen over their host's picture (Hud/DataHudView), not as pictures in the world: no light, shadow or ceiling touches them, and they
/// stand over the drawn top of a tall or short body (tg's get_hud_y_offset by the icon's height) at a size of their own.
/// DV231 (the owner, 2026-10-30): the security HUD's job icon (tg's ID_HUD, drawn by hud.dmi in the icon square's left 8 columns, rows 8-15
/// from the top: beside the neck), and the mindshield's frame tg draws on it, are drawn over the head's top right instead.
/// </summary>
public static class DataHudPlacement
{
    /// <summary>Pixels the job icon moves right and up.</summary>
    public const int JobShiftRight = 20, JobShiftUp = 15;

    /// <summary>The icon square's side, pixels (tg's ICON_SIZE_ALL).</summary>
    public const int IconSize = 32;

    /// <summary>The size of a HUD pixel at its host, metres, before the screen limits.</summary>
    public const float PixelMetres = 0.013f;

    /// <summary>The fewest and most screen pixels per HUD pixel on a 1080-pixel-high screen, before the HUD's scale.</summary>
    public const float MinScale = 1.3f, MaxScale = 2.6f;

    /// <summary>Screen pixels between the host's picture top and the HUD's lowest row, per HUD pixel.</summary>
    public const float Gap = 1f;

    /// <summary>True for tg's data HUD icon files (DEFAULT_HUDS_DMI and the antagonist HUD's).</summary>
    public static bool IsDataHudIcon(string icon)
        => icon != null && (icon.EndsWith("mob/huds/hud.dmi", StringComparison.Ordinal) || icon.EndsWith("mob/huds/antag_hud.dmi", StringComparison.Ordinal));

    /// <summary>
    /// The piece of a HUD image whose world picture is <paramref name="raster"/>: the picture holds the image's pixel_w and pixel_z (tg's offset of
    /// the HUD by its host's icon size), which are taken out, as the screen places the HUD over the drawn host itself; the job icon moves over
    /// the head (DV231). Null for a picture with nothing drawn.
    /// </summary>
    public static DataHudPiece? Piece(long host, System.Numerics.Vector3 anchor, ComposedRaster raster, int pixelW, int pixelZ)
    {
        Raster image = raster.Image;
        AtlasBuilder.TrimBounds(image, out int x, out int y, out int width, out int height);
        if (width == 0)
            return null;
        int left = -raster.OriginX - pixelW, top = -(image.Height - raster.OriginY - IconSize) + pixelZ;
        if (left + x >= 0 && left + x + width <= 8 && top + y >= 8 && top + y + height <= 16)
            (left, top) = (left + JobShiftRight, top - JobShiftUp);
        return new DataHudPiece(host, anchor, image, left, top, top + y + height);
    }

    /// <summary>Screen pixels per HUD pixel for <paramref name="pixelsPerMetre"/> at the host, on a screen <paramref name="screenHeight"/> pixels high.</summary>
    public static float Scale(float pixelsPerMetre, float screenHeight, float hudScale)
    {
        float screen = screenHeight / 1080f;
        return Math.Clamp(pixelsPerMetre * PixelMetres, MinScale * screen, MaxScale * screen) * hudScale;
    }

    /// <summary>
    /// The screen point of a piece's top left: the icon square's middle column over <paramref name="anchorX"/>, and the lowest row of all the host's
    /// pieces (<paramref name="bottom"/>) a gap over <paramref name="anchorY"/>.
    /// </summary>
    public static (float X, float Y) TopLeft(in DataHudPiece piece, int bottom, float anchorX, float anchorY, float scale)
        => (MathF.Round(anchorX + (piece.Left - IconSize / 2f) * scale), MathF.Round(anchorY - (bottom - piece.Top + Gap) * scale));

    /// <summary>The height of a host's HUD over its anchor, screen pixels: from its highest row to the gap under its lowest.</summary>
    public static float Height(int top, int bottom, float scale) => (bottom - top + Gap) * scale;
}
