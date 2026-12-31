using Anomaly.Client.Shared.World;
using Anomaly.Core.Motion;
using Anomaly.Protocol;
using Anomaly.Client.Shared.Icons;

namespace Anomaly.Client.Shared;

// Owner: M2 P8 (client play). Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// The poses the renderer draws (<see cref="IPoseSource"/>, M2 scope 2d, 1.6): the own capsule from the predictor, every other
/// capsule mob from its samples at the render time (<see cref="SampleInterpolator"/>: the newest sample held, a late Delta
/// bridged by at most a tick of extrapolation, the visible error of a catch-up bounded by <see cref="PoseSmoother"/>), and the
/// tile-driven movables (items, the singularity) by the own body's glide along their tiles (<see cref="TileDrift"/>, DV67). Each entity is evaluated once per frame (<see cref="BeginFrame"/>
/// starts a frame); P7's entity layer, the pick and the speed statistics all read the same answer.
/// </summary>
public sealed class PoseSource : IPoseSource
{
    private readonly ReplicaWorld _replica;
    private readonly OwnPrediction _own;
    private readonly InterpolationOptions _options = new();
    private readonly Dictionary<long, Track> _tracks = new();
    private readonly PoseSample[] _buffer;
    private long _frame;
    private double _renderTick, _lastRenderTick;
    private double _dt;
    private double _clock; // the real time of the frames so far (seconds)
    private readonly Func<int, int, int, bool> _ladderAt;
    private readonly Func<int, int, int, byte> _stepladderDir;

    public PoseSource(ReplicaWorld replica, OwnPrediction own)
    {
        _replica = replica ?? throw new ArgumentNullException(nameof(replica));
        _own = own;
        _buffer = new PoseSample[replica.History];
        _ladderAt = replica.LadderAt;
        _stepladderDir = replica.StepladderDir;
    }

    // DEVIATION(DV1082): the pictures a dead basic mob's posture is decided by (DrawnPosture): the compositor and the tables of the replica,
    // bound by the scene once its textures are made. Unbound, the posture is the wire's.
    private AppearanceCompositor _pictures;
    private Func<IAppearanceSource> _tablesOf;
    private IAppearanceSource _tallTables;
    private readonly Dictionary<(TableRef Look, byte Dir), bool> _tall = new();
    private const int MaxTallLooks = 4096;

    /// <summary>Binds the compositor and the appearance tables (<paramref name="tables"/>, asked each time: the replica's tables change with a snapshot).</summary>
    public void BindPictures(AppearanceCompositor compositor, Func<IAppearanceSource> tables)
    {
        _pictures = compositor;
        _tablesOf = tables;
    }

    /// <summary>Starts a frame: the render time (server ticks with a fraction) and the real time since the last frame.</summary>
    public void BeginFrame(double renderTick, double dtSeconds)
    {
        for (int i = _gone.Count - 1; i >= 0; i--)
        {
            if (_tracks.TryGetValue(_gone[i], out Track track) && track.Frame == _frame)
                continue; // it was drawn in the last frame: it flies on
            _tracks.Remove(_gone[i]);
            _gone.RemoveAt(i);
        }
        _frame++;
        (_lastRenderTick, _renderTick) = (_renderTick, renderTick);
        _dt = dtSeconds;
        _clock += Math.Max(0, dtSeconds);
    }

    /// <summary>D325: the stairs' rise under a point (DV370), for what has no body of its own: going up the flight is no level jump for <see cref="LevelRise"/>.</summary>
    public RampHeight RampOn { get; set; }

    /// <summary>Frees what is kept for an entity that despawned, once it is drawn no more: what flew is drawn on to its last place.</summary>
    public void Forget(long id) => _gone.Add(id);

    private readonly List<long> _gone = new();

    // DEVIATION(DV2035): the own player's last throw: when that was (seconds), where their body was drawn (tiles; its feet, metres), and how far off they aimed (tiles)
    private (double At, float X, float Y, int Z, float Height, float Far) _threw = (double.NegativeInfinity, 0f, 0f, 0, 0f, 0f);

    /// <summary>
    /// DEVIATION(DV2035): the own player throws what they hold at <paramref name="target"/>. It is drawn from their body on, which is ahead of where the server had it, and is on the
    /// server's way where it was aimed.
    /// </summary>
    public void Threw(in ClickTarget target)
    {
        if (_own is not { Active: true, TileDriven: false })
            return;
        (float x, float y, int z) = _own.RenderPosition(out float height);
        (float toX, float toY) = target.Kind == TargetKind.Entity && _replica.TryGet(target.Id, out ReplicaEntity at) && TryGetPose(at, out RenderPose pose) ? (pose.X, pose.Y) : (target.X, target.Y);
        _threw = (_clock, x, y, z, height, Apart(x, y, toX, toY));
    }

