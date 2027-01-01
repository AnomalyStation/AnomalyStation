namespace Anomaly.Core.Motion;

// Owner: the contract (types, signatures, the meaning in these comments) is the M2 contracts step's and frozen; the bodies
// are M2 P4's (docs/ai/specs/m2-ownership.md). Units and the determinism rule: MotionTypes.cs.

/// <summary>The faces of a tile that block movement across them (reserved for M3's <c>ON_BORDER</c> objects: windows, railings, windoors).</summary>
[Flags]
public enum TileEdges : byte
{
    /// <summary>No blocked face (every tile in M2).</summary>
    None = 0,
    North = 1,
    South = 2,
    East = 4,
    West = 8,
}

/// <summary>Another capsule the controller collides with: a standing capsule mob near the mover.</summary>
/// <param name="Id">Its mob's world id (<c>dm_id</c>); the controller orders contacts by it.</param>
/// <param name="X">Its centre's x in 1/256 tile.</param>
/// <param name="Y">Its centre's y in 1/256 tile.</param>
/// <param name="Radius">Its radius in tiles.</param>
/// <param name="Height">How high its feet are over the floor of the level (<see cref="MotionState.Height"/>).</param>
/// <param name="Tall">How high it is over its feet (<see cref="MotionParams.Tall"/>).</param>
public readonly record struct CapsuleObstacle(long Id, int X, int Y, float Radius, int Height = 0, int Tall = MotionStep.BodyHeight);

/// <summary>
/// What the controller collides with (scope 2a, 2d): the boxes of the tiles (<see cref="ShapeAt"/>) and the standing capsules near the mover. On the server the
/// bridge implements it over the tg world; on a client over the replica (the numbers of the tiles' shapes the server sends, and the other capsules at their newest
/// received position). A view only reads; the controller never changes it.
/// </summary>
public interface ICollisionView
{
    /// <summary>True when the tile (x, y) of level z blocks capsules (a dense turf or a dense non-mob movable on it; scope 2a). Outside the map: true.</summary>
    bool IsSolid(int x, int y, int z);

    /// <summary>
    /// True when the tile (x, y) of level z is outside the map: the one wall of a <see cref="MotionParams.NoClip"/> capsule
    /// (the dev noclip, tg's <c>INCORPOREAL_MOVE_BASIC</c>). A view that cannot tell answers false.
    /// </summary>
    bool IsOutsideMap(int x, int y, int z) => false;

    /// <summary>
    /// The boxes in the way of bodies on the tile (x, y) of level z, whether it has a floor, and its flight of stairs: what the controller collides with and stands on. The
    /// other questions about a tile are for those who mean the whole of it (a handhold, a route). A view that knows no shapes takes a solid tile for a wall and a closed
    /// face for a line along the tile's border.
    /// </summary>
    WalkTile ShapeAt(int x, int y, int z) => WalkTile.Of(IsSolid(x, y, z), EdgesOf(x, y, z));

    /// <summary>How high a level is, from floor to floor, in 1/256 tile.</summary>
    int LevelHeight => MotionMath.SubunitsPerTile;

    /// <summary>
    /// Whether level z stands right on level z - 1 (tg's <c>ZTRAIT_DOWN</c>): a <see cref="MotionParams.NoClip"/> body goes from one to the other through any floor. A view that
    /// cannot tell answers false.
    /// </summary>
    bool IsLinkedBelow(int z) => false;

    /// <summary>
    /// Whether something is over the tile (x, y) of level z that a high body has to fit under (<see cref="MotionStep.SizeAt"/>): a ceiling of its own, or the floor of the level above.
    /// </summary>
    bool IsCovered(int x, int y, int z) => !ShapeAt(x, y, z + 1).Through;

    /// <summary>Whether the tile (x, y) of level z has a floor to touch: its own, or the roof of the level below. Open space has none, not even where the map ends under it.</summary>
    bool IsFloored(int x, int y, int z) => !ShapeAt(x, y, z).Through;

    /// <summary>
    /// Whether a thing of the tile (<see cref="WalkBox.Thing"/>) lets the mover through though its box is in the way, by a rule of its own (a web and a spider). Only the
    /// server knows, and it says so for creatures only, which nobody predicts: a player's press asks tg.
    /// </summary>
    bool LetsThrough(int x, int y, int z, byte thing) => false;

    /// <summary>
    /// DV534: whether a weightless capsule may hold on to the tile (x, y) of level z (tg's <c>get_spacemove_backup</c>): a solid cell, or a pane or a lattice where the view
    /// knows them.
    /// </summary>
    bool IsHandhold(int x, int y, int z) => IsSolid(x, y, z);

    /// <summary>Whether that handhold is, or has besides, a lattice or a catwalk, which is flat (<see cref="MotionStep.CanHold"/>).</summary>
    bool IsLattice(int x, int y, int z) => false;

    /// <summary>Whether that handhold is one also for who moves straight into its tile: a wall or a lattice is, any other thing is not (tg: nobody pushes off what they walk into).</summary>
    bool HoldsAhead(int x, int y, int z) => true;

    /// <summary>
    /// The blocked faces of the tile (x, y, z): from M3 the faces of the dense <c>ON_BORDER_1</c> objects on it by their
    /// <c>dir</c> (the server: <c>Anomaly.Core.Tg.LocomotionSeam.FacesOf</c>; a client: MapGrid version 3's cell flags and their
    /// changes). Outside the map: <see cref="TileEdges.None"/> (the tile itself is solid).
    /// </summary>
    TileEdges EdgesOf(int x, int y, int z);

    /// <summary>
    /// M3: whether movement from the tile (x, y, z) across its face <paramref name="dir"/> (one cardinal
    /// <see cref="MotionDir"/>) into the neighbour is blocked by a face, seen from either side: the tile's own face toward
    /// <paramref name="dir"/>, or the neighbour's opposite face (<see cref="TileFaces.IsFaceBlocked"/>, the one definition).
    /// The tiles' solidity is not part of it. A view does not override it.
    /// </summary>
    bool IsFaceBlocked(int x, int y, int z, byte dir) => TileFaces.IsFaceBlocked(this, x, y, z, dir);

    /// <summary>
    /// Adds to <paramref name="into"/> the standing capsules (not lying: D51) of level <paramref name="z"/> whose centres lie
    /// within <paramref name="range"/> subunits of (<paramref name="x"/>, <paramref name="y"/>) on both axes, except the one
    /// with id <paramref name="exclude"/> (the mover), in increasing id order (determinism).
    /// </summary>
    void GatherCapsules(int x, int y, int z, int range, long exclude, List<CapsuleObstacle> into);

    /// <summary>The id of the loose thing whose box on the tile has that number (<see cref="WalkTile.Loose"/> and up); 0 for none.</summary>
    long LooseAt(int x, int y, int z, byte thing) => 0;

    /// <summary>Where a loose thing is and how it moves (<see cref="MotionParams.Cargo"/>). False for what is not loose.</summary>
    bool TryGetThing(long id, out MotionState state, out MotionParams parameters)
    {
        (state, parameters) = (default, default);
        return false;
    }

    /// <summary>Puts a loose thing where a step took it: from then on this view has it there.</summary>
    void PutThing(long id, in MotionState state) { }

    /// <summary>What the stepping body took along that falls or glides on by itself (<see cref="MotionStep.IsUnderWay"/>), in increasing id order. A client's view knows; the server sees to all things at once.</summary>
    IReadOnlyList<long> UnderWay => [];

    /// <summary>
    /// Where the body of the one who foretells is while what moves by itself makes its step (<see cref="MotionStep.StepWithThings"/>): in the way of it, as on the server. Null: in nobody's
    /// way, neither in its own nor in that of what it takes along.
    /// </summary>
    void StandsAt(MotionState? body) { }

