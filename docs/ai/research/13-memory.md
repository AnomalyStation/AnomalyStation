# 13. Memory use of the server and the client on MetaStation (2026-12-12)

Measured on main 827d35ef, Windows 11, RTX 4080 SUPER (Vulkan), MetaStation with its default levels (station, Lavaland, 7 space ruin
levels and 1 empty level, tg's `DEFAULT_SPACE_RUIN_LEVELS` / `DEFAULT_SPACE_EMPTY_LEVELS`). Release server, the editor's Debug client.

## Server: about 3.3 GB live, nearly all of it the world itself

| Case | Heap at boot | Working set |
|---|---|---|
| Meta with its space levels | 3,400-3,540 MB | 3,800-3,970 MB |
| Meta without space levels (`build/os1/base2.log`) | 1,940 MB | 2,340 MB |
| Meta with space levels, `DOTNET_GCConserveMemory=7` | 3,210 MB | 3,715 MB |

The heap is live data: a full collection (gcdump) leaves 3,255 MB of 3,397, and the conserve setting saves only about 5 %. In October
(before the off-station levels) the same boot held 1.3 GB (docs/hosting.md).

What it is (gcdump; it stops at 10 M objects, so these are the counts it saw, about a third of the heap):

| Type | Seen | Bytes seen |
|---|---|---|
| `turf_open_space_basic` | 345,368 | 500 MB (1,448 B each) |
| `DmList` | 1,972,265 | 142 MB (72 B each, without their arrays) |
| `string` | 871,041 | 73 MB |
| `Dictionary` entry arrays (list indexes and assoc parts) | 225,000 | 69 MB |
| `OverlayListOwner` | 1,372,667 | 44 MB |
| boxed `float` | 1,422,063 | 34 MB |
| `WeakReference` (one per registered object, `ObjectRegistry`) | 488,566 | 12 MB |
| `DmResource` | 586,617 | 14 MB |

The causes:

1. **Every turf is a full C# object of 235 fields** (133 from `atom`, 52 `turf`, 32 `turf/open`, 18 `datum`: 104 floats, 45 `object`,
   40 `DmList` references, 13 strings): about 1.45 KB before its lists. BYOND keeps only the vars that differ from the type's
   default, so an untouched space turf costs it almost nothing; here 8 levels x 65,025 turfs of plain space are about 1.5 GB
   (the measured difference above).
2. **Every atom creates four lists at construction** (`_contents`, `_overlays`, `_underlays`, `_vis_contents` in
   `atom.builtin.cs`) and three `OverlayListOwner`s on first appearance work (`atom.overlays.builtin.cs:30-34`): about 400 B an atom,
   most of them empty for life.
3. Smaller: duplicated strings, boxed floats in `object` fields, a `WeakReference` and registry entry per object.

## Client: 4.3 GB working set, 5.4-5.5 GB private

A temporary probe (Godot's monitors and `GC.GetTotalMemory`, 600 frames apart, at the station's centre; not committed):

| Point | Private | GC heap | Godot static | Video (textures + buffers) |
|---|---|---|---|---|
| main menu, before the join | 1,870 MB | 351 MB | 298 MB | 121 MB |
| in the round, steady | 5,550 MB | 2,150 MB | 580 MB | 540 MB |
| in the round, `ANOMALY_PRELOAD=0` | 4,845 MB | 1,470 MB | 428 MB | 520 MB |
| in the round, `DOTNET_GCConserveMemory=7` | 4,836 MB | 1,330 MB | 580 MB | 526 MB |

The walk's frame times with the conserve setting were no worse (p50 16.6 ms against 16.8, p99 33.4 against 36.8; one run each).

The managed heap's live part (gcdump after a full collection) is 1.27 GB, so about 0.9 GB of the 2.15 GB is dead objects and
fragmentation the default GC keeps; the decoded images live in the large object heap, which is never compacted by default. Of the
live 1.27 GB, 710 MB is `byte[]` (12 arrays over 10 MB, 175 over 1 MB, 14,000 smaller): the preload's bytes and decoded images
(`AssetPreload`: every converted tg sheet's PNG, 45 MB; every model's GLB, 86 MB, with its textures decoded; every sound, 109 MB of
Ogg) and the round's decoded sheets (`ModelLibrary`, `IconPrefetch`).