    public bool TryGetPose(ReplicaEntity entity, out RenderPose pose)
    {
        if (!TrackedPose(entity, out pose))
            return false;
        pose = pose with { Posture = DrawnPosture(entity, pose) };
        return true;
    }

    // DEVIATION(DV1082): the posture a dead basic mob is drawn and picked with (BasicMobLying.DrawnPosture): lying, turned, when its picture is
    // taller than wide, else lying unturned (its picture already lies). The picture is judged by the side the mob faces (no viewer here, so the pick and the
    // drawing agree); a dead mob with no picture or no bound pictures keeps the wire's posture.
    private byte DrawnPosture(ReplicaEntity entity, RenderPose pose)
    {
        if (_pictures == null || _tablesOf == null || !BasicMobLying.IsLimpLying(entity.TypePath, pose.Posture))
            return pose.Posture;
        return BasicMobLying.DrawnPosture(entity.TypePath, pose.Posture, () => TallPicture(entity, pose.Dir));
    }

    // Memoized per look and side: the picture of a look does not change while its tables stand (a snapshot's new tables start a new memo).
    // A picture whose icon is still loading is not tall yet and is not remembered: it is asked again on a later frame.
    private bool TallPicture(ReplicaEntity entity, byte dir)
    {
        IAppearanceSource tables = _tablesOf();
        if (tables == null)
            return true;
        if (!ReferenceEquals(tables, _tallTables))
        {
            _tall.Clear();
            _tallTables = tables;
        }
        byte side = dir == 0 ? ByondDir.South : dir;
        TableRef look = entity.State.Appearance;
        if (_tall.TryGetValue((look, side), out bool tall))
            return tall;
        if (_tall.Count >= MaxTallLooks)
            _tall.Clear();
        bool? known = BasicMobLying.IsTallPicture(_pictures, tables, look, side, 0);
        if (known is not bool answer)
            return false;
        _tall[(look, side)] = answer;
        return answer;
    }

    private bool TrackedPose(ReplicaEntity entity, out RenderPose pose)
    {
        if (!_tracks.TryGetValue(entity.Id, out Track track))
        {
            track = new Track();
            _tracks[entity.Id] = track;
        }
        if (track.Frame == _frame)
        {
            pose = track.Pose;
            return track.Has;
        }
        // not drawn last frame (a model at rest in the map's batch is drawn by its pose only while it moves): what it followed then is stale
        track.Shown = track.Has && track.Frame == _frame - 1;
        track.Frame = _frame;
        (bool counted, int level, float lift) = (track.Counted, track.Pose.Z, track.Lift);
        track.Has = Evaluate(entity, track, out track.Pose);
        if (track.Counted != counted && track.Pose.Z == level && GroundSprite.IsTableHigh((counted ? lift : track.Lift) * FlightArc.PixelsPerTile / TileSpace.LevelHeight))
            track.Rise.Forget(); // what lies by its tile may lie on a table, which only the scene knows: from there to a height of its own as high as that, or back, is no jump
        // DEVIATION(DV1719): the own ridden vehicle's place is its rider's capsule: it is drawn where the own prediction is, not at the server's place a
        // round trip behind
        if (track.Has && IsFreeRide(entity) && OwnRides(entity.Id))
        {
            (float ox, float oy, int oz) = _own.RenderPosition(out track.Lift);
            track.Pose = track.Pose with { X = ox, Y = oy, Z = oz };
        }
        // DEVIATION(DV573): a mob buckled to an object is drawn where that object is drawn (a dragged bed and its patient, a wheelchair and its
        // rider move as one; the mob's own glide and the object's differ), the own one too, so the own eye rides with the seat
        // DEVIATION(DV890): a mob riding a mob (a carried body, a piggyback rider) is drawn where its carrier is drawn
        // DEVIATION(DV2024): what lies in an open crate is drawn where that is drawn, on whatever level
        track.MountId = 0;
        if (track.Has && RiderPose.LiesIn(entity, _replica) is long into and not 0 && _replica.TryGet(into, out ReplicaEntity crate) && TryGetPose(crate, out RenderPose around))
        {
            track.Pose = track.Pose with { X = around.X, Y = around.Y, Z = around.Z };
            (track.Lift, track.OnFeet) = _tracks.TryGetValue(into, out Track about) ? (about.Lift, about.OnFeet) : default;
        }
        else if (track.Has && MountOf(entity) is ReplicaEntity mount && !(entity.IsOwn && IsFreeRide(mount) && OwnRides(mount.Id))
            && TryGetPose(mount, out RenderPose carrier) && carrier.Z == track.Pose.Z)
        {
            track.Pose = track.Pose with { X = carrier.X, Y = carrier.Y };
            track.MountId = mount.Id;
            (track.Lift, track.OnFeet) = _tracks.TryGetValue(mount.Id, out Track under) ? (under.Lift, under.OnFeet) : default;
        }
        if (track.Has)
        {
            // DV371: no level change is a jump (an announced ride crosses the level over its ticks, a fall eases down)
            RenderPose p = track.Pose;
            float ramp = !track.OnFeet && RampOn != null && RampOn(p.X, p.Y, p.Z, out float h) ? h : 0f;
            // DV397: a ladder's climber is drawn on the ladder
            (float px, float py) = track.Pull.Pull(p.X, p.Y, p.Z, entity.State.Ride, _renderTick, _replica.Tick, _dt, _ladderAt, _stepladderDir, entity.State.Dir, _replica.IsSolid);
            // DV416: a free motion's height above its level's floor counts as the drawn height, so its fall to the level below is no jump to ease; so does the height of a body's feet
            track.Pose = p with { X = px, Y = py, Climb = (float)track.Pull.Share, Rise = track.Rise.Rise(p.X, p.Y, p.Z, ramp + track.Lift, entity.State.Ride, _renderTick, _replica.Tick, _clock) + track.Lift, OnFeet = track.OnFeet };
        }
        pose = track.Pose;
        return track.Has;
    }

