# Real 3D: collision shapes, real distances, free bodies

Status: agreed with the owner on 2026-12-27 with the answers in section 10 (D483). Stages 0 to 8 are built and measured (stage 4: [real-3d-bodies.md](real-3d-bodies.md), stage 5: [real-3d-ways.md](real-3d-ways.md), stage 7: [real-3d-things.md](real-3d-things.md), stage 8: [real-3d-distances.md](real-3d-distances.md)). The owner's play tests up to 2026-12-30 are done and what they found is fixed. The work is done in the branch `3d-enhancements`, apart from `main` and from the roadmap.
Left, in this order: one complete run of all tests on the final state, the whole-station ones included (since the last one only the pieces that a change touches were run), endless space
([endless-space.md](endless-space.md)), jumping and sprinting (stage 9). Four questions are open (section 10). The movement part builds on the
study [12-full-3d.md](../research/12-full-3d.md). New here: a shape for every object, creatures without a player, and their
navigation.

## 1. The goal

The owner's wish (2026-12-27):

- Everything has its own collision shape. Aim, shots, melee and all damage go by it.
- Every radius is a real distance in 3D, so a button can be pressed from another floor.
- The tile grid is only for building. Dragging and moving things work as in a normal 3D game.
- Every creature, with a player or without, is a physical capsule and moves about as players do. None steps from tile to
  tile. Where the old navigation cannot work in such a world, it is replaced.
- Falls, pushes and flight are physical. A body flies in any direction and between levels; for now the only limit is the
  number of levels.
- Nothing limits aiming at things on another level.
- Later: jumping, sprinting and more on top of this.

## 2. The stages

| # | Stage | What a player notices | Needs | Size |
|---|---|---|---|---|
| 0 | Measurements, wall buttons | Only the alarm itself presses the alarm | | small |
| 1 | Shapes for everything | The crosshair picks exactly what it points at, at any distance | 0 | large |
| 2 | Hits and reach by shape | Shots, blows and hands meet what one sees; buttons work across floors | 1 | large |
| 3 | Every creature is a capsule | Animals, monsters and bots move as smoothly as players | 0, 2 for their attacks | large |
| 4 | Bodies with height | Real falls, stairs and pushes; one walks past a locker, not around its tile | 1, 3 | very large |
| 5 | New navigation | Creatures find their way through gaps, up stairs and between levels | 3, 4 | large |
| 6 | Free flight | Flying in any direction and through levels | 4, 5 for creatures | medium |
| 7 | Loose things | Crates and items are dragged, pushed and dropped as real objects | 4 | large |
| 8 | All other distances | Hearing, sight, explosions and auras are round instead of square | 2 | medium |
| 9 | Jumping and sprinting | New moves | 4 | small |

Each stage is playable on its own and ends with a play test by the owner. Stages 2 and 3 touch mostly different code and
can be worked on side by side, and so can stage 8 and stages 4 to 7. The sizes compare the stages with each other. There
are no dates, because nothing has been measured yet.

## 3. Where the tiles still show

Found by reading the code at the start, not by reproducing each case in the game.

| What a player sees | Why |
|---|---|
| A click on the wall presses the alarm hanging there (gone since stage 0) | tg passes a hand's click anywhere on that wall tile to the alarm (`redirect_attack_hand_from_turf.cs:128`) |
| A shot hits something it flew past | `modules/projectiles/projectile.cs:525`: a dense object is hit by any shot that crosses its tile; another one is hit when the crosshair was on it |
| Shots of turrets and creatures ignore height | Only a player's aimed shot is a 3D line (DV94); the rest use tg's flat rule |
| The hand reaches 2 m or 4 m, depending on where one stands | `adjacent.cs:61`: one's own tile and its eight neighbours |
| A button on the floor below cannot be pressed | Hands reach only upwards through an opening (DV425) |
| One slips on a peel lying a metre away | `slippery.cs:339`: it triggers when the tile is entered |
| A small step cancels a long action | `datums/timed_actions.cs:284`: it is cancelled when the tile is left |
| Nobody gets past a small locker | `LocomotionSeam.cs:279`: a dense object closes its whole 2 x 2 m tile |
| Creatures move in jerks and get stuck behind machines and windows | They take one-tile steps, chosen by a search that sees only walls (`map.builtin.cs:205`) |

## 4. Rules for the whole work

1. **tg decides, geometry measures.** Shapes answer "do they touch" and "how far is it". What blocks what, who may pass,
   how much it hurts and what happens next stays tg's code and numbers (D86).
2. **tg still sees tiles.** A body's tile is the tile and level under its centre. Every border it crosses stays a real tg
   `Move` (D105), so doors, air, areas and everything else that reacts to tiles keeps working.
3. **One set of shapes.** The server, the client and the tools use the same code and data for shapes and for where a thing
   is placed, so what one aims at is what gets hit.
4. **Our own movement code, no physics engine.** The client predicts its own body by repeating the server's steps exactly
   (D314). The physics library considered in D32, Bepu, promises equal results only on one and the same machine, so it
   cannot do that between a server and its players. Capsules against boxes need no engine.
5. **One stage at a time, in the branch `3d-enhancements`,** finished: its gameplay tests, its measured cost, the owner's
   play test. `main` keeps the old behaviour, so a stage needs no switch back: the old code goes as soon as the new passes.
   The branch is brought up to date with `main` before and after every stage, and goes there when the owner says so.
6. **What is not converted keeps working.** When tg code moves a creature by one tile, its body slides there, as a
   player's does today.

