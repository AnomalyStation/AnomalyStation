using System.IO;
using System.Linq;
using System.Numerics;

namespace Anomaly.Client.Shared.Models;

// Engine-free: no Godot API here (it is compiled into tests/Anomaly.Server.Tests too).

/// <summary>
/// A glTF clip of a model file (<see cref="ModelEntry.Clips"/>: a stepladder's unfold and fold) sampled per node: how far each keyed node has moved from the
/// rest pose its part's mesh was built in. The parts are MultiMesh instances, so a clip moves whole parts, not skinned vertices.
/// </summary>
public sealed class ModelClip
{
    private sealed class Track
    {
        public Matrix4x4 Parent, ToRest; // ToRest: from the baked rest pose back to the node's own space (the inverse of its rest world)
        public Vector3 RestMove, RestScale;
        public Quaternion RestTurn;
        public float[] MoveTimes, TurnTimes, ScaleTimes;
        public Vector3[] Moves, Scales;
        public Quaternion[] Turns;
    }

    private readonly Dictionary<string, Track> _tracks = new(StringComparer.Ordinal);

    /// <summary>How long it plays (seconds): its last key.</summary>
    public float Length { get; private set; }

    /// <summary>True when the clip keys the node <paramref name="node"/>.</summary>
    public bool Keys(string node) => node != null && _tracks.ContainsKey(node);

    /// <summary>The clip <paramref name="name"/> of a read file; throws <see cref="InvalidDataException"/> when it is missing or cubic.</summary>
    public static ModelClip Of(GlbFile file, string name)
    {
        GlbAnimation animation = file.Animations.FirstOrDefault(a => a.Name == name)
            ?? throw new InvalidDataException("no clip " + name);
        var clip = new ModelClip();
        foreach (GlbMeshNode node in file.MeshNodes)
        {
            GlbChannel Channel(string path) => animation.Channels.FirstOrDefault(c => c.Node == node.Name && c.Path == path);
            GlbChannel move = Channel("translation"), turn = Channel("rotation"), scale = Channel("scale");
            if (move == null && turn == null && scale == null)
                continue;
            if (move?.Interpolation == "CUBICSPLINE" || turn?.Interpolation == "CUBICSPLINE" || scale?.Interpolation == "CUBICSPLINE")
                throw new InvalidDataException("the clip " + name + " is cubic: export it sampled (linear keys)");
            Matrix4x4.Invert(node.Parent, out Matrix4x4 fromParent);
            Matrix4x4.Invert(node.World, out Matrix4x4 toRest);
            Matrix4x4.Decompose(node.World * fromParent, out Vector3 restScale, out Quaternion restTurn, out Vector3 restMove);
            clip._tracks[node.Name] = new Track
            {
                Parent = node.Parent,
                ToRest = toRest,
                RestMove = restMove,
                RestTurn = restTurn,
                RestScale = restScale,
                MoveTimes = move?.Times,
                Moves = move?.Values.Select(v => new Vector3(v[0], v[1], v[2])).ToArray(),
                TurnTimes = turn?.Times,
                Turns = turn?.Values.Select(v => new Quaternion(v[0], v[1], v[2], v[3])).ToArray(),
                ScaleTimes = scale?.Times,
                Scales = scale?.Values.Select(v => new Vector3(v[0], v[1], v[2])).ToArray(),
            };
            clip.Length = Math.Max(clip.Length, Math.Max(move?.Times.LastOrDefault() ?? 0f, Math.Max(turn?.Times.LastOrDefault() ?? 0f, scale?.Times.LastOrDefault() ?? 0f)));
        }
        return clip;
    }

    /// <summary>
    /// The move of <paramref name="node"/> from its rest pose <paramref name="t"/> seconds in (held at its ends), in the file's frame (row vectors: a point of
    /// the baked rest mesh times it is that point at <paramref name="t"/>); identity for a node the clip does not key.
    /// </summary>
    public Matrix4x4 Delta(string node, float t)
    {
        if (node == null || !_tracks.TryGetValue(node, out Track k))
            return Matrix4x4.Identity;
        Vector3 move = k.Moves == null ? k.RestMove : Sample(k.MoveTimes, k.Moves, t, Vector3.Lerp);
        Quaternion turn = k.Turns == null ? k.RestTurn : Sample(k.TurnTimes, k.Turns, t, Quaternion.Slerp);
        Vector3 scale = k.Scales == null ? k.RestScale : Sample(k.ScaleTimes, k.Scales, t, Vector3.Lerp);
        Matrix4x4 local = Matrix4x4.CreateScale(scale) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(move);
        return k.ToRest * local * k.Parent;
    }

    /// <summary>
    /// <see cref="Delta"/> for a mesh fitted to the world by the scales <paramref name="sx"/>, <paramref name="sy"/>, <paramref name="sz"/> (ModelMesh.Build): the
    /// fit undone, the move made in the file's frame, the fit done again.
    /// </summary>
    public Matrix4x4 FittedDelta(string node, float t, float sx, float sy, float sz)
        => Matrix4x4.CreateScale(1f / sx, 1f / sy, 1f / sz) * Delta(node, t) * Matrix4x4.CreateScale(sx, sy, sz);

    /// <summary>The value of linear keys at <paramref name="t"/>: the first before them, the last after them.</summary>
    public static T Sample<T>(float[] times, T[] values, float t, Func<T, T, float, T> blend)
    {
        int next = 0;
        while (next < times.Length && times[next] <= t)
            next++;
        if (next >= times.Length)
            return values[^1];
        if (next == 0)
            return values[0];
        float span = times[next] - times[next - 1];
        return blend(values[next - 1], values[next], span > 0f ? (t - times[next - 1]) / span : 1f);
    }
}
