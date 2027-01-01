namespace Anomaly.Core.Motion;

/// <summary>
/// DEVIATION(DV1769): how a capsule that drives a vehicle with a trailing end moves (tg's golf cart: its bed is a second tile behind the front). The
/// two ends are circles of the capsule's radius on a rigid rod of <see cref="MotionParams.TrailerLength"/>: the capsule is the front, which
/// steers toward the wish within the vehicle's turning circle, and the other end follows along the rod. <see cref="MotionState.Yaw"/> is the
/// vehicle's heading (from the trailing end to the front), not where its driver looks. A wish back over the trailing end drives backward,
/// slower and without turning round. The rod with its round ends stops at solid tiles, blocked faces and standing capsules, and slides along
/// them where it can. The server's step and the client's prediction are both this one, under the determinism rule of MotionTypes.cs.
/// </summary>
public static class TrailerMotion
{
    /// <summary>The radius of a golf cart's two ends in tiles: half the width it is drawn with, so that its sides stop where they are seen to.</summary>
    public const float EndRadius = 0.35f;

    /// <summary>The steering's largest sine: the front never goes straight across the rod, so the vehicle cannot spin on the spot.</summary>
    public const float MaxSteer = 0.95f;

    // The wish drives backward when it points more than 120 degrees away from the heading (its cosine).
    private const float BackwardFrom = -0.5f;

    // Subunits kept free around the ends, so that a rounded place still touches nothing.
    private const float Margin = 1.5f;

    // An end this deep in something at the start of a step (it was put there, or a door closed on it) may leave, but goes no deeper.
    private const float Deep = 4f;

    // The longest piece of a step solved at once, in subunits, how often a piece is pushed out of what it touches, and how exactly.
    private const float Piece = 12f;
    private const int Rounds = 12;
    private const float Close = 0.25f;

    private const float Sub = MotionMath.SubunitsPerTile;
    private const float Half = MotionMath.SubunitsPerTile / 2f;
    private const float VelocityPerSubunit = MotionMath.VelocityPerTile / MotionMath.SubunitsPerTile;

    // What the rod must keep clear of: a box (a solid tile; a line for a blocked face, a point for a capsule's centre) relative to the front
    // at the step's start, the distance it needs, and the capsule's id (0 for none).
    private readonly record struct Block(float Left, float Bottom, float Right, float Top, float Need, long Id);

    /// <summary>Where the trailing end of a vehicle is whose front stands at (<paramref name="x"/>, <paramref name="y"/>) and heads for <paramref name="yaw"/>, <paramref name="length"/> tiles behind it (subunits).</summary>
    public static (int X, int Y) BedOf(int x, int y, ushort yaw, float length)
    {
        (float east, float north) = MotionMath.Facing(yaw);
        return (x - Round(east * length * Sub), y - Round(north * length * Sub));
    }

    /// <summary>
    /// The level of the trailing end on tile (<paramref name="toX"/>, <paramref name="toY"/>) when the front stands on tile (<paramref name="x"/>,
    /// <paramref name="y"/>, <paramref name="z"/>): the same one, but for stairs the rod lies across (<see cref="ICollisionView.StairShift"/>).
    /// </summary>
    public static int LevelAt(ICollisionView view, int x, int y, int z, int toX, int toY)
    {
        ArgumentNullException.ThrowIfNull(view);
        int shift = Walk(view, x, y, z, toX, toY, northFirst: true);
        return z + (shift != 0 ? shift : Walk(view, x, y, z, toX, toY, northFirst: false));
    }

    /// <summary>
    /// The circles that a vehicle with a trailing end is for a capsule near (<paramref name="x"/>, <paramref name="y"/>) on level <paramref name="z"/>:
    /// first the one at the point of the rod nearest to that place, so that its side is flat to who walks against it and does not lead them round an
    /// end, then the two ends and three between them. On two levels (stairs) only the end on that level.
    /// </summary>
    public static void GatherRod((long Id, int X, int Y, int Z) front, (long Id, int X, int Y, int Z) bed, float radius, int x, int y, int z, int range, List<CapsuleObstacle> into)
    {
        ArgumentNullException.ThrowIfNull(into);
        long rx = bed.X - front.X, ry = bed.Y - front.Y, length2 = rx * rx + ry * ry;
        if (front.Z == z && bed.Z == z && length2 > 0)
        {
            float t = Math.Clamp(((x - front.X) * rx + (y - front.Y) * ry) / (float)length2, 0f, 1f);
            AddCircle(t <= 0.5f ? front.Id : bed.Id, front.X + Round(rx * t), front.Y + Round(ry * t));
        }
        const int parts = 4;
        for (int i = 0; i <= parts; i++)
        {
            (long id, _, _, int level) = i <= parts / 2 ? front : bed;
            if (level != z || front.Z != bed.Z && i != 0 && i != parts)
                continue;
            AddCircle(id, front.X + (int)rx * i / parts, front.Y + (int)ry * i / parts);
        }

        void AddCircle(long id, int cx, int cy)
        {
            if (Math.Abs(cx - x) <= range && Math.Abs(cy - y) <= range)
                into.Add(new CapsuleObstacle(id, cx, cy, radius));
        }
    }