    /// <summary>
    /// M10 slice E: the seq of the frame the predictor steps next (<see cref="MotionPredictor"/> sets it before each step and leaves the
    /// newest after a push or a replay). A client's view whose answers depend on it (an airlock guessed open, passable from a frame on)
    /// reads it; every other view ignores it.
    /// </summary>
    uint SteppingFrame { set { } }

    /// <summary>
    /// D325: whether tg's elevator platform (/obj/structure/transport/linear) or a ladder stands on the tile: the car's ride moves its riders
    /// a level (transport_module.dm group_move) on the server's timer, a ladder its climber at the end of a do_after (ladders.dm travel), which
    /// no input foretells, so the predictor takes either as a carry. A view that cannot tell answers false.
    /// </summary>
    bool OnLift(int x, int y, int z) => false;

    /// <summary>
    /// DEVIATION(DV403): the whole tiles a tram moves a capsule standing on tile (<paramref name="x"/>, <paramref name="y"/>, <paramref name="z"/>)
    /// before the frame being stepped (<see cref="SteppingFrame"/>): the server's tram steps in its world phase, before the capsules. None by default.
    /// </summary>
    (int Dx, int Dy) TramCarry(int x, int y, int z) => (0, 0);

    /// <summary>DV403: the tiles a capsule on that tile is drawn moved by <paramref name="phase"/> of the way through the next tick: its tram's even progress.</summary>
    (float Dx, float Dy) TramDrawShift(int x, int y, int z, float phase) => (0f, 0f);

    /// <summary>
    /// DV397: whether a ladder (tg's /obj/structure/ladder) stands on the tile: its rails are fixed obstacles across the tile's north side
    /// (<see cref="LadderBody"/>), the rest of the tile stays open. A view that cannot tell answers false.
    /// </summary>
    bool LadderAt(int x, int y, int z) => false;
}

/// <summary>
/// DEVIATION(DV397): a ladder's body in the capsule controller. tg's ladder is not dense (a mob walks onto its tile); in 3D it stands against the
/// north side of its tile (the models' rails, whatever its dir), and walking through it looked broken (the owner, 2026-11-11): its rails are three
/// small fixed circles along that side, too close together for a capsule to pass between, so only the ladder blocks and the rest of the tile is free.
/// </summary>
public static class LadderBody
{
    /// <summary>How far north of the tile's centre the rails' line runs (subunits: the models' rails at 0.86 m of a 2 m tile).</summary>
    public const int Line = 110;

    /// <summary>The east and west circles' distance from the tile's centre line (subunits: the stiles at 0.47 m).</summary>
    public const int HalfSpan = 60;

    /// <summary>A circle's radius in tiles (8 subunits, 6 cm: a stile's half thickness).</summary>
    public const float RailRadius = 8f / MotionMath.SubunitsPerTile;

    /// <summary>The obstacles' id: none of the world's (no contact is raised for them).</summary>
    public const long Id = -1;

    /// <summary>
    /// tg's icon state of a ladder linked to nothing (ladders.dm update_icon_state: "ladder00"), the only kind a single-level station has: a ladder
    /// lying on the floor, drawn flat as tg's picture (the owner, 2026-11-14) and with no rails to block a walker.
    /// </summary>
    public const string LyingState = "ladder00";

    /// <summary>
    /// The spot before the ladder of tile (x, y) a capsule of <paramref name="radiusSubunits"/> stands at touching its rails from the south: where a climber
    /// arrives on the ladder's other level, and where the client draws a climber over the climb.
    /// </summary>
    public static (int X, int Y) Front(int x, int y, int radiusSubunits)
        => (x * MotionMath.SubunitsPerTile, y * MotionMath.SubunitsPerTile + Line - (int)MathF.Round(RailRadius * MotionMath.SubunitsPerTile) - radiusSubunits);

    /// <summary>Adds the rails of the ladders on the tiles around tile (x, y) of level z (the mover's tile and its eight neighbours), in a fixed order.</summary>
    public static void Gather(ICollisionView view, int x, int y, int z, List<CapsuleObstacle> into)
    {
        for (int ty = y - 1; ty <= y + 1; ty++)
        {
            for (int tx = x - 1; tx <= x + 1; tx++)
            {
                if (!view.LadderAt(tx, ty, z))
                    continue;
                int cx = tx * MotionMath.SubunitsPerTile, cy = ty * MotionMath.SubunitsPerTile + Line;
                into.Add(new CapsuleObstacle(Id, cx - HalfSpan, cy, RailRadius));
                into.Add(new CapsuleObstacle(Id, cx, cy, RailRadius));
                into.Add(new CapsuleObstacle(Id, cx + HalfSpan, cy, RailRadius));
            }
        }
    }
}

/// <summary>What happened in one <see cref="MotionStep.Step"/>, in order.</summary>
public enum MotionEventKind : byte
{
    /// <summary>The centre crossed from tile (FromX, FromY) to the neighbour (ToX, ToY) in <see cref="MotionEvent.Dir"/> (one cardinal border; an exact corner gives the north/south crossing first, then east/west, as tg's diagonal <c>Move</c> splits, scope 2a). The bridge calls tg's <c>Move</c> with <c>PASSMOB</c> (DV16); a refused Move clamps the capsule back (<see cref="MotionStep.ClampToTile"/>).</summary>
    Crossed = 1,

    /// <summary>A box of the tile (ToX, ToY) held the mover, which wants to go through it (its wish within 45 degrees of the way to the box, <see cref="MotionEvent.Dir"/>), and the press timer ran out: the bridge bumps into the thing <see cref="MotionEvent.Thing"/> names (D105). The timer is reset to <see cref="MotionParams.MoveDelayTicks"/>.</summary>
    Pressing = 2,

    /// <summary>The mover touched the standing capsule <see cref="MotionEvent.OtherId"/> while moving toward it: the bridge runs <c>MobBump</c>'s signals only (DV16; no swap, no walk-push, D105), at most once per move delay per pair.</summary>
    Contact = 3,

    /// <summary>
    /// The feet of a body that flies came to the level above or below (<see cref="MotionEvent.Dir"/>: <see cref="MotionDir.Up"/>, <see cref="MotionDir.Down"/>) over the tile
    /// (FromX, FromY); the state is on that level already. The bridge calls tg's <c>zMove</c>; a refused one takes the body back.
    /// </summary>
    Level = 4,

    /// <summary>
    /// A loose thing (<see cref="MotionEvent.OtherId"/>) held the mover, which wants to go through it, on its side <see cref="MotionEvent.Dir"/>: it may give way
    /// (<see cref="MotionStep.StepPushing"/>). It comes in every tick, not only with a press.
    /// </summary>
    Shoving = 5,
}

/// <summary>One event of a step (<see cref="MotionEventKind"/> says which fields mean something).</summary>
/// <param name="Thing">Of a press: whose box it was (<see cref="WalkBox.Thing"/>); of a loose thing <paramref name="OtherId"/> has the id.</param>
public readonly record struct MotionEvent(MotionEventKind Kind, int FromX, int FromY, int ToX, int ToY, byte Dir, long OtherId, byte Thing = 0);

/// <summary>A reusable buffer of a step's events (allocation-free in a steady state). The caller clears it before a step.</summary>
public sealed class MotionEvents
{
    private MotionEvent[] _items = []; // (most steps have none)

    /// <summary>The events recorded.</summary>
    public int Count { get; private set; }