    /// <summary>
    /// DV890: the mob <paramref name="entity"/> is drawn riding this frame (its mount, version 103, drawn on its level), null when it rides none;
    /// asked after its pose (<see cref="TryGetPose"/>).
    /// </summary>
    public ReplicaEntity DrawnMount(ReplicaEntity entity)
        => entity != null && _tracks.TryGetValue(entity.Id, out Track track) && track.Frame == _frame && track.MountId != 0
            && _replica.TryGet(track.MountId, out ReplicaEntity mount) ? mount : null;

    // What a mob is buckled to by the server's word (its mount while its posture says buckled: version 103 a mob, 116 an object too), when the
    // replica has it and it is not buckled itself (no loop of two riders)
    // DV1719: a ridden vehicle that drives freely (its place comes with it; the golf cart keeps tg's steps and has none)
    /// <summary>A ridden vehicle that moves off the tile grid (DV1719): it has a continuous place of its own.</summary>
    public static bool IsFreeRide(ReplicaEntity entity) => entity.HasPos && entity.TypePath?.StartsWith("/obj/vehicle/ridden", StringComparison.Ordinal) == true;

    // Whether the own predicted body sits buckled on the entity with this id.
    private bool OwnRides(long id)
        => _own != null && _own.Active && !_own.TileDriven && _replica.TryGet(_replica.OwnEntity, out ReplicaEntity own)
            && PostureBits.IsBuckled(own.State.Posture) && RiderPose.MountId(own.State) == id;

    private ReplicaEntity MountOf(ReplicaEntity rider)
    {
        long id = RiderPose.MountId(rider.State);
        return id != 0 && _replica.TryGet(id, out ReplicaEntity mount) && !mount.IsVisual && !PostureBits.IsBuckled(mount.State.Posture) ? mount : null;
    }

    // DEVIATION(DV1082): a mob with no capsule (never player-controlled) has no sampled posture; its wire posture is kept only for a dead basic
    // mob, so that it can be drawn lying (DrawnPosture). Every other such mob is drawn standing, as before.
    private static byte UnsampledPosture(ReplicaEntity entity)
        => BasicMobLying.IsLimpLying(entity.TypePath, entity.State.Posture) ? entity.State.Posture : (byte)0;

