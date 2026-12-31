using System.Linq;
using System.Numerics;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// Owner: M2 P8 (client play). Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// The client's play loop without an engine (M2 scope 2d, 2f, 1.6): everything the game scene does with the feed each frame
/// that is not drawing. It polls the feed, moves the render clock (which stops at the data), predicts and sends the own
/// capsule's frames, hands the frame's render time to the pose source, collects the per-frame speed statistics of what is
/// drawn, keeps the camera layer, and turns the player's actions into the messages the server takes (rest, walk/run,
/// combat mode, a click on a mob, a dev command), each tagged with the frame it belongs to. The Godot scene feeds it the
/// keys and the view and draws; a headless test feeds it a fake clock and keys and checks what comes out.
/// </summary>
public sealed class PlaySession : IDisposable
{
    private readonly IWorldFeed _feed;
    private readonly ReplicaWorld _replica;
    private readonly List<PickCandidate> _candidates = new();
    private long _lastTick = -1;
    private double _lastNow = double.NaN;
    private bool _wasLying;
    private (float X, float Y, int Z)? _lastOwn;
    private float _ownSpeed;

    /// <param name="feed">The world.</param>
    /// <param name="options">The player's options.</param>
    /// <param name="inputBufferTarget">The frames the server should keep queued for this player after its tick: 1 on localhost, 2 on a real
    /// network (scope 2d), so that one lost Input message never starves the server's buffer (a starved tick repeats the last frame, which
    /// the prediction cannot know).</param>
    public PlaySession(IWorldFeed feed, PlayOptions options, int inputBufferTarget = 1)
    {
        _feed = feed ?? throw new ArgumentNullException(nameof(feed));
        Options = options ?? new PlayOptions();
        _replica = feed.Replica;
        _localizedSent = feed is GameClient { Localized: true };
        Prediction = new OwnPrediction(new OwnExcludingView(_replica.CollisionView, () => _replica.OwnEntity), targetDepth: inputBufferTarget, bodyId: () => _replica.OwnEntity);
        Poses = new PoseSource(_replica, Prediction);
        Camera = new CameraLayer { HeadBob = Options.HeadBob, Shake = Options.CameraShake };
        _replica.OwnStateReceived += Prediction.OnOwnState;
        _replica.OwnStateReceived += _ => Poses.OnReconciled();
        Guesses = new OwnGuesses(_replica, OwnTile, (thing, aim) => OwnReach.Touches(_replica, EyeOf(aim), OwnTile().Z, thing));
        _replica.OwnStateReceived += Guesses.OnOwnState; // after the reconciliation, which still steps with the guessed doors
        Prediction.Pressed += Guesses.OnPressed;
        Shots = new OwnShots(() => _feed.GunReady, () => _feed.Tick, () => _replica.Own.ActionsDone);
        Shots.Fired += (gun, tick) =>
        {
            PushBack(tick, gun.Push, _aim);
            if (gun.Kick > 0)
                Camera.Recoil(gun.Kick, (Random.Shared.NextDouble() * 2 - 1) * CameraLayer.RecoilDeviation);
        };
        // version 21: tg's shake_camera path moves the eye (D70: the camera shake switch); version 34 (DV96): tg's recoil kick turns the view
        _replica.CameraShakeReceived += shake =>
        {
            if (shake.Kind == CameraShakeKind.Recoil && shake.Steps.Count <= 2 && Shots.Shown(ShotSign.Kick)) // (the wobble of dizziness has more steps)
                return;
            if (shake.Kind == CameraShakeKind.Recoil)
                Camera.Recoil(shake.Steps.Select(st => (st.PixelX, st.PixelY, st.Time)).ToList(), Prediction.Yaw / 65536.0 * 360.0);
            else
                Camera.FollowShakePath(shake.Steps.Select(st => (st.PixelX, st.PixelY, st.Time)).ToList());
        };
        feed.Despawned += OnDespawned;
        Prediction.Corrected += OnCorrected;
        var log = new CorrectionLog(_replica);
        Prediction.Mispredicted += (predicted, actual, tiles) =>
        {
            if (log.Note(_replica.Own.Tick, in predicted, in actual, tiles) is { } line)
                LogLine?.Invoke(line);
        };
        // The feed may already hold a private block (a join that finished before the session existed).
        if (_replica.Own.Tick >= 0)
        {
            OwnState own = _replica.Own;
            Prediction.OnOwnState(own);
        }
    }

    /// <summary>Leaves the feed: the between rounds screen keeps the feed for the next round, and its event would keep this session and the old world alive.</summary>
    public void Dispose() => _feed.Despawned -= OnDespawned;

    /// <summary>A line for the client's log.</summary>
    public event Action<string> LogLine;

    public PlayOptions Options { get; }

    public OwnPrediction Prediction { get; }

    /// <summary>M10 slice E: the guesses of the own hands and doors (D38 stage 1).</summary>
    public OwnGuesses Guesses { get; }

    /// <summary>DV2044: the own shots at the press.</summary>
    public OwnShots Shots { get; }

    // the server's tick that takes an action of this moment (it takes a frame a tick), and how far into the frame after it this moment is
    private double ShotClock => _replica.Own.Tick + Math.Max(1, (int)(Prediction.NewestSeq - _replica.Own.AckedSeq)) + Prediction.Phase;

    private ShotAim? _aim; // that of the held button's last action

    // The own shot or throw that the server makes in this tick pushes the own body straight back from where it was aimed, some steps later.
    private void PushBack(long tick, int speed, ShotAim? aim)
    {
        if (speed == 0 || aim is not { } at)
            return;
        double yaw = at.Yaw * (2 * Math.PI / 65536), pitch = at.Pitch * (2 * Math.PI / 65536), level = -speed * Math.Cos(pitch);
        Prediction.PushAt(Guesses.Actions, (uint)(_replica.Own.AckedSeq + (tick - _replica.Own.Tick) + MotionPredictor.PushSteps),
            (short)Math.Round(Math.Sin(yaw) * level), (short)Math.Round(Math.Cos(yaw) * level), (short)Math.Round(-speed * Math.Sin(pitch)));
    }

    // The own tile: the predicted capsule's, else the replica's own entity.
    private (int X, int Y, int Z) OwnTile()
    {
        if (Predicting)
        {
            MotionState m = Prediction.Predicted;
            return (MotionMath.TileOf(m.X), MotionMath.TileOf(m.Y), m.Z);
        }
        return _replica.TryGet(_replica.OwnEntity, out ReplicaEntity own) ? (own.State.X, own.State.Y, own.State.Z) : (0, 0, 0);
    }

    // The eye of a click's aim, else the own body's: metres east, up from the floor of its level, and south.
    private Vector3 EyeOf(ShotAim? aim)
    {
        if (aim is { } seen)
            return new Vector3(TileSpace.WorldX(seen.East / 256f), seen.Up / 1000f, TileSpace.WorldZ(seen.North / 256f));
        (int x, int y, int z) = OwnTile();
        if (!Predicting)
            return new Vector3(TileSpace.WorldX(x), WorldScale.EyeHeight, TileSpace.WorldZ(y));
        MotionState body = Prediction.Predicted;
        float up = MotionMath.ToTiles(body.Height) * TileSpace.TileSize + (body.Posture == Posture.Lying ? CameraLayer.LyingEye : WorldScale.EyeHeight);
        return new Vector3(TileSpace.WorldX(MotionMath.ToTiles(body.X)), BodyEyes.Covered(_replica, x, y, z) ? Math.Min(up, TileSpace.LevelHeight - WorldScale.EyeUnderCeiling) : up,
            TileSpace.WorldZ(MotionMath.ToTiles(body.Y)));
    }

    public PoseSource Poses { get; }

    public CameraLayer Camera { get; }

    public RenderClock Clock { get; } = new();

    public LatencyProbe Probe { get; } = new();

    /// <summary>The per-frame speed of the other mobs as drawn (the run summary's p99_speed and peak_speed).</summary>
    public FrameSpeedStats OthersSpeed { get; } = new();

    /// <summary>The per-frame speed of the own capsule as drawn (prediction and its corrections).</summary>
    public FrameSpeedStats OwnSpeed { get; } = new();

