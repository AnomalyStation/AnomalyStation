using System;
using System.Collections.Generic;
using System.Linq;
using Anomaly.Client.Render;
using Anomaly.Client.Shared.Light;
using Anomaly.Protocol;
using Godot;
using Cell = (int X, int Y, int Z);

namespace Anomaly.Client.Light;

public partial class LightLayer
{
    /// <summary>
    /// The lamps and flashlights of a camera window's own world (DV1737): Godot lights as the main view's, for the lit sources the camera
    /// sees, the nearest first and the nearest of those with shadows.
    /// </summary>
    internal sealed class FeedLights
    {
        private const int LightTiles = 7; // the tiles about the camera whose light says whether it looks into the dark
        private const int CharacterShadowLamps = 2;

        private readonly LightLayer _layer;
        private readonly Node3D _root = new() { Name = "Lamps" };
        private readonly SubViewport _viewport;
        private readonly Dictionary<long, (Lamp Lamp, LightState State)> _lamps = new();
        private readonly Dictionary<long, SpotLight3D> _beams = new();
        private readonly List<(float Distance, long Id)> _order = new();
        private readonly HashSet<(long Group, int Z, int Kind)> _groups = new();
        private readonly HashSet<long> _kept = new();
        private int _shadowsFor = -1;

        internal FeedLights(LightLayer layer, SubViewport viewport)
        {
            (_layer, _viewport) = (layer, viewport);
            viewport.AddChild(_root);
        }

        /// <summary>The mean light of the tiles before the camera, 0 to 1 (tg's falloff, for the night vision only: nothing is lit by it).</summary>
        internal float Light { get; private set; }

        private int ShadowedLamps => Math.Min(6, _layer._budget / 6);

        /// <summary>Whether the graphics settings give the characters a shadow here.</summary>
        internal bool Shadows => ShadowedLamps > 0;

        /// <summary>Chooses the lights again. <paramref name="cells"/>: what the camera sees; <paramref name="eye"/>: its tile.</summary>
        internal void Select(HashSet<Cell> cells, Cell eye)
        {
            SizeAtlas();
            _order.Clear();
            _groups.Clear();
            _kept.Clear();
            foreach ((long id, var at) in _layer._lit)
            {
                if (at.CornerOnly || !cells.Contains((at.X, at.Y, at.Z)))
                    continue;
                float dx = at.X - eye.X, dy = at.Y - eye.Y, dz = (at.Z - eye.Z) * 4f;
                _order.Add((dx * dx + dy * dy + dz * dz, id));
            }
            _order.Sort();
            int lamps = Math.Clamp(_layer._lightDistance / 2, 8, 16), beams = 4, shadows = ShadowedLamps, beamShadows = Math.Min(1, shadows), characters = CharacterShadowLamps;
            foreach ((_, long id) in _order)
            {
                var at = _layer._lit[id];
                if (FlashlightBeam.IsBeam(at.S))
                {
                    if (beams-- <= 0)
                        continue;
                    if (!_beams.TryGetValue(id, out SpotLight3D spot))
                        _root.AddChild(_beams[id] = spot = NewBeamSpot());
                    SetShadow(spot, beamShadows-- > 0);
                    _kept.Add(id);
                    continue;
                }
                // shortcut: a group of light tiles or of flames is lit by its nearest one at that one's own strength; sum the group's if a camera's floor looks dim
                int kind = IsTurfKey(id) ? (id & CeilingKeyBit) != 0 ? 1 : 2 : _layer.IsFire(id) ? 3 : 0;
                if (kind != 0 && !_groups.Add((ShadowedLightSelector.FireGroup(at.X, at.Y), at.Z, kind)) || lamps-- <= 0)
                    continue;
                _kept.Add(id);
                if (!_lamps.TryGetValue(id, out var had))
                {
                    var omni = new OmniLight3D { ShadowBias = LampShadowBias, ShadowNormalBias = LampShadowNormalBias, LightSpecular = 0f, OmniAttenuation = LampAttenuation, LightVolumetricFogEnergy = 0f, LightCullMask = ~CharacterLayer };
                    _root.AddChild(omni);
                    had = (new Lamp { Light = omni, Fade = 1f, Shadow = 1f }, default);
                }
                if (!had.State.Equals(at.S))
                {
                    _layer.StyleLamp(id, had.Lamp);
                    had.Lamp.Light.DistanceFadeEnabled = false;
                }
                _lamps[id] = (had.Lamp, at.S);
                bool shadowed = shadows-- > 0;
                SetShadow(had.Lamp.Light, shadowed);
                HoldCharacters(had.Lamp.Light, shadowed && characters-- > 0);
            }
            foreach (long gone in _lamps.Keys.Where(id => !_kept.Contains(id)).ToList())
            {
                _lamps[gone].Lamp.Light.QueueFree();
                _lamps.Remove(gone);
            }
            foreach (long gone in _beams.Keys.Where(id => !_kept.Contains(id)).ToList())
            {
                _beams[gone].QueueFree();
                _beams.Remove(gone);
            }
            Light = LightAbout(cells, eye);
        }

