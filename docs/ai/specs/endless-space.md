# Endless space: fly anywhere, build anywhere

Status (2027-01-01): all five stages are built, measured and tested. Every test of the Core and of the Server has passed, the
whole-station ones included, apart from the 44 Lua tests, which do not run on a Mac, and the 15 that are always skipped. They ran
in pieces from 2026-12-31 to 2027-01-01. What was fixed in between was tested again by the tests of its own area, not by another
run of everything.

The owner's additions of 2026-12-30 are worked in: a rim of real tiles round everything built (3.1), no darkness in the distance and
a lit hull that is seen from afar (3.8), no hitches in flight (3.9), and what nobody watches (3.10). The ships of section 5 come
after it, and every stage here keeps them in mind. Section 7 holds what was chosen. Sections 1 and 2 describe the world as it was
before stage 1.

The owner's wish: space without a floor, a ceiling or edges, as in Minecraft or Space Engineers. One flies in any direction
and builds anywhere, and open space costs neither frames nor memory. Later one also flies ships by hand, each with a grid of
its own (section 5). The server's budget is 14 GB for 100 people in different parts of the map, better 8, and speed counts as much
as memory (section 3.7). The work stands on [real-3d.md](real-3d.md) and is built on the same branch.

## 1. Can it be done?

Yes. The world is already boxes on a grid, as Minecraft's is, and bodies already fly freely (stage 6 of real 3D). What is
missing is the room, and room is expensive today only because every tile of emptiness is an object. Once emptiness is stored
as "nothing there", it costs nothing, however much of it there is.

## 2. Today

