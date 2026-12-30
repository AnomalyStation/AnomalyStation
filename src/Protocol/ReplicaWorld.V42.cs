using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Version 42 (M10 slice B, MessagesV42.cs): the capsule mobs' positions from the unreliable Motion messages.
public sealed partial class ReplicaWorld
{
    private long _motionTick = -1;

    /// <summary>The newest tick a Motion message carried (-1 before any): it can run ahead of <see cref="Tick"/> while a Delta is held back.</summary>
    public long MotionTick => _motionTick;

    /// <summary>The newest server tick the replica has any data of: <see cref="Tick"/> or a newer <see cref="MotionTick"/>.</summary>
    public long NewestTick => Math.Max(_tick, _motionTick);

    /// <summary>
    /// Applies the positions of a Motion: an entity the replica holds takes an entry newer than its last position; an id it does not hold
    /// is skipped (its spawn may still be on the reliable channel, or it has gone), as is an entry not newer than the entity's last one
    /// (the unreliable channel may reorder).
    /// </summary>
    public void Apply(MotionMessage motion)
    {
        ArgumentNullException.ThrowIfNull(motion);
        if (!_hasSnapshot)
            return;
        foreach (MotionEntry e in motion.Entries)
        {
            if (!_byId.TryGetValue(e.Id, out ReplicaEntity entity))
                continue;
            CheckPosition(MotionMath.TileOf(e.PosX), MotionMath.TileOf(e.PosY), entity.State.Z, _map);
            entity.Move(e, motion.Tick);
            if (entity.IsLoose)
                PlaceLoose(entity);
        }
        _bodiesKnown = false;
        if (motion.Tick > _motionTick)
            _motionTick = motion.Tick;
    }
}

public sealed partial class ReplicaEntity
{
    private const int MostTicksAhead = 10; // how far a body's way is guessed on
    private const int MostTicksApart = 4; // two places further apart in time say nothing about its pace

    private long _motionTick = -1;
    private float _stepX, _stepY; // how far its body went in the last tick known, 1/256 tile
    private byte _radiusWas;
    private long _radiusTick = -Flow.Period;

    /// <summary>Where its body will have gone by the end of tick <paramref name="tick"/>, from its newest place on, 1/256 tile: on the way it goes, as fast as it goes.</summary>
    internal (float X, float Y) WayTo(long tick)
    {
        long ahead = Math.Clamp(tick - _motionTick, 0, MostTicksAhead);
        return (_stepX * ahead, _stepY * ahead);
    }

    /// <summary>
    /// Whether it stood in <paramref name="other"/> before the last tick known, by more than a hair: what it went in that one put it out of there, and is no way it goes.
    /// <paramref name="apart"/>: how far the middles of two are apart who touch, 1/256 tile.
    /// </summary>
    internal bool StoodIn(ReplicaEntity other, int apart)
    {
        float east = _state.PosX - _stepX - other._state.PosX + other._stepX, north = _state.PosY - _stepY - other._state.PosY + other._stepY;
        return apart > 4 && east * east + north * north < (float)(apart - 4) * (apart - 4);
    }

    /// <summary>
    /// How wide its body is for others in tick <paramref name="tick"/>. That it lets them through (0), or no longer does, acts <see cref="Flow.Period"/> ticks after the server says it,
    /// so that it is known when the frame is stepped; one that grows or shrinks does so at once, as on the server.
    /// </summary>
    internal byte RadiusIn(long tick) => tick < _radiusTick + Flow.Period ? _radiusWas : _state.Radius;

    /// <summary>A Motion entry at <paramref name="tick"/>: the newest position and yaw, as a sample in tick order.</summary>
    internal void Move(in MotionEntry e, long tick)
    {
        if (tick <= _motionTick || tick < _spawnTick)
            return;
        long ticks = tick - _motionTick;
        int east = e.PosX - _state.PosX, north = e.PosY - _state.PosY;
        (_stepX, _stepY) = ticks <= MostTicksApart && Math.Max(Math.Abs(east), Math.Abs(north)) <= MotionMath.SubunitsPerTile ? (east / (float)ticks, north / (float)ticks) : (0, 0);
        _motionTick = tick;
        _state = _state with { HasPos = true, PosX = e.PosX, PosY = e.PosY, Height = e.Height, Yaw = e.Yaw };
        if (_count > 0 && tick < _ring[_head].Tick)
        {
            // A Delta of a later tick already gave the newest sample: it takes the position (still older than that tick's, but newer than it held).
            _ring[_head] = _ring[_head] with { PosX = e.PosX, PosY = e.PosY, Height = e.Height, Yaw = e.Yaw };
            return;
        }
        Push(tick);
    }
}