    /// <summary>A mob that stands on tile (<paramref name="tileX"/>, <paramref name="tileY"/>) without a capsule, as <see cref="ICollisionView.GatherBodies"/> adds it.</summary>
    public static void GatherBody(long id, int tileX, int tileY, int x, int y, int range, List<CapsuleObstacle> into)
    {
        ArgumentNullException.ThrowIfNull(into);
        int cx = tileX * MotionMath.SubunitsPerTile, cy = tileY * MotionMath.SubunitsPerTile;
        if (Math.Abs(cx - x) <= range && Math.Abs(cy - y) <= range)
            into.Add(new CapsuleObstacle(id, cx, cy, MotionMath.DefaultRadius));
    }

    /// <summary>The compass bearing of the vector (<paramref name="east"/>, <paramref name="north"/>), the inverse of <see cref="MotionMath.Facing"/> to its last bit but one; 0 for no vector.</summary>
    public static ushort YawOf(float east, float north)
    {
        float ax = MathF.Abs(east), ay = MathF.Abs(north);
        float length = MathF.Sqrt(east * east + north * north);
        if (!(length > 0f))
            return 0;
        // a rough arc tangent within the first eighth, mirrored into the other seven, then put right by the sine of what is left
        const float perRadian = 65536f / (2f * MathF.PI);
        float ratio = ax <= ay ? ax / ay : ay / ax;
        float angle = ratio * (0.7854f + 0.273f * (1f - ratio)) * perRadian;
        if (ax > ay)
            angle = 16384f - angle;
        if (north < 0f)
            angle = 32768f - angle;
        if (east < 0f)
            angle = 65536f - angle;
        ushort rough = unchecked((ushort)Round(angle));
        (float fx, float fy) = MotionMath.Facing(rough);
        float left = (east * fy - north * fx) / length;
        return unchecked((ushort)(rough + Round(left * perRadian)));
    }

