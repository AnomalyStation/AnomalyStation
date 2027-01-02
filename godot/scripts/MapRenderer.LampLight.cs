using System;
using Godot;
using Anomaly.Client.Render;
using Anomaly.Client.Shared.World;

namespace Anomaly.Client;

public partial class MapRenderer
{
    /// <summary>
    /// The world box of the static thing <paramref name="entityId"/>'s glowing light layer as drawn (a wall lamp's tube or bulb), where its light is
    /// placed (LightLayer); false when the map does not draw it or none of its model's pieces glows.
    /// </summary>
    public bool TryLightLayerBox(long entityId, out Aabb box)
    {
        box = default;
        if (!_records.TryGetValue(entityId, out StaticRecord record))
            return false;
        bool any = false;
        foreach (PropInstance instance in record.Instances)
        {
            if (instance.Mesh < 0 || !Mathf.IsEqualApprox(instance.Color.G, PieceParts.Light / 32f))
                continue;
            Aabb piece = instance.Transform * ModelMeshAt(instance.Mesh).GetAabb();
            box = any ? box.Merge(piece) : piece;
            any = true;
        }
        return any;
    }

    /// <summary>DV1704: the lamps whose glow is fading now (a flickering lamp, or one coming back up after it), each with its level (0 dark to 1 lit), filled into <paramref name="into"/> for the light to follow.</summary>
    public void BlinkingGlows(Dictionary<long, float> into)
    {
        into.Clear();
        foreach (StaticRecord record in _glowing)
            into[record.Entity.Id] = record.GlowLevel;
    }

    private readonly HashSet<StaticRecord> _glowing = new();
    private readonly List<StaticRecord> _glowDone = new();

    // A lamp model's glowing light layer (tg's lighting overlay pixels): marked as light, with the lamp's 2 plus its glow in blue.
    private static bool IsGlowPart(PropInstance instance) => Mathf.IsEqualApprox(instance.Color.G, PieceParts.Light / 32f) && instance.Color.B > 2f;

    private static Color GlowColor(Color lit, float level) => lit with { B = 2f + (lit.B - 2f) * level };

    // A glow part at rest, where its flicker clip shows it whole.
    private static Transform3D GlowRest(StaticRecord record, Vector3 pivot)
        => new Transform3D(new Basis(Vector3.Up, record.ModelYaw), record.ModelOrigin + record.CarryOffset) * new Transform3D(Basis.Identity, pivot);

    // DV1704: how much of its glow the flicker clip shows now (its scale, 0 out to 1 whole; a hidden layer is scaled to nothing).
    private float GlowShown(StaticRecord record)
    {
        float shown = 0f;
        foreach ((PropInstance _, Color _, string node, Vector3 _) in record.GlowParts)
        {
            if (node == null)
                continue;
            Vector3 scale = ClipTransform(record, record.Model, node, Vector3.Zero).Basis.Scale;
            shown = Mathf.Max(shown, Mathf.Clamp(Mathf.Min(scale.X, Mathf.Min(scale.Y, scale.Z)), 0f, 1f));
        }
        return shown;
    }

    // Once per frame (DV1704): a flickering lamp's glow rises and falls with its blink (LampBlink), hidden while it is out; once the flicker
    // is over it comes back up to lit and is left alone.
    /// <summary>A flickering lamp's glow came on (true) or went out, on the frame its clip switched: the client plays its tick there.</summary>
    internal Action<long, (int X, int Y, int Z), bool> GlowSwitched;

    private void StepGlows(float dt)
    {
        if (_glowing.Count == 0)
            return;
        foreach (StaticRecord record in _glowing)
        {
            if (record.GlowBlink != null && record.Instances.Count == 0)
                continue; // cleared for a rebuild (the flicker's overlay came or went): the fade goes on in the model built next
            if (record.GlowBlink == null || record.GlowParts.Count == 0 || record.Model == null)
            {
                record.GlowBlink = null;
                record.GlowLevel = 1f;
                _glowDone.Add(record);
                continue;
            }
            bool flickering = record.ClipLoops && record.Clip != null;
            float shown = flickering ? GlowShown(record) : 1f;
            if (shown > 0.5f != record.GlowOn)
            {
                record.GlowOn = shown > 0.5f;
                GlowSwitched?.Invoke(record.Entity.Id, record.Cell, record.GlowOn);
            }
            record.GlowLevel = (float)record.GlowBlink.Step(shown, dt, steady: !flickering);
            bool settled = !flickering && record.GlowLevel > 0.98f;
            foreach ((PropInstance instance, Color lit, string node, Vector3 pivot) in record.GlowParts)
            {
                record.Batch.SetPieceColor(instance, settled ? lit : GlowColor(lit, record.GlowLevel));
                if (node != null)
                    record.Batch.SetModelTransform(instance, record.GlowLevel < 0.02f ? new Transform3D(Basis.FromScale(Vector3.Zero), instance.Transform.Origin) : GlowRest(record, pivot),
                        plays: true);
            }
            if (settled)
            {
                record.GlowBlink = null;
                record.GlowLevel = 1f;
                record.GlowParts.Clear();
                _glowDone.Add(record);
            }
        }
        foreach (StaticRecord record in _glowDone)
            _glowing.Remove(record);
        _glowDone.Clear();
    }
}