What stays on the grid: walls, floors, windows, doors and the places of machines; pipes, cables and disposals; power, air,
gas and fire; areas and the map format; and tg's rules between built things (a console finds the machine beside it).

## 5. The design

### 5.1 Shapes

Every thing gets up to two shapes:

- The **hit shape** is what the crosshair, shots, blows, thrown things and hands meet. It follows the drawn thing closely.
- The **walk shape** is what moving bodies bump into: a few plain boxes, or none. An alarm on a wall can be hit but not
  walked into. The shape also says whom it stops: everybody and everything, or only things and not creatures.

| Thing | Hit shape | Walk shape |
|---|---|---|
| A 3D model | A few boxes made from the model by a tool, their sides on sprite pixels (6.25 cm) | One or a few boxes around it |
| Walls, windows, doors, railings | The boxes the client aims at today (`PieceBoxes`), without their extra thickness | The same |
| Tables | The top and each leg, from the model | One block up to the top, for thrown items too: what lies on a table's tile lies on the table, so a thing thrown between the legs comes down before it |
| Chairs, stools, beds | Boxes made from the model | Plain boxes that stop things and let creatures through |
| Items and other flat pictures | The outline of the picture | None; a solid thing without a model fills its tile |
| People | The drawn body parts, as today (DV95) | A capsule |
| Creatures | The picture as the shooter sees it, since it always turns to the viewer | A capsule, sized by type |

**Chairs and beds** stay open to every creature for now, as in tg, but a shot, a thrown item or a dragged crate hits them. A
bed on wheels with a patient on it is solid for everybody in tg and stays so. Closing them for creatures later is one word
in their entry of the catalog.

**As few boxes as possible.** Every box costs time in each shot, look, hand and step that comes near it, so a thing gets at most
six, and one more for each metre that it is bigger than a tile. The parts of a model that always stand together share one shape;
only doors, lids, drawers and parts that come and go have their own. A shut locker or crate is one box around it, an open one is
hollow. A gap under 25 cm is closed, a bump of a pixel is dropped, and a machine is solid behind its glass and panels. Of 1,122
models that leaves 1,791 shapes with 3,910 boxes, 2.2 each; more than half are a single box. None is made by hand. A metal chair keeps
six: the seat, the back, the legs and the free space between them.

The tool's first version followed every pixel of a model, with up to 48 boxes for each of 3,807 parts and 42,000 in all: a crate had
117. That is exact and useless: nobody can see whether a shot met a crate's hinge, and all of it would have to be asked every time.

**Where the code goes.** A new library without Godot, `src/Shapes`, used by the server, the client and the tool. The
client's code that picks a model, fits it and places a thing on its wall is already free of Godot and moves there
(`godot/scripts/Shared/Models`, `WallMounts` in `Shared/World/ChunkPlanner.cs`, `WorldGeometry`, `Shared/Play/PieceBoxes.cs`).
The tool writes a table that is built into the server, like the body-part masks (D179): the server reads no 3D models
or pictures while it runs (D104), only the catalog's text. A part marked `"passable"` in `models.json` has no shape. The boxes of
models as high as a wall are made for walls of 2 m, the height the game is played with; for another height (the server's
setting) they would have to be scaled.

**Finding them fast.** Each tile lists the things whose shape reaches into it, because a wall alarm stands on one tile and
hangs over another. A shot or a hand asks only the tiles along its line.

**The passage check.** A test walks a capsule over a map twice, by the old rule and by the shapes, and lists every
place that opens or closes. Two rules keep locked rooms locked: a shut door also closes the sides of its doorway, and a machine
built into a line of walls closes it from side to side. A gap under 0.7 m stays shut for a person anyway. What does open are
corners of a tile or two that furniture closed off: one squeezes past a locker into them. The same walk with a crate shows
where a chair or a bed would close its only way.

### 5.2 Distances

A tile is 2 m. A distance of n tiles in tg becomes **2n + 1 metres**, measured to the nearest point of the thing's shape. Only
what a hand does goes by the hand's own reach: **2 m from the eye**, and 2 m more for every further tile. That reach is a
setting of the server (`HAND_REACH`, 1 to 6 m), and the dev menu's Physics tab or the command `reach` changes it while the
game runs, for everybody at once. How the rest is measured, from level to level too: [real-3d-distances.md](real-3d-distances.md).

| tg's rule | Tiles | Metres |
|---|---|---|
| Touch, press, pick up, use a tool, hit | 1 | 2 m from the eye |
| Hit with a long weapon | 2 | 4 m |
| An open window works / only shows / closes | 1 / 2 / 5 | 2 / 4 / 10 m |
| Telekinesis | 15 | 30 m |
| Sight and hearing | 7 | 15 m |
| A long action is cancelled | on leaving the tile | after moving 0.5 m |

These are starting values, to be tuned in play. With the eye at 1.3 m, 2 m of reach means:

| What one reaches for | In reach |
|---|---|
| A thing on the floor | up to 1.5 m away |
| A button one floor up, through an opening | up to 0.9 m to the side |
| A button one floor down, through a hole | no |
| A lamp in the upper half of a room two levels high | no, it hangs 2.5 m over the eye; from a table, yes |
| A device on the wall behind a table | no, the wall is about 2.3 m from the eye; one climbs the table |

The eye of one who stands on a table in a room 2 m high would be in the ceiling. It stays 0.15 m under it, as the camera does.

A hand needs a **clear line** from the eye to the point it touches. tg's list of what blocks a hand stays (`ClickCross`),
so nobody reaches through glass or through a solid floor.

### 5.3 Shots, blows and throws