    private bool Evaluate(ReplicaEntity entity, Track track, out RenderPose pose)
    {
        EntityState state = entity.State;
        (RenderPose drawn, float lift, bool shown) = (track.Pose, track.Lift, track.Shown);
        (float offX, float offY, float offUp) = track.Off.Value;
        track.From = drawn with { X = drawn.X - offX - track.Aside.X, Y = drawn.Y - offY - track.Aside.Y };
        track.Off.Close(_dt);
        track.Lift = 0f;
        track.OnFeet = false;
        track.Counted = true;
        bool known = true;
        // DEVIATION(DV2023): what the own body drags, pushed or let go, and what slides by near it, is the prediction's, as the body itself: the server's word on it is a round trip old
        if (_own != null && _replica.TryGetTaken(entity.Id, out MotionState taken) && _own.TryDraw(entity.Id, out float x, out float y, out int z, out float up))
        {
            if (!track.Ahead)
                Overtake(entity, track, in taken, x, y, z, up, out pose);
            (track.Ahead, track.AheadAt, track.Held) = (true, _replica.Tick, false);
            pose = StandAt(entity, track, x, y, z, up, state.Yaw, entity.HasPos ? state.Posture : UnsampledPosture(entity));
        }
        else if (track.Ahead && state.Flight.IsNone && entity.SampleCount > 0 && entity.Sample(0).Tick is long last && last <= track.AheadAt + 1 && last > _renderTick)
        {
            // it came to rest there by the server's word, and that is newer than the time that is drawn, in which it still moves
            (x, y, up) = (MotionMath.ToTiles(state.PosX), MotionMath.ToTiles(state.PosY), MotionMath.ToTiles(state.Height) * TileSpace.TileSize);
            if (!track.Held && drawn.Z == state.Z)
                track.Off.Add((track.From.X - x, track.From.Y - y, lift - offUp - up), default);
            track.Held = true;
            pose = StandAt(entity, track, x, y, state.Z, up, state.Yaw, entity.HasPos ? state.Posture : UnsampledPosture(entity));
        }
        else
        {
            bool left = track.Ahead;
            if (left)
                (track.Ahead, track.Shown, track.HadPlace, track.HadFlight, track.Drift, track.Off) = (false, false, false, false, null, default);
            known = EvaluateBehind(entity, track, out pose);
            if (left && shown && known && pose.Z == drawn.Z)
                track.Off.Add((drawn.X - pose.X, drawn.Y - pose.Y, lift - track.Lift), default);
        }
        // DEVIATION(DV2024): who is on a rolling table is drawn on it where that is drawn, as far from its middle as the server had them at one and the same tick: the table may be the own
        // prediction's and they a round trip behind, or they the own body and the table behind that
        long table = RiderPose.StandsOn(entity, _replica);
        (float X, float Y) aside = default;
        if (known && table != 0 && _replica.TryGet(table, out ReplicaEntity rolls) && rolls.State.Flight.IsNone && TryGetPose(rolls, out RenderPose top) && top.Z == pose.Z)
        {
            (float tableX, float tableY) = WasAt(rolls, entity.IsOwn ? _replica.Own.Tick : _renderTick);
            (float errorX, float errorY) = entity.IsOwn && _own != null ? _own.VisualOffset : default;
            aside = (top.X - tableX - errorX, top.Y - tableY - errorY);
        }
        if (shown && table != track.Table)
            track.Off.Add((track.Aside.X - aside.X, track.Aside.Y - aside.Y, 0), default);
        (track.Table, track.Aside) = (table, aside);
        (offX, offY, offUp) = track.Off.Value;
        pose = pose with { X = pose.X + aside.X + offX, Y = pose.Y + aside.Y + offY };
        track.Lift += offUp;
        return known;
    }

    // Where the server had an entity at a tick, by the places it sent.
    private (float X, float Y) WasAt(ReplicaEntity entity, double tick)
    {
        int count = entity.SampleCount;
        for (int age = 0; age < count; age++)
        {
            EntitySample s = entity.Sample(age);
            _buffer[age] = new PoseSample(s.Tick, s.PosX, s.PosY, s.Z, s.Yaw, s.Posture, s.Height);
        }
        return SampleInterpolator.TryEvaluate(_buffer.AsSpan(0, count), tick, _replica.Tick, _options, out SampledPose at, _replica.LevelHeight) ? (at.X, at.Y) : (entity.State.X, entity.State.Y);
    }

    // The prediction has a thing from now on, a few ticks ahead of the server's word: it is drawn from where that has it by now, and as fast. What rests by the server's word begins there.
    private void Overtake(ReplicaEntity entity, Track track, in MotionState taken, float x, float y, int z, float up, out RenderPose pose)
    {
        EntityState state = entity.State;
        if (!EvaluateBehind(entity, track, out pose) || pose.Z != z || !entity.HasPos && !state.Flight.IsMoving)
            return;
        (double X, double Y) speed = default;
        if (state.Flight.IsMoving)
        {
            (double vx, double vy, _) = taken.Flow.Now;
            (double wasX, double wasY) = track.Shown && _dt > 0 ? ((pose.X - track.From.X) / _dt, (pose.Y - track.From.Y) / _dt) : (0, 0);
            speed = (wasX - vx * MotionMath.TicksPerSecond / MotionMath.SubunitsPerTile, wasY - vy * MotionMath.TicksPerSecond / MotionMath.SubunitsPerTile);
        }
        else // (somebody else dragged it until now)
            (x, y, up) = (MotionMath.ToTiles(state.PosX), MotionMath.ToTiles(state.PosY), MotionMath.ToTiles(state.Height) * TileSpace.TileSize);
        if (Apart(pose.X, pose.Y, x, y) <= JoinReach)
            track.Off.Add((pose.X - x, pose.Y - y, track.Lift - up), speed);
    }

