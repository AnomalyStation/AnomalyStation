# Changelog

What changed in each version of Anomaly Station, newest first, written for the people who play the builds. The version
scheme and the rules for this file are in [docs/versioning.md](docs/versioning.md). A build names its version on the
client's top-right corner, in its window title and in the first line of the server's log: `0.5.0 (37558c67)` is version
0.5.0 built from commit `37558c67`; `dirty` after the commit means it was built from uncommitted changes.

## [Unreleased]

### Added

- The dev menu's Physics tab draws collision shapes, reach, paths, creatures' ways and corrections in the world, and lists the server's costs.
- Infinite ammo for a player: a check box in the dev menu's Player tab, or `infiniteammo WHO` in the console.
- In open space fine dust streaks past you as you fly, so you see which way and how fast you drift.
- Space has no floor and no ceiling: fly over and under MetaStation Tall, and in and out through a hole in its roof.
- Space has no edges either: it goes on for 4 km each way round MetaStation Tall, and past the far end you come in from the other side.
- The ruins hang in the station's own space, 300 m to 2 km away on all sides, over it and under it: find one by GPS and fly there.
- In open space the GPS also shows how far over or under you a signal is.
- A server on MetaStation Tall starts a quarter faster and takes 0.9 GB less memory with 100 players.
- The dev menu's View tab shows the blocks of tiles that the server keeps in open space.
- Build in open space: with rods, floor tiles, an RCD or a pipe dispenser in hand, an outline shows where the next piece goes.
- How fast a hull breach empties a room and how hard the air pushes people, creatures, items and objects are server settings and dev menu sliders.
- How far a hand reaches is a server setting (`HAND_REACH`), and a slider in the dev menu's Physics tab changes it while you play.

### Changed

- The station no longer fades to black in the distance: its hull is lit, and you see it and the ruins from up to 3 km away on every preset.
- A fire alarm or a light switch reacts only to a click on itself, no longer to one anywhere on the wall it hangs on.
- The crosshair reaches as far as you see, on every level: anything in view can be examined, pointed at and aimed at.
- A storm of meteors or bombs slows the server two to three times less, and its longest hitches are about half as long.
- A large blast hits from its middle outwards within 0.2 seconds, no longer all at once in one long hitch.
- The server runs steadier with many players: it clears its memory between ticks, not in the middle of them.
- A server on Windows keeps time: its ticks begin when they are due, and clearing the memory slows them far less.
- A full server sends each player about 3 KB a second less: people's eyelids no longer report every step.
- A hull breach empties a room in seconds and drags people, crates and items out while air flows; magboots or a seat hold you, canisters stay put.
- The wind blows straight to a hole from any side and through the levels, and its streams bend, join, fill the hole and fan out in space.
- Shots and thrown items hit what they visibly touch: they pass between a chair's legs, over a table or beside a locker, and hit its door.
- A shot flies as fast and as far up or down as it does ahead, and ends after its range in open space too.
- Hands and weapons reach by real distance: 2 metres from the eye, 4 with a long weapon, through a hole in the floor too, never through glass.
- Animals, monsters and bots walk smoothly like players, with bodies as wide as they look, and pets step out of your way.
- Every body is as high as it looks: a flier's head bumps against the ceiling, and only someone who stands on something is drawn stooping under it.
- Tall creatures shrink to fit into low rooms, whoever lies is low, and whatever makes you larger or smaller changes what stops and hits you too.
- You walk past lockers, into doorways and round corners as they look: bodies stop at the things themselves, not at the edge of their tile.
- A closing locker or scanner takes only someone who stands in it, not someone beside it.
- You stand on tables and crates at their real height, step from one to the next, and fall by gravity with the speed you ran off the edge.
- Stairs are real slopes with closed sides: walk up from the low end; whoever is high on them can be hit from the floor above.
- A shove sends someone sliding two metres straight away from you: into a wall, a person or an open locker, or over an edge.
- Peels, glass, traps and mines react when a foot comes down on them, not when somebody walks past; a mine blows when the foot leaves it.
- Wind, gravity pulls and black holes carry people, items, crates and torn-out walls in one smooth motion, without jerks and pauses.
- A black hole drifts smoothly and swallows what flies into it at once: nothing shoots out on the other side any more.
- Creatures and bots find their way past furniture, through gaps they fit into, up and down stairs, and jump down holes after you.
- You stand on racks, safes, tanks and beds at their real height too; an open crate lets you down into it.
- Crates, lockers and other furniture can no longer be pushed or pulled onto a chair or a bed.
- Crates and lockers no longer slide into what sticks out of a wall: power controllers, extinguisher cabinets, intercoms, lamps.
- What you drag follows close behind you, smoothly and round corners, and stays exactly where you let go of it.
- Ctrl+right click puts what you pull exactly where you point, round you if need be, as long as nothing stands in the way.
- Walking against a crate, a locker or a chair pushes it along evenly, heavy ones slowly, and over an edge it falls.
- Items in an open crate or locker stay in it when it is dragged, pushed, blown about or falls, instead of dropping out behind it.
- Crates, lockers and chairs in the wind or near a black hole stop at walls, furniture and people, and you can push them as they slide.
- Crates and items no longer stay on stairs: once nobody holds them they slide down to the foot.
- Whoever flies lifts what they drag along, up and down between the floors.
- Whoever stands or lies on a rolling table rides along evenly when somebody drags or pushes it.
- The trail of a jetpack hangs in the air where you flew, no longer on the floor below.
- What lies or stands on a table falls to the floor when the table is flipped over, broken or taken apart.
- Without gravity, on a jetpack, on wings, as a ghost or as the AI you fly where you look, from floor to floor like a free camera.
- Space flies straight up and Ctrl straight down; the separate keys for changing the level are gone.
- Pushing off without gravity sends you where you look, and throwing, shooting or spraying pushes you straight back, up and down too.
- Without gravity you hold on only to what is within an arm's reach, and pull yourself along by hand at half speed; magboots walk as before.
- Without gravity you fly on until you touch something, no longer stopping short of it or high above a lattice, and a held key goes on at once.
- Without gravity you kick off a floor or a ceiling you touch, so you are no longer stuck in the middle of a large room.
- Without gravity pushes add up, for things too: each shot makes you drift a little faster, and it takes as much to stop you.
- Rocket and grenade launchers kick far harder than other guns; without gravity a shot of one or a thrown item stops you or turns you round.
- Without gravity your own shots and throws push you at once, however far off the server is, without a jerk back.
- A jetpack takes about a second to reach full speed and as long to stop; with the stabilizers on it brakes by itself when you let go.
- What you throw without gravity flies straight where you look, up and down and from floor to floor, until it meets something.
- Things adrift in space cost the server far less, and a crate that moves no longer makes every player's game draw parts of the map again.
- A black hole pulls straight toward itself from any floor once nothing lies in between, and wind blows through openings between floors.
- Flying creatures come at you from above and below, through shafts, broken floors and open space.
- Outside the station you can fly past the edge of a floor to the one above or below.
- Sight, hearing, blasts and auras reach equally far in every direction, by real distance, no longer farther toward the corners.
- People on another floor are seen and heard through a hole or past a floor's edge, and turrets and creatures there shoot through it.
- Shocks, EMPs, radiation and auras that pass walls reach the floors above and below too.
- Telekinesis takes hold of things on other floors.
- A loaded gun fires on every press along the crosshair, however far: at a distant wall, into space, down a hole or at your feet.
- Holding the trigger keeps automatic and burst guns firing wherever you turn, and every round goes where the crosshair is now.
- Your own shots flash, kick and sound the moment you press the trigger, however high your ping is.
- Shots of a gun in your hand really fly from the gun to the point under the crosshair, so they hit what you see them hit.
- An orange cross by the crosshair shows where a shot will end when something stands in the gun's way.
- The muzzle flash is a ragged burst of flame that stays on the barrel while the gun kicks, and you see your own in third person too.
- In cursor mode (Tab) weapons do nothing: no shots, blows, punches or shoves until you leave it; everything else works as before.
- The crosshair no longer turns into a red sight while an automatic gun fires.
- In combat mode a gun shoots whatever is within reach instead of being laid on it or opening it.
- Exosuit weapons, flamethrowers and pneumatic cannons fire at a wall or the floor right before you too.
- Fireballs and other aimed spells, suit modules, laser eyes and manned turrets hit where the crosshair points, at any distance.
- Spray bottles work in space and on a wall right before you.
- Space helmets and sealed MODsuit helmets show their rim around the first-person view; it slides down when put on and up when taken off.
- A lowered welding mask shows its window frame around the view, in pixel art like the space helmet's rim.
- A welding mask and other things that darken the view darken what you hold only half as much.
- Those helmets have a 3D compass: a dot is where you look, a ring where you fly; it lights up green when you look ahead along the flight, orange straight back.

### Fixed

- Lockers and crates that float in a tall room no longer jam against the wall over a doorway: the wind takes them under it and out.
- A floating locker or crate stays in the air when you push it, instead of sinking halfway into the floor on your screen.
- Without gravity you pull yourself along catwalks and lattices wherever you look, from up to a metre over them; Space or Ctrl lets you leave.
- Wide creatures such as the wanderer and the ash drake no longer jump to and fro in every frame, and who wanders finishes a step before turning.
- Without gravity people and things that hit something hard bounce off it instead of stopping dead, and two drifting crates share their speed.
- Magboots hold on roofs, catwalks, lattices and the tops of walls, grilles and girders, so you can walk the solar fields; they pull you down smoothly.
- The dev menu's tools pick a roof you look down on, take Ctrl+click while you wear a jetpack, and the HUD's buttons work while the menu is open.
- With noclip in third person the levels above yours are drawn again.
- Many things that glow with radiation at once no longer make the game stutter.
- After meteors or a big breach the server no longer gets slower and slower from all that drifts out into space.
- Crates and people over a hole in the floor are pulled down through it instead of hanging over its middle.
- A room under a newly built floor keeps its air, also when it was open to space before.
- From some distance over the station a part of it was not drawn, cut off along a straight line across the view.
- Dirt, blood, markings, runes, weeds and webs go with the floor they are on instead of hanging in the air over a hole.
- Machine frames and floor safes fall through a hole made under them instead of hanging over it.
- A hole that is closed right after it was made no longer goes on draining the air of the room.
- Flying up or down fast, you, others and thrown things are drawn where they really are; shots and jetpack trails start at you, not far ahead.
- A hole through both decks has no gravity any more: a jetpack takes you up through it, where you used to stop as if at an invisible ceiling.
- Noclip switched off, or a ghost revived, with the feet a little under a floor: you stand on that floor, where your eyes are, not under it.
- Ctrl takes a flier down at once, and a shot or another key no longer ends the descent.
- On a Mac a click with Ctrl held counts as the left button's, no longer as the right one's.
- In third person, a grenade or rocket fired on an upper level leaves the launcher instead of starting high above the shooter.
- A shot is drawn flying straight from the gun to where it hits, not landing below and beside the crosshair.
- The streak of a shot far away no longer gets so thin that you can hardly see it.
- In third person, a gun or a throw no longer goes backwards at what stands between the camera and you.
- An open locker or crate closes with another one right beside it, and each keeps its own things.
- A crate that is moved keeps its box and its lid together.
- Things that are drawn smaller or larger than their pictures are clicked and shot at that size, on racks and beds too.
- What you throw leaves the middle of your body, also while you walk, instead of starting to one side of you.
- A flipped table is solid where you see its board: it stops shots, bodies and thrown items there, and the crosshair finds it there.
- Mice gnaw through the power cables they sit on, as in the original, and most of them die of the shock.
- Carps, ponies and other recoloured animals are hit where they are drawn, not in a box the size of a person around them.
- Buttons and signs no longer hang in the gap between two windows that stand back to back.
- A crowd that is hurt or gasps for air no longer makes the whole server stutter every two seconds.
- Plastic flaps hang across the passage they are in instead of along it.
- Walking right behind or into other people and creatures no longer jerks you back and forth, and two who stand in each other slide apart instead of jumping.
- A black hole that eats the station no longer makes the server halt once a second.
- A thing thrown over stairs flies over them evenly instead of hopping up, and their back and sides stop it.
- Open fire doors and airlocks no longer catch or jerk someone who walks straight through them.
- A short hang of your game or of the server no longer throws you back while you walk.
- A server closes a second after `quit`, no longer after three quarters of a minute.
- Every door lets you through the moment it opens, whoever opened it, without a jerk forward.
- A flashlight on someone who stands on a crate or rides shines from the belt, no longer from the feet.
- A blob's node keeps growing when it breaks a pipe that carries a gas meter, instead of stopping there for that moment.
- The small steps beside a raised platform face it and lead up to it.
- Creatures and bots notice what is right under them: a cleanbot cleans the spot it stands on.
- Floating without gravity past a lattice, a wall or a floor's edge, with a jetpack or with a crate in tow, no longer jerks you back.
- Flying with a jetpack along shut airlock doors or a machine, where the station's gravity begins, no longer jerks you back.
- Someone who crawls through the pipes can take a pipe to another floor.
- The third-person camera no longer slips through the ceiling when you stand on something or look steeply down.
- An aimed shot by someone who stands on a table starts at their eyes, not lower.
- The deployed blade of a tram's spoiler is no longer drawn a hundred thousand times too large.
- Wall lamps no longer shine through their wall as bright circles on the floor and ceiling behind it on low graphics.
- The exosuit fabricator prints mech parts and equipment: a Ripley can be built from the start of the round, the other mechs once researched.
- A player who pulls a crate or a locker no longer hops up and down in other players' view.
- The scrolling text of status displays runs off the left edge and comes in from the right one, instead of jumping back halfway.
- The text of status displays fits their screens again: the letters are no longer cut off.
- Ceilings of rooms two or more levels high no longer flicker between their tiles and dark plating, as in the deathmatch arena.
- Wide two-tile glass airlocks can be aimed at, clicked and walked open on both halves, and their leaves' edges stay visible when open.
- Putting an item down (Q) with the crosshair past your reach lays it in front of you, as far that way as your hand gets, not at your feet.
- An item at the edge of your reach no longer flashes into your hand and back, and you take what you see in reach while you run.
- Walls, doors and furniture that fly into a black hole no longer jump ahead and back or turn on the way.
- What is thrown or pulled off a table starts from its top instead of the floor, and what comes down on one no longer jumps onto it.
- Shots and clicks pass between the legs of a table instead of hitting the table there.
- In third person whoever flies goes down too, by looking steeply down, not only up.
- The first shuttle that moves in a round no longer makes your game stutter.
- A kind of wall or floor that was not on the map before no longer makes your game stutter when somebody builds it or a shuttle brings it.

## [1.32.0-pre-alpha] - 2026-12-27

### Protocol

- Network protocol 125: clients and servers older than 1.32.0-pre-alpha cannot connect to this version.

### Added

- When the graphics card or its driver is not supported and the game falls back to OpenGL, a warning at the start says so and what to try.
- Lifts with a stop list show and accept only the floors they serve.
- Shift+Space climbs the table, rail or crate you face; plain Space can climb too, and does by default in SS14 faithful.
- Choose the game's language in Settings → Gameplay. Russian is the first translation: incomplete, and partly machine-drafted.
- Game messages, object names and the interface are shown in the chosen language where it has them; names take their case forms in Russian.
- In Russian, body parts and pronouns inside many game messages are Russian words in the right form.
- In Russian, the line around what someone says, radio channels, emotes and pop-up texts are shown in Russian; what players write stays as typed.
- In Russian, the action hints at the crosshair and by the held item, station announcements and the round-start title are shown in Russian.
- In Russian, ID cards, labelled things and other names the game puts together are Russian in hands, bags, the lists of near things and over heads too.
- In Russian, names with a job, an amount or in a list are Russian in windows too, and search boxes find things by their Russian names.
- A language is a folder of plain files (`assets/locale`), so another language can be added without changing the game.
- Russian now covers most object names, game messages and the interface (largely machine drafts awaiting review); descriptions are mostly English.
- Say-mode keys work when typed in the Russian keyboard layout (`:у` selects the same channel as `:e`).
- Examine boxes and the messages of joining a round are shown in the chosen language too, where it has them.
- Ion laws, hallucinations, memories, scars, spy missions and ban notices can be translated too; two tastes in one line agree in Russian.
- Texts the game puts together for windows and papers, the photocopier's forms and trading cards can be translated; lists sort by the shown names.
- Shuttle docks and consoles, fax notices, phobias in the DSM book, blood stains and jobs in death moods can be translated too.
- Alt-click hints, a silicon's laws on the status tab, and an item's force can be translated too; windows widen for longer words.
- In Russian, the guidebook downloads its guides from the BandaStation wiki, when you ask for them.
- That download also brings the English guides the Russian wiki lacks, and the guidebook's Controls, Maps and Settings pages are in your language.

### Changed

- The switch hands and drop tutorials are off for now, until they work better in first person.
- MetaStation Tall, the arrivals, labor, mining, pirate and box emergency shuttles and the box white ship: signs, lights, cameras and wall fixtures placed better, by Tamuren.
- In SS14 faithful, repeated Ctrl+left clicks tighten grabs outside combat mode, and Stop Pulling (H by default) releases them.
- In SS14 faithful, Alt+left-click on a person you pull starts a fireman carry if they lie down and you hold them in an aggressive grab. Otherwise it says what is missing.
- "Search this tile" is a control of its own, unbound at first. Alt+Shift+left-click still does the same.

### Fixed

- Maps up to 64 levels deep now load.
- The space suit safe of an escape pod hangs on its wall instead of lying on the floor.
- Shuttles docked at round start keep the ceiling tiles set in the map editor.
- A ceiling tile shows only from inside the room; from outside the roof is plating.
- Curtains hang at the edge of their tile instead of its middle, and the map editor can put one on any of the four edges.
- The call buttons of lifts and trams hang at hand height instead of near the floor.
- Pulling a fire alarm by hand, signaler or circuit closes the area's other fire doors, even after a hot or cold spot has closed some of them.
- Changing decks no longer freezes the picture for a moment.
- On stations with many decks, doors and changing lights hold up the picture less.
- Lamps light the floors below them through open space for plants, reading and sleep too, not only for the eye.
- The minimap no longer disappears when the AI's eye or another camera view is on a different deck from your body.
- The AI loses the picture of a camera on an upper floor as soon as it is cut.
- A camera above a glass floor on the lowest level shows its picture and no longer freezes the AI's view around it.
- In zero gravity you can steer into a doorway you face: the wall beside the door counts as a handhold on the diagonal.
- Your own body no longer blocks your flashlight when you look down.
- Silicons: a photo picked from your camera in the messenger is shown, and is sent with the message.
- Character setup: the customization popup of a quirk opens at its full height.
- Opening a door or using a machine with an empty hand in combat mode no longer sounds like a missed punch.
- A slime feeding on you is drawn half see-through in front of you, so you can see it and pull it off.
- A goliath's tentacles no longer come up behind walls.
- Bees, butterflies, parrots, bats, carp and other small flyers hover over the floor instead of crawling on it.
- Morgue and crematorium trays slide out without tearing up the floor, and bodies, body bags and items lie on them instead of vanishing.
- Cyborgs: the camera no longer jumps while you type or weld.
- On a table under a low ceiling your view stays below the ceiling, and everyone standing there is drawn no taller than the room above the table.
- On stations with several decks, a pool of lava gives off light all over, not only along its edge.
- A cobweb drawn under the ceiling of a tall room can now be aimed at and cleaned, also with a mop or soap in hand.
- Tables offer working Flip and Flip upright actions in the right-click menu, even with an item in hand.
- A table flipped for the first time, or anything else whose new look is still loading, no longer disappears until you reconnect.
- Admins: the `infinitepower` command and the dev panel's Infinite station power switch keep the station's SMESes always full.
- A small icon by a player's name in the chat shows that they use chat auto-translation.
- White floors and pale things no longer burn out to plain white under the lamps.
- Pixel fonts in the chat, windows and menus are sharp and evenly spaced at every window size and interface scale.
- An examine box shows the description on its own line, not run together with the name.
- The cargo console opens on a map without the cargo shuttle.
- A held item's name that does not fit beside its key hints is shown whole on a line above them, not cut or left out.
- The item in a display case or a vend-a-tray now stands inside it. It was painted on the sides of the base, where it could hardly be made out.
- The sides of rocks no longer show black squares.
- A crate unloaded from a golf cart no longer leaves its picture on the cart's bed.
- Silicons: the State Laws window opens with the core laws ticked, so confirming it states them.
- The far camera clicks through the ceilings it hides, so things in the rooms can be picked up, and hides the dirt, blood and bullet holes on them too.

### Changed

- MetaStation Tall, the arrivals, labor, mining, pirate and box emergency shuttles and the box white ship: signs, lights, cameras and wall fixtures placed better, by Tamuren.
- The switch hands and drop tutorials are off for now, until they work better in first person.
- Camera screens: a round stick turns the camera instead of the arrow buttons, dragging the picture turns it too, and it turns 40% faster.

## [1.31.0-pre-alpha] - 2026-12-23

### Protocol

- Network protocol 124: clients and servers older than 1.31.0-pre-alpha cannot connect to this version.

### Added

- Welding mends robotic limbs, doors crush mechs, mechs open windoors for their crew, zombie bites infect, and crystal grenades throw shrapnel.
- Crayons recolor ID cards, emagged light replacers fit rigged bulbs, spray paint darkens windows, and you can swallow things hidden in food.
- The escape menu's Pray and Admin Notice work.
- Admins: the secrets menu's remaining fun buttons work, such as Reset Thunderdome, Summon Guns, custom portal storms and Everyone is the Antag.
- Clicking the mind control alert reads you the order again; the AI's hacking alert jumps to the APC.
- Admins: Stealth Mode, Invisimin, Library Management, Load Circuit and RETA Door Access are in the verb list.
- Snow keeps footprints; party button, teambuilding machines, hivebot beacons, instant doors, bump teleporters, engravings and stickers work.
- The arrivals shuttle announces newcomers; build mode's jungle, cave and lavaland generators and the station reload work.
- Heretics can summon the Maid in the Mirror, walk through mirrors, madden with a touch and make the Unfathomable Curio; rust spreads over floors as in tg.
- Cultists get their cursed blade, runed metal recipes and the eldritch gateway that lets proteons through.
- Mining style meter glasses, the wolf pelt cloak, supermatter spiders and the clown PDA's laugh track.
- Security bots and security glasses judge people by weapons, clothing and arrest warrants; losing both hands or legs disables you; walking makes you hungry.
- Showers and soap wash the clothes you wear; a severed head keeps its hair, eyes and face; a washed brain comes out smooth.
- Jet boots can fly: toggle the flight jets to hover, with tg's flame and sound; a stun shuts them off.
- Status effects that did nothing now work: decloning, slimed, strandling, cloudstruck, the bounty mark, stop-drop-and-roll and the lightning orb.
- Wands of pax, baldness, pranks and tentacles work on yourself; mechs' drills butcher; the null rod turns away magic as in tg.
- New recipes: the strobe shield, flashlight eyes, desk lamps, the morbid surgical toolset and the modified jaws of recovery.
- Studying a photo of a machine's blueprints shows its wires; colour-blind people see the wires in their own colours.
- Shift+T opens a wheel of chat channels: pick one to start typing on it.
- Click a speaker's name in the chat to put @Name in your line: everyone sees that player's name marked, and that player the whole line.
- The clown car: a clown traitor can buy it, drive it, kidnap rammed crew into its trunk and fire them from its cannon; hull weakpoints now hide in the station's floors.
- The Syndicate battlecruiser: a traitor's coordinates card at the communications console calls the SBC Starfury, a ship in deep space whose crew ghosts can take.
- Blob infection: a crewman can become a blob host and pop into a core; cell cultures grow free blob spores that a ghost can play.
- The space ninja: a midround antagonist with the ninja suit (cloak, hacker gloves, energy net, adrenaline boost), the energy katana and its dash, throwing stars and a spider charge.
- The space ninja's gloves drain power from APCs, cables and cells, jam doors, hack records and servers, turn cyborgs and overload bots.
- The blob has all its strains: blazing oil, cryogenic poison, electromagnetic web, energized jelly, explosive lattice, pressurized slime, regenerative materia, distributed neurons and the debris devourer.
- A blob overmind can make a blobbernaut from a factory: a ghost takes it, it heals near the core and nodes and wastes away without them or its factory; minions talk by blob telepathy.
- Blood worms: hatchling, juvenile and adult worms that leech blood, spit, invade and grow in cocoons, with their antagonist window and hemoparasite tester.
- Blood worms take over corpses: they enter a body, drive it once revived, leave it, and appear at round start and midround; changelings can expel a worm.
- Blob factories release spores that hunt the crew and burst into a cloud when they die; the blob's creatures pass through its tiles.
- Cultists can summon Nar'Sie on her rune (the round ends with her cinematic); haunted blades, cult pets and the bible's exorcism are in.
- The abductors' 16 glands fire in their abductees (access, blood, chem, egg, electric, heal, mindshock and more), with the ship's gland dispenser, recall implant and posters.
- The cult has its robes, forge, archives, pylon, soulstone and constructs (juggernaut, wraith, artificer, harvester); the rusted harvester serves heretics.
- Abductors arrive in the midround: an agent and a scientist on their ship with its console, pad and camera, the experiment machine, the stealth vest and baton, and tg's abductee objectives.
- The Blood Cult is playable at round start: cultists draw runes with the ritual dagger, convert with the offer rune, cast blood magic and talk through Communion.
- Heretics can take the Path of Blades: backstabbing grasp, orbiting silver knives, Realignment, Furious Steel, a riposte and the Wolves Among Sheep arena.
- Heretics can take the Path of Flesh: ghouls from the dead, Knit Flesh, Armsy the worm, the raw prophet and the flesh stalker.
- Heretics can take the Path of Knock: a grasp that opens locks, the Eldritch Card's portals, the labyrinth handbook, Burglar's Finesse, the Caretaker's refuge and the Labyrinth rift.
- Heretics can take the Path of Moon: a grasp that hides and maddens, Mind Gate, Lunar Parade, Ringleader's Rise, the moonlight amulet, the Resplendent Regalia and lunatics.
- Heretics can take the Path of Cosmos: star marks and cosmic fields, Cosmic Rune, Star Blast, Star Touch, Cosmic Expansion and the Star Gazer.
- Heretics can take the Path of Ash: fire spells, a burning lantern, the Scorched Mantle and the Ashlord's ascension.
- Heretics now appear in rounds, and can take the Path of Void: cold spells, a void prison, the void cloak and a storm of the Waltz at the End of Time.
- Heretics can take the Path of Rust: rusting spells, rust that eats walls, floors and doors, rust robes, a rust walker and the rust sower grenade.
- While you drag an item in the inventory, every slot, hand, bag and strip-menu slot it fits in is outlined green.

