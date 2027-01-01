# Loose things: how stage 7 is built

The build design of stage 7 of [real-3d.md](real-3d.md) (section 5.8). Read it with [real-3d-bodies.md](real-3d-bodies.md): a thing that is dragged or pushed is moved by
the same step as a body (`src/Core/Motion/MotionStep.cs`).

| Part | What | State |
|---|---|---|
| A | The step moves a box, a rope pulls it, a body pushes it (`MotionStep.Things.cs`, `LooseThings.cs`) | built |
| B | The server: things have a place of their own, and shapes go with them (`LocomotionSeam.Things.cs`, `ShapeIndex.cs`) | built |
| C | The network: the shape of a loose thing, what one's own body moved (protocol 133) | built |
| D | The client: dragging and pushing predicted, the drawing tricks gone (`ReplicaWorld.V133.cs`, `PoseSource.cs`) | built |
| E | Falls, flipped tables, throws without gravity, open crates, the wind and pulls (`LocomotionSeam.Loads.cs`, `LocomotionSeam.Slides.cs`; protocol 134 and 135) | built |

## What is loose

An object that is not bolted down (tg's `anchored`), stands on a tile, is no item and fits on one tile: a crate, a locker, a chair, an unwrenched machine (`ShapeIndex.LooseOf`).
What is larger than its tile, a loose window and a vehicle nobody rides keep tg's tile moves. A person, an exosuit and a ridden vehicle are bodies already. An item that somebody
drags is loose as long as it is dragged; when it is let go it lies where it is, as any item (DV416).

Until now a loose thing always stood in the middle of its tile, and its boxes were part of the tile's shape. Now it has a **place** of its own, in subunits and with a height, and
it stays where it was left. Only things off the middle of their tile have an entry (`Seam.Things`); a cargo bay at rest has none and costs nothing. What tg does with whole
tiles (a conveyor, a teleport, a shuttle, a click that moves the dragged thing) takes the thing onto the middle of its new tile, and so does bolting it down.

`LocomotionSeam.TryGetState` answers for a loose thing as for a body. So hits, reach, the light of a lamp on it and its place on the network come from the same code.

## Its boxes

The shape of a tile (`WalkTile`) has two parts: what is **fixed** there, which the server sends as the tile's shape, and the boxes of the **loose** things that reach into it,
which each side adds itself (`LooseThings.On`), cut at the tile's edges, in the order of the things' ids. So a thing on its way changes no tile on the network, and nothing that reads
shapes (the step, standing on things, the search for ways) has to know about loose things. Each has one box: the hull of what it stops with. In a tile's boxes the fixed things are
numbered from 1 and the loose ones from 128 (`WalkTile.Loose`); `ICollisionView.LooseAt` says which thing such a number is.

## How it moves

Its outline is a box, with its corners rounded by 6 cm. That is a small circle among boxes grown by the rest of its size, so the step of a body does it: `MotionParams.Cargo` is
the thing's box, its weight and whether it gives way, and `MotionParams.Haul` is what takes it along in this tick. It slides along walls, stands on floors and stairs, tips over an
edge when its middle is over it, floats without gravity and passes levels as a body does. It is not turned.

- It meets the boxes that stop bodies and those that only stop things (chairs, beds), standing bodies, and other loose things. Not whoever moves it. The ends of open
  doors do not stop it, and it counts as at most 1.9 m wide, so what fills its tile still gets along a corridor. In a gap of a wall only what is bolted down closes the gap from side
  to side: a crate on its way through is as wide there as elsewhere.
- **Corners.** What is stopped straight ahead and could go on up to 0.6 m further to one side (0.3 m when it is pushed) slips there. And what is held by a wall on the rope slides
  along it until its puller is straight ahead. Without both a crate catches on the corner that its owner just walked round.
- **A loose chair in its way** gives way, one deep. Dense things do not: tg cannot push a row of crates either.
- **tg's side** is that of a body (`LocomotionSeam.Footing.cs`): when its middle comes to another tile, tg's `Move` takes it there; where tg does not let it (two dense things
  on one tile) it leans over the border and stays on its own tile.
- **What it is taken against.** In tg a crate bumps into the machine whose tile it cannot enter, and a delivery chute, a teleporter, a portal or a supermatter crystal waits for
  that. Here the box stops it before the border, so the step reports the walls and bolted things that a thing or a person on the rope was taken against, and tg's `Bump` runs for them,
  four times a second at the most (`LocomotionSeam.BumpInto`).

## The rope

A step after the puller's, in the same tick and on both sides: the thing is taken toward the puller by what the rope is too long, but at most by a quarter more than the puller
moved. So a thing taken from 3 m away is reeled in as one walks, and nothing moves while the puller stands. The rope is half the thing's longer side, the puller's radius and
0.3 m long: 1.15 m for a crate, 1 m for a person. It puts no force on the puller; what tg slows them by is as it was. The pull ends (tg's `stop_pulling`) when the thing stays
behind: 2.5 m farther off than the rope is long, or on another level, unless the lower of the two is on the stairs or on the tile before them, or the thing hangs in the air
(`LocomotionSeam.OutOfPull`).

Walking into the thing one drags pushes it, and the pull goes on (tg ends it): it follows so close that the first step back would lose it. A person is dragged by the same rope,
beside the step of their own body, and tg's `Move` at every border has `moving_from_pull` set, for the trails of blood. Who is awake and walks away breaks the pull, as in tg. Who
flies lifts what is on their rope, up and down to other levels too; let go in the air, it falls.

## Pushing

A loose thing in the way of a body, within 45 degrees of where the body *wants* to go, gives way along the side it is pushed at. A glancing touch, or being blown against it, does not move it. It goes at most at the pace at which one drags it:
the walking speed with tg's `drag_slowdown` on top. So a crate, which slows nobody, is pushed at a run, and a locker as slowly as one drags it (in tg at full speed, since a push there
costs nothing). When it is stopped, so is the body. A shove counts as walking: who is shoved into a loose locker takes it along, and one that stands against a wall opens on them as
in tg. An exosuit and a ridden vehicle push like a body.

tg's `Bump` and `PushAM` still run at their pace, for all that hangs on them (signals, fingerprints, a supermatter crystal). Only the tile they move the thing by is gone. Who may push what is tg's too: its
move force against the thing's resistance (`Cargo.Gives`).

## Network and prediction

- A loose thing's record carries the number of its shape in the table of shapes (its box around its middle) and its weight (the ticks a tile it costs). It does not change while it moves.
- Its place goes with the places of the bodies (`MotionMessage`), while it moves only.
- Who drags or pushes predicts it: the same functions on the same places in the same order (`MotionStep.StepWithThings`: what is under way goes on, the body steps and pushes, then the
  rope pulls). The own block lists the things this body moved in the last two seconds with their places after the acknowledged frame; a reconciliation puts them there and plays the
  later frames again.
- Everybody else sees it as they see a body: a little behind and smooth.
- While the wind or a pull carries a thing over the floor, no places are sent at all, only the arc it goes along (`NetField.Flight`), and a new one when it leaves that: 20 to 40 bytes a second instead of 90 to
  180. Its place comes in the same record as the end of the arc.
- What slides within 8 tiles of the player (and until it is 14 away) is stepped by their own client from the arc (`FlightArc.FlowAt`, `ReplicaWorld.TakeThings`), with the player's body in its way. So it is drawn where
  it is *now*: who walks into it stops at it, who pushes it does so at once, and who stands in its way sees it stop there. All else is drawn 0.1 s and the way of the messages behind. Where a picture changes from the one to
  the other, or the server corrects it, it goes on as it did and comes onto the new place within 0.8 s, like a damped spring (`SpringOffset`). Who sits on a chair that is blown away sees it and themselves where the
  server has them.

## Falls and flights

Its middle over an opening it falls by its own step (`MotionStep.Coast`), with the speed it had, and tg hears of the fall and the landing as for a body (`FallMark`). A throw begins at its place too
(`FlightSeam.LiesAt`), and where it comes down its own step takes over (`LocomotionSeam.Land`).

Without gravity a thing that a player throws goes along the crosshair's line, steeply up or down too (`FlightSeam.Launch`, `straight`), through openings to other levels. At a floor or
a ceiling its throw ends as on the ground (`FlightSeam.EndOfLevel`): what breaks breaks there, all else drifts on slowly along it. Over and under the station it flies on beside the
last level. What tg throws without an aim flies on level.

What drifts goes on without an end, as in tg, round the levels of space as well. What that costs is in section "What drifts" below.

## What drifts

An item flies on an arc of the flight seam: between two tile borders nothing is worked out but where it is, at a border tg moves it. A crate goes by its own step, with its box, every tick. Nothing is sent while the
arc stays the same (`FlightSeam.Announced`), and only a player whose view it may enter or leave is asked about it (`Replicator._tickCrossed`: another chunk of 8 by 8 tiles, or another area). A loose thing is
no part of the map that everybody has (protocol version 143), so wherever it goes no client builds a chunk again.

Measured on 2026-12-30 (Release server, MetaStation with its 12 levels, 30 bots, a tick of 50 ms that takes about 7.5 ms without anything adrift):

| Adrift for good | Costs the server a tick | Sent to the players |
|---|---|---|
| 1,000 wrenches | about 1 ms (2.5 before) | nothing more |
| 300 crates | about 2 ms (3 before) | nothing more (22 KB a tick before) |

These are the numbers for what somebody is near. The windows of 10 s that this compares differ by up to 1 ms among themselves. Of the crates a third had come to rest against something after 40 s, of the wrenches 3 in 100.

The whole map has about 220 lockers and crates, 90 canisters and 2,500 loose items. Half of what a crate costs is the sweep of its box, most of the other half what tg does at a tile border (elevation, its
shape worked out again).

**With nobody near** (DV2059, `FarDrift`) a thing in open space sleeps and is moved in one step along the same path: once a second while everybody is over 220 m away, once in 5 seconds while everybody is
over 600 m away. It sleeps only while nothing built and no end of space lies on its way, and each has a tick of its own to wake in, so they do not all fall into the same one. A push, a move of tg's own or
somebody who appears near it all at once wakes it in the same tick, where it would have been. While it sleeps, tg's code finds it up to 5 seconds behind, and two such things do not meet.

The tile it is on goes along with it: in emptiness each has one of its own (`MapGrid.TryCarry`), so no tile is made and none is dropped, and its shape is moved instead of worked out anew
(`ShapeIndex.WentAlong`). Measured on 2026-12-31 in a small world (Release, `FarDriftTests.A_thousand_things_adrift_cost_next_to_nothing`): 800 wrenches and 200 crates with nobody near cost 0.09 ms a tick
together.

## Stairs

What nobody holds slides down a flight of stairs at 2 metres a second and comes to rest before its foot (DV2027): a crate by its own step (`LocomotionSeam.SlopeOn` is its speed where nothing else carries it),
an item by the flight seam. The wind and pulls go first, a rope holds. For the clients a crate on the slope has no arc, it gets its place each tick: the height on a slope is no straight line in time.

A flight's heights are over the level's floor, so an arc over stairs ends where it meets the slope (`FlightSeam.StairsLift`). What lies or slides there has its height over the slope, and
the clients lift it by that (`RampOn`). The two change over where it lands and where it leaves the stairs; the drawn height does not jump at either.

## The wind, pulls, and pushes without weight

They carry a thing as they carry a body: by a speed that turns evenly (`Flow`, `MotionState.Flow`), in its own step. So its box stops at what is there, it falls down holes, takes a chair along, and leaves nothing to
be put right afterwards. `LocomotionSeam.Slides.cs` steers: every six ticks, and at once when something stopped it, it asks what carries the thing (the wind of its tile, a pull, a push, the way it already goes) and
turns its speed to that; without any of them friction brakes it. A body's speed is announced a period before it changes, for its client's prediction. A thing's is not: no client has to know it in advance.

- What it runs against takes the speed on that side, and it tries again half a second later as long as the wind blows. Behind another thing that goes the same way more slowly it takes on that one's speed, instead of
  bumping into it again and again.
- Items, torn-out pieces of walls, windows and what is larger than a tile have no step of their own; the flight seam slides them (`FlightSeam.Slides.cs`).
- The cost: 5 µs a tick for a crate while it slides, half of it tg's own `Move` over the borders, and 2.5 µs for a chair. So 60 crates that slide at once take the 0.3 ms of this stage. One that stands off the middle of its
  tile costs 0.2 µs, one that nobody ever touched nothing.

## Tables

What the clients draw on a table's top (`PropKinds.StandsOnTable`: items, machines) is there for the server too (`FlightSeam.LiftOn`): it is shot, reached and thrown from there, and a
loose machine has a place on the wire for its height. A table that is flipped over is no top any more, for neither side, but a board on its edge that stops what meets it (DV2032). When a table goes from under them (`FlightSeam.LoseTop`, from
tg's elevation element), an item falls by an arc and a loose machine by its own step; without gravity they hang where they were. When one comes over them they lie on it
(`GainTop`), as in tg's picture. What tg lets onto a table (`PASSTABLE`) is lifted onto it when it is dragged or pushed there (`WalkTile.LiftAt`).

## In an open crate

tg empties a crate onto its tile when it opens. Here its items lie *in* it (`atom_movable.dm_lies_in`, `LocomotionSeam.Loads.cs`; DV2024) and go along, whatever moves it: a rope, a push, the wind, a
fall, a tram. What lies in it is what came out of it as it opened, what a click or the drop key put into it, what the map put on its tile, and what comes to rest within its walls. All
that is only noted when it happens (`NoteInto`) and settled once at the end of the tick, after everything that moves things (`CarryLoads`): so the order in which a tram or a shuttle moves its
riders does not matter. The same goes for what lies on a rolling table.

A rolling table takes people along too, those on top of it. Whoever drags or pushes it takes each of them by the same way in the same tick (`TakeRiders`, `MotionStep.Take`), so a wall that is in their way strips them off it.
They keep walking as they like. For the clients the table is their mount as well, and `PoseSource` draws them on it as far from its middle as the server had both at one tick. When the wind blows the
table along, tg's `forceMove` still takes them after it a tile at a time.

For the clients the crate is the item's mount (protocol 134), as a bed is its patient's: they draw it on a shelf or on the crate's floor, wherever that is drawn, the one who drags it by their own
prediction. So a server a tick late with the item's tile is not seen.

## What it does not do

Things do not turn, tumble or stack by themselves, and who stands on a crate that is pulled away is not carried along (on a rolling table they are). A shuttle and a teleport put a thing into the middle of its tile,
and a belt still takes one that stands there a tile at a time. A crate that is more than a tile before the foot of the stairs when its puller is up there is lost. What slides off the side of
stairs or of a table starts to fall 0.4 m before the edge.
