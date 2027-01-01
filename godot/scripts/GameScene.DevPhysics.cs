using System.Globalization;
using System.Linq;
using Godot;
using ImGuiNET;
using Anomaly.Client.Dev;
using Anomaly.Client.Shared;
using Anomaly.Client.Shared.Dev;
using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Client;

// The dev menu's Physics tab (docs/ai/specs/apps.md 2.17): what the game's physics go by, drawn in the world (Dev/PhysicsView.cs), the numbers of the own body and its corrections,
// a few things to try them with, and what the server spends its ticks on.
public partial class GameScene
{
    /// <summary>The ServerText type of a <c>costs</c> answer (the server's <c>ServerHost.CostsTextType</c>).</summary>
    private const string CostsTextType = "dev_costs";

    /// <summary>The ServerText type of the answer to <c>airfeel</c> (the server's <c>ServerHost.AirFeelTextType</c>).</summary>
    private const string AirFeelTextType = "dev_airfeel";

    /// <summary>The ServerText type of the answer to <c>lookpace</c> (the server's <c>ServerHost.LookPaceTextType</c>).</summary>
    private const string LookPaceTextType = "dev_lookpace";

    private const double AskCostsEvery = 2.0; // seconds
    private const int CorrectionsKept = 5;
    private const int TilesAhead = 3; // tiles in front of the player that the buttons put something

    private PhysicsView _physicsView;
    private (Vector3 At, double Metres)? _aimed; // of what the crosshair is on: the point nearest to the own eye, and how far off it is
    private readonly Queue<string> _corrections = new();
    private string[] _costs = [];
    private double _costsDrawnAt = double.MinValue, _nextCostsAt;
    private float? _handAsked; // where the slider of the hand's reach was put
    private double _handAskedAt;
    private float[] _air; // the server's air settings: seconds, then the pushes on people, creatures, items and objects; null: not known yet
    private bool _airHeld; // a slider of theirs is being dragged
    private double _airDrawnAt = double.MinValue, _nextAirAt;

    private int[] _pace; // the server's budget for looks: items, loose things, near tiles; null: not known yet
    private bool _paceHeld;
    private double _paceDrawnAt = double.MinValue, _nextPaceAt;

    private void BuildPhysicsView()
    {
        _physicsView = new PhysicsView { Name = "PhysicsView" };
        AddChild(_physicsView);
        _consoleModel.Shapes = words => DevAccessAllowed ? _physicsView.Command(words) : "shapes: only for the admins of this server";
        _session.Prediction.Mispredicted += _physicsView.Mark;
        _session.LogLine += line =>
        {
            _corrections.Enqueue(line);
            if (_corrections.Count > CorrectionsKept)
                _corrections.Dequeue();
        };
    }

    private void UpdatePhysicsView(double now, bool hasOwn, RenderPose pose)
    {
        if (now - _costsDrawnAt <= 1.0 && now >= _nextCostsAt)
        {
            _nextCostsAt = now + AskCostsEvery;
            _session.DevCommand("costs");
        }
        if (now - _airDrawnAt <= 1.0 && now >= _nextAirAt)
        {
            _nextAirAt = now + AskCostsEvery;
            _session.DevCommand("airfeel");
        }
        if (now - _paceDrawnAt <= 1.0 && now >= _nextPaceAt)
        {
            _nextPaceAt = now + AskCostsEvery;
            _session.DevCommand("lookpace");
        }
        if (_rig.Camera == null)
            return;
        (int X, int Y, int Z) middle = hasOwn && _rig.Mode != CameraMode.Free ? ((int)MathF.Round(pose.X), (int)MathF.Round(pose.Y), pose.Z) : CameraCell(hasOwn, pose);
        Vector3? eye = hasOwn ? new Vector3(TileSpace.WorldX(pose.X), TileSpace.WorldY(pose.Z) + _session.Camera.EyeHeight + _eyeLift, TileSpace.WorldZ(pose.Y)) : null;
        _physicsView.Update(new PhysicsView.Frame(now, _session, _pickWorld, _map, _entities, MakeRay(_rig.Camera, middle.Z), middle, eye, _aimed), DevAccessAllowed);
    }