    /// <summary>The feed's replica.</summary>
    public ReplicaWorld Replica => _replica;

    /// <summary>Distinct other mobs seen over the run (the ones that left included), and how many of them were seen to move more than a quarter of a tile.</summary>
    public int OthersSeen => _seen.Count;

    public int OthersMoved => _moved.Count;

    private readonly Dictionary<long, (float X, float Y)> _seen = new();
    private readonly HashSet<long> _moved = new();

    /// <summary>The render time of the frame, in server ticks.</summary>
    public double RenderTick => Clock.Started ? Clock.RenderTick : _lastTick;

    /// <summary>True while the feed is playing and the own capsule is predicted.</summary>
    public bool Predicting => _feed.Phase == FeedPhase.Playing && Prediction.Active && !Prediction.TileDriven;

    /// <summary>
    /// D151: the own mob is a ghost (tg's observer). DV68: it flies as a capsule through walls, predicted like the living body; the
    /// view is the third-person orbit by default (the first person on the view key), and it clicks nothing (the minimal scope).
    /// </summary>
    public bool Ghosting => _feed.Phase == FeedPhase.Playing && Prediction.Active
        && _replica.TryGet(_feed.OwnEntity, out ReplicaEntity own) && own.TypePath != null && own.TypePath.StartsWith(GhostType, StringComparison.Ordinal);

    /// <summary>
    /// DV917: the own mob is the blob's overmind, whose eye the server flies (it is not predicted): seen as a ghost is (<see cref="ObserverVision.IsOvermind"/>),
    /// it aims and clicks from where the replica draws it.
    /// </summary>
    public bool Overmind => _feed.Phase == FeedPhase.Playing && Prediction.Active
        && _replica.TryGet(_feed.OwnEntity, out ReplicaEntity own) && ObserverVision.IsOvermind(own.TypePath);

    /// <summary>Whether the player aims and clicks from the own mob: its capsule is predicted, or it is the overmind's eye the server flies (DV917).</summary>
    public bool Aiming => Predicting || Overmind;

    /// <summary>tg's observer, the ghost (D151).</summary>
    public const string GhostType = "/mob/dead/observer";

    /// <summary>How many shakes the camera layer was given (the prediction corrected a shove).</summary>
    public int CorrectionShakes { get; private set; }

    /// <summary>
    /// One frame. <paramref name="controlling"/> says the keys drive the avatar (not in the free camera, not while a console
    /// takes the keyboard); <paramref name="godotYaw"/> is the view's yaw, the avatar's facing. One who flies goes by
    /// <paramref name="flight"/> (<see cref="OwnPrediction.Flies"/>).
    /// </summary>
    public void Frame(double now, MoveKeys keys, double godotYaw, bool controlling, FlightKeys? flight = null)
    {
        double dt = double.IsNaN(_lastNow) ? 0 : Math.Max(0, now - _lastNow);
        _lastNow = now;
        _feed.Poll(now);
        if (_feed.Phase != FeedPhase.Playing)
        {
            _objectChunksSent = 0; // a new join's session starts at the server's own distance
            _chatTranslationSent = false;
            return;
        }
        // version 125: the Hello said whether this client shows another language; the server is told when that changes, and keeps it over rounds
        bool localized = ShowsAnotherLanguage();
        if (localized != _localizedSent)
        {
            _localizedSent = localized;
            Send(Make(ActionKind.Language) with { Localized = localized });
        }
        if (_objectChunks != 0 && _objectChunks != _objectChunksSent)
        {
            _objectChunksSent = _objectChunks;
            Send(Make(ActionKind.ObjectRange) with { ObjectChunks = _objectChunks });
        }
        if (Options.ChatTranslation != _chatTranslationSent) // DV1742: the others see it by the player's name in the chat
        {
            _chatTranslationSent = Options.ChatTranslation;
            Send(Make(ActionKind.Verb, text: _chatTranslationSent ? PlayOptions.ChatTranslationOnVerb : PlayOptions.ChatTranslationOffVerb));
        }
        Hotbar.Apply(_feed.Hotbar, _feed.HotbarRefusals, _feed.HotbarRefusedCell, now); // version 100 also (DV693)
        Storages.Apply(_feed.Storages, _feed.StoragesRefusals, _feed.StoragesRefusedItem, now); // version 100 also (DV696)
        long newest = Math.Max(_feed.Tick, _replica.MotionTick); // version 42: a Motion runs ahead of a Delta the reliable channel holds back
        if (newest != _lastTick)
        {
            _lastTick = newest;
            Clock.OnServerTick(_lastTick, now);
            Probe.OnAck(_feed.LastAppliedSeq, now);
        }
        Clock.Update(now, _lastTick);

        MoveKeys driving = controlling ? keys : MoveKeys.None;
        if (Prediction.Active)
        {
            Prediction.FliesEye = Overmind || _replica.EyeEntity != _feed.OwnEntity && _replica.TryGet(_replica.EyeEntity, out ReplicaEntity eye) && ObserverVision.IsCameraEye(eye.TypePath);
            Prediction.Frame(dt, driving, godotYaw, _feed.SendMotion, controlling ? flight : null);
            // The key press that starts a walk is timed to the first drawn motion (M1's probe, now without the round trip).
            HeldDirs mask = driving == MoveKeys.None ? HeldDirs.None : HeldDirs.North;
            if (mask != _lastMask && !Prediction.TileDriven)
            {
                _lastMask = mask;
                (float px, float py, _) = Prediction.RenderPosition();
                Probe.OnInputSent(Prediction.NewestSeq + 1, mask, now, px, py);
            }
        }
        Shots.Frame(ShotClock);
        Poses.BeginFrame(RenderTick, dt);
        CollectStats(now);
    }

    private HeldDirs _lastMask;

    private void CollectStats(double now)
    {
        long own = _feed.OwnEntity;
        foreach (ReplicaEntity entity in _replica.Entities)
        {
            if (!entity.IsMob() || !Poses.TryGetPose(entity, out RenderPose pose))
                continue;
            if (entity.Id == own)
            {
                OwnSpeed.Observe(entity.Id, pose.X, pose.Y, pose.Z, now);
                Probe.OnOwnPose(pose.X, pose.Y, now);
                continue;
            }
            OthersSpeed.Observe(entity.Id, pose.X, pose.Y, pose.Z, now);
            if (!_seen.TryGetValue(entity.Id, out var start))
                _seen[entity.Id] = (pose.X, pose.Y);
            else if (Math.Abs(pose.X - start.X) > 0.25f || Math.Abs(pose.Y - start.Y) > 0.25f)
                _moved.Add(entity.Id);
        }
    }

