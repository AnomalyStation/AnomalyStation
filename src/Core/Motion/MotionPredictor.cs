namespace Anomaly.Core.Motion;

// Owner: the contract is the M2 contracts step's (frozen); the bodies are M2 P4's. Users: the Godot client (M2 P8) and the
// bots (M2 P6); the headless prediction tests of the integration step.

/// <summary>What one <see cref="MotionPredictor.Reconcile"/> found.</summary>
/// <param name="AckedSeq">The frame seq the authoritative state follows (<c>lastInputSeq</c>).</param>
/// <param name="Replayed">How many newer frames were replayed on top of it.</param>
/// <param name="ErrorTiles">The distance between the old prediction for the newest frame and the new one, in tiles.</param>
/// <param name="Kind">What the predictor did with the difference.</param>
public readonly record struct Reconciliation(uint AckedSeq, int Replayed, float ErrorTiles, CorrectionKind Kind);

/// <summary>How a prediction error is shown (scope 2d "Reconciliation").</summary>
public enum CorrectionKind : byte
{
    /// <summary>Under <see cref="MotionPredictor.IgnoreBelowTiles"/> (1 cm): nothing to do; the replayed state is taken as is.</summary>
    None = 0,

    /// <summary>Up to <see cref="MotionPredictor.SnapAboveTiles"/> (a tile; <see cref="MotionPredictor.SlideReachTiles"/> while the server's state slides): the replayed state is taken, and the visible error decays over about <see cref="MotionPredictor.DecaySeconds"/>.</summary>
    Smoothed = 1,

    /// <summary>More: the view snaps to the replayed state.</summary>
    Snapped = 2,
}

/// <summary>
/// The counters the prediction tests read ("zero corrections when walking alone", scope 2l). A reconciliation while the body cannot
/// move itself (<see cref="MotionParams.CanMove"/> false: carried in a transit tube pod, buckled, stunned) is no misprediction, the
/// server alone moves it: it is counted in <see cref="Carried"/>, not in <see cref="Corrections"/>, <see cref="Snaps"/> or <see cref="Mismatches"/>.
/// </summary>
public struct PredictionCounters
{
    /// <summary>Authoritative states reconciled.</summary>
    public long Reconciliations;

    /// <summary>Reconciliations whose error was at least <see cref="MotionPredictor.IgnoreBelowTiles"/> (Smoothed plus Snapped).</summary>
    public long Corrections;

    /// <summary>Reconciliations that snapped.</summary>
    public long Snaps;

    /// <summary>Reconciliations whose replayed state differed from the old prediction in any bit (also below 1 cm): the bit-exactness check of scope 2l.</summary>
    public long Mismatches;

    /// <summary>Reconciliations with an error of at least <see cref="MotionPredictor.IgnoreBelowTiles"/> while the body could not move itself.</summary>
    public long Carried;

    /// <summary>The largest error seen, in tiles.</summary>
    public float MaxErrorTiles;

    /// <summary>Frames dropped because the ring was full (the server acknowledged nothing for <see cref="MotionPredictor.Capacity"/> frames).</summary>
    public long Overflows;

    /// <summary>
    /// M4c slice 7: reconciliations of a weightless capsule that the client did not predict (D146). Since DV69 a weightless capsule is
    /// predicted as any other (its push-offs, its jetpack flight and its drift), so none are counted.
    /// </summary>
    public long ServerDriven;
}

/// <summary>
/// Own-capsule prediction (D103, scope 2d): the client steps its own capsule with <see cref="MotionStep.Step"/> on each
/// input frame it sends, keeps a ring of the frames with the state predicted after each, and on every Delta resets to the
/// server's state after the acknowledged frame (<c>lastInputSeq</c>), replays the later frames through the same step and
/// view, and compares. Engine-free and single-threaded: the Godot client calls it from <c>_Process</c>, the bots from their
/// update.
/// <para>
/// The client's tick: once per server tick of its input clock it calls <see cref="Push"/> (which assigns the seq and steps
/// the prediction), sends <see cref="CopyRecentFrames"/> (the newest up to <see cref="Redundancy"/> frames) on the Input
/// channel, and draws <see cref="Predicted"/> plus <see cref="VisualOffset"/> (and a render-only partial step of its own).
/// On each Delta with an own block it calls <see cref="Reconcile"/>; every frame it calls <see cref="Decay"/>.
/// </para>
/// </summary>
public sealed class MotionPredictor
{
    /// <summary>The error below which a reconciliation changes nothing visible: 1 cm at 2 m tiles.</summary>
    public const float IgnoreBelowTiles = 0.005f;

    /// <summary>The error above which the view snaps instead of smoothing: one tile.</summary>
    public const float SnapAboveTiles = 1f;

    /// <summary>
    /// The error up to which a correction is still smoothed while the server's state slides (tg moved the mob: a pull of the bed one lies
    /// on, the wind, a shove; diagonal, or two tiles weightless): the slide is shown as the glide it is, not as a jump.
    /// </summary>
    public const float SlideReachTiles = 3f;