Unexplained so far: about 1.2 GB private at the menu with a 119 MB GC heap and 146 MB Godot static (no preload), and about 2.3 GB in
the round beyond the GC heap and Godot's static memory. Candidates: the Vulkan driver's host memory, the shader pipelines, the JIT's
code for the client and the whole `Anomaly.Core.Tg` assembly it loads. This needs a native view (VMMap's committed regions by type,
or the driver's own tools) before any work on it.

## What to do, by gain for the work

| # | Where | Change | Gain (estimate unless measured) | Work, risk |
|---|---|---|---|---|
| 1 | client | `System.GC.ConserveMemory` = 7 in the client's runtimeconfig (`RuntimeHostConfigurationOption` in `Anomaly.Client.csproj`); check that the export honours it | **-700 MB measured** | one line; check an export and a longer walk |
| 2 | client | Preload: keep the compressed bytes, decode a model's textures only when the round shows it, and drop managed pixel copies once Godot has the texture | up to -700 MB (preload on against off) | medium; the hitches P3.1 fixed must stay fixed (walk.sh before and after) |
| 3 | server | Lazy atom lists: the four lists and three owners made on first write; reads of an absent list are empty without allocating | -300 to -400 MB | medium, local to `atom.builtin.cs` and `atom.overlays.builtin.cs`; the Core suites cover it |
| 4 | server | Space levels: either fewer by config (tg's defaults are 7 + 1; a scope decision for the owner, D29) or levels made when first reached | up to -1.5 GB measured (without them) | config: trivial; lazy levels: large, touches mapping and ruin placement |
| 5 | server | Cold vars: the atom fields that are default on nearly every instance (maptext, mouse pointers, render target/source, filters, HUD lists, light fields on things without light, chat colours, ricochet, materials, alternate appearances) moved to one lazily made side object behind properties of the same names, so call sites do not change | -400 to -600 MB (about 1 M atoms x 400-600 B) | large but mechanical; field-by-field profile of which vars are non-default first |
| 6 | server | Intern the strings the map loader and the type defaults produce; cache boxed floats for common values | -100 to -200 MB | small |
| 7 | client | Native: find the 1.2 GB at the menu and the 2.3 GB unexplained in the round (VMMap) | unknown, likely the largest client part | research first |
| 8 | both | Keep a memory line: the client's frame probe summary prints private, GC heap, Godot static and video memory; tools/perf/walk.sh puts it in summary.txt | none, guards the gains | small |

Items 1, 3 and 6 need no owner decision. Item 4's config route changes what a round has and is the owner's call.

The owner's answer (2026-12-12): items 2 and 3 are not taken (the client must not freeze); item 4 to be done as space levels that cost
nothing until someone reaches them; and whether the client loads the whole map, space levels included.

## Does the client hold the whole map?

Yes, by D23: the static map is sent whole once, all 12 levels (255 x 255 x 12: the station, Lavaland, CentCom, the reserved level and
the 8 space levels), and the client builds the meshes of every non-space cell of every level at the join (489 chunks, 39,014 walls,
55,221 floors). A space cell builds nothing, so the space levels cost the client little:

| Client against | Levels | Chunks | Private | GC heap | Godot static |
|---|---|---|---|---|---|
| Meta with space levels | 12 | 489 | 5,550 MB | 2,150 MB | 580 MB |
| Meta without space levels | 4 | 409 | 5,405 MB | 2,150 MB | 575 MB |

About 150 MB (3 %). The client's memory is not the map: it is the GC's slack (item 1), the preload (item 2, kept), and the 2-3 GB of
native memory not yet explained (item 7).

## Space levels on demand: two forms

**A. A level is made when someone first reaches it** (the owner's form). At boot the levels exist as numbers, traits and linkage
(tg's z order and cross-linking unchanged), with no turfs; the first arrival makes the level's turfs and loads its ruins, and it stays
(unloading would have to keep what players left there). What it touches and costs:
- every way in must wake the level first: the edge transitions (`turf/open/space` `destination_z`), shuttles and the whiteship's
  docking, teleporters and GPS targets, random teleports, events that pick a space level;
- things that drift off the station's edges with no player (space wind throws loose items out every round) either wake a level or wait
  parked until it wakes (a deviation);
- the space ruins' ghost-role spawners, GPS beacons and mobs do not exist until their level wakes: the ghost role menu has no
  space ruin roles at round start, unless the levels with ghost-role ruins wake at boot (which takes back part of the gain);
- making a level is about 65,000 turfs plus its ruins and their atoms' Initialize, roughly 1-3 s of the server's main thread
  (Mapping and Atoms took 30 s and 17 s for all levels at boot): a stall for every player unless the level is made ahead (a player
  within some tiles of an edge that leads there) and spread over ticks;
- it revises D23 ("simulation on the server remains global and is never unloaded"), so it needs a decision.

**B. Untouched space costs nothing, on every level.** The levels and their ruins load as today; a cell whose turf would be plain
`/turf/open/space/basic` in `/area/space` with nothing on it keeps no turf object, and the turf is made (and initialized) the first time
anything asks for that cell (`MapGrid` is the one place every `locate`, `block`, `get_step` and coordinate lookup goes through). Gameplay is
unchanged: ruins, ghost roles, GPS, drifting items, the simulation all stay. It also covers the space around the station on the station's
own level and the reserved level, so it saves more than A (about 10 levels' worth of space turfs against 8). What it touches:
- `MapGrid`'s cell array and its readers; the map loader leaves a plain space cell unmade;
- `area.turfs_by_zlevel` / `contained_turfs` of `/area/space` must not list unmade cells (they are its largest lists today);
- code that walks every turf of a level (SSair's `setup_allturfs`, lighting's init, `block` over a whole level) must skip unmade cells
  or it makes them all; each such walk needs a look;
- an unmade cell's first access runs the turf's `Initialize` at that moment instead of at boot (space/basic's is small).

Both are large. B keeps tg's behaviour and has no stall; A is the owner's form and frees the ruins too.

## The server's levels, one by one (2026-12-12, same build, seed 5)

MetaStation's own map is one level (`size 255 255 1` in `MetaStation.as3dmap`). The boot makes 12: the station, CentCom (DV239), the
reserved transit level, Lavaland, 7 space ruin levels and 1 empty level.

| Boot | Heap at boot | Added |
|---|---|---|
| station, CentCom, reserved level (`minetype` none, no space levels) | 1,506 MB | |
| + Lavaland and its 29 ruins | 1,940 MB | +434 MB |
| + 8 space levels and their 16 ruins | 3,400-3,540 MB | +1,500 MB (about 190 MB a level) |

Even the station-only boot holds 168,000 `/turf/open/space/basic`: the space around the station on its own level, CentCom's and the
whole reserved level.

What one untouched space turf costs (the station-only gcdump, owners found by a walk over its graph): the object (1,448 B), four
`DmList`s made at construction (687,870 lists for 168,629 turfs, 72 B each without contents), three boxed floats in `object` fields
(523,601 for 168,629), a `DmResource` of its own for the icon, a string of its own (space's random `icon_state`), a `WeakReference`
and an entry in `ObjectRegistry`, an entry in `/area/space`'s turf lists: about 2 KB, or about 130 MB of every level's 65,025 cells
before anything else on it.

## Other consumers found

- **Reflection caches, about 135 MB.** 1.06 M `RuntimeMethodInfo` held by 841,000 `RuntimeTypeCache` entries. `Type.GetMethods()`
  fills a type's cache with every method it has, inherited ones included, as new objects for each type asked; a deep atom type has
  hundreds. Callers that do it for many types: `ModelDirRules.Overridden` (`type.GetMethods()` for every type with a model rule),
  `DmBinder.FindMethod` (each level's `GetMethods(DeclaredOnly)` per bound name), `Dm.Types` (typesof procs),
  `ClientSeam.UseHeld.OwnInterface`. Asking by name (`GetMember(name, MemberTypes.Method, flags)`, or `GetMethod` with the
  signature) fills only that name's entry. Small, safe, the server only: the client's dump holds 263 `RuntimeMethodInfo`, its world never binds by name at scale.
- **Lists with index and assoc dictionaries:** about 650,000 dictionary arrays (300 MB in the station-only dump) behind `DmList`s that
  passed 8 items or hold associations: the global lists (`(root)`, `GLOB`, `TgState`), elements and components (`decal`,
  `connect_loc`, `atom_mounted`, `edible`) and the signal tables of cables, pipes, windows and grilles (about 4 a cable). Worth a
  second look for lists that build an index but are only appended to; not measured further.
- **Expression-compiled accessors:** 30,000 `DynamicMethod`s, 14 MB. Left.

## MetaStation Tall, the playtest map

The playtests run `--map metastation_tall` (`MetaStation_Tall.as3dmap`, 255 x 255 x 2; level 2's baseturf is open space); plain
MetaStation stays for the automated tests. Same build and seed:

| | MetaStation | MetaStation Tall | Difference |
|---|---|---|---|
| server, station + CentCom + reserved level | 1,506 MB | 1,672 MB | +166 MB |
| server, the full boot (13 levels for Tall) | 3,400-3,540 MB | 3,653 MB (working set 4,107) | about +150-250 MB |
| client, private, in the round | 5,550 MB | 5,857 MB | +307 MB |
| client, GC heap (with its slack) | 2,150 MB | 2,570 MB | +420 MB |
| client, chunks built | 489 | 579 | +90 |

The second level is mostly plain space too: the station-only Tall boot has 218,451 `/turf/open/space/basic` against 168,629, plus
8,227 `/turf/open/openspace` over the station and the roof plating. So on the server it is one more level of untouched space
(form B covers it), about 5 % of the whole; on the client it is the second floor's walls, floors, roofs and things (+90 chunks) and
the GC's slack (item 1 trims the slack). The 4+ GB on both sides is still mostly the off-station levels and the per-object
overhead above, not the second station level.

## Stage 1 done (2026-12-12): quick fixes, measured on MetaStation Tall

The fixes: the client's runtimeconfig carries `System.GC.ConserveMemory` = 7 (the Debug and ExportRelease builds both write it);
the binder, `ModelDirRules.Overridden` and `ClientSeam.OwnInterface` ask the reflection API by name; `Dm.resource` returns one
`DmResource` per path; `Dm.text` of a literal template without arguments returns one string per literal (a space turf's name);
the atom's three mouse-pointer defaults share one box each. The frame probe's summary line ends with the memory
(`private_mb gc_heap_mb godot_static_mb video_mb`), so `tools/perf/walk.sh`'s summary.txt keeps it.

Same seed (5), port 7795, Release server, Debug client teleported to the centre for 75 s:

| | Before | After | Difference |
|---|---|---|---|
| server heap at boot | 3,653 MB | 3,393 MB | -260 MB |
| server working set at boot | 4,107 MB | 3,758 MB | -349 MB |
| client private | 5,857 MB | 5,545 MB | -312 MB |
| client GC heap | 2,568 MB | 1,909 MB | -659 MB |
| client frames p50 / p99 | 16.7 / 35.4 ms | 16.7 / 33.1 ms | the same |

The client's GC heap fell by the 660 MB measured on plain MetaStation, but its private bytes by only half that: the GC keeps part of
the freed segments committed. The rest of the client is native (stage 4).

## Stage 2 probe (2026-12-12): every empty space tile is touched at boot

A temporary probe (not committed) marked each plain space cell (`/turf/open/space` and `/basic`) the first time anything reached it
through `MapGrid.TurfAt` (locate, block, get_step), counted loops over `/area/space`'s contents and world loops that reach the turfs,
and counted the server's own reads (`MapView`) apart. MetaStation Tall, seed 5, the full boot:

- 733,516 empty space cells; all 733,516 touched before the first join, none left for the round.
- `SSmapping.build_area_turfs` (`block()` over each level, ~585,000 sampled; tg mapping.dm:775): tg puts every turf of a level into
  its area's `turfs_by_zlevel`, for a level of plain space the whole `Z_TURFS(z)` into the space area.
- The map reader (`_tgm_load`, ~104,000) and `build_area_turfs` after each loaded map (~156,000).
- `SSatoms.CreateAtoms` runs one `for (var/atom/A in world)` loop that initializes every turf, space included.
- The map reader takes `/area/space`'s contents 2,871 times (`build_coordinate`), the shuttles' takeoff 1,269 times (`change_area`).
- The replicator reads every cell for the joins' map (`RereadMap`, `BuildCells`, `CellState`, `LocomotionSeam`).

So form B as planned saves nothing: tg itself keeps a reference to every turf. To work it would need four engine deviations: the
atoms subsystem's world loop skipping (and later running) the default space turfs' `Initialize`; `/area/space`'s `turfs_by_zlevel`
and contents as lists that make their turfs when read; world loops that do not see unmade turfs; the replicator reading the marker
as plain space. About 50 tg reads of `turfs_by_zlevel` would each need checking. Gain at best about 733,000 x 1.8 KB = 1.3 GB.

The alternative is to make each turf cheaper instead of absent (stage 3): the rarely used fields in one side object and the four
lists made on first write take a space turf from about 1.8 KB to about 1 KB, about 0.6 GB on the space tiles alone, and the same
cut applies to every other atom; every object still exists, so no loop or list of tg's changes.

## Stage 3, first part (2026-12-12): rarely set vars in a side object

A field profile of the booted MetaStation Tall (one object in five of 1,181,300; 908,000 atoms, 845,000 of them turfs) found about
150 fields of `datum`, `atom`, `turf` and `turf_open` that hold one value on 99 % or more of their instances. Of those, the ones no
code passes by `ref` (71: 5 datum, 38 atom, 15 turf, 13 turf_open) became properties over one side object per level
(`Builtin/ColdVars.cs`, written by a one-off script; translation-rules.md 3.8 notes the exception). The ones passed by `ref`
(tg's lazy-list macros and `QDEL_NULL`: `cooldowns`, `ai_controller`, `reagents`, `atom_storage`, `update_on_z`, the HUD lists,
the footprint lists and others, about 35) stay fields, as do the engine's backing fields (`_icon`, `_loc`, `_maptext`, the
pixel offsets, ...) and the four lists of the atom (lazy lists, not approved).

| | Stage 1 | Now | Difference |
|---|---|---|---|
| server heap at boot | 3,393 MB | 3,059 MB | -334 MB |
| server working set at boot | 3,758 MB | 3,418 MB | -340 MB |

Left in this stage: the ref-passed rare vars (rewriting their call sites to `ref x.dm_atom_cold.name`, about 120 sites), and the
engine's rare backing fields behind their builtin properties; together about another 250-300 MB by the profile.

### Stage 3, second part: the rare vars passed by ref

27 more (5 datum, 15 atom, 4 turf, 3 turf_open) became properties too; the 104 places that pass one by
`ref` (tg's `LAZYADD`, `LAZYSET`, `QDEL_NULL`, `Dm.combine`, ...) now name the side object (`ref x.dm_atom_cold.cooldowns`),
which makes it there. Left as fields: `armor`, `wires`, `material_slots` and `text`, whose property accessors would clash with tg
procs of the same name (`get_armor`, `set_wires`, `get_material_slots`, a circuit component's `set_text`), and the four footprint
lists, which carry attributes.

| | First part | Second part | Difference |
|---|---|---|---|
| server heap at boot | 3,059 MB | 2,847 MB | -212 MB |

A `QDEL_NULL` or `LAZYREMOVE` through the side object makes it on an atom that had none (in `Destroy` mostly): short-lived garbage,
not held memory. Still left: the engine's rare backing fields (`_maptext*`, `_pixel_*`, `_render_*`, `_filters`, `_vis_holders`,
the turf's `dm_replaced_by`), about 90 MB by the profile, inside the builtin properties.

## Stage 4 (2026-12-12): what the client's native memory is

A walker of the client's address space (VirtualQueryEx from outside, the calls VMMap makes; not committed) over a Debug client in
a MetaStation Tall round, 5,261 MB private:

| Part | Committed | What it is |
|---|---|---|
| the .NET GC's reserved range | about 2,200 MB | the managed heap; the probe line's `gc_committed_mb` |
| Windows heap, main segment | about 600 MB | Godot's allocator (`godot_static_mb` 589) |
| Windows heap, 57 more segments of 16 MB (`FFEEFFEE`) | 866 MB | native allocations outside Godot's counter: the GPU driver, the .NET runtime, libraries |
| write-combined blocks of 32 and 64 MB (30 + 2, and 12 smaller) | 1,138 MB | GPU driver memory in system RAM (host-visible Vulkan memory) |
| thread stacks (104 threads) | 119 MB | |
| modules (exe, NVIDIA and AMD Vulkan drivers, CoreLib) | 766 MB, image, not private | the editor build is 175 MB of it |

Godot's own account: video memory 531-578 MB (`RenderingDevice` buffers 64 MB, textures 448 MB). Its per-object driver memory
report needs `--extra-gpu-memory-tracking`, with which this official editor build quit at start.

**The managed heap grows after the join.** One compacting collection when the loading screen ends took 146 ms and left a live
heap of 1,128 MB (committed 1,555 -> 1,426 MB); standing still for 75 s afterwards the heap was back at 2,411 MB (committed
2,467). The client runs `SustainedLowLatency`, so the GC never compacts and gen 2 grows with garbage made during play (likely
the chunk builds' large arrays on the LOH, which only a full GC frees). That garbage, about 1.3 GB, is the largest part that is
ours to fix without a freeze: find what allocates it (allocated bytes per frame-probe section) and pool or avoid it.

Not done: an exported build (release template) for comparison, and the driver's share of the uncounted heap segments.

### What makes the garbage after the join

The frame probe's summary now ends with the bytes allocated since the world was shown, per section. A Debug client standing at
the centre of MetaStation Tall for 75 s allocated 5,941 MB: 3,895 MB on the main thread, of which `map/RebuildTurfs` 2,532 MB,
`entities/AddPending` (spawning) 562 MB, `map/atlas.Flush` 281 MB; the other 2 GB on worker threads.

`RebuildTurfs` made 428 chunk rebuilds of only 40 chunks, and the top three were the same chunks on level 9, rebuilt 103, 72 and
56 times: the Anomaly Research space ruin (130,164 to 181,199 on level 9), whose turfs keep changing (its anomalies). A rebuild
remakes the whole 16 x 16 chunk (tile lists, a new `float[]` multimesh buffer per atlas page, the occluder), about 6 MB, however
few turfs changed and however far the chunk is from the player. Ways out, none of which adds a freeze: rebuild a chunk off the
player's level stack only when the player comes to it (it is not drawn meanwhile), reuse the buffers and lists of a chunk's
rebuild, and rebuild only the changed cells' instances.

Fixed: a dirty chunk off the levels in sight (`SetSight`'s level stack) waits in `_turfDeferred` and is made again when the
sight reaches its level, and the entity scan for shuttle engines runs only in a frame that rebuilds a chunk. Same 75 s run:

| | Before | After |
|---|---|---|
| allocated, whole process | 5,941 MB | 3,786 MB |
| allocated, main thread | 3,895 MB | 1,730 MB |
| `map/RebuildTurfs` | 2,532 MB | 361 MB |
| `map.Update` per frame | 2.60 ms | 2.09 ms |
| GC heap at the end | 2,370 MB | 2,343 MB |

The heap did not shrink: that garbage was collected anyway. What holds it at 2.3 GB (1.1 GB live after the join) is still open;
the worker threads allocate 2 GB in the 75 s (icon and model loads, `IconLibrary`'s background decodes), the next place to look.

## Stage 5: the hitches of fast travel

A scripted trip on MetaStation Tall (90 s: random walking and a teleport to the next level every 3 s through all 13 levels, twice) showed
the same memory and the same hitches with the client from before this work, so they were not a regression of it. The graphics card was
not the limit either (about 4 ms of GPU a frame, 630 MB of video memory): the frames over 40 ms were the main thread's.

| Cause | Time in the frames over 40 ms | Fix |
|---|---|---|
| The anomalies' seven animated wave filters (`apply_wibbly_filters`), recomposed on the CPU every frame (2.5 ms each); their combined state never repeats, so the cache missed | 5.2 s | `FilterPlayback.SteppedTick`: a thing's filter animation is evaluated ten times a second, each thing at its own phase |
| An anomaly's spawn composed every frame of its picture with the filters into the atlas before the scan handed it to the entity layer (30 to 60 ms each) | about 1 s | a picture whose filters animate goes to the entity layer at once (`BuildOwnInstances`) |
| The first visit of a level: its light grid made and filled whole (`LightLayer.LevelFor`, about 100 ms) | about 1 s | open |
| The interest's despawns, 300 a tick (18 ms) | small | `DespawnBudget` 100 |
| Shader pipelines, JIT, GC pauses | under 0.4 s | none needed (the slow-frame line now names them) |

Same trip after the fixes: frames over 40 ms 263 -> 77, time in them 17.3 -> 5.5 s, average FPS 46 -> 54, 95th and 99th percentile
47/92 -> 30/52 ms; the working set 4.7-5.2 -> 4.5-4.6 GB. D444 adds the draw distance and the object distance in chunks (the latter is
the server interest's far radius, protocol version 112).

Open: the node count grows from about 6,000 to 16,000 over the trip (what keeps them is not yet looked at), and a level's first light
grid.
