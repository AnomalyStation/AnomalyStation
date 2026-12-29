namespace Anomaly.Client.Shared;

/// <summary>Metres above the floor, heading of the prone raster, trimmed half-extents and face height above its support.</summary>
public readonly record struct ProneOrbit(float Support, float Yaw, (float Length, float Width) HalfSize, float FaceHeight);

/// <summary>Third-person look point relative to the followed support, before wall and ceiling probes.</summary>
public static class OrbitFraming
{
    public const float AimLead = 1.5f, LookHeight = 0.6f, LevelHeight = 1.6f, MaxDown = 1.45f, Probe = 0.2f, ProbeStep = 0.1f;
    private const float LeadFadeFrom = 0.8f;

    // Under a low ceiling: how far behind the body the camera still hangs, metres, looking down by up to 45 degrees (and farther the more level it looks: it gives up no more
    // than NearLevel of its height over the body); how low the look point goes before it comes nearer.
    private const float Behind = 0.6f, NearLevel = 0.25f, Low = 0.5f;

    public static float LeadAt(float down)
    {
        float t = Math.Clamp((down - LeadFadeFrom) / (MaxDown - LeadFadeFrom), 0f, 1f);
        return AimLead * (1f - t * t * (3f - 2f * t));
    }

    public static (float Ahead, float Height, float Shoulder) Target(float down, ProneOrbit? patient,
        (float X, float Y, float Z) offset, float yaw, float roomHeight, bool steady = false)
    {
        // DV1107: the station AI's eye is the pivot itself, so turning swings the view round the eye, not round a point ahead and aside of it
        if (steady)
            return (0f, LevelHeight + offset.Y, 0f);
        float lead = LeadAt(down);
        float shoulder = offset.X * lead / AimLead, drop = AimLead * MathF.Tan(down);
        if (patient is not { } body)
            return (lead + offset.Z, Math.Clamp(LevelHeight - drop, LookHeight, LevelHeight + 0.3f) + offset.Y, shoulder);

        // DV127: aim just above the picture. Keep the first probe clear of the floor even with a low custom offset.
        float minimum = Math.Clamp(0.325f - body.Support, 0.24f, 0.325f);
        float height = Math.Clamp(LookHeight - drop, minimum, LevelHeight + 0.3f) + offset.Y;
        height = MathF.Max(height, Probe + 0.01f - body.Support);

        // Project both axes of the trimmed mask. In an oblique view the near corner is closer than
        // either axis alone suggests. The side view already accommodates the width, so use the extra
        // squared span (length + width)^2 - width^2 in the angular midpoint correction.
        float length = body.HalfSize.Length * MathF.Abs(MathF.Sin(body.Yaw - yaw));
        float width = body.HalfSize.Width * MathF.Abs(MathF.Cos(body.Yaw - yaw));
        float extra = length * (length + 2f * width);
        float room = MathF.Max(Probe, roomHeight - Probe - body.Support - body.FaceHeight);
        float sine = MathF.Sin(2f * down);
        float back = Math.Clamp(extra * sine / (room + MathF.Sqrt(room * room + extra * sine * sine)), 0f, 0.35f);
        return (offset.Z - back, height, shoulder);
    }

    /// <summary>How far up over the feet a ceiling matters to <see cref="Under"/>, metres.</summary>
    public static float RoomNeeded(float down, float ahead, float height) => height + Probe + Math.Max(0f, ahead * MathF.Tan(down)) + UnderCeiling(down);

    // How far below the ceiling, less the probe, the camera's line passes over the body: the camera meets it that much farther back.
    private static float UnderCeiling(float down)
    {
        float slope = Math.Max(0f, MathF.Tan(down));
        return Math.Max(Behind * LeadAt(down) / AimLead * slope, Math.Min(NearLevel, 2f * slope));
    }

    /// <summary>
    /// The look point (metres ahead of the body and over its feet) in a room that is <paramref name="room"/> metres high over the feet. The camera hangs on the line that goes
    /// back and up from it. Under a low ceiling the point comes down and then nearer, until that line passes over the body well below the ceiling: with the point of a high
    /// room the line would start above the ceiling, and the camera look out of the floor of the next level.
    /// </summary>
    public static (float Ahead, float Height) Under(float room, float down, float ahead, float height)
    {
        float slope = MathF.Tan(down);
        if (slope <= 0f)
            return (ahead, Math.Min(height, room - Probe));
        float over = Math.Min(height + ahead * slope, room - Probe - UnderCeiling(down)), low = Math.Min(height, Low);
        return over < low ? (Math.Min(ahead, 0f), Math.Max(over, Math.Min(room - Probe, 0.3f))) : (Math.Min(ahead, (over - low) / slope), Math.Clamp(over - ahead * slope, low, height));
    }

    /// <summary>When the full orbit origin is blocked, retract both horizontal offsets together toward the open cell.</summary>
    public static float ClearFraction(Func<float, bool> blocked)
    {
        for (int step = 7; step > 0; step--)
            if (!blocked(step / 8f))
                return step / 8f;
        return 0f;
    }
}
