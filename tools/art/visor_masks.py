"""Draws the pixel-art insides of worn helmets and masks: godot/assets/ui/visors/<name>.png.

    python tools/art/visor_masks.py godot/assets/ui/visors [name ...]

A picture is two screens large (visor_looks.json: "size": 2) and has 640x360 pixels, so 320x180 of them are on the screen; the client draws a
picture this small with hard pixels. In the units here the screen is 2 high and 3.56 wide, and y grows downward. The helmet's frame only
cuts the screen's corners; the welding mask, through which the game darkens the view too, has a real window.
"""
import sys

import numpy as np
from PIL import Image

WIDTH, HEIGHT = 640, 360
PIXEL = 4 / HEIGHT
x = (((np.arange(WIDTH) + 0.5) / WIDTH * 2 - 1) * 2 * 16 / 9)[None, :].repeat(HEIGHT, 0)
y = (((np.arange(HEIGHT) + 0.5) / HEIGHT * 2 - 1) * 2)[:, None].repeat(WIDTH, 1)
column = np.minimum(np.arange(WIDTH), WIDTH - 1 - np.arange(WIDTH))[None, :].repeat(HEIGHT, 0) - WIDTH // 4  # from the screen's nearer side
line = np.minimum(np.arange(HEIGHT), HEIGHT - 1 - np.arange(HEIGHT))[:, None].repeat(WIDTH, 1) - HEIGHT // 4  # and from its nearer edge


# How far outside an opening each point is, negative inside it.
def oval(half_width, half_height, squareness):
    u, v, n = np.abs(x) / half_width, np.abs(y) / half_height, squareness
    return (u ** n + v ** n - 1) / np.maximum(np.hypot(n / half_width * u ** (n - 1), n / half_height * v ** (n - 1)), 0.2)


def box(half_width, half_height, round_by):
    across, down = np.abs(x) - half_width + round_by, np.abs(y) - half_height + round_by
    return np.hypot(np.maximum(across, 0), np.maximum(down, 0)) + np.minimum(np.maximum(across, down), 0) - round_by


def both(a, b, blend):
    """Outside either of two edges, the corner between them rounded."""
    share = np.clip(0.5 + (a - b) / (2 * blend), 0, 1)
    return b + (a - b) * share + blend * share * (1 - share)


# Each: the opening, the tones of the body, the band and the lip, the glass's colour and its strength.
LOOKS = {
    # the space helmet's lower rim, an arch, is under the screen: it passes over the view when the helmet goes on or off
    "helmet": (both(oval(1.84, 1.55, 2.3), (y - 1.13 - 0.11 * x * x) / np.hypot(1, 0.22 * x), 0.10), (4, 5, 5), (21, 29, 29), (58, 72, 71), None),
    "welding": (box(1.56, 0.80, 0.07), (16, 16, 17), (42, 43, 45), (84, 87, 90), (24, 80, 62, 0.10)),
}


def draw(name):
    opening, body, band, lip, glass = LOOKS[name]
    picture = np.zeros((HEIGHT, WIDTH, 4))

    def put(where, colour, alpha=1.0):
        picture[where] = (*colour, 255 * alpha)

    steps = np.floor(opening / PIXEL + 0.5)  # whole pixels outside the opening: 1 is the first
    if glass:
        put(steps < 1, glass[:3], glass[3])
    put(steps >= 1, body)
    put((steps >= 1) & (steps <= 5), band)
    put((steps >= 1) & (steps <= 2), lip)

    if name == "welding":  # screws in the corners
        size = np.maximum(np.abs(column - 12), np.abs(line - 10))
        put(size <= 1, lip)
        put((size <= 1) & (column - 12 == line - 10), body)

    end = np.floor((y - 1.5 - 0.05 * x * x) / PIXEL)  # under its arched lower edge one sees out again
    put((end >= -2) & (steps >= 1), band)
    picture[end >= 0] = 0
    return Image.fromarray(picture.round().astype(np.uint8), "RGBA")


if __name__ == "__main__":
    for name in sys.argv[2:] or LOOKS:
        picture = draw(name)
        picture.save(f"{sys.argv[1]}/{name}.png", optimize=True)
        screen = np.asarray(picture.getchannel("A"))[HEIGHT // 4:HEIGHT * 3 // 4, WIDTH // 4:WIDTH * 3 // 4]
        print(f"{name}: covers {100 * (screen == 255).mean():.0f}% of the screen")