The world is a pile of full levels, 255 x 255 tiles each (510 x 510 m, 2 m high). Above the top level and under the lowest
there is nothing at all. The outermost 9 tiles at a side edge move one to another space level (tg's linked levels); the ruins
are on those.

Measured on MetaStation Tall, 2026-12-30, on the owner's PC:

| What | Today |
|---|---|
| One empty tile on the server | an object of 1.4 KB, 1.8 KB with everything that refers to it |
| One empty level | 114 MB |
| The eight space levels | 914 of the 3,086 MB the server holds after the start, and 8 s of its 41 s of setting up |
| How full they are | 15 ruins take 19,200 of 520,200 tiles: 96 % is nothing |
| Their time in a tick | none that can be measured (the middle tick takes 6.4 ms with them, 6.8 ms without) |
| A cubic kilometre stored this way | 125 million tiles, about 230 GB |
| Making one space tile when it is needed | 3.4 microseconds |
| The whole station seen from outside | 104 to 126 frames a second (medium, 1280 x 720, 4,800 draw calls); 237 in a corridor |

So more levels of the present kind are no way there, and leaving emptiness out is.

**Why the station is black from afar** (looked at in the game, 2026-12-30):

- Most of it is the darkness in the distance, a fog that begins 32 m from the camera and is whole at 80 m. With it the station is
  a black shape; without it one sees walls, roofs, lamps and solar panels. It costs nothing: 33 frames a second with it and without.
- The hull gets little light. Without the fog walls and roofs are dim, and most of the underside stays black.
- Past the draw distance (64, 96, 160 or 256 m by the graphics preset) nothing is drawn at all, so further out there is no station.
- To draw all of it in full is no way to show it from afar: 8,800 draw calls, 28 to 38 frames a second on an M1 Pro (a Debug client).

Of all 845,000 tiles of the play map 727,000 (86 %) are empty space: 1.3 of the 3.1 GB. The eight space levels hold 0.9 GB of
that, the station's own levels, CentCom's and the transit level the other 0.4 GB.

**It is not the air.** Air, warmth and flows are worked out only where something moves already (tg's active tiles): 0.2 to
0.5 ms of a tick of about 20 ms with 100 players. All empty tiles share one gas object, and what a tile keeps for the air is 52
of its 1,840 bytes. What costs is that the tile exists at all: 142 fields, its lists, its entries in the registers. The idea to
keep state only where something is there is right, for the whole tile and not only for its air.

### How others do it

| Game | What it does | What we take |
|---|---|---|
| Space Engineers | Everything built is a grid of its own, a station that stands or a ship that moves. A grid keeps its blocks in a table by cell, so emptiness is in no table. Physics runs in clusters of 20 km and more | Only what is there is stored; a ship is a grid of its own |
| Space Engineers, air | One amount for each closed room, worked out again only after something was built, broken or opened | Not this: gas that flows, burns and pulls is tg's game. It sleeps where it is still, which is as cheap |
| Space Station 14 | A grid is a table of blocks of 16 x 16 tiles, and so is its air, with only the active tiles worked on. In a crash the tiles near the contact break by its energy; docking welds two grids together | The same blocks; its rule for crashes |
| Barotrauma | The submarine's inside stands still at a place nobody can reach and is drawn where its hull is | A ship's inside never moves; only one place and one turn do |
| Minecraft | The world is sent in blocks of 16 x 16 x 16, and those with nothing but air are not sent | The same on the wire |

## 3. The design

### 3.1 Only what is there is stored

- The world is kept in blocks of 16 x 16 tiles of one level. A block exists where something other than space stands in it or
  within 8 tiles of it. A tile that is not there is space: open, without air and weight. The server, the wire and the client
  follow the same rule.
- **The rim.** Every tile within 8 tiles of something built is real and stays. So whatever is built has 16 m of real space around it,
  and no tile near a hull comes and goes: not for what drifts off, not in an explosion, not for somebody who climbs about outside.
  This is the only emptiness that is stored. The air alone would need one tile: all space shares one gas that stays empty, so
  what flows out is gone at the first. The rim is counted in tiles and not in whole blocks: that keeps the same 16 m with less than
  half the tiles, and who builds on gets at most 17 new ones at a time instead of 256 at once.
- Above and below a block tiles are made when they are needed. Roofs and floors are closed, and a rim there too would take 250 MB
  more for the ruins.
- Further out tg's code still needs a real tile at times: what a flier is in, what a tool is used on. It is made at that moment and
  dropped within a minute after nothing is left on it, or at once when the last thing on it goes on (so what drifts leaves no trail). Its picture follows from its place, and only the simulation makes tiles, so a run
  with the same seed can still be repeated. Code that kept hold of a dropped tile gets it back, or the one that stands there now.
- Shapes, sight, light and the choice of what to send ask the store and make nothing. Otherwise every look around would make
  hundreds of tiles.
- Code that goes over a whole level (14 places) goes over the blocks that exist.
- A client gets at the join, as today's whole map, all blocks in which something is not plain space, and each new one when its first
  tile is built. It needs no rim: what it was not told of is space.
- The blocks are the one partition of the world: what is sent, what is drawn from afar (3.8) and who is near what (3.10) go by them.

### 3.2 Coordinates

- **Sideways** the station keeps its numbers, 1 to 255, and space goes on past both ends, below zero too. `world.maxx` stays
  255 and means "the station's own field". Meteors, pirates and everything else tg puts at a random place go on using it. The
  43 places that clamp to it (cameras, the mouse, the AI's net) get the real limit instead.
- **Up and down** the station's levels sit in the middle of a long row of numbers, so that z + 1 is still above and z - 1
  still below. About 190 places count on that. tg's lists by level only get longer; what is prepared for a level (its spatial
  grid, light and weather) is prepared when the level gets its first tile.
- The whole space around the station counts as the station's level for radio, suit sensors and gravity, as all space on its
  level does in tg. What must not leave the station (the nuclear disk) keeps today's bounds.
- Lavaland, CentCom and hyperspace stay worlds of their own, with their edges.

Levels below the station with numbers under 1 are no option: tg reads a z of 0 as "nowhere".

### 3.3 The far end

Positions are whole numbers on both sides (1/256 of a tile), exact for thousands of kilometres. The picture is the limit:
graphics cards count in 32-bit floats, and Godot advises to stay within 2 to 4 km of the origin in a first-person game.

- **First version (built):** 4 km in every direction, ten minutes with a jetpack. Whoever flies on comes in from the opposite side,
  as tg's linked levels already do, and by the same means: the last tile sends on whoever comes to it. There is no wall, nothing drifts
  away for good, and the renderer stays as it is. Nothing can be built in the last 100 m (50 m up and down), so that no building
  stands half on each side. The player's own movement is set right once in that moment, and what lies nearer the other way round is
  not drawn before it. Both can be made seamless later.
- **Later, if wanted:** really no end. The client then draws everything relative to its own place. That can be added without
  redoing the rest.

### 3.4 Building

- tg's rule already allows it: rods make a lattice on any space tile, with nothing beside it, and floors and walls go on top.
  Air, power and doors work there as on the station.
- What was missing is something to aim at (built with stage 4). With rods, iron floor tiles, an RCD that builds floors and walls or a pipe
  dispenser in hand, the client outlines the empty tile one would build on, within the hand's reach: the one whose floor one looks
  through, under oneself or overhead; else the one beside the wall one looks at, as in Minecraft; else the farthest one ahead. The
  picture of what comes lies in the outline, which stays faint and empty where a click would build nothing (a floor tile needs a lattice
  or a floor beside it). A plain left click goes there. The right click, and a click with a modifier key, go to what one really looks at,
  and so does every click on a thing, a floor or a ceiling within reach.
- A roof stops a flier, as those between the two levels of MetaStation Tall do now. One can open it from inside today; stage 2
  lets one out through the hole, and in from outside.

### 3.5 The ruins

They lie in the station's space, 300 m to 2 km away, at all heights: each on a level of its own, at least 100 m from the next, and none
within 80 m of the station's height, where tg's code takes a level for the station's. The GPS shows how much higher or lower one is, how
far and which way; with stage 5 one also sees them from afar. The eight levels they had are gone, and with them 0.7 GB of the server's
memory after its start (3.1 GB before, 2.4 now), 0.9 GB with 100 players, and a quarter of the time it takes to start (tg's subsystems
took 53 s, now 40).
What tg puts on an empty level of its own, the ships of pirates and nuclear operatives on their way, arrives 1 to 2 km over or under
the station, and what falls out of a ship in flight ends up 100 to 500 m from it.

### 3.6 What it will cost

| What | Cost |
|---|---|
| Somebody flying through emptiness | about four tiles made and dropped a second, 14 microseconds together |
| A platform of 20 x 20 m | 676 tiles with its rim, 1.2 MB; its own 100 tiles are 0.2 MB |
| The first rod in the middle of nowhere | 289 tiles, 0.5 MB, 1 ms; each rod after it at most 17 tiles more, 0.06 ms |
| The 15 ruins | under 123 MB with their rims (counted with whole blocks, 70,000 tiles; 76 MB without rims) |
| The far hull of everything (3.8) | nothing on the server, 20 MB on the client |
| A small ship with everything in it | 7 to 15 MB (measured: three ships of 330 to 390 tiles) |
| Traffic | nothing for emptiness; coordinates get a little longer |

The limits of real 3D (its section 7) go on holding.

### 3.7 Memory and speed

The owner's measure (2026-12-30): at most 14 GB, better 8, with 100 people online in different parts of the map, and a balance
between memory and speed.

| The server with 100 players, MetaStation, load test | Usual | Highest, just after all have joined |
|---|---|---|
| Today | 3.4 GB | 4.6 GB |
| Expected with the ruins in the station's space (stage 3) | 2.5 GB | 3.8 GB |
| Measured on MetaStation Tall with the server from before stage 1, 60 of them spread over the ruins of space and Lavaland | 3.6 GB | 4.7 GB |
| **The same after stage 3** | 2.7 GB | 3.5 GB |
| And with 100 ships of 330 to 390 tiles, furnished | 3.7 to 4 GB | about 5 GB |

So 8 GB are enough, and memory is not what limits the game. The rules that follow:

- Emptiness is never stored, but for the rim round what is built (3.1).
- What is built stays in memory, whole and ready to use. Nothing is packed away and unpacked when somebody comes near, since
  that is where hitches come from.
- What is cheap to make again (an empty tile, 3.4 microseconds) is not kept.
- **Less memory is speed too.** With 100 players 24 of the 26 ticks over 50 ms fell into the full clean-ups of the memory,
  which come every 100 seconds and walk through everything that exists. Four fifths of all tiles and things are empty tiles.
- **Memory to spare can buy speed.** With a buffer of 256 MB for new objects, in place of the size the runtime picks, the
  server cleaned up less than a third as often, and the mean tick took 18.0 ms in place of 20.9 (one run each).
- Time is spent where something happens: machines, moving air, creatures near players. A far corner with nobody in it costs
  memory and hardly any time.

Where the players are makes no difference to the memory today: with 60 of 100 spread over 27 ruins on Lavaland and the space
levels the server's heap was 3.4 GB and 4.5 GB at its highest, as with all of them on the station (3.4 and 4.0 to 4.6). The
mean tick took 21.8 ms in place of 20.8, which is within the scatter of two runs. Stage 3 ended with the same test (the table: "usual" is
what is left after a full clean-up, two minutes in). Both of its servers ran with the memory settings a real server has. Under those of
`tools/campaign/heavy.sh`, which keep a small computer from running out of memory, the same counter reads nearly twice as much, so such runs
compare only with each other.

### 3.8 The station from afar

The owner (2026-12-30): the station is lit, the darkness in the distance goes, and from afar one sees at least the hull, very
cheaply; only really far away it is gone.

- **No darkness in the distance.** It is off by default, and is switched off once for everybody who has it in their saved options.
  The choice stays in the settings (Graphics, Color and effects). Inside, only the last tenth of the draw distance fades, or a
  long corridor would end in a hard edge.
- **Light.** The hull is lit from every side, the sun's brighter, and the underside too. This light gets a strength of its own:
  today's (a fifth, the owner's choice of 2026-10-29) also falls through the windows. A slider in the dev menu sets it.

| From the camera | What is drawn |
|---|---|
| Up to the preset's draw distance (64 to 256 m) | Everything, as now |
| From there to 3 km | The far hull; it fades out over the last 500 m |
| Beyond | Nothing |

- **The far hull** is the outside alone: outer walls, roofs, undersides, windows, doors, solar panels and lattices, each with its own
  picture. (Average colours were planned; the pictures cost the same draw calls and 2 MB, and near the draw distance nobody sees
  where the one begins and the other ends.) No rooms, things, lamps or shadows. Neighbours with one picture become one face. The
  client makes it from the map it has anyway, so nothing more is sent.
- It is cut into pieces of 2 x 2 blocks (64 m) and 32 levels (64 m too). When something is built or broken, its piece is made anew on
  another core, at most twice a second.
- Both pictures are there all the time and one shader parts them: the far hull is drawn where the camera draws nothing more, behind
  everything else. So nothing has to be switched at a border.
- **Windows and doors.** The client is told of things up to 64 tiles away, less on the lower presets, but on high and max it draws the
  walls farther than that: there the far hull gives the windows and doors, or there would be holes in the walls. A room glows
  through its window by the light in it, and by half the full light where its lamps are not known.
- A hall of two levels is one room: its lower part, which has no ceiling of its own, does not look like a deck.
- What is not told: the colour of a door, grilles on a lattice, signs, pipes, and what lies on the roof.
- It needs the Forward+ renderer. `ANOMALY_FAR_HULL=0` starts the client without it, to compare.
- **From indoors** one does not see the structure one is in beyond the draw distance (one would look at its rooms from the inside, and
  they have none), but one sees the others.
- Across a far end (3.3) a structure is drawn the nearer way round.
- What hangs more than 16 levels over a tile no longer takes the light of the sky from it: the client asked all levels up to the end
  of space, and a ruin 440 m over the station made a black blotch on its roof.
- What would look less than 1 degree wide is not drawn: a hut of 10 m goes at 570 m, a ruin of 50 m or more stays up to the 3 km.
- Limits on every preset, for the station and all ruins together: 100 draw calls, 1 ms a frame, 20 MB.
- Before stage 5 the client draws walls and roofs in full for whoever is outside, at today's price (section 2).

### 3.9 No hitches

The owner (2026-12-30): flying about in space must not stutter. Today, on a flight of 40 s round the hull and over the roof (an M1
Pro, a Debug client, medium), the middle frame took 8.6 ms and 30 frames more than 33 ms. Of these 18 came over the roof, with the
whole station in the picture: slow, but evenly so. Four took more than 50 ms, the longest 90, and those one feels.

| What can cause one | What is done about it |
|---|---|
| A level border, every 2 m on the way up or down. Between the station's two levels it costs nothing, since the light's textures hold both. Leaving them took two frames of 82 and 55 ms: all textures are made anew. And they cannot hold hundreds of levels | Light, sight and solid tiles are kept for a window of levels around the viewer. It moves by one level and takes in only what stands there; an empty level is no work |
| The whole station in the picture | The far hull (stage 5) |
| A tile made for somebody who flies | 3.4 microseconds, as now |
| The rim of something new | Counted in tiles: 1 ms for the first thing in the middle of nowhere, 0.06 ms for each that is built on (3.6) |
| A new block at the client | Its mesh is made on another core, and one a frame is put into the scene |
| The things of a ruin one comes near | Today's queue: the nearest first, 150 a tick, 4 ms a frame |
| The change between the full picture and the far hull | Both are there already, only one is shown |
| The runtime's clean-up of its memory | Less to walk through; flying makes no more garbage than walking |
| A picture of a wall or a floor that was not there before (a shuttle that moves brings a dozen) | Only it is sent to the graphics card, no longer the whole page of 2,048 pictures: 4 ms instead of 35 |
| Code that runs for the first time: .NET compiles it then, 12 to 27 ms in the frame in which the arrivals shuttle moves | A thread of low priority compiles the code of a round while the game loads, 37,000 methods in 5 s |
| A loop that runs long in its first call: .NET compiles it anew in the middle of that call, and the frame waits. 25 ms in the shuttle's frame, 46 in the first seconds | Methods with loops are compiled in full at once, most of them by the same thread (`TieredCompilationQuickJitForLoops` in the client's project). Nothing is left in these frames, and the others take as long as before |
| What looks through open space level by level (what the crosshair is on, where a cobweb hangs): there are 2,000 empty ones on the way | It stops at the first ceiling and after a few levels |