    /// <summary>About how long a smoothed error takes to disappear.</summary>
    public const float DecaySeconds = 0.1f;

    /// <summary>The same for a shove, most of whose half a second is over when the client hears of it: the view catches up at about a run's speed instead of jumping most of two metres.</summary>
    public const float ShoveDecaySeconds = 0.3f;

    /// <summary>
    /// How many steps after the one with a shot or a throw the push that it gives its own player acts, on the server too: the step between them is on the player's screen already
    /// while they act.
    /// </summary>
    public const int PushSteps = 2;

    /// <summary>Frames repeated in every input message (scope 2d: "each message repeating the last 4 frames").</summary>
    public const int Redundancy = 4;

    // The pending frames (sent, not yet acknowledged) with the state predicted after each, oldest first, in a ring.
    private readonly MotionInput[] _frames;
    private readonly MotionState[] _after;
    private int _head;   // index of the oldest pending frame
    private int _count;  // pending frames

    // The newest frames pushed, acknowledged or not, for the input message's redundancy (newest last).
    private readonly MotionInput[] _recent = new MotionInput[Redundancy];
    private int _recentCount;

    private MotionState _predicted;
    private uint _nextSeq = 1;
    private uint _ackedSeq;
    private PredictionCounters _counters;
    private float _offsetX;
    private float _offsetY;
    private float _offsetH;
    private float _decayRate; // tiles per second of the linear decay of the visible error

    // The walk/run toggles sent and not yet acknowledged: the seq of the frame each takes effect at (ToggleIntentAt).
    private readonly List<uint> _intentToggles = new();

    // The own pushes that the server has not told yet: the action each comes from, the frame it acts at and the speed it adds (PushAt).
    private readonly List<(uint Action, uint Seq, short X, short Y, short Z)> _pushes = new();

