# An update budget for the server

Status (2027-01-01): built, all four recommendations of section 9 accepted by the owner. Section 0 says what came of it and where it differs from
the design below, which is kept as it was decided.

The owner's idea: when an explosion or a meteor storm sets very many things going, they share a budget, and each of them is updated less
often. And the budget should be general, so that other systems can use it too.

## 0. What was built, and what it brought

One recorded storm (60 blasts, three each second, on MetaStation Tall) was replayed with the code before and after: the same seed and commands. Each column of numbers
is a stretch of 10 s; ms a tick. The numbers after are two runs of the same round, and they differ by up to 30 %, the noise of the computer:

| | Storm begins | Peak | It ends | Calm after it | Later |
|---|---|---|---|---|---|
| Flight phase, before | 77 | 96 | 92 | 29 | 11 |
| Flight phase, after | 7 | 15 to 18 | 11 to 15 | 4 | 1.4 |
| Half of all ticks take less than, before | 107 | 123 | 117 | 42 | 20 |
| The same, after | 35 to 41 | 53 to 59 | 25 to 42 | 11 | 8 |
| The worst tick, before | 959 | 478 | 643 | 144 | 121 |
| The worst tick, after | 357 to 382 | 237 to 377 | 237 to 262 | 203 to 219 | 79 to 109 |

- **Most of it came from three endless looks**, which counting brought to light: things on tables in the wind, things over the corner of a hole and things at rest on a border
  were looked at up to 256 times a tick. A fourth showed up with `LookPace`: a table over a hole. All have tests.
- **Skipping** (section 3) did the rest of the flight phase's gain. Throws in the calm after the storm take 0.3 to 0.7 ms instead of 6.
- **`LookPace` itself saves about 1.5 ms a tick at the peak**: 266 questions for the wind instead of 456, each 7 µs. Less than section 7 guessed, since the endless looks had
  been part of what was measured there. Even at four times the usual wait the peak asks more than the 120 looks.
- **The longest hitches** got shorter through the blasts and the lighting.
- At the peak of such a storm more than half of the ticks still take longer than the 50 ms they have. What is left is the blasts themselves (16 to 20 ms a tick), the crates
  (locomotion, 14 to 16), flight, throws, and the garbage collection in all of them.

Different from the design:

- **A blast is charged at most half a tick** (section 4 says all of it). Charged in full it would have stopped every other subsystem for its four ticks, and what flies would have
  hung in the air.
- **A blast that fits into one full tick is not spread**, so a grenade works as in tg.
- **The order within a blast is tg's**: all tiles, then all things. Ring by ring (tiles and things together) let a blast hit the same body part twice.
- **A new wind does not wake what the wind carries already.** The air pushes everything in it twice a second, which would have undone the waiting.
- The prices: a light source and a creature's decision 0.1 ms each; a tile or thing hit hard 0.36, lightly 0.08, a flame 0.26.

## 1. The short answer

**What happens is always on time. Only looking can wait.**

A moving thing costs the server two kinds of work:

- **Events:** it comes to the next tile, hits a wall, lands, hits somebody. Each of them has to happen once. Put off, it costs the same
  later, and the players see a crate fly through a wall and jump back.
- **Looks:** "how does the wind blow here now?", "is anything going to happen to me in this tick?". Nearly always the answer is the one
  from before. Asked half as often, they cost half.

So the budget is for looks. An example: a sheet of iron is blown along a corridor. Today it asks for the wind every 4 ticks (0.2 s). With
too many such sheets, those far from everybody ask every 16 ticks (0.8 s). Each still passes from tile to tile and stops at the wall in the
right tick. Only its turn into the side corridor comes a little late, or it misses the turn and slides along the wall.

It takes three parts, and two of them exist:

1. **tg's own budget** for tg's subsystems (section 4). It is in the port, works without a clock and serves the air and the lives of mobs.
   More systems join with one line each.
2. **A small helper, `LookPace`**, for the port's own flying and sliding things, which are no subsystems (section 5). New, about 60 lines.
3. **Work that need not be done at all** (section 3). It comes first: it gains about as much as the budget and nobody can notice it.

There is no central service that systems register with. tg's Master Controller is that service already; a second one beside it would have
to agree with it about every tick.

## 2. What a storm costs

Two measurements of 2027-01-01 on MetaStation Tall with one player. The first is the status log of a meteor storm of four minutes: what the phases
cost on the average of 10 s (ms a tick; "late" is after four minutes, with 3,500 things adrift, 2,300 of them asleep):

