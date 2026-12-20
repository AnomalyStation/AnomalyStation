using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text;

namespace Anomaly.Core.Motion;

/// <summary>How a lying bed's patient lies on one bed model (<see cref="LyingTuning.Bed"/>).</summary>
public readonly record struct BedTuning(double AlongMetres, double HeightMetres, double TiltDegrees);

/// <summary>
/// DEVIATION(DV1721): the numbers of the lying card's pose (<see cref="LyingPose"/>), the crawl's sway and the lying eye; the dev menu's Config tab
/// edits them live (the client keeps them in its options as <see cref="ToText"/>). Plain fields so a slider can bind them by reference.
/// </summary>
public static class LyingTuning
{
    /// <summary>The card's lift over the floor, metres (a gap for its shadow).</summary>
    public static double LiftMetres = 0.05;
    /// <summary>The shadow under a lying body: its darkness (0 none) and its size against the body's.</summary>
    public static double ShadowOpacity = 0.9, ShadowScale = 1.24;
    /// <summary>The roll limits toward the viewer, degrees.</summary>
    public static double MaxRollHumanoid = 15, MaxRollXeno = 15, MaxRollOther = 15;
    /// <summary>A humanoid seen past this roll shows its side frame, with this hysteresis either way; then it stands upright (SnapUpright).</summary>
    public static double SideSwitchDegrees = 50, SideHysteresisDegrees = 3;
    public static bool SnapUpright = true;
    /// <summary>On a bed (and on the floor too with FlattenOnFloor) the roll fades out from FlatFarMetres to nothing at FlatNearMetres.</summary>
    public static double FlatNearMetres = 0, FlatFarMetres = 6.07;
    public static bool FlattenOnFloor;
    /// <summary>Seen along the body, its far end is raised by up to this, as the alignment to the power FarRaisePower.</summary>
    public static double FarRaiseDegrees = 10, FarRaisePower = 3;
    /// <summary>The far end's raise is FarRaiseNearDegrees at FarRaiseNearMetres or nearer, growing to FarRaiseDegrees at FarRaiseFarMetres.</summary>
    public static double FarRaiseNearDegrees = 4, FarRaiseNearMetres = 2, FarRaiseFarMetres = 8;
    /// <summary>On the floor a body shows its side only from this far (metres, with this hysteresis); nearer, its back or its front.</summary>
    public static double FloorSideFromMetres = 3, FloorSideHysteresisMetres = 0.5;
    /// <summary>On the floor a body shows its side only to an eye this low over it (degrees above the floor, with SideHysteresisDegrees).</summary>
    public static double FloorSideMaxElevationDegrees = 30;
    /// <summary>On the floor a body shows its side only to an eye this far off its axis (degrees, with SideHysteresisDegrees).</summary>
    public static double FloorSideBearingDegrees = 45;
    /// <summary>A crawling body lifts its head this much (degrees), in place of the far end's raise.</summary>
    public static double CrawlHeadRaiseDegrees = 8;
    /// <summary>A jolt (a hit, being carried off) lifts the side it came from by up to this much (degrees), over JoltSeconds.</summary>
    public static double JoltDegrees = 15, JoltSeconds = 0.35;
    /// <summary>On the floor the card is flat (seen from the ends or above) or upright on its side (seen from the side past SideSwitchDegrees),
    /// nothing in between; off, it rolls toward the eye as on a bed.</summary>
    public static bool FloorSnap = true;
    /// <summary>The crawl's sway at full crawl: the roll about the axis, the turn in the card's plane, the lift once a step.</summary>
    public static double CrawlRollDegrees = 5, CrawlTiltDegrees = 4, CrawlLiftMetres = 0.03;
    /// <summary>The distance crawled per step (a step every pi of the phase).</summary>
    public static double CrawlStepMetres = 0.9;
    /// <summary>The lying eye: this share of the body's half length ahead of its middle, toward the head.</summary>
    public static double HeadShare = 0.7;
    /// <summary>The own eye lying on a bed, over the still body: this share of its half length toward the head (at the face), this high over
    /// the usual lying eye.</summary>
    public static double BedEyeShare = 0.75, BedEyeRiseMetres = 0.05;
    /// <summary>Lying on a bed, the own view looks down at most this far (degrees below level): toward the feet, not onto its own face.</summary>
    public static double BedLookDownDegrees = 50;
    /// <summary>The third-person view of the own lying body centres this share of its half length toward the head (past 1: ahead of it),
    /// this high over the surface it lies on.</summary>
    public static double OrbitHeadShare = 1.2, OrbitRiseMetres = 0.15;

