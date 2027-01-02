using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Godot;

namespace Anomaly.Client;

public partial class MapRenderer
{
    internal void FocusProp(PickShape shape, TargetFocus focus)
    {
        if (_atlas == null || !_records.TryGetValue(shape.EntityId, out StaticRecord record)
            || record.Batch?.Root?.IsVisibleInTree() != true)
            return;
        bool first = true;
        foreach (PropInstance part in record.Instances)
        {
            MultiMeshInstance3D source = record.Batch.FocusSource(part);
            // Parts with a bespoke shader (a field or liquid) have no matching atlas alpha.
            if (source?.Multimesh?.Mesh == null || !source.IsVisibleInTree() || source.MaterialOverride is not ShaderMaterial own || own != _atlas.Material && own != _atlas.Solid)
                continue;
            if (first)
            {
                focus.UseAtlas(_atlas.Material);
                first = false;
            }
            focus.AddPart(source, part);
        }
    }
}
