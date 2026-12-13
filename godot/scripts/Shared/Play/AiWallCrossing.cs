using System.Numerics;
using Anomaly.Client.Shared.World;

namespace Anomaly.Client.Shared;

public static class AiWallCrossing
{
    // DV1107. Only the station AI's main eye, not its picture-in-picture children or another observer.
    public static bool MainEye(string owner, string eye, bool blind)
        => !blind && eye == "/mob/eye/camera/ai" && (owner == "/mob/living/silicon/ai"
            || owner?.StartsWith("/mob/living/silicon/ai/", StringComparison.Ordinal) == true);

    public static bool Covered(IReadOnlyDictionary<(int X, int Y, int Z), ulong> chunks, int x, int y, int z)
    {
        if (x < 1 || y < 1 || z < 1)
            return false;
        int cx = Anomaly.Protocol.ReplicaWorld.ChunkCoord(x), cy = Anomaly.Protocol.ReplicaWorld.ChunkCoord(y);
        return chunks.TryGetValue((cx, cy, z), out ulong mask) && (mask & (1UL << ((y - cy) * 8 + x - cx))) == 0;
    }

    // The first chunk on each axis spans 1..7. Its unused eighth bit must never obscure tile 8.
    public static ulong ObscuredMask(int cx, int cy, ulong mask)
    {
        if (cx == 1)
            mask &= 0x7f7f7f7f7f7f7f7fUL;
        if (cy == 1)
            mask &= 0x00ffffffffffffffUL;
        return mask;
    }

    public static (int X, int Y, int Z) LensCell(Vector3 point)
        => ((int)MathF.Floor(point.X / TileSpace.TileSize) + 1, (int)MathF.Floor(-point.Z / TileSpace.TileSize) + 1, TileSpace.LevelAt(point.Y));

    // DV1107. Work in the drawn instance's local frame. Undo the shader's slide and
    // keep its jamb clip so a panel slid behind the wall doesn't mask adjacent air.
    public static bool InsideSlidingLeaf(Vector3 point, Vector3 min, Vector3 max, Vector2 slide, float open, bool rollsUp)
    {
        if (MathF.Abs(point.X) > 1 || point.Y < 0 || point.Y > TileSpace.LevelHeight)
            return false;
        if (rollsUp && slide.X == 0 && slide.Y > 0)
            slide.Y = TileSpace.LevelHeight;
        point -= new Vector3(slide * open, 0);
        return point.X >= min.X && point.X <= max.X && point.Y >= min.Y && point.Y <= max.Y && point.Z >= min.Z && point.Z <= max.Z;
    }

    // The piece kit's solid panels (WorldGeometry and prop_atlas). Windows are transparent.
    public static bool InsidePanel(Vector3 point, int part, float open, bool rollsUp)
    {
        if (MathF.Abs(point.X) > 1 || point.Y < 0 || point.Y > TileSpace.LevelHeight)
            return false;
        return part switch
        {
            PieceParts.AirlockLeft => point.X <= -open * 0.98f && MathF.Abs(point.Z) <= 0.1f,
            PieceParts.AirlockRight => point.X >= open * 0.98f && MathF.Abs(point.Z) <= 0.1f,
            PieceParts.PodDoor => MathF.Abs(point.Z) <= 0.12f
                && point.Y >= open * (TileSpace.LevelHeight - (rollsUp ? 0 : WorldGeometry.PodDoorLip)),
            PieceParts.FirelockSouth => InSlab(point.Z, WorldGeometry.FirelockOffset),
            PieceParts.FirelockNorth => InSlab(-point.Z, WorldGeometry.FirelockOffset),
            PieceParts.FirelockEdge => InSlab(point.Z, WorldGeometry.Edge + 0.05f),
            _ => false,
        };

        static bool InSlab(float z, float start) => z >= start && z <= start + WorldGeometry.FirelockThickness;
    }

    // The short offsets near the lens keep a single nearby wall from covering the view's entire near plane.
    public static void Collect(Vector3 lens, Vector3 armStart, Func<int, int, int, bool> canFade, HashSet<(int X, int Y, int Z)> walls)
    {
        walls.Clear();
        int steps = Math.Max(1, (int)MathF.Ceiling(Vector3.Distance(lens, armStart) / 0.20f));
        for (int step = 0; step <= steps; step++)
        {
            Vector3 point = Vector3.Lerp(lens, armStart, (float)step / steps);
            Add(point);
            if (step <= 2)
            {
                Add(point + new Vector3(0.45f, 0, 0));
                Add(point - new Vector3(0.45f, 0, 0));
                Add(point + new Vector3(0, 0, 0.45f));
                Add(point - new Vector3(0, 0, 0.45f));
            }
        }

        void Add(Vector3 point)
        {
            var (x, y, z) = LensCell(point);
            if (canFade(x, y, z))
                walls.Add((x, y, z));
        }
    }
}