    private static readonly Dictionary<string, BedTuning> Beds = new(StringComparer.Ordinal);

    /// <summary>The tuning of a bed model (a table has none: "table"); a model never tuned lies at DefaultBed.</summary>
    public static BedTuning Bed(string model)
        => Beds.TryGetValue(model ?? TableModel, out BedTuning bed) ? bed : DefaultBed(model);

    public static void SetBed(string model, BedTuning bed) => Beds[model ?? TableModel] = bed;

    /// <summary>The key of a table's top, which has no model.</summary>
    public const string TableModel = "table";

    /// <summary>A bed's head end rises at its pillow; a table, a stretcher and a morgue tray are flat.</summary>
    public static BedTuning DefaultBed(string model) => model switch
    {
        "station_bed" => new BedTuning(0, 0.02, 1.8),
        "emergency_stretcher" => new BedTuning(0, 0.02, 1.6),
        "operating_table" => new BedTuning(0, 0.02, 7.4),
        _ => new BedTuning(0, 0.02, 0),
    };

    private static readonly (string Name, Func<double> Get, Action<double> Set)[] Numbers =
    {
        ("lift", () => LiftMetres, v => LiftMetres = v),
        ("shadow_opacity", () => ShadowOpacity, v => ShadowOpacity = v),
        ("shadow_scale", () => ShadowScale, v => ShadowScale = v),
        ("max_roll_humanoid", () => MaxRollHumanoid, v => MaxRollHumanoid = v),
        ("max_roll_xeno", () => MaxRollXeno, v => MaxRollXeno = v),
        ("max_roll_other", () => MaxRollOther, v => MaxRollOther = v),
        ("side_switch", () => SideSwitchDegrees, v => SideSwitchDegrees = v),
        ("side_hysteresis", () => SideHysteresisDegrees, v => SideHysteresisDegrees = v),
        ("snap_upright", () => SnapUpright ? 1 : 0, v => SnapUpright = v != 0),
        ("floor_snap", () => FloorSnap ? 1 : 0, v => FloorSnap = v != 0),
        ("far_raise_near", () => FarRaiseNearDegrees, v => FarRaiseNearDegrees = v),
        ("far_raise_near_m", () => FarRaiseNearMetres, v => FarRaiseNearMetres = v),
        ("far_raise_far_m", () => FarRaiseFarMetres, v => FarRaiseFarMetres = v),
        ("floor_side_from", () => FloorSideFromMetres, v => FloorSideFromMetres = v),
        ("floor_side_hysteresis", () => FloorSideHysteresisMetres, v => FloorSideHysteresisMetres = v),
        ("floor_side_bearing", () => FloorSideBearingDegrees, v => FloorSideBearingDegrees = v),
        ("floor_side_max_elevation", () => FloorSideMaxElevationDegrees, v => FloorSideMaxElevationDegrees = v),
        ("crawl_head_raise", () => CrawlHeadRaiseDegrees, v => CrawlHeadRaiseDegrees = v),
        ("jolt", () => JoltDegrees, v => JoltDegrees = v),
        ("jolt_seconds", () => JoltSeconds, v => JoltSeconds = v),
        ("flat_near", () => FlatNearMetres, v => FlatNearMetres = v),
        ("flat_far", () => FlatFarMetres, v => FlatFarMetres = v),
        ("flatten_on_floor", () => FlattenOnFloor ? 1 : 0, v => FlattenOnFloor = v != 0),
        ("far_raise", () => FarRaiseDegrees, v => FarRaiseDegrees = v),
        ("far_raise_power", () => FarRaisePower, v => FarRaisePower = v),
        ("crawl_roll", () => CrawlRollDegrees, v => CrawlRollDegrees = v),
        ("crawl_tilt", () => CrawlTiltDegrees, v => CrawlTiltDegrees = v),
        ("crawl_lift", () => CrawlLiftMetres, v => CrawlLiftMetres = v),
        ("crawl_step", () => CrawlStepMetres, v => CrawlStepMetres = v),
        ("head_share", () => HeadShare, v => HeadShare = v),
        ("bed_eye_share", () => BedEyeShare, v => BedEyeShare = v),
        ("bed_eye_rise", () => BedEyeRiseMetres, v => BedEyeRiseMetres = v),
        ("bed_look_down", () => BedLookDownDegrees, v => BedLookDownDegrees = v),
        ("orbit_head_share", () => OrbitHeadShare, v => OrbitHeadShare = v),
        ("orbit_rise", () => OrbitRiseMetres, v => OrbitRiseMetres = v),
    };

