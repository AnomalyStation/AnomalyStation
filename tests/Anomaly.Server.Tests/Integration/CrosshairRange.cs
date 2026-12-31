using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>Every projectile its mob fires, as it takes off: when, of which casing, where it flies (compass degrees and degrees up) and how far the casing itself scatters it.</summary>
public class datum_test_shot_log : datum
{
    public readonly List<(long Tick, long Casing, Type Projectile, double Yaw, double Pitch, double Scatter)> Shots = new();

    [SignalHandler]
    public virtual void on_fire(atom source = null, obj_projectile shot = null, object fired_from = null, atom original = null)
        => Shots.Add((World.Current.Tick, (fired_from as obj_item_gun)?.chambered?.dm_id ?? 0, shot.GetType(), Dm.num(shot.angle), Math.Atan(shot.dm_slope) * 180 / Math.PI,
            Dm.num((fired_from as obj_item_gun)?.chambered?.variance) / 2));
}

/// <summary>Where Alice stands and what her crosshair is on.</summary>
public enum Place { FarWall, Ceiling, OpenSpace, Sky, MapEdge, OwnFeet, WallAtTheNose, WindowAtTheNose, UnhittableAtTheNose, ShutDoorsFloor, GoneThing, FarWindow, FarMan, DownAHole, UpAHole, OnTheRun, ThingAtTheNose, ManAtTheNose }

/// <summary>A server with Alice on the spot, her client's picker over the server's own turfs, and the log of what she fires.</summary>
internal abstract class CrosshairRange : IPickWorld, IDisposable
{
    protected const int Second = 20;

    // The room: a hall of 62 by 7 tiles inside its walls, with 16 tiles of space around it
    private const int Space = 16, West = Space + 1, East = Space + 64, Middle = Space + 5;

    protected readonly RealHeadlessWorld _w;
    protected readonly RealHeadlessWorld.Player _alice;
    protected readonly mob_living_carbon_human _mob;
    protected readonly datum_test_shot_log _log;
    protected readonly WorldPicker _picker;
    protected readonly Place _place;
    protected readonly (int X, int Y, int Z) _stand;
    protected atom_movable _thing; // the window, the man or the thing under the crosshair

    protected CrosshairRange(Place place, ulong seed, (int Least, int Most) latency = default)
    {
        _place = place;
        bool floors = place is Place.DownAHole or Place.UpAHole; // two floors of 3 by 3 tiles, a hole in the middle of the upper one
        _w = new RealHeadlessWorld(new LoopbackOptions { Seed = seed, TimeoutSteps = 1000000, MinLatencySteps = latency.Least, MaxLatencySteps = latency.Most }, floors
            ? MapJoinTests.MapConfig("multiz", ReachUpGameplayTests.Fixture())
            : new ServerConfig { Seed = seed, RoomWidth = 64, RoomHeight = 9, RoomLayout = TestRoomLayout.Classic, RoomSpace = Space, Console = false, StatusEveryTicks = 1000000, MoveSpeedScale = 1f }, strict: !floors);
        _alice = _w.Join("Alice");
        _mob = (mob_living_carbon_human)_w.MobOf(_alice);
        _picker = new WorldPicker(this);
        _stand = place switch
        {
            Place.OpenSpace or Place.Sky => (10, 8, 1),
            Place.MapEdge => (Width, 8, 1),
            Place.WallAtTheNose => (East - 1, Middle, 1),
            Place.OnTheRun => (West + 25, Middle, 1),
            Place.DownAHole => (2, 3, 2),
            Place.UpAHole => (3, 3, 1),
            _ => (West + 1, Middle, 1),
        };
        using (_w.World.Enter())
        {
            SSevents.can_fire = SSair.can_fire = FALSE; // no meteors, and no draught of a rocket's blast that carries her through the hole
            for (int x = 2; floors && x <= 4; x++)
            for (int y = 2; y <= 4; y++)
            for (int z = 1; z <= 2; z++)
                if ((x, y, z) != (3, 3, 2))
                {
                    Waiting.NoSleep(((turf)locate(x, y, z)).ChangeTurf(typeof(turf_open_indestructible))); // rockets fly here too
                    if (Dm.locate_type(typeof(obj_effect_weakpoint), locate(x, y, z)) is obj_effect_weakpoint weak)
                        qdel(weak); // (its cracks need more room than this)
                }
            _mob.set_combat_mode(place == Place.ThingAtTheNose ? TRUE : FALSE);
            ADD_TRAIT(_mob, TRAIT_GODMODE, "test");
            ADD_TRAIT(_mob.mind, TRAIT_MAGICALLY_GIFTED, "test"); // the staffs obey a wizard
            _log = Dm.@new<datum_test_shot_log>();
            _log.RegisterSignal(_mob, COMSIG_PROJECTILE_FIRER_BEFORE_FIRE, nameof(datum_test_shot_log.on_fire));
            turf at = locate(_stand.X + (place is Place.WindowAtTheNose or Place.UnhittableAtTheNose or Place.ShutDoorsFloor ? 1 : 20), _stand.Y, 1);
            if (place is Place.WindowAtTheNose or Place.UnhittableAtTheNose or Place.FarWindow)
            {
                var window = Dm.@new<obj_structure_window_reinforced_fulltile>(at);
                window.resistance_flags = Dm.bitor(window.resistance_flags, INDESTRUCTIBLE);
                if (place == Place.UnhittableAtTheNose)
                    window.obj_flags = Dm.bitand(window.obj_flags, ~CAN_BE_HIT);
                _thing = window;
            }
            else if (place == Place.ShutDoorsFloor)
            {
                var door = Dm.@new<obj_machinery_door_airlock>(at);
                door.resistance_flags = Dm.bitor(door.resistance_flags, INDESTRUCTIBLE);
            }
            else if (place == Place.FarMan)
            {
                _thing = Dm.@new<mob_living_carbon_human>(at);
                ADD_TRAIT(_thing, TRAIT_GODMODE, "test");
            }
            Waiting.NoSleep(_mob.forceMove(locate(_stand.X, _stand.Y, _stand.Z)));
        }
        _w.Run(Second);
    }

