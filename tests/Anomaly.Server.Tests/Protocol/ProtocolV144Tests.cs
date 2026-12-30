using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 144: an aim ends with how far the point under the crosshair is, and the gun sight says whether the shots fly through glass.</summary>
public class ProtocolV144Tests
{
    [Fact]
    public void AnAimCarriesHowFarItsPointIs()
    {
        var click = new ActionMessage(3, ActionKind.Click, 9, ClickButton.Left, ClickModifiers.None, null)
        {
            TargetKind = TargetKind.Entity,
            Aim = new ShotAim(256, 512, 1300, 16384, -2, Seen: 5, Far: 1234),
        };
        byte[] bytes = Codec.Encode(click);
        Assert.True(Codec.TryDecode(bytes, out ActionMessage back, out ProtocolError error), error.ToString());
        Assert.Equal(click.Aim, back.Aim);
        Assert.Equal(12.34, back.Aim.Value.FarMetres);
        Assert.False(Codec.TryDecode(bytes[..^1], out ActionMessage _, out _));
    }

    [Fact]
    public void AGunSightSaysThatTheShotsFlyThroughGlass()
    {
        foreach (GunSightMessage sight in new[] { new GunSightMessage(true, 2f, 3, Glass: true), new GunSightMessage(true, 2f, 3) })
        {
            Assert.True(Codec.TryDecode(Codec.Encode(sight), out GunSightMessage read, out ProtocolError error), error.ToString());
            Assert.Equal(sight, read);
        }
        Assert.Throws<ProtocolException>(() => Codec.Encode(new GunSightMessage(false, 0f, 0, Glass: true)));
    }
}
