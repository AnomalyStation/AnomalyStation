using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// Owner: M2 P8 (client play). Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// The collision view of the own capsule: the replica's view with the own entity taken out of the capsules it gathers (the
/// controller does not collide with itself, and the replica holds the own entity at the position the server last sent it,
/// which is the past). A thing that moves by itself does meet it, where the prediction has it (<see cref="StandsAt"/>).
/// </summary>
public sealed class OwnExcludingView : ICollisionView
{
    private readonly ICollisionView _inner;
    private readonly Func<long> _ownId;

    public OwnExcludingView(ICollisionView inner, Func<long> ownId)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _ownId = ownId ?? throw new ArgumentNullException(nameof(ownId));
    }

    public bool IsSolid(int x, int y, int z) => _inner.IsSolid(x, y, z);

    public bool IsOutsideMap(int x, int y, int z) => _inner.IsOutsideMap(x, y, z);

    public int LevelHeight => _inner.LevelHeight;

    public bool IsLinkedBelow(int z) => _inner.IsLinkedBelow(z);

    public bool IsCovered(int x, int y, int z) => _inner.IsCovered(x, y, z);
    public bool IsFloored(int x, int y, int z) => _inner.IsFloored(x, y, z);

    public WalkTile ShapeAt(int x, int y, int z) => _inner.ShapeAt(x, y, z);

    public bool IsHandhold(int x, int y, int z) => _inner.IsHandhold(x, y, z);

    public bool IsLattice(int x, int y, int z) => _inner.IsLattice(x, y, z);

    public bool OnLift(int x, int y, int z) => _inner.OnLift(x, y, z);

    public bool LadderAt(int x, int y, int z) => _inner.LadderAt(x, y, z);

    public bool HoldsAhead(int x, int y, int z) => _inner.HoldsAhead(x, y, z);

    public (int Dx, int Dy) TramCarry(int x, int y, int z) => _inner.TramCarry(x, y, z);

    public (float Dx, float Dy) TramDrawShift(int x, int y, int z, float phase) => _inner.TramDrawShift(x, y, z, phase);

    public TileEdges EdgesOf(int x, int y, int z) => _inner.EdgesOf(x, y, z);

    public uint SteppingFrame { set => _inner.SteppingFrame = value; }

    public long LooseAt(int x, int y, int z, byte thing) => _inner.LooseAt(x, y, z, thing);

    public bool TryGetThing(long id, out MotionState state, out MotionParams parameters) => _inner.TryGetThing(id, out state, out parameters);

    public IReadOnlyList<long> UnderWay => _inner.UnderWay;

    public void StandsAt(MotionState? body) => _inner.StandsAt(body);

    public void PutThing(long id, in MotionState state)
    {
        if (_sketching && !_sketched.ContainsKey(id) && _inner.TryGetThing(id, out MotionState was, out _))
            _sketched.Add(id, was);
        _inner.PutThing(id, in state);
    }

    private readonly Dictionary<long, MotionState> _sketched = new();
    private bool _sketching;

    /// <summary>Begins a step that is only drawn: <see cref="PutBack"/> puts back what it takes along.</summary>
    public void Sketch() => _sketching = true;

    /// <summary>Ends a step that is only drawn. Each thing that it took along is where it was again; <paramref name="tell"/> hears from where to where it went.</summary>
    public void PutBack(Action<long, MotionState, MotionState> tell)
    {
        _sketching = false;
        foreach ((long id, MotionState was) in _sketched)
        {
            _inner.TryGetThing(id, out MotionState now, out _);
            tell(id, was, now);
            _inner.PutThing(id, in was);
        }
        _sketched.Clear();
    }

    public void GatherCapsules(int x, int y, int z, int range, long exclude, List<CapsuleObstacle> into)
    {
        int first = into.Count;
        _inner.GatherCapsules(x, y, z, range, exclude, into);
        if (exclude != 0)
            return; // (a thing steps)
        long own = _ownId();
        for (int i = into.Count - 1; i >= first; i--)
        {
            if (into[i].Id == own)
                into.RemoveAt(i);
        }
    }
}

