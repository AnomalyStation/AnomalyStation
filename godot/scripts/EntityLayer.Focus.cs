using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Icons;
using Godot;

namespace Anomaly.Client;

public partial class EntityLayer
{
    // Read only the visible original, never a mirror, shadow, override or through-wall copy.
    internal bool FocusPicture(PickShape shape, out Billboard picture, out MeshInstance3D source, out BodyZoneMap zones, out Affine back)
    {
        picture = null;
        source = null;
        zones = null;
        back = Affine.Identity;
        if (!_entries.TryGetValue(shape.EntityId, out Entry entry) || !entry.HasPose
            || entry.Billboard is not { ShadowOnly: false, OnTop: false } visible || !visible.IsVisibleInTree()
            || visible.Raster == null || !ReferenceEquals(visible.Raster.Image, shape.Image)
            || InSight?.Invoke(entry.Pose.X, entry.Pose.Y, entry.Pose.Z) == false
            || visible.GetChildCount() == 0 || visible.GetChild(0) is not MeshInstance3D mesh
            || !mesh.IsVisibleInTree() || mesh.Mesh == null || visible.PictureTexture.VariantType == Variant.Type.Nil)
            return false;
        if (shape.HitMask != null)
        {
            zones = entry.ZoneMap;
            if (zones == null || !ReferenceEquals(shape.HitMask, entry.Mask) || _tables == null || Textures == null
                || !Textures.Compositor.TryRootPlacement(_tables, entry.Entity.State.Appearance, out Affine placement)
                || !placement.TryInvert(out back))
                return false;
        }
        picture = visible;
        source = mesh;
        return true;
    }
}
