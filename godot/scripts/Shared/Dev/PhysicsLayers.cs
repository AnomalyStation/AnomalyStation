namespace Anomaly.Client.Shared.Dev;

/// <summary>
/// What the dev menu's Physics tab draws in the world around the player (docs/ai/specs/apps.md 2.17). The names are the console's words (<c>shapes hit ways</c>) and
/// the saved setting's.
/// </summary>
[Flags]
public enum PhysicsLayers
{
    Off = 0,

    /// <summary>The boxes and pictures that the crosshair, a shot and a hand meet.</summary>
    Hit = 1,

    /// <summary>The boxes that bodies and loose things stop at, climb and step over.</summary>
    Walk = 2,

    Both = Hit | Walk,

    /// <summary>The bodies where the own prediction meets them, the server's last word of the own one, and what the client foretells.</summary>
    Bodies = 4,

    /// <summary>How far a hand and a long weapon get, and how far off is what the crosshair is on.</summary>
    Reach = 8,

    /// <summary>Where everything that moves was drawn lately, and the flights the server announced.</summary>
    Paths = 16,

    /// <summary>The ways of the creatures that walk somewhere.</summary>
    Ways = 32,

    /// <summary>Where the server had the own body elsewhere than foretold.</summary>
    Corrections = 64,

    All = 127,
}

/// <summary>The layers as words.</summary>
public static class PhysicsLayerWords
{
    /// <summary>Reads names separated by spaces or commas, in any case.</summary>
    public static bool TryParse(string text, out PhysicsLayers layers)
        => Enum.TryParse(string.Join(',', (text ?? "").Split([' ', ','], StringSplitOptions.RemoveEmptyEntries)), ignoreCase: true, out layers) && (layers & ~PhysicsLayers.All) == 0;

    /// <summary>The names separated by commas, as <see cref="TryParse"/> reads them.</summary>
    public static string Text(PhysicsLayers layers) => layers.ToString().Replace(" ", "").ToLowerInvariant();
}
