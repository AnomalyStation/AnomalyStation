using System.Text;
using Anomaly.Core.DmShim;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Replication;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server;

// Protocol version 138 (DV2044): the own shot at the press. After the tick, what the next pull of the own trigger does goes to its client when it changed: the core's word on it
// (GunReady), with the sound, the flash and the light of a round as this client is told them when the round is fired. Version 142: and how a shot and a throw push who floats.
public sealed partial class ServerHost
{
    private void SendGunReady(Session s)
    {
        GunReadyMessage now = GunReadyMessage.None;
        if (s.Client?.mob is mob m && m.gc_destroyed == null)
        {
            using (World.Enter()) // after the tick: tg's procs read the ambient world
            {
                if (GunReady.Of(m, out obj_item_gun gun, out obj_item_ammo_casing shell) is GunReady.Pull pull)
                    now = GunReadyOf(m, gun, shell, pull);
                if (GunReady.ThrowOf(m) is (long from, int push))
                    now = now with { Throws = from, ThrowPush = push };
            }
        }
        if (now == s.GunReady)
            return;
        s.GunReady = now;
        Send(s, Channel.State, Codec.Encode(now));
    }

    private static GunReadyMessage GunReadyOf(mob m, obj_item_gun gun, obj_item_ammo_casing shell, in GunReady.Pull pull)
    {
        bool quiet = Dm.truthy(gun.suppressed);
        var message = new GunReadyMessage
        {
            Ready = pull.Ready,
            Rounds = (byte)pull.Rounds,
            Burst = (byte)pull.Burst,
            Gap = Math.Min(pull.Gap, Limits.MaxGunTicks),
            Again = Math.Min(pull.Again, Limits.MaxGunTicks),
            Repeats = pull.Repeats,
            Waits = pull.Waits,
            Kick = float.IsFinite(pull.Kick) ? Math.Clamp(pull.Kick, 0f, Limits.MaxGunKick) + 0f : 0f, // + 0f: never -0, which the codec refuses
            Push = pull.Push,
            Muzzle = MuzzleOf(gun, m),
        };
        // a cloud of pellets makes no firing effect: tg readies it as a suppressed shot
        if (!quiet && shell.firing_effect_type != null && shell.pellets == 1)
        {
            LightState light = ReplicatedFields.OwnLight(shell.loaded_projectile);
            uint colour = !light.IsNone ? light.Rgba : shell.loaded_projectile.color is string text ? CellState.ParseColor(text) : 0;
            message = message with { Flash = true, FlashRgba = colour == 0xFFFFFFFF ? 0 : colour };
        }
        // the name of a group of sounds is another file each time
        if ((quiet ? gun.suppressed_sound : gun.fire_sound) is DmResource { Path.Length: > 0 } file && Encoding.UTF8.GetByteCount(file.Path) <= Limits.MaxSoundPathBytes
            && !HAS_TRAIT(m, TRAIT_DEAF))
        {
            (byte volume, byte muffle, byte environment) = SoundFeed.HeardAtHand(m, quiet ? gun.suppressed_volume : gun.fire_sound_volume);
            message = message with { Sound = file.Path, Volume = volume, Muffle = muffle, Environment = environment, Vary = Dm.truthy(gun.vary_fire_sound) };
        }
        return message;
    }

    // the light of the gun's muzzle as its holder shows it, whether it is on now or not
    private static LightState MuzzleOf(obj_item_gun gun, mob holder)
    {
        if (!Dm.truthy(gun.can_muzzle_flash) || gun.GetComponent(typeof(datum_component_overlay_lighting)) is not datum_component_overlay_lighting light)
            return LightState.None;
        LightState shown = ReplicatedFields.OverlayLight(gun, light, holder);
        return shown.IsNone ? shown : shown with { On = true, OffsetX = 0f, OffsetY = 0f };
    }
}