    /// <summary>One tick of a driven vehicle's front (<paramref name="state"/>), its trailing end with it. The events are <see cref="MotionStep.Step(ref MotionState, in MotionInput, in MotionParams, ICollisionView, MotionEvents, long)"/>'s, those of the trailing end their own kinds.</summary>
    internal static void Step(ref MotionState state, in MotionInput input, in MotionParams parameters, ICollisionView view, MotionEvents events, long selfId)
    {
        state.Lurch = default; // the seat holds the driver: a stumble moves no vehicle
        if (!parameters.CanMove)
        {
            state.Stop();
            return;
        }
        float length = parameters.TrailerLength * Sub, radius = parameters.Radius * Sub, full = parameters.TilesPerTick * Sub;
        (float headX, float headY) = MotionMath.Facing(state.Yaw);
        float speed = (state.VelX * headX + state.VelY * headY) / VelocityPerSubunit;
        (float target, float steer) = Steering(in input, in parameters, headX, headY, full);
        speed = Ramp(speed, target, full, parameters.Feel, ref steer);

        int x0 = state.X, y0 = state.Y, z = state.Z;
        List<long> frontHits = null, bedHits = null;
        if (speed == 0f)
            state.Stop();
        else
        {
            float travel = MathF.Abs(speed);
            float bedX = -headX * length, bedY = -headY * length; // relative to the front at the start, as everything below
            List<Block> blocks = Around(view, x0, y0, z, bedX, bedY, radius, travel, selfId);
            float x = 0f, y = 0f, bx = bedX, by = bedY;
            bool touched = false, stopped = false;
            int pieces = Math.Max(1, (int)MathF.Ceiling(travel / Piece));
            float piece = speed / pieces, ahead = MathF.Sqrt(1f - steer * steer) * piece, aside = steer * travel / pieces;
            for (int i = 0; i < pieces && !stopped; i++)
            {
                float hx = x - bx, hy = y - by, apart = MathF.Sqrt(hx * hx + hy * hy);
                (hx, hy) = (hx / apart, hy / apart);
                // the piece is an arc: the rod turns by aside / length on it, and the front leaves along the heading halfway through that turn
                float half = aside / (2f * length), whole = 1f + half * half, even = MathF.Sqrt(whole);
                float midX = (hx + hy * half) / even, midY = (hy - hx * half) / even;
                float cos = (1f - half * half) / whole, sin = 2f * half / whole;
                float nx = x + midX * ahead + midY * aside, ny = y + midY * ahead - midX * aside;
                float nbx = nx - (hx * cos + hy * sin) * length, nby = ny - (hy * cos - hx * sin) * length;
                if (Clear(ref nx, ref ny, ref nbx, ref nby, length, blocks, ref touched, ref frontHits, ref bedHits))
                    (x, y, bx, by) = (nx, ny, nbx, nby);
                else
                    stopped = true;
            }
            float went = MathF.Sqrt(MathF.Max(x * x + y * y, (bx - bedX) * (bx - bedX) + (by - bedY) * (by - bedY)));
            if ((touched || stopped) && went <= Margin)
                state.Stop(); // held: the place stays as it is, so that a vehicle at rest against a wall does not creep
            else
            {
                if (touched || stopped)
                {
                    float along = MathF.Max(MathF.Sqrt(x * x + y * y), full / Math.Max((short)1, parameters.Feel.AccelTicks));
                    speed = Math.Clamp(speed, -along, along); // what it slides along takes the rest of its speed
                }
                state.X = x0 + Round(x);
                state.Y = y0 + Round(y);
                state.Yaw = YawOf(x - bx, y - by);
                (headX, headY) = MotionMath.Facing(state.Yaw);
                state.VelX = Round(speed * headX * VelocityPerSubunit);
                state.VelY = Round(speed * headY * VelocityPerSubunit);
            }
        }

        if (events != null && (state.X != x0 || state.Y != y0))
            MotionStep.AddCrossings(x0, y0, state.X, state.Y, z, view, events);
        AddPresses(ref state, in input, in parameters, target, radius, view, events);
        if (events == null)
            return;
        AddContacts(frontHits, MotionEventKind.Contact, events);
        AddContacts(bedHits, MotionEventKind.BedContact, events);
    }

    // The speed the wish asks for (negative: backward) and the sine of the front's angle against the rod, right of it positive: turned toward the
    // wish, within the turning circle. Backward the trailing end turns toward the wish, so the front swings the other way.
    private static (float Target, float Steer) Steering(in MotionInput input, in MotionParams parameters, float headX, float headY, float full)
    {
        float mx = input.MoveX, my = input.MoveY, wish = MathF.Sqrt(mx * mx + my * my);
        if (!(wish > 0f))
            return (0f, 0f);
        float share = MathF.Min(1f, wish / MotionInput.MaxMove);
        float ahead = (mx * headX + my * headY) / wish, right = (mx * headY - my * headX) / wish;
        float most = Math.Clamp(1f - parameters.Feel.StrafeSlow, 0f, MaxSteer);
        if (ahead < BackwardFrom)
            return (-share * full * (1f - parameters.Feel.BackSlow), Math.Clamp(-right, -most, most));
        if (ahead <= 0f)
            right = right < 0f ? -1f : 1f; // more than a quarter turn away: as tight as it goes
        return (share * full, Math.Clamp(right, -most, most));
    }

    // The speed after this tick (MoveFeel's ramp): a wish the other way brakes first, straight on.
    private static float Ramp(float speed, float target, float full, MoveFeel feel, ref float steer)
    {
        bool turnsBack = speed != 0f && target != 0f && speed > 0f != target > 0f;
        if (turnsBack)
        {
            steer = 0f;
            target = 0f;
        }
        short ticks = MathF.Abs(target) > MathF.Abs(speed) ? feel.AccelTicks : feel.DecelTicks;
        float step = ticks > 0 ? full / ticks : 2f * full;
        float left = target - speed;
        return MathF.Abs(left) <= step ? target : speed + (left > 0f ? step : -step);
    }

    // ---- what is in the way ----