    /// <summary>The event at <paramref name="index"/> (0 to <see cref="Count"/> - 1).</summary>
    public MotionEvent this[int index] => index < Count ? _items[index] : throw new ArgumentOutOfRangeException(nameof(index));

    /// <summary>DV69: the step moved a weightless capsule by its drift (not by the wish, nor by a jet that it flies with): its crossings are tg's drift loop's moves.</summary>
    public bool Drifting { get; set; }

    /// <summary>DV357: what it drifted by was the flow of the wind and pulls, not tg's drift.</summary>
    public bool Flows { get; set; }

    /// <summary>The body flew in this step (<see cref="MotionStep.Flies"/>): it falls through no hole.</summary>
    public bool Flies { get; set; }

    /// <summary>How far the mover wanted to go over the ground by itself, without what the wind and belts added (subunits).</summary>
    public (int X, int Y) Wanted { get; set; }

    /// <summary>Drops every event.</summary>
    public void Clear()
    {
        Count = 0;
        Drifting = Flows = Flies = false;
        Wanted = default;
    }

    /// <summary>Records an event (the controller; tests).</summary>
    public void Add(in MotionEvent e)
    {
        if (Count == _items.Length) Array.Resize(ref _items, Math.Max(8, _items.Length * 2));
        _items[Count++] = e;
    }
}

/// <summary>
/// The kinematic capsule controller (scope 2a B1, 2b; D105): a pure function of the state, one input frame, the parameters
/// and the collision view. tg moves at a constant speed; DEVIATION(DV263): a walking capsule's <see cref="MotionParams.Feel"/> ramps its
/// speed (the velocity is part of the state, so a prediction replays it) and slows it backward and sideways.
/// <para>
/// How it collides (docs/ai/specs/real-3d-bodies.md): it is a circle of <see cref="MotionParams.Radius"/>, against the boxes of the tiles and against other
/// bodies that its height reaches (MotionStep.Boxes.cs); it stands on floors, stairs and boxes, and falls (MotionStep.Height.cs). All collision work is done on the quantized integer position (1/256 tile), so walls and capsules are hit at the same subunit on
/// every machine; floats (only <c>+ - * /</c> and <c>sqrt</c>) appear only where the wish vector is scaled and where a push-out direction is normalized, and their
/// results are quantized at once.
/// </para>
/// </summary>
public static partial class MotionStep
{
    /// <summary>
    /// Whether a body is not on its feet and moves in all three directions: it has no weight, it has wings or a developer's flight, or something lifts it. It goes where its wish
    /// points, up and down too, meets what is at its height, and gets to another level through a tile without a floor (<see cref="WalkTile.Through"/>).
    /// </summary>
    public static bool Flies(in MotionState state, in MotionParams parameters)
        => state.Driver == MotionDriver.ZeroG || parameters.NoClip || parameters.Floats || state.Flow.Lifts;

    /// <summary>
    /// One tick of one capsule. In order:
    /// <list type="number">
    /// <item><description>a running <see cref="MotionState.Slide"/> moves the capsule a share toward its target and ends the step (the input is ignored);</description></item>
    /// <item><description>a capsule that nothing carries goes on as it went, whatever it wants, and falls (<see cref="Gravity"/>);</description></item>
    /// <item><description>otherwise, when <see cref="MotionParams.CanMove"/>, the wish vector (<see cref="MotionInput.MoveX"/>, <see cref="MotionInput.MoveY"/>, length clamped to 127) scaled to <see cref="MotionParams.TilesPerTick"/> is taken in pieces, each pushed out of the boxes and the standing capsules it ran into, which slides the capsule along them (<see cref="MotionDriver.Prone"/> skips capsules);</description></item>
    /// <item><description>the yaw becomes the input's; the position is quantized (<see cref="MotionMath.Quantize"/>).</description></item>
    /// </list>
    /// Every tile border the centre crossed is a <see cref="MotionEventKind.Crossed"/> event in crossing order; a press into
    /// a box whose timer ran out a <see cref="MotionEventKind.Pressing"/>; a touch of a standing capsule a
    /// <see cref="MotionEventKind.Contact"/>. <paramref name="events"/> may be null (the predictor needs none). Same
    /// inputs, same result, bit for bit (the determinism rule of MotionTypes.cs).
    /// <para>
    /// The details the bodies fix (docs/ai/specs/locomotion.md section 2): the yaw is taken from the input in every step, a
    /// slide included (looking is not moving); a slide raises no event (tg already moved the mob, the capsule only plays
    /// it); the push-out from capsules runs whenever the capsule may move, with or without a wish; the events come as the
    /// crossings in path order (an exact corner north/south first), then the presses (north/south first), then the
    /// contacts (in id order). <see cref="MotionDriver.Thrown"/> moves nothing here. This
    /// overload excludes no capsule itself: the view leaves the mover out (a client's replica view), or the caller uses
    /// the overload with the mover's id (the server's view of every registered capsule).
    /// </para>
    /// </summary>
    public static void Step(ref MotionState state, in MotionInput input, in MotionParams parameters, ICollisionView view, MotionEvents events)
        => Step(ref state, in input, in parameters, view, events, 0);

    /// <summary>
    /// <see cref="Step(ref MotionState, in MotionInput, in MotionParams, ICollisionView, MotionEvents)"/> for the capsule of
    /// mob <paramref name="selfId"/>, which <see cref="ICollisionView.GatherCapsules"/> is asked to leave out (0: none; the
    /// server's bridge passes the mob's <c>dm_id</c>).
    /// </summary>
    public static void Step(ref MotionState state, in MotionInput input, in MotionParams parameters, ICollisionView view, MotionEvents events, long selfId)
    {
        if (parameters.Stagger != 0 && state.Driver == MotionDriver.Grounded && (input.MoveX != 0 || input.MoveY != 0))
        {
            MotionInput unsteady = Staggered(in input, parameters.Stagger);
            StepSteady(ref state, in unsteady, in parameters, view, events, selfId);
            return;
        }
        StepSteady(ref state, in input, in parameters, view, events, selfId);
    }

    // A sine of a phase of 1024 to the turn, in 65536ths, by a parabola to each half (integers only: the determinism rule).
    private static int Wave(uint phase)
    {
        int half = (int)(phase & 511);
        int value = half * (512 - half); // 0 to 65536
        return (phase & 512) == 0 ? value : -value;
    }

    /// <summary>
    /// DV1436: the frame an unsteady mob walks by: the wish of <paramref name="input"/> swung to either side (up to about 35 degrees at
    /// <paramref name="stagger"/> 255) and slowed (down to about half) in slow waves of the frame's number, so the walk weaves and
    /// drags; the facing is the frame's. The frame's number is the wave's clock, so the server's step and the client's prediction of
    /// the same frame agree.
    /// </summary>
    public static MotionInput Staggered(in MotionInput input, byte stagger)
    {
        if (stagger == 0 || (input.MoveX == 0 && input.MoveY == 0))
            return input;
        uint seq = input.Seq;
        long swing = ((long)Wave(seq * 7) * 5 + (long)Wave(seq * 18 + 300) * 3) / 8; // 65536ths: about 7 and 3 seconds a turn
        long side = swing * stagger * 179 / 255 / 256; // the sideways share of the wish, 65536ths (0.7 at the most)
        long x = input.MoveX * 65536L - input.MoveY * side;
        long y = input.MoveY * 65536L + input.MoveX * side;
        long drag = 65536L - (65536L + Wave(seq * 11 + 500)) / 2 * stagger * 115 / 255 / 256; // the speed's share, 65536ths (0.55 to 1)
        x = x / 65536 * drag / 65536;
        y = y / 65536 * drag / 65536;
        long longest = Math.Max(Math.Abs(x), Math.Abs(y));
        if (longest > MotionInput.MaxMove)
        {
            x = x * MotionInput.MaxMove / longest;
            y = y * MotionInput.MaxMove / longest;
        }
        if (x == 0 && y == 0)
            x = input.MoveX > 0 ? 1 : input.MoveX < 0 ? -1 : 0; // a wish is never slowed to none
        if (x == 0 && y == 0)
            y = input.MoveY > 0 ? 1 : -1;
        return input with { MoveX = (sbyte)x, MoveY = (sbyte)y };
    }

