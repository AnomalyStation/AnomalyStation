namespace Anomaly.Protocol;

// Version 124: a MapGrid cell's blob bit (the flags grow past a byte: MapGrid's runs were varints already, a Delta's cell flags
// change is a varint now), and the own capsule's PassesBlob flag, bit 2 of the passes-flaps byte that ends the private block's
// motion parameters (Codec.V2.cs), so the client predicts tg's blob tiles stopping the crew and letting blob creatures through.

public static partial class CellFlags
{
    /// <summary>
    /// Version 124: the cell is solid only through things tg's <c>PASSBLOB</c> movers pass (the blob's tiles, <c>_blob.dm:11</c>
    /// <c>pass_flags_self = PASSBLOB</c>: <c>Anomaly.Core.Tg.LocomotionSeam.IsBlob</c>): a capsule with <c>MotionParams.PassesBlob</c>
    /// walks through it, everyone else stops at it as at any solid cell.
    /// </summary>
    public const ushort Blob = 256;
}
