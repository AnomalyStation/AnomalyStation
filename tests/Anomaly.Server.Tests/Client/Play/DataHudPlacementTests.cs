using System.Numerics;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;

namespace Anomaly.Server.Tests.Client.Play;

/// <summary>
/// DV1723: tg's data HUD images are placed on the screen in their icon square, without tg's offset by the host's size; DV231: the security HUD's
/// job icon is drawn over the head's top right, the other images stay at tg's pixels.
/// </summary>
public class DataHudPlacementTests
{
    // a picture of width x height with the given box drawn (rows from the top), the icon square's lower left at (originX, originY)
    private static ComposedRaster Picture(int width, int height, int originX, int originY, int left, int top, int boxWidth, int boxHeight)
    {
        var image = new Raster(width, height);
        for (int row = top; row < top + boxHeight; row++)
            for (int col = left; col < left + boxWidth; col++)
                image.Pixels[(row * width + col) * 4 + 3] = 255;
        return new ComposedRaster { Image = image, OriginX = originX, OriginY = originY };
    }

    private static (int Left, int Top, int Bottom) Place(ComposedRaster picture, int pixelW = 0, int pixelZ = 0)
    {
        DataHudPiece piece = DataHudPlacement.Piece(1, Vector3.Zero, picture, pixelW, pixelZ) ?? throw new InvalidOperationException("nothing drawn");
        return (piece.Left, piece.Top, piece.Bottom);
    }

    [Fact]
    public void The_job_icon_moves_over_the_head_and_the_other_hud_images_stay()
    {
        Assert.Equal((DataHudPlacement.JobShiftRight, -DataHudPlacement.JobShiftUp, 16 - DataHudPlacement.JobShiftUp), Place(Picture(32, 32, 0, 0, 0, 8, 8, 8))); // hudmedicaldoctor
        Assert.Equal((DataHudPlacement.JobShiftRight, -32 - DataHudPlacement.JobShiftUp, 16 - DataHudPlacement.JobShiftUp), Place(Picture(32, 64, 0, 0, 0, 40, 8, 8))); // a taller picture
        Assert.Equal((0, 0, 3), Place(Picture(32, 32, 0, 0, 8, 0, 15, 3))); // hudhealth100
        Assert.Equal((0, 0, 23), Place(Picture(32, 32, 0, 0, 0, 15, 8, 8))); // hudwanted
        Assert.Null(DataHudPlacement.Piece(1, Vector3.Zero, Picture(32, 32, 0, 0, 0, 0, 0, 0), 0, 0)); // nothing drawn
    }

    [Fact]
    public void Tgs_offset_by_the_hosts_size_is_taken_out()
    {
        // a 64-pixel-high host: tg raises its health bar by 32 (get_hud_y_offset), which the picture holds
        Assert.Equal((0, 0, 3), Place(Picture(32, 64, 0, 0, 8, 0, 15, 3), pixelZ: 32));
        // a 64-pixel-wide host: tg moves it right by 16 (get_hud_x_offset); its bar is drawn from column 8 of the square again
        Assert.Equal((-16, 0, 3), Place(Picture(64, 32, 0, 0, 24, 0, 15, 3), pixelW: 16));
        // the job icon of a tall host still moves over the head
        Assert.Equal((DataHudPlacement.JobShiftRight, -DataHudPlacement.JobShiftUp, 16 - DataHudPlacement.JobShiftUp), Place(Picture(32, 64, 0, 0, 0, 8, 8, 8), pixelZ: 32));
    }

    [Fact]
    public void Only_tgs_hud_files_are_data_huds()
    {
        Assert.True(DataHudPlacement.IsDataHudIcon("icons/mob/huds/hud.dmi"));
        Assert.True(DataHudPlacement.IsDataHudIcon("icons/mob/huds/antag_hud.dmi"));
        Assert.False(DataHudPlacement.IsDataHudIcon("icons/mob/human/human.dmi"));
        Assert.False(DataHudPlacement.IsDataHudIcon(null));
    }

    [Fact]
    public void The_hud_stands_over_its_anchor_at_a_limited_size()
    {
        Assert.Equal(2.6f, DataHudPlacement.Scale(1000f, 1080f, 1f)); // near: the largest
        Assert.Equal(1.3f, DataHudPlacement.Scale(10f, 1080f, 1f)); // far: the smallest
        Assert.Equal(1.95f, DataHudPlacement.Scale(150f, 1080f, 1f), 3);
        Assert.Equal(5.2f, DataHudPlacement.Scale(1000f, 2160f, 1f)); // with the screen's height
        var bar = new DataHudPiece(1, Vector3.Zero, new Raster(32, 32), 0, 0, 3);
        // the square's middle over the anchor, the lowest row a gap over it
        Assert.Equal((68f, 192f), DataHudPlacement.TopLeft(bar, 3, 100f, 200f, 2f));
        Assert.Equal(8f, DataHudPlacement.Height(0, 3, 2f));
    }
}