    /// <summary>Every value as "name=value" pairs joined by ';' (beds as "bed.MODEL=along,height,tilt"), as <see cref="Apply"/> reads them.</summary>
    public static string ToText()
    {
        var text = new StringBuilder();
        foreach ((string name, Func<double> get, _) in Numbers)
            text.Append(name).Append('=').Append(get().ToString("0.####", CultureInfo.InvariantCulture)).Append(';');
        foreach ((string model, BedTuning bed) in Beds.OrderBy(b => b.Key, StringComparer.Ordinal))
            text.Append("bed.").Append(model).Append('=').Append(string.Join(',', new[] { bed.AlongMetres, bed.HeightMetres, bed.TiltDegrees }
                .Select(v => v.ToString("0.####", CultureInfo.InvariantCulture)))).Append(';');
        return text.ToString();
    }

    /// <summary>
    /// Only the values that differ from the shipped ones, in <see cref="ToText"/>'s form: what the options keep, so a new shipped value still
    /// reaches a player who never changed it.
    /// </summary>
    public static string ChangedText()
    {
        var shipped = new HashSet<string>(Defaults.Split(';', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
        return string.Concat(ToText().Split(';', StringSplitOptions.RemoveEmptyEntries).Where(p => !shipped.Contains(p)).Select(p => p + ";"));
    }

    /// <summary>Sets what <paramref name="text"/> names (<see cref="ToText"/>'s form); an unknown or malformed pair is skipped.</summary>
    public static void Apply(string text)
    {
        if (string.IsNullOrEmpty(text))
            return;
        foreach (string pair in text.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = pair.IndexOf('=');
            if (eq > 0)
                TrySet(pair[..eq].Trim(), pair[(eq + 1)..].Trim());
        }
    }

    /// <summary>Sets one value by its <see cref="ToText"/> name (the dev command's form too); false when the name or the value is not one.</summary>
    public static bool TrySet(string name, string value)
    {
        if (name.StartsWith("bed.", StringComparison.Ordinal))
        {
            string[] parts = value.Split(',');
            if (name.Length <= 4 || parts.Length != 3 || !Number(parts[0], out double along) || !Number(parts[1], out double height) || !Number(parts[2], out double tilt))
                return false;
            SetBed(name[4..], new BedTuning(along, height, tilt));
            return true;
        }
        foreach ((string known, _, Action<double> set) in Numbers)
        {
            if (known == name && Number(value, out double number))
            {
                set(number);
                return true;
            }
        }
        return false;
    }

    /// <summary>Back to the shipped values.</summary>
    public static void Reset()
    {
        string defaults = Defaults;
        Beds.Clear();
        Apply(defaults);
    }

    private static readonly string Defaults = ToText();

    private static bool Number(string text, out double value)
        => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
}
