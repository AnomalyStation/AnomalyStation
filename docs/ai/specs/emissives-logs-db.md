# Emissives, the game logs and statistics, the database: the plan (D446)

## 1. The emissives in tg and in the port

### 1.1 tg

- `code/__HELPERS/lighting.dm:2` `emissive_appearance(icon, icon_state, offset_spokesman, layer, alpha, appearance_flags,
  offset_const, effect_type = EMISSIVE_BLOOM)`: a copy of an icon state on `EMISSIVE_PLANE` (13, `__DEFINES/layers.dm:55`),
  with `EMISSIVE_APPEARANCE_FLAGS` (KEEP_APART, KEEP_TOGETHER, RESET_COLOR; `__DEFINES/lighting.dm:122`). Its colour is a
  matrix that writes the strength (alpha / 255) into one channel: red for bloom, green for no bloom
  (`__DEFINES/lighting.dm:88-89`), blue for specular (`:106`, cutoff `:109`).
- `lighting.dm:59` `emissive_blocker(...)` and `:36` `fast_emissive_blocker(atom)`: the same shape with a matrix that keeps
  only alpha (`_EM_BLOCK_COLOR`, `:114`). `:77` `partially_block_emissives`.
- `game/atoms_movable.dm:90`, `:170-203`, `:275-290`: every movable carries a blocker of its own shape by default
  (`EMISSIVE_BLOCK_GENERIC`), so a body in front of a glowing screen hides the glow.
- `_onclick/hud/rendering/render_plate.dm:159-175` (the emissive slate): the plane masks the lighting plane. Where an
  emissive pixel is, the sprite under it shows at full brightness in the dark; a blocker on a higher layer cuts it out.
  The bloom pipeline (`RENDER_PLANE_EMISSIVE_BLOOM`, `layers.dm:65-67`) adds a halo to the red-channel ones.
- In short: an emissive is a mask that says "these pixels ignore the dark", not a colour. 303 calls in 163 `.dm` files.

### 1.2 The port now (DV12)

- **Core.** No `emissive_appearance` or `emissive_blocker` exists in C# (the signatures are only in
  `docs/ai/specs/generated/slots.tsv:23954-23975`). A site keeps tg's line as a comment, and either a `Dm.Deferred` (80
  lines in 55 files) or nothing. Example: `src/Core/Tg/modules/power/apc/apc_appearance.cs:89-106`. 194 `DEVIATION(DV12)`
  lines in about 170 files. The movable's blockers are Deferred at `game/atoms_movable.cs:257`, `:265`, `:371`, `:381`;
  `update_overlays` (`:412-420`) already puts a non-null blocker first, as tg does.
- `mutable_appearance` exists and carries `plane` (`src/Core/DmShim/mutable_appearance.cs:17`, `:61`). The defines are all
  generated: `EMISSIVE_PLANE` (`Generated/Defines/__DEFINES/layers.g.cs:109`), the block kinds and effect types
  (`lighting.g.cs:176-226`).
- **Wire.** Nothing to add. An overlay entry already carries `Plane`, `ColorMatrix`, `Alpha`, `AppearanceFlags` and nested
  overlays (`src/Protocol/MessagesV2.cs:44-150`), and the server filters nothing by plane
  (`src/Server/Replication/AppearanceTables.cs:212-274`). Once Core makes the overlays, they reach the client as they are.
- **Client.** Sprites are composed on the CPU into one picture per appearance and direction
  (`godot/scripts/Shared/Icons/AppearanceCompositor.cs:74-160`). The picture is drawn on one billboard quad
  (`godot/shaders/picture_billboard*.gdshader`), as one prop-atlas entry (`prop_atlas.gdshader`), as a turf (`turf_kit`,
  `turf_glass`) or as an extruded held item (`extruded_picture.gdshader`). Planes only order layers there
  (`AppearanceCompositor.cs:421`, `:591`). **A plane-13 overlay today would be painted into the picture as a solid red
  or black shape.** So the client part must land with, or before, the first Core site.
- **What glows already, without overlays:** the billboard's `fullbright` (the whole picture: the point arrow, the
  singularity; `Render/Billboard.cs:113-130`); the lamp's glow sheet hard-coded from `lighting_overlay.dmi`
  (`MapRenderer.cs:2485-2517`, `Render/PropAtlas.cs:323-345`; `MapRenderer.cs:3060` names DV12); beams drawn unshaded
  (`Render/BeamSegment.cs`, DV77); Godot's glow is on in the presets that have it (`Render/Quality.cs:73`).
- **3D models.** A model's own light layers are authored: a GLB material named `...Overlay` or `...Emission`
  (`Shared/Models/ModelLightLayers.cs:12-34`, strength from glTF `emissiveFactor`, `GlbReader.cs:395-403`), switched on by
  `models.json`'s `glow` and `glowOverlays` when named tg overlay states are present (`ModelCatalog.cs:203-204`). Overlays
  of a model-drawn atom are read as state names (`MapRenderer.cs:1128`, `Render/OverlayStripper.cs`), not drawn. An
  emissive overlay has the same icon and state as its visible twin (`apcox-1` twice), so it would land in those state sets
  twice, and `TryBuildConsole` (`MapRenderer.Models.cs:387-391`) could take a blocker for the screen.

### 1.3 The design

1. **Core** translates `lighting.dm` whole into `src/Core/Tg/__HELPERS/lighting.cs` (with `GLOB.emissive_color`,
   `em_block_color`), then each site gets tg's own line back (`. += emissive_appearance(...)`).
