# The round's leftovers, the departments and the ghost roles (computer B, D433)

D433 orders the next work: (1) Dynamic, the random events and the round end's leftovers; (2) the departments behind the open
jobs and the ghost roles; (3) the antagonists (group 4); (4) everything else. This file plans (1) and (2). Each package adds its
result paragraph to section 6 when it lands. Survey of 2026-12-14, `campaign` at 2d37c8d5 (main merged in).

## 1. Where it starts

Checked against `docs/ai/specs/generated/types-index.tsv` (live/inert types, translated procs), `src/Core/Tg`, the registers and
`godot/scripts/Shared/Tgui/TguiWindows.cs` (413 windows registered).

### 1.1 Dynamic (`controllers/subsystem/dynamic/`)
- The subsystem, the tiers, the admin panel and tester are whole (not-translated.md 132). 51 ruleset types: 31 live, 20 inert
  (DV346: an inert ruleset weighs 0 and is never picked).
- **Portable now (2):** the midround Obsession (`from_living/obsesed`, `dynamic_ruleset_midround.dm:1250`: the obsessed
  antagonist and its brain trauma are live) and the roundstart Nations (`roundstart/nations`, `:511`: the separatist, its team and
  `create_separatist_nation` are live; left `/datum/job_department/assistant` and `/silicon`'s `generate_nation_name`,
  `departments.dm:68`, `:201`, and the separatist's info window `AntagInfoSeparatist`, not drawn).
- **The blob's (1):** Blob Infection (`from_living/blob`, `:1226`) waits for `/datum/antagonist/blob/infection`, blob plan B7.
- **Group 4's (17):** midround spiders, pirates and heavy pirates, blood worms, nightmare, space dragon, abductors, space ninja,
  revenant, paradox clone, voidwalker, fugitives, slaughter demon; roundstart blood worm, heretic, blood cult, spies. Each turns
  live with its antagonist's package (DV346).

### 1.2 The random events (`code/modules/events/`, 93 files)
- `/datum/round_event_control`: 114 types, 113 live (one outside `events/`, the bitrunning glitch, live). `/datum/round_event`:
  120, 118 live. SSevents runs with `ALLOW_RANDOM_EVENTS` on (ServerHost).
- **Portable now (1):** Dynamic Tweak (`events/dynamic_tweak.dm`, control and event): inert with no register row, a silent gap.
- The other inert one, `wizard/shuffle`'s empty base, is class C (section 311). The events' admin setups
  (`/datum/event_admin_setup`, 30 procs) are interface.md's B20 (group 2, waiting by D433).
- The hints are stale: the meteors are whole (`events/meteors/` 3 of 3 files and `modules/meteors/` 4 of 4 live), and so is the
  space dust.

### 1.3 The round end and the escape
- Whole: `declare_completion`, the reports (the antagonists' too, `roundend.cs:antag_report`), the station integrity, the
  commendations, the credits' roll, the achievements and their lines (B1), the station goals (94 of 94 procs), the station
  traits (137 of 138), the cinematics but Nar'Sie's (cult, group 4), the reboot and its countdown, the map vote (A9).
- **Portable now:**
  - The round-end song: `SSticker/Shutdown` (`ticker.dm:849`) plays a random file of tg's `config/reboot_themes/` (11 .ogg) at the
    `sound_midi` volume; `choose_round_end_song` (`:860`). interface.md's B21 keeps only the admin verb Set Round End Sound (`:786`).
  - The roundstart logout report to the admins (`display_roundstart_logout_report`, `ticker.dm:355`, on in tg's config:
    `ROUNDSTART_LOGOUT_REPORT_TIME_AVERAGE 6000`).
  - The reopened roundstart suicide roles (`reopen_roundstart_suicide_roles`, `:407`; off in tg's shipped config, with its
    optional command report).
  - The escape shuttle's hyperspace events: `/datum/shuttle_event` 29 types, 17 live, 12 inert (`shuttle_events/player_controlled.dm`,
    `humans.dm`, `projectile.dm`): the ghost-controlled carp, fire shark, alien queen with a Ripley, hitchhiker, greytide interns
    (armed too), nukie, and the fireballs; `announce_shuttle_events` (`mobile_port.dm:761`). DV238 skips them because they need a
    ghost poll; SSpolling is live now. They are ghost roles too (section 1.5).
- **Never (seams, class C):** the cross-server news report and `gather_newscaster` (`ticker.dm:680`, `roundend.dm:157`), the TGS
  round-end event (`roundend.dm:301`), the shuttle's database row (`emergency.dm:136`), the round-end feedback file, the credits'
  `contributors.dmi`, the nebula's parallax (3D space).

### 1.4 The departments behind the open jobs
With `OPEN_JOBS` (D278, on in the shipped config) every station job of tg opens with tg's slots; no station job is closed
(`ServerHost.ClosedOpenJobs` is empty; the cyborg late-joins by DV426); every `/datum/job` is live, the trait jobs too. The
department systems are translated: of `modules/` `cargo` 901 types (1 inert, the admin pod launcher), `research` 2,171,
`hydroponics` 441, `power` 396, `food_and_drinks` 2,666, `reagents` 2,244, `surgery` 615, `mining` 441, `atmospherics` 1,544
(4 inert), all live otherwise; every department tgui window of tg is registered (the 18 not are antagonists', admin debug or
minigames'). The silent gaps found (inert types with no register row):

| Department | Jobs | Left (tg site) | Package |
|---|---|---|---|
| Command | captain, HoP | the DNA vault's circuit board (`machine_circuitboards.dm:39`, cargo's engineering pack): the DNA vault goal cannot be built | B32 |
| Security | HoS, warden, officer, detective | gun crafting (`/obj/item/weaponcrafting` 15 types, `guncrafting.dm`): the receiver, stock and giant wrench's slapcraft, the cargo and black market gun kits | B31 |
| Engineering | CE, engineer, atmos tech | the bluespace scrubber and gas receiver (`bluespace_scrubber.dm`, techweb boards) | B32 |
| Medical | CMO, doctor, paramedic, chemist, coroner | the reflex hammer (`reflex_hammer.dm`, autolathe, medkits, belts); the paramedic's power crowbar (`crowbar.dm:311`, its labcoat, the fire axe cabinet) | B31 |
| Science | RD, scientist, roboticist, geneticist | the scientist's horrible tie (`scientist.dm:58-74`) | B31 |
| Service | cook, bartender, botanist, janitor, lawyer, curator, chaplain, clown, mime, psychologist | the dish drive (`dish_drive.dm`, techweb); the held bee (`inhand_holder.dm:139`); the janitor's Garbage Day revolver (`janitor.dm:48`); the second lawyer's purple suit (`lawyer.dm:47`) | B31, B32 |
| Supply | QM, cargo tech, miner, bitrunner | the sheetifier (`sheetifier.dm`, techweb); the turtle (`basic/turtle/`, cargo's livestock crate, 4 inert actions); the combat miner's goliath plates (`shaft_miner.dm:104`) | B31, B32 |
| Silicon | AI, cyborg | nothing (`silicon/` 528 of 528); the AI triumvirate is B21's | - |
| All | - | tg's job configuration (`datums/job_configs/`, 7 inert types; DV181 reads only the legacy `jobs.txt`): playtime, account and character age, human authority, positions from a host's `jobconfig.toml` (rust-g's TOML reader is live since Dynamic) | B33 |

Not seen by this survey: whether each job's tg work loop runs end to end in the 3D client. Gameplay tests cover most loops
(cargo, chemistry, hydroponics, surgery, genetics, xenobiology, ordnance, supermatter, the restaurant, the library...); none
covers the brig and the labor camp, the coroner's autopsy, the techweb's research loop, the janitor's or the lawyer's day: Q1.

### 1.5 The ghost roles
- Live: `mob_spawn.dm`, the spawners menu (`SpawnersMenu`), SSpolling and the poll alert, SSpai, the drone shells, the golems,
  the posibrain, the mining roles (LV6), the space roles, the bitrunning spawners, the corpse spawners. `/obj/effect/mob_spawn/ghost_role`:
  45 types live, 52 inert.
- **Portable now:** tg's unused roles (`unused_roles.dm`, `away_roles.dm`, placed on no map, an admin spawns them): the prisoner
  transport, the hotel staff and its security, the space bar patron, the exile, the living doctor, the skeleton, the zombie, the
  cow; `/datum/outfit/syndicate_empty`; the species corpses (`species_corpses.dm`: the cerulean skeleton of the chasm detritus and
  the exotic spawner, the cerulean) and the slime corpse (`nonhuman_corpses.dm`); the hyperspace ghost roles (1.3).
- **Group 4's:** the pirates (23), the fugitive hunters (13), the battlecruiser (3), the spiders (5, with the 5 egg clusters).
- **Elsewhere:** the Lavaland roles are live (LV1-5, D348); off-station's ruins keep their own (offstation.md).

### 1.6 Stale rows (for removal: the inventory is computer A's, parallel.md 3; the checklist rows B28 updates)
1. Inventory `not-translated s221` `experimental_cloning_record.dm:31, :66` and `s241` `experimental_cloner_scanner.dm:136`:
   the experimental cloner is live (off-station, `game/machinery/experimental_cloner/`).
2. Inventory `s241` `car.dm:27, golfcart.dm:207, golfcart_rear.dm:172`: the golf cart is live (LO18); the row keeps `car.dm:27`
   (the clown car, group 4).
3. Inventory `s82` and not-translated.md 82's first row "the antagonists' round-end data and report, the antagonist HUD for
   all": done (`roundend.cs`, syndicate A1 and A3).
4. PORT-CHECKLIST: 184 ("most of the job's work is not ported": rewrite to section 1.4's list), 185 (the playtime half is live:
   `job_exp.cs`, TrackedPlaytime), 266 (Fabricators, "Left: none", unticked), 123 (the wizard events are A1's, done).

Counts: (1) 18 items portable now (2 rulesets, 1 event, the round end's 3 pieces, the 12 hyperspace events), 18 rulesets
waiting elsewhere, 6 seams; (2) 13 silent gaps in 7 departments plus the job configuration, 12 spawners portable (9 roles, 3 corpses),
44 group 4's; 9 stale rows (4 inventory rows, 1 register row, 4 checklist rows).

## 2. Rules

- D86 reference first: tg's numbers, weights, probabilities and order; D29: what a package leaves gets a row; D142 and the sounds:
  the visuals and the sounds come with the mechanic (the round-end song, the dish drive's and sheetifier's sounds and states, the
  turtle's tree growth, the hyperspace spawns drifting past the shuttle).
- D332 is lifted by D359; D433: no tutorial work; the admin parts (the events' setups, Set Round End Sound, the gondola pod, the
  triumvirate) stay in interface.md's B20 and B21.
- **The client.** tg's tgui windows are tgui windows on our side: a window is a renderer in `godot/scripts/Shared/Tgui/Interfaces/`
  registered by its tg name in `TguiWindows.cs` (the separatist's `AntagInfoSeparatist` the same way). New machines and mobs get
  rows in `docs/ai/required-models.md`; items stay billboards and extruded sprites.
- **Onto the reworks**: the host's config folder over the clone's (`ServerHost.TgConfigFiles`); the generated `jobs.txt` of
  OPEN_JOBS stays the fallback (tg's own legacy mode); the sounds come from the clone through the sound converter, as tg's other
  sounds do (the repository ships none).
- Tests: core with the package's seeds; a server gameplay test where a player meets the mechanic. `helper-rules.md` binds every
  helper (one part per helper, a handoff, the regen diffs).

## 3. Packages (in order)

| Id | What | Size | Parallel with |
|---|---|---|---|
| B28 | Dynamic: Obsession, Nations and the Dynamic Tweak; the stale rows (done) | 1 d | B29, B31 |
| B29 | The escape shuttle's hyperspace events and their ghost roles (done) | 1 d | B28, B31, B34 |
| B30 | The round end: the song, the logout report, the suicide roles (done) | 0.5 d | B31, B32, B34 |
| B31 | The departments' tools: gun crafting, the reflex hammer, the paramedic's crowbar, the held bee, the jobs' outfits (done) | 1 d | B28, B29, B30 |
| B32 | The departments' machines: dish drive, sheetifier, bluespace scrubber, the DNA vault's board; the turtle (done) | 1.5 d | B30, B34 |
| B33 | tg's job configuration (`jobconfig.toml`) (done) | 0.5 d | B31, B32, B34 |
| B34 | The ghost roles left: the unused roles and the corpses (done) | 0.5 d | B29, B30, B32, B33 |
| B35-B38 | The department shifts (Q1: (b), D445; B35, B36, B37, B38 done) | 1-1.5 d each | each other |

About 6 days, 11 with B35-B38. B30 and B33 both add files to the host's config list (`ServerHost.cs`): not at the same time.
B28 to B34 need no owner answer.

**B28. Dynamic.** `dynamic_ruleset_midround.dm:1250-1276` (Obsession: the brain check, the antag check that lets other
antagonists in, the trauma, the ghosts' notice); `dynamic_ruleset_roundstart.dm:511-536` (Nations: no midrounds or latejoins, the
seven departments' nations, `GLOB.round_default_lawset` to the United Nations lawset) with `departments.dm:62-70`, `:194-205`;
the separatist's `AntagInfoSeparatist.tsx` as a tgui renderer; `events/dynamic_tweak.dm` whole. DV346 narrowed. Closes
not-translated.md 132's two rulesets, PORT-CHECKLIST 110-113, 123 and the stale rows of 1.6 (the checklist's; the inventory's
through computer A). Tests: core (Obsession picks a living crewman with a brain and gives the trauma; Nations' seven teams, the
UN lawset and the zeroed ruleset counts; the tweak's added rulesets with a fixed seed, never past the point of no return);
gameplay (an admin executes Nations from the Dynamic panel: a joined engineer gets the separatist datum and the window opens).
Visuals: the obsessed's and separatists' HUD icons and preference pictures. Status: done.

**B29. The hyperspace events.** `shuttle_events/player_controlled.dm`, `humans.dm`, `projectile.dm` whole,
`mobile_port.dm:761` `announce_shuttle_events`; DV238 retired (`emergency.cs:396-420`). Closes the 12 inert shuttle event types.
Tests: core (each event's spawn list with a fixed seed; the carp event's weighted list; a declined poll deletes the mob); gameplay
(the shuttle leaves, a ghost accepts the hitchhiker's poll and stands in hyperspace beside the shuttle). Visuals and sounds: the
spawns drift past as the live events' do; the fireball's sprite and sound.

**B30. The round end.** `ticker.dm:849-866` (`Shutdown`'s song, `choose_round_end_song`) with tg's `config/reboot_themes/` read
from the clone's config (the sound converter copies its .ogg as it copies `sound/`), `ticker.dm:296-302`, `:355-405`
(the logout report and its two config entries), `:407` with the four `reopen_roundstart_suicide_roles` entries. The class C
rows of 1.3 written. Tests: core (the song from the folder, none without it; the report lists a roundstart disconnect; a
roundstart suicide reopens its slot with the config on); gameplay (the round ends and every client gets the song at its MIDI
volume).

**B31. The departments' tools.** `datums/components/crafting/guncrafting.dm` whole (the receiver, stock and giant wrench's
slapcraft, the gun kits), `reflex_hammer.dm`, `crowbar.dm:311` (`sound_the_alarms`: the medical and security radio alerts of a forced door), `inhand_holder.dm:139-150`, the
outfits' `pre_equip` and `post_equip` (`janitor.dm:48-58`, `lawyer.dm:47-62`, `scientist.dm:56-78`, `shaft_miner.dm:104-112`,
with `check_holidays(GARBAGEDAY)` on the real date, D332). Tests: core (an improvised shotgun crafted from its parts; the second
lawyer joins purple; Garbage Day's revolver; the scientist's tie with a fixed seed); gameplay (a doctor taps a patient's knee with
the hammer; an officer slapcrafts a receiver onto a stock). Visuals: the parts' and the hammer's sprites.

**B32. The departments' machines.** `game/machinery/dish_drive.dm` and its board's `examine`, `attack_self`, `click_alt`
(`machine_circuitboards.dm:1297-1310`); `game/machinery/sheetifier.dm`; `atmospherics/machinery/portable/bluespace_scrubber.dm`
whole; the DNA vault's board (`machine_circuitboards.dm:39`); `basic/turtle/` whole (the turtle, its tree abilities, the
livestock crate's). Tests: core (the dish drive pulls dirty dishes and beams them to the disposal; the sheetifier makes meat and
plastic sheets; the scrubber's gas reaches the linked receiver; the vault's board builds with its requirements; the turtle's tree
heals, harms or mutates by kind); gameplay (an atmos tech links a scrubber to a receiver with a multitool and gas moves; a cook's
dish drive empties a table). Visuals: tg's icon states and overlays; rows in `required-models.md` (the four machines, the
turtle).

**B33. The job configuration.** `datums/job_configs/` whole (7 types), `configuration/entries/jobs.dm:11-36` (the TOML path of
`load_jobs_from_config`, `validate_job_config`), `jobconfig.toml` added to the host's config files; without a host's file the
generated `jobs.txt` keeps tg's legacy mode as now. DV181 retired; PORT-CHECKLIST 185. Tests: core (a TOML's positions, playtime
and human authority reach the job datums; the legacy file still wins when only it exists); gameplay (a host's file closes a job:
the late join menu does not offer it).

**B34. The ghost roles left.** `mob_spawn/ghost_roles/unused_roles.dm` and `away_roles.dm` (the 9 spawners and their `special`,
`Destroy`, `attack_hand`, `/datum/outfit/syndicate_empty`), `corpses/species_corpses.dm:10-30`, `corpses/nonhuman_corpses.dm:1-15`.
Tests: core (each spawner makes its mob with its outfit and its `special`; the corpses' features and organs); gameplay (an admin
spawns the exile's spawner and a ghost takes it from the spawners menu). Visuals: the spawners' sprites, the cerulean skeleton's
fish tail. Status: done.

**B35-B38. The department shifts** (Q1 answered (b), D445): B35 Security and Command, B36 Medical and Science, B37 Engineering and
Supply, B38 Service and Silicon. Per job of the departments, one server gameplay test that plays the job's tg work loop on
MetaStation (the brig's timer, records and labor camp; the autopsy; the techweb's research; the janitor's cart; the lawyer's
and curator's tools...), each fix small enough is made in the package, a larger one gets a row; PORT-CHECKLIST section 5's rows
rewritten to what the shift shows.

## 4. Questions for the owner

1. **Q1. What "the departments behind the open jobs" means now.** Answered (b), D445 (2026-12-15). The survey (1.4) finds the departments' tg code translated but
   for 13 small pieces and the job configuration (B31-B33). (a) Only those packages, and the checklist's departments row closes
   with them; (b) also the department shifts B35-B38: a gameplay test of every job's work loop on a real server, fixing what
   breaks; (c) as (b), and the departments' machines still drawn as stand-ins get their 3D models first (an art task of the models
   backlog, not a port). Recommended: (b). It is the only way to see what a player of each job still misses in the 3D client,
   and the tests stay as regression checks; models stay the artists' backlog.

## 5. What stays elsewhere

Group 4: the 17 antagonist rulesets, the pirates', fugitive hunters', battlecruiser's and spiders' ghost roles, Nar'Sie's
cinematic, the clown car, the dual-tube shotguns (the hunters' and the spy uplink's). The blob plan's B7: Blob Infection. Group 2
(interface.md): the events' admin setups (B20), Set Round End Sound, the gondola pod, the AI triumvirate (B21), the ban panel's
department procs (`departments.dm:48`, `:57`, `:108`, B15). LV1-5 (D348): Lavaland's roles. Class C: the seams of 1.3.

### Number ranges (computer B)

| Package | Deviations | Seeds | not-translated.md |
|---|---|---|---|
| B28 | DV1368-DV1372 | 19250-19259 | 374 |
| B29 | DV1373-DV1377 | 19270-19289 | 375 |
| B30 | DV1378-DV1381 | 19290-19299 | 376 |
| B31 | DV1382-DV1386 | 19300-19319 | 377 |
| B32 | DV1387-DV1391 | 19320-19339 | 378 |
| B33 | DV1392-DV1395 | 19340-19349 | 379 |
| B34 | DV1396-DV1399 | 19350-19369 | 380 |
| B35-B38 | DV1400-DV1429 (8, 8, 7, 7) | 19370-19449 (20 each) | 381-384 |

Decisions: D434-D439, then D445 on (D440-D444 are taken on main). Seeds 19260-19266 are B14's, so B28's stop at 19259.
These numbers were interface.md's reservations for its waiting packages B15-B26 (DV1370-DV1429, sections 374-385, seeds
19280-19519): they resume (D446) with new ones above every range, DV1500-DV1599, sections 410-449 and seeds 20000-20999
(`parallel.md` section 2).

## 6. Results

(one paragraph per package as it lands)

**B28 (done).** Obsession (midround, from the living), Nations (roundstart, weight 0: an admin queues it from the Dynamic panel or
a host's config forces it) and the hidden Dynamic Tweak event are live, with the assistants' and the silicons' nation names and the
separatist's AntagInfoSeparatist window; DV346 no longer covers the two rulesets. tg's SSjob holds no assistants' department (their
job falls under the undefined one), so tg's `create_separatist_nation` runtimes when it picks the assistants; the port makes their
nation from the assistant job (DV1368). Tests: core DynamicObsessionNationsTests (5), server AntagInfoSeparatistWindowTests (1) and the
MetaStation gameplay test NationsGameplayTests (the host queues Nations in the lobby and starts as a separatist engineer; Bob, an
assistant, stays out until an assistants' nation is made). The checklist's stale rows (1.6 item 4) are updated; the inventory's
(items 1-3) wait for computer A. not-translated.md 374.

**B29 (done).** `shuttle_events/player_controlled.dm`, `humans.dm` and `projectile.dm` are translated whole
(`modules/shuttle/shuttle_events/player_controlled.cs`): the ghost-polled carp, queen, hitchhiker, greytide, interns and nuclear
operative events and the fireball burst, with `announce_shuttle_events` (`mobile_port.dm:761`) and its 20-second timer in
`emergency.cs`. The base `/datum/outfit/deathmatch_loadout/pre_equip` came with the nukie event's outfit and turned about 56
deathmatch loadouts live. DV238 is retired (every event rolls with tg's odds); DV1037's admin menu also skips the events whose
spawns are inert (the fire shark, not-translated 375, D333). tg kept: `player_controlled.dm:24`'s precedence deletes the mob with
no ghost even for `spawn_anyway_if_no_player`. Tests: `ShuttleHyperspaceEventTests` (core, 8, seeds 19270-19276) and
`ShuttleEventTests`' hitchhiker flight on MetaStation (server, seed 19277: a ghost signs up to the poll and lands in hyperspace
beside the flying shuttle, in the hitchhiker's gear).

**B30 (done).** `ticker.dm`'s `Shutdown` and `choose_round_end_song` (the song of `config/reboot_themes/` at each player's
`sound_midi` volume; the host writes the clone's song names into the world's config folder, `TgStrings.MountRebootThemes`, DV1379; the
sound tool copies and indexes the 11 songs at their tg path; the client carries a song still playing over the between-rounds screen,
DV1378), PostSetup's logout report timer with `GLOB.logout_timer_set` and `display_roundstart_logout_report`, and
`reopen_roundstart_suicide_roles` with its command report (off as tg ships it; the server's four `REOPEN_ROUNDSTART_SUICIDE_ROLES` keys pass
through). Class C rows and the inactivity gap: not-translated.md 376. Tests: `RoundEndSongAndReportTests` (core),
`RoundEndSongGameplayTests` (server).

**B31 (done).** `datums/components/crafting/guncrafting.dm` is translated whole (`guncrafting.cs`: the receiver, the stock and
the giant wrench carry their slapcraft recipes; the 15 weaponcrafting types and the gun kits are live), with `reflex_hammer.dm`
(the knee tap through the kneejerk element, the suicide), the jaws' forced-door alerts (`crowbar.dm:236`, `:311`: the paramedic's
on security and medical), the destructible holder (`inhand_holder.dm:139-150`) and the outfits' extras (`janitor.dm:48` with
Garbage Day on the real date, `lawyer.dm:47`, `scientist.dm:56`, `shaft_miner.dm:104`). The announcement system now makes the 15
entries that were generated-only (DV25: `init_subtypes` skipped them, so their departments' announcements were dropped), each
declared next to its sender. tg kept: deleting the held mob qdels its holder twice (`inhand_holder.dm`'s runtime). The pipegun stays
a learned recipe, so the gameplay slapcraft is the smoothbore disabler (a pipe onto the stock). No deviations. Tests:
`DepartmentToolsTests` (core, 10, seeds 19300-19305, 19310-19313) and `DepartmentToolsGameplayTests` (server, 2, seeds 19306-19307:
a doctor taps a seated patient's knee; an officer slapcrafts a smoothbore disabler). Not-translated section 377 is closed.

**B32 (done).** `game/machinery/dish_drive.dm` (with its board's switches, `machine_circuitboards.dm:1297-1310`),
`game/machinery/sheetifier.dm`, `atmospherics/machinery/portable/bluespace_scrubber.dm` (the scrubber and the gas receiver, linked
with a multitool) and the DNA vault's board (`machine_circuitboards.dm:39`) are live, with their states, overlays, flicks and
sounds; and `basic/turtle/` whole: the turtle grows the tree of the nutrient it drank most (a plant healer, a pest killer or a
plant mutator), each tree's ability pulses six times over the trays (and the pest killer's over the rats and roaches) within five
tiles, and its compiled behaviour tree runs (headbutts, sniffs the trays, eats seeds and spits out their fruit, uses its tree).
Cargo's turtle crate, the jungle biome's spawner and the fishing source now make a live turtle. tg's sheetifier presses meat and
hauntium (meat and photos) into sheets, not plastic as the plan said. tg kept: a non-nutrient reagent grows the tree on a null path,
and the warp field stays in the turtle's `vis_contents` at alpha 0 after each use. No deviations. Tests: `DepartmentMachineTests`
(core, 5, seeds 19320-19324), `TurtleTests` (core, 6, seeds 19330-19335) and `DepartmentMachinesGameplayTests` (server, 2, seeds
19336-19337: an atmospheric technician links a scrubber to a receiver with his multitool and the plasma moves; a cook's dish
drive beams the plates off the table, sends the shard into the disposal bin and hands a plate back). Not-translated section 378
is closed.

**B34 (done).** `mob_spawn/ghost_roles/unused_roles.dm` and `away_roles.dm` are translated whole: the prisoner transport, the hotel
staff and its security, the space bar patron, the exile, the living doctor, the bare cow spawner, the skeletal and undead guardians
(`stationstuck`) and `/datum/outfit/syndicate_empty` (which turned the battlecruiser's three outfits live; their spawners stay group
4's). With them the corpses of `species_corpses.dm:9-31` (the cerulean skeleton of the chasm detritus, the cerulean) and
`nonhuman_corpses.dm:4-13` (the dead slime). tg kept: the exile's "king or queen" reads the spawner's gender, the bare cow spawner
sets its own gender, a patron who closes the cryosleep alert is deleted too. No deviations; the spawners are tg's sleeper and
remains sprites, the syndicate sleeper keeps its model, so no new models. Tests: `UnusedGhostRolesTests` (core, 11, seeds
19350-19360) and `UnusedGhostRolesGameplayTests` (server, seed 19361: an admin's spawned timeless prison taken from the spawners menu
by a ghost). not-translated.md 380.

**B33 (done).** `datums/job_configs/` is translated whole (the seven config types are live), with the TOML path of
`load_jobs_from_config` (`entries/jobs.dm:12-34`) and `validate_job_config`'s TOML check (`configuration.dm:557-562`), read through
rust-g's TOML reader (live since Dynamic). The server copies a host's own `config/jobconfig.toml` into the world's config folder
(`ServerHost.TgConfigFiles`; the repository ships none), so with the lobby's `LOAD_JOBS_FROM_TXT` it replaces the generated `jobs.txt`
as in tg, and without it the generated file stays tg's legacy mode. DV181 is retired; its legacy half (a job `jobs.txt` does not list
keeps its slots) is DV1392. The admin verb Generate Job Configuration (`generate_config` to `export_toml`) waits for a file download
to the client (not-translated.md 379); docs/hosting.md tells a host to copy tg's commented file. Tests: `JobConfigTests` (core, 5,
seeds 19340-19343) and `JobConfigGameplayTests` (server, 1, seed 19344: a host's file closes the medical doctor; Bob's late join menu
shows it filled and refuses it, the cook stays open).

**B35 (done).** The security and command shifts are played on MetaStation by players who late-join as the job (the lobby and the
open jobs), by clicks and the jobs' tgui windows, with an assistant as the suspect or the crewman. `SecurityShiftGameplayTests`
(server, 4, seeds 19370-19371, 19374-19375): the officer flashes and cuffs the suspect with the outfit's pocket flash and cuffs,
pulls him into Cell 1 and starts its brig timer (the windoor shuts, the locker locks, the flasher fires; the door opens and the radio
reports it when the time runs out); the warden files a crime on the records console (the wanted mark on the sechud) and sends the
prisoner to the labour camp's beacon from the gulag teleporter (prisoner jumpsuit, his things in the reclaimer, record
Incarcerated); the head of security's citation is paid at the warrant console (the crewman's account to the security budget) and his
wanted poster prints, on the tile in front of the records console by the port's machine output rule (DV1030); the detective scans a
crowbar the suspect handled, the scanner's window shows the print on his record, and the crowbar goes into an evidence bag.
`CommandShiftGameplayTests` (server, 3, seeds 19378-19380): the captain's priority announcement from the bridge's communications
console reaches the crew and his ID, taken in hand, swipes the alert to blue; the head of personnel logs in at the identification
console with his own ID and grants the crewman EVA access, and the EVA door that refused him opens; a Bridge Assistant trait planned
for the next round (the future traits file over a reboot, as the station traits panel plans it, so no test hook in the host) puts
its coffeemaker on a bridge table, and the player who signs up for it starts on a bridge chair in his outfit with the axe trauma
(after tg's three-second roundstart hold, `ticker.dm:584-597`) and logs in at the console without the captain's announcement.
`HeadsGameplayTests` (the spare ID safe, the acting captain) and `IdConsoleGameplayTests` already covered the rest of command. No game
code needed a fix and no deviation was found; PORT-CHECKLIST section 5.6 and 5.7 hold the shifts' rows. Nothing is left, so
not-translated.md has no section 381.

**B36 (done).** The medical and science shifts are played on MetaStation by players who late-join as the job (the lobby and the open
jobs), by clicks, drags and the jobs' tgui windows, with an assistant (Bob) as the patient or the subject. No code needed fixing.
`MedicalShiftGameplayTests` (server, 5, seeds 19390-19394): the doctor scans the bruised Bob with the analyzer from his surgery kit and
sutures his chest; the paramedic finds him on the crew monitor from his belt, unfolds the roller bed from his backpack, buckles him on
it, and drags him onto a stasis bed; the chemist mixes helbital at the dispenser, presses a pill at the ChemMaster and feeds it to him;
the chief medical officer opens his locker with his ID for the hypospray, finds Bob with the crew pinpointer (tgui list input) and
injects omnizine; the coroner drags a body onto the morgue's table, strips the jumpsuit (tg's incision is blocked by clothes), cuts and
retracts with the autopsy tray's tools and autopsies with the scanner (the report in his hand). `ScienceShiftGameplayTests` (server, 4,
seeds 19395-19398): the geneticist drags Bob into the DNA scanner, solves one of his genes at the console's sequencer (the mutation
comes out) and prints its activator; the research director researches a node at his office's R&D console once the server's point a
second pays for it (the console says so); the scientist feeds an anomaly core to the destructive analyzer for its 200 points (tg's
one item in `techweb_point_items`); the roboticist loads iron into the robotics lab's exosuit fabricator, prints an endoskeleton and a
left cyborg arm (beside the fabricator by the port's machine output rule, DV1030) and fits the arm. Notes: tg's pill stays inside the
eater while it dissolves; the autopsy tray is wheeled to the table by a move (its own click hands out a random tool, tg's attack_hand).

**B37 (done).** The engineering and supply shifts are played on MetaStation by players who late-join as the job (the lobby and
the open jobs), by clicks, drags, tg's radial and the jobs' tgui windows, with an assistant (Bob) for the request. No game code needed
fixing. `EngineeringShiftGameplayTests` (server, 3, seeds 19410-19412): the station engineer turns the engine's welded emitters on by
hand and locks the last with his ID, the crystal gains energy, and he switches an Engineering SMES's input on and maxes its input and
output in its window; the atmospheric technician unlocks the distro's air alarm with his ID (it opens, tg's `togglelock`), sets it to
refill, maxes the Air to Distro pump in its window (the distro's pressure rises) and reads the pump with the analyzer from his pocket;
the chief engineer logs in at his office's APC control console with his ID, switches the office's lights off and back on, and lays
plating, then a wall, on the space by an airless hull tile with the RCD from his backpack. `SupplyShiftGameplayTests` (server, 4, seeds
19413-19416): the cargo technician orders a pack at the supply console (the cargo budget pays), calls the shuttle from CentCom and
prices the crate it brings (its manifest names the order) with the universal scanner from his hand; Bob requests a pack at a request
console, answering tg's reason input and choosing the cargo budget, and the quartermaster finds the request in his console's list,
approves it and calls the shuttle, which brings the crate; the shaft miner redeems his voucher at the mining console (the resonator
kit from tg's radial, dropped by the console), opens the ore redemption machine's west windoor with his access (Meta's machine stands
in the wall between two), pours his ore bag in with a right click, claims the points to his ID in the machine's window and buys the
cheapest crate-worthy item at the mining console for the next shuttle; the bitrunner loads the gondola asteroid at the quantum console
and drags himself onto a netpod, which closes and wakes him as the domain's avatar. Notes: the jobs' handhelds (the scanner, the QM's
clipboard) are in the active hand at the late join, so the players swap to the empty hand before a console; the miner's ore is put in
his bag by the test (the walk to the asteroid is `MiningTripGameplayTests`' and `MiningGearGameplayTests`').

**B38 (done).** The service and silicon shifts are played on MetaStation by players who late-join as the job (the lobby and the
open jobs), by clicks, tgui acts, radials and the HUD, with an assistant (Bob) as the customer. No code needed fixing.
`ServiceShiftGameplayTests` (server, 10, seeds 19430-19439): the bartender buys a glass at the booze-o-mat and mixes a screwdriver at
the booze and soda dispensers (tg's 1:2 recipe), and Bob drinks it; the cook takes a monkey slab from the meat fridge, grills a steak
on the griddle and takes it off with a serving tray's right click, and Bob eats it; the botanist plants wheat, reads it with the
plant analyzer from his suit storage, harvests it and makes seeds at the seed extractor; the janitor fills his bucket at the sink,
pours it into the cart, wets the mop at the cart and mops a blood decal, and Bob slips on the wet floor; the chaplain heals Bob with
his bible and cremates a body from the chapel's button; the curator prints a bible at the library console and checks it out to Bob
with the scanner; the lawyer pins his badge to his suit and slams the courtroom's table ("Objection!!"); the clown eats his banana and
Bob slips on the peel; the mime learns the invisible wall from his guide and conjures one Bob cannot pass; the psychologist
force-feeds Bob a happiness pill. `SiliconShiftGameplayTests` (server, 2, seeds 19440-19441): the AI (the round-start AI landmark's
late-join core) moves its eye to a door Bob's ID refuses, sees it clear of the camera static on its client, opens tg's airlock window
by a click and opens the door, and Bob walks through; the cyborg picks the medical model and its skin from the module button's two
radials, takes the health analyzer from the module storage, selects its HUD slot and scans the hurt Bob. The head of personnel's ID
console is the command shift's (B35). Left: a thing in a world object's `vis_contents` (the steak on a griddle, the food on a plate)
is no click target of its own, which needs a protocol version (not-translated.md 384). No deviations.
