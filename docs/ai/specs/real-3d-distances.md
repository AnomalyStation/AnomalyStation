# Distances, sight and hearing (stage 8 of real-3d.md)

**Status (2026-12-29):** built and tested; the cost is in section 5. What a hand does goes by its own reach ([real-3d.md](real-3d.md) section 5.2), what a body meets by its shape.

About 1,800 places of tg's code ask how far something is or what is around (`get_dist`, `range`, `view`, `hearers` and their kin). They keep their names and their whole numbers. What
changed is what the numbers mean, so nearly all of these places are as in tg.

## 1. How far (`Infrastructure/Distances.cs`, DV2028)

- **Between real places.** The way goes straight from where the one stands to where the other does, in all three directions: a body or a loose thing at its own place, what flies where it
  is in its flight, what lies in something where that is, a turf and what is bolted down in the middle of the tile.
- **In whole tiles.** n is up to n and a half (`Distances.Whole`), so "within n tiles" is **2n + 1 metres** everywhere. tg's numbers for whole tiles in a line stay as they are; (5, 5) tiles away is 7 now, not 5.
- **Round.** `range`, `view` and `RANGE_TURFS` give a ball instead of a square: within 1, 2, 3 and 4 tiles there are 9, 21, 37 and 69 turfs instead of 9, 25, 49 and 81. The nine of radius 1 stay, since that is "the tiles beside".
- **To other levels.** A level is as far as it is high (`Distances.Rise`, 1 tile at the 2 m of a level), when tg links the two (`SSmapping.multiz_levels`). Two that are not linked are infinitely far.
- **What keeps the grid.** Where tg means "the next tile", because something goes from tile to tile or is built on them, the old count of steps is asked by name (`Distances.Steps`, 33 places): the path search,
  the cave maker, cable layers, ladders, the tram, a pull's tile, the AI's camera chunks. A range given as a box ("15x15", a screen) stays a box in `range`.

## 2. From level to level (`Infrastructure/Openings.cs`, DV2029)

| What | Goes to another level |
|---|---|
| Sight (`view`, `viewers`, `can_see`, creatures, turrets) | along a straight line from the eyes to the other's middle, head or feet, through open space and glass floors |
| Speech, emotes, sounds that walls stop | through the same openings, and round the edge of a floor |
| Sounds that go through walls (tg's `ignore_walls`, its default) | through floors too; the listener's client muffles them (DV39) |
| What tg lets through walls: pulses, EMPs, auras, camera shakes, radiation of a supermatter, pulls | through floors, by the ball around it (`range_through_floors`, 65 files) |
| Radiation pulses | along a straight line through an opening, weakened by what is in its way |
| Smoke, gases | through openings, tile by tile |
| Shots nobody aims by hand | up and down to a target the shooter sees: its middle, else its head, else its feet |
| What changes, burns or freezes tiles, throws or pushes things along the floor, or looks for devices | stays on its own level |

- **Which openings.** A tile is open between two levels where the upper one's turf is see-through and no ceiling that shuts out light hangs under it (`Openings.At`, what the client draws as open). For each square of 8 x 8 tiles
  it is kept whether it has any, until a turf or a ceiling there changes. So a question asked on a level without a hole nearby costs next to nothing.
- **Half behind a corner** one is seen: the line is tried to both sides of the other too, 0.3 m from the middle. A turf is seen when its near edge is.
- **A turret** is woken by whoever comes within its range on another level, floor or not (`datum_proximity_monitor.dm_add_levels`); then it looks, and shoots only at what it sees.

## 3. The measured table

A man against a wrench in 15 directions, the farthest place at which each question still says yes (`DistancesTests.EveryRadiusOfTgIsTwoMetresATileAndOneMore`). `get_dist`, `range`, `urange`, `view`, `oview`, `hearers`,
`get_hearers_in_view`, `_in_range`, `_in_LOS` and `can_see` say the same:

| tg's radius | 1 | 2 | 3 | 5 | 7 | 9 | 13 |
|---|---|---|---|---|---|---|---|
| wanted, 2n + 1 | 3 m | 5 m | 7 m | 11 m | 15 m | 19 m | 27 m |
| measured | 2.99 | 4.99 to 5.00 | 6.98 to 7.00 | 10.99 | 14.99 | 18.99 to 19.00 | 26.99 to 27.00 |

## 4. Tests

Core: `Tg/MultiZ/DistancesTests`, `SightAcrossLevelsTests`, `HearersAcrossLevelsTests`, `RadiationAcrossLevelsTests`, `WallScreenTests`. Gameplay with a real client: `ExamineAcrossLevelsGameplayTests`,
`SoundAcrossLevelsGameplayTests`, and `LevelFlightGameplayTests`: a trooper notices a player through a hole and shoots them, behind a closed floor never; a turret hits them there too.

## 5. The cost

Measured on 2026-12-29 with 100 bots on MetaStation, whose 50 awake creatures all hunt a player for every other half minute: the build before this stage and the one after it, one after the other on the same
quiet machine, both with a profiler for 40 seconds.

| Milliseconds a tick | Before | After |
|---|---|---|
| Who hears, what is in view, what is in range, how far (`hearers`, `view`, `range`, `get_dist` and their kin) | 0.54 | 0.72 |
| of it the look through openings (`Openings`) | none | under 0.01 |
| The whole tick while the two worlds were still alike (ticks 1000 to 1400) | 25.8 | 25.0 |
| The whole tick over two and a half minutes | 24.8 | 26.8 |

The last two rows point in opposite directions: after the first minute the two worlds are different ones. Most of the 0.72 is the creatures' own look round for somebody to hunt (0.54). Who hears a sound is first asked of the few who are near enough, and only
then of the view between, so a sound with nobody around costs next to nothing.

## 6. Known limits

- Fields that watch tiles (`connect_range`, proximity monitors) keep to their own level, except a turret's. So somebody who walks into a jukebox's range on another level hears it only at its next look around.
- A turret is awake for somebody behind a floor as well; it shoots at nobody it does not see.
- A creature sees from its eyes (1.3 m) and shoots from its middle (0.8 m), so over the edge of a floor its shot may hit the edge.
- A sound is placed by its tile for the listener's stereo, not by the exact place.
- The turfs of a shuttle in transit say themselves what is over them (`GET_TURF_ABOVE`), which the links of whole levels do not know: such decks count as not linked.