- One routine finds the first shape on a 3D line. Bullets, beams, blows, thrown things, hands and creatures all use it.
- A player's gun that can fire does so on every press and while the trigger is held, along the crosshair, whatever is or is not
  under it and however far that is (DV2040, DV2041).
- Turrets and creatures shoot along a 3D line from the muzzle to the target's body.
- Every shot ends after its range, in open space too, and both its range and its speed count the way along its line (DV2036): most
  bullets and beams 100 m, a sniper's round 800 m, up and down as well as ahead.
- A stray shot hits the furniture, machines and fixtures it touches, chairs and beds included. It passes loose items, the
  things one can pick up (tools, guns, clothes, food, papers), unless the crosshair is on them. For items that is tg's own
  rule, and it keeps litter from becoming cover.
- A blow lands on the first thing the crosshair's line meets within the weapon's reach.
- The server's rewind for a shooter's delay (DV527) covers every moving body.

### 5.4 Bodies

Players, creatures, vehicles and dragged things share one body: a position, a height above the floor, a speed in three
directions, a radius, a standing height and a posture. The positions stay whole numbers (1/256 of a tile), so a replay
stays exact.

The movement code (`MotionStep`) gets:

- **Collision with walk shapes** instead of whole tiles. Built things face one of four ways, so their boxes stay square to
  the grid and the arithmetic stays simple. Touching a thing while walking into it is tg's `Bump`, at tg's pace.
- **Height**: gravity, floors and ceilings, slopes for stairs, stepping onto low things without a key. A body is as high as
  it looks, from a lizard's 0.25 m to 4 m, a person 1.5 m (DV2030, [real-3d-bodies.md](real-3d-bodies.md)); it is smaller
  where the ceiling is too low for it, larger or smaller when something makes it so, and low when it lies (DV2031).
- **Levels**: a body that passes the border between two levels makes tg's level move there. Falling is no special case any
  more. The damage is tg's, by the height fallen; a level is 2 m.
- **Pushes**: a shove gives a speed that carries a body tg's one tile (2 m) over a free floor. Walls and people in the way
  stop it by tg's shove rules, and an edge lets it fall.
- **Stepping on things**: 212 places react when a tile is entered. Those that mean "stepped on it" (peels, glass, traps,
  mines, pressure plates) react when the feet touch the thing. Those that mean "is on this tile" (fire, water, belts) stay.

### 5.5 Creatures without a player

**What stays:** tg's AI picks targets, decides and attacks as it does now.

**What changes** is the last step of every order: not "step one tile" but "walk to this point at this speed".

- Every living creature gets a body when it is created. Today only players' bodies are driven: the gate asks for a
  connected player (`LocomotionSeam.Phase.cs:175`). It will ask the creature itself: stunned, tied, dead, pulled.
- tg's move orders (`SSmove_manager`) stay as orders: who, where to, how near, how fast, when to stop. The one-tile step
  sits in eight lines of `movement_types.cs`; for a body they set its goal instead. About ten behaviours step by themselves
  (random walks, the dog, the goose, the monkey) and get the same goal.
- The speed is tg's delay per tile turned into metres a second, with the players' gathering and losing of speed.
- **Steering** turns the goal into a direction every tick: toward the next point, away from walls and bodies close by. A
  creature that has not moved for half a second tries the other side, after a second a new way. Its mind is told of every
  firing of the order that got it nowhere, as of a step that failed; tg counts them and gives up by its own numbers.
- **Sizes** come from the picture, with a list of exceptions: small (a mouse, 0.2 m), a person (0.35 m), large (up to
  0.9 m). Nothing gets wider than that, so whatever passes a one-tile door in tg still does.
- **Who blocks whom** stays tg's `density`: mice and cockroaches block nobody. A friendly creature steps aside for a player,
  where tg swaps their places.
- **Attacks** reach as far as a player's hand. A creature wider than a person reaches further by the difference, so
  neither side gains. A creature still closes in to about 1 m, which looks right.
- **Sleep** stays tg's: away from the station a creature with no player near does nothing. A body that stands still costs
  almost nothing.

AI eyes and holograms already fly freely (DV423, DV429) and only gain height in stage 6.

### 5.6 Finding the way

**Can tg's navigation stay?** Only in part:

| Part | In the new world | Verdict |
|---|---|---|
| Choosing a target and what to do | Does not depend on how a body moves | Stays |
| Move orders | Good as orders; only the one-tile step is wrong | Stays, the step is replaced |
| `get_step_to`, behind the most common creature movement (`basic_avoidance`, 119 uses) | Sees only walls. Machines, windows and closed doors do not exist for it | Replaced |
| The path search (JPS: bots and a few creatures) | A tile is free or blocked, every body is a point, and it refuses other levels (`jps.cs:129`) | Used in stage 3, replaced in stage 5 by our own ([real-3d-ways.md](real-3d-ways.md)) |
| Who may open which door (`CanAStarPass`) | Does not depend on geometry | Stays, asked at every door |

In stage 3 bodies still collide with whole tiles, so tg's search gives good enough paths and all creatures use it. From
stage 4 on, a person can stand beside a locker on a tile the old search calls blocked, and creatures could not come after
them. That is why stage 5 replaces it, and why stage 4 does not go to `main` without it.

**The new navigation** is our own, on the model of Space Station 14's (MIT licence), which solves the same problem on a
flat map. Body sizes, heights and levels are what we add.

- Each tile is cut into 4 x 4 cells of 0.5 m. A cell knows its floor's height, the free height above it and how wide a body
  fits. Equal neighbours merge into one area: an empty tile is a single area.
