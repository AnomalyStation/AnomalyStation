namespace Anomaly.Protocol;

// Version 125 (MessagesV125.cs, docs/ai/specs/protocol.md section 129): the records behind the names code made for things.

public sealed partial class ReplicaWorld
{
    private readonly Dictionary<long, TextRecord> _nameRecords = new();

    /// <summary>The record behind the thing's name (an entity's, or an item's in a hand or a storage); null when the server told none.</summary>
    public TextRecord NameRecordOf(long entity) => _nameRecords.GetValueOrDefault(entity);

    /// <summary>Applies an <see cref="EntityNamesMessage"/>.</summary>
    public void Apply(EntityNamesMessage message)
    {
        foreach (EntityName name in message.Names)
        {
            if (name.Record == null) _nameRecords.Remove(name.Entity);
            else _nameRecords[name.Entity] = name.Record;
        }
    }
}