        /// <summary>Once a drawn frame: the lights that move with a mob, wait for their tube, flicker or pulse.</summary>
        internal void Step()
        {
            double now = Time.GetTicksMsec() / 1000.0;
            foreach ((long id, (Lamp lamp, _)) in _lamps)
            {
                ReplicaEntity e = null;
                if (lamp.Carried && _layer._replica?.TryGet(id, out e) == true)
                    _layer.PlaceCarried(lamp, e);
                else if (lamp.WaitsForTube)
                    lamp.WaitsForTube = !_layer.PlaceAtTube(lamp, id);
                if (_layer._glows.TryGetValue(id, out float glow))
                    lamp.Light.LightEnergy = lamp.Energy * glow;
                else if (!Flicker(lamp, now))
                    lamp.Light.LightEnergy = lamp.Energy;
            }
            foreach ((long id, SpotLight3D spot) in _beams)
                if (_layer._lit.TryGetValue(id, out var at) && _layer._replica?.TryGet(id, out ReplicaEntity e) == true)
                    _layer.PlaceBeam(spot, e, at.S);
        }

        private float LightAbout(HashSet<Cell> cells, Cell eye)
        {
            float sum = 0f;
            int count = 0;
            for (int y = eye.Y - LightTiles; y <= eye.Y + LightTiles; y++)
                for (int x = eye.X - LightTiles; x <= eye.X + LightTiles; x++)
                {
                    if (!cells.Contains((x, y, eye.Z)))
                        continue;
                    count++;
                    float light = 0f;
                    foreach ((_, long id) in _order)
                    {
                        var at = _layer._lit[id];
                        if (at.Z == eye.Z && Math.Abs(at.X - x) <= at.S.Range && Math.Abs(at.Y - y) <= at.S.Range)
                            light += at.S.Power * TgLightMath.FalloffAtCoord(x - at.X, y - at.Y, 0f, at.S.Range, 0, 360f, Math.Max(at.S.Height, 0f));
                    }
                    sum += Math.Min(1f, light);
                }
            return count == 0 ? 0f : sum / count;
        }

        // A lamp paired with a moving shadow caster draws its shadow again every frame, so few lamps are paired with the characters.
        private static void HoldCharacters(OmniLight3D light, bool hold)
        {
            uint cull = hold ? uint.MaxValue : ~CharacterLayer;
            if (light.LightCullMask == cull)
                return;
            // hidden for the change: Godot 4.7 keeps a light's old pairs across it otherwise (HoldThings)
            light.Visible = false;
            light.LightCullMask = cull;
            light.Visible = true;
        }

        private void SizeAtlas()
        {
            if (_shadowsFor == ShadowedLamps)
                return;
            _shadowsFor = ShadowedLamps;
            Quality.SetShadowAtlas(_viewport, Shared.World.ShadowAtlasPlan.For(_shadowsFor, _shadowsFor == 0 ? 0 : _shadowsFor > 4 ? 2048 : 1024));
        }
    }
}