- Areas are joined by links, and a link says what passing takes: walking, opening a door, climbing, smashing, stairs, a
  ladder, a drop through a hole, a lift, flying up or down.
- The search (A*) has a limit on areas visited per search and per tick. It counts areas, not milliseconds, so a run with
  the same seed can be repeated.
- When something is built, broken or moved, only its tile is cut again, at most about twice a second. An opening door
  changes nothing: its link is asked when a creature wants through.
- Most chases need no search at all: when a straight strip as wide as the body is free, the creature simply goes.
- Flyers steer straight at their target in 3D. Openings between levels are links for them both ways.

**A ready-made library** was considered: DotRecast, a C# port of Recast and Detour (zlib licence, maintained). It is the
fallback, not the first choice. It builds a mesh for walking on free-form surfaces; our world is boxes on a grid that change
all the time, it does not fly, and tg's door access would have to be added anyway. We try it if our own search misses its
limit in stage 5.

### 5.7 Free flight

Whoever is not on their feet moves like a free camera: to where they look, in any direction, from level to level as through a
room. This holds for the admins' flight, jetpacks, weightless drift, ghosts, the AI's eye and flying creatures.

- A weightless or flying body has a speed in three directions. The keys push where one looks: forward with the eyes on the
  ceiling goes up. Space pushes straight up, Ctrl straight down. No key changes the level any more (DV422): Page Up and Page
  Down go too, and a floor or a ceiling stops only those who cannot pass it. At a ladder and in the pipes a press of Space or
  Ctrl climbs, as before.
