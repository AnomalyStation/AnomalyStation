# Bodies with height: how stage 4 is built

The build design of stage 4 of [real-3d.md](real-3d.md) (sections 5.1, 5.4 and 5.9). Read it with `src/Core/Motion/MotionStep.cs`
(the movement step both sides run), `LocomotionSeam.Phase.cs` (how a body's crossing becomes tg's `Move`) and
`src/Shapes/WalkShapes.cs` (the shapes). It is built in four parts; each works on its own and is finished before the next.

| Part | What | State |
|---|---|---|
| A | Bodies collide with the shapes of things instead of whole tiles | done |
| B | Bodies have a height: floors, tables, stairs, falls | done |
| C | Pushes give a speed instead of a tile | done |
| D | What one steps on reacts to the feet | done |

## Units

A subunit is 1/256 of a tile, 1/128 of a metre. A capsule's coordinate has the middle of tile x at 256x; the shapes' frame
(`WalkShapes`) has the west edge of tile 1 at 0 and counts south. So `capsule X = shape X + 128`, `capsule Y = 128 - shape Z`.

## Part A. Collision with shapes

**The boxes of a tile.** `ShapeIndex` knows every thing whose walk shape reaches into a tile. For the movement step each tile has a
short list of boxes (`WalkTile`): west, south, east, north, bottom and top, clipped to the tile, relative to its middle; tg's pass
flags that go through it; what kind of thing it is (one can stand on it, a door, plastic flaps, a shell around a tile); and which of
the tile's things it belongs to.

**The server sends the shapes, not the client's own.** Most tiles are as their solid bit and their faces say: number 0. The rest
name an entry of a table (protocol 127, section 131 of [protocol.md](protocol.md)). A change sends the tile's new number and, once, an entry the client
does not have. So the two cannot disagree, and a client that draws a thing late still collides with it in time. The solid bit and the
face flags stay for those who mean the tile (doors' pictures, the camera, what one may build).

**The step** (`MotionStep.Boxes.cs`). Against boxes the body is a circle, as against bodies (until now it was a square against
tiles). The way of a tick is cut into pieces of at most half the radius. After each piece the body is pushed out of whatever it is
deepest in, to the nearest point outside, up to eight times. Taking the deepest first keeps a body gliding along a row of lockers from catching
on the joints. When it is still in something, half the piece is tried, then a quarter: into a gap that narrows it goes as far as it fits. All of
it on whole subunits, rounded outward, so both sides agree.

- **A box the body is already in** does not push it out: a door that shut on it, a machine built over it, a crate pulled after it. It may
  leave, or go along, but not deeper. When its middle is inside, the box is not there for it until it left: tg lets one leave a dense tile freely.
- **A press**: the body was stopped by a box within 45 degrees of its wish. The event names the box's tile, its thing and the side the body presses
  from. At tg's pace (the press timer), as before.
- **Doors**: while one presses a door's box, the body is drawn to the middle of the doorway (DV915). An open door keeps the ends of its leaves, a firelock its frame, as
  boxes; to who walks into the doorway they are gates (`BoxKind.GateNorthSouth`, `GateEastWest`): they draw the body in and are no press at all. Until protocol 131 they were a press: tg's
  `CanPass` let the body through the open door, so the server put it onto the door's tile while the client's own stood at the frame.
  tg lets everybody through an open door, so to a body wider than the opening (an alien queen, 1.7 m, at an airlock of 1.4 m) the frame gives way: it gets through the middle.
  A door's boxes go by whether it lets bodies through (tg's density), not by how far its picture has slid. When it begins to open or to shut it says in which tick that will change
  (`ShapeIndex.Foretell`), and the server tells the clients ahead (`CellShapeChange.In`): who presses against a door goes through it in the same tick on both sides, whoever opened it.
- Ladders stay three small circles (DV397).

**tg's side** (the D105 bridge, `LocomotionSeam.Footing.cs`). Most things do not fill their tile, so the middle of a body gets over tiles tg does not let its mob
onto: the niche before a shut door, the edge of a tile with a machine on it.

- *Leaning* (DV2008). The mob then stays on the tile it came from while its body leans over the next one. So tg never has a mob on a tile it
  refuses: its doors close, crush and stay airtight as they do, and a machine that is built finds its tile empty. The mob is always on a tile beside
  the middle of its body, or under it. It goes on when the body comes to a tile it may be on, or when the one under it opens (the door, a crate pushed on). Along
  a row of machines it walks beside them. Between two rows of them (canisters, computers) there is no such tile: the mob is put under its body then, onto the tile of a
  machine, as tg puts there who climbs one. Only a door's tile takes nobody.