    /// <summary>The own prediction was made again from the server's word: what it has elsewhere now is drawn on from where it was.</summary>
    public void OnReconciled()
    {
        foreach (long id in _replica.Taken)
        {
            if (!_tracks.TryGetValue(id, out Track track) || !track.Ahead || !_replica.TryGetTakenBefore(id, out MotionState was) || !_replica.TryGetTaken(id, out MotionState now))
                continue;
            ((double wasX, double wasY, _), (double nowX, double nowY, _)) = (was.Flow.Now, now.Flow.Now);
            (double speedX, double speedY) = ((wasX - nowX) / MotionMath.SubunitsPerTile, (wasY - nowY) / MotionMath.SubunitsPerTile); // (tiles a tick; a part of the next one is drawn already)
            (double x, double y) = (MotionMath.ToTiles(was.X - now.X) + speedX * _own.Phase, MotionMath.ToTiles(was.Y - now.Y) + speedY * _own.Phase);
            double up = MotionMath.ToTiles(was.Height - now.Height + (was.Z - now.Z) * _replica.LevelHeight) * TileSpace.TileSize;
            if (Math.Abs(x) + Math.Abs(y) <= JoinReach)
                track.Off.Add((x, y, up), (speedX * MotionMath.TicksPerSecond, speedY * MotionMath.TicksPerSecond));
        }
    }

