using Anomaly.Core.Motion;
using Anomaly.Protocol;

namespace Anomaly.Server.Tests.Protocol;

/// <summary>Protocol version 124: a cell's blob bit (past the old flags byte) round-trips in MapGrid and Delta, and the own parameters' PassesBlob round-trips beside PassesFlaps.</summary>
public class ProtocolV124Tests
{
    [Fact]
    public void TheBlobBitIsAValidCellFlagAndPassesBlobRoundTrips()
    {
        Assert.True(ProtocolVersion.Current >= 124);
        Assert.Equal(CellFlags.Blob, CellFlags.All & CellFlags.Blob);
        Assert.Equal(0, CellFlags.Blob & (CellFlags.Faces | CellFlags.Opaque | CellFlags.Starlight | CellFlags.ClimbWalkable | CellFlags.Flaps));
        foreach (bool flaps in new[] { false, true })
        foreach (bool blob in new[] { false, true })
        {
            var d = new Delta { Tick = 4, Own = new OwnBlock { HasMotion = true, Motion = MotionState.AtTile(5, 5, 1), Params = MotionParams.DefaultRun with { PassesFlaps = flaps, PassesBlob = blob } } };
            d.CellFlagsChanged.Add(new CellFlagsChange(1, 1, 1, (ushort)(CellFlags.Blob | CellFlags.Opaque)));
            Assert.True(Codec.TryDecode(Codec.Encode(d), out Delta back, out ProtocolError error), error.ToString());
            Assert.Equal(flaps, back.Own.Params.PassesFlaps);
            Assert.Equal(blob, back.Own.Params.PassesBlob);
            Assert.Equal(CellFlags.Blob | CellFlags.Opaque, back.CellFlagsChanged[0].Flags);
        }
    }
}