    public void Dispose() => _w.Dispose();

    // ---- what the client's picker sees: the server's own walls, floors and roofs, and the thing under the crosshair as a box ----
    private bool Floors => _place is Place.DownAHole or Place.UpAHole;
    public int Width => Floors ? 5 : 64 + 2 * Space;
    public int Height => Floors ? 5 : 9 + 2 * Space;
    public (int West, int South, int East, int North) Bounds(int z) => (1, 1, Width, Height);
    public int Levels => Floors ? 2 : 1;
    public double WallHeight => WorldScale.WallHeight;
    public bool IsWallCell(int x, int y, int z) => locate(x, y, z) is turf_closed;
    public bool HasCeiling(int x, int y, int z) => locate(x, y, z) is turf t and not turf_open_space && !(LevelAbove(x, y, z) && OpenBelow(x, y, z + 1));
    public bool OpenBelow(int x, int y, int z) => locate(x, y, z) is turf_open_openspace;
    public bool LevelAbove(int x, int y, int z) => z < Levels;

    public void CollectMoving(in PickRay ray, List<PickShape> into)
    {
        if (_thing == null)
            return;
        int x = (int)_thing.x, y = (int)_thing.y;
        into.Add(PickShape.BoxOf(_thing.dm_id, PickSurface.Piece, x, y, 1, (x - 1) * 2 + 0.5, (y - 1) * 2 + 0.5, 0, x * 2 - 0.5, y * 2 - 0.5, 1.8, WallHeight));
    }

    public void CollectStatic(int x, int y, int z, List<PickShape> into) { }

    // ---- the crosshair ----

    // compass degrees and degrees up, `seconds` into the hold
    protected (double Yaw, double Pitch) Look(double seconds) => _place switch
    {
        Place.Ceiling => (90, 40),
        Place.Sky => (90, 60),
        Place.OwnFeet => (90, -85),
        Place.OnTheRun => ((90 + 200 * seconds) % 360, 80 * Math.Sin(seconds * 3)), // round and round, from the floor at her feet to the ceiling over her
        Place.WindowAtTheNose or Place.UnhittableAtTheNose or Place.FarWindow or Place.FarMan or Place.ThingAtTheNose or Place.ManAtTheNose => (90, -1),
        Place.DownAHole => (90, -50),
        Place.UpAHole => (90, 75),
        Place.ShutDoorsFloor => (90, -33), // two metres off: the floor of the door's own tile
        _ => (90, 0),
    };

    protected (ClickTarget Target, ShotAim Aim) Under(double yaw, double pitch)
    {
        (float x, float y, int z) = _alice.Session.Prediction.RenderPosition();
        const double rad = Math.PI / 180;
        double flat = Math.Cos(pitch * rad);
        var ray = new PickRay((x - 0.5) * 2, (y - 0.5) * 2, WorldScale.DefaultEyeHeight, z, flat * Math.Sin(yaw * rad), flat * Math.Cos(yaw * rad), Math.Sin(pitch * rad), WorldPicker.Range);
        if (_place == Place.GoneThing)
            return (new ClickTarget(TargetKind.Entity, long.MaxValue / 2, 0, 0, 0, 16, 16), PlaySession.AimOf(ray)); // it broke a moment ago: the client still aims at it
        using (_w.World.Enter())
        {
            PickHit hit = _picker.PickOrCell(ray, _mob.dm_id);
            return (ClickTarget.Of(hit), PlaySession.AimOf(ray, GunWay.Far(ray, hit)));
        }
    }