    /// <summary>
    /// The camera layer for this frame (call after <see cref="Frame"/>): the eye height by the own posture, the bob by the
    /// capsule's speed over the ground, a shake after a correction. Metres, camera-relative.
    /// </summary>
    public CameraOffsets CameraFrame(double dtSeconds)
    {
        SyncKeyLayout();
        Camera.HeadBob = Options.HeadBob;
        Camera.Shake = Options.CameraShake;
        Camera.FloatBob = Options.ZeroGBob;
        Camera.Roll = Options.ZeroGRoll;
        Camera.InExosuit = _replica.TryGet(_replica.OwnEntity, out ReplicaEntity body) && body.IsExosuit();
        if (!Prediction.Active || Prediction.TileDriven)
        {
            Camera.Sway = Camera.Tremor = Camera.Stumble = 0f;
            return Camera.Update(dtSeconds, false, 0f, false);
        }
        (float x, float y, int z) = Prediction.RenderPosition();
        if (_lastOwn.HasValue && dtSeconds > 0.0005 && _lastOwn.Value.Z == z)
        {
            float ex = x - _lastOwn.Value.X, ny = y - _lastOwn.Value.Y;
            float tiles = MathF.Sqrt(ex * ex + ny * ny);
            float speed = tiles * TileSpace.TileSize / (float)dtSeconds;
            float k = (float)Math.Min(1.0, dtSeconds / 0.08);
            _ownSpeed += (Math.Min(speed, 30f) - _ownSpeed) * k;
            // The glide to the view's right (the compass yaw's right is (cos, -sin) in east and north).
            float bearing = Prediction.Yaw / 65536f * 2f * MathF.PI;
            float sideways = (ex * MathF.Cos(bearing) - ny * MathF.Sin(bearing)) * TileSpace.TileSize / (float)dtSeconds;
            _ownSideways += (Math.Clamp(sideways, -30f, 30f) - _ownSideways) * k;
        }
        _lastOwn = (x, y, z);
        bool lying = Prediction.Predicted.Posture == Posture.Lying;
        if (lying != _wasLying)
        {
            if (lying && !_restPending)
                Camera.AddShake(0.06f, 0.35f); // knocked down, not lying down by choice
            _wasLying = lying;
        }
        _restPending = false;
        bool floating = Prediction.Weightless;
        Camera.Sway = Prediction.Params.Sway / 255f; // DV1436: the dizzy view and the jitter's tremble
        Camera.Tremor = Prediction.Params.Tremor / 255f;
        Camera.Stumble = CameraLayer.StumbleLean(Prediction.Predicted.Lurch, Prediction.Yaw); // DV1710
        // a seated rider (a wheelchair, a skateboard, a mount) is carried, not walking: no stride in the view
        bool seated = _replica.TryGet(_replica.OwnEntity, out ReplicaEntity self) && PostureBits.IsBuckled(self.State.Posture);
        bool walks = !lying && !seated && !Prediction.Flies && Prediction.Params.CanMove; // (nor does one who flies)
        return Camera.Update(dtSeconds, lying, _ownSpeed, walks, floating, floating ? _ownSideways : 0f);
    }

    private float _ownSideways;

    private bool _restPending;

    private void OnCorrected(Reconciliation r)
    {
        // A displacement the player did not make (a shove) shows as an error of a good part of a tile. DV69: weightless, an error is a drift
        // tg started on the server (a push off into space, a spray), not a blow: no shake. Nor is it one for a body that cannot move (carried
        // on the bed it is buckled to), or when such errors keep coming (the wind, being pulled): only the first of them shakes. Nor is climbing
        // onto a table or a crate.
        if (r.ErrorTiles < 0.15f)
            return;
        long tick = _replica.Own.Tick;
        bool steady = tick - _lastPushTick <= SteadyPushTicks;
        _lastPushTick = tick;
        // DV357: nor while the wind or a gravity pull carries it (a change of its strength is felt as the glide's change, not a blow)
        if (!steady && !Prediction.Weightless && Prediction.Params.CanMove && Prediction.Predicted.Height == 0 && !Prediction.Predicted.Flow.Active)
        {
            Camera.AddShake(0.05f, 0.3f);
            CorrectionShakes++;
        }
    }

    // The server tick of the last correction big enough to shake, and how soon another counts as the same push going on.
    private long _lastPushTick = long.MinValue / 2;
    private const long SteadyPushTicks = 2 * MotionMath.TicksPerSecond;

    private void OnDespawned(ReplicaEntity entity)
    {
        Poses.Forget(entity.Id);
        OthersSpeed.Forget(entity.Id);
    }

    // ---- actions ----

    private ActionMessage Make(ActionKind kind, long target = 0, ClickButton button = ClickButton.None, ClickModifiers modifiers = ClickModifiers.None, string text = null)
        => new(Prediction.NewestSeq, kind, target, button, modifiers, text);

    /// <summary>Rest or get up (tg's <c>rest</c> keybinding).</summary>
    public void Rest()
    {
        _restPending = true;
        Send(Make(ActionKind.Rest));
    }

    /// <summary>Walk or run (press to cycle).</summary>
    public void ToggleMoveIntent() => Send(Make(ActionKind.ToggleMoveIntent) with { FrameSeq = Prediction.ToggleIntent() });

    /// <summary>Combat mode.</summary>
    public void ToggleCombatMode() => Send(Make(ActionKind.ToggleCombatMode));

    /// <summary>A click on <paramref name="target"/> (0: nothing under the crosshair, no message).</summary>
    public bool Click(long target, ClickButton button, ClickModifiers modifiers)
    {
        if (target == 0 || button == ClickButton.None)
            return false;
        SyncToolClickFallback();
        Send(Make(ActionKind.Click, target, button, modifiers));
        return true;
    }

    /// <summary>
    /// M4a (interaction.md 2): a click on <paramref name="target"/> (an entity, a turf by its cell or a screen entry) with tg's pixel inside the clicked icon.
    /// Version 34: <paramref name="aim"/> is the camera's ray (<see cref="AimOf"/>) of a click on the world, so a shot flies along the crosshair (DV94).
    /// False, and nothing sent, for local HUD targets (including stale belt cells), missing targets or missing buttons.
    /// </summary>
    public bool Click(in ClickTarget target, ClickButton button, ClickModifiers modifiers, ShotAim? aim = null, bool carryShortcut = false)
    {
        SyncToolClickFallback();
        if (!target.IsSet || button == ClickButton.None || LiveHud.IsOurs(target)) // slice 4A: any other of ours (the own sprite) is never sent
            return false;
        // DV1754: only a plain physical Alt-left click can select Carry: where it is offered, and on any person pulled (the server says what is missing).
        if (carryShortcut && Options.ToolClickFallback && target.Kind == TargetKind.Entity
            && button == ClickButton.Left && modifiers == ClickModifiers.Alt
            && (Offers(target, ContextHintAction.DropOntoSelf, RadialEntry.CarryLabel) || PullsPerson(target)))
            return ContextPick(target, RadialEntry.CarryLabel);
        Send(MakeTargeted(ActionKind.Click, target, button, modifiers, aim));
        return true;
    }

    private bool Offers(in ClickTarget target, ContextHintAction action, string label = null)
        => KeyChips.AnswerFor(Hints, target)?.Hints.Any(hint => hint.Action == action && (label == null || hint.Label == label)) == true;

    // A pulled mob names its puller as its mount. One buckled to something names that instead, so the offered Stop pulling tells it.
    private bool PullsPerson(in ClickTarget target)
        => _replica.TryGet(target.Id, out ReplicaEntity thing) && thing.TypePath != null && World.PropKinds.Is(thing.TypePath, "/mob/living/carbon/human")
            && (PostureBits.IsBuckled(thing.State.Posture) ? Offers(target, ContextHintAction.StopPulling)
                : _replica.OwnEntity != 0 && thing.State.Mount == _replica.OwnEntity);

    /// <summary>Whether a physical mouse press may choose the SS14 carry action; a cursor release still has to be a click.</summary>
    public static bool IsCarryMousePress(bool leftButton, ClickModifiers modifiers, bool extraModifierPressed)
        => leftButton && modifiers == ClickModifiers.Alt && !extraModifierPressed;

    /// <summary>
    /// Version 81 (D328): throw what the hand holds at <paramref name="target"/> (an entity or a turf), with the crosshair's body zone on a mob and the
    /// camera's <paramref name="aim"/> (the throw goes where the crosshair points): one action, whatever the throw mode is. False, and nothing sent,
    /// when there is no target in the world.
    /// </summary>
    public bool Throw(in ClickTarget target, ShotAim? aim)
    {
        if (!target.IsSet || target.Kind is not (TargetKind.Entity or TargetKind.Turf or TargetKind.Ceiling))
            return false;
        (long tick, GunReadyMessage hand) = ((long)ShotClock, _feed.GunReady);
        bool sure = Shots.Settled && hand.Throws != 0 && tick >= hand.Throws;
        Send(MakeTargeted(ActionKind.Throw, target, ClickButton.Left, ClickModifiers.None, aim));
        if (sure)
            PushBack(tick, hand.ThrowPush, aim);
        Poses.Threw(target);
        return true;
    }