### Changed

- MetaStation Tall: wall fixtures, signs, windows and furniture moved or turned to sit right in 3D, all over the station.
- The AI core is a 3D cabinet with its chosen face alive on the screen, and its construction stages have new models.
- The chat shows unread counts and the open tab in colour when not in use; its old lines fade after a minute (set it under the chat's gear).
- Opening the Local, Radio or OOC chat tab switches what you type, and the T key, to that channel.
- Ceilings are no longer darkened: they are drawn as bright as their tiles and lit like any other surface.
- Camera screens look like old monitors: the camera sweeps, turns by on-screen buttons, can be locked, and has night vision for the dark.
- The security holobarrier is drawn a little smaller, and a folded stepladder sits better in the hand.
- Many more lamps cast shadows and light is drawn farther: 24 lamps to 24 tiles on medium, 64 to 32 on high, 96 to 48 on extreme.
- Lamps hanging high on the walls of tall rooms are out of reach from the floor: climb a stepladder to change them.
- The bluespace light replacer fixes lamps on the other level of a tall room from where you stand.
- Sounds carry through floors to the level right above or below, muffled where no open way joins the two.
- Speech, emotes, messages and flashes reach the other half of a tall room, as far as you can see through the open space.
- You can examine things on the upper half of a tall room from its floor.
- The AI's camera keys switch to cameras on the other level, and explosions shake players on the levels above and below.
- Jukeboxes are heard muffled on the floors above and below, and radiation spreads through a tall room's open space.
- Turrets, creatures and scanners see, and long-reach tools reach, through a tall room's open space to the other level.

### Fixed

- MetaStation Tall no longer starts with leaking air: the upper roofs are airless and the xenobiology pens keep their cold and gas on both levels.
- The Antagonists page now shows every antagonist's picture (nuclear and clown operatives, head revs, blood brothers, fugitives), with their hair.
- The AI core no longer turns with its player's view: only the camera does.
- Navigation beacons lie flat on the floor instead of standing up.
- Curtains can be turned in the map editor.
- The mouse pointer always stays in the lobby, and the hide-the-interface key (F2) does nothing there.
- The chat window keeps its size: many tabs or its settings no longer push the text and buttons past its edge.
- A pet carrier's right-click menu has Release pet, and dragging an open carrier from your hand onto the floor lets the pet out instead of dropping it.
- Security cameras show every level of a tall room, with real lamps and shadows, and see farther than 7 tiles instead of ending in grey.
- Nar'Sie is drawn, centred on her tile as in tg.
- Holding a tool that builds ceilings, you can click a lamp hanging in the upper half of a tall room again.
- A lamp behind a shut door or opaque plastic flaps no longer shines through them as you come near.
- Lamp shadows are no longer drawn again every frame on medium and higher graphics: a clearly higher frame rate near many lamps.
- Furniture shadows no longer appear and vanish at your feet as you walk: every lamp with a shadow keeps them.
- Room lamps keep their shadows much farther in crowded places and when you turn round: they take the shadows before small glows.
- A tall room lit by lamps hung high no longer shows a lighter band on the upper half of its walls.
- The AI's view turns round its eye instead of sliding sideways as you look around.
- The game no longer keeps the previous round's world in memory after a round change, which made memory grow each round.
- A player whose router changes their connection's port mid-game is no longer dropped from the server.
- A speaker with a covered face is named by their voice again in speech and on the radio, as on /tg/station.
- A door with an unrestricted latch no longer starts opening and snaps shut while the latch is still being worked.
- Console and window buttons respond faster on a jittery connection: a press no longer waits behind buffered movement.
- Clicking a bag with C4 puts the charge in the bag; plant it on the bag in combat mode.
- Xenomorphs and others who can't hold an item now just get a message; the item no longer flashes into their hand for a moment.
- A xenomorph prying a door no longer sees it start opening at each click before the prying is done.
- The DNA console's sequencer shows its gene pairs joined by their bonds again, and its sequence pictures sit two to a row.
- A person who has lost both arms can no longer pull things: the pull ends when the last hand goes, and a hand back lets them pull again.
- Linen bins and food processors stand on a table's top instead of clipping through it; the processor is slightly shorter to fit the ceiling.
- The AI's core no longer twitches when its player holds a movement key: the keys fly the AI's eye and the core stays put.
- A patient buckled to a stasis bed now lies along its mattress with the head at the raised headrest, instead of across the bed.

## [1.30.0-pre-alpha] - 2026-12-20

### Protocol

- Network protocol 121: clients and servers older than 1.30.0-pre-alpha cannot connect to this version.

### Added

- A first-run setup in the lobby walks through the control preset, interface, chat translation and voice settings, each with a way to try it.
- Shift+X swaps the items in your two hands.
- Ghosts can now use Boo! and Possess from the Ghost Menu on servers that turn on GHOST_FUN_VERBS (on in the shipped config).
- Each release now ships a macOS server for Apple Silicon Macs beside the Linux and Windows ones.

### Changed

- A player on the server's own computer gets their name back instead of "the name is taken"; `NO_LOCALHOST_TRUST` turns this off for tunnel hosts.
- The HUD's hands now sit together by default; the active hand is still drawn larger.
- The interface's overall size (Settings, Sizes) now scales every window and its text too, not only the HUD and the chat.
- A new player's chat sits at the left edge under the minimap, which is now at the top left.
- The default keys are tg's again (U rest, C walk, R throw, E quick equip, Y radio, M me, O OOC, G give); the preset is now named Defaults.
- Space only changes level; it no longer holds throw mode for a mob that cannot climb.
- A lying body lies flat along the floor with a soft shadow, shows its side only from afar, turns the way it crawls and lies on its back crawling backward.
- A lying body shows its side only seen from the side and far, sways only while it crawls, and jerks toward a hit or as it is thrown.
- On a bed you lie face up and see your own body; the third-person camera centres past a lying head.
- Lying on a bed your eye is at your face and looks down only toward your feet, not back over your own head.
- The between-rounds screen shows the server restart message in a blue frame, in the connect screen's style.
- The dark rim of critical condition leaves a 70% wider hole to see through.
- Aliens plant weeds and shape resin where they look, and the queen can build on the deck above her through open space.
- Adult aliens stand 1.7 m, praetorians 1.9 m and the queen 3 m, stooping to 1.9 m in low tunnels; her camera follows her head.
- A tail sweep now shows the alien's tail swirling round it in the air.
- Resin membranes are see-through cubes joined to the resin walls beside them.
- The alien queen can stack resin on a resin wall where the room is open above it.
- The action bar has two rows of ten (Shift+1 to 0, then Alt+Shift+1 to 0), so every action shows; an Edit actions button opens the actions menu.
- Wheelchairs, the janicart, scooters and other ridden vehicles drive freely off the tile grid and face the way they go, their rider with them.
- The join download is sent evenly over about a second instead of one burst, and a connection timeout says how much the client had received.
- Less network traffic: joining downloads about six times less, a quiet connection about half, and your input leaves the client without waiting.

### Fixed

- Wielded two-handed weapons are held in their tuned pose again instead of too large and off to the right.
- The arrival text with your name, job, station, area and time now shows over the HUD panels and windows instead of under them.
- A folded energy sword or a pen in your right hand now leans toward the middle of the view, as in the left, instead of outward.
- Windows no longer run off a small screen at a large interface size: tg's windows are cut to it and scroll, the Esc menu and first-run setup shrink to fit.
- Medical, security and other data HUDs are drawn as screen UI over each body's head, smaller, unlit and never hidden by ceilings.
- An energy sword switched on or off in your hand is held at its proper angle again instead of at the other form's.
- A body on a pushed or pulled bed now moves with the bed instead of staying behind.
- A dead alien empress and other creatures with a wide death picture now lie on the floor instead of standing upright.
- Action slots 10 to 20 have their own size settings, and a belt key bound over an Alt+Shift action key no longer fires that action.
- Shots fired lying down leave from the lying body's eye and gun hand, not from where a standing shooter's would be.
- Another player's shots leave his gun even while he runs, not from a point above him.
- A wheelchair's rider no longer slips in front of its backrest or behind it at random, nor sways and bobs as if walking.
- An alien queen's neurotoxin spit and shots now fly where she looks instead of falling short.
- Alien eggs sit on the floor instead of hanging above it.
- A hatching alien egg's facehugger now leaps at a person next to the egg instead of lying on the floor until stepped on.
- Resin floors lie flat with no seams between tiles, resin walls are joined wall blocks, and a nest stands out over the resin floor.
- The alien HUD's corner buttons no longer leave gaps, and its health and plasma column no longer covers them.
- The things in a locker, a crate or on a rack now fall to the floor when it is destroyed, instead of hanging in the air.
- A lit lighter, a flamethrower and other things that change their look when used now stay in the same pose and size in your hand.
- A drug's stumble now pushes you half a step to one side and tilts your view, instead of jumping you a whole tile like a lag spike.
- Riding a wheelchair or another vehicle, you now see it facing the way it faces instead of always its front.
- The dev menu's Clear effects purges the drugs from the blood too, so a mushroom trip and its colours end instead of coming back.
- Speech over a short or seated creature starts just over its head instead of at a standing human's height.
- Looking down at the seat you sit or stand in now aims at the seat instead of the floor under it; things beside it stay aimable.
- Things in your hands no longer shine brightly in the dark from lamps on the other side of a wall.
- A lamp no longer casts shadows of its own: no dark halo behind a bulb and no long shadow fanning along the wall from its fitting.

## [1.29.0-pre-alpha] - 2026-12-19

### Protocol

- Network protocol 119: clients and servers older than 1.29.0-pre-alpha cannot connect to this version.

### Added

- The frame's draw calls in the statistics readout (the draws line).
- Vertical sync (off, on, adaptive) and a frame rate cap in the graphics settings.
- An optional FSR 2.2 upscaler in the graphics settings (Upscaler): sharper than FSR 1.0 at a lower render scale; no preset turns it on.
- A folding stepladder: carry it in both hands, unfold it under an opening and climb to the deck above; print it, buy it or find one around the station.
- New wall tube, wall bulb and floor lamp models; a flickering lamp now blinks its glow as in tg.
- A flickering lamp keeps its light, which blinks with its glow and fades in and out instead of switching; lamp tubes and bulbs glow 20% less.
- A flickering lamp ticks as it blinks: the tube catches with a short buzz and clicks off, in step with its glow.
- Hilbert's Hotel sphere works: pick a room number to enter your own room, leave through its door, and the room and its contents are kept for the next visit.
- The Export Preferences verb saves your preferences as a JSON file through your own save dialog.
- Admins with the sound right can place a sound emitter and, as a ghost, click it to pick its sound, volume, mode and range, or Alt-click it to play it.
- The Quirks page's Customize cog floats its options under it on a click, and the chipped, glasses and language choices show their icons.
- A click on food on a griddle or a plate takes that food itself, as in tg.
- The chat window has a Command channel that runs a verb by name, the game preferences window lists the game settings, and tutorials name your real keys.
- The chat window's light mode is a game preference; a toolbox soul and the grand ritual's finale give their achievements.
- Admins can ban, role ban, edit and lift bans from the Banning and Unbanning Panels.
- Admins manage admins and ranks in the Permissions Panel, kept across restarts, and hosts can use a player whitelist (Whitelist CKey).
- Admins get the shuttle chat links (CentCom recall, Move and Lock/Unlock Shuttle); by default the panel cannot change admins.txt admins and ranks.
- Ghosts can play capture the flag: vote from the Minigames menu, join a team, take the enemy flag home; admins load, unload and instagib the arenas.
- The basketball minigame: ghosts sign up in its lobby from the Minigames menu, play on one of eight stadiums in team uniforms with a referee, and the losers are dusted.
- The deathmatch minigame: ghosts host and join lobbies from the Minigames menu, pick a map, loadout and modifiers, and fight it out on one of 21 arenas.
- Uploaded jukebox tracks and custom round end sounds now reach every player, and admins can save jukebox tracks and exported maps to their computer.
- Admins' Hitsplat, Stackout and Fully Immerse smites, the admin imaging goggles' area view, the field debug multitool and the debug and VR outfits work.
- Admins' Puzzgrid smite (a four-by-four puzzle window the others must solve to free the target) and its config check verb, and the traitors' rumble royale kit, work.
- Admins get the rest of tg's admin verbs: There Can Be Only One, Possess and Release, Reset Tram, Make pAI, Spawn Debug Full Crew, and more.
- The proc call circuit component, gondola pods and newscaster photos work.
- Servers keep tg's round logs by default (attacks, admin actions, PDA and uplink use, round end data); admins can read them in game.
- Admins' Map Export verb and build mode's map export mode write an area as an `.as3dmap` map file on the server.
- Admin path debugger: the Pathmap Test draws every tile a start tile reaches, and the path to a clicked target.
- On a launcher server a name belongs to the account that first joined with it; admins hear of new players, and playtime is counted.
- The server's database records each round's map, build, escape shuttle and end state, and holds tg's admin tables for the coming panels.
- The round end report names the round's first death; a host's database keeps tg's round statistics, deaths, citations and manifest.
- The Status tab and the Esc menu show the time dilation; the round's logs get tg's perf CSV, and AUTO_PROFILE writes tg's profiler files.
- Admins forcing an event are asked for its options as in tg: the meteor type, sandstorm side, cargo crate, disease, vine mutations (a new checkbox window) and more.
- Space pirates: nine gangs demand a ransom at the communications console; refuse it and their ship arrives with ghost-crewed sleepers.
- Pirate gear: a credit siphon, a loot locator and a cargo hold pad to sell hostages and cash; cannons, mounted guns and the Hand of Midas.
- Bodies, eyes, implants and worn things glow in the dark as tg draws them: hazard vest stripes, ethereal clothes, glowing eyes and burning mobs.
- Glowing blood, ants, flux anomalies, neon carpets, lava and holosigns stay lit in the dark, and a burning mob's flames glow.
- Screens, lamps and lights glow in the dark as tg's emissives do: an APC's screen, buttons and lamps stay lit when the room's power fails.
- The voidwalker: Dynamic can send a glassy creature that hides in space, walks through windows and drags the fallen into the void.
- The heretic's core: the Mansus Grasp, transmutation runes, the Living Heart, influences, the Codex Cicatrix and the knowledge window.
- The heretic's first side knowledge: the mawed crucible and its brews, the phylactery, the ether, the medallion, the focus and the Cloak of Shadow.
- The heretic's Codex Morbus casts curses through a rune with the victim's prints or blood, and eldritch paintings curse whoever sees them.
- Heretics carve rune traps with the carving knife, forge eldritch armour and the Mask of Madness that drains the sanity of all who see it.
- Heretics raise the dead as Shattered Risen with bone-shard hands and link a locker to a hidden haven in the Mansus.
- Heretics phase through space, forge the life-drinking Crimson Cleaver that curses heathens, and ride the Lionhunter's aimed shots.
- Heretics sacrifice their targets on the rune: victims fight to survive the shadow realm and come back with corrupt organs.
- Admins' View Variables menu can add fantasy affixes, give hallucinations, delusions and guardian spirits, copy outfits and apply DNA infusions.
- Admins' View Variables menu can modify traits and armour, toggle godmode, show hiddenprints, offer a mob to ghosts and navigate to the marked object.
- Admins' View Variables menu opens the colour matrix editor, with a live preview, and the transform matrix tester.
- Computer screens, vendors, displays, alarms, doors' lights and the kitchen's and botany's machines glow in the dark as in tg.
- Engineering, atmospherics and tram machines keep their lights lit in the dark: SMES, emitters, meters, air alarms, canisters, heaters, tram signals.
- Lavaland creatures, bins, closets, the medbot, AI cards, fish and mining gear glow in the dark as in tg: eyes, cracks, lamps and screens.
- Dynamic can send a nightmare that terrorizes victims in the dark, or a paradox clone that hunts and replaces a crewmember.
- Hosts can send a slaughter demon from the Dynamic panel; eating a demon's heart grants its blood crawl, and the demons get their info window.
- The space dragon: Dynamic can send a fire-breathing dragon that opens carp rifts on the station; ghosts can come through them as carp.
- The revenant: an invisible spirit that harvests souls, defiles, blights and overloads lights, and glides through walls; Dynamic can spawn it midround.
- Giant spiders: broodmothers lay eggs that ghosts hatch into eight castes, wrap victims in cocoons and spin webs; Dynamic can spawn a nest.
- Fugitives: Dynamic can drop escapees on the station, and ten minutes later a hunter ship docks to drag them into its capture machine.
- Spies: a roundstart antagonist whose PDA, pen or headset uplink lists bounties; scan a bounty's target to steal it for Syndicate gear.
- Dynamic gets tg's Obsession and Nations rulesets (separatist departments under United Nations laws) and the hidden event that adds antagonists.
- Ghosts can be shot at the fleeing escape shuttle as carp, hitchhikers, greytide or an alien queen; fireballs may burst past it in hyperspace.
- The round's end plays one of tg's round-end songs to every player; admins get tg's roundstart logout report.
- Gun parts slapcraft into guns, doctors tap knees with the reflex hammer, the paramedic's jaws of recovery alert medical, and jobs get tg's extras.
- The dish drive, the Sheet-meister 2000 and the bluespace scrubber and receiver work; cargo's flora turtle grows a tree that tends plants.
- Admins can spawn tg's unused ghost roles (exile, escaped prisoner, hotel staff, bar patron, skeletal guardians) and cerulean and slime corpses.
- Hosts can set each job's slots, playtime, account and character age and human authority in tg's jobconfig.toml.
- Admins' View Variables can delete a space vine cluster, start Nar'Sie's roundender and take Deadchat Plays off a thing again.

### Changed

- The max graphics preset is named Extreme and shows a red note while chosen: it is not meant to run smoothly, High is the recommended top.
- Higher frame rate on foot: the movement prediction no longer goes through every entity at each step, and the client builds optimized.
- Higher frame rate while walking: the client asks the engine far less each frame about every entity and chunk.
- Higher frame rate in rooms full of things: a model part is drawn, and shadowed by a lamp, only where it stands, not across its whole map chunk.
- One chat: the chat window stays open, showing only its text until you point at it or press T; the say box, fading lines and Shift+T are gone.
- Same F keys in every control preset: F1 admin ticket, F2 hides the HUD, F12 fullscreen; the ceiling, names and dev flashlight keys are gone.
- Joining from the launcher never shows the address form: a failed or lost connection says why, with Try reconnect and Exit.
- The address form sits in a frame, and its failed or lost connections show the same short panel, with Try reconnect and Back.

### Fixed

- A two-handed item (a potted plant) you cannot carry now stays where it stood instead of jumping into your hand and dropping at your feet.
- A docked shuttle's wall lamps light the shuttle again instead of leaving their light behind in transit.
- The cursor mode hint stands in the middle of the screen again instead of drifting right onto the version tag.
- The map editor's menus and dropdowns are their normal size again on large screens, not twice as big.
- A security camera's green light now glows whole in the dark, not just its outline.
- The lights of 3D machines (alarms, screens, a camera's LED) shine in the dark at tg's emissive strength and get the bloom halo, as sprites do.
- A wall lamp's light now comes from its tube, so the lamp no longer throws a shadow up the wall and its top is lit.
- A glowing thing in your own hand (an omega cannabis leaf, a glowstick) is lit by its own light, not dark against the floor it lights.
- A wall lamp's light sits right at the middle of its tube, so its shadow on the wall is even above and below it.
- A lamp's own bulb or tube no longer casts a dark shadow on the wall right behind it.
- Lamp tubes and bulbs glow three times as strongly, with a clearer bloom around them.
- A flashlight's beam (and a light held in hand) now starts at the holder's belt, not at the head.
- Many light sources in one place (a heap of glowing plants) no longer add up to a blinding glare: the summed light is capped as in tg.
- The lobby music starts at once on joining, not only with the second track a few minutes later.
- The Pet Day pet designer now lists its species, pets and carriers, and its arrows no longer throw errors.
- In the third person with line of sight on, people and gas seen down through an opening or from a catwalk no longer vanish.
- Blood on an item now shows on it in the holder's hands too, not only on the floor and in the inventory.
- A clean item now shows blood from its first bloodying, not only from the second.
- Using an item on a rune, decal or other effect no longer says "not ported yet": a Codex Morbus cast without a catalyst now says "no catalyst!".
- A ghost or free camera inside a wall sees the mobs and items beyond it again; they vanished while the camera was in the wall.
- A slow-loading client is no longer told "Statpanel failed to load"; an opened stat panel stands over the chat instead of under its lines.
- Beams run from where their ends are drawn: the revenant's overload bolt leaves the floor light itself and strikes the victim's body.
- Chat and windows colour text written with any CSS colour name, such as the demon window's light blue Blood Jaunt.
- A spell that can't be cast says why only when clicked, not every time its button updates (the nightmare's "It isn't dark enough here!").
- The separatist's info window wraps its text over its nation's colour, and its questions header is tg's big bold one with its icon.
- The arrivals shuttle, cargo, the brig cells, the requests consoles, the turbine and other machines now make their station announcements.
- The PDA messenger empties its message box after you send, and each chat's box keeps that chat's own unsent text.
- Radio messages are spoken once to each listener, however many radios near them received them.

## [1.28.0-pre-alpha] - 2026-12-16

### Protocol

- Network protocol 117: clients and servers older than 1.28.0-pre-alpha cannot connect to this version.

### Added

- The desk bell has a new 3D model whose plunger goes down when it is rung.
- Sprites in the world are one pixel thick instead of flat, and loose items stand upright instead of turning to the camera.
- Hedges join into one bush as sandbags do, a bonfire shows its grill and stake in 3D, and the circuit money bot has a 3D model.
- 3D models for plumbing, portable generators, floodlights, the modular shield, holo barriers, platforms, barricades, building frames and chairs.
- Sandbags are waist-high 3D bag walls that join their neighbours, corners and runs, instead of flat pictures.
- 3D models for 36 department machines (manufactorio, quantum pad, law racks, circuit shells, mail sorter, bonfire, safes and more), with their states.
- Security cameras are 3D on their walls, their body sweeping and lights blinking as tg's do; EMPed ones spark.
- 3D doors: abductor, cult, bronze, pod, syndicate, material and lift airlocks, syndicate shutters, puzzle, mineral and paper doors, edge firelocks.
- Ghosts get Auto Follow Debris while a meteor or rod flies; admin ghosts can toggle AI interaction with machines and drag ghosts into bodies.
- Admins open asay with the admin say key (F3 in Classic TG) and use dead chat with :d; a station charter's custom name reaches them with a REJECT link.
- Role bans in the server's database now hold, as in tg: OOC, custom emotes, jobs, antagonists and ghost roles; an admin who passes a ban is told on joining.
- With the panic bunker's interviews on, new players answer tg's questionnaire; admins review it from the Tickets tab and let them in or deny them.
- The Navigate key (and HUD button) lists the station's destinations and lays a shining path line to the one picked, as in tg.
- Nuclear operatives see tg's blips on their minimap: the nuke, the disk, their team, their cyborgs, mechs and turrets, ladders and stairs.
- Cyborgs, ghosts, aliens, guardians and basic mobs get tg's floor changer button; a basic mob's HUD gets its combat toggle and stamina display.
- The tactical map implant's minimap button opens tg's minimap window: the map with its blips, floors, labels and the leader's pens.
- The operatives' reconnaissance platform projects its hologram and pulsing light and opens the shared station map to those around it.
- Ghosts get tg's scanner, vision and data HUD toggle boxes; a player slime sees its hunger and power, the soulscythe's spirit its blood.
- New players get tg's switch hands and drop tutorials: a hint over the screen the first time they hit an item with an item.
- Chat pictures of ID cards, wallets and trading cards show the whole thing, the card's job icon and colours included, as in tg.
- The round-end report shows each uplink purchase's picture, the loot panel draws a mob's whole look, and a chalk outline is only an outline.
- A line spoken in a language you don't know shows that language's icon in front of the text over the speaker's head.
- A dropped ticket shows its number, a written signboard its text over it when you look at it, and a held fish tank its fish.
- Someone on a stool or bar stool is drawn sitting raised on it, and the radial menu can grip a body you pull tighter.
- The crosshair shows tg's pointer icons (a full-auto gun's, an ability's target); the lobby and round-start splash show the server's title screen.
- A held analyzer plays its scan animation in the hand slot and in first person; a chameleon item's new look no longer blinks out under an EMP.
- The gateway control console's window shows its destination: the tiles round the far gateway, seen from above, even on another level.
- tgui windows: number fields drag up and down by their steps, loading icons spin, and outline and tg's own icons draw as in tg.
- tgui windows take tg's fonts: the forbidden lore's cult font, the Spectre-Meter's Comic Sans, the Exodrone's monospace and its Nanotrasen logo.
- Pet Day: the lobby button opens tg's pet designer, and you start the round holding your named pet in its carrier.
- The message of the day shows in the lobby and with the MOTD verb, and tg's word filter (config/word_filter.toml) blocks filtered words in chat.
- The Ignore and Unignore verbs hide a player's OOC, and the chat, runechat and typing indicator follow each player's own preferences.
- Chat tabs can be added, renamed, reordered, muted and filtered (the cog), the chat log is kept between sessions and can be saved as HTML.
- Chat lines show tg's hover tooltips (a voice's hint), and web addresses in OOC and similar messages are links that open in the browser.
- The map vote: when the shuttle leaves, players vote for the next round's station in the vote window; tallies carry over between rounds.
- Loadout: the Character Setup's Loadout page picks hats, glasses, pocket items and more to wear over your job's clothes; also height and PDA prefs.
- Personalities: pick up to your limit on the Character Setup's Personality page; they change how your character's mood reacts in the round.
- Away missions: the gateway reaches the eight away missions (the museum, the beach, the academy and more), loaded by an admin or at round start.

