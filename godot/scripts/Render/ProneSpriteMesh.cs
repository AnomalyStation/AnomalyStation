using System.Runtime.CompilerServices;
using Godot;
using Anomaly.Client.Shared.Icons;

namespace Anomaly.Client.Render;

/// <summary>The composed sprite's caps and exposed pixel edges, in billboard-local coordinates.</summary>
internal static class ProneSpriteMesh
{
    private static readonly ConditionalWeakTable<Raster, Dictionary<(SpriteRect, float), ArrayMesh>> Meshes = new();

    public static ArrayMesh Of(Raster image, SpriteRect rect, float depth)
    {
        var variants = Meshes.GetOrCreateValue(image);
        if (!variants.TryGetValue((rect, depth), out ArrayMesh mesh))
            variants[(rect, depth)] = mesh = Build(image, rect, depth);
        return mesh;
    }

    private static ArrayMesh Build(Raster image, SpriteRect rect, float depth)
    {
        using var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        float left = (float)rect.Left, right = (float)rect.Right, top = (float)rect.Top, bottom = (float)rect.Bottom;
        var topLeft = new Vector3(left, top, depth);
        var topRight = new Vector3(right, top, depth);
        var bottomLeft = new Vector3(left, bottom, depth);
        var bottomRight = new Vector3(right, bottom, depth);
        Quad(topLeft, topRight, bottomRight, bottomLeft, Vector2.Zero, Vector2.Right, Vector2.One, Vector2.Down);
        Quad(topRight with { Z = 0 }, topLeft with { Z = 0 }, bottomLeft with { Z = 0 }, bottomRight with { Z = 0 },
            Vector2.Right, Vector2.Zero, Vector2.Down, Vector2.One);
        float pixelWidth = (right - left) / image.Width, pixelHeight = (top - bottom) / image.Height;

        for (int row = 0; row < image.Height; row++)
        {
            for (int col = 0; col < image.Width; col++)
            {
                if (!Opaque(col, row))
                    continue;
                float x = left + col * pixelWidth, y = top - row * pixelHeight;
                float x1 = x + pixelWidth, y1 = y - pixelHeight;
                var uv = new Vector2((col + 0.5f) / image.Width, (row + 0.5f) / image.Height);
                if (!Opaque(col - 1, row)) Edge(x, y1, x, y, uv);
                if (!Opaque(col + 1, row)) Edge(x1, y, x1, y1, uv);
                if (!Opaque(col, row - 1)) Edge(x, y, x1, y, uv);
                if (!Opaque(col, row + 1)) Edge(x1, y1, x, y1, uv);
            }
        }
        ArrayMesh mesh = surface.Commit();
        // Vertex shaders rotate the same mesh upright or onto the support. Keep both orientations in the culling bounds.
        float radius = new Vector3(Math.Max(Math.Abs(left), Math.Abs(right)), Math.Max(Math.Abs(top), Math.Abs(bottom)), depth).Length();
        mesh.CustomAabb = new Aabb(-Vector3.One * radius, Vector3.One * (2f * radius));
        return mesh;

        bool Opaque(int x, int y)
            => x >= 0 && x < image.Width && y >= 0 && y < image.Height && image.Pixels[(y * image.Width + x) * 4 + 3] >= BillboardMath.SpriteEdgeAlpha;

        void Edge(float x, float y, float x1, float y1, Vector2 uv)
            => Quad(new Vector3(x, y, 0), new Vector3(x1, y1, 0), new Vector3(x1, y1, depth), new Vector3(x, y, depth), uv, uv, uv, uv);

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            Vertex(a, ua);
            Vertex(b, ub);
            Vertex(c, uc);
            Vertex(a, ua);
            Vertex(c, uc);
            Vertex(d, ud);
        }

        void Vertex(Vector3 point, Vector2 uv)
        {
            surface.SetUV(uv);
            surface.AddVertex(point);
        }
    }
}