| Part | Early | Late | The worst tick |
|---|---|---|---|
| Flight (what falls, drifts, is blown) | 4 to 10 | 14 to 28 | 290 |
| Throwing (what a blast throws) | 1 to 2 | 3 to 11 | 310 |
| Explosions | 1 to 2 | 2 to 7 | 270 |
| Lighting | 1 to 2 | 2 to 7 | 240 |
| Locomotion (bodies, crates) | 2 to 3 | 3 to 6 | 60 |
| Air | 1 to 2 | 2 to 5 | 440 |
| Waiting for the garbage collection (part of all the others) | 3 to 6 | 7 to 12 | not measured |

In the second a sampling profiler looked into the flight phase and the throws for 12 s, during 78 explosions in 26 s, a harder case than the storm:

| Share of the time | Flight | Throws |
|---|---|---|
| Events (a tile border, the floor, a hit) | 18 % | 24 % |
| Asking for the wind and steering by it | 44 % | 0 |
| Looking whether something happens in this tick | 30 % | 16 % |
| Waiting for the garbage collection | 8 % | 60 % |

What follows from it:

- **Three quarters of the flight phase are looks.** The budget fits it.
- **Throws are mostly events.** What a blast throws flies 32 m/s and comes to a new tile in nearly every tick. Updating it less often saves
  little and shows most.
- **About 200 throws never ended.** Without weight tg lets a throw fly on for 1,280 tiles (80 s). When the explosions were over, they still
  cost 6 ms a tick, because a thrown thing is not allowed to sleep as other drifting things are.
- **The garbage collection takes a large part of a storm**, and no budget changes that directly. It was a task of its own (section 8).

The numbers are rough: one run each, the profiler slows the server, and it does not hit all code equally. Step 1 counts the looks exactly.

## 3. First: what need not be done at all

Each is a small change without a budget. The result stays what it was, except for the third (see there).

1. **Look again only when something can happen.** What drifts evenly is skipped already until the tick in which it reaches the next tile
   (`Drifts` in `FlightSeam`). The same can hold for what the wind blows or what falls: the next border, floor or ceiling is known from its
   arc. Thrown things and people stay as they are, since somebody may walk into their way. That is most of the 30 %.
2. **Find the wind of a tile faster.** The winds lie in a sorted tree, which takes about a sixth of the flight phase to search. The order is
   needed for the state hash only. A plain dictionary for the search, sorted only for the hash, gives the same answers.
3. **Let lonely throws sleep** as other drifting things do (`FarDrift`: nobody within 220 m, nothing built on the way). That takes away most
   of the 6 ms after a storm. tg's code finds such a throw up to a second behind (five with everybody over 600 m away), which DV2059 already
   says of other drifting things.

## 4. tg's subsystems: tg's own budget

tg spreads heavy work over ticks like this: a subsystem goes through its list, asks after each item whether its share of the tick is used up
(`MC_TICK_CHECK`), pauses, and goes on in the next tick where it stopped. The Master Controller gives out the shares by priority.
Nobody starves, because a list is always finished before the next round begins.

The port has all of it. tg reads a clock for it, which the port must not do (the same seed has to give the same round). So since DV33
each piece of work is charged a **fixed price** instead, in percent of a tick: 100 % stands for 20 ms on the reference machine, an active tile of air costs
0.4 %, the life of a person 4 %. Of about thirty subsystems that ask for their share, only the air and the mobs charge; for all others
work is free, so they never pause.

**To take a system in, charge its work**: one line in its loop, with a measured price.

