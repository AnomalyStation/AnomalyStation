# How creatures find their way (stage 5 of real-3d.md)

**Status (2026-12-29):** built and measured. Every creature without a player walks by it, and flies by it since stage 6; tg's own search stays for what is not a creature's
walk (the navigate verb, the leash, the path debugger, some spells and circuits).

## 1. The search (`src/Core/Motion/WayGrid.cs`, `WaySearch.cs`)

- A tile with nothing on it is one place, its middle. Any other tile is cut into 4 x 4 cells of 0.5 m; a cell's place is its point farthest from everything solid,
  with the width that fits there. Doors do not count: whether one opens is asked on the way through (`IWayfarer.LetsThrough`).
- The cells are kept until something on the tile or beside it changes (`ShapeIndex` calls `WayGrid.Forget`); every 5 s a shape is compared again, since density has no notice.
- A* from place to place, wherever the body's strip is free (`MotionStep.IsFree`), up and down flights of stairs, one level down a hole (only for one who dares, as a
  detour of 20 tiles) and on wings through openings. Into a narrow gap it goes by a point straight in front of it, and from one cell to the next, where the straight strip
  would cut a corner, first abreast and then on.
- It counts visited places, not time (a cut tile counts as 20), and can be interrupted. Without a way it leads to the place nearest to the goal.
- Checked against a flood over a fine grid in 60 cluttered rooms: no way missed that is 6 cm wider than the body, and none given that is narrower. On the layout of
  MetaStation Tall: 0.2 to 0.4 ms for goals up to 25 tiles, 0.9 ms up to 150 tiles, about 0.8 us a visit and 20 us a cut tile.

Of the links the plan lists, these are not there: ladders and lifts (no creature of tg's takes them on its own), climbing (none climbs a table to get somewhere) and
smashing (a creature that smashes does so by its own mind, where it is stopped).

## 2. The creatures (`LocomotionSeam.Creatures.cs`, `LocomotionSeam.Ways.cs`)

- **Who asks:** a `Wayfarer` per creature is both `IWayfarer` and `ICollisionView`. It enters what `can_cross_safely` allows and not the loop's `avoid`; a thing lets it
  through when the creature's own view says so or `CanAStarPass(thing.dir, can_pass_info)` does (remembered for half a second). It dares a fall when it hunts somebody
  and has health for twice the fall.
- **When:** searches run first come, first served, 800 visits a tick in all, at once while the tick's budget lasts; the shape index is refreshed first.
  Limits: tg's longest way x 1.5; 4,000 visits, 12,000 for ways of more than 60 tiles. After a failure it asks again after 1, 2, 4 and then every 8 s.
- **Following:** a walk keeps its way with the index of the next point. Straight to the goal when the strip is free; else to the farthest of the next eight points it can
  go straight to; else back onto the line between the last point and the next; else the way is thrown away. Stairs and drops are walked straight, without the question
  whether the ground is safe (`WalksIntoHarm`). One that does not get on for a second throws its way away and asks again.
- **On wings** (DV2020) it goes to its goal in three directions: straight, at the goal's own height, where the body's strip is free on every level it leads through; else at the height it has; else along
  its way, near the floor, over to the middle of an opening and up or down there. The search itself knows levels, not heights: over a table on whose other side somebody stands it goes round.
- **Goals on another level:** a walk with a way, and one on wings, take them when the levels stand one over the other (`AreJoined`); `TilesTo` counts them as two tiles or more, but as one when the
  creature is an arm's length under or over them with no floor in between, so that a carp bites from below.
- **tg's path loops (bots):** `recalculate_path` of a creature asks here; the answer goes to `on_finish_pathing` as the list of tiles, the goal's last
  (`generate_bot_path` needs that), or null without a way. `can_reach_target` asks here too.
- **The mind across levels:** `basic_targeting_strategy`, `hostile` and `pawn_same_z_as_key` keep a target on another level of the same stack; whether it is seen is
  asked through the openings between them (DV2029, [real-3d-distances.md](real-3d-distances.md)).
- **To look at it:** `shapes ways` in the client's console (or the dev menu's Physics tab) draws the ways of the creatures around: green from point to point, yellow straight to what one is after, red where
  it does not get there. `waylist WHO` lists them.

## 3. What it costs

Measured with 100 bots on MetaStation, where all 50 awake creatures were made to hunt a player for every other half minute (before stage 6):

- Finding the way and steering along it: **0.4 to 0.6 ms a tick while all of them hunt** (the limit is 0.8), 0.2 to 0.3 otherwise. 17 to 25 searches a second with 75 to 163 visits a tick; nothing was
  left waiting. The worst tick took 13 ms, once; otherwise 1.3 to 2 ms.
- The creatures' whole steps, bodies included: 1.1 to 1.3 ms while hunting, 0.6 to 1.0 otherwise (the limit is 1.5).
- Only 5 to 17 % of the searches found a way: most creatures of the station stand behind doors that do not open for them. They go to the nearest place then, and ask ever more rarely.
