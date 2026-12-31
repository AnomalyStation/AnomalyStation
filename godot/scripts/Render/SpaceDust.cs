using System;
using Godot;
using Anomaly.Client.Shared;
using Anomaly.Protocol;

namespace Anomaly.Client.Render;

/// <summary>
/// The dust of open space (<see cref="DustField"/>): fine motes that stand still and streak past whoever flies, so that one sees where one drifts though the stars do not move. One draw
/// call; nothing is counted while the own body is inside. No dust in hyperspace: its tunnel streams already.
/// </summary>
public partial class SpaceDust : MultiMeshInstance3D
{
    private const string Space = "/turf/open/space";

    private readonly DustField _field = new();
    private readonly ShaderMaterial _look = new() { Shader = GD.Load<Shader>("res://shaders/space_dust.gdshader") };
    private readonly Func<System.Numerics.Vector3, bool> _isOpen;
    private readonly Action<int> _place;
    private ReplicaWorld _world;
    private int _z;
    private bool _drawn = true;

    public SpaceDust()
    {
        (_isOpen, _place) = (IsOpen, Place);
        Name = "SpaceDust";
        CastShadow = ShadowCastingSetting.Off;
        GIMode = GIModeEnum.Disabled;
        MaterialOverride = _look;
        ExtraCullMargin = 16384f; // (the shader places the motes, in the world)
        Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = new QuadMesh(), InstanceCount = DustField.Count };
        for (int i = 0; i < DustField.Count; i++)
            Place(i);
        _look.SetShaderParameter("reach", DustField.Reach);
    }

    /// <summary>One frame, with the camera in place: <paramref name="body"/> is where the eyes that are looked through are, on level <paramref name="z"/>; null with none.</summary>
    public void Step(ReplicaWorld world, Vector3? body, int z, Vector3 eye, double seconds)
    {
        if (world == null || body is not { } at)
            return;
        (_world, _z) = (world, z);
        _field.Step(new(at.X, at.Y, at.Z), new(eye.X, eye.Y, eye.Z), (float)seconds, _isOpen, _place);
        bool drawn = _field.Strength >= 0.01f;
        if (!drawn && !_drawn)
            return;
        _drawn = drawn;
        System.Numerics.Vector3 streak = _field.Streak;
        _look.SetShaderParameter("strength", drawn ? _field.Strength : 0f);
        _look.SetShaderParameter("streak", new Vector3(streak.X, streak.Y, streak.Z));
    }

    // A mote inside is kept at size 0, which the shader does not draw.
    private void Place(int mote)
    {
        System.Numerics.Vector3 at = _field.At(mote);
        Multimesh.SetInstanceTransform(mote, new Transform3D(Basis.Identity.Scaled(Vector3.One * (_field.IsOpen(mote) ? 1f : 0f)), new Vector3(at.X, at.Y, at.Z)));
    }

    // Open space: a space tile on a level of the own stack, or what is past the map's edge, over its top or under its bottom.
    private bool IsOpen(System.Numerics.Vector3 at)
    {
        int level = TileSpace.LevelAt(at.Y);
        for (int up = _z; up < level; up++)
            if (!_world.IsLinkedBelow(up + 1))
                return true;
        for (int down = _z; down > level; down--)
            if (!_world.IsLinkedBelow(down))
                return true;
        string turf = _world.TurfTypeAt(TileSpace.TileAt(at.X), TileSpace.TileAt(-at.Z), level);
        return turf == null || turf.StartsWith(Space, StringComparison.Ordinal) && !turf.StartsWith(Space + "/transit", StringComparison.Ordinal);
    }
}