    /// <summary>
    /// Version 51 (M10x slice C): BYOND's double click on <paramref name="target"/>, sent after the second press's own <see cref="Click(in ClickTarget, ClickButton, ClickModifiers, ShotAim?)"/>
    /// (<see cref="DoubleClick"/>); no aim. False, and nothing sent, when there is no target or no button.
    /// </summary>
    public bool DblClick(in ClickTarget target, ClickButton button, ClickModifiers modifiers)
    {
        if (!target.IsSet || button == ClickButton.None)
            return false;
        Send(MakeTargeted(ActionKind.DblClick, target with { Aim = AimZone.None }, button, modifiers));
        return true;
    }

    /// <summary>
    /// Version 82 (D329): put what the active hand holds down at the crosshair's point on <paramref name="target"/> (a table's top or the floor
    /// in reach; past it the server puts it as far that way as the hand gets), with the click's pixel and the camera's <paramref name="aim"/>. False, and
    /// nothing sent, when there is neither a target in the world nor an aim.
    /// </summary>
    public bool PutDown(in ClickTarget target, ShotAim? aim)
    {
        ClickTarget at = target;
        if (target.Kind is not (TargetKind.Entity or TargetKind.Turf or TargetKind.Ceiling))
        {
            if (aim == null)
                return false;
            (int x, int y, int z) = OwnTile(); // (nothing is under the crosshair: it still says which way)
            at = new ClickTarget(TargetKind.Turf, 0, x, y, z);
        }
        Send(MakeTargeted(ActionKind.PutDown, at with { Aim = AimZone.None }, ClickButton.Left, ClickModifiers.None, aim));
        return true;
    }

    private ActionMessage MakeTargeted(ActionKind kind, in ClickTarget target, ClickButton button, ClickModifiers modifiers, ShotAim? aim = null)
    {
        if (aim is { } sent && (kind == ActionKind.Click || IsMouse(kind)))
            _sentAims[_sentAim++ % _sentAims.Length] = (sent, TileSpace.WorldY(OwnTile().Z));
        bool pixel = kind is ActionKind.Click or ActionKind.Throw or ActionKind.PutDown or ActionKind.DblClick || IsMouse(kind); // the codec takes a pixel on a click, a throw, a put-down, a double click and a mouse action only
        return new(Prediction.NewestSeq, kind, target.Kind is TargetKind.Turf or TargetKind.Ceiling ? 0 : target.Id, button, modifiers, null)
        {
            TargetKind = target.Kind,
            TurfX = target.Kind is TargetKind.Turf or TargetKind.Ceiling ? target.X : 0,
            TurfY = target.Kind is TargetKind.Turf or TargetKind.Ceiling ? target.Y : 0,
            TurfZ = target.Kind is TargetKind.Turf or TargetKind.Ceiling ? target.Z : 0,
            IconX = pixel ? target.IconX : (byte)0,
            IconY = pixel ? target.IconY : (byte)0,
            AimZone = kind is ActionKind.Click or ActionKind.Throw or ActionKind.Hover && target.Kind == TargetKind.Entity ? target.Aim : AimZone.None, // version 100 also: a hover's zone
            // version 88 (DV527): the tick the world was drawn at, for the server's lag compensation
            Aim = pixel && kind != ActionKind.DblClick && aim is ShotAim a ? a with { Seen = (long)Math.Round(Math.Max(0, RenderTick) * 16) } : null,
        };
    }

    private static bool IsMouse(ActionKind kind) => kind is ActionKind.MouseDown or ActionKind.MouseDrag or ActionKind.MouseUp or ActionKind.MouseWheel;

    /// <summary>
    /// Version 70: BYOND's MouseWheel over <paramref name="target"/> (a thing or a turf; anything else is sent as nothing under the mouse): one
    /// notch <paramref name="up"/> or down, with the held modifiers (Shift turns the RPD's next build, D320).
    /// </summary>
    public void MouseWheel(in ClickTarget target, bool up, ClickModifiers modifiers)
    {
        ClickTarget over = target.Kind is TargetKind.Entity or TargetKind.Turf ? target with { Aim = AimZone.None } : default;
        Send(MakeTargeted(ActionKind.MouseWheel, over, up ? ClickButton.Left : ClickButton.Right, modifiers));
    }

    /// <summary>
    /// Version 34 (DV94): the aim of a camera ray: its eye in 1/256 tile (a tile's centre at 256 times its x) and millimetres above the level's
    /// floor, its direction as a compass yaw and a pitch, 65536 per turn. Version 144: <paramref name="far"/> is how far along it the point under the crosshair is (metres, 0: not said).
    /// </summary>
    public static ShotAim AimOf(in PickRay ray, double far = 0)
    {
        static int Coordinate(double metres) => (int)Math.Clamp(Math.Round((metres / TileSpace.TileSize + 0.5) * 256.0), Limits.MinAimCoordinate, Limits.MaxAimCoordinate);
        double length = Math.Sqrt(ray.DirEast * ray.DirEast + ray.DirNorth * ray.DirNorth + ray.DirUp * ray.DirUp);
        double up = length > 1e-9 ? ray.DirUp / length : 0;
        double yaw = Math.Atan2(ray.DirEast, ray.DirNorth) / (2 * Math.PI);
        if (yaw < 0)
            yaw += 1;
        double pitch = Math.Asin(Math.Clamp(up, -1, 1)) / (2 * Math.PI);
        return new ShotAim(Coordinate(ray.OriginEast), Coordinate(ray.OriginNorth), (ushort)Math.Clamp(Math.Round(ray.OriginUp * 1000.0), 0, ushort.MaxValue),
            (ushort)((int)Math.Round(yaw * 65536.0) & 0xFFFF), (short)Math.Clamp(Math.Round(pitch * 65536.0), -ShotAim.MaxPitch, ShotAim.MaxPitch),
            Far: (ushort)Math.Clamp(Math.Round(far * 100), 0, ushort.MaxValue));
    }

    // The last aims sent and the floor (metres) of the level that they were made on.
    private readonly (ShotAim Aim, float Floor)[] _sentAims = new (ShotAim, float)[32];
    private int _sentAim;

    /// <summary>
    /// DEVIATION(DV2047): where from the eye the own shot whose line starts at a point of the world (metres east, up and south) was fired, in the camera's space (right, up, back):
    /// zero when it left the eye itself; null when no aim sent lately was made there.
    /// </summary>
    public Vector3? GunAt(Vector3 start)
    {
        float best = 0.12f * 0.12f; // (the line's start comes in whole tile pixels, 6 cm)
        Vector3? found = null;
        void Try(Vector3 at, Vector3 gun)
        {
            if (Vector3.DistanceSquared(at, start) is var d && d < best)
                (best, found) = (d, gun);
        }
        foreach ((ShotAim aim, float floor) in _sentAims)
        {
            if (aim == default)
                continue;
            Vector3 eye = EyeOf(aim) + new Vector3(0f, floor, 0f);
            Try(eye, Vector3.Zero);
            for (int hand = 0; aim.Far > 0 && hand < 2; hand++)
            {
                (double east, double north, double up) = GunStart.FromEye(aim.Yaw * 360.0 / 65536, aim.Pitch * 360.0 / 65536, aim.FarMetres, aim.Up / 1000.0, left: hand == 0);
                (double right, double ahead, double over) = GunStart.FromEye(0, 0, aim.FarMetres, aim.Up / 1000.0, left: hand == 0);
                Try(eye + new Vector3((float)east, (float)up, -(float)north), new Vector3((float)right, (float)over, -(float)ahead));
            }
        }
        return found;
    }

    /// <summary>
    /// Version 34: the shortest time between two drags while a button is held (the server takes <see cref="Limits.MouseDragRate"/>): one a server tick, so that every
    /// round of a held gun flies where the crosshair is now; a little under it, or an uneven frame would skip a tick.
    /// </summary>
    public const double MouseDragInterval = 0.045;

    private ClickButton _mouseHeld;
    private double _lastDragAt = double.NegativeInfinity;

    /// <summary>Version 34: the button held since <see cref="MouseDown"/> (None when none is).</summary>
    public ClickButton MouseHeld => _mouseHeld;

    /// <summary>Version 34: mouse actions sent so far (down, drag and up).</summary>
    public int MouseActionsSent { get; private set; }

