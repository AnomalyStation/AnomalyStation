using Anomaly.Client.Shared.Light;

namespace Anomaly.Server.Tests.Client.Light;

/// <summary>D325: a room two levels high has one light from its floor to its top, whichever level its lamps are on, so the bounce has no step at the level line.</summary>
public class TallRoomLightTests
{
    private const int W = 4, H = 3; // texels a row and rows a level (a 3 x 2 map)

    private static void Set(byte[] texels, int c, int j, float r)
    {
        int at = (j * W + c) * 8;
        ushort half = BitConverter.HalfToUInt16Bits((Half)r);
        texels[at] = (byte)half;
        texels[at + 1] = (byte)(half >> 8);
    }

    private static float Red(byte[] texels, int c, int j)
    {
        int at = (j * W + c) * 8;
        return (float)BitConverter.UInt16BitsToHalf((ushort)(texels[at] | texels[at + 1] << 8));
    }

    [Fact]
    public void CornersOfOpenSpaceAndTheOnesUnderThemShareTheBrighterLightAndOthersKeepTheirOwn()
    {
        byte[] lower = new byte[W * H * 8], upper = new byte[W * H * 8];
        var mask = new byte[W * H];
        mask[1 * W + 1] = 1; // tile (1, 1) of the upper level opens into the room below
        for (int j = 0; j < H; j++)
            for (int c = 0; c < W; c++)
            {
                Set(lower, c, j, 0.8f);
                Set(upper, c, j, 0.1f);
            }
        Set(upper, 0, 0, 0.9f); // a corner of the open space brighter than below (a lamp hung high): the floor under it takes its light

        int[] corners = TallRoomLight.Corners(mask, W, H);
        TallRoomLight.Carry(upper, lower, corners);
        TallRoomLight.Carry(lower, upper, corners);

        Assert.Equal(0.9f, Red(upper, 0, 0), 2);
        Assert.Equal(0.9f, Red(lower, 0, 0), 2);
        Assert.Equal(0.8f, Red(upper, 1, 0), 2); // the tile's four corners: (0, 0), (1, 0), (0, 1), (1, 1)
        Assert.Equal(0.8f, Red(upper, 0, 1), 2);
        Assert.Equal(0.8f, Red(upper, 1, 1), 2);
        Assert.Equal(0.1f, Red(upper, 2, 2), 2); // a corner away from the open space
        Assert.Equal(0.8f, Red(lower, 2, 2), 2); // nor does the lower level change there
        Assert.Equal(0.8f, Red(lower, 1, 1), 2); // or under a corner that took its light from below
    }
}