    /// <summary>A predictor that starts from <paramref name="start"/> with a ring of <paramref name="capacity"/> frames.</summary>
    public MotionPredictor(in MotionState start, int capacity = 64)
    {
        if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "The ring holds at least one frame.");
        _frames = new MotionInput[capacity];
        _after = new MotionState[capacity];
        _predicted = start;
    }

    /// <summary>The ring's size: frames that can wait for an acknowledgement.</summary>
    public int Capacity => _frames.Length;

    /// <summary>The predicted state after the newest pushed frame.</summary>
    public MotionState Predicted => _predicted;

    /// <summary>The drift direction after the newest predicted input, including sub-tile thrust.</summary>
    public MotionParams PredictedParams { get; private set; }

    /// <summary>The seq the next <see cref="Push"/> gives (1 for the first).</summary>
    public uint NextSeq => _nextSeq;

    /// <summary>The seq of the last frame the server acknowledged (0: none).</summary>
    public uint AckedSeq => _ackedSeq;

    /// <summary>Frames sent and not yet acknowledged.</summary>
    public int Pending => _count;

    /// <summary>The newest frame pushed: what the server repeats while no other comes (D331).</summary>
    public MotionInput Newest { get; private set; }

    /// <summary>Seqs the server has taken without a frame of this client since the last <see cref="Push"/>: the client hung, and the server repeated its last frame (D331).</summary>
    public int StoodIn { get; private set; }

    /// <summary>The counters of every reconciliation so far.</summary>
    public PredictionCounters Counters => _counters;

    /// <summary>The visible error still being smoothed away, in tiles: draw the capsule (and the camera) at <see cref="Predicted"/> plus this.</summary>
    public (float X, float Y) VisualOffset => (_offsetX, _offsetY);

    /// <summary>The same for how high it is, in tiles.</summary>
    public float VisualHeightOffset => _offsetH;

    /// <summary>
    /// A new frame for the next tick: gives it the next seq, steps the prediction with it under <paramref name="parameters"/>
    /// (the newest the server sent) and <paramref name="view"/>, rings the frame with the state after it, and returns the
    /// frame to send. A full ring drops its oldest frame (<see cref="PredictionCounters.Overflows"/>).
    /// </summary>
    public MotionInput Push(sbyte moveX, sbyte moveY, ushort yaw, MotionInputFlags flags, in MotionParams parameters, ICollisionView view, MotionEvents events = null, sbyte moveZ = 0)
    {
        ArgumentNullException.ThrowIfNull(view);
        var frame = new MotionInput(_nextSeq++, moveX, moveY, yaw, flags, moveZ);
        Newest = frame;
        StoodIn = 0;
        if (events == null)
        {
            events = _replayEvents;
            events.Clear();
        }
        PredictedParams = StepFrame(ref _predicted, in frame, in parameters, view, events);
        if (_count == _frames.Length)
        {
            _head = (_head + 1) % _frames.Length;
            _count--;
            _counters.Overflows++;
        }
        int slot = (_head + _count) % _frames.Length;
        _frames[slot] = frame;
        _after[slot] = _predicted;
        _count++;
        if (_recentCount < Redundancy)
            _recent[_recentCount++] = frame;
        else
        {
            Array.Copy(_recent, 1, _recent, 0, Redundancy - 1);
            _recent[Redundancy - 1] = frame;
        }
        return frame;
    }

    /// <summary>Copies the newest frames (up to <paramref name="max"/>, newest last) into <paramref name="into"/>; returns how many.</summary>
    public int CopyRecentFrames(Span<MotionInput> into, int max = Redundancy)
    {
        int n = Math.Min(Math.Min(max, _recentCount), into.Length);
        if (n <= 0) return 0;
        for (int i = 0; i < n; i++)
            into[i] = _recent[_recentCount - n + i];
        return n;
    }

    /// <summary>
    /// The server's state after frame <paramref name="ackedSeq"/> (the private block of a Delta): drops the acknowledged
    /// frames, resets to <paramref name="authoritative"/>, replays the frames after it with <paramref name="parameters"/>
    /// and <paramref name="view"/>, compares the result with the old prediction of the newest frame, and smooths or snaps
    /// the difference (<see cref="CorrectionKind"/>). An acknowledgement older than the last one is ignored (a Delta that
    /// arrived out of order); the same acknowledgement again is reconciled (the server may have stepped a repeated frame or
    /// been displaced by tg since). A body that somebody drags (<paramref name="pulled"/>) is carried: its place is theirs to say. <paramref name="done"/>: how many of the
    /// player's actions the server has settled.
    /// </summary>
    public Reconciliation Reconcile(in MotionState authoritative, uint ackedSeq, in MotionParams parameters, ICollisionView view, bool pulled = false, uint done = uint.MaxValue)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (ackedSeq < _ackedSeq)
            return new Reconciliation(ackedSeq, 0, 0f, CorrectionKind.None);
        // The server went on without frames of this client, which hung: nothing the client could have predicted
        bool alone = _nextSeq <= ackedSeq || StoodIn > 0;
        _ackedSeq = ackedSeq;
        // D331: the server stood in for seqs this client has not made yet (its own frames came late): they are taken, the next frame follows them
        if (_nextSeq <= ackedSeq)
        {
            StoodIn += (int)Math.Min(ackedSeq - _nextSeq + 1, InputClock.MostStoodIn);
            _nextSeq = ackedSeq + 1;
            _recentCount = 0; // the redundant frames sent again are consecutive: none from before the gap
        }
        while (_count > 0 && _frames[_head].Seq <= ackedSeq)
        {
            _head = (_head + 1) % _frames.Length;
            _count--;
        }
        _intentToggles.RemoveAll(seq => seq <= ackedSeq); // the server's parameters after the acknowledged frame have them
        for (int i = 0; i < _pushes.Count; i++)
            if (_pushes[i].Action > done) // the action came late: it is taken with the next frame at the earliest
                _pushes[i] = _pushes[i] with { Seq = Math.Max(_pushes[i].Seq, ackedSeq + 1 + PushSteps) };
        _pushes.RemoveAll(push => push.Seq <= ackedSeq);

        MotionState old = _predicted;
        MotionState state = authoritative;
        MotionParams replayParams = parameters;
        for (int i = 0; i < _count; i++)
        {
            int slot = (_head + i) % _frames.Length;
            _replayEvents.Clear();
            replayParams = StepFrame(ref state, in _frames[slot], in replayParams, view, _replayEvents);
            _after[slot] = state;
        }
        view.SteppingFrame = _nextSeq - 1;
        _predicted = state;
        PredictedParams = replayParams;

        _counters.Reconciliations++;
        // tg's climb (do_climb's forceMove) finished: the server slides the body up onto a table, which is not the player's step
        bool climbed = !old.Slide.Active && authoritative.Slide is { Active: true } climb
            && MotionStep.RestHeight(view, climb.TargetX, climb.TargetY, authoritative.Z, in parameters) > authoritative.Height;
        // D325: an elevator's car moved its rider a level (tg's group_move on the lift's timer) or a ladder its climber: a carry, as a transit tube's
        bool lifted = old.Z != state.Z && (view.OnLift(state.TileX, state.TileY, state.Z) || view.OnLift(old.TileX, old.TileY, old.Z));
        // (how high in the world: a fall that one side made a tick before the other is a small error, a lift's or a ladder's level a whole one)
        float eh = MotionMath.ToTiles(old.Height - state.Height + (old.Z - state.Z) * view.LevelHeight);
        // a level up or down the same column is the server's move too (tg's zMove, a hole that opened), but not the one a body flew itself: there it is where it was, by its height
        bool column = old.Z != state.Z && Math.Abs(old.TileX - state.TileX) <= 1 && Math.Abs(old.TileY - state.TileY) <= 1
            && !(MathF.Abs(eh) < SnapAboveTiles / 2 && MotionStep.Flies(in state, in parameters));
        bool shoved = authoritative.Lurch is { Active: true, Shoves: true }; // DV2013
        bool carried = !parameters.CanMove || climbed || lifted || column || shoved || pulled || alone; // only the server moves it: nothing the client could have predicted
        if (!SameBits(in old, in state) && !carried)
            _counters.Mismatches++;
        float ex = MotionMath.ToTiles(old.X - state.X);
        float ey = MotionMath.ToTiles(old.Y - state.Y);
        float error = old.Z != state.Z && !(MathF.Abs(eh) < SnapAboveTiles / 2) ? float.PositiveInfinity : MathF.Sqrt(ex * ex + ey * ey + eh * eh);
        if (error > _counters.MaxErrorTiles && !float.IsInfinity(error) && !carried)
            _counters.MaxErrorTiles = error;
        CorrectionKind kind;
        if (error < IgnoreBelowTiles)
        {
            kind = CorrectionKind.None; // taken as is: under a centimetre nobody sees it
        }
        // DV357: a client farther behind than a flow's period hears of a knot late: smoothed as a slide
        else if (error <= (authoritative.Slide.Active || shoved || authoritative.Flow.Active ? SlideReachTiles : SnapAboveTiles))
        {
            kind = CorrectionKind.Smoothed;
            Count(carried);
            // Draw where the old prediction was drawn, then let the difference decay to the new state.
            _offsetX += ex;
            _offsetY += ey;
            _offsetH += eh;
            _decayRate = MathF.Sqrt(_offsetX * _offsetX + _offsetY * _offsetY + _offsetH * _offsetH) / (shoved ? ShoveDecaySeconds : DecaySeconds);
        }
        else
        {
            kind = CorrectionKind.Snapped;
            Count(carried);
            if (!carried)
                _counters.Snaps++;
            ClearOffset();
        }
        if (float.IsInfinity(error))
            error = column ? 0f : SnapAboveTiles + 1f; // another level: a snap (no error shown, so no shake, for the server's move up or down a column)
        return new Reconciliation(ackedSeq, _count, error, kind);
    }

    // One frame's step, new or made again, as the server's bridge makes it. The answer: the parameters for the frame after it, as far as the client can tell.
    private MotionParams StepFrame(ref MotionState state, in MotionInput frame, in MotionParams parameters, ICollisionView view, MotionEvents events)
    {
        view.SteppingFrame = frame.Seq;
        ApplyTramCarry(ref state, view);
        MotionInput wish = frame;
        MotionParams known = UnblockedAt(frame.Seq, PushedAt(in state, frame.Seq, in parameters, view)), now = ParamsOf(ref state, ref wish, in known, view);
        MotionState before = state;
        int first = events.Count;
        bool driftedBefore = events.Drifting; // a caller's events may hold earlier frames: this frame's drift alone decides its halt
        events.Drifting = false;
        MotionStep.StepWithThings(ref state, in wish, in now, view, events);
        bool drifted = events.Drifting;
        events.Drifting |= driftedBefore;
        if (now.NoClip || before.Slide.Active || state.Slide.Active)
            return known;
        bool jets = MotionStep.Jets(in before, in now);
        if (jets || known.Jet.Thrust > 0 && before is { Driver: MotionDriver.Grounded, Flow.Active: false } && Weighs(in known, in state, view) == false)
        {
            bool halts = jets && (Weighs(in known, in state, view) == true
                || known.HaltsAtHandhold && !known.Jet.Steadies && frame is { MoveX: 0, MoveY: 0, MoveZ: 0 } && !MotionStep.IsTooFastToHold(in now)
                    && InReach(in state, in known, view, drifts: true));
            (short x, short y, short z) = halts ? default : jets ? MotionStep.DriftAfter(in before, in state, in now, view.LevelHeight) : MotionStep.DriftOnFrom(in before, in state, view.LevelHeight);
            return known with { DriftX = x, DriftY = y, DriftZ = z };
        }
        return drifted ? AfterDrift(in before, in state, in known, events, first, view) : AfterPush(in before, in state, in wish, in known, in now, view);
    }

    /// <summary>
    /// What <paramref name="frame"/> steps by where the capsule is: <paramref name="parameters"/>, the newest known, with all that the client can tell itself. A kick off a floor
    /// turns the frame's wish (<see cref="MotionStep.Kicks"/>).
    /// </summary>
    public MotionParams ParamsOf(ref MotionState state, ref MotionInput frame, in MotionParams parameters, ICollisionView view)
    {
        MotionParams here = SpaceGateOf(in state, ref frame, InGravityOf(ref state, IntentAt(frame.Seq, UnblockedAt(frame.Seq, in parameters)), view), view);
        return MotionStep.Jets(in state, in here) ? MotionStep.Jetting(in frame, in here) : here;
    }

    private readonly MotionEvents _replayEvents = new();

    // DEVIATION(DV403): the server's tram steps in its world phase, before the capsules: one that steps in the frame's tick carries a capsule
    // standing on it by its tile, as the server's bridge does when tg's group_move moves the mob (MotionStep.Carry)
    private static void ApplyTramCarry(ref MotionState state, ICollisionView view)
    {
        (int dx, int dy) = view.TramCarry(state.TileX, state.TileY, state.Z);
        if (dx != 0 || dy != 0)
            MotionStep.Carry(ref state, dx, dy);
    }

    /// <summary>
    /// The player toggled walk and run with the action of frame <paramref name="seq"/> (a frame not pushed yet: the server applies the action
    /// before it steps that frame), so that frame and the later ones step at <see cref="MotionParams.IntentTilesPerTick"/> until the server's
    /// parameters after it arrive.
    /// </summary>
    public void ToggleIntentAt(uint seq) => _intentToggles.Add(seq);

    /// <summary>
    /// The player's own action number <paramref name="action"/> pushes the body, which has no weight, off with frame <paramref name="seq"/> (<see cref="PushSteps"/>): so much is
    /// added to its drift then, 1/<see cref="Flow.Unit"/> subunit a tick, until the server's parameters after that frame arrive.
    /// </summary>
    public void PushAt(uint action, uint seq, short x, short y, short z) => _pushes.Add((action, seq, x, y, z));

    /// <summary>The parameters with the own pushes that act at frame <paramref name="seq"/>. As on the server a handhold in reach holds the body, and one with weight stands fast.</summary>
    public MotionParams PushedAt(in MotionState state, uint seq, in MotionParams parameters, ICollisionView view)
    {
        MotionParams pushed = parameters;
        foreach ((_, uint at, short x, short y, short z) in _pushes)
            if (at == seq && !(Weighs(in parameters, in state, view) ?? state.Driver != MotionDriver.ZeroG) && !(parameters.HaltsAtHandhold && InReach(in state, in parameters, view)))
                pushed = pushed with { DriftX = Sum(pushed.DriftX, x), DriftY = Sum(pushed.DriftY, y), DriftZ = Sum(pushed.DriftZ, z) };
        return pushed;

        static short Sum(short a, short b) => (short)Math.Clamp(a + b, -short.MaxValue, short.MaxValue);
    }

    // The parameters frame seq steps with: an odd number of toggles at or before it swaps the speed and the move delay for the other intent's.
    // shortcut: OtherTilesPerTick (the other gravity kind's speed) keeps the old intent's, until the server's parameters arrive.
    private MotionParams IntentAt(uint seq, in MotionParams parameters)
    {
        int toggles = 0;
        foreach (uint at in _intentToggles)
            if (at <= seq)
                toggles++;
        if ((toggles & 1) == 0 || !(parameters.IntentTilesPerTick > 0f))
            return parameters;
        return parameters with
        {
            TilesPerTick = parameters.IntentTilesPerTick,
            IntentTilesPerTick = parameters.TilesPerTick,
            MoveDelayTicks = parameters.IntentMoveDelayTicks,
            IntentMoveDelayTicks = parameters.MoveDelayTicks,
        };
    }

    // Protocol version 50: from the UnblockTicks-th frame after the acknowledged one tg's drift input block no longer holds the capsule.
    private MotionParams UnblockedAt(uint seq, in MotionParams parameters)
        => !parameters.CanMove && parameters.UnblockTicks > 0 && seq - _ackedSeq >= (uint)parameters.UnblockTicks ? parameters with { CanMove = true, UnblockTicks = 0 } : parameters;

    private void Count(bool carried)
    {
        if (carried)
            _counters.Carried++;
        else
            _counters.Corrections++;
    }

    /// <summary>
    /// The parameters a frame steps with where the capsule now is (protocol version 48): on a tile of <see cref="MotionParams.GravityMask"/>
    /// whose kind differs from the mask's centre the speed is <see cref="MotionParams.OtherTilesPerTick"/>, and the driver turns
    /// <see cref="MotionDriver.ZeroG"/> on a weightless tile and back to <see cref="MotionDriver.Grounded"/> off one, as the server's bridge
    /// turns it at the start of the step from the mob's tile (a slide's target while sliding).
    /// </summary>
    public static MotionParams InGravityOf(ref MotionState state, in MotionParams parameters, ICollisionView view = null)
    {
        if (parameters.GravityMask == 0 || state.Driver == MotionDriver.Thrown)
            return parameters;
        int dx = (state.Slide.Active ? MotionMath.TileOf(state.Slide.TargetX) : state.TileX) - parameters.GravityX;
        int dy = (state.Slide.Active ? MotionMath.TileOf(state.Slide.TargetY) : state.TileY) - parameters.GravityY;
        if (Math.Abs(dx) > 3 || Math.Abs(dy) > 3)
            return parameters;
        bool weightless = !state.Slide.Active && LeansOver(in state, view) ? state.Driver == MotionDriver.ZeroG : IsWeightless(in parameters, dx, dy, state.Z);
        if (weightless)
            state.Driver = MotionDriver.ZeroG;
        else if (state.Driver == MotionDriver.ZeroG)
            state.Driver = MotionDriver.Grounded;
        bool centre = ((parameters.GravityMask >> 24) & 1) != 0;
        return weightless == centre ? parameters : parameters with { TilesPerTick = parameters.OtherTilesPerTick };
    }

    /// <summary>
    /// On a weightless tile tg's gate refuses a step with nothing to push off (<c>get_spacemove_backup</c>: a dense tile around), unless the mob may
    /// steer without. A thing straight ahead of the wish is no handhold: tg does not push off a dense
    /// thing the mob moves into (mob_movement.dm:347), so a step into a door with nothing else in reach is refused and never bumps it. With no handhold a floor or a ceiling that
    /// it touches is something to kick off (DV2051).
    /// shortcut: other people, whom tg takes for a handhold too, are not looked at, until a play test shows them missed.
    /// </summary>
    private static MotionParams SpaceGateOf(in MotionState state, ref MotionInput input, MotionParams parameters, ICollisionView view)
    {
        if (state.Driver != MotionDriver.ZeroG || parameters.NoClip || !parameters.CanMove)
            return parameters;
        // parameters made where the mob had gravity tell OtherCanMove; ones made weightless tell SteersByHandhold (DV534)
        bool fromGround = parameters.GravityMask != 0 && ((parameters.GravityMask >> 24) & 1) == 0;
        if (fromGround ? parameters.OtherCanMove : !parameters.SteersByHandhold)
            return parameters;
        return InReach(in state, in parameters, view, moving: MotionFacing.FlightDir(in input)) || MotionStep.Kicks(in state, in parameters, view, ref input)
            ? parameters : parameters with { CanMove = false };
    }

    // tg's get_spacemove_backup (mob_movement.dm:306) as the view knows it: DV534's handhold (a solid cell, a pane, a lattice) within an arm's reach, or for one who drifts
    // within touch, but not a thing in the cell the mob moves into (moving, the BYOND direction of the gate's step).
    private static bool InReach(in MotionState state, in MotionParams parameters, ICollisionView view, bool drifts = false, byte moving = MotionDir.None)
    {
        int aheadX = (moving & MotionDir.East) != 0 ? 1 : (moving & MotionDir.West) != 0 ? -1 : 0;
        int aheadY = (moving & MotionDir.North) != 0 ? 1 : (moving & MotionDir.South) != 0 ? -1 : 0;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                int x = state.TileX + dx, y = state.TileY + dy;
                if (view.IsHandhold(x, y, state.Z) && !((dx != 0 || dy != 0) && dx == aheadX && dy == aheadY && !view.HoldsAhead(x, y, state.Z))
                    && MotionStep.CanHold(in state, in parameters, view.ShapeAt(x, y, state.Z), view.IsLattice(x, y, state.Z), x, y, drifts))
                    return true;
            }
        }
        return false;
    }

    // The drift after a tick of it. What it runs into turns it back (MotionStep.Bounces) or ends it (tg's after_move of a move that failed, drift_handler.dm:144); so does a floor with weight, or a handhold that it
    // touches (DV534), and the keys work from the next step on.
    private static MotionParams AfterDrift(in MotionState before, in MotionState after, in MotionParams known, MotionEvents events, int first, ICollisionView view)
    {
        bool weighs = Weighs(in known, in after, view) == true;
        if (!weighs && MotionStep.Bounces(in before, in after, in known, view.LevelHeight, out (short X, short Y, short Z) back))
            return known with { DriftX = back.X, DriftY = back.Y, DriftZ = back.Z };
        for (int i = first; i < events.Count; i++)
            if (events[i].Kind == MotionEventKind.Pressing)
                return known with { DriftX = 0, DriftY = 0, DriftZ = 0 };
        if (before.Flow.Active || !(weighs || known.HaltsAtHandhold && !MotionStep.IsTooFastToHold(in known) && InReach(in after, in known, view, drifts: true)))
            return known;
        return known with { DriftX = 0, DriftY = 0, DriftZ = 0 };
    }

    // Whether something stands in the middle of the tile that the middle of a body is over: the niche before a shut door, the rim of a machine's tile. The server leaves its mob on
    // the tile it came from then (LocomotionSeam.Footing), so it has the weight that it had there.
    private static bool LeansOver(in MotionState state, ICollisionView view) => view?.ShapeAt(state.TileX, state.TileY, state.Z).IsOver(0f, 0f) == true;

    // WeightAt for a body where it is, before its driver turns.
    private static bool? Weighs(in MotionParams parameters, in MotionState state, ICollisionView view)
        => parameters.GravityMask != 0 && LeansOver(in state, view) ? state.Driver != MotionDriver.ZeroG : WeightAt(in parameters, state.TileX, state.TileY, state.Z);

    /// <summary>Whether a body has weight on the tile (x, y, z), as the masks of the parameters tell; null outside them.</summary>
    public static bool? WeightAt(in MotionParams parameters, int x, int y, int z)
    {
        int dx = x - parameters.GravityX, dy = y - parameters.GravityY;
        return parameters.GravityMask == 0 || Math.Abs(dx) > 3 || Math.Abs(dy) > 3 ? null : !IsWeightless(in parameters, dx, dy, z);
    }

    /// <summary>Whether a thing weighs nothing on the tile (x, y) of the body's level; null where the parameters do not tell.</summary>
    public static bool? IsWeightlessAt(in MotionParams parameters, int x, int y)
    {
        if (parameters.Weightless is 0 or MotionParams.GravityMaskAll)
            return parameters.Weightless == 0 ? null : true;
        int dx = x - parameters.GravityX, dy = y - parameters.GravityY;
        return Math.Abs(dx) > 3 || Math.Abs(dy) > 3 ? null : ((parameters.Weightless >> ((dy + 3) * 7 + dx + 3)) & 1) != 0;
    }

    // (a level that no mask is of is taken for the mob's own)
    private static bool IsWeightless(in MotionParams parameters, int dx, int dy, int z)
    {
        int bit = (dy + 3) * 7 + dx + 3;
        return parameters.WeightBelow != 0 && z == parameters.GravityZ - 1 ? ((parameters.WeightBelow >> bit) & 1) == 0 : ((parameters.GravityMask >> bit) & 1) != 0;
    }

    // DV177: the drift after a step that the body made itself: the step is an impulse along the way it went, also within a tile (the bridge's newtonian_move). Without weight it
    // sends the body off at the speed of a push, whatever its drift was; with something to hold on to in reach at its end it ends the drift instead (tg's handle_move). So does a
    // step off a floor onto a weightless tile, from where the body goes on while the gate refuses the keys (SpaceGateOf).
    private static MotionParams AfterPush(in MotionState before, in MotionState after, in MotionInput input, in MotionParams known, in MotionParams now, ICollisionView view)
    {
        bool pushes = before.Driver == MotionDriver.ZeroG ? now.CanMove && (input.MoveX != 0 || input.MoveY != 0 || input.MoveZ != 0)
            : before.Driver == MotionDriver.Grounded && known.CanMove && Weighs(in known, in after, view) == false;
        double dx = after.X - before.X, dy = after.Y - before.Y, dz = after.Height - before.Height + (after.Z - before.Z) * view.LevelHeight;
        double length = Length(dx, dy, dz);
        if (!pushes || length == 0)
            return known;
        double speed = known.HaltsAtHandhold && InReach(in after, in known, view) ? 0 : known.InertiaTilesPerTick * MotionMath.SubunitsPerTile * Flow.Unit / length;
        return known with { DriftX = (short)Math.Round(dx * speed), DriftY = (short)Math.Round(dy * speed), DriftZ = (short)Math.Round(dz * speed) };
    }

    private static double Length(double x, double y, double z) => Math.Sqrt(x * x + y * y + z * z);

    /// <summary>
    /// Lets <paramref name="seconds"/> of render time pass: the visible error decays toward zero, linearly, so that an
    /// error disappears <see cref="DecaySeconds"/> (a shove's <see cref="ShoveDecaySeconds"/>) after the correction that made it.
    /// </summary>
    public void Decay(float seconds)
    {
        if (!(seconds > 0f) || (_offsetX == 0f && _offsetY == 0f && _offsetH == 0f))
            return;
        float length = MathF.Sqrt(_offsetX * _offsetX + _offsetY * _offsetY + _offsetH * _offsetH);
        float left = length - _decayRate * seconds;
        if (left <= 0f || length == 0f)
        {
            ClearOffset();
            return;
        }
        float k = left / length;
        _offsetX *= k;
        _offsetY *= k;
        _offsetH *= k;
    }

    private void ClearOffset() => _offsetX = _offsetY = _offsetH = _decayRate = 0f;

    /// <summary>
    /// Shows the prediction from where something else drew the capsule (M4c slice 7: the own body leaving zero gravity, drawn until then by
    /// tg's glide): the visible error becomes (<paramref name="dx"/>, <paramref name="dy"/>) tiles and decays as a correction's does
    /// (<see cref="DecaySeconds"/>); more than <see cref="SnapAboveTiles"/> is not shown (the view snaps). Counts nothing.
    /// </summary>
    public void Blend(float dx, float dy)
    {
        float length = MathF.Sqrt(dx * dx + dy * dy);
        ClearOffset();
        if (!(length >= IgnoreBelowTiles) || length > SnapAboveTiles)
            return;
        _offsetX = dx;
        _offsetY = dy;
        _decayRate = length / DecaySeconds;
    }

    /// <summary>Starts over from <paramref name="state"/> (a join, a resynchronizing Snapshot, a teleport the client cannot predict): no pending frames, no visible error; the seq goes on.</summary>
    public void Reset(in MotionState state)
    {
        _predicted = state;
        PredictedParams = default;
        _head = 0;
        _count = 0;
        _intentToggles.Clear();
        _pushes.Clear();
        ClearOffset();
    }

    // (not the flow: a knot the server has just set is news, and moves nothing yet)
    private static bool SameBits(in MotionState a, in MotionState b)
        => a.X == b.X && a.Y == b.Y && a.Z == b.Z && a.Yaw == b.Yaw && a.Posture == b.Posture && a.Driver == b.Driver
           && a.Slide == b.Slide && a.Lurch == b.Lurch && a.PressTimer == b.PressTimer && a.VelX == b.VelX && a.VelY == b.VelY && a.Height == b.Height && a.VelH == b.VelH
           && a.Fraction == b.Fraction;
}