    private static void StepSteady(ref MotionState state, in MotionInput input, in MotionParams parameters, ICollisionView view, MotionEvents events, long selfId)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (state.PressTimer > 0)
            state.PressTimer--;
        state.Yaw = input.Yaw;
        bool flies = Flies(in state, in parameters);
        if (events != null)
            events.Flies = flies;
        Flow flow = state.Flow;
        state.Flow = flow.Next(); // (whatever else moves the body)
        if (state.Slide.Active)
        {
            state.Stop();
            AdvanceSlide(ref state, view, in parameters);
            return;
        }
        if (state.Driver == MotionDriver.Thrown)
        {
            state.Stop();
            return; // Thrown (M4a) is reserved: tg's tile steps move those mobs, the bridge follows loc
        }

        int radius = RadiusAt(view, in state, in parameters);
        int x0 = state.X;
        int y0 = state.Y;
        int z = state.Z;
        if (!flies)
            state.VelH = Math.Min(state.VelH, 0); // (whose wings are gone does not go on up)
        var body = new Body(in state, in parameters, view, radius, stackalloc Obstacle[RoomForObstacles]);
        bool air = body.Air;
        int height0 = body.Height;

        // DV263: only a walking or a winged capsule with a ramp keeps a velocity, and one in the air; a slide, a throw, zero gravity and a stop drop it.
        bool walking = !air && (state.Driver == MotionDriver.Grounded || state.Driver == MotionDriver.Prone);
        bool lifted = flies && walking && !parameters.NoClip && !parameters.Floats; // it hangs in what carries it, with nothing to push off
        bool ramped = walking && !lifted && parameters.Feel.Ramps && parameters.CanMove;
        if (!ramped && !air)
            state.Stop();

        // The wish vector: its length clamped to MotionInput.MaxMove, scaled to the speed, quantized.
        int wishX = 0, wishY = 0, wishZ = 0;
        if (air)
            (wishX, wishY) = ((state.VelX + 128) >> 8, (state.VelY + 128) >> 8);
        else if (ramped)
            Ramp(ref state, in input, in parameters, flies, out wishX, out wishY, out wishZ);
        else if (parameters.CanMove && !lifted)
            Wish(in input, walking && !flies ? parameters.Feel : default, parameters.TilesPerTick, flies, out wishX, out wishY, out wishZ);
        // DV69: a weightless capsule that no key moves goes on at tg's drift; DV357: the wind and a pull take the drift's place while they last, but come on top of a jet's (DV2046).
        (int flowX, int flowY, int flowZ) = parameters.NoClip ? (0, 0, 0) : flow.StepOf();
        if (!flies)
            flowZ = 0;
        bool flows = flowX != 0 || flowY != 0 || flowZ != 0, jet = parameters.Jet.Thrust > 0, blown = flow.Active && !jet;
        bool drifting = state.Driver == MotionDriver.ZeroG && wishX == 0 && wishY == 0 && wishZ == 0
            && (blown ? flows : parameters.DriftX != 0 || parameters.DriftY != 0 || parameters.DriftZ != 0);
        (int X, int Y) wanted = air ? default : (wishX, wishY);
        if (drifting)
        {
            if (!blown)
                (wishX, wishY, wishZ) = (Whole(parameters.DriftX, ref state.Fraction.X), Whole(parameters.DriftY, ref state.Fraction.Y), Whole(parameters.DriftZ, ref state.Fraction.Z));
            wanted = blown ? default : (wishX, wishY);
            if (events != null)
                (events.Drifting, events.Flows) = (!jet, blown);
        }
        else
        {
            state.Fraction = default;
        }
        // DV347: a running belt under the centre carries a walking capsule along it, keys or not.
        bool belted = walking && Belt(in state, in input, in parameters, ref wishX, ref wishY);
        // DV357: the wind and a gravity pull carry it too; its own wish is added, so it can lean against a weaker one.
        if (flows)
        {
            wishX += flowX;
            wishY += flowY;
            wishZ += flowZ;
            belted = true;
        }
        // What is dragged or pushed goes where it is taken, unless it falls.
        bool cargo = parameters.Cargo.Id != 0, taken = !air && parameters.Haul != default;
        short slip = taken ? parameters.Haul.Slip : cargo && flows && !air ? PushSlip : (short)0;
        if (taken)
        {
            wishX += parameters.Haul.X;
            wishY += parameters.Haul.Y;
            wishZ += flies ? parameters.Haul.Z : 0;
            belted = true;
        }
        if (cargo && belted && !air)
            wanted = (wishX, wishY); // (it drives what it can push before it)
        // DV1710, DV2013: a stumble or a shove pushes it, keys or not; its own wish is added, so it can lean against it. A shove takes one who cannot move along too, and one it
        // brought over an edge.
        if (state.Lurch.Active)
        {
            if (state.Lurch.Shoves ? walking || air : walking && parameters.CanMove)
            {
                (int lx, int ly) = state.Lurch.StepOf();
                wishX += lx;
                wishY += ly;
                belted = true;
                if (!air)
                    wanted = (wanted.X + lx, wanted.Y + ly); // (it is driven into a loose thing as it would walk into one)
            }
            state.Lurch = state.Lurch.Next();
        }

        // Under a ceiling it came to from the side, off the middle of a flight of stairs, or that was laid over its head, one who flies sinks until it fits.
        int over = flies && !parameters.NoClip && !body.OnFlight ? height0 + body.Crown - view.LevelHeight : 0;
        if (over > 0 && !view.ShapeAt(MotionMath.TileOf(x0), MotionMath.TileOf(y0), z + 1).Through)
            wishZ = Math.Min(wishZ, -Math.Min(over, SlideOff));

        // The standing capsules near the whole path (a prone capsule takes no part, D51), gathered once. The dev noclip (tg's INCORPOREAL_MOVE_BASIC) meets nothing but
        // the map's edge.
        List<CapsuleObstacle> others = null;
        int furthest = Math.Abs(wishX) + Math.Abs(wishY) + Math.Abs(wishZ), overlap = 0;
        if ((parameters.CanMove || drifting || belted || air) && (state.Driver == MotionDriver.Grounded || state.Driver == MotionDriver.ZeroG) && !parameters.NoClip && !parameters.Cargo.Light)
        {
            others = new List<CapsuleObstacle>();
            int range = furthest + 2 * radius + MaxOtherRadiusSubunits + 2 + body.Wide;
            view.GatherCapsules(x0, y0, z, range, selfId, others);
            LadderBody.Gather(view, MotionMath.TileOf(x0), MotionMath.TileOf(y0), z, others); // DV397: a ladder's rails
            if (flies && height0 + body.Crown + Math.Max(wishZ, 0) + furthest > view.LevelHeight)
                GatherBodies(view, x0, y0, z + 1, view.LevelHeight, range, selfId, others);
            if (flies && height0 + wishZ < 0)
                GatherBodies(view, x0, y0, z - 1, -view.LevelHeight, range, selfId, others);
            if (parameters.Haul.By != 0)
            {
                long by = parameters.Haul.By;
                others.RemoveAll(other => other.Id == by);
            }
            foreach (CapsuleObstacle other in others)
            {
                Obstacle one = BodyOf(in other, radius, view.LevelHeight, flies);
                body.Widen(ref one);
                if (one.Distance2(x0, y0) < (long)one.Keep * one.Keep && body.Meets(in one))
                    overlap = Math.Max(overlap, one.Keep);
            }
        }

