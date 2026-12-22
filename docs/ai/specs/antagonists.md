# The antagonists: group 4's plan (computer A)

D358's group 4 is everything else with the antagonists last; D433 puts the antagonists third, after the round's leftovers and
the departments (computer B's B28-B38, `round-departments.md`). Group 4 has 204 items in `leftovers-inventory.tsv` (class B,
owner column `4:`), nearly all of them callers of an antagonist not ported yet. Since 2026-12-11 the antagonists are computer
A's (`b-handoff.md`). This file is the plan: one antagonist a package, a big one in parts of about a helper-day each. Each
package adds its result paragraph to section 9 when it lands.

## 1. Where it starts (survey of 2026-12-15, `campaign` at ca19bb9a)

Checked against `types-index.tsv` (live and inert types), `src/Core/Tg/modules/antagonists/`, PORT-CHECKLIST section 3 and
13, the inventory and the Dynamic rulesets (`dynamic_ruleset_*.dm`; an inert ruleset weighs 0, DV346).

**Done** (datum, powers, window, ruleset live): traitor, changeling, blood brothers, malf AI, revolution, nuclear and clown
operatives, nations, obsessed, xenomorphs, the morph (A10), the wizard (on main; its 5 leftovers are below), the minor datums
(sentient creature, syndicate monkey, venus human trap, pyroclastic slime, survivalist, valentines, magic servant, recovered
crew, the glitch, ash walkers, ERT). PORT-CHECKLIST's wizard row is unticked three times over though its windows are drawn.

**Partly ported** (a few pieces live, the antagonist itself inert):

