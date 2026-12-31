using System.Linq;
using Anomaly.Client.Shared.Icons;
using Anomaly.Client.Shared.Models;
using Anomaly.Client.Shared.World;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using Anomaly.Shapes;

namespace Anomaly.Client.Shared;

/// <summary>What the shapes library asks about a thing, read from what the server sent of it (<see cref="AtomShapes"/> reads the same from the server's atoms).</summary>
public static class ReplicaShapes
{
    // The icon of every table that is flipped over (tables_racks.dm flip_table).
    private const string FlippedTables = "icons/obj/flipped_tables.dmi";

    /// <summary>What the placement asks about a thing.</summary>
    public static PlanEntity PlanOf(ReplicaWorld replica, ReplicaEntity e)
    {
        EntityState s = e.State;
        return replica.TryGetAppearance(s.Appearance, out AppearanceEntry look)
            ? new PlanEntity(e.Id, e.TypePath, s.X, s.Y, s.Z, s.Dir, s.Appearance, look.PixelX, look.PixelY, s.Light, replica.ResolveString(look.IconState), look.Plane, look.Layer,
                PropKinds.IsTable(e.TypePath) && replica.ResolveResource(look.Icon) == FlippedTables)
            : new PlanEntity(e.Id, e.TypePath, s.X, s.Y, s.Z, s.Dir, s.Appearance, 0, 0, s.Light, null);
    }

    /// <summary>What a model's parts depend on.</summary>
    public static ThingLook LookOf(IAppearanceSource tables, AppearanceEntry root)
    {
        var look = new ThingLook
        {
            Icon = tables.ResolveResource(root.Icon), State = tables.ResolveString(root.IconState), Transform = root.Transform, PixelX = root.PixelX, PixelY = root.PixelY,
        };
        foreach ((TableRef _, AppearanceEntry o) in ModelOverlays.All(tables, root))
            look.Overlays.Add(new OverlayLook(tables.ResolveResource(o.Icon), tables.ResolveString(o.IconState), o.Dir, o.PixelX, o.PixelY, o.PixelW, o.Transform));
        return look;
    }

    /// <summary>What a pose asks about the levels. <paramref name="deckLinked"/>: a thing of the model stands on the same tile so many levels up.</summary>
    public static ModelPose.Surroundings Around(ReplicaWorld replica, Func<PlanEntity, ModelEntry, int, bool> deckLinked) => new()
    {
        LevelAbove = z => replica.IsLinkedBelow(z + 1),
        OpenAbove = (x, y, z) => replica.IsLinkedBelow(z + 1) && TurfStyle.Classify(replica.TurfTypeAt(x, y, z + 1)) == TurfKind.Void && !replica.CeilingAt(x, y, z).Exists,
        DeckLinked = deckLinked,
        SunTilt = AtomShapes.SunTilt,
    };
}