    // Everything near the rod's way of this step: the solid tiles, the blocked faces and the standing capsules, each on the level of the end nearer to it.
    private static List<Block> Around(ICollisionView view, int x0, int y0, int z, float bedX, float bedY, float radius, float travel, long selfId)
    {
        var blocks = new List<Block>();
        int tx = MotionMath.TileOf(x0), ty = MotionMath.TileOf(y0);
        int bx = MotionMath.TileOf(x0 + Round(bedX)), by = MotionMath.TileOf(y0 + Round(bedY));
        int bedZ = LevelAt(view, tx, ty, z, bx, by);
        float reach = travel + radius + 2f * Margin;
        int left = MotionMath.TileOf(x0 + (int)MathF.Floor(MathF.Min(0f, bedX) - reach)), right = MotionMath.TileOf(x0 + (int)MathF.Ceiling(MathF.Max(0f, bedX) + reach));
        int bottom = MotionMath.TileOf(y0 + (int)MathF.Floor(MathF.Min(0f, bedY) - reach)), top = MotionMath.TileOf(y0 + (int)MathF.Ceiling(MathF.Max(0f, bedY) + reach));
        for (int y = bottom - 1; y <= top; y++)
        {
            for (int x = left - 1; x <= right; x++)
            {
                float cx = x * MotionMath.SubunitsPerTile - x0, cy = y * MotionMath.SubunitsPerTile - y0;
                bool ofBed = NearerBed(cx, cy, bedX, bedY);
                (int ex, int ey, int ez) = ofBed ? (bx, by, bedZ) : (tx, ty, z);
                int level = ez + Walk(view, ex, ey, ez, x, y, northFirst: true), other = ez + Walk(view, ex, ey, ez, x, y, northFirst: false);
                // (the row and the column before the first are looked at for their faces alone)
                if (x >= left && y >= bottom && (view.IsSolid(x, y, level) || other != level && view.IsSolid(x, y, other)))
                    Add(blocks, cx - Half, cy - Half, cx + Half, cy + Half, radius, bedX, bedY, 0);
                if (view.IsFaceBlocked(x, y, FaceLevel(view, x, y, level, MotionDir.North), MotionDir.North))
                    Add(blocks, cx - Half, cy + Half, cx + Half, cy + Half, radius, bedX, bedY, 0);
                if (view.IsFaceBlocked(x, y, FaceLevel(view, x, y, level, MotionDir.East), MotionDir.East))
                    Add(blocks, cx + Half, cy - Half, cx + Half, cy + Half, radius, bedX, bedY, 0);
            }
        }

        var others = new List<CapsuleObstacle>();
        int range = (int)MathF.Ceiling(MathF.Sqrt(bedX * bedX + bedY * bedY) / 2f + travel + radius + Sub);
        int middleX = x0 + Round(bedX / 2f), middleY = y0 + Round(bedY / 2f);
        view.GatherCapsules(middleX, middleY, z, range, selfId, others);
        AddBodies(view, middleX, middleY, z, range, others);
        LadderBody.Gather(view, tx, ty, z, others);
        if (bx != tx || by != ty)
            LadderBody.Gather(view, bx, by, bedZ, others);
        int atFront = others.Count;
        if (bedZ != z)
        {
            view.GatherCapsules(middleX, middleY, bedZ, range, selfId, others);
            AddBodies(view, middleX, middleY, bedZ, range, others);
        }
        for (int i = 0; i < others.Count; i++)
        {
            CapsuleObstacle o = others[i];
            float cx = o.X - x0, cy = o.Y - y0;
            if (bedZ != z && NearerBed(cx, cy, bedX, bedY) != i >= atFront)
                continue; // on the other end's level
            Add(blocks, cx, cy, cx, cy, radius + o.Radius * Sub, bedX, bedY, o.Id);
        }
        return blocks;
    }

    // The level whose blocked faces count between a tile and its neighbour: off the top stair of a flight the upper one, since tg's stairs lift who
    // leaves them that way over what stands behind them on the lower floor (a railing, on some maps).
    private static int FaceLevel(ICollisionView view, int x, int y, int z, byte dir) => z + Math.Max(0, view.StairShift(x, y, z, dir));

    // In increasing id order on the server and the client, which look for them in different ways.
    private static void AddBodies(ICollisionView view, int x, int y, int z, int range, List<CapsuleObstacle> into)
    {
        int first = into.Count;
        view.GatherBodies(x, y, z, range, into);
        into.Sort(first, into.Count - first, ById);
    }

