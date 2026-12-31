using Anomaly.Protocol;

namespace Anomaly.Client.Shared;

// Owner: D325 (multi-z). Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>D325: the stairs' rise under a point, metres (DV370); false where there is no ramp.</summary>
public delegate bool RampHeight(float x, float y, int z, out float height);

/// <summary>
/// DEVIATION(DV371): how far above (or below) its level's floor a thing is drawn while it changes level, so no level change is a jump:
/// an announced ride (<see cref="RideState"/>, protocol 77: an elevator's car and riders, a ladder's climber) crosses the level over its
/// ticks; any other change of the drawn height by a level or more with the thing staying about where it was (a level change with no arc,
/// a ride's last bit of difference; a fall through open space is the server's arc, DV435) eases from the height it was drawn at to the new one as a fall does, under gravity. The stairs'
/// flight (DV370) rises continuously and is no jump; nor is a flight straight up or down, however fast it goes. One per entity; <see cref="Rise"/> once per frame.
/// </summary>
public sealed class LevelRise
{
    /// <summary>Levels per second squared: a fall of one level takes 0.4 s.</summary>
    public const double Gravity = 12.5;

    /// <summary>
    /// A change of the height in one frame that is larger than this (levels), and than what the thing's speed a frame before brings, is a jump the rise eases; in a long frame, one
    /// faster than <see cref="JumpSpeed"/>.
    /// </summary>
    public const double Jump = 0.2;

    /// <summary>Levels a second: most of what goes up and down is slower.</summary>
    public const double JumpSpeed = 8;

    /// <summary>A move farther than this (tiles) in one frame is a teleport: the thing is drawn where it now is.</summary>
    public const float Near = 1.5f;

    /// <summary>So is a move over more levels than this at once: no ladder, hole or lift leads as far, a body would seem to fall for seconds.</summary>
    public const double NearLevels = 3.5;

    /// <summary>Ticks a ride is kept for after its end while the drawn level has not changed yet (the newest state leads the drawn one).</summary>
    public const double Grace = 40;

    private bool _known;
    private float _x, _y;
    private double _target; // where it was last frame, levels (level + ramp + ride)
    private double _speed; // how fast it went there, levels a second
    private double _sudden; // how fast the last jump would have been: what goes on like that in the next frame flies
    private double _at; // the clock then
    private double _left; // what is left of a jump, levels: how far from where it is it is drawn
    private double _fall; // how fast that closes, levels a second
    private RideState _ride;
    private int _rideFrom; // the drawn level the ride started from
    private RideState _next; // the ride's next leg, announced before the drawn level changed for this one

    /// <summary>
    /// The height to add to the drawn level's floor, metres: <paramref name="ramp"/> is how high the thing is over it already (metres: the stairs under it, DV370, or a body's own feet),
    /// <paramref name="ride"/> its newest announced ride, <paramref name="renderTick"/> the tick drawn, <paramref name="newestTick"/> the replica's newest, <paramref name="clock"/> real seconds.
    /// </summary>
    public float Rise(float x, float y, int z, float ramp, RideState ride, double renderTick, long newestTick, double clock)
    {
        float level = TileSpace.LevelHeight;
        if (!ride.IsNone && ride != _ride && ride != _next)
        {
            // the next leg of a ride over several levels can be the newest state before the drawn level has changed for this one
            if (!_ride.IsNone && z == _rideFrom && ride.EndTick - ride.Ticks >= _ride.EndTick - 1)
                _next = ride;
            else
                (_ride, _rideFrom, _next) = (ride, z, RideState.None);
        }
        if (!_ride.IsNone && z != _rideFrom)
        {
            // arrived: the level change itself; the next leg starts from here
            bool leg = !_next.IsNone && z == _rideFrom + _ride.Dz;
            (_ride, _rideFrom, _next) = leg ? (_next, z, RideState.None) : (RideState.None, z, RideState.None);
        }
        // ended well before its end (a climb given up, a rider who stepped off) or long over and never arrived: no ride any more
        if (!_ride.IsNone && ride.IsNone && _next.IsNone && (newestTick < _ride.EndTick - 2 || renderTick > _ride.EndTick + Grace))
            _ride = RideState.None;
        double announced = 0;
        if (!_ride.IsNone)
        {
            double start = _ride.EndTick - _ride.Ticks;
            announced = Math.Clamp((renderTick - start) / _ride.Ticks, 0, 1) * _ride.Dz;
        }
        double target = z + ramp / level + announced, moved = target - _target, seconds = Math.Max(0, clock - _at);
        if (_known && Math.Abs(x - _x) <= Near && Math.Abs(y - _y) <= Near && Math.Abs(moved) <= Math.Max(NearLevels, 2 * Math.Abs(_speed) * seconds))
        {
            Fall(seconds);
            double jump = moved * _speed > 0 ? moved - _speed * seconds : moved; // less the way it was going anyway
            if (Math.Abs(moved) <= Math.Max(Jump, seconds * JumpSpeed) || Math.Abs(jump) <= Jump || Math.Abs(moved - _sudden * seconds) <= Jump)
                (_speed, _sudden) = (seconds > 0 ? moved / seconds : _speed, 0);
            else
            {
                double left = _left - jump;
                if (left * _left <= 0)
                    _fall = 0; // the other way than it was closing
                (_left, _sudden) = (left, seconds > 0 ? moved / seconds : 0);
            }
        }
        else
            (_left, _fall, _sudden) = (0, 0, 0);
        (_x, _y, _target, _at, _known) = (x, y, target, clock, true);
        return (float)((announced + _left) * level);
    }

    /// <summary>The height is counted from something else from now on: the next one is no jump from the last.</summary>
    public void Forget() => _known = false;

    // What is left of a jump closes as a body falls, faster and faster. One jump after another (a body that is moved a level at a time) goes on from the speed it has by then.
    private void Fall(double seconds)
    {
        double way = _fall * seconds + Gravity * seconds * seconds / 2;
        if (way >= Math.Abs(_left))
        {
            (_left, _fall) = (0, 0);
            return;
        }
        _left -= Math.Sign(_left) * way;
        _fall += Gravity * seconds;
    }
}
