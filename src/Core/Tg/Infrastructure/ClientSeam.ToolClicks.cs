using Anomaly.Core.DmShim;

namespace Anomaly.Core.Tg;

public partial class client
{
    /// <summary>The SS14 faithful preset for this connection, set by the two tool click verbs. Also gates the box controls and the level key.</summary>
    [NotHashed]
    public bool tool_click_fallback;
}

public static partial class ClientSeam
{
    /// <summary>DV1083–1085, DV1091: whether <paramref name="who"/> is a player on the SS14 faithful control preset.</summary>
    public static bool Ss14Faithful(mob who) => who?.client is { tool_click_fallback: true };

    /// <summary>DV1083: the verb path the SS14 faithful preset sends to turn its switch on (<see cref="client.tool_click_fallback"/>); a port verb the stat panel never lists.</summary>
    public const string ToolClickFallbackOnVerb = "/mob/proc/tool_click_fallback_on";

    /// <summary>DV1083: the verb path that turns the switch off again.</summary>
    public const string ToolClickFallbackOffVerb = "/mob/proc/tool_click_fallback_off";
}