| System | Now? | Why |
|---|---|---|
| Lighting (tg's light values) | yes | A lamp's tiles a few ticks late lose nothing. Players see the lamps themselves, which the client draws; the values are for rules such as who is in the dark. Worst tick 240 ms |
| What creatures decide (AI controllers) | yes | tg wrote it for this: a creature that waited is told how much time went by. Today all decide in the same tick, once a second, 5 to 15 ms |
| Explosions | charge only (built: at most half a tick, see section 0) | tg never pauses a blast. Charged, the others make room in that tick. To spread the blast itself is question 3 |
| Throws | no | Mostly events, and a player's own throw would wait too |
| Fluids, radiation, machines, others | when they show up | They ask for their share already. A line each, once the status line names them |

One thing to know: when more than 85 % of a tick is charged, tg puts a player's click off to the next tick. That holds today for a large fire,
and it will hold for the tick of a large blast.

## 5. Flying and sliding things: `LookPace`

These run in phases of the port's own, outside the Master Controller. They already work by "the tick of my next look". The helper only answers
how far away that tick is:

```csharp
// How often the things of one kind look, when there are more of them than their budget allows.
internal sealed class LookPace(string name, int looksATick)
{
    /// <summary>The tick for the next look of a thing that usually looks every so many ticks.</summary>
    internal long Next(World world, long id, int ticks, (double X, double Y, double Z) at);
}
```

- **Counting.** It counts the looks. Twice a second it compares what was wanted with the budget and sets the stretch: 1, 2 or 4 times the
  usual time between two looks, the smallest that fits.
- **Near ones first.** Within 20 tiles (40 m) of a player's body or camera a thing waits at most twice the usual time, and only once the far
  ones wait four times as long.
- **What was just touched looks at once**, as today: a push, a pull or a new wind sets its next look to now.
- **Nobody starves.** Each look sets the time of the next, at most four times the usual one. There is no queue in which something
  could be passed over.
- **Spread out.** A thing's number decides which of the ticks is its own, so that 300 things blown out by one blast do not all look in the same tick.
- **When four times is not enough**, the tick takes longer. Nothing is dropped. So the budget is a target, not a hard limit.

Less is sent too: each look at the wind usually gives a thing a new arc, and every new arc goes to the players who see it.

**Who uses it:**

| System | Fits? | Why |
|---|---|---|
| Items in the wind (`FlightSeam`, usual time 4 to 10 ticks) | yes, first | 44 % of the flight phase |
| Crates and lockers in the wind (`LocomotionSeam`) | the question about the wind, yes | Two thirds of their cost is moving the box against what is in its way. That way has to be gone in any case, so the steps themselves gain nothing |
| Crates and items drifting far out | have it | They sleep 1 to 5 s (`FarDrift`) |
| Creatures looking for a way | have it | 800 visited places a tick for all together, in turn |
| Sending things to players | has it | At most 150 new things a tick for each player, nearest first; far creatures every other tick |
| Airflow pictures | not needed | They do not show up in the measurements |
| Bodies of players and creatures, shots, clicks, throws from a hand, a singularity | never | Each tick counts: a skipped one is a correction of the player's own movement, or a shot that misses |
| Doors, timers, chemistry, tg's rules by the clock | never | A skipped turn changes the result |

The rule for new systems: it fits if a look that is skipped loses nothing, because the next one gives the answer for then. If each turn adds
something up (damage, heat, a chance), it does not fit, unless it is told how much time went by.

## 6. In what it is counted, and who sets the numbers

**In looks, not in milliseconds.** Two computers, or a replay, would otherwise decide differently. The stretch follows from counts and from
where the players are, which are both part of the round. It goes into the state hash while it is not 1.

The number comes from a measurement: the time we allow divided by what one look costs. If a look costs 8 µs and the wind may take 1 ms a tick,
the budget is 120 looks. (8 µs is an assumption; step 1 measures it.)

The owner can tune, while playing:

- in the dev menu's Physics tab, beside the sliders for the wind: the budget of each `LookPace`, and how many tiles are "near";
- or `lookpace` in the console. Setting a budget very high switches it off, which shows the difference at once.

The prices of section 4 stay in the code: they are measurements, not a matter of taste.

## 7. What one can notice

- **Near (within 40 m):** nothing, or with very many things around, items in the wind turn up to 0.4 s late (today 0.2 s), up to 1 s where they slide along a floor (today 0.5 s).
- **Far:** they turn up to 0.8 s late, up to 2 s along a floor. More of them slide into a wall instead of round the corner.
- **Never:** something flying through a wall, landing late or hanging in the air.
- A lamp's effect on tg's darkness rules, and a creature's decision: a few ticks later in a tick that is full.

**What it should bring** (an estimate from the shares above): the flight phase costs about a quarter less at all times through section 3, and
about half when things wait as well. So 5 to 8 ms become 3 to 4. Most of the 6 ms of throws that never end goes away too. The worst ticks of the lighting
are cut into pieces.

**What it does not bring:** a storm with ten times as many things still costs more than one with few, since their events stay. Against that
only fewer things help, or cheaper events.

## 8. Cost, measuring, tests

**Its own cost:** a counter for each look and, twice a second, one comparison. Whether a thing is near is only asked while there is too much. It
stays under 0.1 ms a tick, which step 2 checks.

**In the status log**, one line, left out while nothing waits:

```
status moving (a tick): flying 221, ... | over budget: items in the wind 230 of 120 looks a tick, near x2 far x4 | paused (ticks): Lighting 152, Mobs 33
```

**Tests** (small ones, a few seconds each):

- `LookPace` alone: under the budget nothing changes; over it the far ones wait first; no wait is longer than four times; the looks spread over
  the ticks; a budget changed in the middle.
- The same seed twice gives the same state hash, with the budget exceeded.
- An item blown against a wall, with the budget at its lowest: it stops at the wall in the same tick as without one.
- Something pushed while it waits goes at once.
- For section 3: the same way and the same end with and without the skipping, as `FarDriftTests` does for sleeping things.
- Lighting and the creatures: with very many at once the work spreads over several ticks and none is left out.

Then the same storm, with the same seed, before and after.

### The garbage of a storm

A task of its own, done after the budget. The storm of section 0 again, replayed with the code before and after: the same counts in `status moving` and the same
state hash. MB made a tick, and the collection's pause in ms a tick (the two replays ran side by side, so they slow each other alike):

| | Storm begins | Peak | It ends | Calm after it | Later |
|---|---|---|---|---|---|
| Garbage, before | 14.7 | 17.5 | 7.4 | 3.0 | 2.6 |
| Garbage, after | 6.6 | 7.9 | 4.3 | 2.3 | 2.2 |
| Pause, before | 16 | 20 | 10 | 4.7 | 4.5 |
| Pause, after | 12 | 17 | 8 | 4.1 | 4.5 |

**Half the garbage is not half the pause:** a collection costs by what survives it, and that stayed. The pause fell by an eighth to a quarter during the storm.

The largest sources, as shares of all that was allocated from the first blast on (they overlap a little: a list made by the lighting counts in both):

| Source | Share | Now |
|---|---|---|
| The 3D model rule of each new thing: every entry of the catalog was asked | 30 % | Remembered for each look (`ModelDirRules.Of`) |
| Lighting: lists of new, old and gone corners for each light | 10 % | The corners are asked one by one; a list only for those that need one |
| The shapes of things (`ShapeIndex`): lists, sets and the numbers of a loose thing in each fixed one | 8 % | Working lists are kept; the numbers only where there are any |
| Indexes and copies of DM lists before they are added to another | 6 % | Read in place where nothing else can hear of it; sized at once |
| Arguments of signals and callbacks | 3 % | Bound straight from the list |
| Loops over what a tile holds | 1.4 % | No object for the loop |
| Flag tests (`flags & FLAG`) | 1.3 % | The results are kept boxes |

**What is left** is a long tail: new DM lists (11 % of the rest; range searches, cable networks, reactions of gases), their indexes (5 %), boxed numbers (13 %), views (2 %).
The air was 12 % before and was not touched.

**Not measured:** a replay has no clients, so what the replicator allocates is not in these numbers.

**To compare two versions by state hash,** build both from an export without git (`git archive`): builds with different git revisions (or "dirty") gave different hashes
for the same round, builds without one the same, with every object equal.

## 9. Questions for the owner

1. **May only looks wait, never events?** Recommended: yes. Otherwise things fly through walls and jump back, and little is saved.
2. **How long may far things wait?** Recommended: four times the usual (0.8 s, 2 s on the floor), near ones twice. Eight times would save
   only about 5 % of the flight phase more.
3. **May a large explosion take several ticks?** tg does it in one, and that tick is the longest single hitch of a storm (60 to 90 ms in most, 270 at
   worst). Recommended: yes, but as the last step, at most 4 ticks (0.2 s), from the middle outwards. It is a deviation from tg: somebody at the edge is hit
   up to 0.15 s later.
4. **First the savings that nobody can notice (section 3), then the budget?** Recommended: yes. They may turn out to be enough for an ordinary storm.

## 10. The order of work

Each step is a commit of its own, measured before the next.

1. **Count:** looks, events and their cost in the status log. No change to the game. It gives the real numbers for the budgets.
2. **Section 3:** the skipping, the faster wind, the sleeping throws. Then measure, and go on only if it is still worth it.
3. **`LookPace`** with the items in the wind, its command and its sliders, its line in the status log.
4. **Crates in the wind** use it too.
5. **Charge** the lighting, then the creatures' decisions, then the explosions.
6. **Explosions over several ticks**, if the owner wants it.

Deviations go into the register from DV2070 on: one for `LookPace`, one for the charges, one for the explosions; the sleeping throws are added to DV2059.

**Risks:**

- **Other rounds from the same seed.** When creatures decide or lights change in other ticks, the random numbers fall differently. Tests that lean on a
  seed can fail. So step 5 comes shortly before the next complete run of the tests.
- **The air gets less time** when more systems charge, as in tg. A fire during a storm spreads more slowly. Step 5 checks that with the fire test that DV33 was
  measured with.
- **The same files are worked on elsewhere:** the bouncing of hard collisions changes `FlightSeam` as well. Steps 2 and 3 start from the state after it.
- **A wrong "nothing can happen"** in step 2 would let a thing pass through something that appeared on its tile. So everything that changes a tile
  has to wake what flies over it, and a test puts a wall and a hole in the way.
