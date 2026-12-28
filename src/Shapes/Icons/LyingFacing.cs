using System;

namespace Anomaly.Client.Shared.Icons;

// Owner: the lying mobs' billboards (the owner's play test, 2026-10-13). Engine-free.

/// <summary>
/// Which way a lying mob faces, as its billboard needs it. The replicated yaw is where the player LOOKS (the camera), which a body on the floor
/// does not follow: a conscious one keeps the way it was facing when it went down, and turns its head the way it crawls (DV1721), keeping that way
/// when it stops. Fed once per frame with the pose; a standing mob passes through.
/// </summary>
public sealed class LyingFacing
{
    /// <summary>DV1721: how fast the drawn heading follows the crawl's way (per second, eased), and its fastest turn (degrees per second).</summary>
    public const double TurnFollow = 6, TurnDegreesPerSecond = 360;

    /// <summary>DV1721: the crawl's way is read once the body has moved this far (metres).</summary>
    public const double StepMetres = 0.06;

    /// <summary>DV1721: crawling backward (away from the look) puts the body on its back; a sideways crawl keeps the side it lies on, within this.</summary>
    public const double BackHysteresisDegrees = 20;

    private bool _lying;
    private byte _yaw;
    private double _heading = double.NaN, _target; // degrees clockwise from north; NaN until it crawls
    private double _pendingEast, _pendingNorth; // the move not yet read (metres)

    /// <summary>DV1721: the body lies on its back, as it last crawled backward (face down otherwise), until it gets up.</summary>
    public bool OnBack { get; private set; }

    /// <summary>DV1721: the drawn heading of a crawled body (degrees clockwise from north, smooth), NaN when it has not crawled since it lay down.</summary>
    public double Heading => _heading;

    /// <summary>
    /// The yaw byte (256 per turn, clockwise from north) to draw the frame for; <paramref name="poseYaw"/> while the mob stands, and while it lies
    /// <paramref name="held"/>: buckled or limp, whose yaw the server holds still.
    /// </summary>
    public byte Update(bool lying, byte poseYaw, bool held = false)
    {
        if (!lying || held)
        {
            _lying = lying;
            _yaw = poseYaw;
            _heading = double.NaN;
            OnBack = false;
            _pendingEast = _pendingNorth = 0;
            return poseYaw;
        }
        if (!_lying)
        {
            _lying = true;
            _yaw = poseYaw;
        }
        return _yaw;
    }

    /// <summary>
    /// DV1721: the lying body moved <paramref name="eastMetres"/> east and <paramref name="northMetres"/> north since the last frame, its player
    /// looking <paramref name="lookYaw"/>: its head is to turn that way (<see cref="Ease"/> turns it). Crawling away from where it looks it
    /// lies on its back instead, head toward the look, feet first. A stop leaves it as it is.
    /// </summary>
    public void Moved(double eastMetres, double northMetres, byte lookYaw)
    {
        if (!_lying)
            return;
        // the way is read over a few centimetres, not per frame: a frame's small correction backward would flip the body round and back
        _pendingEast += eastMetres;
        _pendingNorth += northMetres;
        if (Math.Sqrt(_pendingEast * _pendingEast + _pendingNorth * _pendingNorth) < StepMetres)
            return;
        double toward = Math.Atan2(_pendingEast, _pendingNorth) * 180.0 / Math.PI;
        _pendingEast = _pendingNorth = 0;
        double fromLook = Math.Abs(Math.IEEERemainder(toward - lookYaw * 360.0 / 256.0, 360.0));
        if (fromLook > 90 + BackHysteresisDegrees)
            OnBack = true;
        else if (fromLook < 90 - BackHysteresisDegrees)
            OnBack = false;
        if (double.IsNaN(_heading))
            _heading = _yaw * 360.0 / 256.0;
        _target = OnBack ? toward + 180 : toward;
    }

    /// <summary>DV1721: one frame of <paramref name="seconds"/>: the drawn heading turns smoothly toward the crawl's way.</summary>
    public void Ease(double seconds)
    {
        if (!_lying || double.IsNaN(_heading) || seconds <= 0)
            return;
        double turn = Math.IEEERemainder(_target - _heading, 360.0) * (1 - Math.Exp(-seconds * TurnFollow));
        double most = TurnDegreesPerSecond * seconds;
        _heading = ((_heading + Math.Clamp(turn, -most, most)) % 360.0 + 360.0) % 360.0;
        _yaw = (byte)((int)Math.Round(_heading * 256.0 / 360.0) & 0xFF);
    }
}