**The test** is a scripted flight, a new mode of `tools/perf/fly.sh`: round the station, over and under it, 200 m straight up, to a
ruin and back, as far as the stage allows it. It runs at the end of every stage, and a stage that misses one of these is not done:

- the optimized client, which is what players get: no frame over 50 ms, and at most 5 hitches a minute. A hitch is a frame of more
  than 33 ms that takes over twice as long as those around it;
- the server with 100 bots, 20 of them flying: no tick over 50 ms because of them, the mean tick at most 0.3 ms longer;
- no correction of the client's prediction.

What it showed (an M1 Pro, MetaStation Tall, seed 1; the short flight of 75 s: 170 m past the west side, up a level and over the roof;
client and server on the same machine):

| | Before stage 1 (2026-12-30) | After stage 1 (2026-12-31) |
|---|---|---|
| Frame: middle, 95 %, 99 %, longest | 8.5, 16.3, 24.0, 85.2 ms | 7.4, 15.8, 22.2, 116.7 ms |
| Frames over 33 ms, over 50 ms | 21, 3 | 10, 1 |
| Hitches | 9.2 a minute (the limit is 5) | 6.3 a minute |
| Corrections | one, for the teleport the flight begins with | the same one |
| The server after its start | 3.9 GB in memory | 3.6 GB |
| The world built at the join, then loaded | 3.0 s, 2.5 s | 2.9 s, 3.6 s |
| 100 bots, 20 flying: a tick's middle and 95 % | 18.8, 36.9 ms (mean of four windows of 10 s) | 18.1, 35.3 ms |
| 100 bots, none flying, both servers in turn on the quiet machine: a tick's middle, its parts together | 9.2, 14.1 ms | 9.4, 14.2 ms |

