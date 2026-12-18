# Lamp flicker sounds

A flickering lamp plays one of these each time its glow changes (the client, `godot/scripts/GameScene.Audio.cs`):
`strike1`–`strike8` when the glow comes on (a tick catching with a short buzz, cut off when the glow goes out) and
`drop1`–`drop8` when it goes out (a bare tick).

Cut from kiefspoon's "flickering light de-noised" (https://freesound.org/people/kiefspoon/sounds/111625/), released under
CC0 1.0 (https://creativecommons.org/publicdomain/zero/1.0/), by `tools/audio/cut_flicker_sounds.py`: each tick anchored on its
loudest point, the recording's hiss taken out by spectral gating, faded out to silence; Ogg Vorbis quality 6.
