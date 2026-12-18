"""Cuts the flickering fluorescent lamp's sounds out of a CC0 field recording (pure Python, no packages).

Source (CC0 1.0): kiefspoon, "flickering light de-noised", https://freesound.org/people/kiefspoon/sounds/111625/
(decode the download to 44.1 kHz mono WAV with ffmpeg first). A failing tube ticking for two minutes with no steady hum behind it:
some ticks catch with a short buzz, some are bare.

The game plays one on each change of the lamp's flickering glow, so the sound keeps step with the blink:
  strike_N  the glow comes on: a tick that catches with a short buzz (the game cuts the buzz off when the glow goes out);
  drop_N    the glow goes out: a bare tick.
It also writes demo files: the whole flicker as the game shows it (tg's dark start, then the model's flicker clip).

Usage: python tools/audio/cut_flicker_sounds.py KIEFSPOON_111625.wav OUT_DIR
"""
import cmath
import math
import random
import struct
import sys
import wave

RATE = 44100

# onsets (seconds) in the recording: ticks followed by the tube's buzz, and isolated bare ticks
STRIKES = [11.615, 37.235, 54.45, 10.81, 61.285, 78.945, 96.985, 116.83]
DROPS = [8.005, 23.98, 24.9, 42.155, 59.07, 108.99, 111.085, 114.445]
STRIKE_SECONDS, DROP_SECONDS = 0.45, 0.16
NOISE_FROM, NOISE_SECONDS = 35.0, 2.0  # a stretch with no ticks: the recording's hiss, taken out of every piece
CUT_FADE = 0.03  # a strike's buzz cut off when the glow goes out


def load(path):
    with wave.open(path) as w:
        assert w.getframerate() == RATE and w.getnchannels() == 1 and w.getsampwidth() == 2, 'decode to 44.1 kHz mono 16-bit first'
        n = w.getnframes()
        return [v / 32768 for v in struct.unpack('<%dh' % n, w.readframes(n))]


def write_wav(path, samples):
    with wave.open(path, 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b''.join(struct.pack('<h', max(-32767, min(32767, int(v * 32767)))) for v in samples))


def high_pass(x, freq):
    """RBJ cookbook high-pass (Q 0.707): the recording's low rumble goes."""
    w = 2 * math.pi * freq / RATE
    alpha, cw = math.sin(w) / (2 * 0.707), math.cos(w)
    b0, b1, b2 = (1 + cw) / 2, -(1 + cw), (1 + cw) / 2
    a0, a1, a2 = 1 + alpha, -2 * cw, 1 - alpha
    b0, b1, b2, a1, a2 = b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0
    y, x1, x2, y1, y2 = [0.0] * len(x), 0.0, 0.0, 0.0, 0.0
    for i, v in enumerate(x):
        out = b0 * v + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, v, y1, out
        y[i] = out
    return y


FRAME, HOP = 1024, 256


