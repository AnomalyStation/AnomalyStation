# Moving about in open space: who walks where

Status: built (DV2065), on top of free flight, jetpacks, kicks off floors and ceilings and bouncing (DV2045, DV2046, DV2048, DV2051, DV2066).
Walking on the sides of walls and on undersides is left for later, as a piece of work of its own.

## The rule

| | Without magboots | With magboots switched on |
|---|---|---|
| Floor or plating without gravity | floats; kicks itself off it | walks |
| Roof of a level below | floats; kicks itself off it | walks |
| Lattice, catwalk | floats; holds on to it by hand | walks |
| Top of a grille, a girder or another metal structure as high as its level | floats; holds on to it by hand | walks |
| Solar panel field (floor tiles with lattices and catwalks between) | floats | walks everywhere on it |
| Rock, sand, a wooden or a carpet floor | floats | walks, as in tg |
| Side of a wall, underside of a deck | floats; holds on to it by hand | floats; holds on to it by hand |
| Empty space | drifts; a jetpack, a throw or a shot steers | the same |

In one sentence: without magboots there is no walking where there is no gravity; with them one walks on whatever metal is under the feet.

## How it feels

1. **Coming on.** Whoever wears magboots and comes within a step's height over such a surface is pulled down onto it and stands. That is
   what roofs did already.
2. **Walking.** As on a floor, at the slower pace that tg gives magboots, with the sound of steps on a catwalk.
3. **Coming off.** Over the edge of the last lattice one drifts on at walking speed. Space makes the edge; nothing holds one back there.
   Switching the boots off lets one float where one is.
4. **Without magboots** one gets along by hand: within an arm's length of a wall, a lattice or a railing one pulls oneself along at half
   the walking speed, floating. A lattice or a catwalk is in reach from a metre over it, and the keys lead down to it and along it wherever
   one looks; only Space and Ctrl lead off it. It is the only way back to an airlock for who has neither boots nor a jetpack.

## Solar fields

On MetaStation the rows of panels stand on real floor, but the lanes between them are catwalks over empty space (167 of them in the four
fields). tg's boots hold on a turf only and let go on every lane. With the rule above the whole way from the airlock to the last panel can
be walked, with the cables, the panels and the tracker in reach. A test walks such a lane from the floor at its end, lays the cable on its
catwalks, fastens a panel and sets up the console, with and without delay on the line.

## How it is built

- `LocomotionSeam.BootsHold` is the one place that says where boots hold. It takes the structures on a tile into account as well, by a
  property of their type (`obj_structure.dm_holds_boots`: what conducts electricity, lattices and girders), and only while they are bolted down.
- A lattice lies at the floor's height. A wall, a grille and a girder fill their level, so one stands on them on the level above. Over a lower thing (a safe) the boots do not hold: its top is out of their reach.
- The client is told where its boots hold by the masks it gets already (`MotionParams.GravityMask`, `WeightBelow`), so it foresees
  landing and walking on and costs no new traffic.
- The boots are looked at each tick of their wearer, before the push of a step over an edge and before a fall (`LocomotionSeam.CheckBoots`):
  where a lattice is built, cut or blown away they take hold or let go at once, and who loses it floats where they are.

## Decided

1. Pulling oneself along by hand without magboots stays.
2. Magboots do not stop one at the edge of the last tile.
3. Magboots on walls and undersides, with the view turned over, as in Space Engineers: later, as a piece of work of its own.
