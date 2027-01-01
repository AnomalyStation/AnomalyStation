# How the view looks through a helmet

In first person, a thing worn over the eyes can put a picture over the view: a space helmet shows its dark oval rim. The picture
slides down when the helmet goes on and up when it comes off. No programming is needed to change a picture or to give an item one.

The table is [`godot/assets/visor_looks.json`](../../godot/assets/visor_looks.json), the pictures are in `godot/assets/ui/visors/`.

## Changing a picture

Replace the PNG and keep its name. The picture:

- covers the view (the whole screen, or what the docked HUD leaves of it) times the look's `size`. Ours are 2 screens: 640x360,
  of which the middle 320x180 is on the screen. What lies beyond the edges is seen while the helmet goes on (its lower rim passes the
  view) and when the player turns quickly (the helmet lags a little behind);
- is **transparent where the player sees through** and below the helmet's lower rim, and opaque where the helmet is, with hard edges;
- is drawn over the 3D view and under the HUD, so the HUD stays readable on it.

Ours are pixel art, drawn by `tools/art/visor_masks.py`, whose table sets each opening's shape and the colours. A picture narrower than 1280 pixels is
drawn with hard pixels; a larger one is smoothed. Keep a frame thin, in the screen's corners and at its edges: people wear these for a whole
round. Only things that make the game darken the view, as a welding mask, have a real window.
That darkening is the game's own (`tint`), not the picture's, and it darkens the things in the hands half as much.

## Adding a look

1. Put the PNG into `godot/assets/ui/visors/` and open the project in Godot once, so that it imports the picture. Hand in the
   `.png.import` file it makes together with the PNG.
2. Add a line to `"looks"`:

   ```json
   "my_helmet": { "picture": "my_helmet.png", "size": 2, "on": "slide_down", "off": "slide_up", "seconds": 0.75 }
   ```

   | Field | What it is |
   |---|---|
   | `picture` | the file's name in `assets/ui/visors`; left out, there is no picture (a look with the compass only) |
   | `size` | how large the picture is, in screens; left out: 1, exactly the view (it then does not lag behind turns) |
   | `on`, `off` | how it comes and goes: `slide_down`, `slide_up`, `fade`, or `none` for at once |
   | `seconds` | how long that takes |
   | `compass` | `true` shows the navigation compass while the thing is worn (the dot is where one looks, the green ring where one flies); it flickers on once the thing is in place |
   | `hands` | how much higher the things in the hands are held meanwhile, in screen heights: as much as the frame takes along the lower edge, or it hides small things |

3. Give it to items in `"items"`, by their tg type path: `"/obj/item/clothing/head/my_helmet": "my_helmet"`.

A line in `"items"` also covers every subtype, and a longer path beats a shorter one. `"none"` takes the look away from a subtype.
All MODsuit helmets are one type, so the suit's skin stands at the end of the path: `/obj/item/clothing/head/mod/engineering`.

Restart the game to load the table. What cannot be used in it is told in the client's log (`visor_looks.json: ...`).

## When it shows

While the item covers the eyes by the game's rules: a welding mask or a riot helmet only with its visor down, a MODsuit helmet only
while it is sealed. Glasses, a mask and a helmet can each have a look;
only the outermost that is in place is seen. The player's setting for
the strength of screen effects applies to the pictures as well, and
with head bobbing off the helmet does not lag behind turns.