        // A drift and a ramped capsule press the way they move (DV263: a capsule still coasting after its keys went up presses ahead).
        bool byMotion = drifting || ramped || belted;
        (int pressX, int pressY) = byMotion ? (wishX, wishY) : (input.MoveX, input.MoveY);
        Span<int> stopped = stackalloc int[4];
        int stops = 0;
        List<long> contacts = null;
        int level = 0; // how many levels over the one it started on its feet are
        if (wishX != 0 || wishY != 0 || wishZ != 0 || overlap > 0 || air)
        {
            int longest = body.Gather(furthest + overlap + slip, wishZ);
            if (others != null)
                foreach (CapsuleObstacle other in others)
                    body.Add(BodyOf(in other, radius, view.LevelHeight, flies), ref longest);
            int pieces = Math.Max(1, Math.Max((furthest + longest - 1) / longest, (Math.Abs(wishZ) + LongestRise - 1) / LongestRise)); // (furthest: at least as long as the way)
            for (int piece = 1; piece <= pieces; piece++)
            {
                int dx = wishX * piece / pieces - wishX * (piece - 1) / pieces;
                int dy = wishY * piece / pieces - wishY * (piece - 1) / pieces;
                body.Ease(piece, pieces);
                if (flies)
                {
                    body.Rise(wishZ * piece / pieces - wishZ * (piece - 1) / pieces, ref dx, ref dy);
                    AddLevel(in body, view.LevelHeight, ref level, events);
                }
                (int fromX, int fromY) = (body.X, body.Y);
                bool went = body.Go(dx, dy, stopped, out stops);
                for (bool part = went; !part && (dx != 0 || dy != 0); part = body.Go(dx, dy, stopped, out _)) // into a gap too narrow: as far as it gets
                    (dx, dy) = (dx / 2, dy / 2);
                if (events != null)
                {
                    AddCrossings(fromX, fromY, body.X, body.Y, events);
                    foreach (ref readonly Obstacle other in body.Near)
                        if (other.Body > 0 && (long)dx * (other.West - fromX) + (long)dy * (other.South - fromY) > 0 && body.Meets(in other)
                            && other.Distance2(body.X, body.Y) < (other.Keep + 2L) * (other.Keep + 2L) && (contacts == null || !contacts.Contains(other.Body)))
                            (contacts ??= new List<long>()).Add(other.Body);
                }
                if (flies)
                    AddLevel(in body, view.LevelHeight, ref level, events); // (up a flight of stairs)
                if (!went)
                    break; // (nor would the next piece)
            }
        }
        contacts?.Sort(); // id order, whatever the piece that found it
        bool slipped = cargo && slip > 0 && stops > 0 && SlipPast(x0, y0, ref body, wishX, wishY, slip, events);
        if (!slipped && flies && stops > 0 && (slip > 0 || flows))
        {
            slipped = slip > 0 ? SlipOver(x0, y0, ref body, wishX, wishY) : SlipOver(x0, y0, ref body, flowX, flowY); // (a body by what blows it, not by its own way)
            AddLevel(in body, view.LevelHeight, ref level, events);
        }

        // DV263: a capsule that wanted to move and did not (a wall or a body ahead) has stopped; a slide along a wall keeps its speed.
        // DV347: not a rider a belt pins to a wall: stopped each tick, its own speed would never grow past the belt's and it could not walk off.
        bool still = body.X == x0 && body.Y == y0 && (!flies || body.Height == height0);
        if ((ramped && !belted || air) && still && (wishX != 0 || wishY != 0 || wishZ != 0))
            state.Stop();

        if (flows && !slipped)
            state.Flow = state.Flow.Stopped(flowX * wishX > 0 && body.X == x0, flowY * wishY > 0 && body.Y == y0, flowZ * wishZ > 0 && body.Height == height0); // (not when he runs into something against it)