### Changed

- The game starts fullscreen; the fullscreen key still switches it to a window.
- The game opens straight into fullscreen on its title picture, without Godot's blank gray window and black screen.
- The fullscreen key works on the connect screen too, and leaving fullscreen gives a normal-sized window in the middle of the screen.
- tg's radial menus (coffee maker, toolbox, suit storage and others) are drawn twice as large.
- Cursor mode frames the screen in a thin white line; its hint and the Stat Panel button use the pixel font.
- Settings → Accessibility → Fonts picks a font for each kind of text, with Default (pixel labels, titles and alerts) and Plain (all Verdana) presets.
- The version line always shows, larger and in the pixel font; its Settings switch is gone.
- Key caps on HUD buttons and slots are a quarter smaller, so they cover less of the icon.
- The chat's settings gear sits at the header's left, and its panel uses the tabs' small text with tighter rows.
- The connect, loading and between-rounds screens show the game's logo over its picture, with tg's pixel fonts and a thicker loading bar.
- The loading, lobby, connect and between-rounds screens show a new, darker picture of a station corridor.

### Fixed

- Security cameras hang on directional windows and false walls too, and no camera floats in the air as a flat picture any more.
- Portable flashers stand on the floor, and the captain's spare ID safe and the table keycard reader on their tables, instead of hanging on walls.
- A restarted round loads MetaStation Tall again: the map rotation now holds only MetaStation Tall.
- Pixel text is sharp in the HUD and scaled windows (Settings, Esc menu, tgui), at even pixel sizes with a clean bold; tgui section titles lose their white specks; job names clear their row's edge.
- Buttons with their own rows of text, such as the latejoin menu's jobs, keep the text inside the frame.
- Settings is drawn at the screen's scale again: on a 4K screen it is no longer half-size, as the Esc menu and machine windows are.
- Personality cards keep their text inside the card frame instead of running over the border.
- The loadout preview fills its panel and the item category tabs span the full width; antagonist icons stay round next to long names.
- Object names no longer show a box glyph before them in tooltips (tg's \proper and \improper markers).
- Long tooltips in the settings and other windows wrap into a few lines instead of running off the screen.
- The look-at hint by the crosshair shows only the name (no type path), and the Cursor mode hint grows on large screens.
- On 4K and other large screens, menus, tooltips, the Guidebook, Stat Panel and minimap windows, and the crosshair prompt are larger.
- On 4K, dropdowns in Settings are no longer doubled in size, and Settings keeps the size you gave it when the resolution changes.
- Two-tile doors (wide glass airlocks, tram doors) draw both halves and slide open as a whole.
- The State Laws window of the AI, cyborgs and pAIs shows its list of laws to pick again; it was drawn empty.
- Smoke and other particles of a wall-mounted thing rise from the thing on the wall, not from the middle of its tile.
- The tutorials' "Remind me later" button is dark with one line of text; the hint picture starts under the crosshair and fades out.
- A body or thing on your own tile, like the body a ghost leaves, no longer fills the view; it shows when you look down, as your own body does.
- The roulette table's window stacks its bet buttons as in tg and fits without a horizontal scrollbar.
- A ghost in the first-person view no longer sees its own sprite filling the screen.
- The stat panel opens under the minimap instead of covering it.
- The Orion Trail's journey lists its crew one under another, wraps the location's text and shows its Continue button, as in tg.
- Window buttons that tg puts on the right or in the middle, such as a panel's close cross or its Done button, now sit there.
- The dev console's teleport no longer reports a jump to a secret level, such as the museum, that only an admin may make: it says why.
- An away mission an admin loads mid-round no longer disconnects everyone: the joined players get the new level and keep playing.
- The round-end report's purchase pictures are full size, and the loot panel is tall enough to show all of its rows.
- Speech over a speaker's head shows again: its text was drawn far below the screen.
- The reconnaissance platform's hologram shows over the table: its startup and closing played unseen, and its idle projection was a few red specks.

## [1.27.0-pre-alpha] - 2026-12-13

### Added

- In Settings → Sizes, resize the HUD as you play or adjust action buttons, hands, inventory, minimap, chat text and individual icons.
- Choose icon sizes by HUD area and adjust menu text, HUD labels and chat text independently.
- Compare HUD sizes at five resolutions in Settings, preview both HUD layouts and try the headset menu.
- In Settings → Chat, switch between docked and floating chat without losing your draft.
- In Gameplay → Highlights, show the body part name above the crosshair independently of the red shading and inverted outline.
- Set each effect to Off, Bodies or All targets. The outline appears only within reach. Both effects have stronger contrast.
- In Settings → Sizes, choose Sans (chat), Game pixel or Original and resize the right-click list, wheel and Things here together.
- As station AI, choose **Look through a camera…** in Cameras. Tap a movement key to switch to a nearby camera in that direction.
- Use the mouse to look around and aim the selected camera’s light. Other players can see the beam move.
- In Graphics → Picture, the station AI can fade walls in the camera’s way and show scrolling binary on walls in camera coverage.
- Hide chat, key labels or status shortcuts in Settings → HUD and choose Docked shortcuts and the floor changer separately.
- Search Controls by action or key, see inactive shortcuts, and resolve conflicts before rebinding or restoring a key.
- A potted plant holds one small item that you can retrieve by right-clicking the plant and clicking the item in its window.
- On SS14 faithful controls, left-click a potted plant with an empty hand to take the item hidden inside.
- Chat defaults to compact (Settings → Chat). Both layouts use `;`, `#` and `*` for channels and unknown `*word` for custom emotes.
- Ctrl+T cycles chat channels in either layout. Right-click your worn headset to choose which departments to include.
- Drag combat mode and emotes from the actions menu to the action bar. Scream starts in the first free slot.
- Resize floating Status in the Docked HUD and drag it to the top edge. The zone selector stays beside the bar.
- Hide the version line during play in Settings → HUD → Details.
- Use the floor changer above the human HUD's zone selector to climb a ladder or fly between levels. Click the arrow for the direction you want.
- In Settings → HUD → Menus and interaction, choose a right-click list for the world, inventory, Nearby and Things here.
- Hide the top action bar in either HUD layout while keeping the actions menu and shortcuts available.
- Both HUD layouts show six equipment slots by default. Hiding the slots keeps their shortcuts.

### Fixed

- The station AI no longer highlights a floating tile when aiming through an opening and missing the room below.
- Security consoles and SecurEye show each camera’s own view and refresh it when the signal returns or the range changes.
- The AI view keeps its distance when moving past walls and doors.
- The station AI can look through a camera without the camera itself blocking the view.
- AI multicamera windows and pop-outs keep the direction you were looking when you placed them.
- The gateway stands upright and scales to the space under the ceiling. You can click through the opening while the portal is inactive.
- Chat highlight switches keep their labels when the window is narrow or the text is large.
- Docked Status wraps icons and shortcut pairs to fit the bar, even when chat takes up most of the height.
- Third person keeps prone characters in view, and carried lights follow their bodies when they lie down.
- Flat items stay flat as you pull them across a floor or table and let go.
- The docked map has one frame, with pan and zoom controls across the full map area.
- Shortcut labels distinguish the number row from the numeric keypad and shorten to fit small HUD slots.
- Potted plants are drawn and picked at their full tile size instead of half of it.
- Alt-click and Alt+E now target the item under the pointer in an open inventory storage panel.
- The orange corner above the active hand's letter in Graphite Ember no longer has a one-pixel gap.
- When a blast tears up carpet, any fire it starts now burns on the exposed plating.
- Worn slots in the inventory keep their normal size when the equipment row is hidden.
- A wheelchair rider who flies up a level without gravity takes the chair along, instead of rising alone and hanging stuck in the air.
- Ceruleans can stand up and swim at full speed in zero gravity, instead of staying stuck crawling slowly without legs.

### Changed

- New HUD layouts have larger slots and more readable chat at low resolutions. Custom sizes keep their earlier scale until reset.
- Size sliders cover a wider range. Reset sizes keeps your font, right-click size and window scale.
- Settings now groups the former Interface options under HUD, Sizes and Chat and keeps controls together on wide screens.
- Drag the divider on wide windows to resize the Settings preview, or turn the preview off.
- Upstream chat opens at round entry when enabled, leaving movement keys free until you type.
- Say remembers the last channel you chose and used this round. Drafts keep their original destination.
- The Settings preview fits the full HUD over the lobby artwork and shows the current map when available.
- Human characters have visible depth, lie flat on floors and beds, and can be selected along their visible edges.
- Spacevines hug the floor, while paper bins, stationery, cards, disks and circuit boards lie flat on floors and tables.
- Overlapping loose items spread slightly when they land so you can click their exposed edges.
- In SS14 faithful, a left click with a tool tries the right-click action if the target has no left-click action for it.
- In SS14 faithful, / starts a chat command and Ctrl+\ opens the dev menu.
- In SS14 faithful, Space still moves you up a level when possible and no longer puts you in throw mode.
- World Interact (E) opens storage on the floor or a table, even with a full hand.
- In SS14 faithful, Z opens a nonempty fancy box, the donut box lid follows its panel, and right click or Alt+click draws a donut or match.
- In SS14 faithful with use in hand enabled, Z equips clothing with no action of its own and can swap a worn garment into your hand.
- Saved controls now keep only your changes to each preset, so untouched actions follow later updates to the preset.
- In SS14 faithful, use 1 to 9 for abilities, the arrows to change ability pages and keypad 1 to 6 for equipment.
- The regular flashlight points right in either hand on the HUD, whether on or off.
- Headsets start with all keyed departments on. Turn one off in Radio to stop sending and receiving on it and skip it when cycling chat channels.
- In SS14 faithful with use in hand enabled, Z closes only the container view it opened and a donut box stays open while you browse it.
- The belt contents bar and its switches are gone. Hold the worn belt’s slot key with an empty hand and scroll to choose an item.
- The minimap follows HUD scale in both layouts and keeps its own floating size and text settings.
- The host admin (an admin playing on the server's own machine) can spawn mobs from the dev console past the 100-per-run limit.

## [1.26.0-pre-alpha] - 2026-12-13

### Protocol

- Network protocol 112: clients and servers older than 1.26.0-pre-alpha cannot connect to this version.

### Added

- Holding V (anatomical focus) shows the body zones of the person you look at, each coloured and named, with the one you aim at outlined; animals and cyborgs show one "whole body" tag.
- Holding V shows a lost limb as a faint area in its zone's colour with a dashed outline, its tag reading "MISSING".
- Xenomorph queens, praetorians and standing hunters are hit by body part (head, chest, arms, legs); holding V shows their zones. Other xenomorphs are still hit as a whole.
- Settings: Reset all settings puts every setting and key binding back to its default and restarts the game.

### Changed

- On MetaStation Tall the client uses about 300 MB and the server about 800 MB less memory.
- Floors changing on a level you are not on (a space ruin's anomalies) no longer cause hitches: they are redrawn when you get there.
- Anomalies no longer make the game stutter: their wavy look updates ten times a second and they appear without a hitch.
- Graphics: Draw distance and Object distance are set in chunks of 8 tiles; nothing is drawn past the draw distance, for ghosts too.
- Changing levels stutters much less: the client works out a level's light on all the CPU cores.
- The map editor's green and blue ceiling marks are off by default: View, Ceilings shows them.

### Fixed

- Bitrunning domains set on Lavaland or the Ice Moon keep their planet's air under the open sky instead of venting it to space.
- A thrown paper plane glides upright instead of tumbling end over end.
- A crate mimic is drawn as the same 3D crate as the real ones, so it no longer stands out as a flat picture.
- Magic bolts (the magicarp's, a wand's) fly as thick glowing bolts like a laser's instead of a flat picture.
- Dead xenomorphs and other basic mobs whose corpse is drawn from above now lie on their side instead of standing upright, also on tables.
- The far camera now sees into one-level rooms on MetaStation Tall too: the floor of the level above no longer covers them.
- A ghost, an admin in noclip, the AI's eye or the blob's overmind going up the stairs now reaches the level above instead of passing under its floor.
- Broken flooring lies flat on the floor, and a held broom sits right in the hand.

## [1.25.0-pre-alpha] - 2026-12-12

### Protocol

- Network protocol 111: clients and servers older than 1.25.0-pre-alpha cannot connect to this version.

### Added

- Each release carries a Windows server beside the Linux one, with a signed manifest from which the launcher downloads the server for your system.
- Drug trips move: the mushroom's colours turn and shimmer, the waves drift; cannabis, the plain high and stimulants each get their own look.
- Being drunk or concussed doubles the picture in a turning circle, poisoning tints the view a pulsing sick green.
- Dizziness sways the first-person view (and the aim with it); a drunk or confused walk weaves and drags instead of snapping sideways.
- Settings, Camera: Reduce screen effects weakens the double vision, waves and streaking edges.
- Throwing up pours a visible stream from the mouth for everyone, and bows your own first-person view to the floor.
- Settings, Audio: pick the sound output device and the microphone used for speech to text.
- The aquarium, the bioelectricity generator, the roulette table and the navigation gigabeacon are 3D models; the fish swim inside the tank.
- Rounds keep things for the next: piggy bank money, framed photos, trophies, bottled messages, engravings, chem recipes and your scars.
- Quirks: the Character Setup's Quirks page offers the neutral and positive quirks, and the round gives the ones picked, late joiners too.
- The morph hides as any object it sees and eats the unwary; the jungle's mega arachnid lurks and snares, and seedlings tend the trays.
- Negative quirks: from asthma, addictions and a wheelchair to a family heirloom, each with tg's effects; they balance the positive ones.
- Veterans of 5,000 hours can don their gamer cloak, the uplink's blackouts and job shuffle virus are for sale, and peg limbs attach by hand.
- The lipid extractor drains a well fed occupant's nutrition into meat (an emag lowers its limits), and animals bleed their own blood.
- Achievements: tg's achievements and scores are kept between rounds, shown in the Achievements window and listed at the round end.
- tg's stat panel: a window (F7) with the round's status, a tab for each verb category, and the MC and Tickets tabs for admins.
- Object verbs like Flip cap and Rename photo on the right-click wheel; the round-end report opens in a window you can reopen, also next round.
- tg's stat panel: a window (F7) with the round's status, a tab for each verb category, and clickable MC, Tickets and SDQL2 tabs for admins.
- Achievements are now given in play, as in tg: from the swirlie and the vendor squish to the legendary miner and the Fishdex's catches.
- Map editor: click or pick the floor decal under the mouse; the facing shows all eight ways on framed tiles; decals show their colour.
- Map editor: a box in the view's corner turns the selected thing any of eight ways and moves it by pixels, with the numpad and arrow keys.
- Map editor: change an open map's size: add or crop levels, columns and rows on any side, with undo.
- Map editor: star a whole branch of the palette into a favourites folder; effects split into cleanables, debris, spawners, helpers; posters.
- Map editor: a wear tool rusts walls and breaks, burns or tears up a chosen share of the floors with tg's own types.
- Map editor: wearing a worn tile again changes its look, and the wear tool can repair tiles; it wears every tile by default.
- Map editor: a view gizmo in the view's corner shows the axes and the compass; click an axis to look from that side.
- Map editor: random dirt stays put while editing and a map can turn it off; the wear tool cleans grime, re-rolls worn looks (a New look box).
- Map editor: a new map starts with random dirt off; broken tiling stays over the pipes under it after an edit.
- Map editor: a pasted dock no longer leaves a shuttle behind that undo and the erase tool could not remove.
- Map editor: a shuttle shown at its dock (the Show box) is drawn see-through, so it is not taken for part of the map.
- Map editor: hovering a 3D model outlines the whole thing, not the piece of it under the mouse.
- Map editor: walls, floors and ceilings of a shuttle's map can be erased again (an erase put the hull wall back).
- Map editor: R or the Turn button turns a copy before it is pasted.
- The station has an outer skin: floors and walls show their underside from below, the top ceilings a roof (the editor's Hull switch).
- Map editor: a shuttle map opened alone joins its walls (a diagonal corner on the map's edge stopped the smoothing).
- A duct joined to a plumbing machine runs on under it; holding a plumbing constructor, duct stack or plunger marks free inputs (red) and outputs (blue) with arrows.
- The held-item hint strip shows Shift+Wheel to turn the RPD's next pipe while its ghost is on the floor.
- Ghosts, the AI, the blob overmind and camera consoles see through the far third-person camera; the dev All four button turns it on too.

### Fixed

- A shot's hit flash on a body is drawn where the beam struck it, not off to the side of the arm or leg it hit.
- Smart fridge: clicking an item takes one, a right click takes them all, in both the list and the grid.
- Food with nothing in it, such as a strange plant that rolled no chemicals, no longer shows the Z Eat hint.
- Ripe tower caps are harvested into logs again; the click did nothing before.
- The plant analyzer shows mushrooms (tower caps and other fungi) grown instead of an ERROR icon.
- Z with the eat-in-hand setting eats an apple again; only an apple with a worm in it pulls the worm out.
- On multi-level maps the stars no longer light rooms under a roof: MetaStation Tall's maintenance is dark again.
- Pulled things follow their puller's own path a tile behind, for every viewer, and settle on their tile when he stops.
- A thing pushed and then pulled no longer crawls far behind or rides ahead of its puller; it settles on its tile after a second, smoothly.
- The first push of a crate or locker is smooth: it no longer stands still and then jumps ahead.
- The click that moves a pulled thing now glides it onto the tile instead of leaving it short or jumping.
- A rider and his seat (wheelchair, chair, roller bed) move as one, in his own view too.
- A hydroponics tray's plant and a bed's sheet move with the tray or bed when it is dragged.
- Wind no longer shows crates and lockers blown into each other: they move by whole tiles.
- Crafted structures (an aquarium, a chair) stand on the tile you aim at, never on the tile you stand on.
- Speech shows over speakers again, vending machine slogans included, sized as in tg and in tg's own fonts.
- The third-person camera passes through vines and curtains instead of stopping at them like a wall.
- The stat panel no longer opens at join for players whose older save had it on; F7 or its button opens it.
- Aiming at a machine no longer picks the pipe, cable or blood pool on the floor under it.
- Alien resin floor that grows during a round no longer covers the items on it or shifts with the view direction.
- Two puddles or stains on the same floor tile no longer flicker through each other.
- Smashed bottles and glasses now look broken instead of keeping the whole bottle's sprite.
- Rolling a rollie and adding ingredients to custom food (sandwiches, bowls, pizzas and the rest) did nothing.

### Changed
- Classic TG keys: tg's admin keys are on Shift with their F key (Shift+F3 admin say and so on); the plain F keys are the game's own again.
- The game keeps the logs of its last 30 runs instead of 5, so the launcher's Logs tab can show them by day.
- Guidebook: the wiki's guides download with their text, so search finds any of them at once; pictures per guide; a button deletes the wiki.

- Names no longer float over other characters' heads, as in tg; admins can turn them on in the dev menu.
- The stat panel starts closed; open it with F7 and it stays as you left it.
- In cursor mode (Tab, the inventory, an open window) a click on the world clicks what is under the pointer.
- The wires window names each wire in its own colour, has the Attach button for a signaler and fits its rows without resizing.
- Machine windows take the interface theme's frame, button and hover colours, as Settings does.
- In the SS14 faithful keys Space holds the throw mode until a click again, as before 1.24.0.
- The Die of Fate works: roll it for one of twenty fates, from dust or a monkey's body to a free gun, a dice servant or becoming the wizard.
- The cheese spellbook, Lesser Heal, the honk and flying staves, the party and safety wands and the paper robe's stickmen work.
- The veil renders open rends that pour out cows, clowns or a tear in reality, and the cube ruin's wish granter grants its wish.
- The wizard's MODsuit runs on its wearer's sanity through its soul shard core, and hosts can call a midround wizard from the ghosts.
- Settings > Controls binds tg's other keys (targeting, emotes, robot and admin keys); alt-click an action button to bind it to a key.
### Changed

- The smart fridge, the mop bucket and the janitorial cart have new models, and the cart carries real tools instead of box stand-ins.
- The number keys now default to tg's bottom-bar slots, with hold-and-scroll to draw from the belt and backpack; servers can still choose the belt hotbar.
- With an item in hand, the crosshair's prompt and the wheel no longer offer a generic left or right click on what you look at; tg's own lines and named actions such as loading a gun stay.

### Fixed

- Looking where a lost arm, leg or head would be now aims at that limb, so a surgeon can attach a new one.
- An item lying on a table takes the click before the table, from any side and angle.
- The game window now opens inside the usable screen area, clear of the taskbar.

### Fixed

- An admin SDQL query nested too deeply is refused as a parse error on every server, whatever its operating system, before it can run.

## [1.24.0-pre-alpha] - 2026-12-09

### Protocol

- Network protocol 107: clients and servers older than 1.24.0-pre-alpha cannot connect to this version.

### Added

- Items a machine makes or drops no longer vanish inside it: they fly out in front of it one at a time, with a pop or the machine's own sound.
- With the inventory open, clicking the world uses your held item on it: put produce into a machine or open a door without closing the inventory.
- Graphite Ember now uses its own HUD artwork for hands, slots and buttons.
- Added the Wizard: a host can queue it from the Dynamic panel; illustrated spellbook, apprentices, magical events and the Grand Ritual.
- Added a Docked HUD option (Settings, Interface, HUD layout): a side bar with resizable map, Status and chat panes, status shortcuts and belt cells.
- The Docked HUD group has its own Open containers choice (inventory or compact panel); the compact panel stays the default there.
- Admins can play a web track to everyone (the server fetches it with yt-dlp), upload jukebox tracks and Lua scripts from their computer.
- Server polls players vote on from the lobby; admins get tg's poll management, sticky bans, the VPN whitelist and the achievements panel.
- Admins get tg's notes, memos and watchlist, the known alts panel, player ticket history and playtime tracking with playtime-gated jobs, saved across rounds.
- Admins get tg's people verbs: jumps and gets, Send Mob, the narrates, subtle and headset messages, Announce, Drop Everything, Rejuvenate, OSay.
- Admins get tg's Player Panel: a searchable list of every player and each player's own panel of actions.
- Admins get tg's smites and fun verbs: the Smite list, Gib, Dust, EMP, Explosion, (DynEx) bombs, Polymorph All, Mass Zombie, Mass Modify Traits, Mob Worm.
- Polyjuice past its cycle polymorphs the drinker into a random creature, as in tg.
- Admins get tg's spawning verbs: Spawn, PodSpawn, Spawn Cargo, Spawn Object-Mob, Give Spell/Action/Disease/AI Controller, Manipulate Organs.
- Admins get tg's spawning windows: the Spawn Panel and Spawn Search, the Beaker Panel, Select Equipment, the Outfit Manager and Editor.
- Admins get tg's round-event tools: Trigger Event with event options, Command Report, security level, weather, cinematics and the Secrets panel.
- Admins get tg's Summon ERT, shuttle verbs, the Shuttle Manipulator and the CentCom supply pod launcher with its Supply Pod smite.
- Admins get tg's Law Panel, Borg Panel, PDA messages, Fax Panel and the CentCom newscaster; faxes sent to CentCom reach the admins.
- Admins get tg's Game Panel, server verbs, Manage Job Slots, lag switches, panic bunker, ghost pool protection and the admin sound verbs.
- Admins get tg's Requests Manager for prayers, CentCom messages and faxes, Investigate, the round log viewer, and the policy, trophy and painting panels.
- Admins get tg's build mode: on-screen buttons and click modes to build, fill, copy, delete, throw, edit variables, explode, smite and dress.
- Admins get tg's debug verbs: Del-All, air status, Test Areas, Spawn Ruin, View Runtimes, the Controller Overview, Atmos Control Panel and Behavior Tree Viewer.
- Admins get tg's AGhost and mapping verbs: camera and intercom ranges, map reports, counts, Debug Z-Levels, map templates, Fix Air, Tweak Component Ratings, light debug.
- Admins get tg's debug windows: Spawn Light and the light controller, colour-blind test, Event Logger, Filterrific, chem recipe tester, path test.
- Admins get tg's Advanced ProcCall, Atom ProcCall, View Variables' Call Proc and Add/Remove Component, and build mode's proc call mode.
- Admins get tg's SDQL2 queries (SELECT, UPDATE, CALL, DELETE over the world), with halt, run and delete links in chat.
- Admins get tg's Lua editor: Luau scripts that react to signals, run on timers and call tg's procs, with tg's SS13 library.
- Server owners can turn on playtime tracking and the VPN check in config/server.txt.
- The large and huge shuttle engines are now 3D models spanning their 2 x 2 and 3 x 3 tiles.

### Fixed

- An empty detective board's notice is drawn at its normal size instead of filling the window.
- Items on a rack lie on its shelves again instead of under it, also when thrown or dropped there.
- Small spilled-liquid puddles no longer twitch with a looping splash animation; they lie still on the floor.
- Produce, seed packets and other items in a bag or storage look the same in every cell instead of each sitting at a random offset.
- A closed airlock you push into without gravity, or bump while cuffed, no longer starts opening and snaps shut again.
- Drifting off the station's edge into the next space level no longer stops you dead on arrival; the drift carries on as in tg.
- A thrown drink spilling a little more than a puddle could hold no longer freezes the server.
- The bitrunning, mining and kitchen order consoles show their list of goods under the tabs and fit their window.
- The R&D console: a node's design icons sit side by side in a wrapping row, as in tg, instead of one per line.
- A cyborg that joins late while the arrivals shuttle is away now gets its laws when the shuttle docks, instead of staying without any.
- Four Hands keeps the two extra hand slots aligned with the primary hands.
- The Wizard's spellbook follows /tg/: refunds only at the lair, the four approved loadouts, the locked Challenges page and tg's info window.
- Buying a maxed Summon Simians or Untie Shoes again no longer adds a second gorilla form, an extra summon or a repeated notice.
- Crew taught a Wizard perk by Mass Wizard Teaching now see its icon on their HUD.
- Fixed a server crash when weather replication encountered stale map cells.
- Room beauty follows the current area when a floor tile is reassigned under a player.
- Settings text, chat hints, radial wheel labels and the console's `ui` help now name the keys you have bound, not the defaults.
- Clicking the HUD's Run/Walk button now switches walk and run.
- Graphite Ember's hand boxes now face the right way, with the L and R letters on their outer corners.
- The Docked bar's inner edge shows a line in cursor mode, its resize grip is wider, and its tooltip says when the panes are locked.
- With the compact panel chosen, opening a worn toolbelt shows its slots in the panel instead of opening the full inventory.
- Point can be bound to Shift with the middle button in Settings, and the SS14 faithful controls bind it there by default.
- Admin mutes now silence a player's say, emotes, OOC and prayers.
- Chat links (JMP, CANCEL, names) click reliably, also with the chat collapsed; clicking or selecting in the log keeps the input open.
- The world under the chat window is no longer hovered: no outline or tooltip shows through it.
- Admin JMP and VV links in chat work again, and so do the Round Status buttons of Check Antagonists (shuttle, round end, reboot).
- Reload Admins now sees edits to the admin files.
- View Variables' Explosion, EM Pulse, Gib, Drop Everything and direct control actions work.
- The player panel's Make Human works.
- The Secrets panel's list buttons open their lists, and Atom ProcCall offers objects, turfs and areas.
- An admin action that is not available yet says so instead of doing nothing.

### Changed

- In the SS14 faithful keys, a single press of Space throws the held item at the crosshair, with no click after it.
- Grown produce and drinks lying in the world are drawn smaller.
- New characters get a random voice pitch along with their random gender-fitting voice; existing characters keep theirs.
- In-game bug reports can go to a Discord forum channel, one post per report titled by the report.
- Bug reports also carry the CPU, memory, graphics driver, FPS and where the camera was looking.
- The Classic TG key preset is now /tg/station's own default keys.
- Classic TG keys: Shift+click examines, Ctrl+click pulls, Ctrl+1 and Ctrl+2 are the pockets.
- Classic TG keys: PageUp and PageDown change level, F11 is fullscreen, F12 hides the HUD.
- A third key preset, SS14 faithful, uses SS14's own keys.
- SS14 faithful keys: WASD, Shift+F/G/H pockets, 1 to 9 use the abilities on the row showing, Shift+1 and Shift+2 turn the row.
- F1 opens the admin ticket (in Classic TG too, as in /tg/).
- SS14 faithful: U opens the Character entry and F10 the escape menu.
- New setting "Hold to switch walk and run": hold the walk key to switch, let go to switch back, as /tg/'s C does.
- "Hold to switch walk and run" is on in Classic TG and SS14 faithful.
- Each row of the Keybinds page has two small buttons: restore that action's keys of the control preset, and unbind it.
- The Classic TG keys start with "Use in hand: eat, drink, open" off again; the switch stays in Settings, Controls.
- SS14 faithful controls no longer bind Quick transfer, so Ctrl+click is only the pull there, as in SS14.
- The Controls keys page lists only the inventory keys of the mode the server runs (Hotbar or Slot keys); a switch there lists both.

## [1.23.1-pre-alpha] - 2026-12-06

### Fixed

- Slower PCs no longer drop with "The connection timed out" while a big map loads; hosts can tune NETWORK_TIMEOUT without a restart.

## [1.23.0-pre-alpha] - 2026-12-06

### Protocol

- Network protocol 106: clients and servers older than 1.23.0-pre-alpha cannot connect to this version.

### Added

- New 3D shower, toilet and washbasin: water falls and splashes, swirls down the flush, runs from the tap and fills the basin; 3D chain-link fences.
- Guidebook: Ctrl+F finds text in a page; Forward, text size, bookmarks, reopening where you left off, bigger pictures; tidier wiki tables.
- A new playable species, the Dwarf: short and broad, tough against blows and poison, quick with tools, slower on foot.
- The blob now fills its tiles to the ceiling with murky, see-through jelly in its strain's colour: you can't walk or shoot through it.
- The blob can be played: a ghost becomes its overmind, flies its eye over the station, places the core and grows it with clicks and tg's blob HUD.
- The blob overmind's powers have their own rebindable keys (1 to 6, Q, E, R, H) in Settings, shown on its HUD buttons.
- Dwarves run on ale: drink to reach tiers that heal and speed tools, start the shift tipsy with a pewter flask, and sleep off too much in a coma.
- Floor spills mix and change phase. Scoop powders, watch cleanbots scrub spills, and detect chlorine and fluorine with an analyzer.
- Dev Player tab: a per-player Far camera switch lets the third-person view rise over the walls, back off ten times as far and see every level.
- Dev Player tab: the player list names each player's character, and the switches wrap to the panel's width.
- Lavaland's geysers bubble in the caves: the plumbing pump draws their chemicals, and a mining scanner discovers them for points.
- Space around the station is no longer empty: seven levels of space ruins and an empty one, and drifting off an edge carries you to the next.
- The mining scanner pings near an unclaimed ore vent and lights up its minerals.
- An abandoned white ship waits at a dock in space, with its navigation computer, beacons and remote, ready for a crew to take it.
- The emergency shuttle catalogue is complete: the Scrapheap Challenge, the Arena with its deadly arena, and the pod and cramped shuttles.
- Hydroponics harvests pay out one item at a time, each flying from the tray to your feet or into your plant bag; tray actions show a burst and a sound.
- Chat shows tg's little pictures: the item before an examine line, a scanner, a bomb or a beeping assembly before its message.
- Chat text takes tg's sizes, fonts, glows and animations: huge danger lines, the clown's Comic Sans, a glowing Mansus, a pulsing hypnophrase.
- Speech emphasis works as in tg: |italic|, +bold+, _underline_ and ^small^ in what you say.
- Space ruins come alive: the meteor heart and its spines, the meat derelict's traps, the Cybersun ship's password vault, lore terminals.
- The old station's MOD installer and R&D server work, and the haunted trading post sets its tripwires, overloader traps and self-destruct.
- Space ruins are defended: living floors, flesh limbs, the mad piano and the Cybersun AI core; the experimental cloner and minebots work.
- Build your own shuttle: lay rods in space, floor it, mark it out with shuttle blueprints, add a console and engines, and fly it.

### Fixed

- The experimental destructive scanner has a new model whose tube slides down into the floor and back up as it scans.
- Holding food or an open drink shows its Eat or Drink key in the hint strip.
- Seated, the chair's wings and armrests no longer catch clicks meant for what is beside you (the theatre's piano); clicking the chair still gets up.
- Fixed heat spreading after wall melts and invisible humanoid NPCs. Added optional Compact Container and opt-in Round Logs on Disk.
- Doomsday announces detonation station-wide, and Enhanced Surveillance relays nearby crew speech to the AI.
- Table frames are 3D: wooden and alien frames got models, and a frame thrown out of a broken table no longer turns flat.
- Map editor: selecting a thing no longer floods the log with errors from the Transform box.
- Third person: the side offset holds until you look nearly straight down; the camera no longer creeps in at a wall you walk into.
- The inventory always shows your whole character: a sprite set high in its icon, like a monkey's, no longer loses its head and hair.
- The action wheel no longer lists one action twice (a crate's Close on both buttons); an unnamed click shows as "Use" with its button, not "Alt-click".
- The thing behind an open window is no longer outlined or named in a tooltip while the mouse is over the window.
- A thrown thing that something teleports mid-flight no longer keeps flying its old path from the new spot.
- The space ruins' own shuttles load at the round's start, and the DJ station ruin loads its rooms.
- Deployable items that unfold into a machine or a structure no longer fail to set up.
- Without gravity, a key held through a drift moves you on as soon as you stop at a wall, without a jerk back.
- Seed packets lying in the world are drawn smaller, closer to their size next to other items.
- The chat lines shown while the chat is closed stop a quarter of the screen down instead of running off its top over the status icons.
- Books show black text on a white page with bold headings and numbered or bulleted lists, instead of one long line of raw text.
- Books, papers and windows lay out their HTML as a browser does: centred text, tables, rules, paragraph spacing, list indents, underline.
- Formatted text in the newscaster, newspaper, comms console, bounty and other windows uses the window's text colour and shows in full.
- Tables are laid out as in tgui: spans, backgrounds, pictures and nested tables in cells; chat tables keep their columns; code is monospace.
- Ripe mushrooms in a hydroponics tray show their grown picture instead of a red ERROR sign.
- Hydroponics trays: auto-grow lights the basin walls gold and orange as in SS13 with a dimmer yellow glow; soil shows in the basin; lights on both sides.
- Particle effects stay inside their area as in SS13; tray pollen is sparser and drifts up slowly from across the basin instead of streaming up like fire.
- Wall-mounted things such as air alarms sit centred in the "Things here" grid and the Nearby panel instead of hanging below their cell.

### Changed

- Server option `inventory_keys=slot_keys`: 1 to 6 are tg's bottom slots (hold a storage's key and scroll to draw) instead of the belt hotbar.
- In the inventory the zone selector moves down into the bottom-right buttons, so the storage column is taller.
- The pull button moves above the resist button, in line with the other bottom-right buttons.
- Z eats and drinks held food with the Classic TG keys too; the switch stays in Settings, Controls.
- Every Alt-click now says what it does (Flip, Zip, Remove tank, Open / Close) on the wheel and in the hints; one that only refuses is not shown.
- MetaStation_Tall: wall fixtures in the bar, theatre and lounge (cameras, signs, intercoms, an air alarm, an APC) moved along their walls.
- F5 switches between first person and the third person, which is always the free look; the plain third person is gone.
- Third person: the camera stays inside the room, easing in at walls and ceilings, and shows tall rooms whole; debug panel sets its offset and zoom range.
- Guidebook: pictures in the guides (icons, characters, items, screenshots) are drawn twice as large.
- Guidebook: "Get guides from the wiki" fetches only the list; each guide downloads when you open it and press Download, and stays on disk.
- Third person: the camera sits 0.4 m off the shoulder by default instead of 0.6 m.

## [1.22.0-pre-alpha] - 2026-12-04

### Added

- Map editor: a Floor decals palette category; clicking a floor again selects its decals one by one, to turn or delete them.
- Map editor: a Transform box in Properties shows the selected thing's tile, level, pixel offset, dir and world position, and edits them.
- A bedsheet on a bed lies flat on its mattress, sized to the bed; on the floor it is a 2D item like everything else.
- The pod control computer, also on the auxiliary base and the syndicate drop pod, is a 3D wall console with its animated screen.
- New 3D models for the oven, the range (its burners now light up), the stairs and the open laptop.
- New 3D models: the stove, the coffee maker, the griddle stand, the reagent grinder and the food cart's tent, each showing its tg states.
- The smart fridge's display lights when powered; the dehydrator shows what it dries and its open panel.
- Hydroponics trays are new 3D models with water and soil in the basin; the plant stands in it as a solid sprite that grows, ripens and dies.

### Changed

- The big chat window starts closed when the round begins; it still opens in the lobby.
- MetaStation Tall: the one-level rooms (mostly maintenance) have a flat plating roof on level 2 instead of solid wall blocks.
- Cobwebs in rooms two or more levels high hang under the ceiling instead of halfway up the wall.
- Buttons on tables lie on the table top as their 3D model instead of standing as a flat picture.

### Fixed

- Edge outlines no longer flicker through the haze of a storm or other weather.
- Vitals displays and brig timers on the upper level of a tall room link to the table, bed or cell below them; surgery reads such a display.
- Species feature icons in the character menu show their tooltips on hover again.
- Floor tiles drawn by their dir: a dark side or corner tile's edge faces the way the map says, so the edges of a room line up.
- Map editor: Shift adds to a single selected tile or thing; a wall-mounted thing dragged onto another wall, on any level, hangs there; a large painting is clicked over its whole width.
- A cryo cell takes a patient dragged onto it, awake or not, and you can climb into an open one by dragging yourself onto it.
- Researched surgeries reach the operating computers, and researched upgrades the medbots, again.
- A closer look at a ghost shows its details instead of an error.
- Speech in a holopad call reaches the person who placed it again.
- Digitigrade legs in a jumpsuit or a suit are drawn in its colour instead of failing to draw.
- Escape pods load when a station trait makes them cramped or luxurious, instead of leaving their docks empty.
- The patient in a cryo cell is seen standing inside its 3D model, bobbing while the cell runs.
- Walking into a closed door at an angle no longer slides you along it: you wait at the doorway and walk in as it opens.
- Thin windows stacked on two levels join into one pane, with no frame across the line between the levels, as the full-tile windows do.
- Smoke and steam stay under the ceiling of their room instead of rising through it as a cloud over the roof.
- Rooms two levels high are lit evenly: the bounced lamp light no longer steps darker at the line between the levels.
- Burning air is brighter: its flames glow and fill more of the tile, so a fire reads clearly from outside and inside.
- Shutters closed over a window cover every face of the window block, not just the two faces of their own plane.
- A space ruin's steam or smoke no longer floats as a cloud in the sky over MetaStation Tall's roof.
- MetaStation Tall: thin windows go up to the roof, and glass doors have the same thin window above them.
- MetaStation Tall: doors and shutters on the second level face the same way as the ones under them.
- MetaStation Tall: shutters in the upper windows stand on both faces of the glass again, not inside the window block.

## [1.21.0-pre-alpha] - 2026-12-04

### Protocol

- Network protocol 105: clients and servers older than 1.21.0-pre-alpha cannot connect to this version.

### Added

- The blob grows: its core spreads tg's strain-tinted tiles, the crew break and burn them, and the Biohazard Alert sounds; its controls come later.
- Admins: View Variables shows any object's variables in its own window and edits, marks, tags and deletes it, as in tg.
- Admins: View Variables edits update the object as in tg (lights, position, health limits), and Mass Edit changes every object of a type.
- Admins: View Variables' header links rename, rotate, hurt and tweak; View Tags lists tagged objects in its own window.
- Admins: ASay, DSay, DeAdmin and `readmin`, Set Admin Notice, Stop All Playing Sounds and Reload Admins, as in tg.
- Admins: tg's Admin Verb Panel lists the ported admin verbs by category and runs them; `admin-verb` runs any of them from the console.
- Settings > Chat: tg's text highlighting, plus your name and job highlighted automatically.
- Esc > Guidebook: your controls, the maps and the settings, searchable with Ctrl+K, and the /tg/station wiki, downloaded only when you ask.

### Changed

- Settings > Interface: the chat has its own background opacity, down to none; typing in the say bar shows the chat in its window's place.
- Speech to text uses NVIDIA Parakeet for 24 languages: far more accurate and faster; Whisper stays for the other seven.
- The chat translator uses Tencent's Hy-MT3, made for translation: lines go straight between 31 languages and SS13 slang is understood.

### Fixed

- The violin, sax and other MIDI instruments are really heard now: their notes are re-encoded, and the client no longer logs 531 errors at start.

## [1.20.0-pre-alpha] - 2026-12-03

### Protocol

- Network protocol 104: clients and servers older than 1.20.0-pre-alpha cannot connect to this version.

### Added

- Library uploads last across rounds, wanted posters show the person's photo, and the violin, sax and other MIDI instruments are heard.
- Drags onto yourself in the radial (open a bag, fold a wheelchair), raptor taming's arrows and hearts on the HUD, and the psyker's echo sight.
- Carry a grabbed, lying crewmate over your shoulders or ride piggyback on your grabber (Carry and Piggyback on the radial); the view rides along.
- Sleepers: shut a patient inside and inject chems from its window; the syndicate, old and party pods come too, and an emag scrambles the buttons.
- Trash bags scoop up a whole pile, blocked shots flash, the tram's slam breaks floors, slips drop held items, sheets or cable mend robotic limbs.
- Fantasy affixes: mythril items roll a +N or -N quality and magic words in their name; cursed items show a coloured outline, great ones a glow.
- Traitor gear: CRAB-17 crashes the market, the collar bomb, brainwashing, the syndiCard, supermatter sliver theft, the harpoon gun and the Ansem/SC.
- Zoomed views (binoculars, scopes, farsight) see further; trade blockades strand the cargo shuttle; disco anomalies; domains' props and barmaid work.
- Shots set off held grenades, rifles take bayonets, trapdoors drop people a level, and the living duffel bag and the spess knife arrive.
- Ride wheelchairs, skateboards (ollie, kickflip, grind), the scooter, wheelys, the bicycle, the speedbike and the golf cart, or an emagged ED-209.
- Exosuits are built from their chassis step by step; carded AIs and MMIs pilot them, malf AIs seize them; their syringe guns and tasers work.
- Bodies and species: meltdowns make corgis and crabs, pods grow people, telekinetics search cabinets, held shields block, golem shells wake, oozes grow.
- Creatures: the vibebot plays songs, monkeys open airlocks, Cayenne carries the disk, a pAI drives a bot, a crafted butter bear wakes with a brain's mind.
- The flatpacker packs machine boards into flatpacks; the mail sorter sorts mail; the radioactive nebula glows and irradiates; RCDs use the ore silo.
- Custom vendors sell your priced items to others; tattoo kits engrave a memory; spray cans paint faces and robotic limbs; syringes ride in foam darts.
- PDA photos: the camera app, scanning and printing photos, NanoPaint, photo attachments in messages; the restock tracker and space betting apps.
- Null rod forms work whole: right-click stabs, butchering, walking staves, the chainsaw hand, the possessed blade's ghost, the vorpal scythe.
- Handcuffs bind a briefcase, toolbox, medkit, cane, sword or drink to your wrist: a dropped one stays chained to you; the alert takes the cuffs off.
- Suicide from the escape menu: a held wrench, welder, signaler, timer, medkit, tank or other tool has its own suicide message, sound and effect.
- Pipes show the colour of the gas in them; canisters take a shielding cell; suit storage units, radios and C4 have wires windows; bowman headsets block bangs.
- Romerol raises the dead as zombies; cigarettes can choke you; the analyzer shows time of death; pest killer kills bugs; the chemical backpack injects.
- Water wets you, deep water makes you swim, tire and drown; hot springs; tools fall on heads; a click on its wall works a light switch.
- Settings > Interface: themes recolour the HUD, windows and chat, and draw /tg/ sprites across 9 HUD styles, unchanged. Classic is as before.
- HUD options: show backpack, belt, suit storage and worn slots without opening the inventory, a hands together/apart toggle, and nine action slots.
- Settings > Developer: the Port status window names the icon and state of what you aim at, in release builds too.
- New map: the North Star, tg's four-deck station, with its own arrivals, cargo, mining and emergency shuttles (`--map northstar`).
- New map: MetaStation Tall (`--map metastation_tall`), MetaStation with two-block-high rooms; windows, blast doors and shutters run floor to ceiling.
- A bindable Point key (on middle click it replaces swap hands; X still swaps), a Classic TG key preset, and hold Tab for a free cursor.
- Ash can be scooped into a container with space, full containers deny more scooping than their fill limit.
- Blood can be scooped from the floor and carries its DNA.
- Hints: see the keys and uses for what you look at. Basic or All show more, and hints can be hidden, faded or shown as text only.
- SS14-style keys, Z eats, drinks or opens what you hold, Alt+Z puts a cigarette in your mouth, E or a click sits in a seat. Off in Classic TG.
- Hints: a case-by-case list names clicks tg left unnamed ("Spin chamber", "Eject magazine", "Browse"), with no new network messages.
- Hints: more written names, for parts held to a gun ("Attach suppressor", "Load magazine", "Load bullets").
- Screentips: doors, fire and blast doors, atmos pumps, valves, filters and mixers, and tracking beacons name their actions. /tg/ faithful.
- Medical HUDs follow health at once; cameras lose sight behind closed doors; ghosts see data HUDs and bot paths; launch pads show their target.
- Screentips: walls, tables, grilles, conveyors, chemistry and botany machines, vendors, plumbing, the tram and other machines name tg's actions.
- Particles: steam over coffee makers and pots, burnt bodies and burning things smoking, acid bubbles, stink lines, pollen, wet drips; sparks fade.
- Particles: steam over coffee makers and pots, cold breath, burnt bodies smoking, acid bubbles, stink lines, pollen, wet drips; sparks fade.
- Screentips: items name tg's actions too: jumpsuits, ties, cards, folders, books, pizza boxes, the transfer valve, iron stacks and more.
- Clothing: pepper dirties visors, spray cans recolour clothes, dress others by clicking them, open worn bags from the strip menu.

### Changed

- The interaction wheel is redrawn: icon sectors, every label outside the ring, the aimed action in the centre, coloured by the interface theme.
- Things here opens a grid of the tile's items with the mouse pointer; the inventory's Nearby row is that grid too, growing until it meets your bags.
- Settings > Interface: a "Wheel and Things here size" slider; "Radial menu opacity" is now "Wheel opacity" and fades the wheel's centre too.
- Settings: rows are grouped for easier navigation and a less overwhelming first look; the window remembers which groups were open.

### Fixed

- The crosshair on someone's legs no longer slips between them to the floor: a grabbed player can aim at his grabber's feet and ride piggyback.
- Esc now closes the Settings window first if it is open, then the Esc menu behind it.
- The client log keeps long chat lines whole instead of cutting them at 120 characters; messages themselves stay capped at 1,024.
- Wall-tearing mobs such as mooks now stop once a rock wall is torn down, instead of tearing at it again with a server error. /tg/ faithful.
- A click on an item that wobbles past the drag threshold and is let go on the same place counts as the click again. /tg/ faithful.
- Clicking an item in a bag while holding something uses the held item on it (a lighter lights a stored cigarette). /tg/ faithful.
- Items no longer stay drawn in your hand after moving them to a worn slot (update_held_items() was missing). /tg/ faithful.
- Biting into food with a pill hidden in it now gives a flavor text warning in chat.
- Water vapor that condenses on the floor now cleans it and hurts slimes.
- Glowsticks are now tasty treats, give them to your kids!
- Floor food now rots over time.

## [1.19.0-pre-alpha] - 2026-11-29

### Added

- Admins: `forcenukies` makes the next round with 5 or more ready players start with nuclear operatives (`forcenukies off` cancels).

### Changed

- Settings: new players start from tuned interface defaults (HUD 150 % with per-element scales, smaller chat and dev windows, minimap 100 %).
- Controls: fullscreen is back on F12 by default.
- HUD: larger default scale (up to 300 %), the bottom bar always centred, tighter cells, a smaller bottom-right group with run/walk and pull back, the character on a backing.
- Playtest fixes: a stun ends the drag of oneself, the round-start text and tooltips no longer cover the inventory.
- Ctrl+right click now moves the pulled thing all the way to the tile at the crosshair, not one step.
- HUD: stamina bolt back under the mood face; resist and rest over combat and run; crafting and languages packed by the zone selector under Tab.
- Settings: own scales for the hotbar, action buttons, status stack, bottom-right buttons, effects, tooltip and ping/FPS; fixed-size version title.
- HUD: the bottom-right status and buttons keep their share of the screen's height at every resolution.
- Inventory: the character panel is half again as large on a see-through backing, and it and the bags shrink to fit low or narrow screens.

### Fixed

- Matching floor residues keep their reagents when they merge, including ant patches left by butchering.
- Successful wing repair surgery restores a moth's burnt wings and antennae.
- Escape menu: the player list shows each player's real ping instead of 0 ms.


## [1.18.0-pre-alpha] - 2026-11-29

### Protocol

- Network protocol 101: clients and servers older than 1.18.0-pre-alpha cannot connect to this version.

### Added

- Turn around in a standing body's context menu: after 3 seconds it faces you, or turns away if it already did.
- A backpack or any other worn bag can be taken off another player from the strip menu.

### Fixed

- A patient on the operating table lies in its middle, and people near or on it no longer float to the ceiling or jolt the camera.
- Players are no longer dropped with "connection timed out" by a network hiccup of a few seconds.
- Shots no longer vanish in mid-air short of the wall they hit: they fly all the way and burst where they land.
- Hover tooltips in windows (species perks and diet, recipes, seeds) now close when the mouse moves away.
- A crate or body you let go of stops following you at once, however the pull ended.
- The recycler's rollers now spin while it runs and stop when its safety trips or it loses power.
- Items lying near a wall no longer show up hung flat on the wall; only real wall fittings such as intercoms hang there.
- Mass drivers throw things and people their full range again instead of dropping them one tile off the driver.
- Items and people blown to a hull breach no longer stop on the hole left by a removed wall; the wind carries them out into space.
- Pasting a whole song into an instrument keeps its lines instead of squeezing it into one.
- Speech to text no longer opens the chat when you are not typing: the phrase is said at once, so you keep walking and your keys stay in the game.
- The PDA's main menu shows the alert level again, its ID buttons sit on the Details title row, and the messenger's buttons (Set Ringtone) sit in a row.
- The admin commands (traitor-panel, check-antagonists, ban, pm and the others) work from a player's dev console on a --client-console server.
- A PDA program that asks for an ID no longer covers the PDA's own close button, so it can't lock you out of the PDA.
- Overlays in windows cover only what tg covers: PDA and laptop programs keep their close button, the uplink keeps its tabs, and rows of buttons sit in rows.
- The blender (the reagent grinder) is drawn as its 2D sprite again for now.
- Long text typed or pasted into windows (an instrument's Import a Song, a paper's text) reaches the server instead of being silently dropped.
- The picture on a photo item is 32 x 32 pixels in a white frame instead of 8 x 8, so a held photo shows what is on it.
- The photo window fits its picture, with no empty space around a wide or tall photo.
- A camera's flash brightly lights everything within about 8 tiles for a moment, for everyone around, and the photo is taken in its light.
- Items given their own size no longer sink into the floor when you stand over them, and a slot draws a big item at that size too.
- Lavaland's gas no longer hangs as a purple haze over the station; gas is drawn only on your own floors.
- A name typed in character setup is kept when you close the window or press Ready instead of pressing Enter.
- A character name with letters the game cannot use (Cyrillic and others) is refused with an error instead of being silently replaced.

## [1.17.0-pre-alpha] - 2026-11-28

### Protocol

- Network protocol 100: clients and servers older than 1.17.0-pre-alpha cannot connect to this version.

### Changed

- New default keys follow Space Station 14: Shift switches walk and run, C lies down, Ctrl+Q throws, Shift+click examines; saved keys stay as they were.
- What you can do with the thing under the crosshair now shows beside it, each with your key; F3 shows ping and FPS in one chip at the top right.
- The health doll, health and mood stand bare at the right edge over the combat toggle in the corner; the zone selector shows only in cursor mode.
- Your hands sit either side of a ten-cell bar of belt, pockets and ID at the bottom centre; a strip above them names the held item and its keys.
- The hand boxes, the bar's cells and the worn slots under Tab are drawn with tg's own slot pictures of your HUD style.
- Tab (or I) shows your character with its worn slots round it and the chat at the left; click the sprite to use an item on yourself; damage closes it.
- Under Tab every bag, box and belt you carry is listed at the right with its room; drag items between hands, slots, bags and the floor, or Ctrl+click to transfer.
- A container you have open now closes when you walk out of its reach, as in tg.
- A container you open shows in the Tab inventory under your bags, and items lying next to you show in a "Nearby" row you can click and drop onto.
- Stripping someone now shows them beside your storages in the Tab inventory: click, drag or right-click their slots instead of a separate window.
- The inventory now opens with I only; Tab just frees the cursor, so using a machine no longer opens the inventory.
- Right-clicking an item in the inventory opens a wheel of what to do with it (internals, toggles, examine) instead of taking it in hand.
- Both right-click wheels now list every click a thing handles (right, Alt, Ctrl...) and its verbs, such as a jumpsuit's sensors and style.
- More Space Station 14 keys: E uses things with an empty hand, R quick equips, Shift+B/E/G/H/F fill or empty a slot, comma whispers.
- The prompt now lists every key for the thing you look at (E, Alt, Ctrl, Move here), and the strip over your hands the held item's own keys.
- K opens an actions menu: click an action to use it, drag it onto one of nine Shift+number slots shown at the top left; the scoreboard moved to Caps Lock.
- Number keys 1 to 9 work the belt bar again for settings saved before the bar (they had stayed on the action buttons, now on Shift).
- Alerts, hunger and stamina are small chips above the health doll, or left of it on a crowded screen, instead of a column at the right edge.
- Every chip's picture is centred and scaled so its art fills the chip, so hunger, stamina and alerts no longer sit small or off-centre.
- The swap-hands key sits on the corner of the other hand; a cuffed or missing hand gets a red border.
- HUD buttons that a key does are gone; G opens crafting, L languages, M navigate, and Offer item is in the right-click wheel.
- Aiming at a person hits their body, not their clothes, hair, backpack or held items, so every click on them targets the body part you aim at.
- Aiming or shooting at a person from the side hits the leg in front where the legs overlap; shots hit a giant's head and a body moved by a handrail.
- Attack and hit effects no longer take the next click, so a quick second attack lands on the person instead of the effect.
- Looking at someone's eyes, mouth or groin now targets it, as on tg's targeting doll: a screwdriver aimed at the eyes stabs them.
- A gun held to someone's mouth from the next tile is tg's twelve-second execution shot; from further away it is an ordinary shot at the head.
- The prompt beside the crosshair follows the body part you look at (Headpat on the head, Hug on the chest), except during a timed action.
- A patient on a bed or operating table lies face up, and a lying person can be turned over from the radial.
- The number keys now take items from your belt, pockets and ID slot and put them back; item action buttons moved to Shift+number.
- Looking down now shows your own body in the lower half of the view with the floor ahead above it; held items lower out of the way.
- Your own body is a target while you look down at it: the part under the crosshair is the one a click, a throw or an attack takes.
- Looking down goes further, to 135 degrees, and shows more of your own body: the crosshair climbs from your feet to your chest.
- The health doll's head has eyes and a mouth to use items on, and a Ctrl-click on the doll grasps the limb clicked.
- The prompt beside the crosshair shows only for things within reach; anything further away leaves the crosshair bare.
- A hit on an alien aimed at a body part it lacks lands on its chest instead of being refused.
- The chat window sits above the hotbar, see-through until you type; its buttons and input show only while you type, and chat lines clear the bar.
- Look down, hold the left button on your own body and let go on a table, chair, bed or closet to climb, sit, lie or get in; a click on yourself lands on release.

## [1.16.0-pre-alpha] - 2026-11-27

### Protocol

- Network protocol 99: clients and servers older than 1.16.0-pre-alpha cannot connect to this version.

### Added

- Cigarettes and their smokers give off smoke, and lighters', welders' and flares' flames flicker.
- Canisters can be recoloured in the colour menu, and vending machines' colourable products use it too.
- Concrete: pour it over a grille or catwalk to make walls and floors that cure in a minute and can be shaped while wet.
- Hulks smash: their punch dents and breaks walls, digs through rock, hurts people and animals, and damages machines and mechs.
- Photos show what the photographer saw: the camera's shot is rendered in 3D, shown in its window and on the photo; photo booths and picture frames work.

## [1.15.0-pre-alpha] - 2026-11-27

### Protocol

- Network protocol 98: clients and servers older than 1.15.0-pre-alpha cannot connect to this version.

### Added

- Aquariums and fish tanks: put fish in, feed them, set water and temperature, watch them swim and breed; the fish analyzer and fishing gloves.
- Fishing: cast a rod at water, lava, toilets and more, play tg's reeling minigame, swap bait and hooks, open the fish-porter and unfold fishing capsules.
- The PDA & ID painters, the pipe dispensers, laptops that open and close, and the gateway's control console.
- The outlet injector's and passive gate's windows, the volume pump's overclock, radiation shutters that shield when shut, and the AI satellite's ambience.
- Climb in on the radial for every machine, bin, closet and vehicle you can get into; the MOD drill digs while held on rock, not on a bump.
- Lavaland mining: shelter capsules, jaunters, grapple guns, Kheiral cuffs, mine carts, and the auxiliary base dropped to Lavaland.
- Circuits act and sense: speech, radio, sensors, ID readers and more, in bots, drones, airlocks, dispensers, money bots, guns and other shells.
- Brain-computer interfaces and circuit implants run circuits from your head, and a USB cable lets a circuit drive pumps, alarms, consoles and PDAs.
- Bitrunning: the other virtual domains with their mobs and objectives, and glitches (cyber police, tactical unit, netguardian) that hunt avatars.
- Lavaland's fauna hunts the wastes: goliaths, watchers, legions, hivelords and more, with monster organs and the kinetic crusher.
- Xenobiology works: slime extracts react, potions tame and change slimes, the slime console moves them, and cytology grows creatures in vats.
- Raptor ranching (breed, hatch, tame by riding, the RaptorDex), goldgrubs, gutlunchers, mooks and the ice moon's demons, whelps, bears and wolves.
- The chapel's altar: pick one of nine sects, earn favour, perform its rites, spar under a contract, bless through your god; sleepers dream.
- Lavaland's megafauna: the ash drake, Bubblegum, the colossus, the hierophant, the legion and the other bosses, with their loot and crusher trophies.
- The library's machines work: scan and bind books, loan them out at the console, print bibles and posters; the mime's invisible blockade and finger guns.
- Slime crossbreeds: feed a slime ten extracts for burning, charged, chilling, regenerative, stabilized and the other cores, with cookies and potions.
- Necropolis tendrils fight back and drop locked chests of loot, and Lavaland's elites wake from their tumors to fight you in an arena.
- The holodeck loads its programs, the arcades play Orion Trail and the battle game for tickets, slot machines and roulette pay out, trading cards.
- The restaurant and the bar open their portals: robot tourists sit, order food or drinks, pay for what they get, and leave.
- Exploration drones: scan space with the dish array, fuel and fly a drone to the sites it finds, play its adventures, bring the loot home.
- Lavaland's ruins are seeded each round with their puzzles, loot and guardians, and ghosts can hatch as ash walkers from the nest's eggs.
- Fish live, flop and die out of water, eat, grow, breed and evolve with their traits; cut them into fillets, mount trophies, read the fish encyclopedia.
- Ordnance: the tank compressor, the doppler array's blast records, NT Frontier's research papers and the mass drivers to the testing range.
- The anomaly refinery implodes raw cores into anomaly cores for reactive armours and other gear; gizmos, quantum pads and launchpad consoles.
- The Veteran Security Advisor and Human AI station-trait jobs can be signed up for, and heavy machine gun turrets can be manned, fired and folded.

### Fixed

- A crate you are pulling no longer hitches when you turn around and push it: the push takes it over in one smooth motion.

## [1.14.0-pre-alpha] - 2026-11-26

### Protocol

- Network protocol 97: clients and servers older than 1.14.0-pre-alpha cannot connect to this version.

### Added

- Joining shows a loading screen while the station is built and loaded; your character enters the round only once the game is ready.
- Map editor: Play can start you at the map's nearest round-start spawn point (a job's start landmark).
- Map editor: a Gas row and window in the Tile panel set the gas the selected tiles start with; the haze shows at once.
- Map editor: a pipe or atmos machine that would clash with one on the same layer is not placed, and Checks lists such tiles (they stop the round's air).
- Map editor: the palette's Areas tab shows the area colours by itself, without the View menu's switch.
- Map editor: a room's area painted over space open space makes it the room's open space, which holds air; Checks names any left in a room.
- Light floor tiles glow and light the room around them, laid on the floor or as a ceiling; lava and circuit floors light their surroundings too.
- Another player's OOC message plays a soft ping; its volume (or off) is in Settings, Audio.

### Changed

- Scanner readouts (health, gas analyzer and the like) show whole in a framed box in the chat, as in SS13, instead of a separate window.
- Station announcements and admin messages show in coloured boxes in the chat; OOC lines are larger and bold.

### Fixed

- Fewer stutters while moving into parts of the station seen for the first time; the game no longer prints Ogg Vorbis warnings at the start.
- First person: no more stutter every few seconds that grew worse the more of the station you had seen (glass reflecting your body).
- Creatures and things of other levels (Lavaland's mobs) no longer hang in the sky over the station on a server that sends everything.
- Map editor: Play on the tile starts you on the edited level, not on the roof or ceiling selected over it.
- Map editor: flying up inside a room two levels high keeps the lamps' light and shadows instead of turning the room flat.
- Lasers fly through windows, glass doors, grilles and glass floors and ceilings aimed at in first person, as in tg.
- Map editor: a floor placed as a ceiling from inside a room whose walls are two levels high goes on top of the walls.
- Map editor: a lamp, an APC or a sign placed against a wall with a rectangle shape hangs on that wall, whatever way the palette faces.

## [1.13.0-pre-alpha] - 2026-11-25

### Protocol

- Network protocol 95: clients and servers older than 1.13.0-pre-alpha cannot connect to this version.

### Added

- A luminescent jellyperson's integrated slime extract now does what its colour does in tg, for both its minor and major activation.
- The mech removal tool works: two-handed (5 force in one hand, 19 wielded), and wielded it pries the pilot out of a mech.
- Held melee things attack with animations made in Blender: a one-handed chop straight down, a two-handed chop, and a stab for pointed things such as screwdrivers and spears.
- Dev menu: pick a held thing's attack animation, as a default for all things and for wielded ones, and as an override for each item.
- Dev menu: held things can be flipped left-right or up-down in one click, all at once, wielded or one by one, and given their own wielded pose.
- Moths and plasmamen are playable: moth wings, antennae and markings in Character Setup; plasmamen spawn in envirosuits and burn in oxygen without one.
- Ethereals and ceruleans are playable too: an ethereal glows in its colour and runs on charge; a cerulean has a fish tail and frills.
- Podpeople, mushroompeople, snailpeople, jellypeople, slimepeople, luminescents, stargazers, skeletons, zombies and golems are ported, each with its own mechanics.
- Abductors, dullahans, vampires, spirits, ghosts and nightmares are ported too; every tg species is now playable (most through mirrors, toxins or admins).

### Changed

- Magazines, speedloaders and ammo boxes are drawn half as large in first-person hands.
- A melee hit, with a weapon, a fist or a mech, always lands on the body part you aim at; a lost limb can't be hit at all.
- In first person your own attacks no longer show the flying, spinning weapon sprite; others and the third-person view still see it.
- A body part flashes red, for everyone, on any damage it takes (a blow, a fall, a burn), not only on a shot's hit.

### Fixed

- A melee swing's whoosh no longer plays on clicks faster than the weapon's attack cooldown; you hear it only when a blow really goes out.
- Coin flips, a vampire's drinking, an ethereal's overcharge and a torn-off fish tail now play their sounds.
- Tab in the lobby no longer hides the mouse pointer.
- The crosshair now opens for the spread of firing two light guns at once in combat mode.
- Picking an item up with an empty hand in combat mode no longer plays a punch swing.
- Character Setup's species page opens again, so the lizard and the felinid can be picked (it showed an empty window).

## [1.12.0-pre-alpha] - 2026-11-23

### Added

- New 3D models: syndicate beacon, turret and sleeper, corgi pinata, Interdyne container, nuke statue, flatpacker, flatpack cart, minimoog, organ harvester.

### Changed

- Client builds are leaner: no console exe, BUILD-MODE.txt or editor launcher; the editor starts from editor/, and short READMEs cover launch problems.

## [1.11.1-pre-alpha] - 2026-11-22

### Protocol

- Network protocol 94: clients and servers older than 1.11.1-pre-alpha cannot connect to this version.

### Changed

- Shotguns kick the view twice as hard.
- The game is named Anomaly Station everywhere: builds, the program, the macOS app, the server's install folder and service.
- Map files are `.as3dmap` and the code is named Anomaly; maps saved as `.ss3dmap` still open in the editor.

## [1.11.0-pre-alpha] - 2026-11-21

### Added

- A melee swing whooshes: a knife or a sword slashes, a heavy or long thing swings hard, a fist whiffs in combat mode.
- The Emergency NanoMed hangs on the wall as a 3D cabinet instead of a flat picture.

### Fixed

- The deathmatch arena's medbay-to-atrium corridor and its maintenance tunnel keep their air: a maintenance roof tile no longer vents them to space.

## [1.10.0-pre-alpha] - 2026-11-21

### Protocol

- Network protocol 93: clients and servers older than 1.10.0-pre-alpha cannot connect to this version.

### Added

- Dev menu, Player tab: an auto-respawn mode; a dead player sees a countdown and comes back in a new body at a spawn point (10 s, settable).
- Dev menu, Player tab: possess any mob (an NPC, an animal, a cyborg) and play it from its own eye height, then return to your body.
- A deathmatch arena map (`--map deathmatch_arena`): eight rooms, weapon pads that refill in 5 s, two mechs, respawns, and a kills and deaths scoreboard on K.

### Changed

- Every gun now kicks: its climb pulls the aim up (hold it down with the mouse), heavy guns jolt the view, and the kick depends on the gun.
- Muzzle flashes are twice as big, the own gun's and other shooters'.
- Rockets and 40mm grenades fly as big pictures of themselves with a fire trail behind them.
- Rockets and 40mm grenades fly half as fast as before.
- A mech's guns aim at the crosshair, kick and flash at the muzzle of the arm that fired, and its shots leave that arm; the crosshair shows their spread.

### Fixed

- A rocket or grenade fired at the ceiling explodes under it, where you see it, and the ceiling or the floor above takes the blast.
- A crack in a ceiling tile no longer wipes the shot dents from it.
- The smart SMG's bullets hit the target they home on instead of flying through it half the time.
- The smart SMG's lock reticle shows on the target its bullets home on, in front of it, whatever you fired at.

## [1.9.0-pre-alpha] - 2026-11-21

### Protocol

- Network protocol 92: clients and servers older than 1.9.0-pre-alpha cannot connect to this version.

### Added

- With a gun in hand the crosshair shows how wide its shots scatter, opens as you fire and marks your hits.

### Changed

- In the third person's free look a shot, a hit or a throw turns the character to the crosshair for a second (a setting); keys strafe meanwhile.
- Guns spread half as wide as in tg by default; a server setting (spread_scale) sets the share, 1 for tg's own spread.
- Grenade launchers fire their shells straight along the crosshair again instead of lobbing them on an arc.

### Fixed

- On a busy server R throws the held item again instead of it flashing back into the hand or hitting what is in reach.
- The Abielle smart SMG's bullets home onto the man aimed at again instead of spraying past him, and homing shots are seen in flight.
- Homing shots fly a smooth arc on screen with an unbroken tracer instead of jumping two metres at a time.
- The smart SMG's bullets fired at the floor or a wall never lock onto the shooter.
- The rocket launcher's backblast is drawn behind the shooter instead of on and in front of them.
- The tesla cannon's lightning is drawn whole instead of as brown boxes.

## [1.8.0-pre-alpha] - 2026-11-20

### Protocol

- Network protocol 91: clients and servers older than 1.8.0-pre-alpha cannot connect to this version.

### Added

- Shots leave holes in floors and ceilings as in walls, and what breaks walls (the pulse rifle) breaks floors and ceilings too.
- Dev menu, Player: an "Invisible (like a ghost)" switch hides the player from everyone but ghosts and draws them see-through.
- The security barrier is drawn as a storey-tall block like the wooden barricade, not a flat billboard.
- Dev menu, Tools: a world-things tuner sets a 2D thing's type to stand or lie flat, its size and its move, saved for everyone.
- The jukebox, radiant dance machine, barbeque grill, drying rack and disk compartmentalizer are 3D models.
- A metal table frame is a 3D frame on four legs instead of a flat picture.

### Changed

- The wall and ceiling height is the server's setting (WALL_HEIGHT, 2 to 4 m), the same for every player; the client option is gone.
- Projectiles fly 30% faster with shorter tracers; a shot lights the floor ahead, and the own muzzle flash is twice as big, sized with the gun.
- Projectiles drawn from tg's sprites are smaller, face the eye and leave the gun's muzzle.
- The version tag reads "Anomaly Station, Development Build"; held weapons and tools get retuned first-person poses.
- The Cards Against Spess decks are removed (non-commercial license).
- Sounds and music with no license (three lobby tracks, the air raid alarm) are removed; builds now credit each sound's authors.

### Fixed

- Shots fly up into the ceiling and hit it; one into the floor of the level above no longer vanishes, and a near ceiling's shot is seen.
- A shot no longer starts slow and speeds up, nor jerks when fired on the run; a hitscan's tracer starts at the gun, not far ahead.
- A grenade launcher's shell leaves the muzzle instead of flying a metre above it.
- Airflow streams reach the top of a wall breach, and the air of the level above is drawn pouring down through open space.
- Wide floor pictures (jungle and pine trees, the colossus, other big creatures) stay centred on their tile from every side.
- Space ants, ashes, gibs, rubble, garbage, chemical piles and wrapping shreds lie flat on the floor and can be aimed at.
- Blood, gibs and other floor dirt that slid off their tile stay flat on the floor instead of standing up.
- Items too big for an inventory slot (the dragonator spears) are drawn shrunk inside it instead of spilling over the next slots.

## [1.7.1-pre-alpha] - 2026-11-20

### Protocol

- Network protocol 90: clients and servers older than 1.7.1-pre-alpha cannot connect to this version.

### Added

- Armory test map (`--map armory`): every working weapon, ammo, armor, suits and mechs laid out by kind, plus a shooting range.
- Bitrunning: the quantum console deploys virtual domains, netpods send you in as an avatar, caches bring reward crates and points.
- Integrated circuits: print circuits and components, wire them in the circuit editor, run them from remotes and controllers.
- PanD.E.M.I.C. vaccines cure and immunize; the slime, gluttony and gondola toxins, nanomachines, xenomicrobes, spores and Agent-S infect.
- Diseases and virology: classic and advanced diseases spread, show symptoms, mutate and are cured; the PanD.E.M.I.C. makes cultures and vaccines.
- The remaining organs (augmented eyes, special hearts, tongues, livers, stomachs and more) and the "Recovered NT Employee" corpse crate.
- Moods and sanity: a HUD face shows your mood; good and bad events shift it, and low sanity slows you and drives you insane.
- Drugs, pyrotechnics and other chemicals: highs, overdoses, view effects, thermite, fires, mutation toxins, eigenstasium and more.
- Medicines, toxins and addictions: strange reagent, sedatives, impure inverse reagents, and three-stage withdrawal.
- Drinks: drunkenness by strength and tolerance, cocktail effects, and tg's effects for coffee, juices, oils and spices.
- Lizards and felinids are playable, with species parts, languages and traits chosen on a new Character Setup page.
- MODsuit modules for engineering, medical, security, cargo, service, science and the Syndicate; station suits come with theirs.
- MODsuits: deploy and seal parts, run on a core, take modules, have their window; MODlink calls, paint kits and a PDA app.
- Skills: mining, climbing, the gym, cleaning and more level up with tg's effects and skill capes; skillchips and the Skillsoft station.

### Changed

- Chat lines over the view are half the size, with their own scale setting in Settings, Interface.

### Fixed

- Multi-z: stepping from the upper floor onto the top of the stairs no longer drops you under the floor for a moment.
- Anomaly Editor's top view shows and selects items on the floor.
- Dev panel held-things tuning: the left hand mirrors the Shift, tuning is saved per thing for everyone, with Reset and Clear.
- A body on a dragged bed, stretcher or chair moves with it smoothly.
- A lying body faces the camera; a body on a bed lies on the mattress.
- Cutting off a leg takes the blood on its foot with it.

## [1.7.0-pre-alpha] - 2026-11-19

### Protocol

- Network protocol 89: clients and servers older than 1.7.0-pre-alpha cannot connect to this version.

### Added

- The rapid part exchange device (and its bluespace version), lavaland ash flora, the elephant graveyard and the rotfrag grenade.
- More odd items: the V8 engine and House Edge, street drugs, flatpacks, piggy banks, the Hippocrates bust, the gun maintenance kit and more.
- Ruin puzzles (hologrid, light mechanism, keycard and PIN gates), the inhaler, e-cigarettes, gear beacons and other odds.
- More devices: the boombox, forcefield projector, pressure plates, quantum spin inverters, machine wand, wind turbine, implant pad and more.
- Crew guns: plasma cutters, wormhole projector, gravity gun, tesla cannon, dueling pistols, laser gatling, bows, pipe guns, foam guns, firing pins.
- Hides and sheets: tanning leather, full material recipe lists and many sheet crafting interactions.
- Anomaly Editor: a shuttle can be shown docked on the map, with a warning when it does not fit.
- The launcher shows a server's map and its mode.
- Anomaly Editor shows a loading screen with the station behind it.
- New 3D models: tram doors, controls, signs, rectifiers and spoilers, the limb grower and the stacking machine console.
- Traps and odds: landmines, magic traps, trip cables, the mystery box, voting box, fences, gun lockers, the eye chart and statues.
- Toys: toy swords, cap guns, water balloons, snap pops, talking figures, the toy nuke, toy mechs, the hourglass and more.
- Melee leftovers: spears, IEDs, chainsaws, the captain's sabre, baseball bats, the HF blade, supermatter sword and more.
- Clothing leftovers: welding visors, laser tag, animal masks, jumpsuit options, special shoes and hats, item-specific suicides.
- Boxes, bags, belts and backpacks come filled as on tg; paper sacks, the organ box, sheaths and the bag-of-holding rift work.
- Bonfires, fireplaces and the gym; mineral doors, the guillotine, the loom, the spirit board and small steps.
- The tape recorder, N-spect scanner, pillows, dice, shooting targets, department banners and more household odds.
- Assemblies: timers, sensors, infrared emitters, voice analyzers and mousetraps rig bombs; the shock kit makes an electric chair.
- Abandoned crates with a code to crack, water coolers, wall clocks and calendars; the rest of the closets and crates are filled.
- Anomaly Editor: File, Recent maps.
- The Outpost (`--map outpost`): a small four-level station built in the map editor, with its own emergency shuttle.
- Map editor: per-level base turf and the map's mine setting; a station with no mine starts sooner.
- Map editor: a new station can be made inside a maps folder and played at once with its shuttles.
- Map editor: Play can start you as a new arrival on the arrivals shuttle.
- A floor tile can be laid on the ceiling from below and pried off with a crowbar.
- Sparklers, large firecrackers and the antigravity grenade.

### Changed

- Tram walls are joined blocks again, with signs and controls hanging on them; tram doors have both glass panes.
- Exosuits rock with each step like walking mobs.
- Anomaly Editor is a separate program in the `editor` folder; the game no longer carries the editor or the server.
- The hidden interface (F6) hides name tags too, and world consoles still open their windows.
- Items in the world tilt to face the eye from above and are picked where they are drawn.
- Walking rocks and bobs about half as much.
- Explosions shake the view 40 % less.
- Moving backward and sideways is slower (49 % and 63 % of your speed).
- 40mm grenade launchers lob their grenades on an arc.
- The map editor palette and the spawn panel list types as a tree.
- Map editor: building on a block's top no longer changes the edited level.
- Map editor: with the area palette, erase and Delete remove only the area.
- Map editor: a new multi-level map starts with open space above the first level.
- Map editor: the camera stays put when the edited level changes.
- The Outpost's upper levels have open space as base turf and no mining level loads.
- The map editor is renamed Anomaly Editor.
- Anomaly Editor marks shuttle problems in red and good fits in green.
- The game shows a loading screen while connecting.
- Anomaly Editor starts in a small loading window.
- The engine's splash screen is no longer shown.
- Anomaly Editor's launchers carry its name (`AnomalyEditor.bat`, `anomaly-editor.sh`, `Anomaly Editor.app`).
- The game's loading screen has no Cancel button.

### Fixed

- Walls, doors and tables no longer flicker through windows.
- Anomaly Editor starts from a downloaded build again.
- Dragged things follow smoothly a tile behind.
- Pushing crates, lockers and canisters is smooth in every direction.
- A launched grenade leaves the gun's muzzle.
- Things pushed by air against a grille or wall stay put.
- Things blown out of a hull breach fly on into space.
- Clicking an item while stunned or cuffed no longer flashes it into your hand.
- First person: you see your reflection in windows and screens.
- Without gravity you can only push off walls and solid things, as in tg.
- Pipes reach the vents and scrubbers they feed.
- Third person: your character no longer vanishes during a delusion.
- A flipped table has the right height.
- Map editor: an emptied tile gets the level's base turf.
- Map editor: Play has working shuttles on maps of any size, also with no CentCom.
- Map editor: scripted runs continue across opening another map.
- Map editor: tools work from any distance and side.
- Map editor and game: ceilings and floors laid from below work on multi-level maps.
- A wall seen from below shows plating.
- A glass floor is one see-through pane from both sides.
- Map editor: checks flag bad ceilings.
- Map editor: after Play and Stop, wall panels and floors keep their look.
- A wall panel follows its wall when the wall is removed or built.
- The client no longer hangs at start on a sound bus race.
- Map editor: the wheel over a slider scrolls the panel only.
- A deployed server's changelog window shows the changelog.
- Shots pass through a ladder's hatch.
- Shots on stairs land where you see them.
- Shots at moving people hit where your screen showed them (lag compensation up to 0.6 s).

## [1.6.0-pre-alpha] - 2026-11-17

### Protocol

- Network protocol 87: clients and servers older than 1.6.0-pre-alpha cannot connect to this version.

- Map editor: rebindable hotkeys, multi-level tools with a level lock, layer-by-layer erase, ceiling editing, facing arrows and autosave recovery.
- The maps live in the repository and are edited with the map editor; map patch files and their server options are gone.
- Map editor: undo and redo cover the map's settings.
- Map editor: Turn (R), multi-rectangle selection and pasting into another map.
- Closets, crates and machines turned on the map keep their facing in the round.
- Map editor: preview fixes.
- Map editor (`--editor=MAP`): a full map editor running the game's own round start, with tools, palette, var editing, docking panels, Play mode, multi-level maps, map settings (sky, sun, air, weather), shuttles, ceilings, checks and package export; see docs/mapping-guide.md.

## [1.5.0-pre-alpha] - 2026-11-17

### Protocol

- Network protocol 86: clients and servers older than 1.5.0-pre-alpha cannot connect to this version.

- Tables are flipped from the context menu instead of a right click.
- Fixed: walking around a flipped table no longer jerks you back.
- The macOS client starts on Apple silicon.
- New 3D models: the DNA vault, meteor shield satellite and bluespace artillery parts; flipped tables are 3D.
- Fixed: the sun no longer lights indoor windows and door glass.
- Fixed: stairs with no level above lie flat.
- Fixed: no flickering stripes where a window meets a door, firelock or table.
- Furniture: curtains, bookcases, display and trophy cases, vend-a-trays, mannequins, tank holders, basketball hoops, plaques.
- Plants: chop trees, mine rocks, pick grass, replant with a shovel; potted plants can be carried and trimmed; the Christmas tree gives gifts.

## [1.4.0-pre-alpha] - 2026-11-16

### Protocol

- Network protocol 85: clients and servers older than 1.4.0-pre-alpha cannot connect to this version.
- Servers can join the launcher: they show in its list and can use the launcher's login.
- Admins: a forced midround ruleset asks which player becomes the antagonist.
- No more freeze when changing level on a multi-level station.
- A glass floor seen from below is see-through.
- Dev tools: noclip moves up and down; the delete tool works on floors from below.
- Digital wall clocks show the round time.
- The experimentor and strange objects from maintenance work.
- The communications console buys emergency shuttles, requests nuclear codes and the spare ID code.
- The morgue and crematorium work.
- Medbay wall machines: the DeForest first aid station, vitals displays and the medical kiosk.
- The labor camp: prisoner IDs, points goals, the teleporter, reclaimer and prisoner management console.
- Scanner gates and the hypnochair.
- Requests consoles: department messages, announcements, emergency calls with temporary access.
- The limb grower, organ harvester and lazarus injector.
- The bridge teleporter, hand teleporter and bluespace locator.
- Wall telescreens, entertainment TVs and the curator's broadcast camera.
- Security gear: the DRAGnet, the secway, pepper spray refillers and barrier grenades.
- Research: R&D servers generate points, the Techweb console researches nodes, and the master server's drive can be stolen.
- Fabricators: protolathes, circuit imprinters, techfabs and the autolathe print with materials from the ore silo.
- Experiments: experi-scanners, the destructive scanner and analyzer, and autopsy experiments.
- Fixed: no "ObjectDisposedException ... ShuttleFx" disconnect at round restart.
- Fixed: walls and floors are sharp on Intel graphics under Linux.
- The multi-z debug map has five space levels below and above.
- Falling through a hole takes time and hurts on landing, by tg's damage.
- Walking people rock and bob with their steps.
- Burning gas looks like a glowing cloud filling the tile, with tg's hot-fire extras.
- Fixed: the server no longer runs out of memory in the second round.
- Unported guns and containers say "not ported yet" instead of erroring.
- MultiZ Debug loads CentCom and Lavaland whole, so shuttles dock.
- Fixed: lavaland fauna no longer spawns on lava.
- Fixed: several server errors (null rod whip, struggling out of a locker, camera view, ghost teleport).
- The AI upload's custom law board and photocopier forms ship with dedicated servers; laws are set in `config/silicon_laws.txt`.
- The kitchen works: cutting, dough, oven, stove, griddle, grill, microwave, fryer, processor, gibber, smart fridges and custom food.
- The janitor: mop bucket, janitorial cart, janicart with upgrades, the advanced mop and wet floor signs.
- Records consoles: medical and security records, crimes, fines, wanted status and posters.
- A changeling's arm blade slashes computers.
- The bar: drink glasses, bottles, champagne, pruno, molotovs, the bar sign, the jukebox and the dance machine.
- Washing your face also washes your glasses and mask.
- Changelings: Dynamic rolls them; chemicals, hivemind, the Cellular Emporium with over thirty abilities, absorbing and transforming.
- Washing and household: sinks, toilets, urinals, showers, washing machines, mirrors (and their bad luck), dressers and the recycler.
- Xenomorphs: infestations, facehuggers, larvae and all castes up to the queen, with their hivemind and abilities.
- Commendations: at round end players can anonymously thank someone, who gets a heart.
- The station clock uses the real date (`--no-real-date` to turn off).
- The revolution: head revolutionaries convert with flashes; win or lose by the heads of staff.
- Holidays: festive names, decorations, hats and holiday events (Easter, Halloween, Valentine's, Christmas); off by default on servers.
- Station traits: tg's good, neutral and bad round traits, with lobby sign-ups and admin controls.
- Brain traumas: mild, severe and special traumas with tg's effects and cures.
- Station goals: the bluespace artillery, DNA vault and meteor shield.
- The alert level opens marked doors and defib mounts on red and shows on fire alarms.
- Space vines (kudzu) grow, mutate and tangle people.
- More random events: carp migration, mouse migration, the wise cow, heart attacks, fake virus, mass hallucination, sentient pets.
- Cargo and shuttle events: stray cargo pods, the shuttle loan, shuttle insurance and catastrophe.
- Corpse spawners leave real bodies.
- Meteors, space dust, sandstorms, the immovable rod and the dark matt-eor.
- More events: radiation leaks, wormholes, the aurora caelus, portal storms, tram malfunctions, earthquakes.
- Syndicate, Nanotrasen, pirate, Russian and abductor troopers as enemies.

## [1.3.0-pre-alpha] - 2026-11-15

### Protocol

- Network protocol 84: clients and servers older than 1.3.0-pre-alpha cannot connect to this version.
- Falling through open space hurts on landing, not at the start.
- Holopad holograms move smoothly with their eye.
- Third person: a dim room under hidden decks no longer lights up from the sun.
- Cyborgs can equip their tools from the module panel.
- The janitor cyborg's cleaner box works.
- Weather: radiation storms, the weather anomaly and ash, rain, sand and snow storms, with haze and particles.

## [1.2.0-pre-alpha] - 2026-11-14
- Random events are on, every 2.5 to 7 minutes.
- Admins can switch the next round's map with `changemap`.
- A descending elevator no longer shows warning signs inside.
- Late joiners can be cyborgs (up to 3).
- You can reach things on the floor's edge above from below a hole or the stairs.
- The AI's eye flies freely; in cursor mode the AI clicks things under the pointer.
- The AI has a Toggle Meson Vision button.
- HUD buttons have tooltips in cursor mode.
- Items off the middle of their tile no longer sink into floors and tables.
- Fixed: machines and furniture are no longer black and white on weaker GPUs.
- F12 toggles fullscreen with any window open.
- Settings: Minimap text size.
- Flying up or down a level is quicker and no longer jerks the view.
- Your name no longer hangs inside your head after revival in third person.
- Trams: consoles open their windows, no sinking through the floor, no stutter on arrival.
- Trams: 3D spoilers and 3D holographic barriers; cyborgs press call buttons from afar.
- Fewer mispredictions on a bad connection or busy server.
- Vending machine cards no longer overlap price and name.
- Mid-round action buttons appear at once.
- The aux base construction console works.
- A ladder with no other deck lies flat.
- Fewer wrong reflections in window glass.

## [1.1.29-pre-alpha] - 2026-11-14

### Protocol

- Network protocol 83: clients and servers older than 1.1.29-pre-alpha cannot connect to this version.
- Space and Ctrl move flyers, ghosts and the AI eye up and down; pulling moved to H.
- The round-end report lists the medals awarded.
- More random events: electrical storms, grid check, comms blackout, gravity outage, supermatter surge, grey tide, rogue vendors and more.
- Anomalies and vent clogs as random events; ghosts get tg's alerts.
- Languages work as in tg, with the language menu.
- Leaning against walls, flipping tables and placing or slamming people on them.
- Newscasters, newspapers and the bounty board.
- The rest of cargo: express console, materials market, produce and mining consoles, department orders, the black market.

## [1.1.28-pre-alpha] - 2026-11-13

### Protocol

- Network protocol 82: clients and servers older than 1.1.28-pre-alpha cannot connect to this version.
- Q puts the held item down where the crosshair points.
- Thrown people fly the same arcs as thrown things.

## [1.1.27-pre-alpha] - 2026-11-13

### Protocol

- Network protocol 81: clients and servers older than 1.1.27-pre-alpha cannot connect to this version.
- Thrown things fly by physics: real arcs to the crosshair, landing where they touch down, falling through open space.
- R throws the held item at the crosshair at once.
- The dev spawn tool hangs wall furniture on the clicked wall face.
- Third person: elevator lanterns on hidden decks no longer float.
- The dev spawn tool builds ceilings on any deck.
- The elevator call button's lights show on its 3D model.
- multiz_debug: elevator floors are named right and the lantern counts from 1.
- The elevator hall lantern is a 3D box.
- multiz_debug: the upper decks vent into space sideways.
- A player blown out of a breach flies on into space.
- Third person: decks above yours are not drawn.
- A held gun's number shows shots left and capacity (2/6).
- Shots at stairs no longer jump a level; the revolver's count goes down as you fire.
- Ricochets bounce off floors and ceilings, and their tracers bend.
- Ladder hatches are wider (1.2 x 0.9 m).
- Guns shoot where you aim, up, down and point-blank; tracers reach the hit.
- Dropped items show in mirrors.
- Mirrors reflect the room and your own body.
- Glass floors are drawn as glass.
- PDA and console job apps work as in tg (ID writer, records, power monitor, NTNRC chat, arcade, viruses and more).
- The Virtual Pet app and Mafia (from the ghost Minigames button and a PDA app).
- Genetics: the DNA scanner and console, all of tg's mutations, genetic damage and meltdowns.
- Character Setup opens again.
- The AI can be picked on the Occupations page and as a late joiner.
- The DNA infuser grows animal organs with set bonuses.
- The station economy: bank accounts, paychecks, budgets, cash, holochips and NT Pay; vending and fines charge again.
- Cargo with the economy: priced orders, private buys, goody packs, exports, mail and shopping apps.
- Civilian bounties, station bounties and security patrol bounties.

## [1.1.26-pre-alpha] - 2026-11-13

### Protocol

- Network protocol 80: clients and servers older than 1.1.26-pre-alpha cannot connect to this version.

- Glass no longer takes shadows and reflects what stands beside it.
- Glass is smoothly blended instead of dithered.
- Polished and wet floors faintly reflect the room (Graphics: "Floor reflections").
- Full-auto guns fire through open space to another deck.
- In cursor mode a plain click on the world does nothing.
- Shot trails fade twice as fast.
- Tramstation's tram runs: call it, ride it smoothly, it stops at platforms and hits people on the rails (dev: `tram`).
- Ambient occlusion no longer darkens glass, glows and the floor around thin things.
- Multi-deck pipe adapters and cable hubs show which way their line runs.
- Projectiles fly evenly, leave along your aim on the run, and are sized by calibre.
- A gun shows its shots left on its icon.
- More full-auto guns: Saber SMG, Thompson, L6 SAW, S-120 laser, disabler SMG; the SAW's dust cover.
- Recoil snaps up and settles back, adding up over a burst.
- A hit flashes the struck body part red and jolts the body.
- Every projectile draws a glowing trail; hits show a flash, sparks and a lasting mark.
- Walking over open space above a window keeps you on it.
- Ladders: left click climbs up, right click down.
- Ladders are solid and climbing is animated.
- A ladder's hole is a framed hatch beside it, not the whole tile.
- Text on things and the HUD is placed as in tg.
- Models no longer speckle; ambient occlusion grain is smoothed.
- Ambient occlusion shades corners and under furniture.
- The gravity generator model has no holes.
- Multi-deck disposal trunks have new models.
- Elevator indicators show their floor number.
- The multi-z cable hub and pipe adapter have 3D models.
- Stepped full-tile windows are framed on the inner corner.
- Multi-deck pipe adapters are 3D risers that join through the floor.
- The RTG has a 3D model.
- Dev menu: Tab returns control to the game while the menu stays open.
- The free camera works on the level it flies in.
- Flying: PageUp and PageDown change level (dev: `up`, `down`).
- Walking on a moving elevator no longer drops you under it.
- A downward ladder has an open hole and takes clicks from every side.
- Full-tile windows and walls are framed at every corner.
- Multi-deck things are 3D models: ladders, disposal risers, elevator parts, tram rails, subfloor and walls.
- Walls keep their frame on the outer corner of an L or T.
- Dev menu: Ctrl + click picks a type for Spawn.
- Walls are framed where they meet what they do not join.
- Dev menu: placement fixes on the top level and replacing walls with windows.
- Multi-z: hover, clicks and dev tools aim at the camera's level in third person.
- Dev menu: a window stuck on another window joins it into one pane.
- Dev menu: Turfs tab lists windows; each tab has favourites.
- Dev menu: spawning on a wall's top places on the level above; new Stick option.
- Multi-z: wall tops are flush, no seams from above.
- Multi-z: a wall over open space has a solid underside.
- Multi-z: the server takes clicks on other levels of your stack.
- Multi-z: climbing stairs against a railing is no longer corrected; no slipping past railings.
- Multi-z: stacked walls and windows join into one surface.
- Malfunctioning AIs: the zeroth law, the Malfunction Modules shop (lockdown, overrides, robotic factory, Doomsday Device) and APC hacking.
- Fixed: AI camera static could leave chunks stale.
- Fixed: crashes of lavaland butterflies and the manufacturing lathe.
- Maintenance drones as a ghost role, with tools, laws and drone chat; the ghost Spawners Menu.
- Androids (admin or mirror only): robotic limbs, a cybernetic brain, no breathing or hunger.
- Fixed: a species change swaps the organs.
- Fixed: HUD slots no longer stay blank after changing bodies.
- Ion storms scramble AI laws.
- Syndicate cyborgs from the nuclear operatives' beacons.

- Musical instruments: tg's instrument editor, songs, synthesized and recorded instruments (MIDI-based ones are silent for now).

- Personal AIs (pAIs): ghost sign-up, the card's window, software, holographic chassis, door jack; a new ghost menu.

## [1.1.25-pre-alpha] - 2026-11-12

### Protocol

- Network protocol 79: clients and servers older than 1.1.25-pre-alpha cannot connect to this version.

- Painting: canvases with a painting window and tools, frames, the library's archived exhibits and the AI's portrait.

## [1.1.24-pre-alpha] - 2026-11-12

### Protocol

- Network protocol 78: clients and servers older than 1.1.24-pre-alpha cannot connect to this version.

- The AI: camera eye and static, remote control of machines, tracking, multicamera, holopads, VOX, cyborg control, intelliCards.
- The exosuit fabricator prints cyborg parts, cells and cybernetic organs from the ore silo; starter research.
- Cyborgs: models with modules, a HUD, cells and chargers, maintenance and lockdown, emags; their items work; statues and engraving.
- Acid melts items, machines, floors, walls and clothes, and burns skin.
- The captain-caster broadcasts the captain to the status displays.
- Brig cell timers and flashers.
- AI laws and the module rack: law modules, 26 core lawsets, ion and hacked laws, State Laws, binary chat; the suicide verb.
- The bananium nuke clowns the station; phobias work.
- Clown operatives and their uplink items.
- Nuclear operative reinforcements: the operative and overwatch beacons, ED-209, assault pod targeting, codespeak manuals.
- Nuclear operative kits: C-4 and X-4 bags, grenade boxes, the outlaw's bundle, pinatas, gum and lollipops.
- Nuclear operative guns: C-20r, smartgun, M-90gl, L6 SAW, Bulldog, sniper rifle, rocket launcher; syndicate firing pins.
- The infiltrator's navigation computer picks a landing spot.
- The war declaration.
- Random events start: the lone operative and scrubber overflows; Dynamic can bring midround operatives.
- Nuclear operatives: the syndicate base, the infiltrator, tg's kit and the round's result.
- Pressure tanks merge, leak and burst.
- NTOS radar apps: Fission360, Lifeline and the Custodial Locator.
- Foam darts.
- F6 (`ui hide`) hides the whole interface.
- The nuke: the self-destruct terminal, the disk, the countdown, the station-destroyed cinematic and core theft.
- The contractor's support unit and fulton kit.
- The contractor: tablet, kidnapping contracts, extraction pods and payouts.
- Martial arts: Close Quarters Cooking, boxing, Kaza Ruk, Plasma Fist, Spider's Bite, Mushroom Punch and more.
- The Sleeping Carp; silence works.
- Chameleon thermals, thermal and x-ray vision, the chameleon projector.
- The EMP flashlight, polarized contacts, smuggler's satchel, AI detector and fake identity kit.
- The chameleon kits, agent card and no-slip shoes.
- The emag and the doorjack.
- Turrets: the traitor's sentry toolbox, AI satellite turrets and turret controls.
- Syndicate job items: His Grace, the monkey agent; supply pods fall and land.
- Syndicate job guns: meat hook, reagent gun, pie cannon, blast cannon, rebar crossbow; tank transfer valves.
- Syndicate job items: the haunted eightball, mail counterfeit device, clown items, DNA syringe gun, ancient toolbox, combat bakery kit; crew mail.
- Card decks, the Detomatix, F.R.A.M.E. and SyndEye disks; computer disks.
- Seditious posters (and all posters), the pony box, cardboard cutouts, the sleepytime kit, plushes and bedsheets.
- The RPD lays disposal pipes; monkeys stuff enemies into disposals.
- Admin logs: package wrapping is logged.
- Mail: package wrapping, destination tagging and sorting pipes.
- The disposal bin's lever and lamps.
- Elevator floor indicators show the direction again.
- The elevator call button is clickable; the platform glides.
- Multi-z: lower walls no longer show through the floor above.
- Disposals work, across decks too.
## [1.1.23-pre-alpha] - 2026-11-09

### Protocol

- Network protocol 77: clients and servers older than 1.1.23-pre-alpha cannot connect to this version.

- Multi-z: 3D stairs and climbable ladders.
- Multi-z: elevators with call buttons, panels, shaft doors and crushing.
- Multi-z: level changes glide instead of jumping.
## [1.1.22-pre-alpha] - 2026-11-09

### Protocol

- Network protocol 76: clients and servers older than 1.1.22-pre-alpha cannot connect to this version.

- Multi-z (`multiz_debug`): open space you fall through, with tg's fall damage; catwalks hold.
- Multi-z: other levels are drawn and lit through open space.
- Conveyor switches stand on the floor.
- New players start from tuned default settings.
- Faxes have the same size whatever is loaded.
- A bare grille shows its bars on top.
- The emitter has no see-through patches.
- Bedsheets and the codex gigas are 3D.
- New and revised models for many machines and furniture.
## [1.1.21-pre-alpha] - 2026-11-08

### Protocol

- Network protocol 75: clients and servers older than 1.1.21-pre-alpha cannot connect to this version.

- Cryo cells no longer stay flat; tank holders are 3D and show their contents.
- The dev menu opens only for admins when dev commands are off.
- Admins keep their rights in any job or antagonist role.
- A Linux x64 client (needs Vulkan).

## [1.1.20-pre-alpha] - 2026-11-08

- Desk buttons and the newsfeed TV sit on their desks.
- Soil plots stand on the floor; puddles lie flat.
- Hydroponics trays are waist-high; the wooden barricade is a block.
- The Ripley wreckage and quartermaster's statue are sprites again; steam vents lie flat.
- Votes: a Vote button with tg's vote window; restart and custom votes.
- The emergency shuttle is called automatically when four fifths of the crew are dead.
- The anti-breach shield projector is solid again.
- Revised models for mining and science machines, with their animations.
- An empty fax keeps all its faces.
- Settings tabs are regrouped as in most games.
- In an exosuit, first person shows the arms' equipment.
- A mech you left is drawn again.
- A client reads its server from `server.txt` beside the exe.

## [1.1.19-pre-alpha] - 2026-11-07

### Protocol

- Network protocol 74: clients and servers older than 1.1.19-pre-alpha cannot connect to this version.

- Status displays work; world maptext is drawn in 3D.
- A singularity eats the ceiling too.
- A supermatter at 0 % delaminates again.
- Revised models for chargers, rechargers and atmos machines.

## [1.1.18-pre-alpha] - 2026-11-07

### Protocol

- Network protocol 73: clients and servers older than 1.1.18-pre-alpha cannot connect to this version.

- Airtight plastic flaps block like a wall; crawl under them.
- Exosuits: Climb in on the radial menu.
- Character Setup's preview shows again.
- Exosuits: the cockpit, mech bay power and exosuit control windows.

## [1.1.17-pre-alpha] - 2026-11-07

### Protocol

- Network protocol 72: clients and servers older than 1.1.17-pre-alpha cannot connect to this version.

- Exosuits: all of tg's mechs with their tools and weapons; smooth walking, power use, doors, cockpit view.
- tgui labels in rows show (NT CIMS, NT Software Hub, NtOS clock).
- The NT Software Hub lists programs vertically; sideways scroll is kept.
- Settings: separate Chat scale.
- Poly speaks lower and slower; parrots no longer squeak.
- NtOS program windows can be dragged and resized.
- NtOS header buttons are icons again.
- Space wind and gravity pulls are smooth glides; you can lean against weak wind.
- Unported PDA programs keep the NtOS header.
- Dev menu: a Tools tab with per-item held offset.
- Dev menu: map models can be scaled and moved live.
- Poly talks slower.
- Delamination counters count shifts and survive restarts.
- Walking into rock no longer digs; cracks show on every face.
- T-ray shows and lets you remove pipes and meters in walls.
- MetaStation: Assistants no longer spawn trapped on cargo's conveyor.
- Sofa and bench armrests are on the right ends.

## [1.1.16-pre-alpha] - 2026-11-06

### Protocol

- Network protocol 71: clients and servers older than 1.1.16-pre-alpha cannot connect to this version.

- The RPD ghost shows only where a click would build.
- A saved turn on a random spawner holds for any rolled thing.
- Revised engineering and medical machine models with their animations.

## [1.1.15-pre-alpha] - 2026-11-06

### Protocol

- Network protocol 70: clients and servers older than 1.1.15-pre-alpha cannot connect to this version.

- The RPD: one button per pipe, Shift + wheel turns, wheel changes layer, and a ghost preview.
- Chat translator (offline, off by default): translated chat, overheads and TTS.
- Admins: the Secrets panel (`secrets`).
- The dead-chat singularity and the small supermatter crystal.
- Clicks reach models behind a shut windoor on their tile.
- New power gear: floodlights, portable SMES, prototype emitter, dark matter singularity, reality tear.
- Mining is held: hold the button to keep digging.
- Dev menu: player markers through walls.
- Page windows close again.
- Tab leaves cursor mode after a click on a page window.
- Dragging from or onto a ceiling no longer errors.
- Conveyor belts visibly run, with proper corners.
- Conveyor belts no longer outrun you.
- Window tooltips stay up and wrap.
- Scrolled lists keep their position on update.
- Syndicate odds: balloon, stickers, cash briefcase, spraycan rune, soap, tome, lipstick, catnades; cash, soap and lipstick work anywhere.
- Syndicate implants and kits.
- Blood brothers.
- Cybernetic implants: arm toolsets, nutriment pumps, reviver, thrusters and more.
- Chemistry: dispensers, ChemMaster, reaction chamber and other machines, and the reactions.

## [1.1.14-pre-alpha] - 2026-11-04

### Protocol

- Network protocol 69: clients and servers older than 1.1.14-pre-alpha cannot connect to this version.
- Conveyor belts and switches work as in tg, carrying you smoothly.
- Revised models for chemistry, drink, cryo, DNA, BCI and fabrication machines; the gravity generator shows its states and charge field.
- The minimap can be dragged to look around and moved by its edge.
- Holoparasites: eleven guardian types played by ghosts; ghosts get tg's role poll alerts.
- Dynamic runs the round: threat tiers, roundstart, latejoin and midround traitors, the lobby's Antagonists tab, admin panels.
- Traitors: objectives, code words, the hidden uplink with tg's Uplink window, and shuttle hijacking.
- The Earthcracker's bang is heard.
- Traitor weapons and explosives: energy swords, power fist, grenades, the syndicate bomb, power sink, syndicate teleporter and more.
- Antagonists: admin-made custom antagonists with objectives; Check Antagonists and the round-end report.
- The minimap is twice as large by default and scales with the screen.
- Wall things no longer get dragged by a tiny mouse move during a click.
- Lobby buttons and the chat window scale with the screen; the chat is twice as large.
- Chem smoke and foam: foam, resin, the smoke machine, chemical grenades, clusterbusters and the foam and smoke reactions.
- Botany: trays, soil, watering, weeds and pests, harvest, mutation and grafting, seed extractor, biogenerator, beekeeping.
- Surgery as in tg on the operating table, with the operating computer and surgery disks.
- Autopsies print the scanner's report.
- Paperwork: writing, stamps, folders, filing cabinets, notice boards, the photocopier and faxes.
## [1.1.13-pre-alpha] - 2026-11-03

### Protocol

- Network protocol 68: clients and servers older than 1.1.13-pre-alpha cannot connect to this version.

- Dev menu: the minimap can show the creatures of your level.
## [1.1.12-pre-alpha] - 2026-11-03

### Protocol

- Network protocol 67: clients and servers older than 1.1.12-pre-alpha cannot connect to this version.

- A minimap of your level with department colours and labels; drag, zoom and hover for room names.
- Poly speaks with her voice again; parrots repeat in the speaker's voice.
- Wet floors are visible.
- A bare grille has no top again.
## [1.1.11-pre-alpha] - 2026-11-03

### Protocol

- Network protocol 66: clients and servers older than 1.1.11-pre-alpha cannot connect to this version.

- Running accelerates and decelerates; backward and sideways movement is slower.
- Clicking an intercom no longer flashes it in your hand.
- A camera beside a window hangs on it.
- The third-person camera no longer clips into walls.
- Settings: a speech to text language.

## [1.1.10-pre-alpha] - 2026-11-03

### Protocol

- Network protocol 65: clients and servers older than 1.1.10-pre-alpha cannot connect to this version.

- The third-person camera no longer clips into walls.
- Whispers sound breathy and quiet; shouts sound strained and louder.
- Speech to text writes only in the picked languages.
- Character Setup: voice pitch arrows and a radio voice preview.
- The lobby music respects the volume settings from the start.
- Radio voices sound like a walkie-talkie.
- Settings, Speech: Test voice and Test over the radio.
- Voices are offered by the character's gender; pitch goes from -5 to 5.
- Speech to text while typing: hold Alt or the chat's Mic button.
- More things speak with a voice: vending machines, computers, parrots.
- Voices fade in thin air and are silent in space; deaf characters hear none.
- Text to speech starts faster.
- Settings, Speech can delete downloaded speech models.

## [1.1.9-pre-alpha] - 2026-11-03

### Protocol

- Network protocol 64: clients and servers older than 1.1.9-pre-alpha cannot connect to this version.

- Text to speech voices the radio, with channel and volume settings.
- Voices sound like their source: machines, gas masks, megaphones, silicons.
## [1.1.8-pre-alpha] - 2026-11-03

### Protocol

- Network protocol 63: clients and servers older than 1.1.8-pre-alpha cannot connect to this version.

- Text to speech (off by default): characters speak in their chosen voice from where they stand.
- Speech to text (off by default): hold N and speak into the chat input.
- The screen between rounds only says the server is restarting.
- Hyperspace no longer shows other ships through the tunnel.
- Shuttle engine heaters have their floor and ceiling again.
- The login screen and title say Anomaly Station.
- The dev console's suggestions list every match.
- Boulders: Lavaland's ore vent, the boulder retrieval matrix, the smelter and refinery.
- Mining machines: stacking machine, furnace, unloader and labour camp points.
## [1.1.7-pre-alpha] - 2026-11-02

### Protocol

- Network protocol 62: clients and servers older than 1.1.7-pre-alpha cannot connect to this version.

- The Windows console launcher has the game's icon.
- At round end you stay connected in a waiting lobby with OOC chat.
- Dev: `esp` lets the living see ghosts.
- Dev: `reboot now` restarts at once.
- Dev: `shuttle dock` docks the emergency shuttle at once.
- The dev menu's Player tab works for ghosts.
- Flames taper off at the top.
- Dev fly ignores the air's push.
- Dev godmode blocks all status effects; a new Invulnerable switch (`invuln`).
## [1.1.6-pre-alpha] - 2026-11-02

### Protocol

- Network protocol 61: clients and servers older than 1.1.6-pre-alpha cannot connect to this version.

- Noclip no longer climbs onto tables and crates.
- The dev menu's "tp to me" works; no ImGui ID error.
- The ore redemption machine, ore silo and ore boxes work.

## [1.1.5-pre-alpha] - 2026-11-02

### Protocol

- Network protocol 60: clients and servers older than 1.1.5-pre-alpha cannot connect to this version.

- Lavaland has its own dark ash sky.
- Lavaland's boss arenas have stone tiles; water has a shoreline.
- Rock walls have no see-through strips.
- Lavaland's rock holds ore veins and gibtonite.
- Hair gradients turn with the head.
- Lavaland: generated caves and lava rivers, lava and chasms, reached by the mining and labour shuttles.
- The lobby music plays track after track.
- Smoke clouds spread, block sight and make you cough.
- Explosions are pixel fire and smoke.
- C-4 sticks to any face of any object.
- Explosions burst over their radius; screen shake is halved.
- Fire is jagged pixel flames and costs less frame time.
- Top-right HUD text is translucent, with an opacity slider.
- Window and chat buttons follow window opacity; lower title bars.
- HUD hand icons are held up.
- No more "too many messages" disconnects.
- A docked mining or labour shuttle no longer shows hyperspace.
- Shuttle landings and departures: hyperspace ripples, blue light streaks, real engines with jets and hum.
- Shuttle engine blocks lose their stray floor and ceiling.
- Flying shuttles' engines show jets; departures streak away.
- The lobby's title1 track plays.
- The lobby has an Exit button.
- The lobby's start button is a plain plate.
- The game has its own icon.
- CentCom's full map is loaded; shuttles dock there.
- Emergency shuttle flights have turbulence, carp and meteors.
- Cargo: supply and request consoles and the cargo shuttle (free orders for now).
- Mining, labour and ferry shuttle consoles work.
- Escape pods launch on red alert; the safe holds the emergency kit.
### Added
- The arrivals shuttle brings late joiners in from hyperspace.
- The emergency shuttle console: early launch with three IDs, emag entry.
- Shuttles fly through a blue hyperspace tunnel; falling off the hull drifts you away.
- Security and detective gear: forensic scanner, evidence bags, keycard device, tackling gloves, riot shields, flashbangs and more.
- Medical, science and engineering gear: surgical tools, body bags, crew monitor, jaws of life, firepack and more.
- Mining and cargo gear: kinetic accelerator and modkits, shovels, satchels, scanners, gibtonite and more.

### Fixed
- The emergency shuttle keeps its air when it flies.
- A flying shuttle keeps its windows, doors, fittings and decals.
- Air streams through ceilings, floors and walls are shorter; new airflow defaults.
- Every creature turns as you walk around it.
- Monkeys are their proper size again.
- Bot control panels respond to clicks.

## [1.1.4-pre-alpha] - 2026-10-31

### Protocol

- Network protocol 59: clients and servers older than 1.1.4-pre-alpha cannot connect to this version.

### Added
- Every job comes with its full kit, including the clown's and the mime's.
- Ruin creatures behave as in tg (admin spawn for now).
- Meta's monkeys and Pun Pun are alive; monkey cubes, monkeyize and humanize work.
- Vermin roam maintenance; farm animals, carp, bears and snakes; butchering and riding.
- Bots: cleanbots, medibots, MULEs, secbots and others, buildable, each with its window.
- Meta's pets are alive, tameable, take commands and remember between rounds.
- Smoking, crayons and spray cans, laser pointers, whetstones, the captain's charter, cameras and the heroic beacon.
- Hostile creatures have tg's AI.
- Job clothing toggles, hoods, ties, boot knives, medals and prisoner shoes work.
- Area ambience, the ship's hum and phantom noises in dark tunnels.
- Rooms echo by their size.
- Settings: an Audio tab.
- The character menu's Job Clothes checkbox works in the round.
- Picked colours preview at once.
- I opens the inventory.
- Settings > Audio: six volume sliders.
- The AI's foam dispenser is a 3D floor plate.
- Combat mode, winter coat and severed limb sounds.
- Settings: a Look tab with post-processing options and new defaults.
- Dev: the mount tool moves wall mounts.
- Dev menu: player list with teleports and a personal speed slider.
- Settings > Graphics: fullscreen resolution.
- A Linux server build for a VPS (`tools/deploy-server.sh`, docs/hosting.md), admins from `config/admins.txt`.
- Admins with the debug right see the gas overlay.

### Changed
- Radiation on screen is a flickering film grain.
- The radial menu scales with the window.
- The chat sits at the bottom left; the changelog window is titled Anomaly Station.
- The character preview has the Job Clothes checkbox.
- Meson scanners reach 11 tiles.
- Footsteps follow distance walked, with an even rhythm.

### Fixed
- Pointing puts the arrow exactly on the target and keeps it a constant size.
- The security HUD job icon sits at the top right.
- The T-ray scanner shows cables and pipes behind walls.
- Saved turns hold for randomly spawned things.
- Many loud sounds no longer crackle.
- A knocked-down person falls with a thud and drops what they hold.
- Area hum and ambience start on join and loop cleanly.
- The tunnels' hum loops without dips; footsteps no longer mute it.
- Unported consoles show a lit screen and go dark without power.
- No more multi-second freezes when entering unloaded parts of the station.

## [1.1.3-pre-alpha] - 2026-10-30

### Protocol

- Network protocol 58: clients and servers older than 1.1.3-pre-alpha cannot connect to this version.

### Changed
- The dev spawn tool builds ceilings; the Ceilings tab is gone.
- Looking up through a hole with rods or a tile aims at the hole.
- Lattices and catwalks in the ceiling wear down and drop their rods.
- Fewer stalls after teleports: the server streams nearby things first.
- First-person melee is a proper swing.
- The Makarov is drawn smaller; the dev menu sizes held things.

### Fixed
- Machines and furniture no longer stay flat while their model loads.
- Fire and boarding axes are held blade away.

## [1.1.2-pre-alpha] - 2026-10-30

### Protocol

- Network protocol 57: clients and servers older than 1.1.2-pre-alpha cannot connect to this version.

### Added
- The PACMAN generator has a revised 3D model.
- Computers and consoles stand taller.
- I toggles the inventory; number keys 1 to 9 use the item buttons.

### Changed
- Ceilings are built like floors, from lattice to finished floor.
- The dev spawn tool places floors, lattices and catwalks on ceilings.
- The bug report attaches only the menu's screenshot.
- The radial menu and emote wheel are larger, with icons and an opacity slider.

### Fixed

- No more crash after switching camera modes near lamps.
- No dark stripes on walls lit at a slant.
- Explosions no longer tear the ceiling far beyond the floor; shots no longer wear ceilings.

## [1.1.1-pre-alpha] - 2026-10-29

### Protocol

- Network protocol 56: clients and servers older than 1.1.1-pre-alpha cannot connect to this version.

### Added

- Screen effects for burning, heat, cold, toxins, radiation, shocks and hits.
- Settings: windows and chat opacity.
- Machine windows open centred on screen.
- Leaving the chat and windows is quick (Tab, Esc, a click outside); Shift+Esc closes all.
- The chat input stays active after sending.

- Gas filters and mixers have their windows.
- Portable pumps, scrubbers and tank regulators have their windows.
- NtOS department consoles; NT CIMS supermatter monitor; ghosts can view machine windows; delamination counters.
- Atmospherics control consoles and air sensors.
- The gravity generator's control window.
- Reinforced engine floors behave as in tg.
- Field generators and containment fields.
- Incinerator airlocks, ignition switches and access buttons.
- Station and atmospheric alert consoles, Canary, and the power flow control console.
- Space heaters and cell chargers.
- The incinerator's gas turbine, thermoelectric generators and RTGs.
- Shield generators: anti-breach, shield walls, atmos holofields and the modular shield.
- The crystallizer and portable electrolyzer.
- The RCD family: RCD, RLD, RTD and the decoration device.
- The hypertorus fusion reactor.
- Station blueprints, the airlock painter and the decal painter.
- The big manipulator and manufacturing machines; the portable gravity unit.
- Examine texts for machines as in tg.
- Examine texts for structures, floors, items and weapons.
- Plumbing: ducts, tanks and the plumbing constructor's machines.
- Examine texts for clothing, limbs and more.
- IV drip, combination safe and loot panel windows.
- Special floors and walls: tiles, grass, light floors, reinforced plating, rock.
- Memories and the Memory Panel.
- MetaStation round-start setup as in tg.
- Eating and drinking, hunger, fatness and vomit.
- Vending machines: browse, take (free for now), restock, hack, and get crushed.

### Changed

- About 50 % higher frame rate with lamp shadows on: shadows redraw only when something nearby moves.
- Fewer stalls while walking; joining Meta is about 2 seconds faster.
- Joining MetaStation is about 7 seconds faster.
- The P.A.C.M.A.N. generator has a new 3D model.
- Hits throw debris by material; impact sparks take the shot's colour.
- Held guns are twice as big again.
- Unconscious or dead, you can look round freely; your body stays as it fell.
- The T-ray scanner blinks again and follows you at once.
- Engineering goggles' views follow you at once.
- Meson goggles show solid green walls through third-person darkness.
- The gravity generator no longer draws a flat field ring.
- Real dynamic lights with shadows replace per-tile light; sun, stars and the planet's glow light what is open to space.
- Your flashlight shines from your hand and sways as you move.
- Shadow priority: fire and shots first, then carried lights, then lamps, visible ones first.
- The default light is darker so shadows show.
- High and max keep object shadows farther; your body casts a shadow in first person.
- Others' flashlights shine from their hand, with lens glare.
- Lit flashlights and lamps glow in hand and are held lens forward.
- Graphics presets (low to max) plus individual settings.

### Fixed

- Pushing things no longer jerks the view: the push is predicted.
- The gravity generator no longer shows its flat picture beside the model.
- Vents and scrubbers show their animated lights and proper outline.
- Thin windows are framed as one pane.
- No strip of sunlight under dark ceilings.
- Light no longer passes through shut airlocks and blast doors.
- Small lamps no longer shine through walls and shut doors.
- Slipping on a wet floor names the floor again.
- Slurred speech no longer fails on missing text files.
- Telecomms monitors show their values again.
- Unported examine texts fall back to name and description.

## [1.1.0-pre-alpha] - 2026-10-28

### Protocol

- Network protocol 55: clients and servers older than 1.1.0-pre-alpha cannot connect to this version.

### Added

- Admin Help as in tg: tickets, replies, `tickets` and `pm KEY`; with no admin online it goes to a Discord webhook (`ADMINHELP_WEBHOOK_URL`).
- Glass-material things shatter when thrown.
- Cold water vapour freezes floors into permafrost, freezes items and ice-cubes cold people.

### Changed

- Shuttle engines glow blue inside the nozzle.
- New 3D models: portable scrubber, intercom, bounty pad, disposal outlet, order consoles, arcade cabinet, ore box, mass driver; some remodels.
- The delivery chute is 3D; the gravity generator is 2 m tall with lit corner modules and keeps its model when broken.
- The grand piano and slot machine are 3D; consoles and frames are 1.5 m tall.
- Vents and scrubbers are thin 3D floor slabs again, one per state.
- Default light is a little dimmer.
- In the round, the Esc menu's Character is view-only.
- The Esc menu in the round has no Change Log.
- Buttons are framed like buttons.
- The colour picker has no screen sampler.

### Fixed

- Bullet tracers are visible.
- Characters and preferences survive server restarts (`data/player_saves`).
- The character page keeps its scroll position.
- The character preview turns at once.
- Duffel bags zip and unzip as in tg.
- Observers from the lobby are ghosts with their character's hair.

## [1.0.6-pre-alpha] - 2026-10-28

### Protocol

- Network protocol 54: clients and servers older than 1.0.6-pre-alpha cannot connect to this version.

### Added

- Settings, Developer: "Port status over things" shows how much of each object is ported (checkout only).
- People have tg's hair, beards, gradients, underwear and eyes; hats hide hair.
- People blink.
- Characters have tg's look preferences, saved and applied at spawn.
- The Character page has picture grids for looks and a colour picker.
- The Character page previews the character in their top job's outfit.
- tg's randomization buttons on the Character page.
- First person shows the held things in both hands as 3D, with swings, recoil, reloads and effects.
- Bullets leave a short fading trace.

### Changed

- Settings and the Change Log use the Esc menu's look.
- The Change Log has no license paragraph.
- Switching camera mode briefly shows its name.
- The role greeting stays in the chat.
- The tip of the round stays in the chat.
- Windows keep their share of the screen on resize.
- The big chat window opens on entering the round and in the lobby, each remembering its place.
- The Esc menu has no background loop and dims more.
- The F4 stats show a prediction line.
- Projectiles fly three times as fast as in tg (a dev slider sets it).
- First-person held things: bigger guns, mirrored tools, reload and rack motions, shot-coloured muzzle flash.
- A bullet hole shows only on the side hit.
- The HUD's hand boxes are swapped to match the view.

## [1.0.5-pre-alpha] - 2026-10-28

### Protocol

- Network protocol 53: clients and servers older than 1.0.5-pre-alpha cannot connect to this version.

### Added

- Bug Report with a screenshot, saved by the server and optionally posted to Discord.

### Changed

- In the lobby, Esc no longer opens the menu; Settings, Change Log and Bug Report are buttons.
- Each server start uses a new random seed (`--seed` or SEED fixes it).

## [1.0.4-pre-alpha] - 2026-10-28

### Protocol

- Network protocol 52: clients and servers older than 1.0.4-pre-alpha cannot connect to this version.

### Added

- Esc opens tg's escape menu in the lobby and in game.
- A hint shows when you are in cursor mode.
- The Settings window (F10) with tabs.

### Changed

- Esc only opens and closes the menu.
- Only Tab frees and captures the mouse; opening a window turns cursor mode on.
- The scan readout, dev console, storage and inventory windows move, resize and remember their place.

### Fixed

- Firelock and external airlock frames have no holes; open leaves stay inside.
- Half-pixel model faces no longer flicker.

## [1.0.3-pre-alpha] - 2026-10-27

### Protocol

- Network protocol 51: clients and servers older than 1.0.3-pre-alpha cannot connect to this version.

### Added

- Chat in the lobby (OOC and prayers).
- Prayers reach the admins.
- Observe from the lobby.
- Dead chat.
- Ghosts get Orbit and Teleport buttons with tg's orbit menu.
- Observe through a player's eyes with auto-observe.
- Ghost Teleport to areas.
- Ghost double click follows or jumps; dead chat's (F) and (T) links work.
- The lobby's Changelog button opens this changelog; unread updates are announced.

### Fixed

- Damaged eyes blur and narrow the sight; glasses correct the blur.
- Climbing onto and off tables is smooth and predicted.
- Remote players no longer get the host's admin rights.
- Admins' OOC lines reach others.
- Long alert messages wrap.
- Unquoted chat links are clickable.
- Fixed-width table columns keep their width.
- The first jetpack push no longer jumps the view.

## [1.0.2-pre-alpha] - 2026-10-27

### Protocol

- Network protocol 50: clients and servers older than 1.0.2-pre-alpha cannot connect to this version.

### Fixed

- Drifting through space between floors no longer jerks the view.

## [1.0.1-pre-alpha] - 2026-10-27

### Protocol

- Network protocol 49: clients and servers older than 1.0.1-pre-alpha cannot connect to this version.

### Changed

- Lit surfaces are capped at 1.5 by default.

### Fixed

- Switching walk and run while moving no longer jerks the view.

## [1.0.0-pre-alpha] - 2026-10-27

### Added

- Options: crosshair size.
- About 150 more machines and furniture are 3D models, with animated screens, doors and moving parts.
- More 3D models, including bookcases and smart fridges.
- Stasis beds and the suit storage unit are 3D, with their states.
- A showroom map of all MetaStation art (`--map showroom`).
- Server: `--no-lobby`.
- Admin console: `reboot [SECONDS]`.
- Transit tubes with pods and stations, as 3D models; the RPD lays them.
- Character setup: the Occupations page with job priorities.
- Character setup: up to three characters, assignable to jobs.
- A supermatter cascade strands the emergency shuttle.
- Players logging in after round end see the reboot countdown.

### Changed

- The station is named Anomaly Station.
- The shipped config opens every job but silicons (`OPEN_JOBS`); others join as assistants.

### Fixed

- Riding a transit pod or pulled locker glides smoothly.
- Titanium airlocks no longer flicker or show gaps.
- Health analyzer timestamps and time of death use the station clock.
- Shuttle doors and buttons keep to their own shuttle.
- No boot runtime from self-removing emergency closets; `stack_trace` prints its stack.
- Airflow streams appear evenly; vent streams are shorter.
- The sun matches the server at join; small sky, window and solar fixes; the miner's locker is 3D.
- Distant doors are drawn.
- Entering new parts of the station no longer freezes the game.
- Animated things no longer cause hitches.
- The server keeps pace with 100 players on MetaStation and frees the old round on restart.

## [0.9.7] - 2026-10-26

### Protocol

- Network protocol 48: clients and servers older than 0.9.7 cannot connect to this version.

### Added

- The ice moon orbits the planet and passes over the station.
- Looking at the sun shows a lens flare.
- Solar panels turn smoothly.
- Solar panels start at random angles.
- Hard hat headlamps and the welding hard hat visor toggle.
- Welding without eye protection hurts the eyes.
- Dead bodies get an optional night-vision button.

### Fixed

- The welding hard hat starts with its visor up.
- Dead bodies no longer see meson outlines.
- Windows and chat move with the screen on resize.
- Floor and wall fixtures fall apart instead of floating when their support is gone.
- The typing indicator shows only while typing; the chat window stays open.
- Dev `revive` as a ghost revives or rebuilds your body.
- The pointing arrow stands over the pointed thing.
- `teleport` works from the in-game console.
- Lights switch at once.
- Jetpacking between floor and space no longer jerks the view.
- Riding a pulled bed glides smoothly.
- Wind shakes the view only once; walking resists it.
- Incapacitated, you can look only about 50 degrees aside; others see your body still.
- Air rushing through a ceiling hole no longer throws you up a level.

## [0.9.6] - 2026-10-26

### Protocol

- Network protocol 47: clients and servers older than 0.9.6 cannot connect to this version.

### Added

- A sky: a lava planet, moons, rocks, an asteroid field and a moving sun.
- Solar panels tilt toward the sun.

### Fixed

- A MetaStation server starts about 25 seconds sooner.
- Items on one tile no longer flicker or swap; mobs draw in front of them.

## [0.9.5] - 2026-10-26

### Protocol

- Network protocol 46: clients and servers older than 0.9.5 cannot connect to this version.

### Added

- Admin tools as in tg: ranks from `config/admins.txt`, bans, notes and watches.
- A server database (`data/ss3d.sqlite`): names are reserved and rounds are numbered.

### Fixed

- Models built while an icon was loading are rebuilt.
- Diagonal corner walls are prisms with wall texture.
- Hovering a turf names its type.
- Diagonal shuttle walls no longer draw black.
- Third person and free camera: rising above walls no longer blacks out the map.
- Third person: your own flashlight beam starts at the body.
- Shuttle windows draw as glass blocks; tiny fans lie flat.
- Building out of reach places one step toward the crosshair.

## [0.9.4] - 2026-10-26

### Protocol

- Network protocol 45: clients and servers older than 0.9.4 cannot connect to this version.

### Added

- The round ends at CentCom with tg's report, then a fresh round starts and clients rejoin.
- Heads of staff are playable, with captaincy and the spare ID safe.
- MetaStation's round-start shuttles stand at their docks; others wait at CentCom.
- Late joiners arrive on the arrivals shuttle.
- The emergency shuttle: called from the communications console, docks, flies and ends the round.
- Dev `shuttle call [norecall]|recall`.
- The view follows you onto another level.
- Dev `startnow`.
- Bananium floors honk and slip.
- Server option `OPEN_JOBS` (`--open-jobs`).

### Fixed

- An ejected cryo patient is no longer drawn inside.
- Buckling seats you on the chair; lying on a bed puts the view on top.
- Late joiners no longer spawn in space.
- OOC stays on at round start.
- The lobby no longer draws over its windows.
- Late joiners arrive at their job's start.
- Reconnecting mid-round puts you straight back in your character.
- A skull crack on someone not in hard crit now deals its damage.

## [0.9.3] - 2026-10-24

### Protocol

- Network protocol 44: clients and servers older than 0.9.3 cannot connect to this version.

### Changed

- Flashlight beams have no haze and softer edges.
- Glowing model parts are much dimmer; lamps keep their glow.
- Rooms are a little dimmer and unlit places darker.
- Joining without the lobby uses tg's late join as an assistant.

### Added

- The round loop: tg's lobby, character setup, Ready, the countdown, spawning as a station engineer and the job menu.
- Buildable ceilings: plating, frames, floor finishes, breaches with decompression, damage, and a ceiling editor.

### Fixed

- Walking in from outside an airlock ends weightlessness.
- Lockers and cabinets show their own door from round start and get their missing tg contents.
- Wall lamps light their own wall.
- Light behind a closed door no longer flickers on the walls beside it.

## [0.9.2] - 2026-10-24

### Protocol

- Network protocol 43: clients and servers older than 0.9.2 cannot connect to this version.

### Added

- Security camera consoles show a live camera view; about 3 % of cameras start off.

### Changed

- The server sends each player only what they can see within 128 m, about half the bandwidth (`--no-interest` to disable).
- Your hands and ID-opened doors respond at once (predicted), rolling back if the server disagrees.

## [0.9.1] - 2026-10-24

### Protocol

- Network protocol 42: clients and servers older than 0.9.1 cannot connect to this version.

### Added

- New chemical tank models; the SMES has a 3D body with animated panel and indicators.
- A rebuilt 3D urinal.
- 3D wall fixtures, signs, cabinets and atmos machinery with their states and animated displays.

### Fixed

- Other players move smoothly on a lossy connection.
- Jetpack drift stops on platforms; steering is smoother and predicted.
- The SMES indicators use the original colours and blinking.
- Walking off a platform keeps your movement angle.
- Reverted the platform-edge drift change.
- Dead bodies have no meson outlines; ghosts get a night-vision button.
- Player names sit above the head and follow it when lying.
- Pointing hits the exact target; the APC indicator is brighter.
- Sinks, showers, floor lamps and holopads have correct sizes and placement.


## [0.9.0] - 2026-10-23

### Added

- Examining a player shows tg's full description, a closer second look, and HUD records with links.
- Identity: masked people without ID are "Unknown"; knocked-out players see no names.
- Bystanders see shoves, drops and items put in bags.
- A renamed player's ID and PDA take the new name.

## [0.8.7] - 2026-10-23

### Protocol

- Network protocol 41: clients and servers older than 0.8.7 cannot connect to this version.

### Added

- Grabs: aggressive, neck and strangle grabs; resisting and throwing.
- Giving items with G.
- Hand emotes: *slap, *kiss, *hand, *circle, *noogie, *shoesteal.
- Hugs, head pats and shakes with tg's lines.

## [0.8.6] - 2026-10-23

### Protocol

- Network protocol 40: clients and servers older than 0.8.6 cannot connect to this version.

### Added

- The big chat window (Shift+T) with tabs, tg's colours and channel buttons.
- Radio and telecomms: department channels through the telecomms room, radio and intercom windows, encryption keys.
- Station announcements and the Automated Announcement System.
- The remote signaling device.
- The supermatter reports on the engineering channel.
- Telecomms monitoring and server monitoring consoles.
- The station has a name; announcements that use it work.
- Screentips on radios and intercoms.
- The PDA with NtOS.
- The PDA messenger through telecomms, with a Messages chat tab.
- The crew manifest and basic PDA apps.
- The messaging server, message monitor console and NTNet relay.
- The chat's Radio list shows your headset's channels.

### Fixed

- Empty override images no longer desync the client.
- Third-person camera and visibility mask fixes; gas sensors lie flat.
- Cursor mode works in both views; melee effects and hit shakes.
- Suffocation gasps; wire controls on open panels.
- Wall fixtures keep their support; small atmos and drift fixes.
- Dev flight no longer climbs furniture; suit storage units hold EVA suits for now.
- Motor oil leaves oily footprints.
- tgui windows show icons and their access eye.

### Changed

- A too-soon emote says "emote on cooldown!".

## [0.8.5] - 2026-10-23

### Protocol

- Network protocol 39: clients and servers older than 0.8.5 cannot connect to this version.

### Added

- Emotes: the emote wheel (J), tg's emote panel, typed and custom emotes, with sounds and visuals.
- Chat lines use tg's colours.
- People scream, gasp and cough where tg makes them.

## [0.8.4] - 2026-10-23

### Protocol

- Network protocol 38: clients and servers older than 0.8.4 cannot connect to this version.

### Added

- Self-contained release builds for Windows and macOS (`tools/build-release.sh`).
- Speech as tg's: the say window, range, shouting, whispering, runechat and typing bubbles.
- OOC chat and praying.
- Machines speak again.

## [0.8.3] - 2026-10-22

### Protocol

- Network protocol 37: clients and servers older than 0.8.3 cannot connect to this version.

### Added

- Pointing with Shift + middle click.
- Rest and sleep buttons; resist (B).
- Sleep and Succumb in the radial menu.
- Climbing onto tables and other furniture, and vaulting railings.
- The strip menu.
- Shoelaces.
- Adjusting a jumpsuit from the strip window.

### Fixed

- Changed turfs no longer pass signals to climbable tables (a delamination runtime).

## [0.8.2] - 2026-10-22

### Protocol

- Network protocol 36: clients and servers older than 0.8.2 cannot connect to this version.

### Added

- Drag gestures in cursor mode to pick up, equip, store, use and drop items.
- The radial menu offers Buckle, Unbuckle, Pull and Stop pulling.
- The stasis bed is drawn as tg's.
- The stasis bed works as tg's.
- Buckling to chairs, beds and tables; roller beds; rolling medical beds.
- Breaking out of lockers, crates, cryo cells and suit storage units; everyone sees visible messages.

### Fixed

- Freezers no longer suffocate whoever is inside; they cool as in tg.

## [0.8.1] - 2026-10-22

### Added

- The Cryo window.
- The cryo cell works as tg's, with cryoxadone and pyroxadone.
- The cryo cell is drawn as tg's, with its animations and sounds.

## [0.8.0] - 2026-10-22

### Protocol

- Network protocol 35: clients and servers older than 0.8.0 cannot connect to this version.

### Added

- Hallucinations from tg's pool, caused by the supermatter and anomalies (dev: `hallucinate`).
- Reagents are metabolized, overdose and are tasted.
- The liver and liver failure.
- Dev: `reagent` and `reagents`.
- Medical stacks: bruise packs, sutures, ointment, mesh, bone gel, tourniquets.
- The health analyzer modes, penlight and stethoscope.
- First aid on yourself through the health doll; a readout panel (F9).
- The defibrillator and its wall mounts.
- Shocks cause jitter and hand convulsions.
- Dev: `heart` and `breath`.
- tg's medicines and their overdoses; synthflesh and pepper spray.
- Drowsiness, dizziness and heart attacks.
- Determination after a fresh wound.
- Disgust.
- Data HUDs: medical and security glasses.
- Implants and full job outfits with mindshields and skillchips.
- Skillchips.
- The stamina display.
- Reagent containers: beakers, droppers, syringes, with fill levels.
- Pills, patches, medipens and spray bottles.
- Medkits, pill bottles, medical belts, blood packs, IV drips, syringe guns.

### Fixed

- A container thrown into a wall no longer errors.
- Items leaving your hand by other means are removed from the hand slot.
- Hallucinated people can be clicked where drawn.
- The medical HUD floats over the head.
- The oxygen deprivation kit is filled.
- Dev `outfit` removes worn things first.

## [0.7.2] - 2026-10-22

### Added

- Ballistic guns: the .38 revolver, Russian revolver, Makarov and contraband pistols.
- .38 rounds: lead, rubber with bounces, ricochets and shrapnel.
- Holsters, collecting casings, and rechargers.
- Shotguns and shells, with spreading pellets.
- Full auto (WT-550) and the battle rifle with its scope.
- Gunpoint hold-ups; electrodes tase.

### Changed

- Shots are drawn in 3D: glowing bolts, sparks, tracers, beams, muzzle flashes and impacts.
- Your gun kicks and flashes in view.

### Fixed

- Shot effects no longer show as flat pictures.
- Muzzle flashes reach clients.

## [0.7.1] - 2026-10-22

### Protocol

- Network protocol 34: clients and servers older than 0.7.1 cannot connect to this version.

### Added

- Energy guns: disablers, energy guns, lasers, ion rifle, temperature gun; cells, firing pins and rechargers.
- Batons, flashes and restraints: stun baton, telescopic baton, stunprod, flashes, handcuffs, zipties, bear traps, security belts.
- Shots hit the body part they really cross and can fly past a body.
- Recoil kicks the view; spread is vertical too.

- The supermatter crystal has a 3D model with tg's glow, rays and state effects.

### Changed

- Projectiles and effects are drawn at the height they really fly.

- Airlocks no longer light a patch of floor (D174).

### Fixed

- Wall lamps keep their size and place in every state.
- A closed opaque door is lit by the side it faces, not through itself.

## [0.7.0] - 2026-10-21

### Protocol

- Network protocol 33: clients and servers older than 0.7.0 cannot connect to this version.

### Added

- The rapid pipe dispenser (RPD) with tg's window; pressure gates, temperature gates and pumps, multi-deck adapters.
- Darkness matters: no reading or scanning in the dark.
- Power monitoring consoles; computers show their screens, light up and can be dismantled.
- Engineering scanner goggles: meson, T-ray, pipe connections and thermal modes.
- Computer frames are built and taken apart in stages.

### Changed

- T-ray and goggle views show constantly instead of blinking (DV91).
- Status alerts sit in the top right at any HUD scale.
- Device and crafting windows can be resized and remember their size.
- 3D-model things keep their facing when moved and can be rotated by hand (Alt-click).
- Portable canisters have a new 3D model with gas colours, pressure lights and a tank slot.

### Fixed

- Unported consoles leave their frame and board when dismantled.
- Pipe connection arrows and thermal tiles lie flat on every tile.
- Husks look like tg's husks.
- Things on a table no longer sink under it and fall when it is gone.
- Melting ice under objects no longer errors.
- Contact floors like plasma react to what steps on them.
- Starlight lights the hull and edge floors.
- Device windows show all row labels again.
- A cascade delamination no longer stalls the client.
- The singularity leaves unported monkeys alone instead of erroring.
- Vomiting no longer errors.
- `smdelam` no longer double-delaminates.
- The dimensional anomaly no longer gets stuck on torn tiles.
- An exploding atmos tank no longer errors.

## [0.6.4] - 2026-10-21

### Protocol

- Network protocol 32: clients and servers older than 0.6.4 cannot connect to this version.

### Changed

- More shadowed lights per preset (high 10, medium 4, low none).

### Added

- Options: "Shadowed lights" count (0 to 16).
- Supermatter delamination: explosion, singularity, energy ball or resonance cascade, with anomalies (dev: `smdelam`).
- The vortex, bioscrambler and dimensional anomalies.
- Light switches.
- Light fixture frames are built and taken apart.
- Flares, candles and torches.
- Glowsticks.
- The energy ball roams, zaps and grows mini-balls.

### Fixed

- Things starting to drift wait tg's first drift delay; no more errors.

## [0.6.3] - 2026-10-20

### Protocol

- Network protocol 31: clients and servers older than 0.6.3 cannot connect to this version.

### Added

- The supermatter engine works as in tg: emitters, gases, power, damage and the countdown (dev: `smcrystal`).
- Anomalies near a stressed supermatter: flux, gravitational, pyroclastic and hallucination.
- Pump windows.
- Reflectors.
- Emitter beams and the projectile system.
- Emitters are wrenched, welded, powered and locked.
- Tesla zaps, tesla coils and grounding rods (dev: `zap`).
- The inducer.
- The light replacer; light tubes and bulbs are real items.
- The rapid pipe cleaner layer and pipe cleaner art.
- Holographic sign projectors and the atmos holofan.
- Meson goggles and blindness tint.
- The gas analyzer and its window with the atmos handbook.
- Light tubes and bulbs can be fitted by hand.

## [0.6.2] - 2026-10-20

### Protocol

- Network protocol 30: clients and servers older than 0.6.2 cannot connect to this version.

### Added

- EMPs hit cells, suits, jetpacks, airlocks and alarms as in tg (dev: `emp`).
- APCs run room power with channels, cells, the APC window and maintenance.
- Power cables: cut, lay and join networks; multitool readings.
- SMES units and P.A.C.M.A.N. generators (dev: `recharge`).
- Solar arrays, trackers and the solar control console.
- Radiation, its sickness, protection and the geiger counter (dev: `irradiate`).
- The engine room's freezers, heaters, heat exchangers and gas meters.
- Live power shocks; insulated gloves protect.
- Electrical tools: multitool APC finder, T-ray scanner, tool belts and toolboxes.

### Fixed

- An airlock losing power no longer errors.

## [0.6.1] - 2026-10-20

### Protocol

- Network protocol 29: clients and servers older than 0.6.1 cannot connect to this version.

### Added

- An airlock with its safety wire cut crushes whoever stands in it.
- Lights switch to a dim red emergency light when power is cut.
- Dev: `areapower` cuts or restores a room's power channel.
- Head blows can cause brain damage and concussions.
- Holding a bleeding limb slows the bleeding.
- Low blood and staggering punches blur the view.

### Fixed

- Filters added or removed show at once.

## [0.6.0] - 2026-10-20

### Changed

- The player moves at half speed: run 6.7 m/s, walk 2.5 m/s.
- Walking footsteps are heard too.
- A ghost's camera turns freely.
- More table and wall items are 3D models.

### Fixed

- 3D models are aimed at by their own shape.
- Dev rotate turns any 3D model.
- Wall mounts are aimed at by their model.
- A door button no longer draws a hanging green block.
- Torn coloured clothes show their torn picture.

## [0.5.2] - 2026-10-19

### Protocol

- Network protocol 28: clients and servers older than 0.5.2 cannot connect to this version.

### Changed

- Ghosts fly freely in third person by default.
- Zero-gravity and jetpack movement glides continuously with tg's inertia.
- The singularity and other tile-moved things glide smoothly.
- The singularity lights its surroundings in its colours and glows.

### Fixed

- Items on racks and shelves can be aimed at where drawn.
- An open windoor no longer catches clicks meant for what is behind it.
- The suit storage unit shows its state.

## [0.5.1] - 2026-10-18

### Protocol

- Network protocol 27: clients and servers older than 0.5.1 cannot connect to this version.

### Changed

- Progress bars are larger and labelled.
- An item's bar is drawn under its button.

## [0.5.0] - 2026-10-18

The first numbered build, collecting everything from the start of the port (2026-10-05).

### Server and connection

- A headless .NET server runs tg's MetaStation; players join from the Godot client.
- Server console and dev commands (`help` lists them).
- Load-test bots and replays.
- Build versions in the client and server log; this changelog (D158). Protocol 26.

### Character and movement

- First-person view with mouse look and a third-person view; client-side prediction.
- tg's movement speeds, crawling, shoving, the health doll and damage.
- Hands, inventory, storage, ID cards, the radial menu.
- HUD text follows the HUD scale.

### The station

- All of MetaStation: walls, floors, doors, airlocks, lights, firelocks.
- Machines and furniture as 3D models; items and people as billboards.
- Flashlights with beams, tinted by visible gases.

### Atmosphere and space

- tg's LINDA air, space wind and zero-gravity drift.
- Pipenets, vents, scrubbers, pumps, filters, air and fire alarms, canisters.
- Gas visuals, fire and plasma.

### Construction and destruction

- tg's construction and crafting in tgui windows.
- Basic tools and the fire axe.
- Explosions and the singularity.

### Death and the body

- Ghosts.
- Blood, wounds, embedding, dismemberment, gibbing, gauze.
- BYOND filters reach the client.

### Known gaps

- Surgery, most organs, the full medical bay.
- Power, social systems, the round loop.