/// <summary>
/// Own-capsule prediction for the Godot client (D103, scope 2d): the glue between the engine-free predictor of
/// Anomaly.Core.Motion (<see cref="MotionPredictor"/>, <see cref="InputClock"/>) and the input of a frame loop.
/// <list type="bullet">
/// <item><description><b>One frame per tick.</b> The input clock says how many frames are due; each frame carries the yaw and the
/// time-weighted wish of the tick that just passed (<see cref="WishIntegrator"/>), is stepped through the same controller and view
/// as the server's, and is sent with the three before it (the redundancy of the Input channel).</description></item>
/// <item><description><b>The camera draws more than the last tick.</b> <see cref="RenderPosition"/> is the newest predicted tick, plus the
/// error still being smoothed away, plus a render-only partial step of the tick in progress (the same integral so far, never
/// stored): a key shows on the next frame, and at the tick's end the partial step equals the one the frame makes, so nothing
/// jumps.</description></item>
/// <item><description><b>Reconcile on every Delta's private block</b> (<see cref="OnOwnState"/>): reset to the server's state after the
/// acknowledged frame, replay the later ones, smooth or snap the difference.</description></item>
/// <item><description><b>The input clock</b> is nudged by the server's buffer depth in the same block.</description></item>
/// </list>
/// Single-threaded: the frame loop calls everything.
/// </summary>
public sealed class OwnPrediction
{
    private readonly OwnExcludingView _view;
    private readonly MotionEvents _renderEvents = new();
    private readonly InputClock _clock;
    private readonly WishIntegrator _wish = new();
    private readonly MotionInput[] _recent = new MotionInput[MotionPredictor.Redundancy];
    private readonly MotionInputMessage _message = new();
    private readonly MotionEvents _events = new();
    private MotionPredictor _predictor;
    private MotionParams _params = MotionParams.DefaultRun;
    private double _phase;
    private ushort _yaw;
    private (float East, float North, float Up) _wishNow;
    private Reconciliation _last;
    private bool _hasLast;
    private long _framesSent;

    /// <param name="view">The collision view of the own capsule (<see cref="OwnExcludingView"/> over the replica's).</param>
    /// <param name="targetDepth">The frames the server should keep queued (1 on localhost, 2 on a real network).</param>
    /// <param name="bodyId">The own entity now (the replica's): a private block of another body starts the prediction over (DV358: climbing into an exosuit).</param>
    public OwnPrediction(ICollisionView view, int targetDepth = 1, Func<long> bodyId = null)
    {
        _view = view as OwnExcludingView ?? new OwnExcludingView(view, () => 0);
        _tellAhead = (id, from, to) => _ahead[id] = (from, to, _wasUnderWay.Contains(id) ? (float)Phase : _aheadShare);
        _clock = new InputClock(targetDepth);
        _bodyId = bodyId;
    }

    private readonly Func<long> _bodyId;
    private long _body;

    /// <summary>True once the server has told the own state: frames are predicted and sent from then on.</summary>
    public bool Active => _predictor != null;

    /// <summary>The newest predicted state (after the last frame pushed).</summary>
    public MotionState Predicted => _predictor.Predicted;

    /// <summary>The parameters the predictor steps with (the newest the server sent).</summary>
    public MotionParams Params => _params;

    /// <summary>The seq of the newest frame pushed (0: none yet): what an action of this moment is tagged with.</summary>
    public uint NewestSeq => _predictor == null ? 0 : _predictor.NextSeq - 1;

    /// <summary>
    /// A walk/run toggle for the next frame (the server applies the action before it steps that frame): the predictor steps that frame and the
    /// later ones at the other intent's speed. Returns the seq to tag the action with.
    /// </summary>
    public uint ToggleIntent()
    {
        if (_predictor == null)
            return 0;
        _predictor.ToggleIntentAt(_predictor.NextSeq);
        return _predictor.NextSeq;
    }