    /// <summary>
    /// Version 34: BYOND's MouseDown: <paramref name="button"/> went down over <paramref name="target"/> (none: nothing under the crosshair) with the
    /// camera's <paramref name="aim"/>. The client sends it just before the press's click (tg's full auto then drops that click). <paramref name="shoots"/> says that a gun in the
    /// hand is surely fired at what is under the crosshair, so that the shot is shown at once (<see cref="Shots"/>).
    /// </summary>
    public void MouseDown(in ClickTarget target, ClickButton button, ClickModifiers modifiers, ShotAim? aim, double now, bool shoots = false)
    {
        if (button == ClickButton.None)
            return;
        _mouseHeld = button;
        _lastDragAt = now;
        MouseActionsSent++;
        Send(MakeTargeted(ActionKind.MouseDown, target, button, modifiers, aim));
        _aim = aim;
        Shots.Press(ShotClock, Guesses.Actions, shoots && button == ClickButton.Left && modifiers == ClickModifiers.None);
    }

    /// <summary>Version 34: BYOND's MouseDrag while the button is held: the target under the crosshair and the aim, at most once per <see cref="MouseDragInterval"/>. True when one was sent.</summary>
    public bool MouseDrag(in ClickTarget target, ClickModifiers modifiers, ShotAim? aim, double now)
    {
        if (_mouseHeld == ClickButton.None || now - _lastDragAt < MouseDragInterval)
            return false;
        _lastDragAt = now;
        MouseActionsSent++;
        Send(MakeTargeted(ActionKind.MouseDrag, target, _mouseHeld, modifiers, aim));
        _aim = aim;
        return true;
    }

    /// <summary>Version 34: BYOND's MouseUp: the held button went up over <paramref name="target"/> (it stops tg's full auto). Nothing when no button is held.</summary>
    public void MouseUp(in ClickTarget target, ClickModifiers modifiers, ShotAim? aim)
    {
        if (_mouseHeld == ClickButton.None)
            return;
        ClickButton button = _mouseHeld;
        _mouseHeld = ClickButton.None;
        MouseActionsSent++;
        ActionMessage up = MakeTargeted(ActionKind.MouseUp, target, button, modifiers, aim);
        Send(up with { FrameSeq = _leastFrame = up.FrameSeq + Shots.Release(ShotClock) });
    }

    /// <summary>M4a (D124): a tg keybinding pressed, or released (<paramref name="up"/>: only throw-hold has an effect on release).</summary>
    public void Keybinding(KeybindingCode code, bool up = false)
    {
        if (code == KeybindingCode.None || code > KeybindingCode.Last)
            return;
        SyncToolClickFallback();
        if (up)
            _heldKeybindings.Remove(code);
        else if (HasRelease(code))
            _heldKeybindings.Add(code);
        Send(new ActionMessage(Prediction.NewestSeq, ActionKind.Keybinding, 0, ClickButton.None, ClickModifiers.None, null) { Keybinding = code, KeyUp = up });
    }

    /// <summary>
    /// Protocol version 109 (D430): a tg keybinding datum the client has no action of its own for (<see cref="TgKeybindings"/>), pressed or let go
    /// (<paramref name="up"/>) by its name, with the tile under the crosshair (tg's keyDown target) when there is one.
    /// </summary>
    public void NamedKeybinding(string name, bool up = false, (int X, int Y, int Z)? tile = null)
    {
        if (!KeybindingNames.IsValid(name))
            return;
        bool turf = tile is { } t && t.X is >= Limits.MinTile and <= Limits.MaxTile && t.Y is >= Limits.MinTile and <= Limits.MaxTile && t.Z is >= 1 and <= Limits.MaxMapLevels;
        Send(Make(ActionKind.NamedKeybinding, text: name) with
        {
            KeyUp = up,
            TargetKind = turf ? TargetKind.Turf : TargetKind.None,
            TurfX = turf ? tile.Value.X : 0,
            TurfY = turf ? tile.Value.Y : 0,
            TurfZ = turf ? tile.Value.Z : 0,
        });
    }

    private (bool Free, long Own) _cursorTold;

    /// <summary>Tells the server whether the pointer is free, when that changes and for another body: no weapon of the player's acts meanwhile.</summary>
    public void CursorFree(bool free)
    {
        long own = _feed.OwnEntity;
        if (own == 0 || free == _cursorTold.Free && (!free || own == _cursorTold.Own))
            return;
        _cursorTold = (free, own);
        NamedKeybinding(KeybindingNames.CursorFree, up: !free);
    }

    /// <summary>
    /// Protocol version 109: a key pressed, with its modifiers in tg's form ("ShiftF", <c>KeyComboModal.Format</c>), as BYOND's keyDown sends every key:
    /// the server fires the action buttons bound to it through tg's key-combo window.
    /// </summary>
    public void KeyCombo(string combo)
    {
        if (KeybindingNames.IsValidKeyCombo(combo))
            Send(Make(ActionKind.KeyCombo, text: combo));
    }

    // The keybindings the scene also sends on the key's release (GameScene.OnKeyUp): tg acts on both, and keeps a state while one is held.
    private static bool HasRelease(KeybindingCode code) => code is KeybindingCode.HoldThrowMode or KeybindingCode.Resist
        or KeybindingCode.ViewPetCommands or KeybindingCode.Scoreboard;

    private readonly HashSet<KeybindingCode> _heldKeybindings = new(); // sent down, their release not yet sent

    /// <summary>
    /// Each frame: a keybinding sent down whose key is no longer down (<paramref name="keyDown"/>) gets its release now. Its own release can be
    /// lost: the window lost the focus (Godot sends no key release then), or a panel or the free camera took the key as it was let go.
    /// </summary>
    public void ReleaseLetGo(Func<KeybindingCode, bool> keyDown)
    {
        if (_heldKeybindings.Count == 0)
            return;
        foreach (KeybindingCode code in _heldKeybindings.ToArray())
        {
            if (!keyDown(code))
                Keybinding(code, up: true);
        }
    }

    /// <summary>Protocol version 38: a message of the say window to the server's /datum/tgui_say (<see cref="SayModel"/>).</summary>
    public void Say(in SayOut message)
    {
        if (!SayTypes.IsKnown(message.Type))
            return;
        Send(new ActionMessage(Prediction.NewestSeq, ActionKind.Say, 0, ClickButton.None, ClickModifiers.None, Loc.SayKeys(message.Entry))
        {
            SayType = message.Type,
            SayChannel = message.Channel,
            SayVisible = message.Visible,
        });
    }

    // Protocol version 119: the player's keys go to the server on joining and after a rebind (it names them in tutorials); a change is told at most once a second
    private string _keyLayoutSent;
    private double _keyLayoutAt = double.NegativeInfinity;

    private void SyncKeyLayout()
    {
        if (_feed.Phase != FeedPhase.Playing || Environment.TickCount64 / 1000.0 - _keyLayoutAt < 1.5)
            return;
        _keyLayoutAt = Environment.TickCount64 / 1000.0; // looked at once in a while: building the layout's text every frame is garbage
        KeyLayoutMessage layout = KeyLayouts.Of(Options.Bindings);
        string text = string.Join('\n', layout.Entries.Select(e => e.Name + " " + string.Join(' ', e.Keys)));
        if (text == _keyLayoutSent)
            return;
        _keyLayoutSent = text;
        _feed.SendKeyLayout(layout);
    }

    // DV1083–1085, DV1091, DV1753: send the preset switch before the first action or hover after a change.
    private bool _toolClickFallbackSent;

    private void SyncToolClickFallback()
    {
        if (_feed.Phase != FeedPhase.Playing || Options.ToolClickFallback == _toolClickFallbackSent)
            return;
        _toolClickFallbackSent = Options.ToolClickFallback;
        RunVerb(Options.ToolClickFallback ? PlayOptions.ToolClickFallbackOnVerb : PlayOptions.ToolClickFallbackOffVerb);
        Hints = null;
        _refreshHoverForPreset = true;
    }