- In the third person the camera hangs above and looks 40 degrees down by itself, so there the forward key flies level until it
  looks down more steeply than 49 degrees: from there on it dives, straight down with the camera right above. Turned up it climbs.
  The eyes that are looked at from far above (the AI's, a camera console's, the blob's) never dive. Space and Ctrl go up and down
  in both views.
- The head stays up; the body does not roll over (section 10).
- Holding on goes by the real distance to a thing's shape (DV534): 1 m from the middle of the body, half a metre over the head and
  under the feet, a lattice as a sheet at the floor's height. Who holds on pulls themself along by hand at half the walking speed
  (DV2048); only magboots walk. A drift ends where the body touches something, not before, and whoever still holds the key goes on
  from there at once. In mid-air, with nothing in reach, no key moves anybody, up and down neither.
- Pushing off needs something within reach, a wall, a machine or a lattice, and sends one to where one looks, at tg's speed. A
  floor or a ceiling without gravity is no handhold, as in tg, but whoever touches it can kick off it (DV2051; the owner,
  2026-12-31): one push the way they look, a little off the surface when they look level. So nobody is stuck in the middle of a
  hall, and nobody walks there either. Whoever shoots, throws or sprays is pushed straight back from where they aim.
- Forces add up (DV2045; the owner, 2026-12-30). Every push, on a person or a thing, adds to the speed it has: many weak ones
  make it fast, and it takes as much the other way to stop it. A shot is a weak push, 0.2 m/s from an energy gun and 0.5 from a
  shotgun. What one throws and a launcher's shot are there to brake and to turn with: a small item gives 4 m/s, as much as a push
  off a wall, a rocket 8.5, a little more than a jetpack's full speed.
- The player's client shows the push of their own shot or throw at once, not a round trip later: the server tells it ahead how
  fast it is, as it tells what the next pull of the trigger does (DV2044), and lets it act two steps after the shot, because the
  step after the shot is on the screen already. So the view neither flies on and jerks back nor is corrected.
- A jetpack is such a force as well (DV2046): it makes one faster from moment to moment, up to full speed in about a second, and
  needs as long to stop or to turn round. With the stabilizers on it brakes by itself when the keys are let go, without them one
  drifts on. Boots, wings and a cyborg's ion thrusters fly the same way. The top speed and the gas it takes are tg's.
- Ghosts and eyes fly the same way through everything, stairs too: a flight does not carry them up any more (DV1441).
- A singularity pulls straight toward itself, by the real distance, whatever level one is on: from the third floor to one on
  the first. A floor in between holds one until it is eaten.
- Wind also blows up and down through the openings between levels and carries what it finds there.
- MetaStation has one level, so flight over it is 2 m high; MetaStation Tall has two. More room needs empty levels above and
  below. They are not free: an empty one takes 114 MB on the server. The owner asked for room without limits on 2026-12-30:
  [endless-space.md](endless-space.md) is the proposal.

### 5.8 Loose things

- A dragged crate, locker or person follows on a short invisible rope: it keeps its distance, slides round corners and stops
  at walls. Space Station 14 does it the same way.
- Chairs, beds and other furniture that people walk through are in the way of other things: a crate stops at a bolted chair and
  pushes a loose one along, a thrown item hits it and drops, a dropped one lies on top. A dragged person passes through, like
  any creature.
- Walking into a loose crate pushes it at the speed its weight allows, not a tile at a time. Over an edge it falls.
- Items lie where they land (that part exists, DV416), fall when their table is flipped, and slide off slopes.
- Things slide, fall and stop, but do not tumble (section 10). What tg bolts down does not move.
- A thing at rest costs nothing until something touches it.

### 5.9 Network

- For walking, the server sends each tile the number of a ready list of boxes, in place of today's "solid" bit. The client
  collides with the server's own numbers, so the two cannot disagree.
- For aiming, the client works out the hit shapes itself and sends what it aimed at. The server checks the line, the
  distance and the shape on its side.
- A position gains its height. Creatures far from a player are sent less often, because the traffic has no room left
  (section 7): since stage 3 one more than 8 tiles from a player's eye goes out every other tick, and any body that came to
  rest is repeated eight times in the second after, not twenty. The client draws a straight way between two positions up to
  two ticks apart.
- Since stage 3 every body tells how wide it is (protocol 126), so the client's own body stops at a mouse and at a goliath
  where the server's does.
- The protocol changes, so bringing the branch to `main` means a release (`docs/versioning.md`). The branch counts its
  protocol up without releases; the number is taken anew when it goes to `main`.

## 6. The stages in detail

### Stage 0. Measurements and wall buttons

- Fire alarms and light switches stop taking the clicks on their wall (`game/machinery/firealarm.cs:55`,
  `game/machinery/lightswitch.cs:29`). Doors keep theirs, for the floor of the doorway, until stage 2.
- Count the creatures alive and awake in a started round on MetaStation, MetaStation Tall and Lavaland. No number exists.
- Repeat the load run with 100 bots; the last one is from 2026-10-27.
- Trial: give every creature a body in a test build, standing and wandering, and measure the time and traffic per body.

Done when section 7 holds measured numbers. If the creatures alone need more than their share, the owner decides how to go on.

### Stage 1. Shapes for everything

- The library, the tool and its tables: boxes for the models, outlines for the pictures.
- The lists of what reaches into a tile, kept up to date as things move, turn, open and break.
- A debug view in the client that draws both kinds of shape, and a dev command that shows the server's.
- The passage check, first report.
- The crosshair uses the hit shapes and loses its own range limit (8 m today, 14 m for looking).

Done when a test over MetaStation, MetaStation Tall and Lavaland finds a hit shape for everything that can be clicked or hit,
and the server's shapes equal the client's.

### Stage 2. Hits and reach by shape

- Shots, blows and throws by section 5.3, in place of the tile rule in `can_hit_target`.
- Reach by section 5.2 where a creature or a player is one of the two: `IsReachableBy` and `Adjacent`. Built things among
  themselves keep the tile rule.
- Open windows, long actions, drag and drop and handing things over by the same distances, up and down through openings.
- A check that lists, for every map, the devices and machines no hand reaches from anywhere one can stand.

Done when gameplay tests show: a shot through the gap in a chair passes and one at its back hits; a shot flies between two
lockers and over a table; a turret and a creature follow the same rules; the wall beside an alarm does nothing; a button one
floor up works from under a hole, one floor down from its edge, and neither through a floor; nothing is reached through glass.

### Stage 3. Every creature is a capsule

- Bodies for all living creatures, the new gate, move orders as goals, steering, sizes, attacks (section 5.5).
- Paths from tg's search for every creature, not only for bots.

Done when a test counts no one-tile step of a living creature in a running round outside the marked leftovers; a mouse, a
carp, a cleanbot, a monkey and a goliath walk, chase, attack, get pushed and pulled in gameplay tests; tg's AI tests pass;
the cost and the traffic stay within section 7.

### Stage 4. Bodies with height

- The movement code of section 5.4 for the server and the client's prediction, written once for walking, falling and,
  later, flying.
- Walk shapes in place of solid tiles, after the passage check is clean.
- Stairs, holes, ladders, tables and railings as real shapes; lifts keep their announced ride.
- Things one steps on react to the feet.

Done when gameplay tests show: a fall through a hole with tg's damage; stairs up and down; a person passes a gap wider than
0.7 m and not a narrower one, and walks through a chair; a shove over an edge; a peel that is slipped on only when stepped on.
The client's prediction needs no correction in any of them.

### Stage 5. New navigation

- The areas, links and search of section 5.6, their upkeep, and a debug view.
- The old search is removed from creature movement.

Done when gameplay tests show: a creature reaches a player who stands beside a locker on its tile; it follows up the stairs and
down a hole; a cleanbot opens the doors its access allows and no others; a goliath does not try a gap that is too narrow;
and a round in which every creature chases someone stays within its limit.

### Stage 6. Free flight

- Section 5.7 for players, ghosts, eyes and flying creatures; the zero-gravity drift in three directions.
- The pull of a singularity and the wind between levels.
- The keys that change the level go, with their entries in the settings, the console and the help.

Done when a jetpack crosses two levels on thrust alone; a weightless person shoots, grabs and pushes off at any height, and flies
to where they looked when they pushed off, through a hole in the ceiling too; an admin in flight, a ghost and the AI's eye go from
the lowest level to the highest with the forward key alone; a singularity on the lowest level draws a person on the third straight
to itself once the floors between are gone; a carp chases in 3D; and none of it needs a correction.

### Stage 7. Loose things

- Section 5.8; the dragged thing is predicted for the one who drags it.

Done when a crate is dragged round a corner without a jerk, stops at a bolted chair, is pushed down a hole and lands, items
fall off a flipped table, and a full cargo bay at rest costs nothing.

### Stage 8. All other distances

- About 1,700 places ask for tile distances (`get_dist`, `range`, `view`, `hearers`, `in_range`). The functions keep their
  names and their whole numbers, but measure between the real positions, levels included, so most of these places need no
  edit. Those that mean "the next building tile" are sorted out and keep the grid.
- Explosions, pulses, radiation, smoke and auras; hearing and sight; what creatures notice.

Done when a table of tg's radii against the measured ones agrees to half a tile, and hearing and sight pass their tests on one
level and across an opening.

### Stage 9. Jumping and sprinting

- A jump is a starting speed upwards; a sprint is a speed with a cost. Both need numbers from the owner.
- A level is 2 m high and a person 1.5 m tall, so there is little room to jump indoors: half a metre. The server's setting allows
  levels up to 4 m; higher ones change how every map looks. To be decided when this stage starts.

Proposed numbers, not decided yet. tg has neither for people: only jump boots, a MOD suit's jump jet and the sprint of the AI's camera.

| | Jump | Sprint |
|---|---|---|
| What it does | 3.1 m/s upwards: the feet rise 0.5 m, 0.63 s in the air, the head just touches a 2 m room's ceiling | 1.35 times the run: 9 m/s instead of 6.7 |
| What it is good for | With the step of 0.36 m one gets onto whatever is up to 0.86 m high (a bed 0.56, a crate 0.63, a table 0.75) without tg's climbing time; at a run it goes 4 m far, over a hole of one tile, a trap or somebody who lies | Getting away, catching up |
| What it costs | 10 stamina | 8 stamina a second, down to a loss of 60 (tg knocks one out at 100): about 7 s |
| How it comes back | tg's rule: all at once, 10 s after the last loss | The same |

Both as sliders in the Physics tab and as keys of the server's config, like the hand's reach.

## 7. Limits

| What | Now | Limit |
|---|---|---|
| Server time per tick, the worst 1 % of ticks, 100 players | 30 ms, 32 with the one tick a second in which all bots of the load tool click at once; `main` 52 (2026-12-30, after stage 8, one run each on the same day) | 30 ms (`PLAN.md`) |
| Server time per tick, the mean and the worst 5 % | 18.6 and 26.2 ms, `main` 25.1 and 41.2 | none |
| Traffic per player, on average | 18.3 KB/s, `main` 22.0 | 20 KB/s (`PLAN.md`) |
| New corrections of the client's own movement during a tested move (a climb, stairs, a ride) | 0 | 0 |

All stages together have about 3 ms to spend, and no extra traffic: bodies of creatures 1.5 ms, navigation 0.8 ms, shots and
reach 0.4 ms, loose things 0.3 ms. What does not fit is made cheaper or goes to the owner; it is not cut silently.

**Measured in stage 0** (2026-12-28, 100 bots on MetaStation, one server that gave the creatures no capsules, capsules at rest
and capsules that all walk, in turn): a capsule for every living creature costs **0.2 ms a tick at rest and 0.9 ms when all
awake ones walk**, and 0.2 to 2.2 KB/s per player. It fits its share. The traffic of many walking creatures does not fit
beside the players' own, so what a player far away gets of a creature is sent less often (stage 3).

**How many creatures there are** (the same runs): on the station 50 to 56 living ones, 46 to 52 of them awake; on the mining
level 212 to 214, all asleep until a player comes (one player there wakes 4 on average, 10 at most); 112 on the other levels,
14 to 24 awake. Together they make 6 to 10 of tg's one-tile steps a second, and 70 when all awake ones walk.

**Shots, blows, throws and reach by shape** (stage 2, the same run with 100 bots): the lists of what reaches into which tile cost
0.03 ms a tick, the players' clicks 0.1 ms more than before; the worst 1 % of ticks took 31 ms, the traffic stayed at 19.5 KB/s.
Every device on the walls of MetaStation (1,267) and MetaStation Tall (1,269) that tg's hand reaches is in reach at 3 m; at
2.3 m 41 and 37 of them were not, at 2 m 301 and 212. (Those are used from the top of the table before them since a hand
reaches 2 m, section 5.2.)

**A body for every creature** (stage 3, the same run with 100 bots on the station's 50 creatures): the bodies cost **0.9 ms a tick**
of their 1.5 (the walks 0.6, the rest places and the rewind of shots 0.3), the traffic is 19.4 KB/s: a creature more than 16 m away is sent
every other tick, and a body that stopped is repeated five times instead of twenty. The mean tick went from 18.2 to 19.3 ms, the
worst 1 % of ticks from 28.6 to 29.4 ms, both without the 25 ticks beside the one full garbage collection of the run (up to 120 ms, as
before the stage).

**Bodies against boxes** (stage 4, its first part, the same run): 0.2 ms a tick more, the traffic is 19.2 to 19.8 KB/s, and the bots'
predictions needed no correction. With the faster search for who hears a sound (below) the mean tick is 18.0 ms and the worst 1 % of ticks 27.7 ms.

**Bodies with a height** (stage 4, its second part, the same run twice): 0.2 to 0.3 ms a tick more for the bodies; the mean tick is 18.0 and 18.7 ms, the worst 1 % of
ticks 26.2 and 27.6 ms. The traffic was 19.9 KB/s in one run and 21.8 in the other: where the bots crowd together makes more of a difference than the heights, which cost
a byte or two for a body that is off the floor. Where the bodies are is 8.4 KB/s of it. The average is at its limit, so a later stage that sends more has to save as much first.

**Pushes, and things that react to the feet** (stage 4, its last two parts, the same run): 0.25 ms a tick; the mean tick is 19.2 and 19.5 ms, the worst 1 % of ticks
29.5 ms, the traffic 20.0 KB/s.

**Wind and gravity pulls** (after the first play test, 2026-12-28): the own client was corrected at every push, and pulled things went by tiles. With the push known 0.3 s
before it acts there is no correction up to a round trip of 200 ms, and from frame to frame the speed of a body or thing that is carried changes by no more than 0.006 tiles.

**The way search** (stage 5, 100 bots on MetaStation, all 50 awake creatures hunting a player for every other half minute): **0.4 to 0.6 ms a tick** while they hunt, of its
0.8, and 0.2 to 0.3 otherwise; the creatures with everything 1.1 to 1.3 ms. The traffic stayed at 20.3 KB/s. The worst 1 % of ticks took 37 ms in this made-up hunt, not by the search: tg's
`Life` of the many players that were hurt took up to 67 ms every two seconds.

**Free flight** (stage 6, the same run twice): nothing measurable. While the worlds were still alike the mean tick was 19.4 and 20.1 ms (20.0 before), the steps of all bodies 3.8 and 4.0 ms (3.9 before).

**Loose things** (stage 7, 100 crates in an empty hall, 2026-12-29): nothing while they stand where the map put them, 0.02 ms a tick once they stand anywhere else, **0.5 ms while all hundred slide in one gust**. No traffic
at rest; one that slides costs each viewer 20 to 40 bytes a second.

**Distances, sight and hearing** (stage 8, 100 bots on MetaStation, all 50 awake creatures hunting for every other half minute, 2026-12-29): everything that asks who hears, what is seen and what is in range took
0.54 ms a tick before the stage and 0.72 after it. The mean tick was 25.8 and 25.0 ms while the two worlds were still alike, 24.8 and 26.8 ms over two and a half minutes, the traffic 22.5 and 21.7 KB/s: after the first
minute the two worlds are different ones. ([real-3d-distances.md](real-3d-distances.md), section 5.)

**The size of a body in every case** (2026-12-30, the builds before and after it one after the other, the creatures hunting as above): nothing that shows. The steps of all bodies took 5.2 and 5.3 ms a tick,
the mean tick 22.4 and 21.9.

**The traffic at its limit** (2026-12-30): a full server sent each player about 22 KB/s. 3.1 of them were the places of people's eyelids: tg draws those as two things of their own on every person, and each
told its new tile with every step, in `main` too. What is drawn on somebody is where that one is now, and nothing is sent for it ([protocol.md](protocol.md), section 144). Two runs of the same build differ
by up to 3 KB/s: how much burns, who dies and how often the bots turn makes the difference. So compare only builds that ran on the same day, and look at the parts, not at the sum.

**The slowest ticks** (2026-12-30) have three causes. All bots of the load tool join together and so click in the same tick, once a second: 12 to 20 ms, which real players, who click when they like, do not
cost. Once a second nearly all awake creatures look for a target in the same tick: 5 to 15 ms. And while the runtime cleans the whole heap in the background, about every 100 seconds, some 20 ticks took three
times as long: on Windows, see the next paragraph. The creatures' minds can be spread over the ticks as the mobs' lives are (DV2022); that gives every round another random sequence, so it is due together with the next complete run of the tests.

**The timer of Windows** (2026-12-30): Windows wakes a thread that waits for a time only every 15.6 ms unless the process asks for more. So the ticks of a server on Windows began 3 ms late on the average
and 10 ms in the worst 1 %, and during a clean-up in the background each short wait of the runtime itself cost up to 15.6 ms. The server asks for 1 ms now. Three runs without it and one with it, 100 bots on
MetaStation, a Release build: 61 ticks round a full clean-up took 36 to 39 ms on the average and take 25 to 27, the worst 1 % of all ticks went from 47 to 49 down to 34 ms, those over 50 ms from 26 to 31 down to
8 in 155 seconds, and ticks begin 0.1 ms late. Linux has no such step.

**Halts of a second** (2026-12-29): the collection between two ticks (below) waited for the end of the runtime's own clean-up when one ran in the background: with one player on the server every 98 seconds no tick
began for 1 to 1.8 s, and that player was put back by up to 4 m. It does not wait any more.

**Many hurt at once**: tg lets all mobs live in one tick, every two seconds. With a hundred players in a room without air that tick took up to 246 ms. The mobs' subsystem now counts what a
life costs (DV2022), and tg's own check of the tick spreads them: the worst 1 % of ticks went from 81 to 53 ms with as many dying. What is left there are the deaths themselves.

**What was slow and is not any more** (2026-12-28): the server had become 1.5 times slower since October, creatures or not. It
rebuilt every player's list of commands each tick, copied and sorted every change once for every player, and collected its
garbage in the middle of ticks, which cost those ticks 15 ms. The first two are done once now, and the garbage is collected in
the wait between two ticks. Who hears a sound was asked with a whole view of 35 x 35 tiles for every listener, and every sound searched
its way through the air for each of them: a crowd that gasped for air cost 100 to 200 ms every two seconds, an ordinary round 1.5 ms a tick.
A listener with nothing in between is taken at once now, and the search is three times faster: the mean tick went from 19.6 to 18.0 ms. Still
known: texts for examining are made again (3 ms), and the allocation is twice October's.

## 8. Earlier decisions this replaces

| Decision | Today | With this plan |
|---|---|---|
| D105 | A flat capsule against solid tiles | A capsule with height against shapes; tg still gets every tile crossing |
| D146, D160, DV69 | Weightless movement stays on the deck's plane | Free in 3D |
| DV422 | Space and Ctrl change the level | They push up and down |
| DV425 | Hands reach up one level, never down | Any direction, by distance and a clear line |
| DV94 to DV97 | A player's aimed shot is a 3D line; objects are hit by tile | Every shot, and every thing by its shape |
| DV17, DV535 | A shove and a push move a whole tile | A physical push of the same length |
| DV533 | A pulled thing follows one tile behind | It follows on a rope |
| DV370, DV371 | Stairs and falls are drawn rides | Real slopes and falls |
| D239 | Standing on tables is a special flag | Standing on a shape |

Unchanged: D86 (tg's logic and numbers), D314 (exact prediction), D32 (no physics engine), D104 (characters are flat
pictures). The list is recorded as D483 in `DECISIONS.md`. An older decision holds until its stage is built, and each stage
adds its own entries to `DEVIATIONS.md`, numbered from DV2001 so that they never meet the ones `main` adds meanwhile.

## 9. Risks

| Risk | Answer |
|---|---|
| Ways open that closed tiles kept shut | The passage check runs on every map before stage 4 goes in, and as a test after it |
| More kinds of contact, more mispredictions | One gameplay test per kind counts corrections; the limit is zero |
| The server's time and traffic | Stage 0 measures first; each stage has a share |
| Balance: free creatures can be led around, a longer or shorter reach | tg's speeds and damage stay; the owner plays after stage 3 |
| Things tg reaches are out of an arm's reach | The check in stage 2 lists them for every map |
| Central files break something elsewhere (`click.cs`, `projectile.cs`, the movement code) | One stage at a time, in a branch of its own; `main` stays as it is |
| The branch drifts from `main`, where new things are still written for tiles | It is brought up to date before and after every stage, and what is new is converted with it |
| People look flat from above or below when one flies over them | Known (D104) and not part of this plan |

Not in this plan: ships that move and turn as bodies, walking on walls and ceilings, 3D bodies for characters.

## 10. The owner's answers

Given on 2026-12-27, lines 8 and 9 on 2026-12-28 after the first play tests, line 4 anew on 2026-12-29. Lines 1, 2, 3 and 5 are this plan's proposals that
the owner did not change. All of them can still be changed.

| # | Question | Answer |
|---|---|---|
| 1 | Do "all radii" include hearing, sight and explosions? | Yes, after hands and weapons (stage 8) |
| 2 | Can a weightless body turn upside down? | No: harder to control, and characters are flat pictures |
| 3 | Do crates and items tumble? | No: they slide, fall and stop |
| 4 | How far does a hand reach? | 2 m from the eye, and a slider in the debug panel changes it (first 3 m; with that one unscrewed the lamps of a room's upper half from its floor) |
| 5 | What does a stray shot hit? | Furniture, machines and fixtures it touches; loose items, the things one can pick up, only when aimed at |
| 6 | Do chairs and beds, which tg lets one walk through, block the way? | Not for creatures, for now. For shots and other things they are solid |
| 7 | Where does this go on the roadmap? | Nowhere for now: separate work in its own branch |
| 8 | Do levels still count for one who flies? | No: admins' flight, jetpacks, weightless people, wind, ghosts and the AI's eye go in any direction like a free camera, a singularity pulls through the levels, a push off a wall sends one where the camera looks, and Page Up and Page Down go (stage 6) |
| 9 | May a crate be pushed onto a chair's tile? | No: things stop at furniture, also at what people walk through (built with stage 5) |
| 10 | Are floors and ceilings something to push off from without gravity? | Yes, whoever touches one kicks off it (2026-12-31); it is still nothing to hold on to |
| 11 | How does a hull breach work? | A hole of one tile empties a room of 14 x 14 m in about 10 seconds and throws out who and what is near it; the time and the push on people, creatures, items and other things are settings (2026-12-31, DV2053 to DV2055). The wind goes straight to the hole, not along the tiles |

Still open (asked on 2026-12-30):

- Without gravity a wall within reach holds whoever fires, as in tg. Shall a shot push one in a narrow corridor too?
- The hand's reach is 2 m by default. 2.3 m is recommended: nearly everything on the four straight tiles comes into reach then.
- Flying out through a hole in the outer roof or in the lowest floor waits for endless space: there is nowhere to go beyond the map's levels. The pull toward such a hole works.

**What 2 m costs.** A table is 2 m deep, so the wall behind it is about 2.3 m from the eye of a person who stands at the table.
With 2 m of reach 301 of MetaStation's 1,267 wall devices (alarms, buttons, power controllers, intercoms) and 212 of MetaStation
Tall's 1,269 cannot be used from the floor, though all of them are in reach by tg's rule: one climbs the table. With 2.3 m it is
41 and 37 of them, with 3 m none. For 11 devices on each map the count found no free line at all, since it lets every solid thing fill its tile; the check
of stage 2 looks at them with the real shapes.

## 11. Where the numbers come from

- **Shapes** (2026-12-27): the table of the tool `tools/Anomaly.Tools.Shapes`, which fits every part of `models.json` as the
  game does, marks the cells its surfaces pass through, fills closed bodies and merges the cells into boxes.
- **Reach** (2026-12-27): a throwaway script read both station maps, let every solid thing fill its tile as it does today, and
  looked for the nearest place to stand with a free line to each wall device a hand uses, lamps left out. Real shapes will free
  some of them (a locker is narrower than its tile), but not those behind tables.
- **Creatures and navigation**: read in the code on 2026-12-27; the numbers of creatures and what their capsules cost were
  measured on 2026-12-28 (section 7) with a trial build that is not in the repository.
- **Space Station 14**: read in its source (commit 51f066a06f): `SharedPathfindingSystem.cs` (4 x 4 cells, chunks of 8 x 8
  tiles), `SharedInteractionSystem.cs:93` (reach 1.5 tiles), `PullingSystem.cs`. Its code is under the MIT licence; anything
  taken over keeps its notice.
- **Libraries**: [DotRecast](https://github.com/ikpil/DotRecast) (zlib), [BepuPhysics](https://github.com/bepu/bepuphysics2)
  (Apache-2.0).
- **Load**: `tools/soak` with 100 bots for three to five minutes on the owner's desktop; the October numbers are in
  `multiplayer.md` section 14. **Limits**: `PLAN.md`.