    /// <inheritdoc cref="MotionPredictor.PushAt"/>
    public void PushAt(uint action, uint seq, short x, short y, short z) => _predictor?.PushAt(action, seq, x, y, z);

    /// <summary>Frames sent and not yet acknowledged.</summary>
    public int Pending => _predictor?.Pending ?? 0;

    /// <summary>Frames pushed so far.</summary>
    public long FramesSent => _framesSent;

    /// <summary>The counters of the reconciliations (corrections, snaps, the largest error).</summary>
    public PredictionCounters Counters => _predictor?.Counters ?? default;

    /// <summary>The visible error still being smoothed away, in tiles.</summary>
    public (float X, float Y) VisualOffset => _predictor?.VisualOffset ?? default;

    /// <summary>The input clock's rate (<see cref="InputClock.Rate"/>).</summary>
    public double ClockRate => _clock.Rate;

    /// <summary>The server's jitter buffer depth the clock last saw.</summary>
    public int BufferDepth { get; private set; }

    /// <summary>The last reconciliation, when there was one.</summary>
    public bool TryGetLastReconciliation(out Reconciliation reconciliation)
    {
        reconciliation = _last;
        return _hasLast;
    }

    /// <summary>Raised after a reconciliation that corrected something (the camera shakes at a shove).</summary>
    public event Action<Reconciliation> Corrected;

    /// <summary>Raised when the server had the own body somewhere else than predicted (no carry of the server's): where it was predicted, where it is, by how many tiles.</summary>
    public event Action<MotionState, MotionState, float> Mispredicted;

    /// <summary>M10 slice E: the newest frame's capsule pressed into a blocked face (the server's bridge bumps what is there in the same frame): the event and the frame's seq.</summary>
    public event Action<MotionEvent, uint> Pressed;

    /// <summary>
    /// A private block arrived (<c>ReplicaWorld.OwnStateReceived</c>): the first one with a capsule starts the predictor from
    /// the server's state, every later one reconciles.
    /// </summary>
    public void OnOwnState(OwnState own)
    {
        _drawn = false;
        _clock.ObserveBufferDepth(own.InputBufferDepth);
        BufferDepth = own.InputBufferDepth;
        if (!own.HasMotion)
        {
            // D151: the own mob is no capsule (a ghost): tg's keyLoop and client/Move tile steps move it on the server. Frames
            // still go out each tick with the wish (BYOND's held keys); nothing is predicted, the frames step no capsule here
            // (no speed), and the acknowledged ones are dropped. The seq goes on from the body's frames.
            if (_predictor == null)
                _predictor = new MotionPredictor(default);
            else
                _predictor.Reset(_predictor.Predicted);
            _params = default;
            TileDriven = true;
            return;
        }
        _params = own.Params;
        long body = _bodyId?.Invoke() ?? 0;
        if (_predictor != null && !TileDriven && body != _body)
        {
            // Another capsule is the body now (a pilot in its exosuit, out of it): nothing of the old one's frames predicts it
            _body = body;
            _predictor.Reset(own.Motion); // the view's yaw stays the player's: the exosuit turns to it
            return;
        }
        _body = body;
        if (TileDriven)
        {
            // Back in a capsule (Re-enter Corpse): the prediction starts again from the server's state, the seq going on.
            TileDriven = false;
            _predictor.Reset(own.Motion);
            _yaw = own.Motion.Yaw;
            return;
        }
        if (_predictor == null)
        {
            _predictor = new MotionPredictor(own.Motion);
            _yaw = own.Motion.Yaw;
            return;
        }
        // DV69: a weightless capsule is predicted as any other (its push-offs, its jetpack and its drift are the controller's).
        (MotionState predicted, long corrections) = (_predictor.Predicted, _predictor.Counters.Corrections);
        _last = _predictor.Reconcile(own.Motion, own.AckedSeq, own.Params, _view, own.Pulled, own.ActionsDone);
        _params = _predictor.PredictedParams;
        _hasLast = true;
        if (_last.Kind != CorrectionKind.None)
            Corrected?.Invoke(_last);
        if (_predictor.Counters.Corrections > corrections)
            Mispredicted?.Invoke(predicted, _predictor.Predicted, _last.ErrorTiles);
    }

