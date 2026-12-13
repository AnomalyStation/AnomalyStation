using Anomaly.Core.DmShim;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Server.Replication;

// DEVIATION(DV1111): one physical lamp per camera. Keep only values, never world objects.
public sealed class LensLights
{
    private readonly Dictionary<long, (long Ai, float Yaw, float Pitch)> _selected = new();

    internal Dictionary<long, (long Ai, float Yaw, float Pitch)>.KeyCollection Cameras => _selected.Keys;

    public void Clear() => _selected.Clear();

    public void Select(long camera, long ai, float yaw, float pitch)
    {
        // Stable ownership when several AIs share a camera, regardless of list order.
        if (camera <= 0 || !float.IsFinite(yaw) || !float.IsFinite(pitch)) return;
        if (!_selected.TryGetValue(camera, out var previous) || ai < previous.Ai)
            _selected[camera] = (ai, yaw, pitch);
    }

    public LightState Project(long camera, byte mount, LightState lamp)
    {
        if (!_selected.TryGetValue(camera, out var aim) || lamp.IsNone || !lamp.On || lamp.Power <= 0 || lamp.System != COMPLEX_LIGHT)
            return lamp;

        // CameraViewPose's pivot in tiles. The emitter sits 16 cm along the optical axis.
        // tg visual offsets are negated. Height is measured above the floor in tiles.
        int dx = ((mount & 4) != 0 ? 1 : 0) - ((mount & 8) != 0 ? 1 : 0);
        int dy = ((mount & 1) != 0 ? 1 : 0) - ((mount & 2) != 0 ? 1 : 0);
        float forward = 0.08f * MathF.Cos(aim.Pitch);
        int octant = (int)MathF.Round(-aim.Yaw * (4f / MathF.PI)) & 7;
        return lamp with
        {
            System = (byte)OVERLAY_LIGHT_BEAM,
            Angle = 64f,
            Dir = (byte)(octant switch { 0 => 1, 1 => 5, 2 => 4, 3 => 6, 4 => 2, 5 => 10, 6 => 8, _ => 9 }),
            OffsetX = -dx * 0.4f + MathF.Sin(aim.Yaw) * forward,
            OffsetY = -dy * 0.4f - MathF.Cos(aim.Yaw) * forward,
            Height = 0.85f + MathF.Sin(aim.Pitch) * 0.08f,
        };
    }
}

public sealed partial class Replicator
{
    private readonly LensLights _lensLights = new();

    // Sample the small AI list at the replication boundary. Poll both sides of a switch so
    // removal, disconnect and a camera already lit by another AI need no set_light transition.
    private void ReadLensLights(bool initial)
    {
        if (!initial)
            foreach (long id in _lensLights.Cameras)
                _candidates.Add(new Candidate(id, FromPoll));
        _lensLights.Clear();
        DmList ais = TgState.Of(_world).GLOB?.ai_list;
        if (ais == null) return;
        for (int i = 1; i <= ais.Count; i++)
            if (ais[(float)i] is mob_living_silicon_ai ai && ai.LensLightOn && ai.LensCamera is { } camera)
                _lensLights.Select(camera.dm_id, ai.dm_id, ai.LensYaw, ai.LensPitch);
        if (!initial)
            foreach (long id in _lensLights.Cameras)
                _candidates.Add(new Candidate(id, FromPoll));
    }
}