- *Crossing.* tg's `Move` for every tile the mob comes to, as before; it answers for whatever does not stand still and is not in a list of boxes.
- *Pressing a thing*: tg's `CanPass` is asked first (a barrier for those it is meant for). When it lets the body through and the thing is dense, tg's `Move` into that tile. When not, what is left of
  tg's failed `Move`: the mob tries to leave its tile (`Exit`: the top of the stairs takes that for a step up), and `Bump` with that thing, not with whatever is topmost on the tile.
- *Pushing*: tg's `PushAM` goes by the side the body presses from: the mob may stand at a corner of the thing. The step goes on once the thing is out of the way (DV535),
  also when the body crossed a border in it.
- *A refused `Move`* (a `PRE_MOVE` veto): the body goes back inside its tile (`ClampToTile`), as before; one that leans, to the border.

**Mechs and ridden vehicles** use the same step with their own radius.

**Creatures** ask the same boxes whether a straight strip is free, as wide as they are where they stand (a queen in a low tunnel gets through where she would not in a hall). tg's path search still thinks in tiles (stage 5). For them alone the server also asks each thing
for its own rule (a spider and its web): nobody predicts them.

**Things that act on "whoever stands on my tile"** (a closing locker, a scanner) can now have somebody at the tile's edge, beside them. They take a standing one only when the
middle of its body is within 0.6 m of theirs; who lies there is taken as before.

## Part B. Height

**State** (`MotionStep.Height.cs`). `MotionState.Height`: how high the feet are over the floor of the body's level, in subunits; for a moment it may be more
than a level. `VelH`: the speed up, in velocity units, 0 while the feet are on something. Constants: gravity 9.8 m/s2 (803 units a tick: 8 ticks off a table, 13
for a level), a step of 0.36 m (46 subunits); a body has a height of its own, whatever its posture (below). The view says how high a level is (`LevelHeight`). A box that reaches a
level's height or more never carries anybody and is in the way at any height.

**How high a body is by nature** (DV2030; `MotionParams.Tall`, `LocomotionSeam.Sizes.cs`): as high as its picture. A drawn row is 5 cm.

| Who | Height |
|---|---|
| A person, with the hair and without a hat | 1.5 m; tg's tall ones up to 1.6 m, short ones and dwarfs down to 1.0 m |
| A monkey | 1.1 m |
| A creature | from the floor to the top of its picture, its hovering included: a lizard 0.25 m, a mouse 0.55, a corgi 1.2, a cow 1.25, a carp 1.6, an ash drake 2.2, the alien queen 3.0; at most 8 m |
| A creature that is drawn as a dressed-up person (a trooper, a pirate, a skeleton) | a person's |
| An exosuit | its picture |
| A mob that a model draws (the AI and the Cybersun ruin's core, tg's crate mimic: `PropKinds.IsModelledMob`) | the model, for its width too; shots and hands meet the model's boxes, as a vehicle's (`Bodies.ModelOf`) |
| A ridden vehicle, with who rides it | 1.8 m |

- **It stoops.** In its own movement no body is higher than 1.8 m, so a dragon and an exosuit pass every door. To others it is as high as it is there.
- **What makes one larger, smaller or flat** (DV2031: a growth serum, gigantism, a shrink ray, a vending machine that fell on them, a shapeshift, an admin) sets the picture's matrix in tg, each in its own way,
  so the matrix is what counts: the body is as many times as wide and as high. So is it with another picture (a slime that grew up). `Measure` looks at every body that moves once a tick, at one that rests twice a
  second and as soon as its matrix is another one, and measures it anew only when its picture or its matrix is.
- **A low room** (DV2031, `MotionStep.SizeAt`). Where the ceiling is too low for a body, all of it is smaller, height and width: it ends 0.1 m under the ceiling. It grows again where there is room. The lowest
  ceiling over the tiles that it is over counts, those with a wall in them left out. On a flight of stairs it is as small as at the two ends, so it does not grow and shrink on the way up. A lattice or a catwalk over open space is a ceiling too. One that just fits
  (an exosuit of 2.0 m in a room of 2 m) stays as it is. One that grows beside a wall is not put aside: it slides off the wall's next corner as it walks on. The way it moves, what it is in the way of, its
  picture, what hits it and what reaches it all ask this one rule; only a hand's reach goes on from 1.3 m for everybody. The queen used to have a rule of her own (DV1713).
- **The ceiling.** Who flies up stops with the head at the ceiling and is drawn whole; one that is higher than the room flies through a hole into it getting smaller on the way. Only who *stands* on something (a table, a crate) in too low a room is drawn pressed together, as if they stooped; the
  lower the room over it, the more, without a jump on the way up (`BodyEyes.CeilingFit`). A hat is no part of the body: a flier's picture goes down by what the hat is too high, 10 to 25 cm.