So stage 1 costs the server nothing that can be measured, and the client flies a little better. One reservation: with 100 bots standing
by, the server after stage 1 ran twice, and the table has the second run. In the first (12.2 ms in the middle) everything took a third
longer alike, also what stage 1 does not touch, which looks like the machine and not like the stage.

After stage 2 (2026-12-31), the same short flight with the client of stage 1 and with that of stage 2, one after the other on the same machine:

| | Stage 1 | Stage 2 | Stage 2, loops compiled at once |
|---|---|---|---|
| Frame: middle, 95 %, 99 %, longest | 8.5, 15.6, 22.4, 54.7 ms | 8.5, 19.0, 26.1, 64.9 ms | 8.5, 18.2, 23.5, 40.3 ms |
| Frames over 33 ms, over 50 ms | 11, 1 | 27, 1 | 13, none |
| Hitches | 5.4 a minute | 4.6 a minute | 5.3 a minute |
| Corrections | the one for the teleport | the same | the same |
| The server after its start | 3.8 GB in memory | 3.8 GB | 3.7 GB |
| The world built at the join, then loaded | 2.8 s, 2.5 s | 3.2 s, 2.2 s | 3.0 s, 2.2 s |

The hitches are at their limit: 4 to 5 in one flight, 6 or 7 in the next with the same build. The slowest frames are 3 ms longer because the last leg shows more: it crosses the station 14 m over its roof with the whole of it in the picture (at most 5,084 draw calls), where the body of stage 1 went along the upper level, over which there was nothing (3,506). One frame was still over 50 ms in both, in which the arrivals shuttle moves, 10 s after the start: .NET compiled 21 ms of code in it. It is gone in the last column.
A longer flight with that last build, the short one and then once across the roof (2.7 minutes, 16,000 frames): 8.5, 17.6, 24.5, 109.1 ms, 4.0 hitches a minute, four frames over
50 ms. In three of the four the game's own code took less than 4 ms, no memory was cleaned up and nothing was compiled: the engine or the machine waited.