    // A costs answer: the tab's while it shows them, else the console's.
    private bool TakeCosts(string list)
    {
        if (App.NowSeconds - _costsDrawnAt > 1.0)
            return false;
        _costs = list.Split('\n');
        return true;
    }

    // The answer to airfeel: the sliders' while they are drawn, else the console's.
    private bool TakeAirFeel(string numbers)
    {
        if (App.NowSeconds - _airDrawnAt > 1.0)
            return false;
        if (!_airHeld && Anomaly.Core.Tg.AirFeel.TryParse(numbers.Split(' '), out Anomaly.Core.Tg.AirFeel feel))
            _air = [feel.Seconds, feel.People, feel.Creatures, feel.Items, feel.Objects];
        return true;
    }

    // The answer to lookpace, as airfeel's.
    private bool TakeLookPace(string numbers)
    {
        if (App.NowSeconds - _paceDrawnAt > 1.0)
            return false;
        if (!_paceHeld && numbers.Split(' ') is { Length: 3 } words)
            _pace = words.Select(word => int.TryParse(word, CultureInfo.InvariantCulture, out int n) ? n : 0).ToArray();
        return true;
    }

    private void DrawPhysicsTab()
    {
        ImGui.PushTextWrapPos(0f);
        float hand = _feed.Replica?.Own.HandReach ?? Anomaly.Core.Tg.Reach.DefaultHand;
        if (ImGui.CollapsingHeader("Set on the server, for everybody", ImGuiTreeNodeFlags.DefaultOpen))
        {
            HandSlider(hand);
            AirSliders();
            PaceSliders();
        }
        if (ImGui.CollapsingHeader("Draw in the world", ImGuiTreeNodeFlags.DefaultOpen))
        {
            int layers = (int)_physicsView.Shown;
            foreach ((PhysicsLayers layer, string title, (Color Colour, string What)[] colours) in PhysicsView.Legend)
            {
                ImGui.CheckboxFlags(title, ref layers, (int)layer);
                if ((layers & (int)layer) == 0)
                    continue;
                ImGui.Indent();
                for (int i = 0; i < colours.Length; i++)
                    Swatch(colours[i].Colour, layer == PhysicsLayers.Reach ? string.Create(CultureInfo.InvariantCulture, $"{PhysicsView.DistancesOf(hand)[i]:0.##} m: {colours[i].What}") : colours[i].What);
                ImGui.Unindent();
            }
            _physicsView.Shown = (PhysicsLayers)layers;
            bool through = _physicsView.ThroughWalls;
            if (ImGui.Checkbox("Draw through walls and things", ref through))
                _physicsView.ThroughWalls = through;
            int radius = _physicsView.Radius;
            if (ImGui.SliderInt("Tiles around you", ref radius, PhysicsView.MinRadius, PhysicsView.MaxRadius))
                _physicsView.Radius = Math.Clamp(radius, PhysicsView.MinRadius, PhysicsView.MaxRadius);
            ImGui.TextDisabled("As your client has them. The server's own, as text in the console:");
            if (ImGui.SmallButton("Shapes near me"))
                OnConsoleSubmitted("shapelist me");
            ImGui.SameLine();
            if (ImGui.SmallButton("Creatures' ways"))
                OnConsoleSubmitted("waylist me");
        }
        if (ImGui.CollapsingHeader("Now", ImGuiTreeNodeFlags.DefaultOpen))
            Lines(PhysicsLines());
        if (ImGui.CollapsingHeader("Corrections by the server", ImGuiTreeNodeFlags.DefaultOpen))
        {
            Lines(PredictionLines());
            foreach (string line in _corrections.Reverse())
                ImGui.TextWrapped(line);
        }
        if (ImGui.CollapsingHeader("Try it", ImGuiTreeNodeFlags.DefaultOpen))
        {
            ImGui.TextDisabled($"{TilesAhead} tiles in front of you");
            if (ImGui.Button("Crate")) RunAhead("spawn /obj/structure/closet/crate {0}");
            ImGui.SameLine();
            if (ImGui.Button("Office chair")) RunAhead("spawn /obj/structure/chair/office {0}");
            ImGui.SameLine();
            if (ImGui.Button("Gust of air")) RunAhead("air add n2 20000 {0}");
            ImGui.SameLine();
            if (ImGui.Button("Black hole")) RunAhead("singularity {0} 250");
            if (ImGui.Button("Gravity off")) OnConsoleSubmitted("gravity me off now");
            ImGui.SameLine();
            if (ImGui.Button("Gravity on")) OnConsoleSubmitted("gravity me on now");
        }
        ImGui.PopTextWrapPos(); // (a table's cells would wrap too)
        if (ImGui.CollapsingHeader("What the server spends its ticks on"))
            DrawCosts();
    }

