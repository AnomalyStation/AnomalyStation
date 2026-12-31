"""Draws godot/assets/ui/visors/helmet.png: the black inside of a space helmet around its visor, whose lip catches a little light.

    python tools/art/visor_helmet.py godot/assets/ui/visors/helmet.png

The picture is twice as large as the screen (visor_looks.json: "size": 2), so that the helmet's lower rim is on it: that rim, an arch, is
what passes over the view when the helmet goes on or off. In the units here the screen is 2 high and 3.56 wide, and y grows downward.
"""
import sys

import numpy as np
from PIL import Image

WIDTH, HEIGHT, SIZE, ASPECT = 3840, 2160, 2.0, 16 / 9
SIDES = (1.84, 1.55, 2.3)  # the visor's half width, half height, squareness (2: an ellipse): just over the screen's sides, so that only its corners are cut
RIM_TOP = (1.13, 0.11)  # the lower rim's upper edge: its height in the middle and how much it bends down to the sides
RIM_BOTTOM = (1.62, 0.07)  # and its lower edge, under which one sees out again
CORNER = 0.10  # how round the corners between the sides and the rim are
LINE, LIP = 0.007, 0.09  # the widths of the lip's bright edge and of the lip
LINE_COLOUR, LIP_COLOUR, SHELL_COLOUR = (58, 72, 71), (21, 29, 29), (3, 4, 4)

x = ((np.arange(WIDTH, dtype=np.float32) + 0.5) / WIDTH * 2 - 1)[None, :] * ASPECT * SIZE
y = ((np.arange(HEIGHT, dtype=np.float32) + 0.5) / HEIGHT * 2 - 1)[:, None] * SIZE
pixel = 2 * SIZE / HEIGHT


def arch(shape):
    """How far below the arch a point is."""
    middle, bend = shape
    return (y - middle - bend * x * x) / np.sqrt(1 + (2 * bend * x) ** 2)


def cover(distance):
    """1 on the positive side of an edge, 0 on the other, one pixel between."""
    return np.clip(0.5 + distance / pixel, 0, 1)


a, b, n = SIDES
u, v = np.abs(x) / a, np.abs(y) / b
f = u ** n + v ** n
sides = (f - 1) / np.maximum(np.hypot(n / a * u ** (n - 1), n / b * v ** (n - 1)), 0.2)
rim = arch(RIM_TOP)
# how far outside the visor a point is, the corner between the two edges rounded
share = np.clip(0.5 + (sides - rim) / (2 * CORNER), 0, 1)
out = rim + (sides - rim) * share + CORNER * share * (1 - share)

alpha = cover(out) * (1 - cover(arch(RIM_BOTTOM)))
fade = np.clip(out / LIP * 1.4 - 0.4, 0, 1)[..., None]  # a plain band that rounds off into the dark
lip = 1 - fade * fade * (3 - 2 * fade)
line = (1 - cover(out - LINE))[..., None]
colour = np.array(SHELL_COLOUR) + (np.array(LIP_COLOUR) - SHELL_COLOUR) * lip
colour = colour + (np.array(LINE_COLOUR) - colour) * line
colour = colour + np.random.default_rng(1).uniform(-0.5, 0.5, colour.shape[:2])[..., None]  # against bands in the dark
Image.fromarray(np.dstack([colour, alpha * 255]).round().clip(0, 255).astype(np.uint8), "RGBA").save(sys.argv[1])
