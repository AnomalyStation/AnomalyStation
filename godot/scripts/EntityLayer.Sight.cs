using Anomaly.Client.Render;
using Anomaly.Client.Shared;
using Anomaly.Protocol;
using Godot;

namespace Anomaly.Client;

// What is drawn over everything (overhead speech, tg's point arrow) is shown only while the viewer sees what it is about (OverheadSight).
public partial class EntityLayer
{
    /// <summary>The viewer's lines of sight; null: overhead speech and arrows are not hidden behind walls (the map editor).</summary>
    public OverheadSight Overhead { get; set; }

    /// <summary>Whether the viewer sees the speaker <paramref name="id"/>: the own body and a mob seen through the walls (<see cref="SeeMobs"/>) always.</summary>
    public bool SeesSpeaker(long id, double now)
    {
        if (Overhead == null || id == _ownId)
            return true;
        float x, y;
        int z;
        if (_entries.TryGetValue(id, out Entry e) && e.HasPose)
        {
            if (SeeMobs && e.Entity.IsMob())
                return true;
            (x, y, z) = (e.Pose.X, e.Pose.Y, e.Pose.Z);
        }
        else if (_replica != null && _replica.TryGet(id, out ReplicaEntity prop))
            (x, y, z) = (prop.State.X, prop.State.Y, prop.State.Z);
        else
            return false;
        return (InSight == null || InSight(x, y, z)) && Overhead.SeesBody(id, x, y, z, now);
    }

    // Whether the viewer sees both the pointer's tile, where tg's arrow is, and the point the arrow stands on (world space).
    private bool SeesArrow(Entry arrow, Vector3 aim, double now)
    {
        if (Overhead == null)
            return true;
        EntityState at = arrow.Entity.State;
        var pointer = new SightPoint(at.X, at.Y, at.Z + TileSpace.EyeHeight / TileSpace.LevelHeight);
        return Overhead.SeesArrow(arrow.Entity.Id, pointer, SightPoint.OfWorld(aim.X, aim.Y, aim.Z), now);
    }

    // Whether a map view (a camera console's picture) looks at the place: an arrow the own eye does not see is still drawn there.
    private static bool OnMapView(float x, float y, int z)
    {
        foreach (MapViewSight.Eye eye in MapViewSight.Eyes)
            if (eye.Sees(x, y, z))
                return true;
        return false;
    }
}