def fft(a):
    """Iterative radix-2 FFT of a list of complex numbers (its length a power of two)."""
    n = len(a)
    a = list(a)
    j = 0
    for i in range(1, n):
        bit = n >> 1
        while j & bit:
            j ^= bit
            bit >>= 1
        j |= bit
        if i < j:
            a[i], a[j] = a[j], a[i]
    size = 2
    while size <= n:
        w = cmath.exp(-2j * math.pi / size)
        for start in range(0, n, size):
            wk = 1
            for k in range(size // 2):
                u, v = a[start + k], a[start + k + size // 2] * wk
                a[start + k], a[start + k + size // 2] = u + v, u - v
                wk *= w
        size *= 2
    return a


def ifft(a):
    return [v.conjugate() / len(a) for v in fft([v.conjugate() for v in a])]


HANN = [0.5 - 0.5 * math.cos(2 * math.pi * i / FRAME) for i in range(FRAME)]


def frames(x):
    for start in range(0, len(x) - FRAME + 1, HOP):
        yield start, fft([complex(x[start + i] * HANN[i]) for i in range(FRAME)])


def noise_profile(x):
    """The hiss's mean magnitude in each frequency bin, over the tick-free stretch."""
    seg = x[int(NOISE_FROM * RATE):int((NOISE_FROM + NOISE_SECONDS) * RATE)]
    total, count = [0.0] * FRAME, 0
    for _, spectrum in frames(seg):
        for k in range(FRAME):
            total[k] += abs(spectrum[k])
        count += 1
    return [t / count for t in total]


def denoise(x, noise, over=2.5, floor=0.02):
    """Spectral gating: each bin of each frame kept as far as it stands above the hiss (over times its mean), never below the floor;
    a bin's gain falls no faster than it rose a frame before, so the ticks' decay is not chopped. Overlap-added back (Hann, 75%)."""
    pad = [0.0] * FRAME
    padded = pad + x + pad
    out = [0.0] * len(padded)
    held = [1.0] * FRAME
    for start, spectrum in frames(padded):
        gains = [max(floor, 1 - over * noise[k] / max(1e-12, abs(spectrum[k])), held[k] * 0.5) for k in range(FRAME)]
        held = gains
        back = ifft([spectrum[k] * gains[k] for k in range(FRAME)])
        for i in range(FRAME):
            out[start + i] += back[i].real * HANN[i] / 1.5
    return out[FRAME:FRAME + len(x)]


def piece(x, at, seconds, peak, noise=None):
    """From just before its loudest tick near the onset (some ticks come after a faint pre-tick: the sound lands on the frame the glow changes):
    a 2 ms fade in, the last third faded out to silence; scaled to the peak."""
    near = range(int((at - 0.05) * RATE), int((at + 0.4) * RATE))
    loudest = max(near, key=lambda i: abs(x[i]))
    start = loudest - int(0.005 * RATE)
    out = x[start:start + int(seconds * RATE)]
    if noise is not None:
        out = denoise(out, noise)
    hold = seconds * 2 / 3
    for i in range(len(out)):
        t = i / RATE
        out[i] *= min(1.0, t / 0.002) * (1.0 if t < hold else max(0.0, 1 - (t - hold) / (seconds - hold)) ** 2)
    top = max(1e-9, max(abs(v) for v in out))
    return [v * peak / top for v in out]


# the model's flicker clip (light_*_on.glb "flicker", Emission_Overlay, stepped): the glow's on/off over its two-second loop
CLIP = [(0.0, 1), (0.2, 0), (0.4, 1), (1.0, 0), (1.2, 1), (1.4, 0)]
CLIP_LENGTH = 2.0


def changes(seconds):
    """The times the glow comes on (True) or goes out (False) over a flicker this long."""
    out, t0 = [], 0.0
    while t0 < seconds:
        for start, value in CLIP:
            if t0 + start < seconds:
                out.append((t0 + start, value == 1))
        t0 += CLIP_LENGTH
    return out


def add(into, part, at, until=None):
    start = int(at * RATE)
    stop = len(part) if until is None else min(len(part), int((until - at + CUT_FADE) * RATE))
    for i in range(stop):
        gain = 1.0 if until is None or i / RATE < until - at else max(0.0, 1 - (i / RATE - (until - at)) / CUT_FADE)
        if 0 <= start + i < len(into):
            into[start + i] += part[i] * gain


def demo(rnd, strikes, drops, flicker_seconds):
    """The flicker as the game plays it: the lamp dies (tg's 0.7 s dark start, a drop), then each change of the glow plays a strike or a
    drop; a strike's buzz stops when the glow goes out."""
    start = 0.7
    out = [0.0] * int((start + flicker_seconds + 0.6) * RATE)
    add(out, rnd.choice(drops), 0.0)
    events = changes(flicker_seconds)
    for k, (t, on) in enumerate(events):
        if on:
            off = next((u for u, o in events[k + 1:] if not o), None)
            add(out, rnd.choice(strikes), start + t, None if off is None else start + off)
        else:
            add(out, rnd.choice(drops), start + t)
    top = max(1e-9, max(abs(v) for v in out))
    return [v * 0.9 / top for v in out]


def main():
    x = high_pass(load(sys.argv[1]), 100)
    out_dir = sys.argv[2]
    noise = noise_profile(x)
    strikes = [piece(x, at, STRIKE_SECONDS, 0.85, noise) for at in STRIKES]
    drops = [piece(x, at, DROP_SECONDS, 0.7, noise) for at in DROPS]
    for i, s in enumerate(strikes, 1):
        write_wav(f'{out_dir}/lamp_flicker_strike{i}.wav', s)
    for i, s in enumerate(drops, 1):
        write_wav(f'{out_dir}/lamp_flicker_drop{i}.wav', s)
    rnd = random.Random(3)
    write_wav(f'{out_dir}/demo_flicker_2s.wav', demo(rnd, strikes, drops, 2.0))
    write_wav(f'{out_dir}/demo_flicker_4s.wav', demo(rnd, strikes, drops, 4.0))


if __name__ == '__main__':
    main()