    // What is drawn by the server's word, at the render time.
    private bool EvaluateBehind(ReplicaEntity entity, Track track, out RenderPose pose)
    {
        EntityState state = entity.State;
        // DEVIATION(DV416) stage 2: the own body thrown is drawn on the server's arc, the camera with it (its capsule takes no wish in the air)
        FlightArc arc = entity.FlightAt(_renderTick, out FlightArc next);
        if (!arc.IsNone && (!entity.IsOwn || arc.IsMoving && !state.Flight.IsNone)) // (the own body is the prediction's again as soon as it has landed)
            return ArcPose(entity, track, arc, out pose);
        // D151: a ghost (tile-driven, no capsule) is drawn as any entity, by tg's glide from its replicated tiles.
        if (entity.IsOwn && _own != null && _own.Active && !_own.TileDriven)
        {
            (float x, float y, int z) = _own.RenderPosition(out float height);
            MotionState predicted = _own.Predicted;
            (track.Lift, track.OnFeet) = (height, true);
            bool lying = predicted.Posture == Posture.Lying;
            int angle = PostureBits.IsLying(state.Posture) ? PostureBits.LyingAngle(state.Posture) : 90;
            byte posture = PostureBits.Encode(lying, lying ? angle : 0, PostureBits.IsLimp(state.Posture));
            // DV1719: a rider faces the way the vehicle under it faces (the server turns it with the vehicle), not the way the view looks
            byte ownYaw = PostureBits.IsBuckled(state.Posture) && _replica.TryGet(RiderPose.MountId(state), out ReplicaEntity ride) && IsFreeRide(ride)
                ? BillboardMath.YawOfDir(state.Dir) : MoveWish.YawByte(_own.Yaw);
            pose = new RenderPose(x, y, z, state.Dir, ownYaw, posture);
            return true;
        }
        // DEVIATION(DV403): a thing on a moving tram is drawn in the tram's frame: where it stands on the car, the car where it is at the own
        // prediction's time (the own capsule rides it there), moving evenly
        bool onTram = _replica.TryTramAt(state.HasPos ? MotionMath.TileOf(state.PosX) : state.X, state.HasPos ? MotionMath.TileOf(state.PosY) : state.Y, state.Z, _replica.Tick, out TramRide tram);
        if (state.HasPos)
        {
            int count = entity.SampleCount;
            (int ux, int uy) = tram.Unit;
            for (int age = 0; age < count; age++)
            {
                EntitySample s = entity.Sample(age);
                int px = s.PosX, py = s.PosY;
                if (onTram && s.Z == state.Z && tram.Covers(MotionMath.TileOf(px), MotionMath.TileOf(py), tram.StepsBy(s.Tick)))
                {
                    int carried = tram.StepsBy(s.Tick) * MotionMath.SubunitsPerTile; // the sample on the car, as at the trip's start
                    px -= carried * ux;
                    py -= carried * uy;
                }
                _buffer[age] = new PoseSample(s.Tick, px, py, s.Z, s.Yaw, s.Posture, s.Height);
            }
            if (!SampleInterpolator.TryEvaluate(_buffer.AsSpan(0, count), _renderTick, _replica.Tick, _options, out SampledPose sampled, _replica.LevelHeight))
            {
                pose = default;
                return false;
            }
            (float dx, float dy) = Settle(entity, track, sampled.X, sampled.Y, sampled.Z);
            if (onTram)
            {
                float steps = (float)tram.StepsAt(DrawTick());
                dx += steps * ux;
                dy += steps * uy;
            }
            pose = StandAt(entity, track, dx, dy, sampled.Z, sampled.Height * TileSpace.TileSize, (byte)((int)MathF.Round(sampled.Yaw) & 255), sampled.Posture);
            return true;
        }
        track.Counted = !next.IsNone;
        if (onTram)
        {
            (float tx, float ty) = _replica.TramDrawShift(state.X, state.Y, state.Z, _replica.Tick, DrawTick());
            pose = new RenderPose(state.X + tx, state.Y + ty, state.Z, state.Dir, BillboardMath.YawOfDir(state.Dir), UnsampledPosture(entity));
            return true;
        }
        if (entity.SampleCount > 0)
        {
            // DV67: a tile-driven thing (one on a conveyor, a ghost) is drawn by the own body's glide along its tiles
            // (by the time since it was last drawn: a thing out of sight for a while is not evaluated every frame)
            double since = track.Drift == null ? 0 : _clock - track.DriftClock;
            track.DriftClock = _clock;
            bool left = track.Drift == null && (track.HadFlight || track.HadPlace);
            (float ownX, float ownY) = !next.IsNone || left ? OwnPoint(entity) : (0f, 0f);
            if (left)
            {
                // DV416: from where its free motion, or a place of its own, left it to its tile
                track.Drift = TileDrift.NewGlide();
                track.Drift.Start(track.LeftAt.X - ownX, track.LeftAt.Y - ownY, track.LeftAt.Z);
            }
            track.HadFlight = track.HadPlace = false;
            // (a free motion that is announced but starts only after the drawn time: it stays where that starts, as high too, not on the tile the server has it on by now)
            (double toX, double toY, int toZ) = next.IsNone ? (state.X, state.Y, state.Z) : (next.X0 - ownX, next.Y0 - ownY, next.Z);
            track.Lift = next.Lift0 * TileSpace.LevelHeight / FlightArc.PixelsPerTile;
            (float gx, float gy, int gz) = TileDrift.Step(track.Drift ??= TileDrift.NewGlide(), toX, toY, toZ, since, state.GlideSize);
            pose = new RenderPose(gx, gy, gz, state.Dir, BillboardMath.YawOfDir(state.Dir), UnsampledPosture(entity)); // a mob with an AI turns by its dir
            return true;
        }
        pose = default;
        return false;
    }

    // Where what has a place of its own is drawn on its way to (x, y): from where it was drawn until now, when it had none.
    private (float X, float Y) Settle(ReplicaEntity entity, Track track, float x, float y, int z)
    {
        if (!track.HadPlace)
        {
            (float ownX, float ownY) = track.HadFlight ? (0f, 0f) : OwnPoint(entity);
            if (track.Shown && track.From.Z == z)
                track.Smoother.Snap(track.From.X + ownX, track.From.Y + ownY, z);
            else
                track.Smoother.Snap(x, y, z);
        }
        return track.Smoother.Follow(x, y, z, _dt);
    }

    // The pose of what has a place of its own: a body, or a loose thing that stands off the middle of its tile (it is turned by its dir).
    private static RenderPose StandAt(ReplicaEntity entity, Track track, float x, float y, int z, float height, byte yaw, byte posture)
    {
        (track.Lift, track.OnFeet) = (height, true);
        (track.Drift, track.HadFlight, track.HadPlace, track.LeftAt) = (null, false, true, (x, y, z));
        return new RenderPose(x, y, z, entity.State.Dir, entity.HasPos ? yaw : BillboardMath.YawOfDir(entity.State.Dir), posture);
    }

    /// <summary>DV416: how long (seconds) a thing takes to come onto the path of a free motion that it was drawn beside when that took over.</summary>
    public const double JoinSeconds = 0.4;

    /// <summary>DV416: farther than this (tiles) from where it was drawn, a free motion starts in another place, not beside it.</summary>
    public const float JoinReach = 3f;