/// <summary>
/// The client's input clock (scope 2d "Server jitter buffer"): the client sends one frame per server tick of its own
/// clock, and nudges that clock by up to <see cref="MaxNudge"/> (5 %) so that about <see cref="TargetDepth"/> frames wait in
/// the server's jitter buffer (the depth comes back in every Delta's private block). Engine-free; the client and the bots
/// call <see cref="Advance"/> with their frame time and send a frame for every tick it returns.
/// <para>
/// The rate follows a running average of the reported depth (each report moves it a tenth of the way): one frame of
/// average depth above or below the target is half the largest nudge, two frames the whole of it. Far off the target the
/// clock changes by <see cref="Haste"/>: a server that stalled has the frames of all that time queued, and each of them
/// makes what the player does come a tick later; an empty queue leaves the server to guess.
/// </para>
/// <para>
/// After a hang of the client <see cref="Advance"/> returns the frames of all its time, at most <see cref="MostFrames"/>. The server
/// took its last frame again in place of those that did not come in time (D331), so the first of them (<see cref="Late"/>)
/// must repeat that one too, and the rest fill the server's queue again.
/// </para>
/// </summary>
public sealed class InputClock
{
    /// <summary>The largest nudge of the clock's rate (0.05: 5 % faster or slower).</summary>
    public const double MaxNudge = 0.05;

