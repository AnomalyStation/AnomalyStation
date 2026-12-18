namespace Anomaly.Client.Shared.Light;

/// <summary>
/// DV1704: a flickering lamp's light, following how much of its glow the model's flicker clip shows. Each time the glow comes on, the
/// tube strikes at a strength of its own and burns unsteadily (a fast buzz and a slower sag), now and then dropping out for a few
/// hundredths of a second; it warms up and dies away quickly but not at once, and keeps a faint residue while the glow is out. The renderer
/// fades the lamp's glow by it and the light follows the same level. Engine-free, so it is tested without Godot.
/// </summary>
public sealed class LampBlink
{
    /// <summary>The light kept while the glow is out.</summary>
    public const double Residue = 0.04;

    private const double Rise = 0.055;     // seconds (time constant) to warm up: a tube comes on fast, not at once
    private const double Fall = 0.12;      // seconds to die away: the afterglow
    private const double WeakestStrike = 0.4;
    private const double DropoutChance = 0.45;

    private readonly Random _random;
    private readonly double _buzzPhase, _sagPhase;
    private double _time, _level, _strength = 1, _dropAt = -1, _dropUntil = -1;
    private bool _shown;

    /// <summary>The blink of the lamp <paramref name="seed"/> names (each lamp blinks on its own), starting dark.</summary>
    public LampBlink(int seed)
    {
        _random = new Random(seed);
        _buzzPhase = _random.NextDouble() * Math.Tau;
        _sagPhase = _random.NextDouble() * Math.Tau;
    }

    /// <summary>
    /// The light's brightness (0 to 1) after <paramref name="delta"/> seconds, the glow shown this much now (0 out, 1 whole); <paramref name="steady"/>:
    /// the flicker is over and the lamp comes back up to its whole light, burning steadily.
    /// </summary>
    public double Step(double shown, double delta, bool steady = false)
    {
        _time += delta;
        bool on = shown > 0.5;
        if (on && !_shown)
        {
            _strength = WeakestStrike + (1 - WeakestStrike) * _random.NextDouble();
            bool drops = _random.NextDouble() < DropoutChance;
            _dropAt = drops ? _time + 0.05 + 0.2 * _random.NextDouble() : -1;
            _dropUntil = drops ? _dropAt + 0.03 + 0.05 * _random.NextDouble() : -1;
        }
        _shown = on;
        bool dropped = _time >= _dropAt && _time < _dropUntil;
        double target = steady ? 1 : on && !dropped ? _strength * Burn(_time) : Residue;
        double tau = target > _level ? Rise : Fall;
        _level += (target - _level) * (1 - Math.Exp(-Math.Max(delta, 0) / tau));
        return _level;
    }

    // a struck tube's unsteady burn: a quick shallow buzz and a slower, deeper sag
    private double Burn(double t)
        => 1 - 0.08 * (0.5 + 0.5 * Math.Sin(t * Math.Tau * 23 + _buzzPhase)) - 0.12 * (0.5 + 0.5 * Math.Sin(t * Math.Tau * 3.3 + _sagPhase));
}