    // DEVIATION(DV416): a thing in free motion (a throw's arc, a fall, a slide) or resting where one left it is drawn on the server's own
    // segment at the render time. Where it was drawn beside that until now (by the glide, which trails the server's tile, or on along the old
    // segment, when the new one came late), it goes on from there and comes onto the segment's path. When it ends the tile glide starts from the point last drawn
    private bool ArcPose(ReplicaEntity entity, Track track, FlightArc arc, out RenderPose pose)
    {
        EntityState state = entity.State;
        (double fx, double fy, double fl) = arc.At(_renderTick);
        if (arc.Gravity > 0f && _renderTick > _replica.Tick)
            fl = Math.Max(fl, 0); // it may lie on the floor by now: the server's word of that is still on its way
        // DEVIATION(DV2035): what the own player throws goes along with their drawn body until its flight begins, and leaves from there
        track.Leaves = track.Shown ? track.Leaves && track.Arc == arc && _lastRenderTick < arc.StartTick : IsOwnThrow(arc);
        if (track.Leaves)
        {
            (float bodyX, float bodyY, int bodyZ) = _own.RenderPosition(out float height);
            (track.JoinX, track.JoinY) = (bodyX - arc.X0, bodyY - arc.Y0);
            track.JoinLift = ((height - _threw.Height) / TileSpace.LevelHeight + bodyZ - _threw.Z) * FlightArc.PixelsPerTile;
            double ticks = TicksToAim(arc);
            (track.Join, track.JoinOver) = (1 - Math.Clamp((_renderTick - arc.StartTick) / ticks, 0, 1), ticks / MotionMath.TicksPerSecond);
        }
        else if (!track.Shown)
            track.Join = 0;
        else if (!track.HadFlight || track.Arc != arc)
        {
            // the drawn point and the new segment's at one time: when it starts, or in the last frame, when it came later than that
            double when = _lastRenderTick, up = 0;
            (float ownX, float ownY) = track.HadFlight || track.HadPlace ? (0f, 0f) : OwnPoint(entity);
            (double fromX, double fromY) = (track.From.X + ownX, track.From.Y + ownY);
            if (track.HadFlight)
            {
                when = Math.Max(when, Math.Min(arc.StartTick, _renderTick));
                (fromX, fromY, up) = track.Arc.At(when);
                if (when > arc.StartTick)
                    up = Math.Max(up, 0); // (as it was drawn past its end)
                float still = Eased(track.Join);
                (fromX, fromY) = (fromX + track.JoinX * still, fromY + track.JoinY * still);
                up += track.JoinLift * still + (track.Arc.Z - arc.Z) * FlightArc.PixelsPerTile - arc.At(when).Lift + RampUnder(track.Arc, fromX, fromY);
            }
            (double toX, double toY, _) = arc.At(when);
            if (track.HadFlight)
                up -= RampUnder(arc, toX, toY);
            (track.JoinX, track.JoinY, track.JoinLift) = ((float)(fromX - toX), (float)(fromY - toY), (float)up);
            track.Join = Math.Abs(track.From.Z - arc.Z) <= 1 && Apart(track.JoinX, track.JoinY, 0, 0) <= JoinReach ? 1 : 0;
            track.JoinOver = JoinSeconds;
        }
        track.Join = Math.Max(0, track.Join - _dt / track.JoinOver);
        float beside = Eased(track.Join), x = (float)fx + track.JoinX * beside, y = (float)fy + track.JoinY * beside;
        track.Drift = null;
        track.Arc = arc;
        track.LeftAt = (x, y, arc.Z);
        (track.HadFlight, track.HadPlace) = (true, false);
        track.Lift = (float)((fl + track.JoinLift * beside) * TileSpace.LevelHeight / FlightArc.PixelsPerTile);
        track.OnFeet = arc.Gravity > 0f; // (what flies or falls has its height over the level's floor, what lies or slides over the stairs under it)
        byte yaw = entity.HasPos ? state.Yaw : BillboardMath.YawOfDir(state.Dir);
        pose = new RenderPose(x, y, arc.Z, state.Dir, yaw, state.Posture);
        return true;
    }

    // Whether a flight that is first drawn now is the own player's throw: it begins where they threw, a moment ago.
    private bool IsOwnThrow(in FlightArc arc)
    {
        if (!arc.IsMoving || arc.Z != _threw.Z || _clock - _threw.At > 1 || Apart(arc.X0, arc.Y0, _threw.X, _threw.Y) > 0.5f || _own is not { Active: true, TileDriven: false })
            return false;
        (float x, float y, int z) = _own.RenderPosition();
        return Math.Abs(z - arc.Z) <= 1 && Apart(x, y, arc.X0, arc.Y0) <= JoinReach;
    }

