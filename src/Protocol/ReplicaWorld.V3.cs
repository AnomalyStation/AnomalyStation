using Anomaly.Core.Motion;

namespace Anomaly.Protocol;

// Owner: the API is the M3 contracts step's (frozen, docs/ai/specs/m3-ownership.md); the bodies are M3 P5's. The map state of
// version 3 (MessagesV3.cs) as the client's renderers (M3 P6), light grid (M3 P7), predictor and bots read it. Every member
// reads after Apply on the caller's thread, like the version-2 members. CellsChanged (ReplicaWorld.V2.cs) is raised for the
// version-3 cell changes too (flags, base light, turf type), in the Delta's order.

public sealed partial class ReplicaWorld
{
    // ---- the cells (MapGrid version 3 and the Delta's cell changes) ----

    private readonly List<BaseLight> _baseLights = new();
    private readonly List<string> _turfTypes = new();
    private LightState _starlight;
    private readonly List<ReplicaEntity> _lightScratch = new();

    /// <summary>The cell's flags byte (<see cref="CellFlags"/>: MapGrid's runs, then <see cref="Delta.CellFlagsChanged"/>); outside the map: 0.</summary>
    public ushort CellFlagsAt(int x, int y, int z) => TryGetTile(x, y, z, out TileState tile) ? tile.Flags : (ushort)0;

    /// <summary>The cell's blocked faces (<see cref="CellFlags.FacesOf"/> of <see cref="CellFlagsAt"/>): what <see cref="CollisionView"/>'s <c>EdgesOf</c> returns from version 3 on.</summary>
    public TileEdges FacesOf(int x, int y, int z) => CellFlags.FacesOf(CellFlagsAt(x, y, z));

    /// <summary>Whether the cell blocks light (<see cref="CellFlags.Opaque"/>); outside the map: true.</summary>
    public bool IsOpaque(int x, int y, int z) => !TryGetTile(x, y, z, out TileState tile) || (tile.Flags & CellFlags.Opaque) != 0;

    /// <summary>Whether the cell is a starlit space cell (<see cref="CellFlags.Starlight"/>), a light source with <see cref="Starlight"/>'s values.</summary>
    public bool IsStarlit(int x, int y, int z) => (CellFlagsAt(x, y, z) & CellFlags.Starlight) != 0;

    /// <summary>The base-light table so far (index 1 is element 0).</summary>
    public IReadOnlyList<BaseLight> BaseLights => _baseLights;

    /// <summary>The cell's base-light index (0: none; MapGrid's runs, then <see cref="Delta.BaseLightChanged"/>).</summary>
    public int BaseLightIndexAt(int x, int y, int z) => TryGetTile(x, y, z, out TileState tile) ? tile.BaseLight : 0;

    /// <summary>The starlight values (<see cref="MapGrid.Starlight"/>, then <see cref="Delta.StarlightChanged"/>).</summary>
    public LightState Starlight => _starlight;

    /// <summary>The map's turf type table so far (the MapGrid's <see cref="MapGrid.TurfTypes"/> plus every Delta's <see cref="Delta.NewTurfTypes"/>).</summary>
    public IReadOnlyList<string> TurfTypes => _turfTypes;

    /// <summary>The cell's turf type path (MapGrid's runs, then <see cref="Delta.TurfTypeChanged"/>); outside the map: null.</summary>
    public string TurfTypeAt(int x, int y, int z) => TryGetTile(x, y, z, out TileState tile) ? _turfTypes[tile.TypeIndex] : null;

    /// <summary>The cell's index in <see cref="TurfTypes"/>; outside the map: -1.</summary>
    public int TurfTypeIndexAt(int x, int y, int z) => TryGetTile(x, y, z, out TileState tile) ? tile.TypeIndex : -1;

