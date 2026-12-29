namespace Anomaly.Protocol;

// Protocol version 136 (docs/ai/specs/protocol.md section 140): how far a hand reaches is a setting of the server, which its dev command changes while it runs.

public sealed partial class OwnBlock
{
    /// <summary>Version 136: how far a hand reaches from the eye unless the server says otherwise, centimetres.</summary>
    public const int DefaultHandReachCm = 200;

    /// <summary>Version 136: the shortest and the longest <see cref="HandReachCm"/>.</summary>
    public const int MinHandReachCm = 100, MaxHandReachCm = 600;

    /// <summary>Version 136: how far a hand reaches from the eye, centimetres; on the wire only when it is not <see cref="DefaultHandReachCm"/>.</summary>
    public int HandReachCm { get; set; } = DefaultHandReachCm;
}