    // The server is asked when the slider is let go; until its answer is here, the slider stays where it was put.
    private void HandSlider(float hand)
    {
        if (_handAsked is { } asked)
            hand = asked;
        if (ImGui.SliderFloat("Hand's reach", ref hand, Anomaly.Core.Tg.Reach.ShortestHand, Anomaly.Core.Tg.Reach.LongestHand, "%.2f m"))
            _handAsked = MathF.Round(hand * 20f) / 20f;
        if (ImGui.IsItemDeactivatedAfterEdit())
        {
            _handAskedAt = App.NowSeconds;
            OnConsoleSubmitted(string.Create(CultureInfo.InvariantCulture, $"reach {_handAsked ?? hand:0.##}"));
        }
        else if (!ImGui.IsItemActive() && App.NowSeconds > _handAskedAt + 1.0)
            _handAsked = null;
        ImGui.TextDisabled("Metres from the eye to the nearest point of a thing. A long weapon reaches 2 m further, an open window closes 8 m further.");
    }

    // As the hand's: the server is asked when a slider is let go.
    private void AirSliders()
    {
        _airDrawnAt = App.NowSeconds;
        if (_air == null)
            return;
        bool set = false;
        _airHeld = false;
        void Slider(string title, int i, float from, float to, string format)
        {
            if (ImGui.SliderFloat(title, ref _air[i], from, to, format))
                _air[i] = i == 0 ? MathF.Round(_air[i]) : MathF.Round(_air[i] * 20f) / 20f;
            _airHeld |= ImGui.IsItemActive();
            set |= ImGui.IsItemDeactivatedAfterEdit();
        }
        Slider("A breach empties a room in", 0, 0f, 120f, _air[0] < 1f ? "tg's slow pace" : "%.0f s");
        Slider("Wind's push on people", 1, 0f, Anomaly.Core.Tg.AirFeel.StrongestPush, "x%.2f");
        Slider("... on creatures", 2, 0f, Anomaly.Core.Tg.AirFeel.StrongestPush, "x%.2f");
        Slider("... on items", 3, 0f, Anomaly.Core.Tg.AirFeel.StrongestPush, "x%.2f");
        Slider("... on crates, machines and other objects", 4, 0f, Anomaly.Core.Tg.AirFeel.StrongestPush, "x%.2f");
        ImGui.TextDisabled("The seconds are those of a room of 7 x 7 tiles with a hole of one tile. A bigger room takes longer, a bigger hole less.");
        if (!set)
            return;
        _nextAirAt = App.NowSeconds + 1.0; // (an answer that was on its way would put the slider back)
        OnConsoleSubmitted("airfeel " + new Anomaly.Core.Tg.AirFeel(_air[0], _air[1], _air[2], _air[3], _air[4]));
    }