    private void ApplyCellChangesV3(Delta delta)
    {
        ApplyShapeChanges(delta);
        foreach (CellFlagsChange c in delta.CellFlagsChanged)
        {
            if ((c.Flags & ~CellFlags.All) != 0)
                throw Bad("a cell flags change sets bits that are not defined");
            ref TileState tile = ref Changed(c.X, c.Y, c.Z);
            tile = tile with { Flags = c.Flags };
            _cellsChanged.Add((c.X, c.Y, c.Z));
        }

        if (delta.NewBaseLights.Count > 0)
        {
            if (delta.FirstNewBaseLight != _baseLights.Count + 1)
                throw Bad("a Delta adds base lights from index " + delta.FirstNewBaseLight + " to a table of " + _baseLights.Count);
            if (_baseLights.Count + delta.NewBaseLights.Count > Limits.MaxBaseLightEntries)
                throw Bad("a Delta grows the base-light table past " + Limits.MaxBaseLightEntries);
            _baseLights.AddRange(delta.NewBaseLights);
        }

        foreach (CellBaseLightChange c in delta.BaseLightChanged)
        {
            if (c.BaseLight > _baseLights.Count)
                throw Bad("a base-light change names an entry the table does not have");
            ref TileState tile = ref Changed(c.X, c.Y, c.Z);
            tile = tile with { BaseLight = c.BaseLight };
            _cellsChanged.Add((c.X, c.Y, c.Z));
        }

        if (delta.NewTurfTypes.Count > 0)
        {
            if (delta.FirstNewTurfType != _turfTypes.Count)
                throw Bad("a Delta adds turf types from index " + delta.FirstNewTurfType + " to a table of " + _turfTypes.Count);
            if (_turfTypes.Count + delta.NewTurfTypes.Count > Limits.MaxTurfTypeEntries)
                throw Bad("a Delta grows the turf type table past " + Limits.MaxTurfTypeEntries);
            foreach (string type in delta.NewTurfTypes)
                _turfTypes.Add(type ?? throw Bad("a null turf type path"));
        }

        foreach (CellTurfTypeChange c in delta.TurfTypeChanged)
        {
            if (c.TypeIndex < 0 || c.TypeIndex >= _turfTypes.Count)
                throw Bad("a turf type change names an entry the table does not have");
            ref TileState tile = ref Changed(c.X, c.Y, c.Z);
            tile = tile with { TypeIndex = c.TypeIndex };
            _cellsChanged.Add((c.X, c.Y, c.Z));
        }

        if (delta.StarlightChanged.HasValue)
        {
            _starlight = delta.StarlightChanged.Value;
            _starlightPending = true;
        }
    }

    private bool _starlightPending;

    private void NoteLight(ReplicaEntity entity)
    {
        if (!_lightScratch.Contains(entity))
            _lightScratch.Add(entity);
    }

    // Raised once the whole message is applied (called by Raise): the lights in id order, then the starlight.
    private void RaiseV3()
    {
        if (_lightScratch.Count > 0)
        {
            ReplicaEntity[] touched = _lightScratch.ToArray();
            _lightScratch.Clear();
            Array.Sort(touched, (a, b) => a.Id.CompareTo(b.Id));
            foreach (ReplicaEntity entity in touched)
                _lightChangedHandlers?.Invoke(entity);
        }

        if (_starlightPending)
        {
            _starlightPending = false;
            _starlightChangedHandlers?.Invoke(_starlight);
        }
    }

    // ---- the lights ----

    private Action<ReplicaEntity> _lightChangedHandlers;
    private Action<LightState> _starlightChangedHandlers;

    /// <summary>Raised after an applied Snapshot or Delta, once per entity whose <see cref="NetField.Light"/> changed (spawned with a light, changed, or despawned with one: then <see cref="ReplicaEntity.Light"/> is none), in id order. P5's Apply raises it (<c>_lightChangedHandlers</c>).</summary>
    public event Action<ReplicaEntity> LightChanged
    {
        add => _lightChangedHandlers += value;
        remove => _lightChangedHandlers -= value;
    }

    /// <summary>Raised after an applied Delta whose <see cref="Delta.StarlightChanged"/> was set. P5's Apply raises it (<c>_starlightChangedHandlers</c>).</summary>
    public event Action<LightState> StarlightChanged
    {
        add => _starlightChangedHandlers += value;
        remove => _starlightChangedHandlers -= value;
    }
}

public sealed partial class ReplicaEntity
{
    /// <summary>The entity's light source (<see cref="NetField.Light"/>), <see cref="LightState.None"/> when it has none.</summary>
    public LightState Light => _state.Light;

    /// <summary>True when the entity has a light (<see cref="LightState.Range"/> above 0; whether it is lit is <see cref="LightState.On"/>).</summary>
    public bool HasLight => !_state.Light.IsNone;

    internal void ClearLight() => _state = _state with { Light = LightState.None };
}
