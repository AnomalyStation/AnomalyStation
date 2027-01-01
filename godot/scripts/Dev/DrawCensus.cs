using System.Linq;
using System.Text.RegularExpressions;
using Godot;

namespace Anomaly.Client.Dev;

/// <summary>
/// <c>ANOMALY_DRAW_CENSUS=S</c>: S seconds after the game scene started, says where the frame's draw calls come from. Every drawn node
/// is put in a group by where it hangs in the scene and what it is; each group in turn is taken off every render layer for a few frames
/// and the draw calls of the main pass and of the shadow passes are read without it. One <c>[census]</c> line per group goes to the log.
/// Keep the camera still while it runs (a few seconds).
/// </summary>
public sealed partial class DrawCensus : Node
{
    private const int SettleFrames = 6, ReadFrames = 3;

    private readonly double _after;
    private double _time;
    private List<(string Key, List<GeometryInstance3D> Nodes, int Surfaces)> _groups;
    // after the groups: each child of the game scene that runs its own _Process, paused in turn (what redraws the lamps' shadows every frame)
    private List<Node> _paused;
    private List<Light3D> _lights;
    private readonly Dictionary<Node3D, (Transform3D Last, int Moves)> _watched = new();
    private readonly Dictionary<Node3D, float> _step = new(); // the largest change of a moving node between two frames // each shadowed light, its shadow switched off in turn
    private readonly Dictionary<GeometryInstance3D, uint> _layers = new();
    // a casting group a second time, drawn but casting no shadow: if far more shadow draws go than its own, it is what makes the lamps redraw
    private const string NoShadow = " {casting no shadow}";
    private readonly Dictionary<GeometryInstance3D, GeometryInstance3D.ShadowCastingSetting> _casts = new();
    private int _group = -2, _frame;
    private double _visible, _shadow, _total, _baseVisible, _baseShadow, _baseTotal;
    private Rid _viewport;

    public DrawCensus(double after)
    {
        _after = after;
        ProcessMode = ProcessModeEnum.Always; // it reads the paused frames too
    }