    /// <summary>
    /// One pull of the trigger as the game client makes it: MouseDown (not of the right button) and the press's Click, a drag every tick while the button is down, MouseUp.
    /// Where the crosshair was, tick by tick. <paramref name="shoots"/>: the game client is sure that what is under the crosshair is shot at.
    /// </summary>
    protected List<(long Tick, double Yaw, double Pitch, double Far)> Pull(ClickButton button, int ticks, bool shoots = false)
    {
        var aims = new List<(long Tick, double Yaw, double Pitch, double Far)>();
        double start = _w.Now;
        (ClickTarget Target, ShotAim Aim) At()
        {
            (double yaw, double pitch) = Look(_w.Now - start);
            _alice.Yaw = -yaw * Math.PI / 180;
            var under = Under(yaw, pitch);
            aims.Add((_w.World.Tick, yaw, pitch, under.Aim.FarMetres));
            return under;
        }
        (ClickTarget target, ShotAim aim) = At();
        if (button != ClickButton.Right)
            _alice.Session.MouseDown(target, button, ClickModifiers.None, aim, _w.Now, shoots);
        _alice.Session.Click(target, button, ClickModifiers.None, aim);
        _w.Run(ticks, _ =>
        {
            (target, aim) = At();
            _alice.Session.MouseDrag(target, ClickModifiers.None, aim, _w.Now);
        });
        _alice.Session.MouseUp(target, ClickModifiers.None, aim);
        return aims;
    }

    /// <summary>What flew off the crosshair by more than <paramref name="spread"/> degrees and a little, or null: each shot is held against where the crosshair was in its last three ticks.</summary>
    protected string OffTheCrosshair(List<(long Tick, double Yaw, double Pitch, double Far)> aims, double spread)
    {
        foreach (var (tick, _, projectile, yaw, pitch, scatter) in _log.Shots)
        {
            // (or where it was when the button went up)
            double off = aims.Where(a => tick - a.Tick is >= 0 and <= 3).Append(aims[^1]).SelectMany(Ways).Min(a => Between(yaw, pitch, a.Yaw, a.Pitch)) - spread - scatter;
            if (off > 8)
                return $"{projectile.Name} flew to {yaw:0} degrees and {pitch:0} up, {off:0} off the crosshair, which was there {tick - aims.MinBy(a => Between(yaw, pitch, a.Yaw, a.Pitch)).Tick} ticks before";
        }
        return null;
    }

    // the ways to the point under the crosshair: the eye's, and those of a gun in either hand
    private static IEnumerable<(double Yaw, double Pitch)> Ways((long Tick, double Yaw, double Pitch, double Far) aim)
    {
        yield return (aim.Yaw, aim.Pitch);
        if (aim.Far <= 0)
            yield break;
        const double rad = Math.PI / 180;
        double flat = aim.Far * Math.Cos(aim.Pitch * rad);
        foreach (bool left in new[] { true, false })
        {
            (double east, double north, double up) = GunStart.FromEye(aim.Yaw, aim.Pitch, aim.Far, WorldScale.DefaultEyeHeight, left);
            (east, north, up) = (flat * Math.Sin(aim.Yaw * rad) - east, flat * Math.Cos(aim.Yaw * rad) - north, aim.Far * Math.Sin(aim.Pitch * rad) - up);
            yield return (Math.Atan2(east, north) / rad, Math.Atan2(up, Math.Sqrt(east * east + north * north)) / rad);
        }
    }

    // the runtimes so far, but for the one that a bulldog's drum logs with its last shell (by tg's numbers its shells hold more iron than the whole drum)
    protected int Runtimes() => _w.Err.ToString().Split('\n').Count(l => l.Contains("runtime at tick") && !l.Contains("non-positive"));

    // the runtime since then, with the top of its stack
    protected string Errors(int before)
    {
        if (Runtimes() == before)
            return "";
        string[] lines = _w.Err.ToString().Split('\n');
        return " with a runtime: " + string.Join(" / ", lines.Skip(Array.FindLastIndex(lines, l => l.Contains("runtime at tick"))).Take(5).Select(l => l.Trim()));
    }

    // degrees between two directions, each given as compass degrees and degrees up
    private static double Between(double yaw, double pitch, double yaw2, double pitch2)
    {
        const double rad = Math.PI / 180;
        double cos = Math.Sin(pitch * rad) * Math.Sin(pitch2 * rad) + Math.Cos(pitch * rad) * Math.Cos(pitch2 * rad) * Math.Cos((yaw - yaw2) * rad);
        return Math.Acos(Math.Clamp(cos, -1, 1)) / rad;
    }
}