    /// <summary>
    /// The own capsule is weightless (<see cref="MotionDriver.ZeroG"/>, M4c): the camera's zero-g effects (D70). DV69: it is predicted as any
    /// capsule, its drift included.
    /// </summary>
    public bool Weightless => _predictor != null && !TileDriven && _predictor.Predicted.Driver == MotionDriver.ZeroG;

    // Whether the own body pulls itself along a lattice: one under its feet, or one beside it that it still reaches, over a floor or past the lattice's end.
    private bool Crawls(out int height)
    {
        height = 0;
        if (!Weightless || Driven)
            return false;
        MotionState own = _predictor.Predicted;
        height = own.Height;
        for (int y = own.TileY - 1; y <= own.TileY + 1; y++)
            for (int x = own.TileX - 1; x <= own.TileX + 1; x++)
                if (_view.IsLattice(x, y, own.Z) && MotionStep.CanHold(in own, in _params, WalkTile.Empty, lattice: true, x, y, drifts: false))
                    return true;
        return false;
    }

    /// <summary>The keys fly another thing than the own body: a camera eye it looks through.</summary>
    public bool FliesEye { get; set; }

    /// <summary>
    /// Whether the keys mean a flight, up and down too: the own body is not on its feet (it has no weight, it has wings, it goes through walls), or they fly an eye. The server
    /// takes the wish of the same ones so.
    /// </summary>
    public bool Flies => _predictor != null
        && (FliesEye || !TileDriven && (_predictor.Predicted.Driver == MotionDriver.ZeroG || _params.NoClip || _params.Floats));

    /// <summary>Whether what flies does so by itself (a lit jet, wings, a ghost, an eye); one who only floats pushes off what is near.</summary>
    public bool Driven => Flies && (FliesEye || _params.Jet.Thrust > 0 || _params.NoClip || _params.Floats);

    /// <summary>
    /// One rendered frame. <paramref name="keys"/> are the held movement keys (view-relative) and <paramref name="godotYaw"/>
    /// the view's yaw (Godot's convention) for this frame; <paramref name="send"/> gets the message of every frame that came
    /// due (usually none or one). One who flies (<see cref="Flies"/>) goes by <paramref name="flight"/>, or level by the same keys without it.
    /// <para>
    /// The frame is cut at the tick's boundary: the part of this frame's time before it belongs to the tick that ends, the
    /// rest to the next one, so each frame carries exactly one tick's worth of the keys' time (the wish is analog). The phase
    /// inside the tick follows the input clock's rate; the clock itself says when a frame is due.
    /// </para>
    /// </summary>
    public void Frame(double dtSeconds, MoveKeys keys, double godotYaw, Action<MotionInputMessage> send, FlightKeys? flight = null)
    {
        if (_predictor == null || dtSeconds < 0)
            return;
        _drawn = false;
        _yaw = MoveWish.CompassYaw(godotYaw);
        (float east, float north) = MoveWish.FromKeys(keys, godotYaw);
        _wishNow = Flies && flight is { } flown ? Crawls(out int height) ? MoveWish.Crawl(in flown, height) : MoveWish.Fly(flown) : (east, north, 0f);
        _predictor.Decay((float)dtSeconds);
        double tick = TickSeconds;
        int due = _clock.Advance(dtSeconds);
        // The wish is weighed in shares of the tick, as the phase is, not in seconds: the clock's rate changes within a tick (the server's buffer
        // depth), and seconds summed at one rate and divided by a tick at another left a held key short of a whole wish, a frame a subunit short
        if (due <= 0)
        {
            double next = Math.Min(_phase + dtSeconds / tick, 1.0);
            _wish.Add(_wishNow, next - _phase);
            _phase = next;
            return;
        }
        // The part of the frame before the boundary completes the tick that ends; each further due tick is a whole one.
        double toBoundary = Math.Clamp((1.0 - _phase) * tick, 0.0, dtSeconds);
        _wish.Add(_wishNow, 1.0 - _phase);
        // After a hang the first of them come too late: the server took the last one again in their place, and so does the prediction. Those the server has told of are made.
        int late = _framesSent == 0 ? 0 : _clock.Late(due);
        MotionInput last = _predictor.Newest;
        for (int i = Math.Min(due - 1, _predictor.StoodIn); i < due; i++)
        {
            if (i < late)
                Push((last.MoveX, last.MoveY, last.MoveZ), last.Yaw, send);
            else
                Push(i == 0 ? _wish.Take(1.0) : MoveWishNow(), _yaw, send);
        }
        double leftover = Math.Max(0.0, dtSeconds - toBoundary - (due - 1) * tick);
        _wish.Reset();
        _phase = Math.Min(leftover / tick, 1.0);
        _wish.Add(_wishNow, _phase);
    }