    public override void _Process(double delta)
    {
        _time += delta;
        if (_time < _after || _group == int.MaxValue)
            return;
        if (_group == -2)
        {
            Collect();
            _group = -1; // the baseline: nothing hidden
            _frame = 0;
            return;
        }
        _frame++;
        if (_group == -1) // the baseline's frames: what moves while the camera stands still
        {
            foreach (Node3D node in _watched.Keys.ToList())
            {
                if (!IsInstanceValid(node))
                    continue;
                (Transform3D last, int moves) = _watched[node];
                Transform3D now = node.GlobalTransform;
                _watched[node] = (now, moves + (now == last ? 0 : 1));
                if (now != last && moves > 0)
                    _step[node] = Math.Max(_step.GetValueOrDefault(node), Math.Max((now.Origin - last.Origin).Length(), Math.Max((now.Basis.X - last.Basis.X).Length(), (now.Basis.Z - last.Basis.Z).Length())));
            }
        }
        if (_frame > SettleFrames)
        {
            _visible += RenderingServer.ViewportGetRenderInfo(_viewport, RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.DrawCallsInFrame);
            _shadow += RenderingServer.ViewportGetRenderInfo(_viewport, RenderingServer.ViewportRenderInfoType.Shadow, RenderingServer.ViewportRenderInfo.DrawCallsInFrame);
            _total += RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame);
        }
        if (_frame < SettleFrames + ReadFrames)
            return;
        (double visible, double shadow, double total) = (_visible / ReadFrames, _shadow / ReadFrames, _total / ReadFrames);
        if (_group == -1)
        {
            (_baseVisible, _baseShadow, _baseTotal) = (visible, shadow, total);
            foreach ((Node3D node, (Transform3D at, int moves)) in _watched.Where(kv => kv.Value.Moves > 1 && IsInstanceValid(kv.Key)))
                GD.Print($"[census] moved in {moves - 1} of {SettleFrames + ReadFrames - 1} still frames (largest step {_step.GetValueOrDefault(node):g3}): {node.GetClass()} {node.GetPath()} at tile ({at.Origin.X / Shared.TileSpace.TileSize:0.0}, {at.Origin.Z / Shared.TileSpace.TileSize:0.0}), layers {(node as VisualInstance3D)?.Layers:X}, casts {(node as GeometryInstance3D)?.CastShadow}");
            GD.Print($"[census] baseline: total {total:0} draws (main pass {visible:0}, shadows {shadow:0}, other viewports and 2D {total - visible - shadow:0}); {_groups.Sum(g => g.Nodes.Count)} drawn nodes in {_groups.Count} groups");
        }
        else if (_group > _groups.Count + _paused.Count)
        {
            Light3D light = _lights[_group - _groups.Count - _paused.Count - 1];
            if (IsInstanceValid(light)) // (one that went out since: the viewer moved)
            {
                light.ShadowEnabled = true;
                Vector3 at = light.GlobalPosition;
                GD.Print($"[census] main {_baseVisible - visible,6:0} shadow {_baseShadow - shadow,6:0} total {_baseTotal - total,6:0} | shadow of {light.GetClass()} at tile ({at.X / Shared.TileSpace.TileSize:0.0}, {at.Z / Shared.TileSpace.TileSize:0.0}) height {at.Y:0.00} range {(light as OmniLight3D)?.OmniRange ?? (light as SpotLight3D)?.SpotRange ?? 0:0.0} m, parent {light.GetParent().GetPath()}");
            }
        }
        else if (_group == _groups.Count + _paused.Count)
        {
            GetTree().Paused = false;
            GD.Print($"[census] main {_baseVisible - visible,6:0} shadow {_baseShadow - shadow,6:0} total {_baseTotal - total,6:0} | the whole game paused (nothing of ours runs)");
        }
        else if (_group >= _groups.Count)
        {
            Node node = _paused[_group - _groups.Count];
            node.ProcessMode = ProcessModeEnum.Inherit;
            GD.Print($"[census] main {_baseVisible - visible,6:0} shadow {_baseShadow - shadow,6:0} total {_baseTotal - total,6:0} | paused {node.GetPath()}");
        }
        else
        {
            (string key, List<GeometryInstance3D> nodes, int surfaces) = _groups[_group];
            foreach (GeometryInstance3D node in nodes)
            {
                if (!IsInstanceValid(node))
                    continue;
                if (key.EndsWith(NoShadow))
                    node.CastShadow = _casts[node];
                else
                    node.Layers = _layers[node];
            }
            GD.Print($"[census] main {_baseVisible - visible,6:0} shadow {_baseShadow - shadow,6:0} total {_baseTotal - total,6:0} | nodes {nodes.Count,5} surfaces {surfaces,6} | {key}");
        }
        _group++;
        _frame = 0;
        _visible = _shadow = _total = 0;
        if (_group == _groups.Count + _paused.Count)
        {
            GetTree().Paused = true;
            return;
        }
        if (_group > _groups.Count + _paused.Count && _group <= _groups.Count + _paused.Count + _lights.Count)
        {
            if (IsInstanceValid(_lights[_group - _groups.Count - _paused.Count - 1]))
                _lights[_group - _groups.Count - _paused.Count - 1].ShadowEnabled = false;
            return;
        }
        if (_group > _groups.Count + _paused.Count)
        {
            _group = int.MaxValue;
            GD.Print("[census] done");
            return;
        }
        if (_group >= _groups.Count)
        {
            _paused[_group - _groups.Count].ProcessMode = ProcessModeEnum.Disabled;
            return;
        }
        bool castOnly = _groups[_group].Key.EndsWith(NoShadow);
        foreach (GeometryInstance3D node in _groups[_group].Nodes)
        {
            if (!IsInstanceValid(node))
                continue;
            if (castOnly)
                node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            else
                node.Layers = 0;
        }
    }

    private void Collect()
    {
        _viewport = GetTree().Root.GetViewportRid();
        var groups = new Dictionary<string, (List<GeometryInstance3D> Nodes, int Surfaces)>();
        int lights = 0, shadowed = 0;
        _lights = new List<Light3D>();
        var viewports = new List<string>();
        void Walk(Node node, string path, int depth)
        {
            if (node is Node3D { Visible: false } or CanvasItem { Visible: false })
                return;
            string name = Regex.Replace(node.Name.ToString(), @"[@\d_\-,]+", string.Empty);
            if (depth <= 4)
                path = path + "/" + name;
            if (node is VisualInstance3D seen)
                _watched[seen] = (default, 0);
            if (node is Light3D light)
            {
                lights++;
                if (light.ShadowEnabled)
                {
                    shadowed++;
                    _lights.Add(light);
                }
            }
            if (node is SubViewport sub)
                viewports.Add($"{path}({sub.RenderTargetUpdateMode})");
            if (node is GeometryInstance3D geometry && geometry.Layers != 0)
            {
                int surfaces = geometry switch
                {
                    MeshInstance3D m => m.Mesh?.GetSurfaceCount() ?? 0,
                    MultiMeshInstance3D m => m.Multimesh?.Mesh?.GetSurfaceCount() ?? 0,
                    _ => 1,
                };
                string own = depth > 4 && geometry is MultiMeshInstance3D ? "/" + name : string.Empty;
                string key = $"{path}{own} [{geometry.GetClass()}{(geometry.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off ? string.Empty : ", casts")}]";
                if (!groups.TryGetValue(key, out var group))
                    group = (new List<GeometryInstance3D>(), 0);
                group.Nodes.Add(geometry);
                groups[key] = (group.Nodes, group.Surfaces + surfaces);
                _layers[geometry] = geometry.Layers;
                _casts[geometry] = geometry.CastShadow;
            }
            foreach (Node child in node.GetChildren())
                Walk(child, path, depth + 1);
        }
        Walk(GetTree().Root, string.Empty, 0);
        _paused = GetParent().GetChildren().Where(n => n != this && n.ProcessMode == ProcessModeEnum.Inherit).ToList();
        _groups = groups.Select(kv => (kv.Key, kv.Value.Nodes, kv.Value.Surfaces)).OrderByDescending(g => g.Surfaces).ToList();
        _groups.AddRange(_groups.Where(g => g.Key.Contains(", casts]")).Select(g => (g.Key + NoShadow, g.Nodes, g.Surfaces)).ToList());
        GD.Print($"[census] lights {lights} (shadowed {shadowed}); sub viewports: {(viewports.Count == 0 ? "none" : string.Join(", ", viewports))}");
    }
}
