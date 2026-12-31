using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using Godot;

namespace Anomaly.Client.Dev;

/// <summary>
/// A hitch probe (env <c>ANOMALY_FRAMEPROBE=1</c>, threshold in ms by <c>ANOMALY_FRAMEPROBE_MS</c>, default 40; the summary leaves out the first
/// <c>ANOMALY_FRAMEPROBE_SKIP</c> seconds after the world is shown, default 0): the per-frame time of named
/// script sections, and for every frame longer than the threshold one log line with the sections, the engine's process time and the
/// rest (rendering, uploads, pipeline compiles). With the Tracy profiler on (<see cref="Tracy"/>) every section is a zone and each frame
/// sends the frame mark and the engine's counters as plots. Off, every call is one branch.
/// </summary>
public static class FrameProbe
{
    public static readonly bool On = System.Environment.GetEnvironmentVariable("ANOMALY_FRAMEPROBE") == "1";
    private static readonly double ThresholdMs = double.TryParse(System.Environment.GetEnvironmentVariable("ANOMALY_FRAMEPROBE_MS"), out double t) ? t : 40;
    private static readonly double SkipSeconds = double.TryParse(System.Environment.GetEnvironmentVariable("ANOMALY_FRAMEPROBE_SKIP"), out double s) ? s : 0;
    private static readonly Dictionary<string, (double Ms, int Count)> Sections = new();
    private static long _frameStart;
    private static ulong _frame;
    private static (int Gen0, int Gen1, int Gen2) _gc;
    private static double _lastFrameMs;

    public readonly struct Section : IDisposable
    {
        private readonly string _name;
        private readonly string _what;
        private readonly long _start;
        private readonly long _allocated;
        private readonly Tracy.Zone _zone;

        public Section(string name, string what = null)
        {
            _name = name;
            _what = what;
            _start = Stopwatch.GetTimestamp();
            _allocated = On ? GC.GetAllocatedBytesForCurrentThread() : 0;
            _zone = Tracy.Begin(name);
            if (what != null)
                Tracy.Text(_zone, what);
        }

        public void Dispose()
        {
            if (_name == null)
                return;
            Tracy.End(_zone);
            if (!On)
                return;
            double ms = Stopwatch.GetElapsedTime(_start).TotalMilliseconds;
            RunAllocated.TryGetValue(_name, out long bytes);
            RunAllocated[_name] = bytes + GC.GetAllocatedBytesForCurrentThread() - _allocated;
            if (_what != null)
            {
                Item(_name, _what, ms);
                return;
            }
            Sections.TryGetValue(_name, out var v);
            Sections[_name] = (v.Ms + ms, v.Count + 1);
        }
    }

    static FrameProbe()
    {
        if (On)
            Anomaly.Client.Shared.Icons.IconLibrary.ProbeLoaded += (resource, ms) =>
            {
                if (!resource.EndsWith("(background)", StringComparison.Ordinal)) // a worker thread's: not this frame's time
                    Add("icon load", ms);
                if (ms > 3)
                    GD.Print($"[frameprobe] icon {resource} loaded in {ms:0.0} ms");
            };
    }

    public static Section Scope(string name) => On || Tracy.On ? new Section(name) : default;

    /// <summary>One item of a budgeted queue (<see cref="Item"/>), measured over the scope: in Tracy a zone named by the queue, with the item as its text.</summary>
    public static Section Measure(string queue, string what) => On || Tracy.On ? new Section(queue, what) : default;

    /// <summary>Adds <paramref name="ms"/> to a section measured elsewhere.</summary>
    public static void Add(string name, double ms, int count = 1)
    {
        if (!On)
            return;
        Sections.TryGetValue(name, out var v);
        Sections[name] = (v.Ms + ms, v.Count + count);
    }

