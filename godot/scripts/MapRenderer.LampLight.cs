using Godot;
using Anomaly.Client.Render;
using Anomaly.Client.Shared.World;

namespace Anomaly.Client;

public partial class MapRenderer
{
    /// <summary>
    /// The world box of the static thing <paramref name="entityId"/>'s glowing light layer as drawn (a wall lamp's tube or bulb), where its light is
    /// placed (LightLayer); false when the map does not draw it or none of its model's pieces glows.
    /// </summary>
    public bool TryLightLayerBox(long entityId, out Aabb box)
    {
        box = default;
        if (!_records.TryGetValue(entityId, out StaticRecord record))
            return false;
        bool any = false;
        foreach (PropInstance instance in record.Instances)
        {
            if (instance.Mesh < 0 || !Mathf.IsEqualApprox(instance.Color.G, PieceParts.Light / 32f))
                continue;
            Aabb piece = instance.Transform * ModelMeshAt(instance.Mesh).GetAabb();
            box = any ? box.Merge(piece) : piece;
            any = true;
        }
        return any;
    }
}
