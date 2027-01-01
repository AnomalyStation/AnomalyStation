using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Version 133 (MessagesV133.cs): the loose things of the world, for the own prediction to collide with, push and drag; and what the own body took along, as its newest frame left it.
// Version 135: while the wind or a pull carries one over the floor it is where its flight says. Near the own body the prediction carries it on itself from there, frame by frame as the
// server does: so it stops at a wall and at the body, and is pushed, before the server's word comes.
public sealed partial class ReplicaWorld
{
    // Every loose thing: where the server has it, or where the own frames took it.
    private LooseThings _loose = new();

    // The things and persons that the own body took along since the acknowledged frame, or that the server says it did lately, and what slides by near it: the prediction has them until
    // the next private block. And where it had each when that came.
    private readonly SortedDictionary<long, (MotionState State, MotionParams Params)> _taken = new();
    private readonly Dictionary<long, MotionState> _takenBefore = new();

    // Those that something carries over the floor. The prediction has one from when it is this near the own body (tiles): it and a runner cannot meet within a slow connection's round
    // trip. It keeps that until it is this far off, so that a picture seldom goes back to the server's word while it slides.
    private readonly SortedDictionary<long, ReplicaEntity> _sliding = new();
    private const int ForetoldNear = 8, ForetoldFar = 14;
    private HashSet<long> _foretold = new(), _foretoldBefore = new();

    // Whose place or box a message changed. They are placed once all of it is applied: the box may be a new one of its table.
    private readonly List<ReplicaEntity> _looseTouched = new();

    // The bodies among the entities, gathered once after each message: the own prediction asks at every step of every frame.
    private readonly List<ReplicaEntity> _bodies = new();
    private bool _bodiesKnown;

    private List<ReplicaEntity> Bodies
    {
        get
        {
            if (!_bodiesKnown)
            {
                _bodies.Clear();
                foreach (ReplicaEntity e in Entities)
                    if (e.HasPos)
                        _bodies.Add(e);
                _bodiesKnown = true;
            }
            return _bodies;
        }
    }

    /// <summary>Where the own frames took a thing or a person along to, or where the server says they did; or how far something carried a thing near the own body by the newest frame.</summary>
    public bool TryGetTaken(long id, out MotionState state)
    {
        bool taken = _taken.TryGetValue(id, out (MotionState State, MotionParams Params) it);
        state = it.State;
        return taken;
    }

    /// <summary>Where that was, by the same frame, before the private blocks that came since the prediction was last made (<see cref="TellOwnState"/>).</summary>
    public bool TryGetTakenBefore(long id, out MotionState state) => _takenBefore.TryGetValue(id, out state);

    /// <summary>The ids of what the prediction has (<see cref="TryGetTaken"/>), in increasing order.</summary>
    public IReadOnlyCollection<long> Taken => _taken.Keys;

    private IReadOnlyList<long> TakenUnderWay()
    {
        List<long> under = null;
        if (_taken.Count > 0)
            foreach ((long id, (MotionState state, _)) in _taken)
                if (MotionStep.IsUnderWay(in state))
                    (under ??= new List<long>()).Add(id);
        return under ?? (IReadOnlyList<long>)[];
    }

    /// <summary>
    /// Whether a loose thing that is in the way of bodies stands on a tile, which the map does not tell (version 143). <paramref name="besides"/> does not count: what the own body
    /// drags is nothing to push off without gravity (tg's get_spacemove_backup).
    /// </summary>
    public bool HasLoose(int x, int y, int z, long besides = 0)
    {
        for (int i = WalkTile.Loose; _loose.At(x, y, z, (byte)i) is not 0 and long id; i++)
            if (id != besides && TryGet(id, out ReplicaEntity thing) && (thing.State.X, thing.State.Y, thing.State.Z) == (x, y, z) && thing.IsLoose
                && (LooseBodyOf(thing.State).Cargo.Box.Kind & BoxKind.Things) == 0)
                return true;
        return false;
    }

