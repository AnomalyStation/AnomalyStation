using Anomaly.Core.DmShim;
using Anomaly.Core.Tg;
using Anomaly.Protocol;

namespace Anomaly.Server.Replication;

// Version 125 (docs/ai/specs/protocol.md section 129): the records behind the names that code made with values, for a session whose client shows
// another language. A name still travels as English text with its entity, storage, hand or progress bar; its record goes beside it once, and again
// when the name changes. Only names the client draws by themselves are told: a mob's (the tag over its head), an item's (the lists of what
// lies near), and those of the own hands, storages, progress bars and action buttons. The name of a pipe or an air alarm, most of the made names on a station, is only shown
// at the crosshair, and the answer to a hover brings its record. A name without values is found by its English text.

public sealed partial class Replicator
{
    private sealed partial class SessionState
    {
        private bool _localized;
        // The made names told to this client, by the thing's id. Kept when the thing leaves its sight, so its return costs nothing.
        private readonly Dictionary<long, string> _namesTold = new();
        private readonly List<EntityName> _pendingNames = new();

        private void UpdateNames(Replicator owner, client player, bool localized, bool full)
        {
            bool all = full || !_localized; // what the client got while it showed English has no record yet
            _localized = localized;
            if (!localized)
                return;
            if (all)
            {
                foreach ((long id, int slot) in owner._index)
                    if (owner._interest == null && owner._slots[slot].Layer == 0 || Holds(id)) TellEntityName(owner, id);
            }
            else
            {
                foreach (EntityState e in Block.LayerSpawned) TellEntityName(owner, e.Id);
                foreach (EntityChange e in Block.LayerChanged)
                    if ((e.Mask & NetField.Name) != 0) TellEntityName(owner, e.Id);
                if (owner._interest == null) // the shared body carries the entities
                {
                    foreach (EntityState e in owner._delta.Spawned) TellEntityName(owner, e.Id);
                    foreach (EntityChange e in owner._delta.Changed)
                        if ((e.Mask & NetField.Name) != 0) TellEntityName(owner, e.Id);
                }
            }
            if (all || PendingStorages != null)
                foreach (long id in _storagesWatched) TellName(owner, id);
            if ((all || PendingHotbar != null) && player?.mob is mob_living_carbon_human human)
            {
                TellName(human.get_item_for_held_index(1) as atom);
                TellName(human.get_item_for_held_index(2) as atom);
            }
            if (all || PendingActions != null) // a renamed button is a changed list of actions
                foreach (ActionButtonState action in (_actionsSent ?? ActionsMessage.None).Buttons) TellName(owner, action.Button);
            if (all)
                foreach (ImageShadow image in _imageShadow.Values) TellName(owner, image.Holder);
            else
            {
                foreach (ImageEntry image in Block.ImagesAdded) TellName(owner, image.Holder);
                foreach (ImageEntry image in Block.ImagesChanged) TellName(owner, image.Holder);
            }
        }

        private void TellEntityName(Replicator owner, long id)
        {
            if (owner._registry.TryGet(id, out object thing) && thing is mob or obj_item) TellName((atom)thing);
        }

        private void TellName(Replicator owner, long id)
        {
            if (owner._registry.TryGet(id, out object thing)) TellName(thing as atom);
        }

        private void TellName(atom thing)
        {
            if (thing == null)
                return;
            TextRecord record = I18n.OfString(thing.name) is { Args.Length: > 0 } made ? ServerHost.NameRecord(made) : null;
            if (_namesTold.GetValueOrDefault(thing.dm_id) == (record == null ? null : thing.name))
                return;
            if (record == null) _namesTold.Remove(thing.dm_id);
            else _namesTold[thing.dm_id] = thing.name;
            _pendingNames.Add(new EntityName(thing.dm_id, record));
        }

        public IReadOnlyList<EntityName> TakeNames()
        {
            if (_pendingNames.Count == 0)
                return Array.Empty<EntityName>();
            EntityName[] taken = _pendingNames.ToArray();
            _pendingNames.Clear();
            return taken;
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<EntityName> TakeEntityNames(int session) => _sessions.TryGetValue(session, out SessionState state) ? state.TakeNames() : Array.Empty<EntityName>();
}