    // How many looks a tick the things in the wind have before they wait, as the air's.
    private void PaceSliders()
    {
        _paceDrawnAt = App.NowSeconds;
        if (_pace == null)
            return;
        bool set = false;
        _paceHeld = false;
        void Slider(string title, int i, int from, int to, string format, ImGuiSliderFlags flags)
        {
            ImGui.SliderInt(title, ref _pace[i], from, to, format, flags);
            _paceHeld |= ImGui.IsItemActive();
            set |= ImGui.IsItemDeactivatedAfterEdit();
        }
        Slider("Looks of items in the wind", 0, 1, Anomaly.Core.Tg.UpdateBudget.MostLooks, "%d a tick", ImGuiSliderFlags.Logarithmic | ImGuiSliderFlags.AlwaysClamp);
        Slider("... of crates and lockers", 1, 1, Anomaly.Core.Tg.UpdateBudget.MostLooks, "%d a tick", ImGuiSliderFlags.Logarithmic | ImGuiSliderFlags.AlwaysClamp);
        Slider("... near you wait the least within", 2, 0, Anomaly.Core.Tg.UpdateBudget.MostNearTiles, "%d tiles", ImGuiSliderFlags.AlwaysClamp);
        ImGui.TextDisabled("When more of them ask how the wind blows, they ask less often: far ones up to four times, near ones twice. All the way to the right none waits.");
        if (!set)
            return;
        _nextPaceAt = App.NowSeconds + 1.0; // (as the air's)
        OnConsoleSubmitted(string.Create(CultureInfo.InvariantCulture, $"lookpace {_pace[0]} {_pace[1]} {_pace[2]}"));
    }

    // A dev command with the place in front of the player in it.
    private void RunAhead(string command)
    {
        int x = (int)MathF.Round(_statsPose.X - MathF.Sin(_rig.Yaw) * TilesAhead), y = (int)MathF.Round(_statsPose.Y + MathF.Cos(_rig.Yaw) * TilesAhead);
        OnConsoleSubmitted(string.Format(CultureInfo.InvariantCulture, command, string.Create(CultureInfo.InvariantCulture, $"{x} {y} {_statsPose.Z}")));
    }

    private IEnumerable<string> PhysicsLines()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        OwnPrediction own = _session.Prediction;
        ReplicaWorld replica = _feed.Replica;
        if (own.Active && replica.Own.HasMotion)
        {
            (float x, float y, int z) = own.RenderPosition(out float height);
            MotionState state = own.Predicted, word = replica.Own.Motion;
            Vector3 speed = _physicsView.OwnSpeed;
            float behind = new Vector2(state.X - word.X, state.Y - word.Y).Length() / MotionMath.SubunitsPerTile * TileSpace.TileSize;
            yield return string.Create(c, $"you: {x:0.00}, {y:0.00}, {z}   {height:0.00} m over its floor   {state.Driver}{(state.Flow.Active ? ", carried by the air or a pull" : "")}");
            yield return string.Create(c, $"speed: {new Vector2(speed.X, speed.Z).Length():0.0} m/s along, {speed.Y:0.0} m/s up");
            yield return string.Create(c, $"the server's last word: {behind:0.00} m from there, {own.Pending} frames ago");
            yield return string.Create(c, $"things your client foretells: {replica.Taken.Count}");
        }
        else
            yield return "you have no body here";
        if (_aimed is var (_, metres))
            yield return string.Create(c, $"crosshair: {metres:0.00} m from your eye, {(metres <= replica.Own.HandReach ? "in reach" : "out of reach")}   {AimedName()}");
    }

    private string AimedName() => _hit.Kind == TargetKind.Entity && _feed.Replica.TryGet(_hit.Id, out ReplicaEntity thing) ? thing.TypePath : _hit.Surface.ToString().ToLowerInvariant();

    private void DrawCosts()
    {
        _costsDrawnAt = App.NowSeconds;
        ImGui.TextDisabled(_costs.Length > 0 ? _costs[0] : "asking the server (its dev commands must be on)");
        if (ImGui.BeginTable("##costs", 3, ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingFixedFit))
        {
            ImGui.TableSetupColumn("average");
            ImGui.TableSetupColumn("worst");
            ImGui.TableSetupColumn("piece");
            ImGui.TableHeadersRow();
            foreach (string line in _costs)
                if (line.Split(" | ") is { Length: 3 } cells)
                {
                    ImGui.TableNextRow();
                    for (int i = 0; i < cells.Length; i++)
                    {
                        ImGui.TableSetColumnIndex(i);
                        ImGui.TextUnformatted(cells[i]);
                    }
                }
            ImGui.EndTable();
        }
        foreach (string line in _costs)
            if (line.StartsWith("slow ", StringComparison.Ordinal))
                ImGui.TextWrapped(line);
    }
}