        int presses = body.Air || level != 0 ? 0 : Pressed(body.X, body.Y, body.Near, stopped[..stops], pressX, pressY);
        if (!cargo && presses == 1 || presses > 1 && IsGate(in body.Near[stopped[0]]) && IsGate(in body.Near[stopped[1]])) // (between two open doors: into the one it is deeper at)
            CentreOnDoor(x0, y0, ref body, stopped[0], pressX, pressY, Math.Max(Math.Abs(wishX), Math.Abs(wishY)), events);
        (state.X, state.Y, state.Z, state.Height) = (body.X, body.Y, z + level, body.Height - level * view.LevelHeight);
        if (taken && body.Air)
            (state.VelX, state.VelY) = (wishX * MotionMath.SubunitsPerTile, wishY * MotionMath.SubunitsPerTile); // (over an edge it goes on as fast as it was taken there)
        if (body.Air)
            body.Fall(ref state);
        else if (!flies || !ramped || still)
            state.VelH = lifted ? -1 : 0; // (what lifts it off its feet lets it fall)
        if (events != null)
        {
            events.Wanted = wanted;
            foreach (int i in stopped[..presses])
                if (body.Near[i] is { Loose: not 0 } loose)
                    events.Add(new MotionEvent(MotionEventKind.Shoving, state.TileX, state.TileY, loose.TileX, loose.TileY, DirTo(in loose, state.X, state.Y, pressX, pressY), loose.Loose, loose.Thing));
        }
        AddPresses(ref state, body.Near, stopped[..presses], pressX, pressY, cargo || taken ? null : parameters.MoveDelayTicks, events);
        if (contacts != null)
        {
            foreach (long id in contacts)
                events.Add(new MotionEvent(MotionEventKind.Contact, 0, 0, 0, 0, MotionDir.None, id));
        }
    }

    // The whole subunits of a tick's drift, with the part of one that the ticks before it left.
    private static int Whole(int drift, ref sbyte fraction)
    {
        int way = drift + fraction, whole = (way + Flow.Unit / 2) >> 4; // (the unit is 1/2^4)
        fraction = (sbyte)(way - whole * Flow.Unit);
        return whole;
    }

    // Another body near the way: a circle around its middle, as high as that body; a ladder's rails go up to the level above.
    private static Obstacle BodyOf(in CapsuleObstacle other, int radius, int level, bool flies) => new()
    {
        West = other.X, East = other.X, South = other.Y, North = other.Y, Keep = radius + RadiusSubunits(other.Radius), Body = other.Id,
        Bottom = other.Height, Top = other.Height + (other.Id == LadderBody.Id ? level : other.Tall) + (flies ? 0 : StepUp), // (nobody steps onto a head)
    };

    // The bodies of the level above or below, with their heights over the floor of the one that asks.
    private static void GatherBodies(ICollisionView view, int x, int y, int z, int lift, int range, long self, List<CapsuleObstacle> into)
    {
        int first = into.Count;
        view.GatherCapsules(x, y, z, range, self, into);
        for (int i = first; i < into.Count; i++)
            into[i] = into[i] with { Height = into[i].Height + lift };
    }

    // The feet of one who flies came to another level.
    private static void AddLevel(in Body body, int height, ref int level, MotionEvents events)
    {
        int now = body.Height >= height ? 1 : body.Height < 0 ? -1 : 0;
        if (now == level)
            return;
        (int x, int y) = (MotionMath.TileOf(body.X), MotionMath.TileOf(body.Y));
        events?.Add(new MotionEvent(MotionEventKind.Level, x, y, x, y, now > level ? MotionDir.Up : MotionDir.Down, 0));
        level = now;
    }

    /// <summary>
    /// DEVIATION(DV535): whether a step whose press pushed what it pressed (tg's PushAM) is taken again with that thing gone from its way
    /// (<see cref="StepAgain"/>), so the press costs the walker no time: a walking capsule's is, as the server's bridge and the predictor both decide.
    /// </summary>
    public static bool WalksOnAfterPush(in MotionState state, MotionEvents events) => state.Driver == MotionDriver.Grounded && events is { Drifting: false };

    /// <summary>
    /// DV535: the step from <paramref name="before"/> taken again, its press already made: the press timer the first step set is kept (no
    /// second press), the rest as <see cref="Step(ref MotionState, in MotionInput, in MotionParams, ICollisionView, MotionEvents, long)"/>
    /// through the view that now has the pushed thing gone. Its events are added to <paramref name="events"/>, the crossings from where the first step ended on: those up
    /// to there are made.
    /// </summary>
    public static void StepAgain(ref MotionState state, in MotionState before, in MotionInput input, in MotionParams parameters, ICollisionView view, MotionEvents events, long selfId = 0)
    {
        (int x, int y, short timer) = (state.X, state.Y, state.PressTimer);
        state = before;
        state.PressTimer = (short)(timer + 1); // the step counts it down first
        var again = new MotionEvents();
        Step(ref state, in input, in parameters, view, again, selfId);
        AddCrossings(x, y, state.X, state.Y, events);
        for (int i = 0; i < again.Count; i++)
            if (again[i].Kind != MotionEventKind.Crossed)
                events.Add(again[i]);
    }

    /// <summary>
    /// Puts the capsule back inside the tile (x, y): the bridge's answer to a refused <c>Move</c> (a stale grid, a
    /// <c>PRE_MOVE</c> veto), so the invariant holds (the centre's tile equals <c>loc</c>). The centre moves to the nearest
    /// point of the tile, kept off its border by the radius where the tile allows it. A running slide ends.
    /// </summary>
    public static void ClampToTile(ref MotionState state, int x, int y, float radius)
    {
        int r = Math.Min(RadiusSubunits(radius), Half - 1);
        int cx = x * MotionMath.SubunitsPerTile;
        int cy = y * MotionMath.SubunitsPerTile;
        state.X = Math.Clamp(state.X, cx - Half + r, cx + Half - 1 - r);
        state.Y = Math.Clamp(state.Y, cy - Half + r, cy + Half - 1 - r);
        state.Slide = default;
        state.Lurch = default;
        state.Stop(); // DV263
    }

    /// <summary>Holds a body on level <paramref name="z"/>, where tg kept its mob though the body flew to the next one: at the edge it went over.</summary>
    /// <param name="height">How high a level is (<see cref="ICollisionView.LevelHeight"/>).</param>
    public static void HoldOnLevel(ref MotionState state, int z, int height)
        => (state.Height, state.VelH, state.Z) = (state.Z > z ? height - 1 : 0, 0, z);

    /// <summary>
    /// The displacement a tg-made move of the mob starts (scope 2a "moved by others"): a neighbouring tile on the same level
    /// starts a <see cref="Slide"/> from where the centre is to the new tile's centre over <paramref name="glideTicks"/>
    /// ticks (tg's glide time for that move: a shove slides the full tile, D105). A neighbour is a cardinal one or a
    /// diagonal one: tg's diagonal <c>Move</c> (a diagonal shove under DV17) is two cardinal steps in one call, which the
    /// bridge sees as one displacement. Anything else (a teleport, <c>forceMove</c> into a farther tile, another level, a
    /// glide time of 0) snaps the centre to the new tile's centre with no slide, and the feet to what one stands on there
    /// (<see cref="RestHeight"/>); the same tile changes nothing.
    /// </summary>
    /// <param name="parameters">The body's, for what it stands on.</param>
    /// <param name="reach">
    /// The furthest move that slides, in tiles (Chebyshev, counted from the tile the capsule is at or sliding to), over <paramref name="glideTicks"/> per tile. M4c slice 7: a
    /// weightless capsule (<see cref="MotionDriver.ZeroG"/>) can be moved twice in one tick by tg (a client/Move step and the drift's first
    /// step, a drift that steps on the tick it starts), which BYOND glides from where the mob is drawn; the bridge passes 2 for it.
    /// </param>
    /// <param name="falls">Whether a move to the level below is a fall: the body is there at once by its tile, and comes down from the level above by itself.</param>
    public static void Displace(ref MotionState state, int toX, int toY, int toZ, ushort glideTicks, ICollisionView view, in MotionParams parameters, int reach = 1, bool falls = false)
    {
        ArgumentNullException.ThrowIfNull(view);
        int tx = toX * MotionMath.SubunitsPerTile;
        int ty = toY * MotionMath.SubunitsPerTile;
        int fromX = state.Slide.Active ? MotionMath.TileOf(state.Slide.TargetX) : state.TileX;
        int fromY = state.Slide.Active ? MotionMath.TileOf(state.Slide.TargetY) : state.TileY;
        if (toZ == state.Z && toX == fromX && toY == fromY && !falls)
            return;
        int tiles = Math.Max(Math.Abs(toX - fromX), Math.Abs(toY - fromY));
        // DEVIATION(DV370): a move to another level onto the tile under, over or beside the capsule (tg's stairs, a fall, a ladder) keeps
        // where on the tile it stands, brought into the new tile, and its speed: the climb up the stairs' flight goes on where the level
        // above begins, a fall drops straight down, and the client's guess of them (ChangeLevel) matches. A ladder or a lift puts it onto the floor there
        if (toZ != state.Z && tiles <= 1)
        {
            int way = toZ - state.Z;
            bool goesOn = way == 1 ? 2 * state.Height > view.LevelHeight : way == -1 && falls;
            ToLevel(ref state, toX, toY, way, view);
            if (!goesOn)
                (state.Height, state.VelH, state.Lurch) = (RestHeight(view, state.X, state.Y, toZ, in parameters, state.Posture == Posture.Lying), 0, default);
            return;
        }
        state.Lurch = default; // tg moved the mob: its stumble, or the shove it was in, ends
        state.Stop(); // DV263: tg moved the mob; its own speed starts over
        state.VelH = 0;
        bool near = toZ == state.Z && tiles <= Math.Max(1, reach);
        if (near && glideTicks > 0 && !falls)
        {
            state.Slide = new Slide(tx, ty, (ushort)Math.Min(ushort.MaxValue, glideTicks * tiles));
            return;
        }
        state.X = tx;
        state.Y = ty;
        state.Z = toZ;
        state.Slide = default;
        state.Flow = default;
        state.Height = falls ? view.LevelHeight : RestHeight(view, tx, ty, toZ, in parameters, state.Posture == Posture.Lying); // (put over a hole, it falls from the level above)
    }

    /// <summary>
    /// DEVIATION(DV403): a tram's step carries the capsule by whole tiles, keeping where on the tile it stands, its speed and a slide it is in
    /// (moved with it): the server's bridge when tg's group_move moves the mob, the own predictor on the same tick (<see cref="TramRide.CarriesAt"/>).
    /// </summary>
    public static void Carry(ref MotionState state, int dx, int dy)
    {
        state.X += dx * MotionMath.SubunitsPerTile;
        state.Y += dy * MotionMath.SubunitsPerTile;
        if (state.Slide.Active)
            state.Slide = state.Slide with { TargetX = state.Slide.TargetX + dx * MotionMath.SubunitsPerTile, TargetY = state.Slide.TargetY + dy * MotionMath.SubunitsPerTile };
    }

    // ---- internals ----

    // Half a tile in subunits: a tile x covers [256x - Half, 256x + Half).
    private const int Half = MotionMath.SubunitsPerTile / 2;

    // The largest radius of another capsule the gather range allows for (a tile; capsules are 0.175 in M2).
    private const int MaxOtherRadiusSubunits = MotionMath.SubunitsPerTile;

    /// <summary>A radius in tiles as whole subunits (0.175 tile is 45), at least 0.</summary>
    internal static int RadiusSubunits(float radius) => Math.Max(0, MotionMath.Quantize(radius));

    // DEVIATION(DV347): tg's convey loop moves what lies on a running belt a tile per its delay; a capsule rides it instead at that speed,
    // added to its own wish. With no key held the belt also draws the centre toward its middle line at up to half its speed, so a corner
    // turns the rider onto the next belt's line (a key held across a belt is not held back). True when a belt carries it this tick.
    private static bool Belt(in MotionState state, in MotionInput input, in MotionParams parameters, ref int wishX, ref int wishY)
    {
        byte dir = parameters.Belt.DirAt(state.TileX, state.TileY);
        if (dir == MotionDir.None)
            return false;
        int speed = parameters.Belt.Speed;
        int pull = input.MoveX == 0 && input.MoveY == 0 ? speed / 2 : 0;
        int toLineX = Math.Clamp(state.TileX * MotionMath.SubunitsPerTile - state.X, -pull, pull);
        int toLineY = Math.Clamp(state.TileY * MotionMath.SubunitsPerTile - state.Y, -pull, pull);
        switch (dir)
        {
            case MotionDir.North:
                wishY += speed;
                wishX += toLineX;
                break;
            case MotionDir.South:
                wishY -= speed;
                wishX += toLineX;
                break;
            case MotionDir.East:
                wishX += speed;
                wishY += toLineY;
                break;
            case MotionDir.West:
                wishX -= speed;
                wishY += toLineY;
                break;
            default:
                return false;
        }
        return true;
    }

    /// <summary>
    /// One tick of <paramref name="state"/>'s slide (a capsule nobody steps, as a parked vehicle, glides on by this). Its feet go evenly to where they stand at the end of it:
    /// up onto the table one climbs, down from the one that a shove takes one off.
    /// </summary>
    public static void AdvanceSlide(ref MotionState state, ICollisionView view, in MotionParams parameters)
    {
        Slide slide = state.Slide;
        int left = slide.TicksLeft;
        state.X += (slide.TargetX - state.X) / left; // an equal share of what is left; the last tick lands on the target
        state.Y += (slide.TargetY - state.Y) / left;
        if (!Flies(in state, in parameters))
            state.Height += (RestHeight(view, slide.TargetX, slide.TargetY, state.Z, in parameters, state.Posture == Posture.Lying) - state.Height) / left;
        state.VelH = 0;
        left--;
        state.Slide = left > 0 ? new Slide(slide.TargetX, slide.TargetY, (ushort)left) : default;
        if (left == 0)
        {
            state.X = slide.TargetX;
            state.Y = slide.TargetY;
        }
    }

    // The wish vector in subunits for this tick: its length clamped to MaxMove, slowed by the feel's direction (DV263), times tilesPerTick / MaxMove.
    internal static void Wish(in MotionInput input, in MoveFeel feel, float tilesPerTick, bool flies, out int wishX, out int wishY, out int wishZ)
    {
        (wishX, wishY, wishZ) = (0, 0, 0);
        if (!WishTiles(in input, in feel, tilesPerTick, flies, out float tx, out float ty, out float tz))
            return;
        wishX = MotionMath.Quantize(tx);
        wishY = MotionMath.Quantize(ty);
        wishZ = MotionMath.Quantize(tz);
    }

    // The wish in tiles a tick as floats; false when there is none. Only one who flies has a part up, and is as fast in every direction.
    private static bool WishTiles(in MotionInput input, in MoveFeel feel, float tilesPerTick, bool flies, out float tx, out float ty, out float tz)
    {
        (tx, ty, tz) = (0f, 0f, 0f);
        int moveZ = flies ? input.MoveZ : 0;
        if ((input.MoveX == 0 && input.MoveY == 0 && moveZ == 0) || !(tilesPerTick > 0f))
            return false;
        float mx = input.MoveX;
        float my = input.MoveY;
        float mz = moveZ;
        float lengthSquared = mx * mx + my * my + mz * mz;
        const float max = MotionInput.MaxMove;
        if (lengthSquared > max * max)
        {
            float length = MathF.Sqrt(lengthSquared);
            mx = mx * max / length;
            my = my * max / length;
            mz = mz * max / length;
        }
        if (feel.Directional && !flies)
        {
            // DEVIATION(DV263): the part along the view's back and the part to its side are slowed (tg's speed is the same every way).
            (float fx, float fy) = MotionMath.Facing(input.Yaw);
            float along = mx * fx + my * fy;
            float side = mx * fy - my * fx; // the right of (fx, fy) is (fy, -fx)
            if (along < 0f)
                along *= 1f - feel.BackSlow;
            side *= 1f - feel.StrafeSlow;
            mx = along * fx + side * fy;
            my = along * fy - side * fx;
        }
        float scale = tilesPerTick / max;
        tx = mx * scale;
        ty = my * scale;
        tz = mz * scale;
        return true;
    }

    // DV263: one tick of the walking capsule's velocity toward the wish, then the step it moves (subunits). Integers on the state, floats
    // only through + - * / sqrt and quantized at once (the determinism rule). Within a quarter turn the velocity takes the wish's
    // direction at once and only its speed ramps (a turn of the view while running does not drift); a wish more than a quarter turn
    // away, or none, brakes the velocity toward it at the decel rate.
    private static void Ramp(ref MotionState state, in MotionInput input, in MotionParams parameters, bool flies, out int stepX, out int stepY, out int stepZ)
    {
        int tvx = 0, tvy = 0, tvz = 0;
        if (WishTiles(in input, parameters.Feel, parameters.TilesPerTick, flies, out float tx, out float ty, out float tz))
        {
            tvx = QuantizeVelocity(tx);
            tvy = QuantizeVelocity(ty);
            tvz = QuantizeVelocity(tz);
        }
        long full = Math.Max(1, QuantizeVelocity(parameters.TilesPerTick));
        // rounded up, so full speed is reached (and lost) in exactly the feel's ticks
        long accel = parameters.Feel.AccelTicks > 0 ? (full + parameters.Feel.AccelTicks - 1) / parameters.Feel.AccelTicks : Instant;
        long decel = parameters.Feel.DecelTicks > 0 ? (full + parameters.Feel.DecelTicks - 1) / parameters.Feel.DecelTicks : Instant;
        long vx = state.VelX, vy = state.VelY, vz = flies ? state.VelH : 0;
        long dot = vx * tvx + vy * tvy + vz * tvz;
        if ((tvx != 0 || tvy != 0 || tvz != 0) && (vx != 0 || vy != 0 || vz != 0) && dot >= 0)
        {
            float speed = MathF.Sqrt((float)(vx * vx + vy * vy + vz * vz));
            float target = MathF.Sqrt((float)((long)tvx * tvx + (long)tvy * tvy + (long)tvz * tvz));
            float next = speed < target ? MathF.Min(target, speed + accel) : MathF.Max(target, speed - decel);
            if (next == target)
                (vx, vy, vz) = (tvx, tvy, tvz);
            else
                (vx, vy, vz) = (RoundVelocity(tvx * next / target), RoundVelocity(tvy * next / target), RoundVelocity(tvz * next / target));
        }
        else
        {
            long rate = (tvx == 0 && tvy == 0 && tvz == 0) || dot < 0 ? decel : accel;
            long dx = tvx - vx, dy = tvy - vy, dz = tvz - vz;
            long d2 = dx * dx + dy * dy + dz * dz;
            if (d2 <= rate * rate)
                (vx, vy, vz) = (tvx, tvy, tvz);
            else
            {
                float d = MathF.Sqrt(d2);
                vx += RoundVelocity(dx * (rate / d));
                vy += RoundVelocity(dy * (rate / d));
                vz += RoundVelocity(dz * (rate / d));
            }
        }
        (state.VelX, state.VelY) = ((int)vx, (int)vy);
        if (flies)
            state.VelH = (int)vz;
        // a subunit is 256 velocity units: round halves up, as Quantize does
        stepX = (int)((vx + 128) >> 8);
        stepY = (int)((vy + 128) >> 8);
        stepZ = (int)((vz + 128) >> 8);
    }

    // Tiles a tick as velocity units (1/65536 tile a tick), halves up.
    private static int QuantizeVelocity(float tilesPerTick) => RoundVelocity(tilesPerTick * MotionMath.VelocityPerTile);

    private static int RoundVelocity(float units) => (int)MathF.Floor(units + 0.5f);

    // A ramp of 0 ticks: more than any change of velocity in a tick (its square still fits a long).
    private const long Instant = 1L << 30;

    // One timer serves every side: a press whose timer ran out raises an event per pressed thing (north/south first) and resets the timer to tg's move delay. Without
    // an event buffer (the predictor) the timer runs all the same.
    private static void AddPresses(ref MotionState state, ReadOnlySpan<Obstacle> near, Span<int> pressed, int wishX, int wishY, short? moveDelayTicks, MotionEvents events)
    {
        int answers = 0;
        foreach (int i in pressed)
            if (!IsGate(in near[i]))
                pressed[answers++] = i;
        pressed = pressed[..answers];
        if (answers == 0 || state.PressTimer > 0 && moveDelayTicks != null)
            return;
        if (events != null)
            foreach (byte dir in PressOrder)
                foreach (int i in pressed)
                {
                    ref readonly Obstacle one = ref near[i];
                    if (DirTo(in one, state.X, state.Y, wishX, wishY) == dir)
                        events.Add(new MotionEvent(MotionEventKind.Pressing, state.TileX, state.TileY, one.TileX, one.TileY, dir, one.Loose, one.Thing));
                }
        if (moveDelayTicks is { } delay)
            state.PressTimer = Math.Max((short)1, delay);
    }

    private static bool IsGate(in Obstacle one) => (one.Kind & (BoxKind.GateNorthSouth | BoxKind.GateEastWest)) != 0;

    // DEVIATION(DV915): a capsule pressing a door does not slide along it while it opens: across the way through it moves from where it started toward the middle of the
    // door's tile, at most `speed` a tick. tg's mob stands on the tile before the door, so it walks straight in once the door opens. The frame of an open one draws it in
    // the same way, so nobody is held up by the post between two doors of a corridor.
    private static void CentreOnDoor(int x0, int y0, ref Body body, int pressed, int wishX, int wishY, int speed, MotionEvents events)
    {
        Obstacle door = body.Near[pressed];
        bool northSouth = DirTo(in door, body.X, body.Y, wishX, wishY) is MotionDir.North or MotionDir.South;
        if ((door.Kind & (BoxKind.Door | (northSouth ? BoxKind.GateNorthSouth : BoxKind.GateEastWest))) == 0)
            return;
        int from = northSouth ? x0 : y0, now = northSouth ? body.X : body.Y, middle = (northSouth ? door.TileX : door.TileY) * MotionMath.SubunitsPerTile;
        int left = from + Math.Clamp(middle - from, -speed, speed) - now;
        Span<int> stopped = [];
        while (left != 0)
        {
            int part = Math.Clamp(left, -Math.Max(1, door.Keep / 2), Math.Max(1, door.Keep / 2));
            (int fromX, int fromY) = (body.X, body.Y);
            if (!body.Go(northSouth ? part : 0, northSouth ? 0 : part, stopped, out _))
                return;
            if (events != null)
                AddCrossings(fromX, fromY, body.X, body.Y, events);
            left -= part;
        }
    }

    private static ReadOnlySpan<byte> PressOrder => new byte[] { MotionDir.North, MotionDir.South, MotionDir.East, MotionDir.West };

    // The cardinal border crossings of the centre's path from (x0, y0) to (x1, y1), in path order (an exact corner gives north/south first).
    private static void AddCrossings(int x0, int y0, int x1, int y1, MotionEvents events)
    {
        int tx0 = MotionMath.TileOf(x0);
        int ty0 = MotionMath.TileOf(y0);
        int tx1 = MotionMath.TileOf(x1);
        int ty1 = MotionMath.TileOf(y1);
        int count = Math.Abs(tx1 - tx0) + Math.Abs(ty1 - ty0);
        if (count == 0)
            return;
        Span<bool> order = count <= 16 ? stackalloc bool[count] : new bool[count]; // true: a north/south crossing
        PathOrder(x0, y0, x1, y1, tx0, ty0, tx1, ty1, order);
        int cx = tx0;
        int cy = ty0;
        int stepX = Math.Sign(tx1 - tx0);
        int stepY = Math.Sign(ty1 - ty0);
        foreach (bool northSouth in order)
        {
            int fx = cx;
            int fy = cy;
            byte dir;
            if (northSouth)
            {
                cy += stepY;
                dir = stepY > 0 ? MotionDir.North : MotionDir.South;
            }
            else
            {
                cx += stepX;
                dir = stepX > 0 ? MotionDir.East : MotionDir.West;
            }
            events.Add(new MotionEvent(MotionEventKind.Crossed, fx, fy, cx, cy, dir, 0));
        }
    }

    // Merges the x and y border crossings of the straight segment by their position along it, exactly: a crossing's
    // parameter is num / den in doubled subunits (a westward or southward crossing happens just past the line, +1).
    private static void PathOrder(int x0, int y0, int x1, int y1, int tx0, int ty0, int tx1, int ty1, Span<bool> order)
    {
        int nx = Math.Abs(tx1 - tx0);
        int ny = Math.Abs(ty1 - ty0);
        long denX = 2L * Math.Abs((long)x1 - x0);
        long denY = 2L * Math.Abs((long)y1 - y0);
        int ix = 0;
        int iy = 0;
        for (int i = 0; i < order.Length; i++)
        {
            if (ix == nx) { order[i] = true; iy++; continue; }
            if (iy == ny) { order[i] = false; ix++; continue; }
            long numX = CrossingNumerator(x0, tx0, Math.Sign(tx1 - tx0), ix);
            long numY = CrossingNumerator(y0, ty0, Math.Sign(ty1 - ty0), iy);
            // numY / denY <= numX / denX: the y crossing comes first (ties go north/south first).
            bool yFirst = numY * denX <= numX * denY;
            order[i] = yFirst;
            if (yFirst) iy++; else ix++;
        }
    }

    // The doubled distance from p0 along the axis to the i-th border crossed from tile t0 in direction step.
    private static long CrossingNumerator(int p0, int t0, int step, int i)
    {
        if (step > 0)
        {
            long line = (long)(t0 + i) * MotionMath.SubunitsPerTile + Half;
            return 2L * (line - p0);
        }
        long west = (long)(t0 - i) * MotionMath.SubunitsPerTile - Half;
        return 2L * (p0 - west) + 1;
    }
}
