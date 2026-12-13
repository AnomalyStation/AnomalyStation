namespace Anomaly.Client.Shared;

// DEVIATION(DV1098): the advanced sliders remain multipliers around their original 70% and 105%
// defaults. HudUnit already includes the screen height, global HUD adjustment and overall size.
internal static class StatusIcons
{
    internal static float Vitals(HudMetrics metrics) => UiTokens.HudUnit(metrics) * (metrics.VitalsScale / 0.70f);
    internal static float Buttons(HudMetrics metrics) => UiTokens.HudUnit(metrics) * (metrics.CornerScale / 1.05f);
    internal static float Side(HudSizes sizes, string id, float pixels)
        => Math.Max(1f, MathF.Round(pixels * (sizes?.IconPercent(id) ?? 100) / 100f, MidpointRounding.AwayFromZero));

    internal static bool CustomVitals(HudSizes sizes) => sizes != null && (!sizes.Legacy
        || sizes.IconPercent("doll") != 100 || sizes.IconPercent("health") != 100
        || sizes.IconPercent("mood") != 100 || sizes.IconPercent("stamina") != 100);

    internal static bool CustomCorner(HudSizes sizes) => sizes != null && (!sizes.Legacy
        || sizes.IconPercent("move") != 100 || sizes.IconPercent("combat") != 100 || sizes.IconPercent("zone") != 100
        || sizes.IconPercent("pull") != 100 || sizes.IconPercent("rest") != 100 || sizes.IconPercent("resist") != 100);

    internal static bool CustomRow(HudSizes sizes) => CustomVitals(sizes) || sizes != null && (
        sizes.IconPercent("move") != 100 || sizes.IconPercent("combat") != 100 || sizes.IconPercent("pull") != 100
        || sizes.IconPercent("throw") != 100 || sizes.IconPercent("rest") != 100 || sizes.IconPercent("resist") != 100
        || sizes.IconPercent("drop") != 100 || sizes.IconPercent("swap") != 100);

    internal static string KeyId(TgKeyButton key) => key switch
    {
        TgKeyButton.Run => "move",
        TgKeyButton.Pull => "pull",
        TgKeyButton.Throw => "throw",
        TgKeyButton.Rest => "rest",
        TgKeyButton.Resist => "resist",
        TgKeyButton.Drop => "drop",
        TgKeyButton.Swap => "swap",
        _ => throw new ArgumentOutOfRangeException(nameof(key)),
    };
}