    private void Push((sbyte East, sbyte North, sbyte Up) wish, ushort yaw, Action<MotionInputMessage> send)
    {
        _events.Clear();
        MotionInput frame = _predictor.Push(wish.East, wish.North, yaw, MotionInputFlags.None, _params, _view, _events, wish.Up);
        _params = _predictor.PredictedParams;
        for (int i = 0; i < _events.Count; i++)
            if (_events[i].Kind == MotionEventKind.Pressing)
                Pressed?.Invoke(_events[i], frame.Seq);
        _framesSent++;
        int count = _predictor.CopyRecentFrames(_recent, MotionPredictor.Redundancy);
        _message.Frames.Clear();
        for (int f = 0; f < count; f++)
            _message.Frames.Add(_recent[f]);
        send?.Invoke(_message);
    }

    private (sbyte East, sbyte North, sbyte Up) MoveWishNow() => (MoveWish.ToWire(_wishNow.East), MoveWish.ToWire(_wishNow.North), MoveWish.ToWire(_wishNow.Up));

    /// <summary>One tick at the input clock's rate, in seconds.</summary>
    private double TickSeconds => 1.0 / (MotionMath.TicksPerSecond * Math.Max(_clock.Rate, 0.5));

    /// <summary>
    /// Where the own capsule is drawn, in tiles (BYOND coordinates with a fraction), and its level: the newest predicted
    /// state, plus the visible error still decaying, plus the partial step of the tick in progress.
    /// </summary>
    public (float X, float Y, int Z) RenderPosition() => RenderPosition(out _);

    /// <summary><see cref="RenderPosition()"/>, and how high the feet are drawn over the floor of the level (metres): up a flight of stairs, on a table, in a fall, in flight.</summary>
    public (float X, float Y, int Z) RenderPosition(out float height)
    {
        (float x, float y, int z) = RenderPositionOffTram(out height);
        // DEVIATION(DV403): on a moving tram, the share of its next step the tick in progress has reached (the step lands with the next frame)
        MotionState predicted = _predictor.Predicted;
        (float tx, float ty) = _view.TramDrawShift(predicted.TileX, predicted.TileY, predicted.Z, (float)Math.Clamp(_phase, 0.0, 1.0));
        return (x + tx, y + ty, z);
    }

    /// <summary>The newest tick in progress as the own capsule is drawn (<see cref="NewestSeq"/>'s tick plus this share of the next one).</summary>
    public double Phase => Math.Clamp(_phase, 0.0, 1.0);