- **Who lies** (DV2031) is low: a third as high as standing, a person 0.5 m, in every movement, so they crawl and drift under what is higher than that. The body in the movement stays round and upright: it is as
  wide to every side whichever way they lie, so nobody gets stuck by turning. What is hit and reached is the body as it lies, along the floor (`Bodies.LyingBox`). Other games do the same: the Source engine and
  Unreal keep an upright box or capsule and make it lower (for prone about a ball), Minecraft makes a crawler a cube of 0.6 m, and shots ask the drawn body. What they tread on is what is under their sides too.
- The ends of a body are flat in the movement; the dev menu draws it as the capsule it stands for, and one along the floor for who lies.
- **Recoloured creatures.** tg composes the icons of carps, ponies, gutlunches and garden gnomes from a greyscale configuration, so no `.dmi` holds them. The table of drawn pixels has the union of the layers of
  every such configuration under `gags:TYPE`, whatever the colours. Without it such a creature was as wide as a person, and a shot met a box of a man's size around it.

**What carries a body** is the highest of: the floor of its level (always: that a floor is missing is a change of level, below); the slope of a flight of
stairs under its middle; the tops of the boxes under any part of it. A box counts only when it would hold this body (a mouse is not carried by a
table) and when its top is no higher than the feet and a step; from the floor nobody steps onto a box by walking. A body on the floor with neither a box nor a flight under it asks nothing.
**Low things** (`BoxKind.Low`: beds, the small steps) are in nobody's way: they lift the feet at 1.8 m/s onto a mattress or a step, and a body that leaves them walks down up to 0.56 m without a fall.

**A tick.** The way goes in pieces, as in part A; a box is in the way when it reaches higher than the feet and a step and lower than the head. After each piece the
feet go to what carries them, unless that is lower than a step: then the body has left the ground. In the air it keeps the speed it had, takes
no steering, wind or belt, and presses nothing; it falls, and lands on what is under it. In a box already (it slid off a table against a machine) it is
pushed out gently.

**Changes of level** follow from the state after the step alone, so both sides say the same:

- over the top border of a flight: a level up, the height less by a level;
- onto a tile that is open below (`WalkTile.Open`) while the feet are on the floor: a level down, the height more by a level, and so it falls;
- in the air, when it comes down to the floor of a tile that is open below: the same, its speed kept.

**tg's side.** For a body with a place of its own `FlightSeam.FallTo` starts no arc: tg's `zMove` comes at once, `zImpact` with its levels when the body lands. A fall
through several levels is tg's chain of `zFall`, level by level, as the body gets there. A flight under the hole takes a fall of one level at once, as in tg. Thrown and buckled
mobs, vehicles and things keep the arcs.