The longer flights of stage 2:

| | Frame: middle, 95 %, 99 %, longest | Over 33 ms, over 50 ms | Hitches a minute | Corrections |
|---|---|---|---|---|
| Straight up, across the station, down the far side, back under it (3 minutes) | 8.4, 15.2, 20.7, 74.4 ms | 5, 1 | 0.9 | the one for the teleport |
| Once round the station (4 minutes) | 8.3, 9.5, 13.0, 78.1 ms | 4, 2 | 1.0 | the same |
| Across the whole roof (1.5 minutes) | 9.1, 22.0, 29.4, 79.0 ms | 31, 1 | 3.4 | the same |

They were flown before the last repairs: in all three the longest frame is the one in which the arrivals shuttle moves, 10 s after the
start. The way up is 136 m, not 200.

100 bots, 20 of them flying up to 12 m over and under the station: a tick's middle and 95 % 19.5 and 33.7 ms, against 18.1 and 35.3 after
stage 1. Leaving the levels of the station costs nothing that can be told from the spread between runs.

After stage 3 (2026-12-31), the client of the last column above on stage 3's world:

| | Frame: middle, 95 %, 99 %, longest | Over 33 ms, over 50 ms | Hitches a minute | Corrections |
|---|---|---|---|---|
| To a ruin: 200 m through empty space to its hull, over it, down, back under it and away (72 s) | 8.3, 9.0, 11.5, 24.7 ms | 0, 0 | 0 | the one for the teleport |
| The short flight | 8.5, 19.1, 26.1, 40.6 ms | 20, 0 | 1.5 | the same |

The ruin is the one nearest to the station, 450 m from it. The first short flight had one frame of 62 ms: six pieces of scenery were rebuilt in
it, and a large model was met for the first time. The map now goes on rebuilding pieces only while the frame has spent less than 8 ms on it.

100 bots, 20 of them flying: a tick's middle and 95 % 18.1 and 42.3 ms, against 19.5 and 33.7 after stage 2. That was the machine: two
runs after stage 5 took 15.7 and 30.3, 17.2 and 33.0 ms, and in the same runs, before anybody flew, 18.4 and 28.5, 18.3 and 35.5.

After stage 4 (2026-12-31): 48 s round a place 1 km from the station where a hut of 50 pieces is built meanwhile, 10 m away: 8.3, 8.8,
10.6, 21.5 ms, no hitch, no correction but the teleport's. The short flight: 8.5, 19.3, 24.8, 43.4 ms, 14 frames over 33 ms, 0.8 hitches
a minute.

After stage 5 (2026-12-31). What the far hull costs, on low, standing still, with it and without it (`ANOMALY_FAR_HULL=0`) in turn; the graphics
card's time is from Metal's log (`MTL_HUD_ENABLED=1 MTL_HUD_LOG_ENABLED=1`), since the engine measures none on a Mac:

| | The whole station, 160 m away | The station and most ruins from 1.8 km above | Limit |
|---|---|---|---|
| Draw calls | 148 against 106 | 171 against 109 | 100 more |
| The main thread, and the renderer's | 0.20 and 0.05 ms | 0.24 and 0.03 ms | 1 ms, with the row below |
| The graphics card | 6.07 against 5.80 ms | 6.24 against 6.22 ms | |
| Video memory | 390 to 395 against 388 to 391 MB | 393 against 389 MB | 20 MB |

It is 18 structures in 89 pieces, 9,100 faces and 251 pictures. The flights with it (medium):

| | Frame: middle, 95 %, 99 %, longest | Over 33 ms, over 50 ms | Hitches a minute | Corrections |
|---|---|---|---|---|
| The short flight | 8.5, 18.4, 25.6, 38.9 ms | 8, 0 | 0.8 | the one for the teleport |
| To a ruin | 8.3, 8.9, 11.0, 25.6 ms | 0, 0 | 0 | the same |

### 3.10 What nobody watches

The owner's idea (2026-12-30): where nobody is and no camera looks, the world ticks less often and does more at once, ten times the
gas every tenth time. It was to be built now if quick and easy, else to be written down for later.

A tick with 100 players on MetaStation Tall (an M1 Pro, a Release server, 2026-12-30), 19 ms in the middle:

| Part | ms |
|---|---|
| Finding out what each player sees, and sending it | 9 to 10 |
| The bodies of players and creatures | 6 |
| What creatures decide | 0.8 |
| Air, pipes, pumps and vents, all of them | 0.3 to 0.4 |
| Machines and power, all of them | under 0.2 |

So if all air, pipes and machines stood still, a tick would be 3 % shorter, and that is the most rarer ticks could ever bring. Nor
would the game stay the same: 54 of tg's 102 machine routines do not ask how much time went by, and fires and reactions do not come
out in one large step as in ten small ones. So it is for later.

- **It is so already:** creatures with no player near sleep, by distance and not by level, so those of the ruins go on sleeping when
  these move. Air that is still and pipes that have settled are not worked out.
- **Since stage 3:** what drifts with nobody within 220 m is moved once a second in one step, along the same path, and once in five
  seconds with everybody more than 600 m away. This is where endless space itself took time: 1,000 items cost 1 ms a tick and 300
  crates 2 ms before, now 1,000 of either cost 0.09 ms. Who comes near all at once wakes them in the same tick.
- **Since stage 3:** a turret keeps no empty tiles. It listened to every tile within its range, and 40,000 of them were made for the
  turrets of two enemy ships. Now the space tells it who comes near.
- **Later:** rarer ticks for air and machines, once they take more than 2 ms together. The blocks know who is near. Then only what
  goes by time (generators, batteries, chargers), at most 10 s at once, and made up for on the spot when somebody comes near, opens
  its window or looks through a camera.

## 4. The stages

Each begins with a few words to the owner about what is done and how. It ends with gameplay tests, the numbers below, the flight test
(3.9), a commit, a push and a short report. The owner's first play test comes after stage 2.

| # | Stage | What a player notices | Size |
|---|---|---|---|
| 1 | Store only what is there: server, wire, client | Nothing yet | large |
| 2 | No floor and no ceiling | One flies over and under the station, gets in and out through a hole in the roof. The darkness in the distance is gone, the hull is lit and seen whole. The debug panel can show the blocks | large |
| 3 | No side edges | The ruins hang around the station; the server takes 0.8 GB less and starts faster | medium |
| 4 | Building anywhere | An outline shows where the next tile goes, in emptiness too | medium |
| 5 | The far view | The station and the ruins are seen up to 3 km away, also on weak PCs | medium |

| # | Done when |
|---|---|
| 1 | On today's maps memory, the mean tick (within 0.5 ms) and the time of a join are no worse than before; the flight test exists, and what it shows before stage 1 is written down |
| 2 | One flies round the station on every side and through its roof without a correction; a level border makes no hitch; from 250 m the station is seen whole and lit |
| 3 | The server holds 0.75 GB less after its start and starts 15 % sooner; with 100 players, 60 of them spread out, it holds at most 3 GB, 4.2 at its highest (today 3.4 and 4.5); a ruin is found by GPS and reached in flight; 1,000 things adrift with nobody near cost under 0.1 ms a tick |
| 4 | 1 km out somebody builds a room with power, a door and air that stays in it, and nobody near has a hitch or a correction |
| 5 | The limits of 3.8 hold on the low preset, and coming near shows no gap between the far hull and the full picture |

Stage 1 is the foundation and cannot be tried out by itself: its test is that everything still works. The memory comes back
with stage 3. Stage 1 also prepares the ships of section 5: the store knows grids, any number of them and of any size, each with its
levels, its blocks and its rim, and one function says where a level is. No ship is built here.

