namespace Anomaly.Protocol;

// Protocol version 119, second part (protocol.md section 123, the world entities' vis_contents children): an entity's clickable vis_contents children (NetField.VisChildren).
// - entity record: extension bit 7 (128) set: the children as a screen entry's (Codec.V12.cs) without the item and flick parts
// - change record: [u8 0 none | 1 children follow] then the children
public static partial class Codec
{
    private const byte EntityExtVisChildren = 128;

    private static bool HasChildren(ScreenChildren children) => children?.Items != null && children.Items.Length > 0;

    private static void WriteChangedChildren(ref WireWriter w, ScreenChildren children)
    {
        w.WriteByte(HasChildren(children) ? (byte)1 : (byte)0);
        if (HasChildren(children))
            WriteScreenChildren(ref w, children, false, false);
    }

    private static ScreenChildren ReadChangedChildren(ref WireReader r)
    {
        byte some = r.ReadByte();
        if (some > 1)
            throw Bad("an entity change's vis children flag is not 0 or 1");
        return some == 1 ? ReadScreenChildren(ref r, false, false) : null;
    }
}