    /// <summary>Protocol version 78: run the command verb <paramref name="path"/> of the own mob (a <see cref="VerbEntry.Path"/> the server listed).</summary>
    public void RunVerb(string path)
    {
        if (string.IsNullOrEmpty(path) || _feed.Phase != FeedPhase.Playing)
            return;
        if (path is not (PlayOptions.ToolClickFallbackOnVerb or PlayOptions.ToolClickFallbackOffVerb))
            SyncToolClickFallback();
        if (path == PlayOptions.UseHeldVerb && Options.UseHeldEquips != _useHeldEquipsSent) // DV1086: send a changed equip rule before the use.
        {
            _useHeldEquipsSent = Options.UseHeldEquips;
            Send(Make(ActionKind.Verb, text: _useHeldEquipsSent ? PlayOptions.UseHeldEquipsOnVerb : PlayOptions.UseHeldEquipsOffVerb));
        }
        Send(Make(ActionKind.Verb, text: path));
    }

    private bool _useHeldEquipsSent;

    /// <summary>Protocol version 78 (DV387): the player closed the popup window <paramref name="name"/> (tg's on-close command).</summary>
    public void ClosePopup(string name)
    {
        if (!string.IsNullOrEmpty(name))
            Send(Make(ActionKind.PopupClose, text: name));
    }

    /// <summary>Protocol version 39 (D256): the emote wheel's pick, tg's emote keybinding of <paramref name="key"/>; false (nothing sent) for a key no emote could have.</summary>
    public bool Emote(string key)
    {
        if (!EmoteKeys.IsValid(key))
            return false;
        Send(Make(ActionKind.Emote, text: key));
        return true;
    }

    /// <summary>The shortest time between two hovers (the server's bucket lets 10 a second through, ActionLimits.Hover).</summary>
    public const double HoverInterval = 0.1;

    /// <summary>
    /// Version 100 also (slice T4b): the shortest time between two hovers of the same thing whose zone changed: 8 a second. It mirrors the server's
    /// <c>ActionLimits.Hover</c> (a bucket of 5 hovers refilled at 10 a second, <see cref="HoverInterval"/>): the zone's resends share
    /// <see cref="HoverInterval"/>'s clock, so a sweep, however long, never sends faster than the refill and the server never drops its newest zone;
    /// the quarter below the refill leaves the bucket's burst for the arrival jitter.
    /// </summary>
    public const double ZoneHoverInterval = HoverInterval * 1.25;

    /// <summary>
    /// Version 100 also (slice T4b): whether a hover on <paramref name="target"/> carries the body zone looked at: a picked entity pixel seen through
    /// the crosshair. In cursor mode (Tab) it carries none: the free pointer passing over a person must not overwrite the zone chosen on tg's zone
    /// selector, which shows there; a click there still carries its zone.
    /// </summary>
    public static bool HoverCarriesZone(in ClickTarget target, bool cursorMode) => !cursorMode && target.Kind == TargetKind.Entity && target.IconX != 0;

    /// <summary>
    /// DV691: while the same world thing stays hovered, the hover goes out again this long after the last hover or unhover, so the server's answer
    /// follows reach (the prompt shows only in reach: the player walks up, steps back, or the thing moves), the held item and combat mode. Two a
    /// second, on <see cref="HoverInterval"/>'s clock, well inside the server's bucket (10 a second, 5 at once), so the zone's resends are not starved.
    /// None while the pet-commands key is held: tg's pets listen to MouseEntered then (obeys_commands.dm), and each repeat would be a new entering
    /// that opens a befriended pet's command radial again; the prompt does not follow reach meanwhile.
    /// </summary>
    public const double RepeatHoverInterval = 0.5;


    /// <summary>
    /// DV691: the server's newest hints (<see cref="HintsArrived"/>), kept only while <see cref="Hover"/> is given the same thing (any zone):
    /// a look at another thing, or at nothing, drops them, so an answer from an earlier look at a thing never stands for a new one (it may have
    /// been in reach then). Match them to a target with <see cref="KeyChips.AnswerFor"/>.
    /// </summary>
    public ContextHintsMessage Hints { get; private set; }

    /// <summary>A ContextHints message from the server: the newest answer to this look's hovers.</summary>
    public void HintsArrived(ContextHintsMessage hints) => Hints = Held = hints;

    /// <summary>
    /// The server's newest answer, kept whatever is looked at (also after a look at nothing), for the held item's own lines in the hint strip
    /// (<see cref="ContextHintsMessage.HeldUse"/>, <see cref="ContextHintsMessage.HeldAlt"/>, <see cref="ContextHintsMessage.HeldEquips"/>); null after
    /// the held item or combat mode changed (<see cref="HandsNow"/>) until the next answer, so the strip never shows another item's lines.
    /// </summary>
    public ContextHintsMessage Held { get; private set; }

    private (int Hand, long Item, bool Combat)? _hands;

    /// <summary>
    /// The active hand, the item in it (0: none) and combat mode as the HUD shows them this frame: when any changed (a swap, a pick-up, a drop, combat
    /// mode toggled) the held lines are dropped and the thing hovered is hovered again at once (<see cref="Rehover"/>), so the prompt and the hint strip
    /// get the server's fresh answer without a new look.
    /// </summary>
    public void HandsNow(int hand, long item, bool combat)
    {
        if (_hands == (hand, item, combat))
            return;
        bool first = _hands == null;
        _hands = (hand, item, combat);
        if (first)
            return;
        Held = null;
        Rehover();
    }

    private ClickTarget _hintsLook;

    private ClickTarget _hovered;
    private ClickTarget _pendingHover;
    private bool _hasPendingHover;
    // DV1753: refresh the preset-dependent hints without discarding the server's last hover, which may still need an exit.
    private bool _refreshHoverForPreset;
    private double _lastHoverAt = double.NegativeInfinity;

    /// <summary>The target the last hover named (what the hints belong to); none after the pointer left it.</summary>
    public ClickTarget Hovered => _hovered;

    /// <summary>Hovers sent so far.</summary>
    public int HoversSent { get; private set; }

    /// <summary>Version 14: unhovers sent so far (the pointer left the hovered thing over nothing).</summary>
    public int UnhoversSent { get; private set; }

    // What the server was last told the pointer is over (a hover sent, none after an unhover): BYOND's client keeps it to call
    // MouseExited on it when the mouse leaves.
    private ClickTarget _serverHovered;

    /// <summary>
    /// Version 36 (D230): the next <see cref="Hover"/> of the same thing goes out again, so the server answers with fresh hints (the radial's
    /// Buckle, Unbuckle, Pull and Stop pulling follow what changed since: a pull started, a buckle made).
    /// </summary>
    public void Rehover() => _serverHovered = default;

    /// <summary>
    /// M4a (D125): the crosshair's target (or, in cursor mode, the HUD entry under the pointer) is <paramref name="target"/> now. A hover goes
    /// out when the thing changed, at most once per <see cref="HoverInterval"/> (the newest change waits for the interval). Version 14: nothing
    /// under it clears the hints at once and, when the server was told of a thing, sends an <see cref="ActionKind.Unhover"/> (BYOND's
    /// <c>MouseExited</c>), on the same interval. Version 100 also (slice T4b): the hover carries the target's <see cref="ClickTarget.Aim"/>, the zone looked
    /// at, and goes out again when only that zone changed, at most once per <see cref="ZoneHoverInterval"/>. Returns true when a hover or an unhover was sent.
    /// A belt cell of the bar (package 3) or the Tab inventory's own sprite (slice 4A) is no tg entry: over it the pointer hovers nothing.
    /// </summary>
    public bool Hover(in ClickTarget target, double now)
    {
        SyncToolClickFallback();
        if (LiveHud.IsOurs(target)) // a belt cell, the own sprite (slice 4A)
            return Hover(ClickTarget.None, now);
        if (!target.SameThing(_hintsLook))
            (_hintsLook, Hints) = (target, null); // DV691: a new look, or none: the answer in hand was for an earlier one
        bool repeat = !_heldKeybindings.Contains(KeybindingCode.ViewPetCommands)
            && (_refreshHoverForPreset || target.IsSet && target.Kind != TargetKind.Screen && now - _lastHoverAt >= RepeatHoverInterval); // DV691
        if (!target.IsSet)
        {
            _hovered = default;
            if (!_serverHovered.IsSet)
            {
                _hasPendingHover = false;
                _refreshHoverForPreset = false;
                return false;
            }
        }
        else if (!_hasPendingHover && target.SameThing(_hovered) && target.SameThing(_serverHovered) && target.Aim == _serverHovered.Aim && !repeat)
            return false;
        _pendingHover = target;
        _hasPendingHover = true;
        // version 100 also: a new zone on the same thing goes out too, at most ZoneHoverInterval apart (the newest waits for it)
        if (now - _lastHoverAt < (_pendingHover.IsSet && _pendingHover.SameThing(_serverHovered) ? ZoneHoverInterval : HoverInterval))
            return false;
        _lastHoverAt = now;
        _hasPendingHover = false;
        if (_pendingHover.IsSet && _pendingHover.SameThing(_serverHovered) && _pendingHover.Aim == _serverHovered.Aim && !repeat)
        {
            _hovered = _pendingHover; // back on what the server still has: nothing to send
            return false;
        }
        _refreshHoverForPreset = false;
        if (!_pendingHover.IsSet)
        {
            _serverHovered = default;
            UnhoversSent++;
            Send(Make(ActionKind.Unhover));
            return true;
        }
        _hovered = _pendingHover;
        _serverHovered = _pendingHover;
        HoversSent++;
        Send(MakeTargeted(ActionKind.Hover, _pendingHover, ClickButton.None, ClickModifiers.None));
        return true;
    }