**The blocks made visible** (the owner, 2026-12-30; with stage 2): a switch in the dev menu's debug panel, beside those for gases, collision
shapes and tile coordinates, draws the borders of the blocks around the viewer, on their level and on those above and below it. The
colour says what a block is: something is built in it, it is only the rim of something built, or it lies on a level that is stored
whole. A label gives its place, how many of its tiles are real and how many are built on. The server tells it on request, since a
client knows of no rim.

Not included: planets one flies down to.

## 5. Later: ships flown by hand

A project of its own after stage 3, about as large as real 3D. It is described here so that nothing above stands in its way.

### 5.1 The idea

**The ship does not move through the grid. It stands still in a grid of its own, and that grid has a place and a turn in the
world.** Flying changes one place and one turn, whatever the size of the ship.

**There is one kind of grid, for the station as for a ship** (the owner, 2026-12-30). A grid is a row of levels with blocks of its own, a
place and a turn. The first one is the world's: it lies straight, and the station, the ruins and whatever is built in space stand in
it, so all of it fits together tile by tile, and a corridor can be built from one to the other. But nothing in the code asks whether a
grid is the station's:

- Building on makes the grid's blocks grow with it, a rim included, on the station as on a ship.
- Whatever stands in a grid can be taken out into one of its own, be flown or turned (a station at 45 degrees too), and be put back.
- A small ship does not pay for large blocks. A block is what is sent and drawn at once; the memory goes to its real tiles (1.8 KB
  each), and each grid says how wide its rim is: 8 tiles in the world's, 1 round a ship. A ship of 5 x 7 tiles so keeps 63 tiles and
  0.1 MB for a deck. Its numbers begin at its own corner, so it lies in one block and not across four.

tg does half of it: a shuttle in flight is taken off the station's tiles and stands on tiles of its own on the transit level.
People walk about in it, and air, power and machines run. What is missing is where that piece is. Today it is nowhere, with a
picture of hyperspace around it.

Moving a ship through the station's grid tile by tile is no way: a step takes 0.2 to 0.3 ms for each tile (measured with the
cargo and the mining shuttle), so 70 to 120 ms for a ship of 350 tiles, several times a second, and a tick has 50 ms.

### 5.2 How each part works

- **Inside** nothing changes. A ship gets level numbers of its own, which cost nothing where they are empty. tg's code sees
  just another level. Air, power, doors, creatures and walking run in the ship's own numbers, and prediction stays exact.
- **Between grids** a place or a direction is converted once, and then today's code runs: a shot, a throw, a hand, a sound, an
  explosion, somebody who jumps out and keeps the ship's speed. This is possible because all of these have gone by metres and
  shapes, not by tiles, since real 3D. The conversion lies in the geometry (about 35 files of the server and 60 of the client);
  tg's rules do not know of it.
- **Collisions:** first the ship's outline against the blocks of 16 x 16 that hold something. In open space that finds nothing
  and costs next to nothing. Only what is close is tested by its shapes. In a crash the tiles near the contact break by its
  energy, with a limit for each tick.
- **Aligning** is a button of the ship's console: near another grid the ship turns to that grid's nearest quarter turn and moves so
  that its tiles lie over that grid's tiles. It is still a grid of its own and goes on flying, but tile by tile from then on.
- **Docking** follows from it: the ship's tiles are put into the station's grid, as today's shuttles do (15 to 30 ms for the 84 tiles
  of the cargo shuttle). From then on air, cables, pipes and people pass as between two rooms. Taking off takes them out again.
- **The picture:** all of a ship hangs under one node, its far hull (3.8) too, so nothing is built anew while it flies. For those
  aboard the ship stands still and the world moves, so its lamps keep their shadows. The client then draws everything relative to
  its own place, which is also what space without any end needs (section 3.3).
- **Building:** the outline follows the grid of the ship one looks at. New ships are made as now: build it, mark it with the
  shuttle blueprints, take off.

### 5.3 What it will cost

| What | Cost |
|---|---|
| Flying | one body for each ship, whatever its size |
| Its rooms | what the same rooms cost on the station, moving or not |
| Memory | 7 to 15 MB for 330 to 390 tiles with everything in them |
| Traffic | about 0.5 KB a second for each ship in sight, less for far ones (18.8 KB a second in all today, the limit is 20) |

tg allows 6 ships of 250 tiles made by players; both numbers are settings of the server.

### 5.4 Its stages

1. A place and a turn for every grid, and all geometry asks for them. Nothing to see yet.
2. A ship in flight hangs in real space: seen from outside, and the world seen from inside; in and out during the flight.
3. Flying by hand: thrust, turning and braking by the ship's engines and size.
4. Collisions and damage.
5. Aligning with another ship or station, and docking by hand.

Hard parts: people on the outside of a turning hull; the shadows of a ship that flies past; how a crash is kept from stopping
the server. To be chosen when it is due: turning in every direction as in Space Engineers, or only left and right as in Space
Station 14; and which of tg's own shuttles fly there for real.

## 6. Risks

- tg's code meets places outside the station's field that it has never seen. Every one of the 43 clamps needs a look; those
  forgotten show as something that works only near the station.
