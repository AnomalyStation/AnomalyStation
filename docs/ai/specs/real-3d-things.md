# Loose things: how stage 7 is built

The build design of stage 7 of [real-3d.md](real-3d.md) (section 5.8). Read it with [real-3d-bodies.md](real-3d-bodies.md): a thing that is dragged or pushed is moved by
the same step as a body (`src/Core/Motion/MotionStep.cs`).

| Part | What | State |
|---|---|---|
| A | The step moves a box, a rope pulls it, a body pushes it | |
| B | The server: things have a place of their own, and shapes go with them | |
| C | The network: the shape of a loose thing, what one's own body moved | |
| D | The client: dragging and pushing predicted, the drawing tricks gone | |
| E | Falls, flipped tables, the wind, throws without gravity | |

## What is loose

An object that is not bolted down (tg's `anchored`), stands on a tile, is no item and fits on one tile: a crate, a locker, a chair, an unwrenched machine, a parked
vehicle. A thing larger than its tile keeps tg's tile moves. A person, an exosuit and a ridden vehicle are bodies already. An item that somebody drags is loose as long as it is
dragged; when it is let go it lies where it is, as any item (DV416).

Until now a loose thing always stood in the middle of its tile, and its boxes were part of the tile's shape. Now it has a **place** of its own, in subunits and with a height, and
it stays where it was left. Only things off the middle of their tile have an entry (`Seam.Things`); a cargo bay at rest has none and costs nothing. What tg does with whole
tiles (a conveyor, a teleport, a shuttle, a click that moves the dragged thing) takes the thing onto the middle of its new tile, and so does bolting it down.

`LocomotionSeam.TryGetState` answers for a loose thing as for a body. So hits, reach, the light of a lamp on it and its place on the network come from the same code.

## Its boxes

The shape of a tile (`WalkTile`) has two parts: what is **fixed** there, which the server sends as the tile's shape, and the boxes of the **loose** things that reach into it,
which each side adds itself (`WalkTile.With`), cut at the tile's edges, in the order of the things' ids. So a thing on its way changes no tile on the network, and nothing that reads
shapes (the step, standing on things, the search for ways) has to know about loose things. Each has one box: the hull of what it stops with.

## How it moves

Its outline is a box, with its corners rounded by 6 cm. That is a small circle among boxes grown by the rest of its size, so the step of a body does it: `MotionParams` gets
`GrowX` and `GrowY` (added to every box it meets) and `Tall` (its height instead of a body's). It slides along walls, stands on floors and stairs, tips over an
edge when its middle is over it, floats without gravity and passes levels as a body does. It is not turned.

- It meets the boxes that stop bodies and those that only stop things (chairs, beds), standing bodies, and other loose things. Not whoever moves it. The ends of open
  doors do not stop it, and it counts as at most 1.9 m wide, so what fills its tile still gets along a corridor.
- **Corners.** What is stopped straight ahead and could go on 0.6 m further to one side slips there. Without it a crate catches on the corner that its owner just walked round.
- **A loose chair in its way** gives way, one deep. Dense things do not: tg cannot push a row of crates either.
- **tg's side** is that of a body (`LocomotionSeam.Footing.cs`): when its middle comes to another tile, tg's `Move` takes it there; where tg does not let it (two dense things
  on one tile) it leans over the border and stays on its own tile.

## The rope

A step after the puller's, in the same tick and on both sides: the thing is taken toward the puller by what the rope is too long, but at most by a quarter more than the puller
moved. So a thing taken from 3 m away is reeled in as one walks, and nothing moves while the puller stands. The rope is half the thing's longer side, the puller's radius and
0.3 m long: 1.1 m for a crate. It puts no force on the puller; what tg slows them by is as it was. The pull ends (tg's `stop_pulling`) when the thing stays behind: at 2 m more than the rope, and never
nearer than it was when the pull began.

Walking into the thing one drags pushes it, and the pull goes on (tg ends it). A person is dragged by the same rope: their body moves by its own step without a wish, and tg's `Move` at
every border has `moving_from_pull` set, for the trails of blood. Who is awake and walks away breaks the pull, as in tg.

## Pushing

A loose thing in the way of a body, within 45 degrees of where the body *wants* to go, gives way along the side it is pushed at. A glancing touch or the wind does not move it. It goes at most at the pace at which one drags it:
the walking speed with tg's `drag_slowdown` on top. So a crate is pushed at half a run. In tg it goes at full speed, since a push there costs nothing. When it is stopped, so is the body.

tg's `Bump` and `PushAM` still run at their pace, for all that hangs on them (signals, fingerprints, a supermatter crystal). Only the tile they move the thing by is gone. Who may push what is tg's too: its
move force against the thing's resistance (`EntityFlags.Pushable`).

## Network and prediction

- A loose thing's record carries the number of its shape in the table of shapes (its box around its middle) and its weight (the ticks a tile it costs). It does not change while it moves.
- Its place goes with the places of the bodies (`MotionMessage`), while it moves only.
- Who drags or pushes predicts it: the same two functions on the same places. The own block lists the things this body moved in the last two seconds with their places after the
  acknowledged frame; a reconciliation puts them there and plays the later frames again.
- Everybody else sees it as they see a body: a little behind and smooth.

## Falls and flights

Its middle over an opening: tg's `zFall`, and `FlightSeam` drops it from where it is, with the speed it had. The wind, a black hole and a throw begin at its place too. Without gravity
the rope and the throw go up and down as well.

## What it does not do

Things do not turn, tumble or stack by themselves, and who stands on a crate that is pulled away is not carried along.