    internal void NoteLoose(ReplicaEntity entity) => _looseTouched.Add(entity);

    private void ForgetLoose()
    {
        _loose = new LooseThings();
        _taken.Clear();
        _takenBefore.Clear();
        _foretold.Clear();
        _looseTouched.Clear();
        _sliding.Clear();
    }

    private void PlaceLoose(ReplicaEntity entity)
    {
        EntityState s = entity.State;
        if (Slides(in s))
            _sliding[s.Id] = entity;
        else
            _sliding.Remove(s.Id);
        if (_taken.ContainsKey(s.Id))
            return;
        if (s.Loose.IsNone)
            _loose.Remove(s.Id);
        else
            _loose.Put(s.Id, LooseAt(in s, Tick), LooseBodyOf(in s));
    }

    // Whether the wind or a pull carries a loose thing over the floor. What was thrown flies over it, and stands on tg's tile for the others meanwhile.
    private static bool Slides(in EntityState s) => !s.Loose.IsNone && (s.Flags & EntityFlags.Thrown) == 0 && s.Flight is { IsMoving: true, Gravity: 0f, VLift: 0f };

    private static MotionState LooseAt(in EntityState s, long tick)
    {
        MotionState at = StateOf(in s);
        if (!Slides(in s))
            return at;
        (double x, double y, double lift) = s.Flight.At(tick);
        (at.X, at.Y, at.Z) = (MotionMath.Quantize((float)x), MotionMath.Quantize((float)y), s.Flight.Z);
        at.Height = (int)Math.Round(lift * MotionMath.SubunitsPerTile / FlightArc.PixelsPerTile);
        return at;
    }

    private static MotionState StateOf(in EntityState s) => new()
    {
        X = s.PosX, Y = s.PosY, Z = s.Z, Height = s.Height, Yaw = (ushort)(s.Yaw << 8), Posture = PostureBits.IsLying(s.Posture) ? Posture.Lying : Posture.Standing,
    };

    private MotionParams LooseBodyOf(in EntityState s)
    {
        if (s.Loose.Shape > _shapes.Count || _shapes[s.Loose.Shape - 1].All.Length == 0)
            throw Bad("the box of the loose thing " + s.Id + " is not in the table of shapes");
        return new MotionParams(0f, MotionStep.CargoRadius, false, 1, PassesFlaps: true, Passes: s.Loose.Passes,
            Cargo: new Cargo(s.Id, _shapes[s.Loose.Shape - 1].All[0], s.Loose.Weight, s.Loose.Gives));
    }