    /// <summary>The nudge when the queue is far from the target.</summary>
    public const double Haste = 0.25;

    /// <summary>So many frames above the target and more are far too many.</summary>
    public const int FarTooMany = 3;

    /// <summary>The most ticks in a row for which the server takes a client's last frame again, with the next seq (half a second); after that the client's body stands still.</summary>
    public const int MostStoodIn = 10;

    // An average depth below this says that the queue is empty at most ticks.
    private const double Empty = 0.25;

    private double _phase;      // ticks accumulated toward the next frame
    private double _averageDepth;
    private double _rate = 1.0;

    /// <summary>A clock that keeps <paramref name="targetDepth"/> frames queued on the server (1 on localhost, 2 on a real network).</summary>
    public InputClock(int targetDepth = 1)
    {
        if (targetDepth < 0) throw new ArgumentOutOfRangeException(nameof(targetDepth), targetDepth, "A queue depth is not negative.");
        TargetDepth = targetDepth;
        _averageDepth = targetDepth;
    }

    /// <summary>The queue depth the clock aims for.</summary>
    public int TargetDepth { get; }

    /// <summary>The current rate: 1 plus or minus at most <see cref="MaxNudge"/>, or <see cref="Haste"/> far from the target.</summary>
    public double Rate => _rate;

