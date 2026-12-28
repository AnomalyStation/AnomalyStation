# How creatures find their way (stage 5 of real-3d.md)

**Status (2026-12-28):** the search is built and tested; no creature uses it yet (part 2 below is still to be written).

## 1. The search (`src/Core/Motion/WayGrid.cs`, `WaySearch.cs`), built

- A tile with nothing on it is one place, its middle. Any other tile is cut into 4 x 4 cells of 0.5 m; a cell's place is its point farthest from everything solid,
  with the width that fits there. Doors do not count: whether one opens is asked on the way through (`IWayfarer.LetsThrough`).
- The cells are kept until something on the tile or beside it changes (`ShapeIndex` calls `WayGrid.Forget`); every 5 s a shape is compared again, since density has no notice.
- A* from place to place, wherever the body's strip is free (`MotionStep.IsFree`), up and down flights of stairs, one level down a hole (only for one who dares, as a
  detour of 20 tiles) and on wings through holes. Into a narrow gap it goes by a point straight in front of it.
- It counts visited places, not time (a cut tile counts as 20), and can be interrupted. Without a way it leads to the place nearest to the goal.
- Checked against a flood over a fine grid in 40 cluttered rooms: no way missed that is a hand's breadth wider than the body. On the layout of MetaStation Tall:
  0.2 to 0.3 ms for goals up to 25 tiles, 1.1 ms up to 150 tiles, about 0.9 us a visit and 20 us a cut tile.

## 2. The creatures (`LocomotionSeam.Creatures.cs`, a new `LocomotionSeam.Ways.cs`), to do

- **Who asks:** a `Wayfarer` per creature is both `IWayfarer` and `ICollisionView`. It enters what `can_cross_safely` allows and not the loop's `avoid`; a thing lets it
  through when the creature's own view says so or `CanAStarPass(thing.dir, can_pass_info)` does (remembered for a tick). It dares a fall when it chases a living mob and
  the fall costs less than half its health.
- **When:** searches run first come, first served, 800 visits a tick in all, at once while the tick's budget lasts; the shape index is refreshed first.
  Limits: tg's longest way x 1.5; 4,000 visits, 12,000 for long ways. After a failure ask again after 20, 40, 80, 160 ticks.
- **Following:** a walk keeps its way with the index of the next point. Straight to the goal when the strip is free (the way is dropped then); else to the farthest next
  point it can go straight to; else back onto the line between the last point and the next; else the way is thrown away. It slows down before a point so as not to run
  past it. Stairs and drops are walked straight, without the question whether the ground is safe (`WalksIntoHarm`); on wings `zMove` takes it through the hole.
- **Goals on another level:** `TryGoal` refuses them now; it should allow levels that are linked (`MapView.LinkedBelow`) for `WalkKind.Way`, and `Left` and `TilesTo`
  count them as more than one tile.
- **tg's path loops (bots):** `recalculate_path` of a creature sets `is_pathing`, sends the REPATH signal (it refreshes the access) and asks here; the answer goes to
  `on_finish_pathing` as the list of tiles, the goal's last (`generate_bot_path` needs that), or null without a way. `can_reach_target` asks here too.
- **The AI across levels:** `basic_targeting_strategy.cs:44`, `hostile.cs:384` and `pawn_same_z_as_key` give up a target on another level; linked levels should pass.
- Then: gameplay tests for each "Done when" of the stage, a load run (limit 0.8 ms a tick), a debug view, the deviation row DV2015.
