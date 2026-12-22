using Anomaly.Client.Shared;
using Anomaly.Core.Motion;
using ImGuiNET;

namespace Anomaly.Client;

// The dev menu's Config tab: tuning numbers of the client's drawing, kept in the options (DevMenuOptions).
public partial class GameScene
{
    private static readonly string[] BedModels = { "station_bed", "emergency_stretcher", "operating_table", "morgue_tray", "stasis", LyingTuning.TableModel };
    private int _bedModel;

    private static void ApplyLyingOptions(DevMenuOptions dev)
    {
        LyingTuning.Reset();
        LyingTuning.Apply(dev.LyingTuning);
    }

    private static void SyncLyingOptions(DevMenuOptions dev) => dev.LyingTuning = LyingTuning.ChangedText();

    private void DrawConfigTab()
    {
        if (!ImGui.CollapsingHeader("Lying creatures", ImGuiTreeNodeFlags.DefaultOpen))
            return;
        ImGui.TextDisabled("A lying body is a card along its axis, rolled toward the eye (DV1721).");
        ImGui.SeparatorText("Card");
        Slider("Lift over the floor (m)", ref LyingTuning.LiftMetres, 0f, 0.3f, "%.3f");
        Slider("Shadow darkness", ref LyingTuning.ShadowOpacity, 0f, 1f);
        Slider("Shadow size", ref LyingTuning.ShadowScale, 0.3f, 2f);
        Slider("Far end raise from afar (deg)", ref LyingTuning.FarRaiseDegrees, 0f, 45f, "%.1f");
        Slider("Far end raise up close (deg)", ref LyingTuning.FarRaiseNearDegrees, 0f, 45f, "%.1f");
        Slider("Up close within (m)", ref LyingTuning.FarRaiseNearMetres, 0f, 20f, "%.1f");
        Slider("From afar beyond (m)", ref LyingTuning.FarRaiseFarMetres, 0f, 30f, "%.1f");
        Slider("Far end raise power", ref LyingTuning.FarRaisePower, 0.5f, 8f, "%.1f");
        ImGui.SeparatorText("Roll toward the viewer (deg)");
        Slider("Humanoids", ref LyingTuning.MaxRollHumanoid, 0f, 90f, "%.0f");
        Slider("Xenomorphs", ref LyingTuning.MaxRollXeno, 0f, 90f, "%.0f");
        Slider("Other creatures", ref LyingTuning.MaxRollOther, 0f, 90f, "%.0f");
        Slider("Side frame from (deg)", ref LyingTuning.SideSwitchDegrees, 10f, 89f, "%.0f");
        Slider("Side hysteresis (deg)", ref LyingTuning.SideHysteresisDegrees, 0f, 20f, "%.1f");
        ImGui.Checkbox("Side frame stands upright", ref LyingTuning.SnapUpright);
        ImGui.Checkbox("On the floor: flat or upright, nothing between", ref LyingTuning.FloorSnap);
        Slider("On the floor: side view from (m)", ref LyingTuning.FloorSideFromMetres, 0f, 30f, "%.1f");
        Slider("Side view distance hysteresis (m)", ref LyingTuning.FloorSideHysteresisMetres, 0f, 3f, "%.2f");
        Slider("On the floor: side view off the axis from (deg)", ref LyingTuning.FloorSideBearingDegrees, 0f, 90f, "%.0f");
        Slider("On the floor: side view up to the eye's height (deg)", ref LyingTuning.FloorSideMaxElevationDegrees, 0f, 90f, "%.0f");
        Slider("Crawling: head raise (deg)", ref LyingTuning.CrawlHeadRaiseDegrees, 0f, 45f, "%.1f");
        Slider("Jolt: side lift (deg)", ref LyingTuning.JoltDegrees, 0f, 60f, "%.0f");
        Slider("Jolt: length (s)", ref LyingTuning.JoltSeconds, 0.1f, 2f, "%.2f");
        ImGui.SeparatorText("Flatten when near");
        ImGui.Checkbox("On the floor too (always on beds)", ref LyingTuning.FlattenOnFloor);
        Slider("Flat within (m)", ref LyingTuning.FlatNearMetres, 0f, 10f);
        Slider("Full roll from (m)", ref LyingTuning.FlatFarMetres, 0f, 16f);
        ImGui.SeparatorText("Crawl");
        Slider("Roll (deg)", ref LyingTuning.CrawlRollDegrees, 0f, 20f, "%.1f");
        Slider("Turn in its plane (deg)", ref LyingTuning.CrawlTiltDegrees, 0f, 20f, "%.1f");
        Slider("Lift a step (m)", ref LyingTuning.CrawlLiftMetres, 0f, 0.2f, "%.3f");
        Slider("Step length (m)", ref LyingTuning.CrawlStepMetres, 0.1f, 3f);
        ImGui.SeparatorText("Eye");
        Slider("Eye toward the head (share)", ref LyingTuning.HeadShare, 0f, 1.2f);
        Slider("Own eye on a bed: toward the head (share)", ref LyingTuning.BedEyeShare, 0f, 1.6f);
        Slider("Own eye on a bed: rise (m)", ref LyingTuning.BedEyeRiseMetres, 0f, 1f, "%.2f");
        Slider("Own eye on a bed: looks down at most (deg)", ref LyingTuning.BedLookDownDegrees, 0f, 89f, "%.0f");
        Slider("Third person: centre toward the head (share)", ref LyingTuning.OrbitHeadShare, 0f, 2f);
        Slider("Third person: centre rise (m)", ref LyingTuning.OrbitRiseMetres, 0f, 1f, "%.2f");
        ImGui.SeparatorText("Beds");
        ImGui.Combo("Bed type", ref _bedModel, BedModels, BedModels.Length);
        string model = BedModels[Math.Clamp(_bedModel, 0, BedModels.Length - 1)];
        BedTuning bed = LyingTuning.Bed(model);
        double along = bed.AlongMetres, height = bed.HeightMetres, tilt = bed.TiltDegrees;
        bool changed = Slider("Offset along (m)", ref along, -0.6f, 0.6f, "%.3f");
        changed |= Slider("Height on it (m)", ref height, -0.1f, 0.4f, "%.3f");
        changed |= Slider("Body tilt (deg)", ref tilt, -10f, 45f, "%.1f");
        if (changed)
            LyingTuning.SetBed(model, new BedTuning(along, height, tilt));
        if (ImGui.Button("Reset lying creatures"))
            LyingTuning.Reset();
    }

    private static bool Slider(string label, ref double value, float min, float max, string format = "%.2f")
    {
        float shown = (float)value;
        if (!ImGui.SliderFloat(label, ref shown, min, max, format))
            return false;
        value = shown;
        return true;
    }
}