| Antagonist | tg lines (antag dir + mobs) | Ours | Inert types | Enters the round (tg weight, min pop) |
|---|---|---|---|---|
| Heretic | 20,611 + 1,200 | 315 (influences, sacrifice buff) | ~390 | roundstart (3, 30) |
| Blood cult | 5,501 + 773 | 348 (pylon, structures, armour) | ~160 | roundstart (0/1/3/3, 30, high impact) |
| Abductors | 3,193 | 96 (pad, ice abductor) | ~120 | midround ghosts (5, 20) |
| Pirates | 1,485 | 345 (shuttle equipment, part) | 61 | midround (3, 15), heavy (3, 25) |
| Revenant | 361 + 1,405 | 286 (blight, haunted items) | 23 | midround ghosts (5, 10) |
| Nightmare | 354 | 360 (organs, equipment, species) | 4 | midround ghosts (5, 15) |
| Slaughter and laughter demons | in wizard/ | mobs and blood crawl live | 4 | midround ghosts (weight 0), the wizard's bottle |
| Fugitives and hunters | 1,021 | 76 (hunter gear, part) | 43 | midround ghosts (3, 20), hunters as ghost roles |
| Giant spiders | 57 + 1,857 | 76 spider types live | 57 | midround (0/0/1/2, 30), egg ghost roles |
| Blob | 2,747 | blob.md B1-B7 | 26 | live (the victory's area recolour is a gap row, Q8) |

**Not ported at all**: space ninja (393 + `modules_ninja.dm` 1,020, inert 19; midround ghosts 0/0/1/2, 30), spies (1,410,
inert 28; roundstart 0/1/3/3, 10), space dragon (661 + 447, inert 14; midround ghosts 0/3/5/5, 30), voidwalker and sunwalker
(1,121 + 105, inert 27; midround ghosts 5, 40; the sunwalker admin-only), blood worms (2,703, inert 50; roundstart 1, 10 and
midround ghosts 2, 20), paradox clone (85, inert 3; midround ghosts 5, 10), the Starfury battlecruiser (64 + 4 shuttle maps,
inert 8; summoned by the nukies' card at the communications console), highlander (104, inert 5; admin Secrets).

**Maps**: `ninja_den`, `nukie_base` and `wizard_den` are converted; not converted: `abductor_ships.dmm`,
`heretic_sacrifice.dmm`, `voidwalker_void.dmm` (lazy templates), the 9 pirate shuttles, the 5 hunter shuttles, the 4 Starfury
maps.

**Windows not drawn** (PORT-CHECKLIST 13): AbductorConsole, GlandDispenser, ProbingConsole, AntagInfoBloodWorm,
AntagInfoDemon, AntagInfoHeretic, AntagInfoNightmare, AntagInfoNinja, AntagInfoSpy, SpyUplink, AntagInfoVoidwalker,
AntagInfoSunwalker, CargoHoldTerminal (the stale Spellbook, AntagInfoWizard and ApprenticeContract rows are ticked by A14).

**Assets**: tg's sounds are all converted (`tools/Anomaly.Tools.Sounds`: `sound/music/antag/` greetings, `effects/magic/`,
the cult's and heretic's stingers) and every `.dmi` is in `godot/assets/tg`; a package plays and draws tg's own paths. Models:
`required-models.md` has the soulstones, shades, the cult altar and the rune circles; every other antagonist creature,
structure and big item gets its row from its package (the client draws tg's sprite meanwhile).

## 2. Rules

- As group 3's (`character-round.md` section 2): tg first (D86), the mechanic with its visuals, sounds and windows (D142), no
  silent narrowing (D29), core tests with the package's seeds, a Meta gameplay test on a real server where a player meets it,
  a scripted real-client run for the shots (`--dev-after`, `--screenshot-after`; never clicking through the client), the
  registers (not-translated.md, live-partial.txt, the inventory rows matched by their whole site text, PORT-CHECKLIST rows
  and section 13 windows), a CHANGELOG line, one squashed commit through the train and the gate. `helper-rules.md` binds.
- **The ruleset goes live with its antagonist**: each package makes its Dynamic ruleset live with tg's weight and min pop
  (DV346 stops covering it) and adds a gameplay test that forces it from the Dynamic panel (as B28's Nations test).
- **Inside a big antagonist**: a part that lands before the rest keeps the unported pieces out of the player's choices under a
  temporary DV the last part retires (as blob B1 did with the strains); the ruleset goes live only with the part that makes the
  antagonist playable end to end.
- **Shared files in the group**: `dynamic_ruleset_roundstart.cs`, `_midround.cs`, `TguiWindows.cs`, the uplink lists, the
  preferences' antagonist list. Two helpers at once (the limit) take packages that share none of an antagonist's own files;
  the ruleset files merge by hand in the train.
- **Computer B's department shifts** (B35-B38, D445) edit department files while they run. A package whose sites sit in
  them (section 5) adds procs only, pulls `campaign` before it starts, and where section 5 says so waits for the shift.
- **The pipeline (the owner, 2026-12-15)**: one gate per train of 2-3 packages; the package helper writes and runs its shot
  script before it reports (2-3 key shots: one per new window, one per main effect; `CASTER=Living` where one client casts and
  another sees); one fresh reviewer per train judges all its shots in one pass, and small misses are noted, not reshot;
  cosmetic findings go on the list in section 9 for one fix helper at the end of the group. A13 goes last in the group, after
  computer B's department shifts, so it holds up no other package. Shots stay for every package (D142).

## 3. Packages (in order)

D433: player content first; the antagonists a normal round meets before the rare and admin-only ones; dependencies first.

| Id | Antagonist | Parts | Items | Size | Status |
|---|---|---|---|---|---|
| A13 | The traitor's leftovers: steal targets, clown car, detomatix; the group's row sweep | 1 | 18 | 1 d | done (the cars with the clown car and the speedwagon, the hull weakpoints, the chameleon stamp, the sweep) |
| A14 | Nightmare, paradox clone, slaughter and laughter demons, the wizard's last rows | 2 | 10 | 1.5 d | done (two parts: the nightmare and the paradox clone; the demons and the wizard's last rows) |
| A15 | Revenant | 1 | 6 | 1.5 d | done (branch a15, 3 parts) |
| A16 | Spies | 1 | 3 | 1.5 d | done |
| A17 | Heretic | 6 (a-f) | 35 | 11 d | done (part a done: the core; b1 done: the sacrifice; b2 done: tier one and tier two side knowledge with the curses; b3 done (part 1: the rune carver, the armour, the Mask of Madness, the forced combat; part 2: the Shattered Ritual and the ghoul, the Mansus backdoor; part 3: tier four, Space Phase, the Crimson Cleaver, the Lionhunter's Rifle); c1 done: the Path of Ash; c2 done: the Path of Void and the roundstart ruleset live; d1 done: the Path of Rust; d2 done: the Path of Flesh; e1 done: the Path of Blades; e2 done: the Path of Cosmos; f1 done: the Path of Knock; f2 done: the Path of Moon, so every path is in) |
| A18 | Blood cult | 3 (a-c) | 30 | 5 d | done (the team, every rune, blood magic, the comms, the dagger and the roundstart ruleset; the cult's gear, structures, soulstone, constructs and the rusted harvester; the Nar'Sie summoning with its cinematics, the haunted blade, the pets and the bible's exorcism) |
| A19 | Abductors | 2 (a-b) | 11 | 3 d | done (a: the team, the ship, the consoles, the gear, the abductees and the ruleset; b: the 16 glands, the dispenser, the recall implant, the posters and the alien fittings) |
| A20 | The blob's finish (blob.md B4-B7) | 4 (a-d) | 11 | 6 d | done (branch a20) |
| A21 | Space dragon and the carp rifts | 1 | 3 | 1.5 d | done |
| A22 | Giant spiders | 1 | 9 | 1.5 d | done |
| A23 | Pirates | 2 (a-b) | 6 | 2.5 d | done (a, b) |
| A24 | Space ninja | 2 (a-b) | 41 | 2.5 d | done (a and b) |
| A25 | Voidwalker and sunwalker | 1 | 2 | 1.5 d | done |
| A26 | Fugitives and their hunters | 1 | 5 | 2 d | done |
| A27 | Blood worms | 2 (a-b) | 4 | 2.5 d | done |
| A28 | The Starfury battlecruiser, highlander; the group's last sweep | 1 | 10 | 1.5 d | done |

204 items, about 45 helper-days. The item counts are the inventory rows each package closes; a shared row (an umbrella over
several antagonists) is counted at the package that closes its last piece.

**A13. The traitor's leftovers.** The traitor is in nearly every round; its uplink and objectives still have holes. The steal
targets' `add_stealing_item_objective` callers (`objective_items.dm:143`, `:267`, `:374`, `:386`, `:437`, `:703`, `:805`,
`:823`, `:840`, `:922`, the baton's) and the HoP's objective with the spare ID safe's part; the clown car (`vehicles/cars/`,
480 lines: the base car, the speedwagon, the clown car's kidnapping and its uplink entry, `job.dm:88`) and the syndicate MMI
entry (`:280`); the detomatix disks and the rigged PDA message (`pda.dm:92`, `messenger_program.dm:294-767`); the chameleon
stamp; the syndicate monkey agent's gun case (`antag_spawner.dm:414-452`); the weakpoints' placement (`minor_mapping.dm:108`);
the revolution's deconversion by a head blow (`item_attack.dm:452`); live-partial's "Gaps J4" rows. Sweep: the two CTF rows go
to group 2 (interface.md's B24), each umbrella row gets the package of section 3 in its note. Visuals: the clown car (model
row), the rigged PDA's explosion. Shots: the clown car driven with a passenger inside; the uplink's clown car entry. Files:
items of Security, Command and Medical, the PDA messenger, `vehicles/cars/` (overlap: section 5).

**A14. Nightmare, paradox clone, the demons, the wizard's last rows.** Two frequent low-pop midrounds and the weight-0 demons.
The nightmare's datum, outfit, objective, ruleset, its terrify on fears (`_sources.dm:43-209`), moods and AntagInfoNightmare;
the paradox clone's datum, objective (`paradox_clone_replace`), ruleset; the slaughter and laughter demons' datums, ruleset
(weight 0, a host executes it, as D380), the demon heart, AntagInfoDemon, the blood crawl drink sites
(`alcohol_reagents.dm:1091`, `:1096`) and `can_bloodcrawl_in` of food; the wizard's team report, the minion's objectives, the
teleport flux, the roman outfit, the academy wizard and the imp (section 311, D380). Ticks the wizard and demon rows. Shots:
the nightmare in the dark with its light eater; the clone beside its original; the demon leaving a blood pool.

**A15. Revenant.** `basic/space_fauna/revenant/` whole (the mob, its 8 spells, `/datum/hud/revenant`, the statuses, the
essence and the reveal, the loot panel on alt click, its ectoplasm and the reform), the datum, objectives and ruleset; the
mirror's prison (`mirror.dm:68`), the camera's `steal_souls` statuses, the revenant jaunt movement (`mob_movement.dm:190-252`).
Visuals: invisible to the living and seen by ghosts (INVISIBILITY_REVENANT on the observer layer), the revealed glow, defile's
and blight's effects; model row for the revenant. Shots: a ghost's view of it, revealed among the crew, a defiled floor.

**A16. Spies.** `antagonists/spy/` whole: the datum, the bounty handler and its bounty kinds, the spy uplink component and
its backup action, the rewards from the uplink's spy-only items (`uplink_items.dm:188-218`, `spy_bounty.dm:228`, the
dual-tube shotguns `shotgun.dm:121-190`, shared with A26), AntagInfoSpy and SpyUplink, the roundstart ruleset. Shots: the
SpyUplink window, a bounty item claimed at the uplink.

**A17. Heretic** (the roundstart antagonist of a busy round, the largest port of the group; 6 parts: a and b 1.5 d, c-f about 2 d each).
- **a. The core** (1.5 d): `heretic_antag.dm`, `heretic_knowledge.dm`, the starting lore, the transmutation rune, the living
  heart, the influences' rest, the codex cicatrix, the mansus grasp, the moods, holy water's drain, AntagInfoHeretic with its
  knowledge tree (the paths not ported yet left out of it, a temporary DV), the fake ascension text of the hallucination.
- **b. Sacrifice and side knowledge** (1.5 d): `sacrifice_knowledge/` with the shadow realm (`heretic_sacrifice.dmm`
  converted), `side_knowledge/`, the curses, the armour knowledge, `structures/`, the corrupted organs (bioscrambler, the
  corrupt heart's cell line), the forced combat status, the dreams drink. The ruleset goes live here with 2 paths of c.
- **c-f. The paths**, two a part, each with its lore, spells (`magic/`), items, status effects, summons and ascension:
  c ash and void (the void cloak's pockets, the curio belt); d rust and flesh (`elements/rust.dm`, the 8 `rust_turf` sites,
  the rust sower, the spare ID safe, the raw prophet, armsy, the flesh stalker); e blade and cosmic (the cosmic fields'
  duds: grenade, transfer valve, syndicate bomb; the star gazer; the heretic beams `beam.dm:470-598`); f lock and moon (the
  final lock's point of interest, the lunatics, the ringleader). The summons and constructs on the Academy and heretic maps,
  `hand_of_midas` (with A23) and the fishing rifts close with their path. f retires a's DV.
- Visuals: the influences, the rune's drawing, rust on walls and floors (tg's `rust_overlay.dmi` on the 3D faces), the
  heretic's aura, the ascension; models for the summons (armsy, raw prophet, star gazer, fire shark, maid in the mirror).
  Shots per part: the knowledge tree; a sacrifice in the shadow realm; each path's signature spell and its ascension.

**A18. Blood cult** (3 parts).
- **a. The team and its magic** (2 d): the datum and team, the offer rune's conversion, every rune (`runes.dm`), blood magic
  and its spells, cult comms and the master's actions, the eyes and the halo, the objectives, the cultist checks
  (holyboom, holy water, the null rod's rune removal, the bible), the roundstart ruleset.
- **b. Items, structures, constructs** (1.5 d): `cult_items.dm` (the dagger, tome, blades, halberd, shields, the veil walker,
  the shuttle curse), the forge, altar and archives, runed metal and its recipes, the cult's doors, walls, windows and floors
  (`narsie_act` sites, the reinforced floor's glow and cover), soulstone corruption, the artificer, wraith and harvester
  lines, the construct shell, the cult barrier, the eldritch gateway, cult pets.
- **c. The summoning** (1.5 d): the blood target and its pointer (D430 (7)), Nar'Sie's 3x3 rune, Nar'Sie's arrival, the
  harvester shell (`narsie.dm:153`), the cinematic, Shuttle 667's unlock, the portal storm's constructs, the haunted blade,
  the library's cursed tome (`lib_machines.dm:584`). Visuals: Nar'Sie is a huge sprite: Q3. Shots: a conversion at the offer
  rune, a construct, Nar'Sie on the station.

**A19. Abductors** (2 parts). a: the team (agent and scientist), the ship (`abductor_ships.dmm` converted), the consoles
(AbductorConsole, the camera eye on D441's far camera, the pad, ProbingConsole's experiment machine), the vest's disguise and
stealth, the baton, the gear, the ruleset. b: the 16 glands with GlandDispenser, the abductees and their objectives, the
surgeries, the recall implant, the beam (`beams.dm:430`), the abductor walls, floors and doors (the dimensional anomaly's
theme), the posters and the heretic mission's gland; closes the last inert organs (with A14's heart and A17's organs) and the
trauma calls row. Shots: the ship's console room, a probe, a gland's effect.

**A20. The blob's finish** (blob.md B4-B7; the blob is live but has no minions). a: PASSBLOB for player capsules (B4, a
protocol change: the owner releases) and the factory's spores; b: zombification, blobbernauts from the ghost poll, the
`blob_minion` component and its telepathy (B5); c: the other 9 strains and their reagents (B6, retiring B1's temporary DV);
d: Blob Infection (from the living), the Pop action, the independent spore, the brain's `blob_act` (B7), the victory's area
recolour (blob.md Q8). Shots: a blobbernaut, a zombie, one shot per new strain.

**A21. Space dragon.** The mob (fire breath, wing gust, the tail sweep), the carp rifts and their charge, the carp's
invigoration, the datums (`space_dragon`, `space_carp`), objectives, ruleset; the DNA probe's dragon (`dna_probe.dm:189`),
the meteor deflection's recheck, the dragonator spear. Visuals: the 96x96 dragon (model row; Q3), the rift's colours by
charge. Shots: the dragon breathing fire, a charged rift spawning carp.

**A22. Giant spiders.** The 8 inert giant kinds, spiderlings and young spiders (24), the 12 abilities, the webs (very sticky,
passage, cocoon, spikes, effigy), the egg clusters' ghost roles (and the changeling's flesh spider eggs), the spider datum,
the midround ruleset; the spider serum, the gold core and stabilized extract rows, the tray's hunter spiderlings, the shape
change. Shots: a web-covered corridor, a cocooned body, the egg cluster.

**A23. Pirates** (2 parts). a: the 9 gangs with their outfits and the threat and ransom through the communications console,
the rulesets (normal and heavy), the shuttles converted (9 maps), the ghost spawners. b: the rest of the shuttle equipment
(the shuttle scrambler, the loot locator, the pad's points, CargoHoldTerminal, the exports), the cannons, cannonballs and
the ballista (`cannonball.dm:90-170`; Ice Box's mounted guns come with them), `hand_of_midas`, the silverscales' deathmatch
loadouts. Shots: the pirate shuttle docked, the cargo hold terminal, a cannon fired.

**A24. Space ninja** (2 parts). a: the datum, outfit and the ninja MODsuit (`mod_types.dm`, lifting its TEMPORARY SEAM),
`modules_ninja.dm` whole (stealth, hacker gloves, net, star dispenser, weapon recall, adrenaline, EMP pulse, camera vision,
DNA lock), the energy katana and its dash, the throwing stars, the ninja c4, AntagInfoNinja, the ruleset (the den is
converted). b: the 41 `ninjadrain_act` and `ninjadrain_charge` sites (doors, APC, SMES, cables, cells, mechs, cyborgs, bots,
R&D servers, the security records' hack, the communications console, vending, recycler, tram and elevator controls, energy
guns). b waits for B35-B38 (section 5). Shots: the stealthed ninja (alpha), the katana's dash, an APC drained.

**A25. Voidwalker and sunwalker.** The mob and its HUD, the window phasing, the space camouflage, the kidnap into
`voidwalker_void.dmm` (converted) and the voided traumas, the void eater, the energy void cuffs, AntagInfoVoidwalker, the
ruleset (min pop 40); the sunwalker (admin) with AntagInfoSunwalker. Closes the lazy templates row. Shots: the voidwalker
through a window, the void.

**A26. Fugitives and their hunters.** The fugitive kinds (prisoner, Waldo, synth, the invisible man...), the hunters
(space cops, Russians, bounty hunters, psykers, MI13) with their 5 shuttles converted, the capture machine and the locator,
the hunters' gear and traps (`traps.dm:99-181`), the psyker's reactive armour, the ruleset and the hunters' later arrival.
Closes the receivers row with A13 and A19. Shots: the hunter shuttle docking, a capture.

**A27. Blood worms** (2 parts). a: the worm mobs (hatchling, juvenile, adult, polymorph), their 30 actions, the cocoons, the
datum and team, AntagInfoBloodWorm. b: the host handling and its blood level display, the changeling's expel worm, the
rulesets (roundstart and midround), the moods row (pirates, survivalists, abductors with it). Shots: a worm entering a host,
the host's HUD.

**A28. The battlecruiser, highlander and the last sweep.** The Starfury (4 maps converted), its team, ghost spawners and
the emag card at the communications console (`communications.dm:122-135`); highlander (the controller, the claymores, the
admin Secrets entry); the umbrella rows: the rulesets row, the outfit sanity test, the antagonists' memory callers, the
spells row, the crafting results and the points of interest rows; PORT-CHECKLIST section 3's minor row and the ERT row
rechecked. Shots: the Starfury, a highlander duel.

## 4. Files and areas each package touches

| Package | Own areas (new files) | Shared areas |
|---|---|---|
| A13 | `vehicles/cars/`, `objective_items` | PDA messenger; items of Sec, Cmd, Med, Eng (steal targets); uplink |
| A14 | `antagonists/nightmare/`, `paradox_clone/`, `wizard/` | drinks (`alcohol_reagents`), fears `_sources` |
| A15 | `basic/space_fauna/revenant/`, `antagonists/revenant/` | mirror, camera, `mob_movement` |
| A16 | `antagonists/spy/` | uplink items, shotguns |
| A17 | `antagonists/heretic/**`, `basic/heretic/` | holy water, drinks, rust on turfs, grenades, TTV, syndie bomb, organs, spare ID safe |
| A18 | `antagonists/cult/**`, `basic/cult/` | null rod, bible, holy water, library, turfs' and doors' `narsie_act`, soulstone |
| A19 | `antagonists/abductor/**` | surgery, organs, dimensional anomaly themes |
| A20 | `antagonists/blob/**` | protocol (MapGrid, Delta), cytology, brain |
| A21 | `basic/space_fauna/space_dragon/`, `antagonists/space_dragon/` | DNA probe |
| A22 | `basic/space_fauna/spider/**`, `antagonists/spiders/` | hydroponics products, xenobiology extracts, cytology |
| A23 | `antagonists/pirate/`, `structures/cannons/` | communications console, cargo exports |
| A24 | `antagonists/space_ninja/`, `modules_ninja.dm` | b: ~25 machine and mob types across every department |
| A25 | `antagonists/voidwalker/`, `basic/voidwalker` | windows |
| A26 | `antagonists/fugitive/**` | shotguns, reactive armour |
| A27 | `antagonists/blood_worm/**` | changeling powers |
| A28 | `antagonists/battlecruiser/`, `highlander/` | communications console, emags, admin Secrets |

## 5. Overlap with computer B's department shifts (B35-B38)

B35-B38 play every job's work loop on MetaStation and fix what breaks inside the department files. Overlaps:
- **A24b (ninja drain)**: APC, SMES, cables, cells (B37), R&D servers and medbots (B36), the security records and the
  communications console (B35), cyborgs, bots and vending (B38). **Waits until B35-B38 have landed**; A24a does not.
- **A18 and A17 with B38 (Service)**: the chaplain's null rod, bible and holy water, the library's machines, the bartender's
  drinks. Procs only; pull B38 first if it has landed, else merge by hand.
- **A23 and A28 with B35 and B37**: the communications console (the pirates' threat, the battlecruiser card) and cargo's
  exports. Procs only.
- **A13 with B35-B37**: the steal targets' items (the HoS's gun, the captain's medal, the CMO's defibrillator, the RPD) and the
  spare ID safe: a one-line caller each. **A19 with B36**: the abductors' surgeries on the operating table. **A22 with B36 and
  B38**: xenobiology's gold core, cytology, the botany tray's products.
- None of group 4's packages edits B's gameplay tests, `round-departments.md` or the job code.

## 6. Numbers

Computer B's old range from the handoff's starts, then computer A's own range where B's runs out. Decisions D460-D479 are a
pool taken in order as the owner answers (section 7 first). A package that needs more deviations takes them from the overflow
DV1213-DV1239 (computer A's range), handed out by the lead.

| Package | Deviations | Seeds | not-translated.md |
|---|---|---|---|
| A13 | DV1443-DV1445 | 19450-19469 | 395 |
| A14 | DV1446-DV1448 | 19470-19489 | 396 |
| A15 | DV1449-DV1451 | 19490-19509 | 397 |
| A16 | DV1452-DV1454 | 19510-19529 | 398 |
| A17 | DV1455-DV1463 | 19530-19649 (20 a part) | 399 |
| A18 | DV1464-DV1469 | 19650-19709 | 400 |
| A19 | DV1470-DV1473 | 19710-19749 | 401 |
| A20 | DV1474-DV1477 | 19750-19809 | 402 |
| A21 | DV1478-DV1480 | 19810-19829 | 403 |
| A22 | DV1481-DV1483 | 19830-19849 | 404 |
| A23 | DV1484-DV1487 | 19850-19889 | 405 |
| A24 | DV1488-DV1491 | 19890-19929 | 406 |
| A25 | DV1492-DV1494 | 19930-19949 | 407 |
| A26 | DV1495-DV1496 | 19950-19969 | 408 |
| A27 | DV1497-DV1499 | 19970-19989 | 409 |
| A28 | DV1210-DV1212 | 19990-19999 | 322 |

**Collision to settle before B15-B26 resume**: `round-departments.md`'s number note gives interface.md's waiting packages B15-B26
"DV1443, section 385 and seed 19520" when they resume. Those are this table's. Proposed: B15-B26 take new numbers above every
range when they resume (DV1500 on, sections 410 on, seeds 20000 on), recorded in `parallel.md` section 2; computer B's lead
changes its note.

## 7. Questions for the owner

Answered by D460 (2026-12-15): Q1 (a), Q2 (a), Q3 (a), Q6 (a); Q4 and Q5 as proposed.

1. **Q1. The order.** Proposed as section 3: the traitor's holes and the frequent low-pop midrounds first (A13-A16: about 5
   days of player content in short packages), then the two big roundstart antagonists (heretic, cult), then the midround
   invaders, the admin-only ones last. (a) As proposed; (b) the heretic or the cult first, as the biggest missing roundstart
   antagonists; (c) the blob's finish (A20) first, since the blob is live but incomplete. Recommended: (a).
2. **Q2. The heretic's size.** About 11 helper-days. (a) Whole, in six parts landing one by one, the ruleset live from part b
   with two paths and the others hidden until they land; (b) the core and four paths now, the other four later. Recommended:
   (a).
3. **Q3. Huge sprites in 3D**: Nar'Sie (a giant god), the space dragon, armsy (a multi-tile worm), the voidwalker's void.
   (a) tg's sprite as an upright camera-facing picture at tg's size until the artists' model, a row in `required-models.md`
   (as the creatures so far); (b) a model before the package lands. Recommended: (a).
4. **Q4. Rust and the cult's floors on 3D surfaces.** The rust heretic's rust and the cult's runed floors and walls are tg
   overlays and turf changes. Proposed: rust drawn as tg's `rust_overlay.dmi` on the wall's and floor's faces, the runed
   walls and floors as their converted turfs (`cult_wall`, `rusty_wall` are live since LO6), the runes as floor decals.
5. **Q5. tg's min pops.** Heretic, cult, ninja, dragon and spiders need 30 players, the voidwalker 40; a small server never
   rolls them. Proposed: tg's numbers (a host lowers them in `dynamic.toml` or a host forces a ruleset from the Dynamic panel).
6. **Q6. The admin-only and weight-0 ones** (the demons' ruleset, highlander, the sunwalker, the battlecruiser): ported in
   group 4 as A14 and A28 (proposed), or class C.

## 8. What stays elsewhere

Group 2 (interface.md): the CTF minigame and its Secrets rows (B24), the deathmatch's silverscale loadouts' other half, the
achievements of the cult, heretic and wizard (B1's list). Computer B (round-departments.md): the department files the shifts
fix. Off-station (group 3): Ice Box's mounted guns come with A23's cannons only if Ice Box is converted (A12, D381 (b)).

## 9. Results

(one paragraph per package as it lands)

**A13**. The traitor's leftovers. The cars are live (`vehicles/cars/` whole: the base car with its Climb in, the clown car with its kidnapping, trunk, cannon, dice panel, horn and crash dump, the speedwagon, and the sealed car's actions), with the clown car's uplink entry and the syndicate MMI entry; the hull weakpoints are placed at round start (`place_weakpoints`); the chameleon stamp morphs for a paperwork's stamp. The steal targets' `add_stealing_item_objective` callers, the head of personnel's captain-replacement objective, the spare ID safe, the detomatix disk with the rigged PDA, the syndicate monkey agent's case and the revolution's deconversion by a head blow were found already live; their stale rows are closed and `TraitorLeftoversTests` pins them. `ClownCarGameplayTests` drives the car on MetaStation with a kidnapped passenger until a crash dumps both. Deviations: none. Section 395 of not-translated.md lists the rows; the antagonist group's umbrella rows in the inventory carry their package. Shots: a clown driving the clown car with a passenger inside (`antag me` is not needed: `spawn clowncar` next to a clown, climb in with a bike horn in the car); the uplink's Clown Car entry on a clown traitor.

**A20 a** (the blob's tiles for its creatures and the factory's spores). Protocol version 124 (main holds 122 and 123): a cell solid
only through `PASSBLOB` things carries MapGrid's `CellFlags.Blob` (the cell flags grow past a byte; a Delta's change is a varint), and
a mob with `PASSBLOB` has `MotionParams.PassesBlob`, so its capsule walks through blob tiles on the server and in the prediction alike;
the crew already stopped at them (a blob tile is dense). The factory's pulse makes a spore every 8 s up to 3 through the overmind's
`create_spore`, and its spores die with it; the spore mob, its behaviour tree, the death cloud and zombification were live already
(the wizard's blobies). No deviation. Tests: `BlobMinionTests`, `BlobMotionTests`, `ProtocolV124Tests`,
`MispredictReproTests.WalkingIntoABlobTileAndABlobCreaturePassingItArePredicted`, Meta `BlobPassGameplayTests`. Left: not-translated
section 402 (the blobbernaut, the `blob_minion` antagonist, zombification checked with a factory).

**A20 b** (the blobbernaut and the minions' antagonist). The overmind's `create_blobbernaut` (on a factory under its eye, with the
factory at half health or better and 40 points) polls the ghosts through SSpolling for 20 s (tg's `pick_blobbernaut_candidate` and
`on_poll_concluded`): nobody takes it, the points come back; a ghost does, the factory (`assign_blobbernaut`) falls to a quarter of its
health, the blobbernaut mob (`blobbernaut.dm` whole: the player's `/minion` variant, the independent one) takes the ghost's key at half
health, and `blob_minion` gives its mind the `blob_minion` antagonist and its "protect the blob core" objective. Its strain colours
the veins and eyes (the eyes glow), it carries the overmind-health HUD, flashes its veins when it decays, and heals near the core and
nodes, but loses health when no blob is within two tiles and again once its factory is gone (the "no factory" alert); it dies with
tg's sound and `_death` flick. The telepathy (`send_blob_telepathy`), the controlled zombie that a factory spore raises from a dead
crewman and the factory tracks (`on_zombie_created`) and the rally (only for minions without a player) were checked with the new
tests. No deviation. Tests: `BlobMinionTests` (seeds 19770-19774), Meta `BlobbernautGameplayTests`. Left: A20 c and d.

**A20 c** (the blob's other nine strains). Blazing oil, cryogenic poison, electromagnetic web, energized jelly, explosive lattice,
pressurized slime, regenerative materia, distributed neurons and the debris devourer are live with their reagents and every hook tg
gives them (attack, expand, damage taken, death, EMP, extinguish, tesla, spore death, the debris devourer's examine and its minions'
eating), and `valid_blobstrains` holds all 14 of tg's selectable strains: B1's temporary deviation is gone, so the reroll menu offers
tg's six. Each strain's colour reaches the jelly, carpet and tendrils through the tile's own colour (a readapt repaints every tile for
the client); the effects use tg's own visuals (the hotspot, the sparks, the fast explosion, the wet floor, the slime and frost chemicals)
and sounds. No deviation. Tests: `BlobStrainTests` (seeds 19790-19799), Meta `BlobStrainGameplayTests` (19800). Left: A20 d.

**A20 d** (Blob Infection and the rest). The "Blob Infection" midround ruleset (tg's weights 0/1/3/3, min_pop 30) drafts a living crewman
who signed up for the role: he gets the blob antagonist (`/datum/antagonist/blob/infection`, its objective, its preview picture of a miner
with a blob head) and the Pop action, with tg's "you will automatically pop in 6 minutes" notice, and the ghosts are told ("So
Bulbous..."). Popping (the button, or the timer) makes an overmind at his tile that takes his mind, gibs his body, places the core where
he stood (a dense or groundless spot, or one outside blob areas, refuses a manual pop; the timer then moves the core to a random
blobstart) with the stinger and a ghost notice. The independent spore (a cytology cell line's `blob_spore`) is live: orange pod, a poll
for a ghost to take it, tg's welcome line and stinger, the spore sack when it dies. The brain mob's `blob_act` does nothing, as in tg.
The victory's area recolour stays a gap row (Q8, the owner's). No deviation. Tests: `BlobB7Tests` (seeds 19810-19814), Meta
`BlobInfectionGameplayTests` (19815).

**Cosmetic list** (for one fix helper at the end of the group; a line goes when its fix lands):
- The revenant's clients: the top hotbar (Shift+1..9 spells) covers the build watermark and the Stat Panel button; the
  "can't move!" balloon sits at screen centre and hides what the revenant looks at.
- The revenant's spell buttons cut their labels ("Defile (..."), so the price can't be read without a hover.
- The spies' scan shot: the right click at the spawned disabler lands on the floor turf (3,4,1), so the scan's hologram and
  turned cone (not-translated section 398) are unseen; aim the click or spawn the target at eye height.
- AntagInfoBlob, AntagInfoGlitch and AntagInfoMorph size their coloured lines by a character count (52, 45, 85 a line), which
  may leave a spare line; AntagInfoSpy wraps by words now (DV1452).
- SpyUplink: each bounty's help text lacks tg's italic BlockQuote, "Reward:" is bold where tg has italic, and the bounties have
  no candystripe or Section box of their own (`SpyUplink.tsx`).
- The revenant seen by a ghost is faint and dark in poor light (glide-ghost.png), not tg's pale spirit.
- The space dragon's fire breath: the flame sprites are faint, and under their red light the dragon reads dark grey, not its
  chosen blue (a21 fire.png, fire-dragon.png).
- AntagInfoHeretic: the window's background is very see-through, and its tabs sit packed on the left where tg's `<Tabs fluid>`
  stretches them across the row (a17a tree-paths.png; part b may fix the tabs).
- The heretic's rune: no "drawing rune..." or "rune created" balloon over the drawing (a17a rune-drawing.png, rune-drawn.png).
- The voidwalker's window wobble is unseen: the client draws wave filters only on billboard sprites, and a full-tile window is a
  3D model (`ModelFilters.cs`, `MapRenderer.Filters.cs` draw only rays and outlines on models). The shot also puts the voidwalker
  in front of the window (a25 window.png).
- The void (a25 void.png): the wisp food reads dim, the wisp's own light is unseen on the black floor, and an orange-lit ceiling
  grid and grey edge haze show where tg's void is black.
- The pirate captain's eyepatch can't be seen from 3 tiles (a23 outfit.png).
- The docked pirate ship's plastitanium walls draw as flat untextured slabs, so its interior doesn't read as a ship
  (a23 docked.png, vis/docked-62.png).
- The pirate cannon's ball is not seen in flight or at its impact in any frame (a23 vis-b/cannon-*.png): check that the
  cannonball projectile is drawn (D142) before calling it cosmetic.
- The Curse of Paralysis outline on a lying victim reads as a thick pink-white halo, not tg's one-pixel line (a17b2 curse.png).
- AntagInfoVoidwalker: the quote has no left bar, the divider is unseen, and the power labels are centred where tg aligns them
  with the first line.

**A14**. The nightmare antagonist whole (`nightmare.dm`: the datum with its moods dulled by one, the preview
outfit, the fluff objective), its Terrorize spell (granted by the brain to an antagonist only) and the terrified status (the fearful
component's darkness source at three times the buildup; tg's refresh stack is a no-op once the source is registered, kept), the
paradox clone whole (`paradox_clone.dm`: the setup that hides the messenger and the sensors and copies the memories, the replace
objective) and both midround rulesets live with tg's numbers (5/15 and 5/10, the clone's admin target pick and its 20% bonus
clone), the AntagInfoNightmare window. Tests: NightmareTests, ParadoxCloneTests, NightmareGameplayTests and
ParadoxCloneGameplayTests (Meta). Part 2: the slaughter and laughter demons' datums with their round-end report (the demons
and their blood crawl came with the wizard), the demon heart (`demon_items.dm` whole: eaten, it replaces the heart and grants a blood
crawl once), the devil's kiss's exit effect, the imp, the "Slaughter Demon" midround ruleset live with tg's weight 0 (a host executes
it; the demon rises from blood at a space carp spawn) and the AntagInfoDemon window (its rune columns stand still, DV1446); the
wizard's last rows of not-translated section 311 (the team's report, the minion's objectives, the academy teacher, the teleport flux's
flash and particles, the roman outfit, the empty shuffle event). The food decals' `can_bloodcrawl_in` was already live (stale row).
Tests: DemonTests, WizardTeamTests and SlaughterDemonGameplayTests (Meta).

**A15. Revenant (done).** Three parts on branch a15. The mob (`basic/space_fauna/revenant/` whole: the spirit at
INVISIBILITY_REVENANT on the observer layer, its essence for health, the revealed, inhibited and paralyzed statuses, the harvest,
the residue that reforms it, `/datum/hud/revenant`, the jaunt through walls with salt and blessed floors barring it, DV1449),
the mirror's prison (`revenant_prison`, tg's empty cursed mirror kept) and the camera obscura's statuses; the spells
(`revenant_abilities.dm` whole and `revenant_skill.dm`: the locked buttons with their "(nSE)" price, Transmit, Overload Lights,
Defile, Malfunction, Blight, Haunt Object, and the shared `list_target` and telepathy bases); the antagonist (`revenant_antag.dm`,
`revenant_objectives.dm`: the essence goal of 350-600 and a fluff goal; the job; the info window is tg's AntagInfoGeneric) and the
"Revenant" midround ruleset (weight 5, min pop 10, more than 10 station corpses, spawned at a corpse, a morgue tray or a carp
spawn). No deviation beyond DV1449. Tests: RevenantTests 14, RevenantSpellsTests 8, the server's RevenantGameplayTests (Meta).
Not-translated section 397 is closed.

**A22. Giant spiders (done).** One part on branch a22. `basic/space_fauna/spider/` whole: the growing young (spiderlings grow into
young spiders and those into the giants by `growth_and_differentiation`, the giant tamed if the young was), the spiderlings and young
spiders with their subtypes, the eight castes that were inert (ambush, guard, scout, tangle, tank, breacher, tarantula with its charge,
broodmother) and the abilities: wrap (the cocoon, a human's corpse feeding the broodmother an enriched egg), lay eggs with the
abnormal and enriched eggs, set directive, command, communication and warning, the solid web, web passage, reflective silk screen and
web effigy. `antagonists/spiders/` whole (the spider and flesh spider datums and objective; no info window of its own, tg's
AntagInfoGeneric), `spider_roles.dm` whole (the egg clusters, their ghost spawners with notify_ghosts and the radial pick of a
spider), the changeling's flesh spider and Spread Infestation's bloody eggs, the spider serum's antagonist and the "Spiders" midround
ruleset (weights 0/0/1/2 by tier, min pop 30: broodmother eggs nearly ripe in dark maintenance, the Lifesign Alert later). The gold core, stabilized
gold extract and the tray's hunter spiderlings reach the now live spiders. No deviation. Tests: SpiderTests 8 and the server's
SpidersGameplayTests (Meta). Not-translated section 404 is closed.

**A16. Spies (done).** `antagonists/spy/` is translated whole and live: the spy datum (its uplink made on the PDA, the PDA's pen,
a pen or the headset, a backup uplink action when none fits, one to three custom missions from `spy_objective.json` with an
escape, martyr, hijack or exile objective, the round-end report of bounties and rewards, the admin commands), the bounty
handler (tg's config: refresh time, bounties per refresh, the hard-bounty ramp; the loot pools by uplink cost), every bounty kind
(steal targets, department machines with their black-market resale, a crewman's ID, PDA, heirloom, limb or organ, the named
bots) and the spy uplink component (right-click scan with its hologram and blue cone, the two-second steal, the reward in hand).
The roundstart Spies ruleset is live with tg's weights (min pop 10), the cycler shotguns came with it as a reward, and the
client draws AntagInfoSpy and SpyUplink. A reward whose uplink entry DV343 hides is not offered (DV343 extended); the info window is
taller than tg's for this client's taller text lines (DV1452). Tests: `SpyTests` (seeds 19510-19515), `SpyWindowTests`, the Meta `SpyGameplayTests` (seed 19516); leftovers:
not-translated section 398.
**A26. Fugitives and their hunters (done).** One part on branch a26. `antagonists/fugitive/**` whole: the fugitive (five
backstories with their greetings and outfits: the escapee's CentCom number, Waldo's face, cursed clothes and knock spell, the
synth's glowing eyes, the invisible man's camouflage implant; the team's round-end report and the preview icon), the hunter (five
packs: Spacepol, the Russians with Spinwarder, the bounty hunters, the psykers, MI13; the graded team result, DV1495), the
hunters' outfits and gear (the bluespace capture machine and its five-second drag-in, the psykers' cell that sucks a fugitive in,
the bounty locator, the psykerboost armour, the psychic headsets, the holster), the pods (`fugitive_hunter_roles.dm`), the bounty
trap (`traps.dm:99-181`), the "Fugitive" midround ruleset (weight 3, min pop 20, a maintenance spawn, the ten-minute hunters'
timer, their poll, ship and announcement) and the five hunter ships converted. The info windows are tg's AntagInfoGeneric. Fixed
on the way: the server's chat now sends a mind's line to its body's client (tg's CLIENT_FROM_VAR), so `to_chat(owner, ...)`
greetings arrive. A dev verb `hunters PACK [dock]` runs the arrival and docks the ship at the auxiliary dock. Tests:
FugitiveTests 10, the server's FugitiveGameplayTests (Meta: ruleset, cops' ship docked, a capture). Not-translated section 408
is closed.

**A24 a. The space ninja (done).** Part a of two, on branch a24. `antagonists/space_ninja/` whole (the datum, its seven objectives and
memories, the outfit with its post-equip, the energy katana with its dash and attack teleport, the ninja c4 that works only in its
area), `modules_ninja.dm` but the other machines' drain procs (cloak and advanced cloak, camera vision, star dispenser with its EMP
stars, the hacker, weapon recall, reinforced DNA lock, EMP pulse, status readout, energy net, adrenaline boost), the seam in the ninja
suit lifted, the "Space Ninja" midround ruleset and AntagInfoNinja. Part b is below. Tests: `SpaceNinjaTests`
(core, seeds 19890-19897) and `SpaceNinjaGameplayTests` (server, seed 19898). Shots for the lead: the stealthed ninja (alpha, `antag me ninja`,
then the cloak from the suit's menu), the katana's dash (right-click a far turf with the katana), the energy net (`spawn
obj/structure/energy_net X Y`).

**A24 b. The ninja's drain (done).** Part b of two. Every `ninjadrain_act` and `ninjadrain_charge` of `modules_ninja.dm` (`modules/mod/modules/modules_ninja_drain.cs`):
the security records (arrest everyone, the scramble objective), APCs (drain, emag, spark flick), SMES, cables, cells, R&D servers and the master
server (research points wiped, the hard drive overloaded, the research secrets objective), the communications console (the threat message
objective), airlocks (emag, the door count objective), windoors, firedoors, buttons, mechs, cyborgs (hijacked to the ninja's faction and laws,
the hijack objective), carbon mobs (the electric touch), cameras, bots and medbots (overload and explosion), energy guns, vending machines,
the recycler, the elevator panel and the tram controls (a tram malfunction). The hacker's click hook answers a channelling drain with
COMPONENT_CANCEL_ATTACK_CHAIN at once. The live-partial rows are gone and section 406 is closed. Tests: `SpaceNinjaTests` (seeds 19910-19917), the
Meta `SpaceNinjaGameplayTests` (seed 19918). Shots for the lead: a ninja on the showroom draining an APC (`spawn obj/machinery/power/apc 4 6`,
`antag me ninja`, right-click it: sparks and the charge message), hacking a cyborg (`spawn mob/living/silicon/robot 3 6`: the sparks and the model change
after six seconds), the electric touch on a crewman (right-click: sparks, knockdown, jitter).


**A27 a. The blood worms (done).** Part a of two, on branch a27. `antagonists/blood_worm/` except the host handling: the antagonist
and its team with the four objectives and the AntagInfoBloodWorm window (drawn by the client), the hemoparasite tester, the hatchling,
juvenile and adult worms and their polymorph forms (health, speed, numbered names, growth from the blood they drink with the synthetic
cap, the text feedback and status alert, the invade effect), the elements `anti_self_harm` and `pressure_sensitive` and the component
`slide_under_doors`, the actions eject, invade, revive, leech (a living target or a blood container), spit (projectile, adult burst,
melting restraints, closets and cocoons), inject (with its healing status effect) and the cocoon in its three sizes with their
structures (the adult polls ghosts for three hatchlings). The worm keeps its actions as instances in `spit_act`, `leech_act`,
`cocoon_act` and `transfuse_act` because the converter types tg's typepath vars as Type (a translation mechanic, not a deviation).
The host handling procs are declared as skeletons that report themselves not translated; part b fills them. Tests: BloodWormTests 10,
the server's BloodWormWindowTests. Not-translated section 409 held part b's rows.

**A27 b. The blood worms' hosts (done).** Part b of two, on branch a27. `blood_worm_host_handling.dm` whole: a worm entering a body
(the invade visual and sound, the signals on the host, the status alert, the traits that carry the worm's atmos and heart immunities
to the host, the bleed modifier, the hand organ insertion element, the actions swapped to the host's list, the growth from the
host's blood, the blood display on the host's HUD), possessing it while it lives (the worm's mind moves in, the body's own mind waits
in a backseat mob, wormspeak is understood) and returning to the worm when it dies, leaving it (the emerge visual and sound, the
short helplessness, the body left dead and bloodless), the host's blood and heat ticks, the host's deletion taking the worm with it,
and running out of blood throwing the worm out. The changeling's Expel Worm now forces the worm out. The element `hand_organ_insertion`
(a carbon pushing an organ into itself by hand) came with it. The roundstart (a hatchling in a living crewman, at least ten players)
and midround (one or two hatchlings from vents, the lifesign announcement later) rulesets are live. The moods were already live
(the survivalists', the worms', the abductors'); their row was stale. Tests: BloodWormTests 17, the server's BloodWormGameplayTests on
MetaStation (a worm player in a revived corpse walks it with no correction). No deviation.

**A21. Space dragon and the carp rifts (done).** One part on branch a21. The mob (`basic/space_fauna/space_dragon/` whole: the
dragon of 400 health in its chosen colour with its untinted overlay, its flight, wall tearing and door prying, the swallowing of
corpses and fish with the heal and the shark form, the carp fire breath that burns crew and invigorates carp, the wing buffet with
its escalating endlag, the devastation rule, DV1479), the antagonist (`antagonists/space_dragon/` whole: the five-minute rift
timer and the pull back, the objective naming five command, engineering, science or security areas, Wavespeak, Summon Rift and
Locate Rift, the rift with its carp spawns, charge, announcements, colours, healing aura and gravity field, ghost carp and their
antagonist, the AI carp of a charged rift, the weakness of a lost rift and the victory at three), the carp sampler's
self-mutation, and the "Space Dragon" midround ruleset (weight 5 at the high tier, min pop 30, one dragon at a carp spawn,
DV1478). The info window is tg's AntagInfoGeneric. Fixed on the way: the gravity field's entrance warning read every
thing on its turfs as a mob (`gravity.dm:37`, `:42`), a runtime for the rift's aura. A dev verb `rift WHO` opens a linked rift outside the chosen areas (for maps
without them). Tests: SpaceDragonTests 15 (one is tg's `space_dragon_expiration`, which needs the booted room), tg's `contents_barfer`, the
server's SpaceDragonGameplayTests (Meta).
Not-translated section 403 is closed.
**A25. Voidwalker and sunwalker (done).** One part on branch a25. `antagonists/voidwalker/` whole: the voidwalker (space camo
that fades it out in space, the space dive with the nebula vomit jump, glass passing with the 5 s window wobble, the right click
that turns walls into voidwalker windows, unsettle, the charge, the void telepathy, the planet allergy) and its kidnap of an
unconscious crewman lying in space into the converted `voidwalker_void.dmm`, where he drives a wisp for 60 s before he is dropped
on a random station turf with the voided trauma (space-textured limbs, banned from space); the cosmic skull and its stable trauma,
the void eater, the glass shards and the energy void cuffs; the HUD with its two screen buttons; the sunwalker (admin) with its
igniting touch and water weakness. AntagInfoVoidwalker and AntagInfoSunwalker. The "Voidwalker" midround ruleset (weight 5, min pop
40) makes its body at the space spawn (DV1478 extended). Rows: not-translated.md section 407. No new deviations (DV1492-DV1494 unused).

**A18 a** (the blood cult's team and its magic). `cultist.dm`, `cult_team.dm`, `cult_objectives.dm`, `cult_comms.dm` (Communion, the master's
Final Reckoning, Pinpoint, Mark Target) and `cult_other.dm`; `runes.dm` whole (every rune, the Nar'Sie rune's base with its starlight
fade; the 3x3 summoning is part c); `blood_magic.dm` whole (Prepare Blood Magic, the spells and the hand items); the ritual item component
(drawing and erasing runes, purging holy water, unanchoring structures) with the rune spawn action; the cult eyes and halo; the eldritch
longsword's base and the ritual dagger of `cult_items.dm` (the rest of that file is part b); the null rod's rune erasing and cultist kill
tracking, the holyboom's cultists and the deathmatch cultists' spells. Holy water's deconversion was already live. The roundstart "Blood
Cult" ruleset is live with tg's weights and minimum population (the blood worms are now the inert example of `DynamicTests`). tg has no
cult window of its own beyond AntagInfoGeneric. Tests: `BloodCultTests` (the dagger's offer rune and a conversion with a second cultist,
a mindshield, the ruleset, holy water) and the Meta gameplay test `BloodCultRoundstartGameplayTests`. Left for parts b and c: see
not-translated section 400.

**A18 b** (the blood cult's gear, structures and constructs). `cult_items.dm` and `cult_armor.dm` whole bar the haunted blade (robes, hoods
and shields, the bolas, the mirror shield, the veil shifter, the shuttle curse, the halberd, the blood barrage and beam, the proteon orb),
the structures (altar, forge, archives, pylon, the dispenser base, the gateway, the cult floor with its glow and mesons overlay, runed
walls and the cult girder), the soulstone's construct shells, its corruption, `make_new_construct` and the cyborg branches, the shade, every
construct (juggernaut, wraith, artificer, harvester, proteon) with its spells, `structure_repair`, `wall_walker`, `recharging_attacks`, the
area conversion spell, the phase shift, the construct targeting strategy, the damage aura and the heretic's rusted harvester with its master
link, the dagger's button, the crimson medallion, and the cult's `narsie_act` on turfs. Tests: `BloodCultTests` (a soulstone capturing a
body, a shade into each shell class, each construct's spells, the harvester's area conversion, the wraith's jaunt, the pylon, the forge and archives giving their items, a sacrificed cyborg becoming an artificer; the Meta `BloodCultRoundstartGameplayTests` also smiths the longsword at a forge). A dispenser's made item is spilled off the structure's solid tile by the output seam, so it lands beside it.

**A18 c** (Nar'Sie and the cult's leftovers). The summoning's cinematics (`narsie_summon.dm`: `cult_arm` and `cult_fail`, played by `cult_ending_helper` once Nar'Sie has eaten her souls or been killed), Nar'Sie's ghost shell for a harvester, `narsie_act` on living mobs, observers, airlocks and windoors, the bloodsense alert's process, the haunted blade (binding a soul, its spirit, the fling spell of `sword_fling.dm` and the action), the heretic sealed in it (`soultrapped_heretic`) with the spells blood siphon, blood cleave and apetravulnera, the cult ghost status effect, the bible's exorcism of a bound haunted blade (tg's bible erases no runes: only the syndicate bible carries the effect remover, translated earlier), and the cult pets (`pet_cult` element, its AI controller and behaviours). The 3x3 rune, `GLOB.cult_narsie`, the harvester's `seek_prey` and the team's win and loss were already live. The cinematic base is live, so the old note that the round ends at once without a cinematic (the former DV350) is gone. Tests: nine new `BloodCultTests` (seeds 19700-19708: the summoning and the won objective, the arm cinematic, the failed summoning and a killed Nar'Sie, her conversions and meals, the exorcism, the fling, a cult pet, the bloodsense alert, the cult ghost effect) and the Meta `BloodCultRoundstartGameplayTests` invoking the rune in a real round. Nothing is left; no new deviation.

**A17 a** (the heretic's core). The antagonist whole (`heretic_antag.dm`: research and the knowledge points, rune drawing with a
writing tool and the grasp in the offhand, the aura, the sacrifice targets, the admin tools, the round-end report and the
objectives), the knowledge bases whole (`heretic_knowledge.dm`: spell with charges and holy water's drain, limited, starting,
blade upgrade, summon, knowledge ritual, ultimate), the tree builder (`_heretic_paths.dm`), the starting lore (Break of Dawn with
its fishing rod infusion, the Living Heart with its tracking action and navigate arrow, the Feast of Owls), the transmutation rune
and its rituals, the influences' tracker, the Mansus Grasp, the base Codex Cicatrix, the summons' antagonist
(`heretic_monsters.dm`), the base mark, the Mansus dreams, holy water's drain (one caller in `other_reagents.cs`), the
hallucination's fake ascension and the AntagInfoHeretic window (Heretic theme; tabs Information, Paths, Research with tg's tree).
The paths were left out until their parts landed (DV1455, retired with the moon path; the sacrifice's starting knowledge with them); the ruleset goes
live in part b. Tests: HereticTests 13, tg's antag_moodlets, the server's HereticGameplayTests (Meta). Not-translated section 399.

**A17 b2-1** (the heretic's tier one side knowledge). `side_knowledge/tier_one.dm` (the Codex Cicatrix ritual, Warren King's
Welcome, the mirror's eye check, Cloak of Shadow's living-heart check, the lodestone) with its items: the amber focus and the warm
and piercing eldritch medallions, the phylactery, the ether and its slumber, the mawed crucible with its radial of three brews
(crucible soul, dusk and dawn, wounded soldier), the blessed poppy and the Cloak of Shadow spell. DV1457 (the lodestone stores
weakrefs, so the heart tracks it), DV1458 (a leather codex no longer crashes the rune). Tests: HereticSideKnowledgeTests 13, the
server's crucible test in HereticGameplayTests (Meta). Not-translated section 399.

**A17 b2-2** (the heretic's tier two side knowledge and the curses). `side_knowledge/tier_two.dm` (the Codex Morbus ritual, Unsealed
Arts' choice of painting, Unwrap Minds' hypnosis) with the Codex Morbus (its right click on a big rune casts a curse on the crewmember
whose prints or blood are on the offhand item), the four curses (paralysis, corrosion, transmutation with the race swap that the
codex's destruction undoes, indulgence; the curse colour outlines the victim), the five eldritch paintings (a heathen who comes into
view is cursed: weeping delusions, the desire's hunger, the beauty's scratching, the rust; the examine gives respite or the heretic's
reward) with their effects, Wave of Desperation and its last resort. No deviations. Tests: HereticCurseTests 7 and a MetaStation gameplay test (the curse cast through a client right click). Not-translated
section 399 (the rusting painting's tile rust waits for the rust path). Next: b3.

**A17 b3-1** (the heretic's rune carver, armour and Mask of Madness). `structures/carving_knife.dm` whole (the rune carver with its
radial of three carvings, the five second carve and its three-carving limit, Rune Break; the alert, grasping and mad carvings, which
spare the carver and the heretics and are dispelled by a carver or a null rod; they lie flat on the floor through the world looks
config), the eldritch robes and hood of `items/heretic_armor.dm:1-99` with the Armorer's Ritual root (`heretic_armor_knowledge.dm`;
each path's robes come with it), the Mask of Madness (`tier_three.dm:184-212` and `items/madness_mask.dm` whole: only lit candles
count, the worn mask drains the sanity and stamina of the heathens in view and clamps onto a heathen's face), the forced combat and
its amok (`status_effects/debuffs.dm:1-49`, with the surgical processor's EMP caller) and the poet's dream's Mansus dreams. No
deviations. Tests: HereticRuneCarverTests 7. Not-translated section 399. Next: b3-2 (the risen corpse and the ghoul, the Mansus
backdoor), b3-3 (tier four: Space Phase, the crimson cleaver, the lionhunter rifle).

**A17 b3-2** (the heretic's Shattered Ritual and the Mansus backdoor). The rest of `side_knowledge/tier_three.dm`: the Shattered
Ritual (a dead human with a mind and a soul, a suit and latex gloves raise a husk of 125 health that serves the heretic as a heretic
monster, with bone-shard hands through the mutant hands component; one at a time, freed when the risen dies) with
`status_effects/ghoul.dm` whole, and the Keys to the Backdoor (a locker and a codex: the Mansus template, converted to
`maps/templates/mansus_backdoor.as3dmap`, loads in an indestructible plating reservation and its locker is linked to the station's
through the closet teleport controller; only heretics, their monsters and the willing pass; the Mansus slows everyone, curses
heathens blind and greets each arrival). The dev command `buy` teaches a heretic a knowledge for the shots. No deviations. Tests:
HereticRisenAndBackdoorTests 5, Meta HereticGameplayTests 2 more. Next: b3-3 (tier four).

**A17 b3-3** (the heretic's tier four side knowledge). `side_knowledge/tier_four.dm` with `magic/space_crawl.dm` whole (Space Phase:
over space or a low-pressure outdoor turf the heretic sinks out of sight with space hands that hold nothing, immune to the void; the
way out costs the charge, and a bluespace crystal crushed beside a rune gives one back), `items/crimson_cleaver.dm` whole (the
Crimson Cleaver forged from a butcher's knife and blood: its strikes and throws drink the victim's life into the wielder, a strike
cleaves the tiles beside the victim, it comes back to a heretic's hand; a heathen who holds it is cursed, from a strange feeling to
hunger, red eyes and echoing blood particles, and at last forced combat, with moods for losing and finding it; a full heal lifts it)
and `items/hunter_rifle.dm` whole (the Lionhunter's Rifle with its scope and stripper clips, the ammunition only after the rifle and
only from ballistic casings; an aimed shot at a living target past four tiles takes 0.2 s a tile under a spinning reticle its viewers
see, then homes through walls with the heretic inside it). The rune's requirements now show a knowledge's single line of extra
requirements (the cleaver's blood). No deviations. Tests: HereticTierFourTests 4, Meta HereticGameplayTests 1 more. Next: c.

**A17 c1** (the heretic's Path of Ash). `knowledge/ash_lore.dm` (Nightwatcher's Secret: its grasp burns the eyes of a victim who still sees,
its mark refunds three quarters of the grasp's cooldown; the candle check of the Nightwatcher's Lantern; the fiery blade; the Ashlord's Rite,
which takes only burning or burn-husked bodies and on ascension grants Oath of Flame and the Greater Fire Cascade, doubles Volcano Blast's
chain, shortens its beam and cooldown, cuts Nightwatcher's Rebirth's cooldown and gives the fire, bomb, breath, cold, heat and pressure
immunities), `magic/ash_jaunt.dm`, `magic/fire_blast.dm` (the charged chain beam, its blast effect and the fire beam that burns whoever
walks through it, the Scorched Mantle's empowered cast), `magic/nightwatcher_rebirth.dm` and `magic/ash_ascension.dm` (Oath of Flame's
fire ring, both fire cascades and the unused Nightwatcher's Rite) whole, the ash mark (`status_effects/mark_effects.dm:74-94`), the
Vow of Destruction with the base heretic passive (`status_effects/heretic_passive.dm:1-135`), the sickly blade whole
(`items/heretic_blades.dm:1-100`; its shatter-to-safety, the stun for a stranger who swings it, the signals the knowledges listen to),
the Scorched Mantle with its flame toggle (`items/heretic_armor.dm:102-211`), the Nightwatcher's Lantern whole
(`items/heretic_lantern.dm`: the pulse that burns the eyes of who looks, weighed against nearby light and eye protection, and the trance a
long look can end in), the ash spirit (`mob/living/basic/heretic/ash_spirit.dm`) and the summons' base `Initialize` (death drops and the
heretic summon trait). The ash column is open (`ported_heretic_paths`, DV1455): the tree, the starting knowledge and the paths tab show it.
The roundstart ruleset stays as it was until the Path of Void lands. The first run of `determine_drafted_knowledge` showed a bad cast in
the draft's tier pick (the draft of a path had never run before), fixed. Tests: HereticAshPathTests 11, Meta HereticGameplayTests 1 more
(Volcano Blast and Ashen Passage through a client's action buttons).
**A17 c2** (the heretic's Path of Void and the heretic in the round). `knowledge/void_lore.dm` whole (the starting knowledge with its
sub-zero check and the grasp's silence and chill, Void Prison, the Hollow Weave and the ascension's cold check, the Seeking Blade's chill and
jump to a marked target, the Void Conduit ritual, and Waltz at the End of Time: the void loop, the station-wide void storm, the heretic's
own storm field, the cold, door and window damage around them, the turned-back bullets and the end with their death),
`magic/void_phase.dm`, `void_pull.dm` and `void_cold_cone.dm` (with `spells/spell_types/cone/cone_of_cold.dm`, which it needs),
`structures/void_conduit.dm` whole, `status_effects/void_chill.dm` whole, the void mark and the void passive, `items/voidballd.dm` whole
(the orb, the prison status, the closing ball), the Hollow Weave and the void cloak with its hood and its pockets
(`items/heretic_armor.dm:1065-1252`, `datums/storage/subtypes/pockets.dm:220-250`), `datums/proximity_monitor/fields/void_storm.dm`,
the heretic alternate appearance and `issnowturf`. The void blade, the storm weather and the loops were data only and live already. The
void column is in `ported_heretic_paths` (DV1455, now ash and void). The roundstart ruleset "Roundstart Heretics" is live with tg's
weight 3 and minimum population 30 (DV346 no longer lists it). Tests: HereticVoidPathTests 9, Meta HereticGameplayTests 1 more (Void
Pull through a client's action button) and HereticRoundstartGameplayTests 1 (the ruleset forced from the Dynamic panel makes a heretic),
DynamicTests moved the heretics to the live list.

**A17 d1** (the heretic's Path of Rust). `knowledge/rust_lore.dm` whole (Blacksmith's Tale and its grasp, Leeching Walk, the rust armour,
Rust Construction, Aggressive Spread, the rust blade upgrade, Rust Charge, Entropic Plume and the rust ascension with its spreading
rust), `magic/rust_charge.dm`, `rust_construction.dm`, `rust_wave.dm` and `aggressive_spread.dm`, `elements/rust.dm` whole with the
`rust_turf` and `rust_heretic_act` sites of the walls (plain, reinforced, titanium, plastitanium, concrete), floors, windoors and
machines, the rust mark and the rust passive, the rust blade, the rust robes (`items/heretic_armor.dm`), the rust sower and its
reagent (`items/heretic_grenade.dm`), the rust walker (`basic/heretic/rust_walker.dm`) and the rusting painting's tile rust. A rusted
floor turns into plating that is rusted in the same call, as tg does. The rust column is in `ported_heretic_paths` (DV1455, now ash,
void and rust). The cult's item dispenser and harvester rust reactions were ported with A18 b.
Tests: HereticRustPathTests 8 (seeds 19630-19637), Meta HereticGameplayTests 1 more (Aggressive Spread through a client's action
button, seed 19638), HereticTests moved to three open paths. Next: d2 (the flesh path).

**A17 d2** (the heretic's Path of Flesh). `knowledge/flesh_lore.dm` whole (Principle of Hunger: the grasp makes a ghoul of a dead player
up to its limit; the Imperfect Ritual's voiceless dead; Knit Flesh; the flesh armour; the bloody blade upgrade; Raw Ritual; the Lonely
and Priest's rituals; the ascension that triples the ghoul limits and grants Shed Form), `magic/flesh_surgery.dm` (Knit Flesh: hold,
mend and swap organs, mend a summon or a minion), `magic/flesh_ascension.dm` (Shed Form: mortals in sight are scared, the caster
becomes Armsy, and turns back with the length the worm grew to), `magic/manse_link.dm` and `magic/expand_sight.dm`, the flesh mark
and passive, the bloody blade, the writhing embrace robes, the summons (`basic/heretic/flesh_worm.dm`: Armsy, a chain of mobs each
following the one in front and dying with the head, eating arms to heal and grow; `raw_prophet.dm` with its ascended and ruins
variants; `flesh_stalker.dm`) and the wheel element and focused attacker component they use. Their sprites are tg's own, drawn per
segment. The flesh column is in `ported_heretic_paths` (DV1455, now ash, void, rust and flesh). tg's `organ_flags &
ORGAN_VITAL|ORGAN_UNREMOVABLE` precedence bug, which refuses every organ swap, is fixed to the intent (DV1461). Converter: Armsy's
`back` link is held as the segment behind it, not as a typepath. Tests: HereticFleshPathTests 10 (seeds 19640-19649), Meta
HereticGameplayTests 1 more (Knit Flesh through a client's action button, seed 19649). Next: e (the blade and cosmic paths).

**A17 e1** (the heretic's Path of Blades). `knowledge/blade_lore.dm` whole (The Cutting Edge: the grasp stabs a victim from behind for a
short paralysis and ten damage, its mark locks the victim in the area it was made in until it is triggered and a triggered mark gives
the heretic one orbiting knife; Stance of the Torn Champion; the Shattered Panoply; Empowered Blades, which infuse the grasp into the
sundered blades and follow a blow with the other hand's blade; Furious Steel's and Wolves Among Sheep's knowledges; the Maelstrom of
Silver: a recharging ring of eight knives, stun shrugging and bonus blade damage that heals), `magic/realignment.dm` (the spell whose
cooldown grows with each cast, its effect and alert), `magic/furious_steel.dm` (the pointed spell: three orbiting knives that block
blows and are fired one at a time as projectiles), `magic/wolves_among_sheep.dm` with `proximity_monitor/fields/heretic_arena.dm` whole
(the rose stone arena as alternate appearances, banished airlocks, the indestructible rim, the imperfect blades handed to the trapped,
the tracker and its crown, the victor's way out), the blade mark and passive (the riposte and the safe landing), the protective knives
(`status_effects/buffs.dm`) with `knife_effect.dm`, the sundered and imperfect blades, the Shattered Panoply and its magic knives.
The blade column is in `ported_heretic_paths` (DV1455, now ash, void, rust, flesh and blades). tg's passive took the weapon and the
target of the pre-attack signal the wrong way round, so a brave foe was never counted: the arguments are taken in the order they are
sent (DV1462). Tests: HereticBladePathTests 10 (seeds 18800-18809), Meta HereticGameplayTests 1 more (Furious Steel through a client's
action button, seed 18805).

**A17 e2** (the heretic's Path of Cosmos). `knowledge/cosmic_lore.dm` whole (Eternal Gate: the grasp puts a star mark on the victim and
a cosmic field under the heretic; Cosmic Runes, the Starwoven Cloak, Star Blast, Star Touch, the cosmic blade upgrade with its
three-target combo, Cosmic Expansion and Creators' Gift with the Star Gazer and the action that swaps its player), `magic/cosmic_runes.dm`
(two linked runes: invoking one teleports the user, a pulled thing for a heretic, and everyone starred who stands on it; a third cast
replaces the oldest), `magic/cosmic_expansion.dm` (a 5x5 domain of fields and a star mark on creatures up to seven tiles away; the
ascended spell adds the outer ring), `magic/star_blast.dm` (the unstoppable disk; selecting the spell again teleports to it and pulls
the heathens near both places into fields), `magic/star_touch.dm` with its beam status, the cosmic fields (`forcefields.dm:98-215`) and
their trails (`effect_trail.dm`), the star mark (`status_effects/debuffs.dm`), the cosmic mark and passive, the cosmic sickly blade and
robes, the visuals (`cosmic_effect.dm`), the three duds the fields cause (a grenade, a transfer valve and a syndicate bomb near an
active field), and the Star Gazer (`basic/heretic/star_gazer.dm`: the 6000-hit-point flying summon that leashes to its master, the laser
that charges for three seconds and then burns, pulls and dusts everything in its twenty-tile line, the recall action, the ghost poll for
its player) with the death-linked component, the death explosion and AI target-on-damage elements and the open-commands action. The
cosmic column is in `ported_heretic_paths` (DV1455, now ash, void, rust, flesh, blades and cosmos). The Star Gazer is not see-through
for the camera behind it (DV1463). Tests: HereticCosmicPathTests 8 (seeds 18810-18817), Meta HereticGameplayTests 1 more (Cosmic Rune
through a client's action button, seed 18818); the roundstart test now pins the lock path as not ported. Next: f (the lock and moon paths).

**A17 f1** (the heretic's Path of Knock). `knowledge/lock_lore.dm` whole (A Steward's Secret: its grasp casts without a word and rolls the
victim's jumpsuit down, the secondary grasp unbolts an airlock, authenticates a terminal, unlocks a turret control, frees an exosuit and
throws its pilot out, and with the passive's last level keeps most of its charge; Key Keeper's Burden, Concierge's Rite, the Opening
Blade, Caretaker's Last Refuge and the ascension that tears a rift to the Labyrinth), `items/keyring.dm` whole (the Eldritch Card that
eats IDs and links a pair of doors with portals: a heretic goes through, a heathen lands on a random airlock and is battered; Ctrl-click
inverts them), `items/labyrinth_handbook.dm` whole (the barrier of paper only a heretic passes, five charges that come back),
`magic/burglar_finesse.dm`, `magic/caretaker.dm` with the refuge status (`status_effects/buffs.dm:290-345`: translucent, intangible,
no hands or spells, cancelled by a null rod), `magic/ascended_shapeshift.dm` (the four summons, stronger and bigger, tearing walls),
`structures/lock_final.dm` (the rift that polls the ghosts, turns each into a random eldritch monster in the heretic's faction and
closes when the heretic dies, with its destabilising tear), the lock mark (the victim's access is refused), the Open Invitation passive
(shock immunity, cheaper shop, x-ray, the grasp that keeps its charge), the key blade (a crowbar), the Shifting Guise (digital camo, quiet
steps, unknown face and voice; a stranger who wears it drops everything) and the fire shark (`basic/heretic/fire_shark.dm` with
`death_gases.dm`: the small plasma-bleeding flier). The lock column is in `ported_heretic_paths` (DV1455, now ash, void, rust, flesh,
blades, cosmos and knock). The ascended forms are not see-through for the camera behind them (DV1463). Tests: HereticLockPathTests 9
(seeds 18820-18828), Meta HereticGameplayTests 1 more (Caretaker's Last Refuge through a client's action button, seed 18829); the
roundstart test now pins the moon path as not ported. Next: f2 (the moon path).

**A17 f2** (the heretic's Path of Moon: every path is in). `knowledge/moon_lore.dm` whole (Moonlight Troupe: its grasp hides the heretic for 15 seconds, drives the victim's sanity down 30 and gives a moon delusion, and the starting knowledge adds the empathy component; the moon blade's upgrade of hallucination, sanity and brain damage; the ascension that turns about a fifth of the awake crew on the station into amulet-bearing lunatics, bursts the mindshielded and cult-tied heads, and pulses madness around the Ringleader every life tick), `moon_lunatic.dm` whole (the lunatic and the Ringleader antagonists, their objective, the master tracking action `magic/lunatic_track.dm`), `magic/mind_gate.dm`, `magic/moon_parade.dm` (the projectile that leashes the people it passes through) and `magic/moon_ringleader.dm` (illusions that burst into confetti, stun and brain damage when a stranger hits them), `items/heretic_necks.dm:171-330` (the moonlight amulet: sanity damage, the berserk status, sleep for the mindshielded, a blade that deals no damage but pierces and channels the amulet, thermal sight), the moon robes with their health HUD (`items/heretic_armor.dm:529-840`: every blow becomes brain damage and the wearer dies once the brain is gone, head first), the moon mark, passive (brain regrowth, trauma and sleep immunity) and statuses (hide, converted, slept, parade). DV1455 is retired: `ported_heretic_paths` and its filters are gone, so the tree, the starting knowledge and AntagInfoHeretic offer all eight paths. tg kept: the robes' wearer line was a `replacetext` over the whole message list, so the attacker's name never reached it (the picked line is filled in here, DV1456); a heretic's spell is registered over its old signals when the knowledge moves to a new body, as a beheaded heretic's brain takes the mind (DV1213). Tests: HereticMoonPathTests 11 (seeds 18830-18839), Meta HereticGameplayTests 1 more (Ringleader's Rise through a client's action button, seed 18830); the roundstart test and the info window test now expect all eight paths. A17 is done.

**A23 a** (the space pirates). The antagonist and its team (`pirate.dm`: piratespeak, the crew's loot objective counted at the
cargo hold pad of the pirates' ship, the round-end report), the nine gangs (`pirate_gangs.dm`: the light pool of rogues,
silverscales, skeletons, Interdyne and the grey tide, the heavy pool of the IRS, Lustrous, the medieval warmongers and the
Siren Shimai with her false-flag threat and reveal), their outfits (`pirate_outfits.dm`), the sleepers (`pirate_roles.dm`: names
from `strings/pirates.json`, the medieval footsoldier's traits and dash, the warlord's hulk and gigantism, the siren's fish organs,
looks and hangover), the "Pirates" and "Pirates (heavy)" midround rulesets with the threat and ransom through the communications
console (paid, refused, underpaid and late answers), and the nine ships converted (`maps/shuttles/pirate/`). Dev verb `pirates`.
DV1484 (a world without the pirates' strings leaves the ship unnamed), DV1485 (the soft cap's flip without `usr`). The ships'
equipment, the exports, the cannons, the Hand of Midas and the deathmatch loadouts are part b. Tests: PirateTests 8, the server's
PirateGameplayTests (Meta). Not-translated section 405.
**A23 b** (the pirates' gear). The rest of `pirate_shuttle_equipment.dm` (the shuttle scrambler siphoning the cargo budget, blockading
trade and jamming research; the loot locator; the pirates' exports of hostages, parrots, cash and holochips, sold at the cargo hold pad
through tg's CargoHoldTerminal window), `structures/cannons/` whole (the cannons with their balls, gunpowder or welding fuel and lit
fuse, the canister gatling, the pipe organ gun, the Ratvarian repeater and the improvised ballista with its spears and
`projectile_instance_drop`), the Hand of Midas with Midas Blight, and the deathmatch's lizard and felinid loadouts (live already, now
tested). Ice Box's mounted guns are the same types, live once Ice Box is converted. No new deviations. Tests: PirateGearTests 9,
CargoHoldTerminalWindowTests, PirateGameplayTests (Meta: the terminal's window and sale, a cannon fired). Section 405 is closed.

**A19 a** (the abductors' team, ship, consoles and gear). `abductor.dm` (the agent, scientist and solo scientist datums, the team with its experiment objective and round end), `abductee/` (the abductee and its random objectives, pulled from part b: the experiment machine needs them), `machinery/` except the gland dispenser (the console with its AbductorConsole window, the pad, the camera console whose eye is the far camera, the experiment machine with its ProbingConsole window), `abductor_structures.dm`, `abduction_outfits.dm`, `orderable_gear.dm`, `gland.dm`'s base, `abductor_clothing.dm` (the vest's disguise as a real appearance change, stealth, combat mode) and `abductor_items.dm` (gizmo, silencer, mental interface device, the baton's four modes with their icons, headset, machine beacon, agent headgear, alien omnitool and tools). `abductor_ships.dmm` is converted as a lazy template (`maps/templates/lazy_templates/`). The midround "Abductors" ruleset is live with tg's weights and minimum population. Tests: `AbductorTests` (core, 15), `AbductorWindowTests` (client windows) and the Meta gameplay test `AbductorGameplayTests` (the forced ruleset, the pair on the ship, the scientist buying at the console). No new deviations.

**A19 b** (the glands and the alien fittings). The 16 glands' effects (`glands/*.dm`; the base gland's `activate` is now an awaited proc, as the effects vomit, zap, teleport and add components), the gland dispenser with its GlandDispenser window (a coloured button per gland kind), the recall implant (home pad through the abductor's team console, else a random console; a 60 second cooldown), the abductor posters (only an abductor tears one, and only with a tool of toolspeed under 0.2), the guide's `click_alt`, the alien screwdriver's belt overlay, the alien plating (unbreakable, unburnable, no tile) and the alien floor's random look (dropped by the first import). The alien shrink bolt, the alien airlock, walls, floors, bed, closet and tables and the dimensional anomaly's alien theme were already live; the fat sucker and the server are on the bitrunning domain, not the ship, and are live. Every abductor surgery variant is live, so the scientist's `add_surgery` filter for inert operations is gone. Tests: `AbductorTests` (a case per gland family, the dispenser, the surgery, the implant, the bolt, the posters, the fittings), the GlandDispenser window and, in the Meta gameplay test, the scientist taking a gland from the ship's storage. No new deviations.

**A28. The Starfury battlecruiser, the highlander and the last sweep (done).** One part on branch a28. `antagonists/battlecruiser/` whole
(the team with its nuke objective, the crewman antagonist with the self destruct code), `summon_battlecruiser` (the ghosts' poll, the
Starfury loaded in empty space, a crew spawner filled per ghost, the announcement), the battlecruiser spawners (one chance per player),
the battlecruiser card and the communications console's branch for it. The Starfury's four shuttle maps and its template are converted
(the corvette and the three fighters load in their bays at round start). The highlander was live already (the antagonist, the controller,
the claymores, the admin's There Can Be Only One) and now has tests. Sweep: the ported `outfit_sanity` checks every outfit but the
deathmatch loadouts', the gimmick assistants' and the bitrunning domain's; the points of interest callers and the rulesets are all live;
the ruleset, points of interest, outfit and the card rows are closed. What stays (not-translated.md section 322): seven inert spells
and the crafting results of inert types. The converter's default run still refuses CTF's downtown map (two unknown helmets).
Tests: `BattlecruiserTests` (3), `HighlanderTests` (3), the gameplay test `BattlecruiserGameplayTests`. Shots: `battlecruiser` then a
ghost takes a spawner on the Starfury; a `spawn /obj/item/card/emag/battlecruiser` card used by a traitor on the console; a highlander
duel (`antag me /datum/antagonist/highlander` on two players). No deviations.
