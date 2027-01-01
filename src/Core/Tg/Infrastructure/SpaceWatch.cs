using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;

namespace Anomaly.Core.Tg;

/// <summary>
/// DEVIATION(DV2060): a turret learns who comes near from the tiles in its range, each of which it listens to: a ball through many levels (DV2029). In open space nearly all of these are
/// empty and nobody needed them yet; a ship with thirty turrets would have forty thousand of them made and kept. So it listens to the tiles that stay, and is told from here what happens
/// on one that stands only for the moment (<c>turf.dm_alone</c>).
/// </summary>
internal sealed class SpaceWatch
{
    private readonly List<(datum_component_connect_range Who, int X, int Y, int Z, float Range)> _all = new();

    internal static SpaceWatch Of(World world) => world.GetExtension(static _ => new SpaceWatch());

    /// <summary>It is told of the tiles round this one until <see cref="Remove"/>; nothing to do where its level has edges.</summary>
    internal void Add(datum_component_connect_range who, turf middle)
    {
        if (MapGrid.Current.Map.GridOf(middle.dm_grid_z) != null)
            _all.Add((who, middle.dm_grid_x, middle.dm_grid_y, middle.dm_grid_z, Dm.num(who.range)));
    }

    internal void Remove(datum_component_connect_range who)
    {
        if (_all.Count > 0)
            _all.RemoveAll(w => ReferenceEquals(w.Who, who));
    }

    internal void Entered(turf at, atom_movable arrived, atom from)
    {
        foreach (datum_component_connect_range who in Watching(at))
            (who.parent as datum_proximity_monitor)?.on_entered(at, arrived, from as turf);
    }

    internal void Exited(turf at, atom_movable gone, object direction)
    {
        foreach (datum_component_connect_range who in Watching(at))
            (who.parent as datum_proximity_monitor)?.on_uncrossed(at, gone, direction);
    }

    internal void Created(turf at, atom created, object mapload)
    {
        foreach (datum_component_connect_range who in Watching(at))
            (who.parent as datum_proximity_monitor)?.on_initialized(at, created, mapload);
    }

    /// <summary>A tile that stood only for the moment stays, or is made for good: it is listened to as every other one.</summary>
    internal void Stays(turf t)
    {
        foreach (datum_component_connect_range who in Watching(t))
        {
            who.turfs.Add(t);
            foreach (object signal in Dm.each(who.connections))
                who.parent.RegisterSignal(t, signal, who.connections[signal]);
            (who.parent as datum_proximity_monitor_advanced)?.dm_take(t);
        }
    }

    /// <summary>Whether somebody watches a part of a box.</summary>
    internal bool Reaches(int west, int south, int low, int east, int north, int high)
    {
        foreach (var w in _all)
        {
            float far = w.Range + 1f;
            if (w.X + far >= west && w.X - far <= east && w.Y + far >= south && w.Y - far <= north
                && Math.Abs(Distances.Rise(World.Current, w.Z, Math.Clamp(w.Z, low, high))) <= far)
                return true;
        }
        return false;
    }

    /// <summary>The tiles within a range that stand only for the moment.</summary>
    internal static IEnumerable<turf> PassingWithin(World world, turf middle, float range)
    {
        DmList near = Dm.list();
        if (MapGrid.Current.Map.GridOf(middle.dm_grid_z) != null)
            Distances.AddLevels(world, near, middle, range, Distances.LevelsWithin(world, middle.dm_grid_z, range + Distances.Half).Prepend(middle.dm_grid_z));
        foreach (turf t in Dm.each<turf>(near))
            if (t.dm_alone)
                yield return t;
    }

    // (a list of its own: who is told may end the watch, or move it)
    private List<datum_component_connect_range> Watching(turf t)
    {
        if (_all.Count == 0)
            return _none;
        List<datum_component_connect_range> found = null;
        foreach (var w in _all)
        {
            int dx = t.dm_grid_x - w.X, dy = t.dm_grid_y - w.Y;
            if (Math.Abs(dx) <= w.Range + 1f && Math.Abs(dy) <= w.Range + 1f && Distances.IsAround(dx, dy, w.Range, Distances.Rise(World.Current, w.Z, t.dm_grid_z)))
                (found ??= new()).Add(w.Who);
        }
        return found ?? _none;
    }

    private readonly List<datum_component_connect_range> _none = new();
}