    /// <summary>Called first in the game scene's frame: closes the last frame (logged when it was long) and opens this one.</summary>
    public static void BeginFrame()
    {
        if (Tracy.On)
            TracyFrame();
        if (!On)
            return;
        long now = Stopwatch.GetTimestamp();
        if (_frameStart != 0)
        {
            double wall = _lastFrameMs = Stopwatch.GetElapsedTime(_frameStart, now).TotalMilliseconds;
            if (wall >= ThresholdMs)
            {
                var sb = new StringBuilder();
                double scripts = 0;
                sb.Append($"[frameprobe] frame {_frame}: {wall:0.0} ms;");
                var list = new List<KeyValuePair<string, (double Ms, int Count)>>(Sections);
                list.Sort((a, b) => b.Value.Ms.CompareTo(a.Value.Ms));
                foreach (var kv in list)
                {
                    if (!kv.Key.Contains('/'))
                        scripts += kv.Value.Ms;
                    if (kv.Value.Ms >= 0.5)
                        sb.Append($" {kv.Key} {kv.Value.Ms:0.0}" + (kv.Value.Count > 1 ? $"x{kv.Value.Count}" : ""));
                }
                double process = Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000;
                sb.Append($"; top-level sections {scripts:0.0}, engine process {process:0.0}, rest {wall - scripts:0.0}");
                sb.Append($"; objects {Performance.GetMonitor(Performance.Monitor.ObjectNodeCount)} nodes, draws {Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame)}");
                sb.Append($"; gc {GC.CollectionCount(0) - _gc.Gen0}/{GC.CollectionCount(1) - _gc.Gen1}/{GC.CollectionCount(2) - _gc.Gen2}");
                // what the engine's share may be: pipelines compiled (canvas/mesh/surface/draw/specialization), the main thread's JIT, the GC's pauses
                sb.Append("; pipelines ");
                for (int i = 0; i < PipelineMonitors.Length; i++)
                    sb.Append(i == 0 ? "" : "/").Append((long)Performance.GetMonitor(PipelineMonitors[i]) - _framePipelines[i]);
                sb.Append($", jit {(System.Runtime.JitInfo.GetCompilationTime(currentThread: true) - _frameJit).TotalMilliseconds:0.0} ms")
                    .Append($" ({System.Runtime.JitInfo.GetCompiledMethodCount(currentThread: true) - _frameJitMethods} methods, {System.Runtime.JitInfo.GetCompiledMethodCount()} in all)");
                sb.Append($", gc pause {(GC.GetTotalPauseDuration() - _frameGcPause).TotalMilliseconds:0.0} ms");
                GD.Print(sb.ToString());
            }
        }
        _gc = (GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2)); // the collections of each generation in the frame
        for (int i = 0; i < PipelineMonitors.Length; i++)
            _framePipelines[i] = (long)Performance.GetMonitor(PipelineMonitors[i]);
        _frameJit = System.Runtime.JitInfo.GetCompilationTime(currentThread: true);
        _frameJitMethods = System.Runtime.JitInfo.GetCompiledMethodCount(currentThread: true);
        _frameGcPause = GC.GetTotalPauseDuration();
        if (_frame > 60) // the join's frames left out, as in the summary
            foreach (var kv in Sections)
            {
                RunSections.TryGetValue(kv.Key, out double ms);
                RunSections[kv.Key] = ms + kv.Value.Ms;
            }
        Sections.Clear();
        _frameStart = now;
        _frame++;
    }

    private static readonly Dictionary<string, double> RunSections = new();
    private static readonly long[] _framePipelines = new long[5];
    private static TimeSpan _frameJit, _frameGcPause;
    private static long _frameJitMethods;

    private static long _tracyFrameStart;
    private static TimeSpan _jit, _gcPause;
    private static long _jitMethods, _allocated, _contention;
    private static readonly long[] Pipelines = new long[5];
    private static readonly Performance.Monitor[] PipelineMonitors =
    {
        Performance.Monitor.PipelineCompilationsCanvas, Performance.Monitor.PipelineCompilationsMesh, Performance.Monitor.PipelineCompilationsSurface,
        Performance.Monitor.PipelineCompilationsDraw, Performance.Monitor.PipelineCompilationsSpecialization,
    };
    private static readonly string[] PipelinePlots = { "pipelines canvas", "pipelines mesh", "pipelines surface", "pipelines draw", "pipelines specialization" };
    private static Rid _viewport;

    // The frame mark and, as plots, what the engine and the runtime did in the frame that ended: its wall time, the renderer's CPU and
    // GPU time (the numbers of Godot's own frame time view), the draw calls, the pipelines compiled, the video memory, the main
    // thread's JIT time and allocations, the collections' pauses.
    private static void TracyFrame()
    {
        long now = Stopwatch.GetTimestamp();
        if (_tracyFrameStart == 0)
        {
            _viewport = ((SceneTree)Engine.GetMainLoop()).Root.GetViewportRid();
            RenderingServer.ViewportSetMeasureRenderTime(_viewport, true);
            foreach (string plot in new[] { "texture memory", "buffer memory", "video memory", "allocated" })
                Tracy.Configure(plot, Tracy.PlotFormat.Memory);
        }
        else
        {
            Tracy.Plot("frame ms", Stopwatch.GetElapsedTime(_tracyFrameStart, now).TotalMilliseconds);
            Tracy.Plot("render cpu ms", RenderingServer.ViewportGetMeasuredRenderTimeCpu(_viewport) + RenderingServer.GetFrameSetupTimeCpu());
            Tracy.Plot("render gpu ms", RenderingServer.ViewportGetMeasuredRenderTimeGpu(_viewport));
            Tracy.Plot("jit ms", (System.Runtime.JitInfo.GetCompilationTime(currentThread: true) - _jit).TotalMilliseconds);
            Tracy.Plot("jit methods", System.Runtime.JitInfo.GetCompiledMethodCount(currentThread: true) - _jitMethods);
            Tracy.Plot("gc pause ms", (GC.GetTotalPauseDuration() - _gcPause).TotalMilliseconds);
            Tracy.Plot("allocated", GC.GetAllocatedBytesForCurrentThread() - _allocated);
            Tracy.Plot("lock contentions", System.Threading.Monitor.LockContentionCount - _contention);
        }
        _jit = System.Runtime.JitInfo.GetCompilationTime(currentThread: true);
        _jitMethods = System.Runtime.JitInfo.GetCompiledMethodCount(currentThread: true);
        _gcPause = GC.GetTotalPauseDuration();
        _allocated = GC.GetAllocatedBytesForCurrentThread();
        _contention = System.Threading.Monitor.LockContentionCount;
        Tracy.Plot("draw calls", Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
        Tracy.Plot("draw calls: shadows", RenderingServer.ViewportGetRenderInfo(_viewport, RenderingServer.ViewportRenderInfoType.Shadow, RenderingServer.ViewportRenderInfo.DrawCallsInFrame));
        Tracy.Plot("draw calls: visible", RenderingServer.ViewportGetRenderInfo(_viewport, RenderingServer.ViewportRenderInfoType.Visible, RenderingServer.ViewportRenderInfo.DrawCallsInFrame));
        Tracy.Plot("objects drawn", Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame));
        Tracy.Plot("nodes", Performance.GetMonitor(Performance.Monitor.ObjectNodeCount));
        Tracy.Plot("texture memory", Performance.GetMonitor(Performance.Monitor.RenderTextureMemUsed));
        Tracy.Plot("buffer memory", Performance.GetMonitor(Performance.Monitor.RenderBufferMemUsed));
        Tracy.Plot("video memory", Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed));
        for (int i = 0; i < Pipelines.Length; i++)
        {
            long count = (long)Performance.GetMonitor(PipelineMonitors[i]);
            if (_tracyFrameStart != 0)
                Tracy.Plot(PipelinePlots[i], count - Pipelines[i]);
            Pipelines[i] = count;
        }
        Tracy.FrameMark();
        _tracyFrameStart = now;
    }

    private static readonly List<float> FrameMs = new();
    private static readonly List<int> FrameDraws = new();

    /// <summary>Records the last frame's wall time for <see cref="Summary"/> (not <c>_Process</c>'s delta, which Godot clamps at about 140 ms) and the draw calls.</summary>
    public static void Record()
    {
        if (!On || _shownAt != 0 && Stopwatch.GetElapsedTime(_shownAt).TotalSeconds < SkipSeconds)
            return;
        FrameMs.Add((float)_lastFrameMs);
        FrameDraws.Add((int)Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame));
        // the renderer's own CPU and GPU time of the frame (Godot's frame time view) and its primitives, for render cost comparisons
        Rid viewport = ((SceneTree)Engine.GetMainLoop()).Root.GetViewportRid();
        if (!_measuring)
        {
            RenderingServer.ViewportSetMeasureRenderTime(viewport, true);
            _measuring = true;
        }
        FrameGpuMs.Add((float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport));
        FrameRenderCpuMs.Add((float)(RenderingServer.ViewportGetMeasuredRenderTimeCpu(viewport) + RenderingServer.GetFrameSetupTimeCpu()));
        FramePrimitives.Add((long)Performance.GetMonitor(Performance.Monitor.RenderTotalPrimitivesInFrame));
        // the sun's shadow alone in a typical frame (0 where it is off) while the lamps' shadows are kept: a lamp's shadow drawn again every frame shows here
        FrameShadowDraws.Add((int)RenderingServer.ViewportGetRenderInfo(viewport, RenderingServer.ViewportRenderInfoType.Shadow, RenderingServer.ViewportRenderInfo.DrawCallsInFrame));
    }

    private static readonly List<int> FrameShadowDraws = new();

    private static bool _measuring;
    private static readonly List<float> FrameGpuMs = new(), FrameRenderCpuMs = new();
    private static readonly List<long> FramePrimitives = new();

    // The bytes each section allocated since the world was shown (nested sections count in their parents too), and the process's
    // and the main thread's totals at that moment: where the garbage of a steady round comes from.
    private static readonly Dictionary<string, long> RunAllocated = new();
    private static long _allocatedAtShow, _mainAllocatedAtShow, _shownAt;

    /// <summary>The world was shown (the loading screen gone): the summary counts the frames from here.</summary>
    public static void Restart()
    {
        if (!On)
            return;
        GD.Print($"[frameprobe] the world is shown after {_frame} frames of loading; the summary counts from here");
        _shownAt = Stopwatch.GetTimestamp();
        RunAllocated.Clear();
        _allocatedAtShow = GC.GetTotalAllocatedBytes();
        _mainAllocatedAtShow = GC.GetAllocatedBytesForCurrentThread();
        FrameMs.Clear();
        FrameDraws.Clear();
        FrameGpuMs.Clear();
        FrameRenderCpuMs.Clear();
        FramePrimitives.Clear();
        FrameShadowDraws.Clear();
        RunSections.Clear();
        _frame = 0;
    }

    /// <summary>
    /// The whole run's frames (tools/perf/walk.sh reads it): the frame time percentiles and maximum, the frames over 33, 50 and 100 ms,
    /// the hitches (<see cref="Shared.Dev.FrameHitches"/>), the draw calls' median and maximum; the first 60 frames (the join) are left out.
    /// </summary>
    public static string Summary()
    {
        if (!On || FrameMs.Count <= 60)
            return null;
        float first = FrameMs.Take(60).Max(); // the frames right after the join (or the loading screen), which the rest leaves out
        var ms = FrameMs.GetRange(60, FrameMs.Count - 60);
        var draws = FrameDraws.GetRange(60, FrameDraws.Count - 60);
        static T Median<T>(List<T> all)
        {
            var rest = all.GetRange(60, all.Count - 60);
            rest.Sort();
            return rest[rest.Count / 2];
        }
        double seconds = 0;
        foreach (float f in ms)
            seconds += f / 1000.0;
        int hitches = Anomaly.Client.Shared.Dev.FrameHitches.Count(ms);
        ms.Sort();
        draws.Sort();
        float At(double q) => ms[Math.Min(ms.Count - 1, (int)(q * ms.Count))];
        int Over(float limit) => ms.Count - ms.FindLastIndex(f => f <= limit) - 1;
        var c = System.Globalization.CultureInfo.InvariantCulture;
        // each section's time a frame on average (ms), the top ones: where a steady frame's script time goes
        string sections = string.Join(" ", RunSections.Where(kv => !kv.Key.Contains(' ')).OrderByDescending(kv => kv.Value).Take(14)
            .Select(kv => string.Create(c, $"{kv.Key}={kv.Value / ms.Count:0.00}")));
        return string.Create(c,
            $"frames={ms.Count} seconds={seconds:0.0} avg_fps={ms.Count / seconds:0.0} p50_ms={At(0.5):0.0} p95_ms={At(0.95):0.0} p99_ms={At(0.99):0.0} max_ms={ms[^1]:0.0} over33={Over(33)} over50={Over(50)} over100={Over(100)} hitches={hitches} hitches_a_minute={hitches / seconds * 60:0.0} draws_p50={draws[draws.Count / 2]} draws_max={draws[^1]} gpu_p50_ms={Median(FrameGpuMs):0.00} render_cpu_p50_ms={Median(FrameRenderCpuMs):0.00} primitives_p50={Median(FramePrimitives)} shadow_draws_p50={Median(FrameShadowDraws)} first60_max_ms={first:0.0} {Memory()} | per frame: {sections} | {Allocated()}");
    }

    // MB allocated since the world was shown: by the whole process, by the main thread, and by the sections that allocated most.
    private static string Allocated()
    {
        const double mb = 1024 * 1024;
        var c = System.Globalization.CultureInfo.InvariantCulture;
        return string.Create(c, $"allocated_mb total={(GC.GetTotalAllocatedBytes() - _allocatedAtShow) / mb:0} main={(GC.GetAllocatedBytesForCurrentThread() - _mainAllocatedAtShow) / mb:0} gen2={GC.CollectionCount(2)} ")
            + string.Join(" ", RunAllocated.OrderByDescending(kv => kv.Value).Take(14).Select(kv => string.Create(c, $"{kv.Key}={kv.Value / mb:0}")));
    }

    // The memory at the run's end, in MB: the process's private bytes, the .NET heap and what the GC holds committed, Godot's own allocations and the video memory.
    private static string Memory()
    {
        using var process = Process.GetCurrentProcess();
        const double mb = 1024 * 1024;
        return string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"private_mb={process.PrivateMemorySize64 / mb:0} gc_heap_mb={GC.GetGCMemoryInfo().HeapSizeBytes / mb:0} gc_committed_mb={GC.GetGCMemoryInfo().TotalCommittedBytes / mb:0} godot_static_mb={Performance.GetMonitor(Performance.Monitor.MemoryStatic) / mb:0} video_mb={Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed) / mb:0}");
    }

    /// <summary>
    /// A step of a long synchronous job (the world's build) with the time since its start, as one log line, with the queues' items since the last
    /// step (<see cref="Item"/>: each kind's total and count, and the slowest named ones).
    /// </summary>
    public static void Mark(string name, Stopwatch since)
    {
        if (!On)
            return;
        var sb = new StringBuilder(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"[frameprobe] {name} at {since.Elapsed.TotalMilliseconds:0} ms;"));
        var list = new List<KeyValuePair<string, (double Ms, int Count)>>(Sections);
        list.Sort((a, b) => b.Value.Ms.CompareTo(a.Value.Ms));
        foreach (var kv in list.Take(12))
            sb.Append(string.Create(System.Globalization.CultureInfo.InvariantCulture, $" {kv.Key} {kv.Value.Ms:0}x{kv.Value.Count}"));
        GD.Print(sb.ToString());
        Sections.Clear();
    }

    /// <summary>One item of a budgeted queue that took <paramref name="ms"/> (over 2 ms: named in the long frame's line, so a thing that alone blows the budget shows).</summary>
    public static void Item(string queue, string what, double ms)
    {
        if (!On)
            return;
        Add($"{queue}/all", ms);
        if (ms > 2)
            Add($"{queue} {what}", ms);
    }
}