    private static readonly Comparer<CapsuleObstacle> ById = Comparer<CapsuleObstacle>.Create((a, b) => a.Id.CompareTo(b.Id));

    private static bool NearerBed(float x, float y, float bedX, float bedY)
        => (x - bedX) * (x - bedX) + (y - bedY) * (y - bedY) < x * x + y * y;

    private static void Add(List<Block> blocks, float left, float bottom, float right, float top, float touch, float bedX, float bedY, long id)
    {
        var block = new Block(left, bottom, right, top, touch + Margin, id);
        float apart = Nearest(0f, 0f, bedX, bedY, in block, out _, out _, out _);
        blocks.Add(apart < touch - Deep ? block with { Need = apart } : block);
    }

    // The levels stairs add on the way from tile (x, y, z) to tile (toX, toY), along one axis and then the other.
    private static int Walk(ICollisionView view, int x, int y, int z, int toX, int toY, bool northFirst)
    {
        int shift = 0;
        for (int leg = 0; leg < 2; leg++)
        {
            bool north = northFirst == (leg == 0);
            int steps = north ? toY - y : toX - x;
            byte dir = north ? steps > 0 ? MotionDir.North : MotionDir.South : steps > 0 ? MotionDir.East : MotionDir.West;
            for (int left = Math.Abs(steps); left > 0; left--)
            {
                shift += view.StairShift(x, y, z + shift, dir);
                if (north)
                    y += Math.Sign(steps);
                else
                    x += Math.Sign(steps);
            }
        }
        return shift;
    }

    // ---- keeping clear ----

    // Pushes the rod out of what it touches, each time at its nearest point and shared between the ends as that point lies, and then back to its
    // length, until both hold. False when they do not come to hold.
    private static bool Clear(ref float x, ref float y, ref float bx, ref float by, float length, List<Block> blocks,
        ref bool touched, ref List<long> frontHits, ref List<long> bedHits)
    {
        for (int round = 0; round < Rounds; round++)
        {
            float worst = 0f;
            foreach (Block block in blocks)
            {
                float apart = Nearest(x, y, bx, by, in block, out float nx, out float ny, out float t);
                float push = block.Need - apart;
                if (push <= 0f)
                    continue;
                touched = true;
                if (block.Id > 0 && t < 0.5f)
                    Note(ref frontHits, block.Id);
                else if (block.Id > 0)
                    Note(ref bedHits, block.Id);
                if (nx == 0f && ny == 0f)
                    return false; // through its middle: no side to push it to
                worst = MathF.Max(worst, push);
                float k = push / ((1f - t) * (1f - t) + t * t);
                x += nx * k * (1f - t);
                y += ny * k * (1f - t);
                bx += nx * k * t;
                by += ny * k * t;
            }
            float ex = x - bx, ey = y - by, apartNow = MathF.Sqrt(ex * ex + ey * ey);
            if (!(apartNow > 1f))
                return false;
            float over = (apartNow - length) / apartNow;
            x -= ex * over / 2f;
            y -= ey * over / 2f;
            bx += ex * over / 2f;
            by += ey * over / 2f;
            if (worst < Close && MathF.Abs(apartNow - length) < Close)
                return true;
        }
        return false;
    }

    private static void Note(ref List<long> hits, long id)
    {
        hits ??= new List<long>();
        if (!hits.Contains(id))
            hits.Add(id);
    }

    // The distance between the rod and a box, the unit vector from the box to the rod there, and how far along the rod (0 its front, 1 its trailing
    // end); 0 with no vector when the rod goes through the box.
    private static float Nearest(float x, float y, float bx, float by, in Block box, out float nx, out float ny, out float t)
    {
        float ex = bx - x, ey = by - y;
        float from = 0f, to = 1f;
        Cut(x, ex, box.Left, box.Right, ref from, ref to);
        Cut(y, ey, box.Bottom, box.Top, ref from, ref to);
        if (from <= to)
        {
            nx = 0f;
            ny = 0f;
            t = (from + to) / 2f;
            return 0f;
        }
        float best = float.MaxValue;
        (nx, ny, t) = (0f, 0f, 0f);
        Try(x - Math.Clamp(x, box.Left, box.Right), y - Math.Clamp(y, box.Bottom, box.Top), 0f, ref best, ref nx, ref ny, ref t);
        Try(bx - Math.Clamp(bx, box.Left, box.Right), by - Math.Clamp(by, box.Bottom, box.Top), 1f, ref best, ref nx, ref ny, ref t);
        float square = ex * ex + ey * ey;
        for (int corner = 0; corner < 4 && square > 0f; corner++)
        {
            float cx = (corner & 1) == 0 ? box.Left : box.Right, cy = (corner & 2) == 0 ? box.Bottom : box.Top;
            float at = Math.Clamp(((cx - x) * ex + (cy - y) * ey) / square, 0f, 1f);
            Try(x + ex * at - cx, y + ey * at - cy, at, ref best, ref nx, ref ny, ref t);
        }
        float distance = MathF.Sqrt(best);
        if (distance > 0f)
        {
            nx /= distance;
            ny /= distance;
        }
        return distance;
    }

