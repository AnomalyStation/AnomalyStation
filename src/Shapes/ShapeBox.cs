using System.Globalization;
using System.Numerics;

namespace Anomaly.Shapes;

/// <summary>A box in a part's own frame: east, up and south, in the motion core's subunits (128 to a metre).</summary>
public readonly record struct ShapeBox(int X0, int Y0, int Z0, int X1, int Y1, int Z1)
{
    public const int UnitsPerMetre = 128;

    public long Volume => (long)(X1 - X0) * (Y1 - Y0) * (Z1 - Z0);

    public Vector3 Min => new Vector3(X0, Y0, Z0) / UnitsPerMetre;

    public Vector3 Max => new Vector3(X1, Y1, Z1) / UnitsPerMetre;

    /// <summary>The box around two.</summary>
    public static ShapeBox Around(ShapeBox a, ShapeBox b)
        => new(Math.Min(a.X0, b.X0), Math.Min(a.Y0, b.Y0), Math.Min(a.Z0, b.Z0), Math.Max(a.X1, b.X1), Math.Max(a.Y1, b.Y1), Math.Max(a.Z1, b.Z1));
}

/// <summary>The solid boxes of one part of a model, in the frame its mesh is built in (<c>ModelMesh.Build</c>), and the point it turns about.</summary>
public sealed class PartBoxes
{
    public PartBoxes(ShapeBox[] boxes, Vector3 pivot = default)
    {
        Boxes = boxes;
        Pivot = pivot;
        var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
        foreach (ShapeBox box in boxes)
            (min, max) = (Vector3.Min(min, box.Min), Vector3.Max(max, box.Max));
        (Min, Max) = (min, max);
    }

    public ShapeBox[] Boxes { get; }

    public Vector3 Pivot { get; }

    /// <summary>The bounds of all the boxes, in metres.</summary>
    public Vector3 Min { get; }

    public Vector3 Max { get; }
}

/// <summary>One solid piece of a thing: its boxes, and the matrix from their frame to the level's (metres east, up from the level's floor, south).</summary>
public readonly record struct ShapePart(PartBoxes Boxes, Matrix4x4 Place)
{
    /// <summary>The bounds of all the pieces (at least one) in the level's frame.</summary>
    public static (Vector3 Min, Vector3 Max) BoundsOf(IReadOnlyList<ShapePart> parts)
    {
        (Vector3 low, Vector3 high) = parts[0].Bounds();
        foreach (ShapePart part in parts)
            (low, high) = (Vector3.Min(low, part.Bounds().Min), Vector3.Max(high, part.Bounds().Max));
        return (low, high);
    }

    /// <summary>The piece's bounds in the level's frame.</summary>
    public (Vector3 Min, Vector3 Max) Bounds()
    {
        Vector3 middle = Vector3.Transform((Boxes.Min + Boxes.Max) / 2f, Place), half = (Boxes.Max - Boxes.Min) / 2f;
        var reach = new Vector3(
            MathF.Abs(Place.M11) * half.X + MathF.Abs(Place.M21) * half.Y + MathF.Abs(Place.M31) * half.Z,
            MathF.Abs(Place.M12) * half.X + MathF.Abs(Place.M22) * half.Y + MathF.Abs(Place.M32) * half.Z,
            MathF.Abs(Place.M13) * half.X + MathF.Abs(Place.M23) * half.Y + MathF.Abs(Place.M33) * half.Z);
        return (middle - reach, middle + reach);
    }

    /// <summary>
    /// Where the line from <paramref name="from"/> along <paramref name="direction"/> first enters the piece, as a multiple of the direction's length, and the
    /// face it enters by; false when it misses, or enters past <paramref name="most"/>. It leaves a box it starts in freely (an eye between a chair's wings).
    /// </summary>
    public bool Hit(Vector3 from, Vector3 direction, float most, out float at, out Vector3 normal)
    {
        at = most;
        normal = default;
        if (!Matrix4x4.Invert(Place, out Matrix4x4 back))
            return false;
        Vector3 start = Vector3.Transform(from, back), along = Vector3.TransformNormal(direction, back);
        if (!Enters(Boxes.Min, Boxes.Max, start, along, most, out _, out _))
            return false;
        bool hit = false;
        foreach (ShapeBox box in Boxes.Boxes)
            if (Enters(box.Min, box.Max, start, along, at, out float t, out Vector3 face) && face != default && (!hit || t < at))
                (hit, at, normal) = (true, t, face);
        if (hit)
            normal = Vector3.Normalize(Vector3.TransformNormal(normal, Place));
        return hit;
    }

    /// <summary>The point of the piece nearest to <paramref name="from"/> (itself when it is inside).</summary>
    public Vector3 Nearest(Vector3 from)
    {
        if (!Matrix4x4.Invert(Place, out Matrix4x4 back))
            return Place.Translation;
        Vector3 start = Vector3.Transform(from, back), nearest = Place.Translation;
        float best = float.MaxValue;
        foreach (ShapeBox box in Boxes.Boxes)
        {
            Vector3 point = Vector3.Transform(Vector3.Clamp(start, box.Min, box.Max), Place);
            float away = Vector3.DistanceSquared(from, point);
            if (away < best)
                (best, nearest) = (away, point);
        }
        return nearest;
    }

    /// <summary>The slab test: where a line enters a box, and the outward normal of the face it enters by (none for a line that starts inside).</summary>
    internal static bool Enters(Vector3 min, Vector3 max, Vector3 start, Vector3 along, float most, out float at, out Vector3 normal)
    {
        (at, normal) = (0f, default);
        float leaves = most;
        for (int axis = 0; axis < 3; axis++)
        {
            float s = start[axis], d = along[axis];
            if (MathF.Abs(d) < 1e-9f)
            {
                if (s < min[axis] || s > max[axis])
                    return false;
                continue;
            }
            float near = ((d > 0f ? min[axis] : max[axis]) - s) / d, far = ((d > 0f ? max[axis] : min[axis]) - s) / d;
            if (near > at)
            {
                at = near;
                normal = default;
                normal[axis] = d > 0f ? -1f : 1f;
            }
            leaves = MathF.Min(leaves, far);
            if (at > leaves)
                return false;
        }
        return true;
    }
}