    // At the end of a message: everything loose is where the server has it, and what the own body took along is where it was after the acknowledged frame.
    private void TakeThings(OwnBlock block)
    {
        foreach (ReplicaEntity gone in _despawnedScratch)
        {
            _loose.Remove(gone.Id);
            _sliding.Remove(gone.Id);
        }
        _looseTouched.AddRange(_sliding.Values);
        if (!_ownUntold)
            _takenBefore.Clear();
        foreach ((long id, (MotionState was, _)) in _taken)
        {
            if (!_ownUntold) // (else the prediction was not made again since the last message: it still has them where they were before that)
                _takenBefore[id] = was;
            if (_byId.TryGetValue(id, out ReplicaEntity left))
                _looseTouched.Add(left);
        }
        _taken.Clear();
        (_foretold, _foretoldBefore) = (_foretoldBefore, _foretold);
        _foretold.Clear();
        foreach (ReplicaEntity entity in _looseTouched)
            if (_byId.TryGetValue(entity.Id, out ReplicaEntity live) && ReferenceEquals(live, entity))
                PlaceLoose(entity);
        _looseTouched.Clear();
        foreach (TakenThing t in block.Things)
            if (_byId.TryGetValue(t.Id, out ReplicaEntity entity) && (t.Radius != 0 || entity.IsLoose)) // (one that this client is not shown is none of its business)
                Take(t.Id, t.State, (t.Radius != 0 ? new MotionParams(0f, MotionMath.ToTiles(t.Radius), false, 1, PassesFlaps: t.PassesFlaps, Passes: t.Passes, Tall: (short)entity.State.Tall) : LooseBodyOf(entity.State)) with { Floats = t.Floats });
        if (!block.HasMotion)
            return;
        MotionState own = block.Motion;
        long seat = _byId.TryGetValue(_ownEntity, out ReplicaEntity me) && PostureBits.IsBuckled(me.State.Posture) ? me.State.Mount : 0; // (its eye goes with that, by the server's word)
        foreach ((long id, ReplicaEntity entity) in _sliding)
        {
            if (id == seat || _taken.ContainsKey(id) || !_loose.TryGet(id, out MotionState at, out MotionParams parameters)
                || at.Z != own.Z || Math.Max(Math.Abs(at.TileX - own.TileX), Math.Abs(at.TileY - own.TileY)) > (_foretoldBefore.Contains(id) ? ForetoldFar : ForetoldNear))
                continue;
            at.Flow = entity.State.Flight.FlowAt(Tick);
            // (farther off than the client knows what weighs anything, it is as at the end of that)
            (int x, int y) = (_ownParams.GravityX, _ownParams.GravityY);
            bool floats = MotionPredictor.IsWeightlessAt(in _ownParams, Math.Clamp(at.TileX, x - 3, x + 3), Math.Clamp(at.TileY, y - 3, y + 3)) == true;
            Take(id, in at, parameters with { Floats = floats });
            _foretold.Add(id);
        }
    }

    private void Take(long id, in MotionState state, in MotionParams parameters)
    {
        _taken[id] = (state, parameters);
        if (parameters.Cargo.Id != 0)
            _loose.Put(id, in state, in parameters);
    }

    // What the own body may take along: a loose thing, a person who sits on nothing, a vehicle. Not what flies through the air: the server's word on that is all.
    private bool TryGetThing(long id, out MotionState state, out MotionParams parameters)
    {
        if (!_byId.TryGetValue(id, out ReplicaEntity entity) || entity.State.Flight.IsMoving && !Slides(entity.State))
        {
            (state, parameters) = (default, default);
            return false;
        }
        if (_taken.TryGetValue(id, out (MotionState State, MotionParams Params) taken))
            (state, parameters) = taken;
        else if (!_loose.TryGet(id, out state, out parameters))
        {
            EntityState s = entity.State;
            if (!IsFreeRide(entity) && !(entity.HasPos && IsMob(entity) && !PostureBits.IsBuckled(s.Posture)))
                return false;
            bool lies = PostureBits.IsLying(s.Posture);
            state = StateOf(in s);
            parameters = new MotionParams(0f, s.Radius != 0 ? MotionMath.ToTiles(s.Radius) : MotionMath.DefaultRadius, false, 1, PassesFlaps: lies, Tall: (short)s.Tall); // (one who lies is in nobody's way, and as wide as he is)
        }
        // Whether it weighs anything: not on the rope of the own body while that flies, else as the server says of the tiles around that.
        MotionState own = _own.Motion;
        bool? weightless = state.Z == own.Z ? MotionPredictor.IsWeightlessAt(in _ownParams, state.TileX, state.TileY) : null;
        if (_ownParams.Pulling == id && MotionStep.Flies(in own, in _ownParams))
            parameters = parameters with { Floats = true };
        else if (weightless != null && parameters.Cargo.Id != 0)
            parameters = parameters with { Floats = weightless == true };
        else if (weightless != null)
            state.Driver = weightless == true ? MotionDriver.ZeroG : state.Driver == MotionDriver.ZeroG ? MotionDriver.Grounded : state.Driver;
        return true;
    }

    // Whether somebody drags the own mob or has it in his grip, or it stands on a rolling table, which others take along.
    private bool IsPulled() => _byId.TryGetValue(_ownEntity, out ReplicaEntity me) && me.State.Mount != 0 && !PostureBits.IsBuckled(me.State.Posture);
}
