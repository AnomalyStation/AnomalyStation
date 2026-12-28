namespace Anomaly.Client.Shared;

/// <summary>Which end of a bed's model the head of one lying on it is at.</summary>
public static class HeadEnds
{
    /// <summary>The yaw from a support model's -Z to its head end (the model unturned); null for a model with no head end of its own.</summary>
    public static float? Turn(string model) => model switch
    {
        "operating_table" or "station_bed" => -MathF.PI / 2,
        "emergency_stretcher" => MathF.PI / 2,
        "morgue_tray" or "crematorium_tray" => 0f,
        // the capsule's raised headrest (stasis_v3_*.glb, Stasis_Head_Backplate) is at its -Z end
        "stasis" => 0f,
        _ => null
    };
}
