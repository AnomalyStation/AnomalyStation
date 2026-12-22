# Which lights get a shadow first

A light with a shadow stops at walls and doors; a light without one would shine straight through them. Shadows are limited:
each graphics preset gives them to a set number of lights (**Lamps with shadows** in the Graphics settings: 4, 24, 64 or 96).
In a busy part of a station there are more lights in range than that, so the game has to choose. A light that gets no shadow
is drawn only while you can see the tile it stands on, which is why it may pop in and out as you walk.

The order of that choice is a table you can edit: [`godot/assets/light_priorities.json`](../../godot/assets/light_priorities.json).
The file explains itself in its comments; this page is the short version.

## The tiers

The table lists **tiers** from the first to the last. Every light belongs to one tier. All lights of the first tier get their
shadows before any light of the second, and so on; inside a tier the nearest light goes first.

| Tier | What is in it | Notes |
|---|---|---|
| `effects` | fire, sparks, flashes, shots: what lights an explosion | `instant`: the shadow comes the moment the light appears |
| `flashlights` | other players' flashlight beams | your own flashlight always has its shadow, outside the count |
| `carried` | a flare, a lantern, anything glowing on a mob | |
| `lamps` | the wall, floor and ceiling lamps that light the rooms | the nearest first all around you, so turning round changes nothing |
| `glows` | screens, APCs, fire alarms, vending machines | the faint glow around the thing itself |

Two switches can be set on a tier:

- `"instant": true` gives its lights their shadow at once. Other lights wait their turn (two new shadows at a time), which is
  right for lamps but too slow for a flash that lasts a quarter of a second.
- `"inViewFirst": true` puts the lights shining into what you look at before the ones behind you. More of them are shadowed
  ahead of you, but turning round changes which ones are. Leave it off for a tier whose lights should look the same whichever
  way you face.

## Which tier a light is in

The game takes the first of these that fits:

1. **Its type.** `"types"` maps tg type paths to tiers. A line also covers every subtype: `"/obj/machinery/light"` covers
   `/obj/machinery/light/small`, and a longer path beats a shorter one.
2. **Carried.** Anything a mob holds or wears goes to the tier named by `"carried"`.
3. **Its reach.** `"byRange"` sorts the rest by how far the light reaches in tiles (tg's `light_range`).

## Changing it

- **Move one kind of light:** add a line to `"types"`. To make the supermatter's glow as important as an explosion:
  `"/obj/machinery/power/supermatter_crystal": "effects"`. To push a kind of lamp down, map its type to `"glows"`.
- **Change the order:** move a tier's line up or down in `"tiers"`.
- **Add a tier:** add a line to `"tiers"` with a new name and point types or a `byRange` line at it.

Restart the game to load the file. If a line cannot be used, the client's log says so (`light_priorities.json: ...`) and the
game carries on with the rest; a file it cannot read at all falls back to the built-in table, which matches the shipped file.