    /// <summary>A dev command line (the server takes it only when its <c>DEV_COMMANDS</c> is on).</summary>
    public void DevCommand(string line) => Send(Make(ActionKind.DevCommand, text: line));

    /// <summary>
    /// Protocol version 24 (D154): a click on a link of tg's chat, its href (<c>byond://?...</c>, <see cref="HtmlText.ToPlain(string, List{ChatLink})"/>).
    /// The server takes only a link it sent to this player (DV59). False (nothing sent) for an href that is no BYOND link or is over
    /// <see cref="Limits.MaxTopicHrefBytes"/>.
    /// </summary>
    public bool Topic(string href)
    {
        if (string.IsNullOrEmpty(href) || !HtmlText.IsLink(href) || System.Text.Encoding.UTF8.GetByteCount(href) > Limits.MaxTopicHrefBytes)
            return false;
        Send(Make(ActionKind.Topic, text: href));
        TopicsSent++;
        return true;
    }

    /// <summary>Version 24: chat link clicks sent.</summary>
    public int TopicsSent { get; private set; }

    /// <summary>The dev menu's drawing of the blocks: asks the server which it keeps round a tile (<see cref="DevBlockReport"/>).</summary>
    public void DevBlockProbe(int x, int y, int z) =>
        Send(MakeTargeted(ActionKind.DevBlockProbe, new ClickTarget(TargetKind.Turf, 0, x, y, z), ClickButton.None, ClickModifiers.None));

    /// <summary>M4b slice 3 (the dev menu's gas overlay): asks the server for the air around the cell (<see cref="DevGasReport"/>).</summary>
    public void DevGasProbe(int x, int y, int z) =>
        Send(MakeTargeted(ActionKind.DevGasProbe, new ClickTarget(TargetKind.Turf, 0, x, y, z), ClickButton.None, ClickModifiers.None));

    /// <summary>
    /// Protocol version 15 (DV40): the player's pick of a radial menu the server showed (<see cref="ReplicaWorld.Radials"/>): element
    /// <paramref name="element"/> of its page (1 based, the message's order), or 0 for its centre (close). True when it was sent.
    /// </summary>
    public bool RadialPick(long menu, int element)
    {
        if (menu < 1 || element < 0 || element > Limits.MaxRadialElements)
            return false;
        Send(Make(ActionKind.RadialPick) with { RadialMenu = menu, RadialElement = element });
        RadialPicksSent++;
        return true;
    }

    /// <summary>Version 15: radial picks sent.</summary>
    public int RadialPicksSent { get; private set; }

    private static bool FitsOneAction(UiValue parameters)
    {
        try
        {
            return Codec.UiValueBytes(parameters) <= Limits.MaxUiParamsBytes;
        }
        catch (ProtocolException) // a string over an Action's caps
        {
            return false;
        }
    }

    /// <summary>
    /// Protocol version 16 (DV44): tg's <c>act(action, params)</c> from the tgui window <paramref name="window"/> (<see cref="ReplicaWorld.UiWindows"/>);
    /// <paramref name="parameters"/> is an object or null. False (nothing sent) for a window out of range, an empty or over-long action, or
    /// params that are no object, or whose JSON is over <see cref="Limits.MaxUiActLongBytes"/>. Params over <see cref="Limits.MaxUiParamsBytes"/>
    /// on the wire (a pasted song, a paper's text) go in UiActPart messages (version 101).
    /// </summary>
    public bool UiAct(int window, string action, UiValue parameters = null)
    {
        if (window < 1 || window > Limits.MaxUiWindows || string.IsNullOrEmpty(action) || System.Text.Encoding.UTF8.GetByteCount(action) > Limits.MaxUiActionBytes)
            return false;
        if (parameters != null && parameters.Kind != UiValueKind.Object)
            return false;
        if (parameters != null && !FitsOneAction(parameters))
        {
            if (System.Text.Encoding.UTF8.GetByteCount(parameters.ToJson()) > Limits.MaxUiActLongBytes || _feed.Phase != FeedPhase.Playing)
                return false;
            _feed.SendUiActParts(window, action, parameters);
            UiActsSent++;
            return true;
        }
        Send(Make(ActionKind.UiAct) with { UiWindow = window, UiAction = action, UiParams = parameters });
        UiActsSent++;
        return true;
    }

    /// <summary>Version 16: tg's <c>close</c> message: the player closed the tgui window <paramref name="window"/>.</summary>
    public bool UiClose(int window)
    {
        if (window < 1 || window > Limits.MaxUiWindows)
            return false;
        Send(Make(ActionKind.UiClose) with { UiWindow = window });
        UiClosesSent++;
        return true;
    }

    /// <summary>
    /// Protocol version 53: the Esc menu's bug report. False (nothing sent) without a title or what happened, a field over its
    /// cap (<see cref="Limits.MaxBugReportTitleBytes"/> and the others), or an image over <see cref="Limits.MaxBugReportImageBytes"/>.
    /// </summary>
    public bool BugReport(BugReportMessage report)
    {
        static bool Fits(string text, int max) => text == null || System.Text.Encoding.UTF8.GetByteCount(text) <= max;
        if (string.IsNullOrEmpty(report.Title) || string.IsNullOrEmpty(report.WhatHappened) || !Fits(report.Title, Limits.MaxBugReportTitleBytes)
            || !Fits(report.WhatHappened, Limits.MaxBugReportTextBytes) || !Fits(report.Steps, Limits.MaxBugReportTextBytes)
            || !Fits(report.Client, Limits.MaxBugReportClientBytes) || report.Image is { Length: 0 or > Limits.MaxBugReportImageBytes })
            return false;
        if (_feed.Phase != FeedPhase.Playing)
            return false;
        _feed.SendBugReport(report);
        return true;
    }

    /// <summary>Version 16: tgui acts sent.</summary>
    public int UiActsSent { get; private set; }

    /// <summary>Version 16: tgui window closes sent.</summary>
    public int UiClosesSent { get; private set; }

    /// <summary>DV693: names of the held items and the human HUD flag.</summary>
    public HotbarModel Hotbar { get; } = new();

    /// <summary>DEVIATION(DV693): stale callers cannot send a direct cell press, even after a legacy feed update.</summary>
    public bool HotbarPress(int cell) => false;

    /// <summary>Version 100 also (DV696): the own carried storages as the server last sent them (their items, the last refused move).</summary>
    public StoragesModel Storages { get; } = new();