- Prediction must stay exact: server and client have to say "space" for the same tiles in the same tick. A new block
  therefore travels with the reliable messages, before the first movement on it.
- Somebody who hides 4 km away is hard to find. That is a rule of the game, not of the engine; the GPS shows a height, a distance and a
  direction, the crew monitor may have to.
- Things that drift for hours add up, but those with nobody near are moved rarely and in large steps: 1,000 of them cost 0.09 ms a tick
  (3.10, [real-3d-things.md](real-3d-things.md), "What drifts"). Shots do not add up: each ends after its range, 100 m for most and 1 km at most, whichever way it flies (DV2036).
- A single lattice 17 tiles from everything else gets a rim of its own, 0.5 MB. Somebody who does nothing else could add 0.4 GB in an
  hour. If that ever happens, what stands alone gets a smaller rim.

## 7. What was chosen

The owner took what was recommended (2026-12-30):

1. **How far:** 4 km in every direction and round to the other side. Without any end once ships need the same change of the picture.
2. **The ruins:** in the same space, to be seen and flown to.
3. **Weight on what one builds:** the station's generator works on every floor in its space, as in tg. (As in tg that begins once the
   floor is made a room with the station's blueprints: a bare floor in space belongs to space, which has no weight. A ruin has only the
   weight its own generator gives it.)
4. **What players build is seen from afar** too, by its size like everything else: a hideout of 10 m from 570 m.

It comes after the play test of real 3D and its corrections, and before the ships. Nothing is open.

## 8. What was rejected

- **More levels of the present kind:** 114 MB each, and 1 to 3 s in which the server stands still when one is made in a round.
- **Many tg levels side by side as sectors:** every rule about neighbours, sight, shots, sound, light and air would have to
  reach across their borders.
- **Leaving out empty tiles on the existing levels too** ("form B" in [13-memory.md](../research/13-memory.md)): tg's start
  touches every one of them. New territory has no such history. It can come later and is worth 0.4 GB more.
- **Working out the air only where it is needed:** it already is, and it is not what costs (section 2).

## 9. Sources

- Measurements: MetaStation Tall with no and with eight empty space levels (`space_ruin_levels`, `space_empty_levels` in a copy
  of its map json), a Debug build of the server, seed 1. One tile: 10,240 `/turf/open/space` made in a test world. Tiles by
  kind, ships and their docking: a test that boots MetaStation Tall, loads `emergency_meta` (344 tiles, 6.6 MB), `whiteship_box`
  (330, 12.2 MB) and `whiteship_delta` (388, 14.6 MB), and docks the cargo shuttle (84 tiles) and the mining shuttle (35) three
  times each. With 100 players: `tools/soak` on MetaStation, a Release build, four minutes.
- Black from afar, the flight and the parts of a tick (2026-12-30): a Release server with MetaStation Tall, seed 1, on an M1 Pro. The
  looks: a Debug client, 1280 x 720, medium, `--camera=free --view=131,5,45,0,-22` with and without `--option=fog=0`; the roof and the
  underside with `--ceiling`. The flight: `ANOMALY_FRAMEPROBE=1`, from (131, 30, 2) west, north and east over the roof. The tick: 100
  bots of `tools/Anomaly.Tools.Bots` (`mixed`) for a minute and a half, the last windows of 10 s. The rims: the boxes of the 15 ruins
  that this start placed. tg's machine routines: every `process()` under machinery, power and atmospherics, by whether it reads the
  time that went by.
- Godot, [Large world coordinates](https://docs.godotengine.org/en/stable/tutorials/physics/large_world_coordinates.html):
  2,048 to 4,096 m for a first-person game with 32-bit floats; more needs doubles (an engine built for it) or shifting the
  origin.
- Marek Rosa, [Space Engineers: super-large worlds](https://blog.marekrosa.org/2014/12/space-engineers-super-large-worlds_17/)
  (2014): safe to about 10 km before; then 64-bit positions, and physics in clusters of 20 km and more; asteroids are made
  when a player comes near and kept only if changed. Its [published source](https://github.com/KeenSoftwareHouse/SpaceEngineers)
  (archived): `MyCubeGrid` (a table of blocks by cell, `IsStatic`), `MyGridGasSystem` (an amount for each closed room),
  `MyClusterTree`.
- Space Station 14: [Grids](https://docs.spacestation14.com/en/robust-toolbox/transform/grids.html), and in its source
  `AtmosphereSystem.Processing`, `ShuttleSystem.Impact`, `DockingSystem` (MIT licence).
- Barotrauma, [`Submarine.cs`](https://github.com/FakeFishGames/Barotrauma/blob/master/Barotrauma/BarotraumaShared/SharedSource/Map/Submarine.cs)
  (`HiddenSubPosition`; read for the idea only, its licence does not allow reuse).
- Minecraft, [Chunk format](https://mcwikivg.pages.dev/Chunk_Format.html) (a page of 2018): the world is sent in sections of
  16 x 16 x 16 blocks, and a section with nothing but air is not sent.