    // How long the own player's throw flies to where they aimed, or to the floor before that (ticks).
    private double TicksToAim(in FlightArc arc)
    {
        double way = _threw.Far / Math.Max(1e-3, Math.Sqrt(arc.VX * arc.VX + arc.VY * arc.VY));
        double fall = arc.Gravity > 0f ? (arc.VLift + Math.Sqrt(arc.VLift * arc.VLift + 2 * arc.Gravity * Math.Max(0f, arc.Lift0))) / arc.Gravity : way;
        return Math.Clamp(Math.Min(way, fall), 1, 60);
    }

    // How much higher than its arc says a thing is drawn at a point (tile pixels): on the stairs, but for what flies or falls over them.
    private double RampUnder(in FlightArc arc, double x, double y)
        => arc.Gravity == 0f && RampOn != null && RampOn((float)x, (float)y, arc.Z, out float height) ? height / TileSpace.LevelHeight * FlightArc.PixelsPerTile : 0;

    // Where on its tile an item lies (tiles off its middle): its picture is drawn that far off a tile's pose, and a free motion starts from there.
    private (float X, float Y) OwnPoint(ReplicaEntity entity)
        => PropKinds.IsItem(entity.TypePath) && _replica.TryGetAppearance(entity.State.Appearance, out AppearanceEntry look) ? (look.PixelX / 32f, look.PixelY / 32f) : (0f, 0f);

    // How much of a way is left at `blend` of it, eased at both ends.
    private static float Eased(double blend) => (float)(blend * blend * (3 - 2 * blend));

    private static float Apart(float ax, float ay, float bx, float by) => MathF.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

    // DV403: the time a tram's riders are drawn at: the own prediction's (its newest frame's tick and the share of the next one), so a rider
    // and the own capsule on one car keep their places; the render time without an own capsule
    private double DrawTick()
        => _own != null && _own.Active && !_own.TileDriven ? _replica.TickOfFrame(_own.NewestSeq) + _own.Phase : _renderTick;

    /// <summary>Adds to <paramref name="into"/> every mob that has a pose, as a candidate for the camera ray (the own mob included; the pick excludes it).</summary>
    public void GatherMobs(List<PickCandidate> into)
    {
        into.Clear();
        foreach (ReplicaEntity entity in _replica.Entities)
        {
            if (!entity.IsMob() || !TryGetPose(entity, out RenderPose pose))
                continue;
            into.Add(new PickCandidate(entity.Id, pose.X, pose.Y, pose.Z, PostureBits.IsLying(pose.Posture)));
        }
    }

    private sealed class Track
    {
        public long Frame = -1;
        public bool Has;
        public RenderPose Pose;
        public readonly PoseSmoother Smoother = new();
        public OwnGlide Drift;
        public double DriftClock;
        public readonly LevelRise Rise = new();
        public readonly LadderPull Pull = new();
        public float Lift; // how high it is above its level's floor this frame, metres: in free motion (DV416), or a body's feet
        public bool Counted; // Lift says how high it is; of what lies by its tile only the scene knows that
        public bool OnFeet; // a body: Lift is the height of its feet, on whatever it stands or as high as it flies
        public bool Shown; // it was drawn in the last frame
        public bool HadFlight; // DV416: it was in free motion when last drawn
        public FlightArc Arc; // DV416: the segment it was drawn along then
        public float JoinX, JoinY, JoinLift; // DV416: how far beside its segment it was drawn when that took over (tiles, tile pixels of height: stairs take it up at once)
        public double Join, JoinOver = JoinSeconds; // DV416: how much of that is left (1: all), and how long it takes to come onto the segment (seconds)
        public bool Leaves; // DV2035: the own player threw it, and it has not left their body before this frame
        public bool HadPlace; // DV2023: it had a place of its own when last drawn
        public bool Ahead, Held; // DV2023: it was drawn where the own prediction has it; or where the server has it now, not at the time that is drawn, since the prediction let go of it
        public long AheadAt; // the tick in which the prediction had it last
        public SpringOffset Off; // how far beside its place it is drawn since that changed at once
        public RenderPose From; // where the last frame would have drawn it without that
        public long Table; // DV2024: the rolling table it is on, 0 for none
        public (float X, float Y) Aside; // and how far that moves it from where it would be drawn without it
        public (float X, float Y, int Z) LeftAt; // where it was then
        public long MountId; // DV573, DV890: what it is drawn riding this frame, 0 for none
    }
}