    /// <summary>
    /// Version 100 also (DV696, ui-overhaul.md section 12, slice 4B): a move of the own item <paramref name="item"/> (an entity id) to
    /// <paramref name="to"/>: a carried storage <paramref name="storage"/> at the wished cell <paramref name="index"/> (1 to 64, 0 for none), a worn slot
    /// (tg's slot id), a hand (tg's held index) or the floor; sent as it is, the server decides (nothing is predicted). False, and nothing sent, for
    /// fields out of range.
    /// </summary>
    public bool InventoryMove(long item, InventoryTarget to, long storage = 0, int index = 0)
    {
        if (item < 1 || !Codec.IsValidInventoryMoveTarget(to, storage, index))
            return false;
        Send(new ActionMessage(Prediction.NewestSeq, ActionKind.InventoryMove, 0, ClickButton.None, ClickModifiers.None, null)
        {
            MoveItem = item, MoveTo = to, MoveStorage = storage, MoveIndex = index,
        });
        return true;
    }

    /// <summary>Version 100 also (DV696): the Tab inventory was opened; the server plays tg's opening rustle of the back storage (at most once a second).</summary>
    public void InventoryOpened() => Send(new ActionMessage(Prediction.NewestSeq, ActionKind.InventoryOpen, 0, ClickButton.None, ClickModifiers.None, null));

    /// <summary>
    /// Protocol version 17 (drag and drop): the player dragged <see cref="DragRelease.Source"/> with its button held and let go over
    /// <see cref="DragRelease.Over"/> (BYOND's MouseDrop; the server runs tg's /client/MouseDrop). The icon pixel is the one under the
    /// pointer at the release (the over thing's). False, and nothing sent, without both things or a button.
    /// </summary>
    /// <summary>Version 97 (DV597): the world is built and loaded (the loading screen is done): the server may late-join the new player now.</summary>
    public void Loaded() => Send(new ActionMessage(Prediction.NewestSeq, ActionKind.Loaded, 0, ClickButton.None, ClickModifiers.None, null));

    /// <summary>
    /// Version 100 also (DV697, ui-overhaul.md section 12, slice 4E): the world interact key on <paramref name="target"/>, a thing or a turf of the
    /// world (the server runs tg's empty-hand click on it); false, and nothing sent, for anything else.
    /// </summary>
    public bool Interact(in ClickTarget target)
    {
        if (!target.IsSet || target.Kind is not (TargetKind.Entity or TargetKind.Turf))
            return false;
        SyncToolClickFallback();
        Send(MakeTargeted(ActionKind.Interact, target, ClickButton.None, ClickModifiers.None));
        return true;
    }

    /// <summary>Version 86 (DV503): the radial's entry <paramref name="label"/> that is no click (the table's Flip) picked on an entity <paramref name="target"/>.</summary>
    public bool ContextPick(in ClickTarget target, string label)
    {
        // DV694: a screen target too, an item in a hand or a worn slot (the inventory's right-click wheel: its action buttons)
        if (!target.IsSet || target.Kind is not (TargetKind.Entity or TargetKind.Screen) || LiveHud.IsOurs(target) || string.IsNullOrEmpty(label))
            return false;
        Send(new ActionMessage(Prediction.NewestSeq, ActionKind.ContextPick, target.Id, ClickButton.None, ClickModifiers.None, label) { TargetKind = target.Kind });
        return true;
    }

    /// <summary>
    /// Protocol version 17 (drag and drop): the player dragged <see cref="DragRelease.Source"/> with its button held and let go over
    /// <see cref="DragRelease.Over"/> (BYOND's MouseDrop; the server runs tg's /client/MouseDrop). The icon pixel is the one under the
    /// pointer at the release (the over thing's). False, and nothing sent, without both things or a button.
    /// </summary>
    public bool Drop(in DragRelease drop)
    {
        // package 3: a belt cell of the bar (slice 4A: or the own sprite) is no tg entry the server knows; dragging to or from it does nothing yet
        if (!drop.Source.IsSet || !drop.Over.IsSet || drop.Button == ClickButton.None || LiveHud.IsOurs(drop.Source) || LiveHud.IsOurs(drop.Over))
            return false;
        bool sourceCell = drop.Source.Kind is TargetKind.Turf or TargetKind.Ceiling, overCell = drop.Over.Kind is TargetKind.Turf or TargetKind.Ceiling;
        Send(new ActionMessage(Prediction.NewestSeq, ActionKind.Drop, sourceCell ? 0 : drop.Source.Id, drop.Button, drop.Modifiers, null)
        {
            TargetKind = drop.Source.Kind,
            TurfX = sourceCell ? drop.Source.X : 0,
            TurfY = sourceCell ? drop.Source.Y : 0,
            TurfZ = sourceCell ? drop.Source.Z : 0,
            OverKind = drop.Over.Kind,
            OverTarget = overCell ? 0 : drop.Over.Id,
            OverX = overCell ? drop.Over.X : 0,
            OverY = overCell ? drop.Over.Y : 0,
            OverZ = overCell ? drop.Over.Z : 0,
            IconX = drop.Over.IconX,
            IconY = drop.Over.IconY,
            DragTime = drop.DragTime,
        });
        DropsSent++;
        return true;
    }

    /// <summary>Version 17: drops sent.</summary>
    public int DropsSent { get; private set; }

    private int _objectChunks, _objectChunksSent;
    private bool _chatTranslationSent;
    private bool _localizedSent; // from the Hello on, what the server was last told about this client's language

    /// <summary>Whether this client shows a language other than English: the server is told, and then sends text records with its lines.</summary>
    public Func<bool> ShowsAnotherLanguage = () => Loc.Current != null;

    /// <summary>
    /// Protocol version 117: the object distance in chunks of 8 tiles (the Graphics page's setting): how far the server sends the rooms the view sees,
    /// the lights and the doors. Sent when the game is playing and whenever it changes.
    /// </summary>
    public void SetObjectRange(int chunks) => _objectChunks = Math.Clamp(chunks, ObjectRange.MinChunks, ObjectRange.MaxChunks);

    private uint _leastFrame; // the actions after a trigger's release wait for its frame (OwnShots.Release)

    private void Send(ActionMessage message)
    {
        if (_feed.Phase != FeedPhase.Playing)
            return;
        if ((int)(_leastFrame - message.FrameSeq) == 1)
            message = message with { FrameSeq = _leastFrame };
        Guesses.OnAction(message); // every sent action counts: the server's ActionsDone numbers them the same way
        Shots.Sending(message.Kind, Guesses.Actions);
        _feed.SendAction(message);
    }

    // ---- the crosshair ----

    /// <summary>
    /// The mob under the crosshair: the first mob along the view's ray from the eye (<see cref="RayPicker"/>), walls stopping
    /// the ray. False when there is none. <paramref name="eyeHeight"/> is the eye above the floor, <paramref name="pitch"/> up
    /// positive; <paramref name="inReach"/> says the mob is on the own tile or a neighbouring one (tg's <c>Adjacent</c>, which the
    /// server checks for itself).
    /// </summary>
    public bool TryPick(double godotYaw, double pitch, float eyeHeight, out long id, out bool inReach, double maxMetres = 8.0)
    {
        id = 0;
        inReach = false;
        if (!Prediction.Active || Prediction.TileDriven || Ghosting)
            return false; // D151: a ghost's clicks are out of the minimal scope
        Poses.GatherMobs(_candidates);
        (float x, float y, int z) = Prediction.RenderPosition();
        if (!RayPicker.TryPick(x, y, z, eyeHeight, godotYaw, pitch, _candidates, _replica.IsSolid, maxMetres, _feed.OwnEntity, out id, out _))
            return false;
        foreach (PickCandidate c in _candidates)
        {
            if (c.Id == id)
            {
                inReach = c.Z == z && Math.Abs((int)Math.Round(c.TileX) - (int)Math.Round(x)) <= 1 && Math.Abs((int)Math.Round(c.TileY) - (int)Math.Round(y)) <= 1;
                break;
            }
        }
        return true;
    }

    /// <summary>The id of the mob under the crosshair, 0 when there is none (<see cref="TryPick"/>).</summary>
    public long PickTarget(double godotYaw, double pitch, float eyeHeight, double maxMetres = 8.0)
        => TryPick(godotYaw, pitch, eyeHeight, out long id, out _, maxMetres) ? id : 0;
}