    // The tick in progress as the next frame will step it, with what it takes along: that is put back where it was, and drawn a share of its way.
    private void StepAhead(ref MotionState state, in MotionInput input, in MotionParams here, float share)
    {
        _aheadShare = share;
        _renderEvents.Clear();
        _view.SteppingFrame = NewestSeq + 1;
        _wasUnderWay.Clear();
        _wasUnderWay.UnionWith(_view.UnderWay);
        _view.Sketch();
        MotionStep.StepWithThings(ref state, in input, in here, _view, _renderEvents);
        _view.PutBack(_tellAhead);
        _view.SteppingFrame = NewestSeq;
    }

    // What the tick in progress takes along: from where to where, and how much of that it is drawn to have gone.
    private readonly Dictionary<long, (MotionState From, MotionState To, float Share)> _ahead = new();
    private readonly HashSet<long> _wasUnderWay = new();
    private readonly Action<long, MotionState, MotionState> _tellAhead;
    private float _aheadShare;
    private bool _drawn; // since the last frame or own state: _ahead is of now

    /// <summary>
    /// Where a thing or a person is drawn that the own body drags, pushed or let go, or that slides by near it (<see cref="ReplicaWorld.TryGetTaken"/>), as <see cref="RenderPosition(out float)"/> draws the body itself: in
    /// tiles, the level, and metres over its floor. False when the prediction does not have it.
    /// </summary>
    public bool TryDraw(long id, out float x, out float y, out int z, out float height)
    {
        (x, y, z, height) = (0f, 0f, 0, 0f);
        if (_predictor == null || TileDriven)
            return false;
        if (!_drawn)
            RenderPosition();
        if (!_view.TryGetThing(id, out MotionState at, out _))
            return false;
        (float east, float north, float up) = (at.X, at.Y, at.Height);
        if (_ahead.TryGetValue(id, out (MotionState From, MotionState To, float Share) way))
        {
            east += (way.To.X - way.From.X) * way.Share;
            north += (way.To.Y - way.From.Y) * way.Share;
            up += (way.To.Height - way.From.Height + (way.To.Z - way.From.Z) * _view.LevelHeight) * way.Share;
        }
        float levels = MathF.Floor(up / _view.LevelHeight);
        (float tx, float ty) = _view.TramDrawShift(at.TileX, at.TileY, at.Z, (float)Phase);
        (x, y, z) = (east / MotionMath.SubunitsPerTile + tx, north / MotionMath.SubunitsPerTile + ty, at.Z + (int)levels);
        height = (up - levels * _view.LevelHeight) / MotionMath.SubunitsPerTile * TileSpace.TileSize;
        return true;
    }

    // How high the feet are over the floor of level z, metres, a share of the way from one state to the next (the visible error with it).
    private float FeetBetween(in MotionState from, in MotionState to, int z, float share)
    {
        float a = from.Height + (from.Z - z) * _view.LevelHeight, b = to.Height + (to.Z - z) * _view.LevelHeight;
        return ((a + (b - a) * share) / MotionMath.SubunitsPerTile + _predictor.VisualHeightOffset) * TileSpace.TileSize;
    }

    // The level the feet of one who flies are in, a share of the way from one state to the next.
    private int LevelBetween(in MotionState from, in MotionState to, float share)
        => from.Z + (int)MathF.Floor((from.Height + (to.Height + (to.Z - from.Z) * _view.LevelHeight - from.Height) * share) / _view.LevelHeight);

