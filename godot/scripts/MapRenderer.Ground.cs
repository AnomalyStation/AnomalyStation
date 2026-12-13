using Anomaly.Client.Render;
using Anomaly.Client.Shared.World;
using Anomaly.Protocol;

namespace Anomaly.Client;

public partial class MapRenderer
{
    // DV1103: called once per cell with loose floor items. Table and shelf placements bypass this.
    internal float GroundDecalHeight((int, int, int) cell)
    {
        if (!_byCell.TryGetValue(cell, out var here))
            return 0f;
        float height = 0f;
        foreach (var record in here)
            if (TryDrawnDecal(record, out _, out float top))
                height = Math.Max(height, top);
        return height;
    }

    // Both support and CollectStatic use the transform StepLook wrote for the current frame.
    private bool TryDrawnDecal(StaticRecord record, out AppearanceEntry look, out float top)
    {
        look = null;
        top = 0f;
        if (record.Placed.Kind != PlacedKind.FloorDecal || record.Model != null || record.ModelOverride != null
            || !DrawProps || !_pictures || !Visible || _replica == null
            || record.Instances.Count == 0 || record.Instances[0].Mesh >= 0 || !record.Batch.Root.Visible)
            return false;
        _replica.TryGetAppearance(record.Entity?.State.Appearance ?? record.Placed.Appearance, out look);
        top = GroundSettling.StaticDecalTop(record.Placed, look?.Alpha ?? 255, record.Instances[0].Transform.Basis.X.Z);
        return top > 0f;
    }
}
