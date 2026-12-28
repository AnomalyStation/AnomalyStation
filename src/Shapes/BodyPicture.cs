using Anomaly.Client.Shared;
using Anomaly.Client.Shared.World;

namespace Anomaly.Shapes;

/// <summary>One picture of a body: its pixels in the direction shown (a dmi's own order), and where its lower left corner is in the body's 32-pixel square.</summary>
public readonly record struct PictureLayer(PictureMask Mask, int Dir, int Right, int Up);

/// <summary>
/// The hit shape of a body drawn as a flat picture (a creature, an exosuit): the drawn pixels as a viewer sees them, for the picture turns about the vertical to face
/// him. It is placed as the client draws it (docs/ai/specs/real-3d.md, section 5.1): the lowest drawn row on the floor (the icon's bottom edge for a picture at the
/// tile scale), a wide picture that tg centres by its <c>pixel_x</c> centred across the view, any other offset on the ground.
/// </summary>
public sealed class BodyPicture
{
    /// <summary>A pixel at the tile scale, metres.</summary>
    public const float Pixel = TileSpace.TileSize / 32f;

    private readonly PictureLayer[] _layers;
    private readonly float _pixel, _across, _up;
    private readonly int _lowest;

    /// <param name="layers">The body's own picture first, then its overlays.</param>
    /// <param name="pixelX">The body's <c>pixel_x</c>.</param>
    /// <param name="pixelY">Its <c>pixel_y</c>.</param>
    /// <param name="scale">Its size, of the tile scale.</param>
    /// <param name="hover">How high its lowest pixel is over the floor, metres.</param>
    public BodyPicture(PictureLayer[] layers, int pixelX, int pixelY, float scale, float hover = 0f)
    {
        _layers = layers;
        _pixel = Pixel * scale;
        int left = int.MaxValue, right = int.MinValue, low = int.MaxValue, high = int.MinValue, west = int.MaxValue, east = int.MinValue;
        foreach (PictureLayer layer in layers)
        {
            (left, right) = (Math.Min(left, layer.Right), Math.Max(right, layer.Right + layer.Mask.Width));
            (int first, int last) = layer.Mask.Rows(layer.Dir);
            if (first < 0)
                continue;
            (low, high) = (Math.Min(low, layer.Up + first), Math.Max(high, layer.Up + last + 1));
            (int from, int to) = layer.Mask.Columns(layer.Dir);
            (west, east) = (Math.Min(west, layer.Right + from), Math.Max(east, layer.Right + to + 1));
        }
        _lowest = low == int.MaxValue || scale == 1f ? 0 : low;
        Height = high > _lowest ? (high - _lowest) * _pixel : 0f;
        Width = east > west ? (east - west) * _pixel : 0f;
        Reach = Math.Max(Math.Abs(left - 16), Math.Abs(right - 16)) * _pixel;
        if (right - left > 32 && pixelX == -(right - left - 32) / 2)
        {
            _across = pixelX * _pixel;
            Reach = (right - left) / 2f * _pixel;
            North = pixelY * _pixel;
        }
        else
            (East, North) = (pixelX * _pixel, pixelY * _pixel);
        _up = hover;
    }

    /// <summary>Where it stands beside the body's own point, metres.</summary>
    public float East { get; }

    /// <summary>Where it stands beside the body's own point, metres.</summary>
    public float North { get; }

    /// <summary>How far it reaches to either side of where it stands, metres.</summary>
    public float Reach { get; }

    /// <summary>From its leftmost drawn pixel to its rightmost, metres.</summary>
    public float Width { get; }

    /// <summary>From its foot to its highest drawn pixel, metres.</summary>
    public float Height { get; }

    /// <summary>The height of its lowest drawn pixel over the floor, metres.</summary>
    public float Foot => _up;

    /// <summary>Whether it is drawn at a point <paramref name="right"/> of where it stands, as the viewer sees it, and <paramref name="up"/> over the floor (metres).</summary>
    public bool Seen(float right, float up)
    {
        int column = (int)MathF.Floor((right - _across) / _pixel) + 16, row = (int)MathF.Floor((up - _up) / _pixel) + _lowest;
        if (up < _up)
            return false;
        foreach (PictureLayer layer in _layers)
            if (layer.Mask.Seen(layer.Dir, column - layer.Right, layer.Mask.Height - 1 - (row - layer.Up)))
                return true;
        return false;
    }

    /// <summary>The frame of a picture with <paramref name="dirs"/> directions that shows the BYOND direction <paramref name="dir"/>.</summary>
    public static int FrameOf(int dirs, byte dir) => dirs == 1 ? 0 : dir switch
    {
        ByondDirConst.North => 1,
        ByondDirConst.East => 2,
        ByondDirConst.West => 3,
        6 => dirs == 8 ? 4 : 2,
        10 => dirs == 8 ? 5 : 3,
        5 => dirs == 8 ? 6 : 2,
        9 => dirs == 8 ? 7 : 3,
        _ => 0,
    };
}
