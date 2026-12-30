using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol versions 138 and 142 (MessagesV138.cs): what the next pull of the own trigger does, and how it and a throw push the own body.</summary>
public class ProtocolV138GunReadyTests
{
    private static readonly GunReadyMessage Thompson = new()
    {
        Ready = 123456, Rounds = 50, Burst = 1, Gap = 0, Again = 2, Repeats = true, Waits = true, Kick = 0.25f, Push = 41, Flash = true, FlashRgba = 0xFF8800FF,
        Sound = "sound/items/weapons/gun/smg/shot.ogg", Volume = 180, Muffle = 12, Environment = 3, Vary = true,
        Muzzle = new LightState(3f, 0.5f, 0xFA9632FF, true, 360f, 0, 1f, 0f, 0f, 3), Throws = 123460, ThrowPush = 471,
    };

    private static readonly GunReadyMessage Wrench = new() { Throws = 9, ThrowPush = 410 };

    [Fact]
    public void WhatTheGunDoesNextIsCarried()
    {
        foreach (GunReadyMessage sent in new[]
        {
            GunReadyMessage.None, Thompson, Thompson with { Muzzle = LightState.None }, Thompson with { Flash = false, FlashRgba = 0 },
            Thompson with { Sound = null, Volume = 0, Muffle = 0, Environment = 0, Vary = false }, Thompson with { Burst = 3, Gap = 4, Again = Limits.MaxGunTicks, Waits = false },
            Thompson with { Push = 0, Throws = 0, ThrowPush = 0 }, Wrench,
            Thompson with { Ready = long.MaxValue, Kick = 0f, Push = Limits.MaxGunPush, Sound = new string('s', Limits.MaxSoundPathBytes), Throws = long.MaxValue, ThrowPush = Limits.MaxGunPush },
        })
        {
            byte[] bytes = Codec.Encode(sent);
            Assert.InRange(bytes.Length, 3, Limits.MaxGunReadyBytes);
            Assert.True(Codec.TryDecode(bytes, out GunReadyMessage read, out ProtocolError error), error.ToString());
            Assert.Equal(sent, read);
            Assert.Equal(bytes, Codec.Encode(read));
            Assert.False(Codec.TryDecode(bytes[..^1], out GunReadyMessage _, out _));
            Assert.False(Codec.TryDecode(bytes.Append((byte)0).ToArray(), out GunReadyMessage _, out _));
        }
    }

    [Fact]
    public void ABadOneIsRefused()
    {
        foreach (GunReadyMessage bad in new[]
        {
            Thompson with { Ready = 0 }, Thompson with { Ready = -1 }, Thompson with { Rounds = 0 }, Thompson with { Burst = 0 }, Thompson with { Gap = -1 },
            Thompson with { Again = Limits.MaxGunTicks + 1 }, Thompson with { Kick = -1f }, Thompson with { Kick = float.NaN }, Thompson with { Kick = -0f }, Thompson with { Flash = false },
            Thompson with { Sound = null }, Thompson with { Sound = "" }, Thompson with { Volume = 201 }, Thompson with { Environment = 27 },
            Thompson with { Push = -1 }, Thompson with { Push = Limits.MaxGunPush + 1 }, Wrench with { Push = 1 }, Wrench with { Throws = 0 }, Wrench with { Throws = -1 },
            Wrench with { ThrowPush = 0 }, Wrench with { ThrowPush = Limits.MaxGunPush + 1 },
        })
            Assert.Throws<ProtocolException>(() => Codec.Encode(bad));
        byte[] flags = Codec.Encode(Thompson with { Ready = 1 });
        flags[2] |= 32; // a flag that means nothing
        Assert.False(Codec.TryDecode(flags, out GunReadyMessage _, out _));
    }
}