**Stairs** (DV2011). The flight is a slope over its tile. One gets on at its low end; its sides and its high end are in the way as far as they are higher
than a step, except for one who is on a flight beside it. At the top the body comes to the tile ahead, and tg's `Move` into it is what tg's stairs take for a climb.
A flight with no level above it (a map's scenery) is a flat picture.

**The rim of a hole.** A body with its feet in the upper half of a level and in the air or on a flight, is held by the floor of the level above
and by what stands on it, so that nobody slips under a floor on the way up. In the lower half, and on a table, one ducks. Past the upper end of the flight that floor is where
the body goes to, so there only what stands on it is in the way.

**Tables, crates, railings.** tg's climb stays (its wait, its messages); its slide ends with the body on top. There it walks over whatever is no more than a step higher
(`LocomotionSeam.IsOver`), a railing too, and off the edge.

**What one stands on** (DV2016) is what tg elevates people on or lets them walk on from: tables, crates, racks, safes, canisters, tanks, beds, the small steps. The top of its box is where a ray
down the middle of its model ends, so one stands on the lid of a shut crate and on the bottom of an open one. tg's own 12 to 14 pixels are not added to it: with both, a climber hung half a metre
over the crate (found in the second play test; the tests had looked at the height of the body and not at the shift of its picture).

**Furniture and things** (DV2017). Chairs, beds and other furniture that people walk through have boxes too (`BoxKind.Things`), which only things ask: tg's `Move` of a crate, a locker, a machine or a
chair into such a tile is refused (`LocomotionSeam.Obstructs`), and the client does not guess that one can push it there. That is what is a model, reaches over 0.35 m and begins under 1.2 m, and has a
box within 0.25 m of the middle of its tile; `WalkShapes.Under` lists what is left out.

**Bodies among each other**: only those whose heights overlap are in each other's way. One that stands in another (somebody got up under it, a creature had let it pass) slides out of it, 0.13 m a
tick, instead of being put beside it at once. The client steps its own body ahead of the server and knows only where the others were some ticks ago: it takes them on from
there as they last walked (`ReplicaEntity.WayTo`, at most 10 ticks), tick by tick beside the own body and up to where they touch it, so one who runs behind another does not run
into where the other was. What a body was put out of the own one by is no walk: it goes on only until the two touch. The client steps its frames again when it has taken in all that
has arrived (`ReplicaWorld.OwnStateWaits`), for a tick's positions come right after the change that has it do so.
A creature that still stands in one's way after half a second lets one through; it says so 6 ticks before (`Flow.Period`), so both sides let one pass in the same tick.

**Hits, reach, throws and beams** ask for the height of a body's feet (`Bodies.PlaceOf`), and look at the level below an open hole too: whoever is high on the stairs reaches into the level above
and can be hit from there. Lag compensation keeps the heights with the points.

**On the wire** (protocol 128): the own state has `Height` and `VelH`; any other body its height only when it is not 0; a tile's shape says whether it is open and which way
its flight goes up. The client draws every body with a place of its own at that height, in the own view too; nothing guesses a rise from the map any more.

**What goes**: `OnClimbable`, `IsClimbWalkable`, `ICollisionView.LevelShift`, the guesses of falls and stairs in the replica, the arcs of falling walkers.

## Part C. Pushes

A shove is the push of a stumble (`Lurch`) with another profile: it starts at once, carries a body tg's tile (2 m) over a free floor in
10 ticks, 0.36 m in the first and evenly less in each next, and acts on one who cannot move and on one in the air too. The body's own walk is
added. It is part of the motion state, so the client replays it from the server's state like a walk; the view catches up in 0.3 s with what
had happened before the client heard of it.

**What it is shoved into** (`LocomotionSeam.ShoveOf`) decides tg's results, and it is asked before the body moves: the push is walked ahead on
a copy of the body by the real step. The nearest of these counts, met head on (within 45 degrees of the way) in 2 m less the body's radius: a
thing the body presses, a person who stands or lies, any other body in the way, an open locker whose middle comes within 0.6 m. A
thing that a walker would push along gives way and does not count. The body then goes up to what stops it.

tg's other forced steps of a mob are the same push (`PushAway`, `PushToward`): blows at cyborgs, mechs' punches, vortices, the wizard's hammer.
Repeated weak ones are a pull (`PullOrStep`, DV357). `Slide` stays for tg's own rides (a tram, a lift, a pulled body), and a body that has
one is moved by tg's step.

## Part D. Feet

What reacts to being stepped on (peels and soap, glass and caltrops, light tubes and spectacles, mousetraps, beartraps, mines and
wards, pressure plates, rakes, snap pops, food and toys that squeak, mice, frogs and roaches) asks where the feet are: it acts when
a body's feet come over the thing as it is drawn, not when the body comes to its tile (`LocomotionSeam.Feet.cs`, DV2014).

- **The feet** are 0.15 m around the middle of one who stands; one who lies is as wide as the body (0.35 m). They are looked at
  after the body's step, once a tick, along the way it went, so nothing is jumped over at a run.
- **The thing** is what is drawn of it: a mob's body, a model's boxes, or a loose picture, a circle as wide as its drawn pixels. The
  feet must be at its height (0.36 m), so what lies on a table is stepped on by one on the table, and a fall counts where it ends.
- **Onto it and off it.** What the feet come onto gets tg's "entered", what they leave gets tg's "exited": a mine clicks under the
  foot and goes off when the foot leaves it. What is put under standing feet waits until they come back, as in tg.
- **In the air** the feet are nowhere: one who is thrown over a mine does not touch it, one who lands on it does. One who is put
  somewhere (a teleport, out of a locker) steps onto what lies there.
- **By the tile, as in tg**, stay: what fills its tile (a wet floor, fire, a belt, lava, webs, blood), and whoever has no feet of
  its own on the floor (a rider, an exosuit, a rolling crate).

A thing is marked by one empty interface (`ISteppedOn`); its tg code is untouched. tg's signal of the tile goes to all listeners but
the marked ones, and the marked ones get the same call from the feet.

## Tests

- The motion step alone: a corner, a joint between two boxes, a gap of 0.72 m and one of 0.68 m, a start inside a box, the same
  result on both sides for random ways among random boxes.
- The passage check of stage 1, walked by the real step.
- Gameplay, with a client that predicts: past a locker beside a wall, into a doorway, a push of a crate, a chair; then a table, stairs up and
  down, a fall; no correction in any of them.