    private (float X, float Y, int Z) RenderPositionOffTram(out float height)
    {
        _ahead.Clear();
        _drawn = true;
        MotionState state = _predictor.Predicted;
        (sbyte east, sbyte north, sbyte up) = _wish.Peek(1.0);
        if (state.Slide.Active)
        {
            // A slide (a shove) plays the part of its next share that the tick in progress has reached, whatever the keys (M4c slice 7: a
            // held key stepped it a whole share ahead, a jump of a tick each time a key went down or up).
            float share = (float)Math.Clamp(_phase, 0.0, 1.0) / state.Slide.TicksLeft;
            (float vx, float vy) = _predictor.VisualOffset;
            MotionState slid = state;
            StepAhead(ref slid, new MotionInput(0, 0, 0, _yaw, MotionInputFlags.None), in _params, (float)Phase);
            height = FeetBetween(in state, in slid, state.Z, (float)Math.Clamp(_phase, 0.0, 1.0));
            return (MotionMath.ToTiles(state.X) + MotionMath.ToTiles(state.Slide.TargetX - state.X) * share + vx,
                MotionMath.ToTiles(state.Y) + MotionMath.ToTiles(state.Slide.TargetY - state.Y) * share + vy, state.Z);
        }
        // the wish the frame will carry if the keys stay as they are
        double phase = Math.Clamp(_phase, 0.0, 1.0);
        (float soFarE, float soFarN, float soFarU) = _wish.Average(1.0);
        float left = (float)(1.0 - phase);
        var whole = new MotionInput(NewestSeq + 1, MoveWish.ToWire(soFarE + _wishNow.East * left), MoveWish.ToWire(soFarN + _wishNow.North * left), _yaw,
            MotionInputFlags.None, MoveWish.ToWire(soFarU + _wishNow.Up * left));
        MotionParams here = _predictor.ParamsOf(ref state, ref whole, _predictor.PushedAt(in state, whole.Seq, in _params, _view), _view);
        if (state.Flow.Active || state.Driver == MotionDriver.ZeroG
            || state.Driver is MotionDriver.Grounded or MotionDriver.Prone && (state.VelH != 0 || here.Feel.Ramps && here.CanMove)) // (who cannot move is blown along and falls all the same)
        {
            // DV263: the ramped velocity is no partial wish, so draw the share of the tick's whole step that has passed; at the tick's end it is the step the frame makes.
            MotionState next = state;
            StepAhead(ref next, in whole, in here, (float)phase);
            (float rx, float ry) = _predictor.VisualOffset;
            float x = MotionMath.ToTiles(state.X) + MotionMath.ToTiles(next.X - state.X) * (float)phase;
            float y = MotionMath.ToTiles(state.Y) + MotionMath.ToTiles(next.Y - state.Y) * (float)phase;
            // D325, DV370: the drawn point past the top stair is on the level above, as the tick's end will put it (no drop under the flight)
            bool crossed = (int)MathF.Round(x) != state.TileX || (int)MathF.Round(y) != state.TileY;
            int level = _renderEvents.Flies ? LevelBetween(in state, in next, (float)phase) : crossed ? next.Z : state.Z;
            height = FeetBetween(in state, in next, level, (float)phase);
            return (x + rx, y + ry, level);
        }
        if (here.CanMove && (east != 0 || north != 0 || up != 0))
        {
            StepAhead(ref state, new MotionInput(0, east, north, _yaw, MotionInputFlags.None, up), in here, 1f);
        }
        else if (_view.UnderWay.Count > 0)
        {
            MotionState still = state; // (the body stands: what moves by itself goes on)
            StepAhead(ref still, new MotionInput(0, 0, 0, _yaw, MotionInputFlags.None), in here, 1f);
        }
        (float ox, float oy) = _predictor.VisualOffset;
        height = FeetBetween(in state, in state, state.Z, 0f);
        return (MotionMath.ToTiles(state.X) + ox, MotionMath.ToTiles(state.Y) + oy, state.Z);
    }

    /// <summary>The view's yaw as the last frame carried it (a compass bearing).</summary>
    public ushort Yaw => _yaw;

    /// <summary>
    /// D151: the own mob has no capsule (a ghost): frames carry the wish to tg's keyLoop on the server, nothing is predicted, and
    /// the mob is drawn from the replica (<see cref="RenderPosition"/> means nothing then).
    /// </summary>
    public bool TileDriven { get; private set; }

    /// <summary>Starts over (a new connection).</summary>
    public void Reset()
    {
        _predictor = null;
        _phase = 0;
        _wish.Reset();
        _hasLast = false;
        _framesSent = 0;
        TileDriven = false;
    }
}