    private static void Try(float dx, float dy, float at, ref float best, ref float nx, ref float ny, ref float t)
    {
        float square = dx * dx + dy * dy;
        if (square >= best)
            return;
        (best, nx, ny, t) = (square, dx, dy, at);
    }

    // Cuts the rod's part [from, to] to where its coordinate (start, start + run) lies between low and high.
    private static void Cut(float start, float run, float low, float high, ref float from, ref float to)
    {
        if (MathF.Abs(run) < 1e-6f)
        {
            if (start <= low || start >= high)
                to = -1f;
            return;
        }
        float a = (low - start) / run, b = (high - start) / run;
        from = MathF.Max(from, MathF.Min(a, b));
        to = MathF.Min(to, MathF.Max(a, b));
    }

    // ---- the events ----

    // The leading end (the front, or the trailing end when the wish drives backward) rests against a blocked face that the wish points at within 45
    // degrees: a press, once a move delay, as a walker's (MotionStep.AddPresses).
    private static void AddPresses(ref MotionState state, in MotionInput input, in MotionParams parameters, float target, float radius, ICollisionView view, MotionEvents events)
    {
        if (target == 0f || state.PressTimer > 0)
            return;
        bool backward = target < 0f;
        (int x, int y, int z) = (state.X, state.Y, state.Z);
        if (backward)
        {
            (x, y) = BedOf(state.X, state.Y, state.Yaw, parameters.TrailerLength);
            z = LevelAt(view, state.TileX, state.TileY, state.Z, MotionMath.TileOf(x), MotionMath.TileOf(y));
        }
        int tx = MotionMath.TileOf(x), ty = MotionMath.TileOf(y);
        bool pressed = false;
        int alongX = Math.Abs((int)input.MoveX), alongY = Math.Abs((int)input.MoveY);
        foreach (byte dir in MotionStep.PressOrder)
        {
            bool wished = dir switch
            {
                MotionDir.North => input.MoveY > 0 && alongY >= alongX,
                MotionDir.South => input.MoveY < 0 && alongY >= alongX,
                MotionDir.East => input.MoveX > 0 && alongX >= alongY,
                _ => input.MoveX < 0 && alongX >= alongY,
            };
            if (!wished)
                continue;
            float gap = dir switch
            {
                MotionDir.North => ty * Sub + Half - y,
                MotionDir.South => y - (ty * Sub - Half),
                MotionDir.East => tx * Sub + Half - x,
                _ => x - (tx * Sub - Half),
            };
            (int nx, int ny) = MotionStep.Neighbour(tx, ty, dir);
            if (gap > radius + 2f * Margin || view.StairShift(tx, ty, z, dir) != 0 || !view.IsSolid(nx, ny, z) && !view.IsFaceBlocked(tx, ty, z, dir))
                continue;
            pressed = true;
            events?.Add(new MotionEvent(backward ? MotionEventKind.BedPressing : MotionEventKind.Pressing, tx, ty, nx, ny, dir, 0));
        }
        if (pressed)
            state.PressTimer = Math.Max((short)1, parameters.MoveDelayTicks);
    }

    private static void AddContacts(List<long> hits, MotionEventKind kind, MotionEvents events)
    {
        if (hits == null)
            return;
        hits.Sort();
        foreach (long id in hits)
            events.Add(new MotionEvent(kind, 0, 0, 0, 0, MotionDir.None, id));
    }

    // To the nearest whole subunit, halves up (MotionMath.Quantize's rule).
    private static int Round(float v) => (int)MathF.Floor(v + 0.5f);
}