2. **The movable's own blocker (EMISSIVE_BLOCK_GENERIC and UNIQUE) stays out, as a new deviation.** In 3D the depth
   buffer already hides a glow behind a body or a crate. That blocker would add one overlay to almost every movable's
   appearance: more table entries and traffic for nothing. Blockers *inside* one appearance stay (a crack over a screen,
   worn clothes over a glowing body part, the airlock's), because they mask within the same picture.
3. **The client** splits every composition into the picture and an **emission mask**. Overlays whose true plane is 13
   (`FloorLayers.TruePlane`, multi-z offsets) are not painted into the picture. An emissive adds its alpha times its
   matrix strength to the mask; a blocker multiplies the mask by (1 - its alpha) where it sits; later layers win, as tg's
   layer order. The mask exists only for appearances with an emissive, cached beside the picture.
4. **The shaders** read the mask. Where it is on, the pixel shows its own colour unlit (`EMISSION = albedo * mask`).
   tg's bloom kind (red channel) gets a gain above Godot's glow threshold, so it gets a halo where the preset has glow;
   the no-bloom kind is just unlit; the specular kind (blue) brightens only where the pixel is lit above tg's cutoff.
   The billboards get a mask sampler; the prop atlas a mask page; turfs and the extruded held picture the same.
5. **Models** take plane-13 entries out of their state sets (`OverlayStates`, `TryBuildConsole`, `OverlayParts`, the live
   frames) into a separate set of emissive states, which `glowOverlays` may match. A model's authored emission stays the
   art. A model whose tg sprite glows but whose model has no emission part gets a row in `required-models.md`.
6. **No new bytes on the wire.** A "no new bytes" protocol bump (118, as 116 was) keeps an older client, which would draw
   the red shapes, from joining a server that sends them.
7. Each package proves its glow with a scripted dark-room shot (`--screenshot-after`, the lights out), not by clicking.

## 2. The logs, the statistics and profiling in tg and in the port

### 2.1 tg

- `code/__HELPERS/logging/` (23 files): `log_game`, `log_attack`, `log_combat`, `log_say`, `log_admin`, `log_mapping` and
  the rest, each into a category of the log holder (`modules/logging/log_holder.dm:113` `init_logging`, `:281` `Log`).
  The categories write readable `.log` files and JSON twins under `data/logs/YYYY/MM/DD/round-N/`
  (`game/world.dm:227-245` `SetupLogs`). `config/logging.txt` switches about 35 categories on as tg ships it.
- Per mob: `mob.log_message` fills `mob.logging` for the admins' individual logging panel; `investigate_log` for the
  investigate verb; `admin/verbs/getlogs.dm:1`, `:4` Get Server Logs and Get Current Logs (BYOND's file browser).
- Round end: `__HELPERS/roundend.dm:9-12` `gather_roundend_feedback` (`round_end_data.json`), `:385`
  (`round_end_data.html`).
- **SSblackbox** (`controllers/subsystem/blackbox.dm`): `record_feedback` (`:231`, tallies, nested tallies, associative
  and text data; `find_feedback_datum` `:167`) collects the round's statistics in memory; `FinalFeedback` (`:81`) and
  `Seal` (`:119`) write them to the database's `feedback` table at round end. Also `CheckPlayerCount` (`:40`,
  `legacy_population`), `LogBroadcast` (`:128`), `ReportDeath` (`:317`, `death`), `ReportCitation` (`:368`, `citation`),
  `ReportManifest` and `ReportRoundstartManifest` (`:420-437`, `manifest`). tg shows none of it in game: the community
  reads it from the database with outside tools.
- **Profiling**: `SStime_track` (`controllers/subsystem/time_track.dm:44`: a `perf-N-map.csv` in the round's folder),
  `SSprofiler` and `SSinit_profiler` (BYOND's `world.Profile` to JSON), `SSoverlays`' stats, BYOND's line profiler and
  Tracy.

### 2.2 The port now: most of the logging is done

- Every `log_*` helper is translated (`src/Core/Tg/__HELPERS/logging/*.cs`, 21 files; the PARTIAL headers at
  `_logging.cs:12` and `admin.cs:12` are stale). `mob.log_message` (`mob.cs:31`), the individual logging panel
  (`modules/admin/verbs/individual_logging.cs`), investigate (`modules/admin/admin_investigate.cs`) and the log holder
  with its View Round Logs window (`modules/logging/log_holder.cs`, client `Shared/Tgui/Interfaces/LogViewer.cs`, DV1040)
  are live.
- The host mounts `data/logs/` on `LOGS` (`src/Server/ServerHost.cs:340-345`, `RoundLogFiles.cs`, DV705), in tg's
  layout. **But the shipped `config/server.txt:168` has `#LOGS`, off**, and the host writes only six logging flags
  (`TgLoggingText`, `ServerHost.cs:603`). So attack, admin, PDA, uplink, access and the other categories are disabled
  even with `LOGS` set (`log_holder.cs:248-258`).
- Not there: `get_current_logs` and `get_server_logs` (`getlogs.dm`, not translated, no register row found), the
  zone-select log, `suicide_log` in the stealth box, the mapping logs of a few sites, `round_end_data.json`, the
  revision line of the runtime log.
- **SSblackbox**: `blackbox.cs` keeps the playtime (`update_exp`, `:71-97`) and the ticket log (`LogAhelp`, `:60`).
  `record_feedback` (`:121`) is a bare Deferred: **215 live calls in 135 files already call it**. No feedback datum, no
  `Seal`, no statistics written anywhere. `ReportDeath`, `ReportCitation`, the manifest reports and `LogBroadcast` are
  comments at their callers (`security.cs:274-322`, `warrant.cs:166`, `manifest.cs:51`, `death.cs:79`).
- **Profiling**: tg's three profiling subsystems are absent (`statpanel.cs:15`, DV205). The host has its own
  (`src/Server/StepProfiler.cs`: each tick's pieces, each subsystem's fire and init; `Metrics.cs`, `--metrics FILE`).
  `log_perf` and `GLOB.perf_log` exist but nothing starts them.

## 3. The database in tg and in the port

### 3.1 tg

`SQL/tgstation_schema.sql`: 38 tables in MariaDB through rust-g (`controllers/subsystem/dbcore.dm:250` `Connect`,
`:325-350` the round row). The player row and its age (`modules/client/client_procs.dm:661` `set_client_age_from_db`,
`:735` the insert with BYOND's `account_join_date`), the connection log (`:784`), playtime (`modules/jobs/job_exp.dm:67`,
`:75`), bans (`modules/admin/sql_ban_system.dm`), messages, polls, the library, achievements, tickets, the round row with
its commit and the escape shuttle's name (`controllers/subsystem/ticker.dm:309-322`,
`modules/shuttle/mobile_port/variants/emergency/emergency.dm:136`), the admins' tables (`admin`, `admin_ranks`,
`admin_log`).

### 3.2 The port now: most of it is built (D76, D275)

- **Engine**: SQLite through Microsoft.Data.Sqlite (`src/Server/Anomaly.Server.csproj:15`), `DATABASE
  data/anomaly.sqlite` **on in the shipped config** (`config/server.txt:147`). Six migrations
  (`src/Server/Admin/ServerDatabase.cs:24-282`, `PRAGMA user_version`) with tg's names and columns: `round`, `player`,
  `ban`, `messages`, `library`, `library_action`, `known_alts`, `ticket`, `role_time`, `role_time_log`, the four `poll_`
  tables, the four sticky ban tables, `ipintel`, `ipintel_whitelist`, `achievements`, `achievement_metadata`,
  `fish_progress`, `pda_themes_progress`, `tutorial_completions`.
- **Missing tables**: `feedback`, `legacy_population`, `death`, `manifest`, `citation`, `connection_log`, `admin`,
  `admin_ranks`, `admin_log`, `schema_revision` (and `discord_links`, `admin_connections`, `telemetry_connections`, which
  serve TGS, 2FA and BYOND's telemetry: not ported).
- **The access layer** is already D447's: `SSdbcore` is inert (`dbcore.cs:12-36`; `Connect` reports no connection), and
  tg's queries are answered with tg's SQL text, rewritten where MySQL-only, through host seams:
  `Infrastructure/RoundDatabaseSeam.cs` (the round id is SQLite's row id, `ServerDatabase.cs:362`),
  `Infrastructure/AdminSqlSeam.cs` (about 60 queries: messages, known alts, role bans, tickets, playtime, polls, sticky
  bans, ipintel, achievements, the join date), the library's seam. Translated callers test `admin_sql() != null`
  (`sql_message_system.cs:42`). A shared MariaDB later is another implementation of these seams.
- **What survives a restart today**: bans, notes, polls, the library, achievements, tickets and the round id (database);
  characters (`PLAYER_SAVES`), pets (`NPC_SAVES`) and SSpersistence (`PERSISTENCE_SAVES`, `src/Server/PersistenceFiles.cs`,
  D381: JSON files at tg's paths) are files and stay files. Playtime is kept only with `USE_EXP_TRACKING`, off as in tg
  (`config/server.txt:190`; tg's `config/config.txt:68`).
- **Identity today**: the ckey is `ckey(name)` (`ServerHost.Network.cs:79`). The first connection of a name claims it
  with a 128-bit token in `player.token` (D275). With `HUB_KEY`, a launcher token is required and supplies the name
  (`src/Server/LoginToken.cs:37` reads `sub` and `name`, but the server keeps only the name).
- **The player's age**: the row is written on connect (`ServerHost.Network.cs:163-166`); `player_join_date` is filled
  (`client_procs.cs:462`); `player_age`, the related accounts and `account_age` stay -1 or "Requires database"
  (`client_procs.cs:456-481`, the Deferred at `:459`).
- **Privacy**: D67 says IP addresses are not stored by default. The port stores the player's last address in `player.ip`
  and in bans (DV194, tg's IP ban) and the access logs would write it. Question 1.

## 4. Rules

- As every campaign: tg first (D86); the mechanic with its visuals (D142); no silent narrowing (D29); core tests with the
  package's seeds; a server test where the work is the host's; a scripted real-client shot for each visual package
  (`--dev-after`, `--screenshot-after`, never clicking); the registers (not-translated.md, live-partial.txt, the
  inventory rows matched by their whole site text, `DEVIATIONS.md`); a CHANGELOG line when a player or a host sees it;
  one squashed commit; `helper-rules.md` binds.
- **E1 lands before any other emissive site.** It carries the client's mask and the model filters with the helper, and a
  few pilot sites. After E1, any package of any group that translates tg code with an emissive writes tg's line, not a
  DV12 comment (computer A's group 4 included: the heretic's and the voidwalker's files have emissives).
- **One migration at a time.** L2, DB1 and DB2 each add one numbered migration to `ServerDatabase.cs`; they run one
  after another, never side by side.
- **Each package greps its own files.** The inventory rows are what is counted, but a package also changes the
  comment-only DV12 sites (no Deferred, no row) in the files of its area: `grep -rn DV12` in its folders.

## 5. Packages (in order)

| Id | What | Rows | Size | Depends on | Status |
|---|---|---|---|---|---|
| E1 | The emissive foundation: helper, client mask, models, pilot sites | 14 | 1.5 d | - | done (branch e1; the turf shaders moved to E5) |
| E3 | Engineering, atmospherics, power, transport | 15 | 1 d | E1 | done (branch e3) |
| E2 | Station machines, displays and service machines | 11 | 1 d | E1 | done (branch e2; the tram's s163 row left to E3) |
| E4 | Bodies, organs and worn things | 18 | 1.5 d | E1 | planned |
| E5 | Floors, decals and effects | 17 | 1 d | E1 | planned |
| E6 | Creatures, items, furniture; the DV12 sweep | 31 | 1.5 d | E1-E5 | planned |
| L2 | The blackbox: the round's statistics in the database | 18 | 1.5 d | L1 | done |
| L3 | Profiling: the time track, the profilers' files, the overlay stats | 5 | 1 d | L1 | done |
| L1 | The round logs on: every category, the log windows, the small log sites | 21 | 1 d | answers Q1, Q2 | done |
| DB1 | The launcher account as the key; first seen and the player's age; the connection log | 1 | 1.5 d | L2 (migration order), answers Q3, Q4 | done (see section 11) |
| DB2 | The round's row, the admins' tables, the last tables; the restart test | 5 | 1 d | DB1 | done (see section 11) |

E: 106 rows (105 of section 5's DV12 count, plus `cursed_slot_machine.dm:55`, filed under DV12 and DV499), about 7.5
helper-days. L: 44 rows (43 distinct: row 499 is split between L1 and L2), 3.5 days. DB: 6 rows, 2.5 days. In all about 13.5 helper-days. The row numbers below are
line numbers of `leftovers-inventory.tsv` on 2026-12-15 (the file loses rows as packages land; match by the site text).

Section 5's "43" logs rows and "14" database rows were counted by reason text; the lists below are by site, so they
differ. Rows that stay class C are in section 8.

### E1. The emissive foundation (1.5 d)

- **Core**: `__HELPERS/lighting.cs` (tg's four procs, the two globals); tg's lines back at the pilot sites: the light
  switch (`lightswitch.dm:71`), the buttons (`buttons.dm:118`), the APC (`apc_appearance.dm:50-61`, five), the lamp
  (`lighting/light.dm:194`). The movable's generic and unique blockers (`atoms_movable.dm:172-302`, five rows) close as
  the new DV (1.3, point 2); `update_emissive_block` returns null by it.
- **Client**: the mask in `AppearanceCompositor` (point 3); the billboard, prop-atlas, turf and extruded-picture shaders
  read it (point 4); `fullbright` stays for the point arrow and the singularity; the lamp's hard-coded glow sheet
  (`TryLitLibraryPicture`) gives way to the replicated emissive, and the lamp must look as the owner accepted it (D288;
  compare before and after shots). The model filters (point 5). `hud.dm:109` (the emissive plane master) closes here.
- **Protocol**: version 118, no new bytes (point 6), its paragraph and `protocol.md` section.
- **Measure**: the appearance table's size and the first-join bytes on MetaStation before and after (`tools/` bench).
- **Tests**: core: `emissive_appearance` gives tg's plane, flags and matrix for each effect type and alpha; an APC's
  overlays hold the emissive twins. Client: a compositor test (an emissive over a sprite gives a mask where the state's
  pixels are; a blocker above cuts it). Shot: a dark room with an APC, a light switch and a lamp.
- **Rows**: 12-16, 50, 51, 65, 78-83.

### E2. Station machines and displays (1 d)

- Doors (`firedoor.dm:662`, the airlock's blocker `airlock.dm:34`), computers (`_computer.dm:84`), the incident displays
  and the other displays (status displays, the newscaster with its crack blocker, the requests console, the fire alarm,
  the security camera, holograms, the turret controls, the AI core, the bar sign, ecto sniffer, wall healer and vitals:
  comment-only sites of their files), vending (`_vending.dm:396`), hydroponics and the biogenerator (revisit DV933), the
  chem master and separator, the kitchen machines and the smartfridge, the vat grower, the holodeck items, slot and
  roulette machines, the cabinet, rectifier and signs of s163. Revisit DV1358 (the hologram's twins).
- Computers drawn as models: their screens already glow by `ModelRules.Screen`; check the model filter leaves them as
  they are.
- **Shot**: a dark bridge or a dark hall with a computer, a vendor and a status display. **Rows**: 55-57, 504, 524, 555,
  586, 621, 761, 783, 787.

### E3. Engineering, atmospherics, power, transport (1 d)

- The meter, `components_base`, the thermomachine, the air alarm (`_air_alarm.dm:570`), the supermatter's masks (revisit
  DV92, whose `sm-emissive` already plays as a shader parameter on the model), the recharger, the space heater with its
  blockers, the turbine and the circulator, the shield generators and the holofield, the HFR parts, the SMES, the port
  generator, solars, the emitter, the manufacturing machines, the elevator's panel and indicator, the tram's displays,
  signals and controls, the gateway, the mining weather monitor.
- **Shot**: the engine room dark (SMES, emitter, meters). **Rows**: 52, 92, 93, 103, 122-125, 444, 466, 506, 507, 509,
  510, 801.

### E4. Bodies, organs and worn things (1.5 d)

- The worn overlays (the hazard vest's and the fire suit's reflective stripes as specular, the atmos welding hardhat, the
  job suits, the winter coats, `clothing.dm:669`), the body parts' emissive overlays and their blockers
  (`_bodyparts.dm:1386-1513`, `carbon_update_icons.dm:343`, `:360`), eyes and ears organs, the cybernetic implants'
  glow, the alien's (`adult_update_icons.dm:68-97`), `living.dm:1930`, the ethereal's suits and uniform, the cerulean
  (revisit DV590), the kheiral cuffs. The mob's billboard is composed from its layers, so the mask comes for free there;
  the held item's extruded picture and the first-person view model hands (`Hud/ViewModel.cs`) need it read.
- `antagonists/changeling/powers/mutations.cs` has a DV12 site: change it after computer A's A27 (blood worms touch the
  changeling's powers) or merge the one line by hand.
- **Shot**: a dark corridor with a player in a hazard vest and an ethereal. **Rows**: 98-101, 106, 109-111, 133,
  137-141, 286-288, 738.

### E5. Floors, decals and effects (1 d)

- Turfs: minerals (`minerals.dm:216`), the glass floor, the fancy floors, lava, lattice, the tiles of `tile_types.dm`;
  the turf shaders (`turf_kit`, `turf_glass`) read the mask: moved here from E1, which had no turf site (the lead, 2026-12-15). Decals: glowing blood (`cleanable/blood.dm:122-758`, `elements/decals/blood.dm:40`),
  ants. Effects: the beam's segments (revisit DV77), the flux anomaly, the telegraph, the hallucination's eyes in the
  dark (C4-checklist row), the gravity field, burning mobs' `fire_stacks.dm:299`, the flora and holosigns.
- **Shot**: a dark maintenance corridor with glowing blood and a lit glass floor. **Rows**: 11, 19, 24, 25, 32, 33,
  46-48, 214, 216, 219, 441, 446, 476, 530, 685.

### E6. Creatures, items, furniture; the DV12 sweep (1.5 d)

- Creatures: the Lavaland fauna (watcher, goldgrub, lobstrosity, goliath, bileworm, tendril, brimdemon, legion and its
  brood, the megafauna legion), the netguardian, the statues' eyes, the fish (`air_space`, `rift`), the fish analyzer,
  ash flora. Items and furniture: closets and crates, chairs, beds' brakes and the operating table, the puzzle pieces,
  the light replacer, the mining radio and the candela beacons, the medbot, the AI card and the pAI card, the bins.
- **The sweep**: no `DEVIATION(DV12)` line left in `src/Core/Tg` but the movable's own blocker (E1's DV); DV12 marked
  retired in `DEVIATIONS.md`; `replication.md:448`'s `blocks_emissive` line updated.
- **Shot**: Lavaland at night with a watcher and a goliath. **Rows**: 34-36, 38, 39, 43, 114-117, 119, 120, 146-157,
  161, 477, 536, 551, 612, 792, 799.

### L1. The round logs on (1 d)

- **Config**: the host writes tg's `logging.txt` flags as tg ships them (about 35, `config/logging.txt`), from its own
  `config/logging.txt` when the host has one; `LOGS` on in the shipped `server.txt` (Q2); addresses in the logs by Q1.
- **Admin windows**: `get_current_logs` and `get_server_logs` (`getlogs.dm`) as a window that lists the round's (or all
  rounds') log files and shows one read-only, bounded as DV1040; no download (BYOND's file transfer). The existing View
  Round Logs, individual logging and investigate windows read the newly enabled categories with no change.
- **Small sites**: the revision line of the runtime log (`world.dm:263`, from the port's version and commit, not TGS);
  the zone-select log (`screen_objects.dm:829`, `keybinding/mob.dm:159`); `suicide_log` (`stealth_box.dm:58`); the
  mapping logs (`decal.dm:16`, `datum_pipeline.dm:107`, `_air_alarm.dm:722`, `:725`, `air.dm:456`); `debug_world` of the
  explosion (`explosions.dm:470`); `round_end_data.json` (`roundend.dm:9-12`); the newscaster's json (s171); the talk
  logs of the PDA (s233) and the explosion causes (s174, s225); `log_silicon` and the bots' admin logs (s109); the
  replica pod's investigate log (s119); the manifest log's antag roles (s79); the photo's picture in the log folder
  (`newscaster_data.dm:275`, by DV1171's client picture path).
- **Tests**: server: one round with `LOGS` writes `attack.log`, `admin.log` and `round_end_data.json` in tg's layout.
  **Rows**: 5, 8, 45, 59, 71, 121, 126, 127, 181, 187, 218, 489, 499 (the talk-log part), 537, 556, 633, 638, 711, 736,
  948, 977, plus the getlogs verbs (no row; check B21 and B23's verb lists).

### L2. The blackbox (1.5 d)

- `blackbox.dm` whole: `/datum/feedback_variable`, `find_feedback_datum`, `record_feedback` and its recursion,
  `Initialize`'s versions, `CheckPlayerCount`, `FinalFeedback`, `Seal`, `LogBroadcast`, `ReportDeath`, `ReportCitation`,
  `ReportManifest`, `ReportRoundstartManifest`; their callers' comments turned back into tg's calls (`security.cs`,
  `warrant.cs`, `manifest.cs`, `death.cs`, the robot's death). The 215 `record_feedback` calls need no change.
- **Storage**: migration 7 adds tg's `feedback`, `legacy_population`, `death`, `manifest`, `citation`, written through a
  new seam as the others. Without a database tg keeps the feedback in memory and writes nothing; so does the port.
- **Who reads it**: as tg, nobody in game; the host reads the SQLite file with any SQLite tool, by tg's columns.
- The site rows that are only `record_feedback`: `_anomalies.dm:102`, `door.dm:382`, `:391`, `keycard_authentication.dm:178`,
  `:190`, `leash.dm:182`, `explosions.dm:375`, `air.dm:609`, the malf module picker, the bar signs.
- **Tests**: core: tg's tallies, nested tallies and associative records give tg's JSON; a sealed blackbox refuses
  writes. Server: a round's end writes its `feedback` rows and a death writes a `death` row. **Rows**: 44, 53, 54, 96,
  97, 145, 182, 184, 186, 202, 483, 499 (the blackbox part), 618, 660, 665, 852, 853, 868.

### L3. Profiling (1 d)

- `SStime_track` translated: its `perf-N-map.csv` in the round's folder, with the time dilation from real time (the
  virtual tick usage of DV3 reads 0; the host's `StepProfiler` gives the real tick cost through a seam).
- `SSinit_profiler` and `SSprofiler`: BYOND's `world.Profile` is replaced by `StepProfiler`'s numbers (each subsystem's
  init and fire cost) written in tg's JSON shape at tg's paths and times (a DV: subsystems, not procs).
- `SSoverlays`' stats (`overlays.dm:67-86`, `STAT_LOG_ENTRY`) and the Display Overlay Log verb.
- **Tests**: server: a round with `LOGS` writes the perf CSV and `init_profiler.json`. **Rows**: 188-190, 826, 905, and
  the time track's statpanel note (DV205 revisited).

### DB1. The launcher account as the key (1.5 d)

- **D447 in practice**: tg's tables stay keyed by `ckey`, as the world and `admins.txt` know a player by it. The player
  row gains `account_id` (the hub token's `sub`, unique). On a server with `HUB_KEY` a ckey belongs to the account that
  first joined with it: a token whose `sub` differs from the row's is refused as a name already held, so every row
  keyed by that ckey is the account's. The name stays what is shown. A server without the hub keeps D275's typed name
  and token; its bans are local. tg's IP check stays (the ban by address, DV194); the computer id stays empty.
- `set_client_age_from_db` whole (`client_procs.dm:661`): the first seen, `player_age` in days, related accounts by
  address; `account_age` and `account_join_date` by Q4; the new-player notices (`:530-553`) and
  `USE_ACCOUNT_AGE_FOR_JOBS` work from it.
- Migration 8: `connection_log` (`client_procs.dm:784`), `player.account_id`, tg's `player` columns the port lacks
  (`accountjoindate`, `lastadminrank`).
- Playtime by Q3.
- **Tests**: server: a hub login claims a key and a second account with the same name is refused; a ban on the account
  holds across a restart; a new player's age is 0 and the admins get tg's notice. **Rows**: 168, and DV194's age part.

### DB2. The round's row and the last tables (1 d)

- The round row as tg fills it: the commit hash (`ticker.dm:309-322`), the escape shuttle's name (`ShuttleDBStuff`,
  `emergency.dm:136`), the end state (`dbcore.dm:350`).
- Migration 9: tg's `admin`, `admin_ranks`, `admin_log` and `schema_revision` tables, empty, for B15's permissions panel
  (DV193 stays until B15).
- `SSdbcore`'s status (`stat_entry`, `IsConnected`) shows the host's database honestly; `Connect` keeps reporting no
  rust-g connection, so no untranslated `NewQuery` path wakes up (section 7).
- **The block's acceptance test** (D446's "survive a restart"): a server test that stops and starts the server on the
  same files and finds the ban, the playtime, a note, a poll, the round counter and a painting where they were.
- **Rows**: 259, 498 (the tables part), 776 (closes as the seam DV), 976, 978.

## 6. Files each package touches, and computer A's group 4

| Package | Own areas | Shared with others |
|---|---|---|
| E1 | `__HELPERS/lighting.cs`, `atoms_movable.cs`, `AppearanceCompositor.cs`, the picture, prop, turf and extruded shaders, `MapRenderer` model rules, `Protocol/ProtocolVersion.cs` | the APC, the light, the light switch |
| E2 | machinery files of each department | B35-B38's department files |
| E3 | atmospherics, power, transport, supermatter | B37 (engineering) |
| E4 | clothing, bodyparts, organs, carbon icons, `Hud/ViewModel.cs` | changeling powers (A27), surgery and organs (A19) |
| E5 | turfs, decals, effects, `beam.cs` | - |
| E6 | Lavaland fauna, items, structures | medbot (B36), AI card (B38) |
| L1 | `ServerHost.cs` config text, `config/`, `world.cs`, `getlogs.cs`, small log sites | - |
| L2 | `blackbox.cs`, `ServerDatabase.cs` migration, a seam | `security.cs`, `warrant.cs` (B35) |
| L3 | `time_track.cs`, `profiler.cs`, `init_profiler.cs`, `overlays.cs`, `StepProfiler.cs` | - |
| DB1 | `ServerHost.Network.cs`, `ServerHost.Launcher.cs`, `LoginToken.cs`, `ServerDatabase.cs`, `client_procs.cs` | - |
| DB2 | `ServerDatabase.cs`, `RoundDatabaseSeam.cs`, `dbcore.cs`, `ticker.cs`, `emergency.cs` | - |

**Beside group 4** (`antagonists.md` section 4), these run without touching the same files: **E1, E3, E5, L1, L2, L3,
DB1, DB2** with any of A13-A28 (L2's citation callers are B35's security files, not group 4's). With care: **E2 and E6**
touch department machines that A24b (the ninja's drain) and A13's steal targets touch by one-line callers: procs only,
pull before starting. **E4** waits for A27 or merges the changeling's one line by hand, and avoids running beside A19.
A20 (the blob's finish) touches the protocol; E1's bump and A20's must not land in the same train.

**After the three blocks**: interface.md's B15-B23 resume (D447). **B15 (the admin panels on the database) waits for
DB2**: its permissions panel needs DB2's admin tables, and its ban panel needs DB1's account key.

## 7. Risks

- **Red shapes**: a Core emissive site landing without E1's client mask paints a red or black silhouette. E1 holds the
  first sites and the protocol bump; later E packages only add sites.
- **The lamp's look**: replacing the hard-coded glow sheet must not change what the owner accepted in D288's play tests.
  E1 shoots the same lamp before and after.
- **Model state names**: an emissive twin shares its state with its visible overlay; a model rule keyed on state names
  can double or mistake it. E1's filter goes through every reader (`OverlayStates`, `TryBuildConsole`, `OverlayParts`,
  `GlowOverlays`, live frames) with a test per reader.
- **Traffic**: every emissive is a new appearance entry. E1 measures; the generic blocker stays out for this reason.
- **Turning SSdbcore on** would wake tg's raw `NewQuery` paths (the library consoles, the round row), which are not
  translated. The port keeps `Connect` false and answers through seams; DB2 states it in its DV.
- **Privacy and disk**: tg's full logging writes addresses and every line said, with no rotation; a public host's disk
  and its legal duty (D67) depend on Q1 and Q2.
- **The hub**: Q4's option (a) changes the launcher's hub (`D:/GameDev/AnomalyLauncher`), whose security is a stated
  priority (D335); it is a token claim, signed as now.

## 8. What stays class C

- BYOND's line profiler and Tracy (rows 830-832, 836, 837, 906), Run Empty Query (828, 904's part; DV1043 says so).
- `guid.dm:6` (row 7, BYOND hub vars), the unit tests' map checks under `PERFORM_ALL_TESTS` (rows 211, 215, 430).
- Lua's `log_involved_runtime` (849, 923): BYOND's runtime handler; L3 checks AD13's Lua and leaves it if it has no DM
  runtime context.
- The CentCom ban database (874, 875, 971): a list of BYOND keys, meaningless for launcher accounts.
- `convert_notes_sql` (savefile notes before tg's SQL), the sticky ban `revert` (931, BYOND's `world.SetConfig`),
  Poly's `polytalk.json` export (953), TGS relays and Discord links, admin 2FA and `admin_connections`,
  `telemetry_connections`.

## 9. Numbers

Decisions D448-D459 are a pool taken in order as the owner answers (section 10 first). The spare deviations
DV1642-DV1649 go to the package that needs more, handed out by the lead.

| Package | Deviations | Seeds | not-translated.md |
|---|---|---|---|
| E1 | DV1600-DV1604 | 21000-21019 | 450 |
| E2 | DV1605-DV1607 | 21020-21039 | 451 |
| E3 | DV1608-DV1610 | 21040-21059 | 452 |
| E4 | DV1611-DV1614 | 21060-21079 | 453 |
| E5 | DV1615-DV1617 | 21080-21099 | 454 |
| E6 | DV1618-DV1621 | 21100-21119 | 455 |
| L1 | DV1622-DV1625 | 21120-21139 | 456 |
| L2 | DV1626-DV1629 | 21140-21159 | 457 |
| L3 | DV1630-DV1632 | 21160-21169 | 458 |
| DB1 | DV1633-DV1637 | 21170-21189 | 459 |
| DB2 | DV1638-DV1641 | 21190-21199 | 459 (shared with DB1) |

## 10. Questions for the owner

Answered: the database's engine and the player's identity (D447, section 5's DB1); Q1-Q4 below with the recommended option (a) each (D448), so Q1 revises D67. Q4 uses (b), the first seen, until the hub's token carries the creation date.

1. **Q1. Addresses (D67).** D67 says IP addresses are not stored by default; the port already keeps the last address in
   the player row and in bans (tg's IP ban, which D447 keeps), and tg's access and admin logs write addresses.
   (a) Store them as tg does, with a host setting for how many days the logs and the stored addresses are kept (default
   90), and a privacy note in `docs/hosting.md`; (b) as D67: no addresses kept unless the host turns it on, so IP bans
   and related accounts work only on such hosts; (c) addresses in the database (for bans) but never in the log files.
   Recommended: (a). It revises D67.
2. **Q2. Logs on by default.** tg writes its logs always; the shipped `server.txt` has them off. (a) On in the shipped
   config, with tg's categories (logging.txt as tg ships it), and the retention of Q1; (b) off by default, the host turns
   them on. Recommended: (a): an admin's investigate and View Round Logs need them, and a public host needs them for
   complaints.
3. **Q3. Playtime by default.** tg ships `USE_EXP_TRACKING` off; D446 names playtime among what must survive. (a) On in the
   shipped config (counting only; the job restrictions stay off as in tg); (b) off as tg. Recommended: (a).
4. **Q4. The account's age.** tg's `account_age` is the BYOND account's age; it drives the "new account" notice to
   admins and `USE_ACCOUNT_AGE_FOR_JOBS`. (a) The hub adds the account's creation date to the game token (a small change
   in the launcher's hub, signed as now) and the server stores it as `accountjoindate`; (b) the account's first seen on
   this server stands in; (c) none, -1 as now. Recommended: (a); (b) until the hub is updated.

## 11. Results

(Each package adds its paragraph here when it lands.)

**E1 (the emissive foundation).** Core: `__HELPERS/lighting.cs` (tg's `emissive_appearance`, `emissive_blocker`,
`fast_emissive_blocker`, the colour globals; `partially_block_emissives` a skeleton for E5), tg's lines back at the APC (five),
the lamp, the light switch and the buttons; the movable's own blocker is DV1600. Client: `AppearanceCompositor` splits a
composition into the picture and its emission mask (red bloom, green no bloom, blue specular); the billboard, held-item and
extruded-picture shaders read it as a sampler, the prop atlas stores each mask beside its picture (it takes no id; an entry's
third metric is the mask's rectangle) so the APC's and the buttons' lights glow on the wall; the models' state filters keep
plane-13 entries out (`ModelOverlays`) and let `glowOverlays` match them. The lamp box's hard-coded glow sheet
(`TryLitLibraryPicture`) is gone: a lit lamp box is its composed appearance, tg's tube or bulb overlay over the fixture and the
mask of its emissive twin (in the dark the tube shows at the same 1.6 gain as before; the fitting no longer glows, as tg's);
the lamp models keep their own light layer. Protocol 118, no new bytes (`protocol.md` section 122). Traffic on MetaStation
(`EmissiveTrafficTests`, seed 21003, a whole-map join, the base commit against E1): the appearance table 11,303 -> 11,322
entries (+19 emissive twins, 103 entries hold one), the Snapshot 601,933 -> 603,876 bytes (+0.3%), the first 4 s
2,454,346 -> 2,456,695 bytes (+0.1%). The turf shaders (`turf_kit`, `turf_glass`) moved to E5 with the glass floor. Left for
the later packages: a model part whose live frame carries a mask also gets its light layer's glow (none in E1: the switch and
the lamps use their own textures); check it in E2 for the consoles.

**E2 (station machines and displays).** tg's emissive lines are back in the computers' screens, the airlock's
`get_airlock_overlay` (a blocker twin of each layer, an emissive twin of the lights and sparks), the firelock's hazard lights,
the fire alarm, the camera, the holopad and the holoray (DV1605: a duplicate overlay for tg's render step), the turret control,
the AI core and the law broadcaster, the bar sign, the ecto sniffer, the wall healer and the vitals display, the gulag reclaimer
and the produce porter, the status, incident, requests and newscaster displays (a crack blocks the newscaster's glow), the
reconnaissance table's idle overlay and hologram (its flick image stays out, DV1358), the vendors and the mail sorter, the
hydroponics tray and the biogenerator (DV933's coloured light stays), the chem master and separator, the gibber, microwave,
oven, smartfridges and stoves, the vat grower, the holodeck's ready button and the cursed slot machine. tg's slot machine and
roulette wheel have no emissive (stale row). The risk E1 named was real: a model part whose live frame carries a mask (a console's
`Screen_Overlay`, a vendor's light layer) got its light layer's glow on top of the mask, and a lit lamp box, masked since E1, fell
into the shader's red `v_flag` branch; `prop_atlas.gdshaderinc` now lets a masked picture glow by its mask alone. The tram's
emissives (s163: the cabinet, the rectifier, the controls, the signs, the signals, the sensors) are transport and stay for E3.

**E3 (engineering, atmospherics, power, transport).** tg's emissive lines are back in 31 files: the atmospherics devices
(`components_base.dm:70` with tg's doubled `add_overlay`, the thermomachine likewise, the meter's buttons and pressure bars, the air
alarm's screen, the canister's shielding and pressure light, the circulator, the HFR parts), the recharger, the space heater (its
mode's emissive, the open panel's and the rigged heater's blockers), the shield wall, the holofield and its generator, the SMES, the
portable generator, the emitter, the turbine, the supermatter (`sm-emissive` and the holiday lights' `_e` states; DV92 now says the
model leaves them out and keeps its own pulse), the elevator panel and indicator, the tram's cabinet (nine), rectifier, controls,
signs, crossing and static signals and guideway sensors, the manufacturing arrows (`generate_io_overlays` returns the arrow and its
copy), the gateway's portal lights (tg's hand-made image on `EMISSIVE_PLANE`) and the weather monitors. The solar panel's, the
tracker's and the tram platform's `blocks_emissive` are DV1600's. No new deviation (DV1608-DV1610 unused). Client: no change; E2's
`prop_atlas.gdshaderinc` fix (a masked picture glows by its mask alone) covers E3's models whose light layer is also a live frame
of the tg sheet (the air alarm, the turbine core); the SMES and the canister glow by their authored layers. The tram's s163 row
(E2 left it to E3) is closed too. Tests: `EngineeringEmissiveTests` (seeds 21040-21041); `SmesTests` now expects the SMES's emissive twin among its overlays.
D446 (the owner, 2026-12-15) takes three blocks out of the leftovers' class C (`leftovers.md` section 5) and ports them in
this order: (1) tg's emissive overlays, (2) tg's game logs and round statistics, (3) the database. D447 answered the
database's questions the same day (SQLite with tg's tables; the player is the launcher account). This file is the plan:
what each block is in tg, what the port has, the packages, their order, the numbers and the open questions. Each package
adds its result paragraph to section 11 when it lands.

Survey of 2026-12-15 on `campaign-b`, protocol 117.

**E5 (floors, decals and effects).** Core: tg's lines back at the emissive test floor, the neon carpet's emissive decal, the
edge rock's blocker, the lava's mask (not its light overlays), the neon and test tiles, the volcanic pore, the ants, glowing blood
(decal, footprints, the stain on an item), the flux anomaly, the telegraph, the holosign, the gravity field's tile, `make_fire_emissive`
and the eyes in the dark; the glass floor's partial blocker and the beam's overlay stay out (DV1615). Client: the turf kit keeps a
second Texture2DArray of emission masks beside its pictures (`TileKit`, DV1616) and `turf_kit` and `turf_glass` read it through
`anomaly_emissive_light`.

**L1 (the round logs on).** The host writes tg's 33 `logging.txt` flags (`ServerHost.TgLoggingText`; a host's own
`config/logging.txt` replaces them, one is shipped) and the shipped `server.txt` turns `LOGS` on: every category writes its file
in tg's `data/logs/YYYY/MM/DD/round-N/` layout. The round's end writes `round_end_data.json` and the ticker's Shutdown
`newscaster.json`; the runtime log names the build (DV1622). The logs' data needed `serialize_list` of the mob, the mind, the
martial art, the memory, the HTTP response and the JSON savefile. Get Server Logs and Get Current Logs (`getlogs.dm`,
`files.dm`'s `browse_files` and `file_spam_check`) list the folders and files in tgui's list prompt and show the chosen file
html-encoded in a browse window, its newest 65536 characters, with no Open or Download (DV1623). The small sites: the zone
selector's log (the screen selector and the target keys), the agent box's suicide log, the mapping logs (the decal's bad turf,
the stacked pipenets, the air alarm's sensors), the explosion's `debug_world`, the PDA's talk and rigged-message logs, the
processor overload's and nooartrium's explosion causes, the bots' sapience logs, the tippable's and ghost control's logs, and
the newscaster's photos in the round's `photos/` folder (DV1624). `client/New`'s multikey check is translated (DV1625: the address only):
with `LOG_ACCESS` on, its old `NotTranslated` disconnected every second player who joined. Stale: the replica pod's investigate log and the manifest
log's antag roles were already done. Left (not-translated.md section 456): the blackbox (L2), the addresses' pruning (DB1).
Tests: `RoundLogGameplayTests` (the round's files; the getlogs windows with the spam check and the bound).

**L2 (the blackbox).** `blackbox.dm` whole but Recover (rules 13): the feedback datums and `record_feedback`'s tallies, nested
tallies, associative records and text with tg's JSON, the versions at Initialize, `CheckPlayerCount`, `FinalFeedback`, `Seal`,
`LogBroadcast`, `ReportDeath`, `ReportCitation`, `ReportManifest` and `ReportRoundstartManifest`. Storage: migration 7 adds tg's
`feedback`, `legacy_population`, `death`, `citation` and `manifest` tables to the host's SQLite file, written through
`BlackboxDatabaseSeam` (`ServerDatabase.Blackbox.cs`); a replay writes nothing, and without a database the feedback stays in
memory as in tg. DV1626: `server_ip` is 0 with the database's own port, the BYOND version feedback carries the engine's version,
and the citation key covers the whole citation. The callers are tg's calls again: the security records and warrants (citations), the
manifest, the human's, AI's and cyborg's deaths, the broadcasts, the round end's first death and counts (the round end report names
the first death), the ticket tallies, about 115 `BLACKBOX_LOG_ADMIN_VERB` lines in the admin verbs, the Secrets panel's buttons, the
doors, the keycard device, the anomalies, the explosions, the leash, the bar signs, the malf picker, the shades and
`log_active_turfs`. Left (section 457): Recover, and the counts of the verbs and buttons that do nothing here (Toggle Medal Disable,
the line profiling verbs, the deferred Secrets buttons). Tests: `BlackboxTests` (core, seeds 21140-21142), `BlackboxGameplayTests`
(server, seed 21150: a round's end writes its `feedback` rows and a death writes a `death` row).

**L3 (profiling).** Core: `SStime_track` (`time_track.cs`) writes tg's `perf-N-map.csv` in the round's log folder every 10 s and
gives the Status tab's time dilation line and the escape menu's (client `EscMenu.cs`) their value back (DV1310 and DV205 updated);
its real time is the host's clock through `IStepProfiler.RealTime`, its `maptick` the host's replication and sending
(`MapCpu`), and its dilation stays out of the state hash and off `glide_size_multiplier` (DV1630). `world.Profile` is the host's
`StepProfiler` (DV1631): `SSprofiler` and `SSinit_profiler` write tg's `init_profiler.json` and `profiler/profiler-N.json`,
`sendmaps-N.json` with `AUTO_PROFILE` (passed through from `server.txt` with `PROFILER_INTERVAL`); the host times its
replication and sending as tg's `SendMaps`. SSoverlays is live with tg's statistics (`STAT_LOG_ENTRY` in the five overlay procs,
times 0 as tick usage is virtual), `overlay.log` at shutdown and the Display Overlay Log verb (`render_stats`). Server test
`ProfilingLogGameplayTests` (seed 21160). Leftovers: not-translated.md section 458.

**DB1 (the launcher account as the key).** Migration 8: `player.account_id` (the hub token's `sub`, unique), tg's `computerid`,
`lastadminrank` and `accountjoindate` columns, `connection_log`. With `HUB_KEY` a key belongs to the account that first joined with it
and an account holds one key (DV1633, `ServerHost.Network.cs`); bans stay keyed by ckey, so a ban of the name is the account's.
`set_client_age_from_db` whole (`client_procs.cs`, seven `IAdminSql` queries) with the panic bunker's refusal, the related keys by
address (no computer id, DV1635), the age query and the connection log; the host makes the row at the accept (DV1637). `findJoinDate`
reads the token's optional `created` claim; until the hub sends it the first seen stands in (DV1634). client/New's first-connection and
new-account notices and `USE_ACCOUNT_AGE_FOR_JOBS` work. `KEEP_DAYS` (90) forgets old addresses and log folders (DV1636); the shipped
config turns `USE_EXP_TRACKING` on; `docs/hosting.md` has the privacy note. Tests: `LauncherAccountGameplayTests`. The hub's side
(the `created` claim) is AnomalyLauncher's change, not made here.

**DB2 (the round's row and the last tables).** Migration 9: the round row's `shutdown_datetime`, `commit_hash`, `end_state`,
`shuttle_name` and `map_name`, and tg's `admin`, `admin_ranks`, `admin_log` and `schema_revision` tables, empty (DV193 stays until B15;
the schema's version stays SQLite's `user_version`). tg fills the row again through `RoundDatabaseSeam` (`SetRoundValue`,
`SetRoundShutdown`): the map at SSmapping's load (`mapping.dm:476`), the build's commit at PostSetup (DV1639), the escape shuttle's name
when it docks (`ShuttleDBStuff`, out of live-partial), and SSdbcore's Shutdown (now translated, at a reboot) with the ticker's end state.
DV1638: `Connect` still reports no rust-g pool, so no untranslated `NewQuery` path wakes; `IsConnected` is true when the host's database
gave the round its id, and `stat_entry` says Connected or No database. Test: `DatabaseRestartGameplayTests` (seeds 21190-21191): a server
stopped and started on the same SQLite file, persistence and log folders finds the ban, the playtime, the note, the poll, the next round
id and the painting, and the first round's row holds its commit, shuttle and end state (a test room has no map load, so no map name). Rows 259, 498 (the tables part), 776 (DV1638),
976, 978 (the TGS notice stays class C) closed.
