using Anomaly.Client.Shared;
using Anomaly.Core.Motion;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The frames around each correction of a player's prediction: where the server had the body after them and what it told of it, and what the client had thought.
/// <see cref="Note"/> is to be called after each tick.
/// </summary>
internal sealed class PredictionTrace
{
    private readonly RealHeadlessWorld.Player _player;
    private readonly Dictionary<uint, string> _thought = new();
    private readonly List<string> _frames = new();
    private readonly List<(string Text, int At)> _faults = new();

    internal PredictionTrace(RealHeadlessWorld.Player player)
    {
        _player = player;
        player.Client.Replica.OwnStateReceived += own => _frames.Add($"    frame {own.AckedSeq}: {At(own.Motion)}, {Told(own.Params)}; thought {_thought.GetValueOrDefault(own.AckedSeq)}");
        player.Session.LogLine += line => _faults.Add(($"{Leg}: {line}", _frames.Count));
    }

    /// <summary>What the player does now: it stands before the corrections of that time.</summary>
    internal string Leg { get; set; } = "";

    internal int Faults => _faults.Count;

    internal void Note() => _thought[_player.Session.Prediction.NewestSeq] = $"{At(_player.Session.Prediction.Predicted)}, {Told(_player.Session.Prediction.Params)}";

    /// <summary>The corrections of a leg that the test made itself do not count.</summary>
    internal void Forget(string leg) => _faults.RemoveAll(f => f.Text.StartsWith(leg + ":"));

    internal static string At(in MotionState s) => $"({s.X / 256.0:0.00}, {s.Y / 256.0:0.00}, {s.Z}) {s.Height} up {s.Driver}";

    private static string Told(in MotionParams m)
        => $"{(m.CanMove ? "moves" : "held " + m.UnblockTicks)} at {m.TilesPerTick * 256:0.0} drift {m.DriftX} {m.DriftY} {m.DriftZ} push {m.InertiaTilesPerTick * 256:0.0}{(m.HaltsAtHandhold ? " halts" : "")}{(m.SteersByHandhold ? " by hand" : "")}{(m.Floats ? " floats" : "")}";

    public override string ToString() => string.Join("\n", _faults.Select(f => $"{f.Text}\n{string.Join("\n", _frames.Skip(f.At - 4).Take(9))}"));
}