    /// <summary>The most frames one <see cref="Advance"/> returns.</summary>
    public int MostFrames => MostStoodIn + Math.Max(1, TargetDepth);

    /// <summary>How many of <paramref name="due"/> frames that are due at once come too late for the server.</summary>
    public int Late(int due) => Math.Max(0, due - Math.Max(1, TargetDepth));

    /// <summary>The server's jitter buffer depth after the tick of the last Delta (the private block).</summary>
    public void ObserveBufferDepth(int depth)
    {
        if (depth < 0) depth = 0;
        if (depth >= TargetDepth + FarTooMany)
        {
            _averageDepth = depth;
            _rate = 1.0 - Haste;
            return;
        }
        _averageDepth += (depth - _averageDepth) * 0.1;
        double nudge = (TargetDepth - _averageDepth) * (MaxNudge / 2);
        _rate = 1.0 + (TargetDepth > 0 && _averageDepth < Empty ? Haste : Math.Clamp(nudge, -MaxNudge, MaxNudge));
    }

    /// <summary>Lets <paramref name="seconds"/> of wall time pass; returns how many frames are due now (0, 1, rarely 2; more after a hang).</summary>
    public int Advance(double seconds)
    {
        if (!(seconds > 0)) return 0;
        _phase += seconds * MotionMath.TicksPerSecond * _rate;
        int due = (int)Math.Floor(_phase);
        if (due <= 0) return 0;
        _phase -= due;
        return Math.Min(due, MostFrames);
    }
}
