"""Original synthesised audio, particle sprite and item icon. Uses Blender's bundled numpy.
Usage: blender -b -P build_audio.py -- <content dir>"""
import bpy, math, os, sys, wave
import numpy as np

OUT = sys.argv[-1]
SR = 44100
rng = np.random.default_rng(21)


def write(name, x, peak=0.8):
    x = np.atleast_2d(x)
    x = x / max(np.abs(x).max(), 1e-6) * peak
    with wave.open(f"{OUT}/Audio/{name}.wav", "wb") as w:
        w.setnchannels(x.shape[0])
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x.T * 32767).astype("<i2").tobytes())


t_of = lambda s: np.arange(int(SR * s)) / SR


def band(n, lo, hi, tilt=0.0):
    """Noise shaped in the frequency domain, therefore seamless when looped."""
    f = np.fft.rfftfreq(n, 1 / SR)
    spec = np.exp(1j * rng.random(len(f)) * math.tau) * np.maximum(f, 1) ** tilt
    spec *= 1 / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 4)
    x = np.fft.irfft(spec, n)
    return x / np.abs(x).max()


def slow(n, cycles, depth):
    """Loop-safe random modulation."""
    t = np.arange(n) / n
    m = sum(np.sin(math.tau * (c * t + rng.random())) / (i + 1) for i, c in enumerate(cycles))
    return 1 - depth + depth * (m / np.abs(m).max() * 0.5 + 0.5)


def ambience():
    n = SR * 24
    write("Amb_Wind", np.stack([band(n, 90, 500, -0.6) * slow(n, (2, 3, 7), 0.65) + band(n, 900, 3500, -0.3) * 0.18 * slow(n, (3, 5, 11), 0.8) for _ in range(2)]), 0.55)
    n = SR * 14
    x = band(n, 350, 2600, -0.35) * slow(n, (9, 23, 41), 0.3)
    for _ in range(520):
        s, d = rng.integers(0, n - 4000), rng.uniform(0.015, 0.06)
        t = t_of(d)
        x[s:s + len(t)] += np.sin(math.tau * (rng.uniform(450, 1300) * t + rng.uniform(2000, 9000) * t * t)) * np.sin(math.pi * t / d) ** 2 * rng.uniform(0.05, 0.22)
    write("Amb_Stream", x, 0.6)
    n = SR * 20
    x = band(n, 140, 700, -0.8) * 0.12 * slow(n, (5, 8, 13), 0.7)
    for start in (2.0, 2.62, 3.22, 9.4, 10.02, 10.66, 15.8, 16.4):
        t = t_of(1.1)
        hit = sum(np.sin(math.tau * f * t) * np.exp(-t * k) * a for f, k, a in ((2130, 9, 0.5), (3411, 13, 0.3), (5240, 18, 0.16)))
        i = int(start * SR)
        x[i:i + len(t)] += hit * 0.14 * rng.uniform(0.7, 1)
    write("Amb_Village", x, 0.4)


def birds():
    for k in range(5):
        out, notes = [], rng.integers(3, 8)
        base = rng.uniform(2600, 4300)
        for i in range(notes):
            d = rng.uniform(0.05, 0.16)
            t = t_of(d)
            f0, sweep = base * rng.uniform(0.85, 1.2), rng.uniform(-900, 1300)
            vib = np.sin(math.tau * rng.uniform(18, 40) * t) * rng.uniform(0, 160)
            out += [np.sin(math.tau * np.cumsum(f0 + sweep * t / d + vib) / SR) * np.sin(math.pi * t / d) ** 1.4 * rng.uniform(0.6, 1), np.zeros(int(SR * rng.uniform(0.03, 0.14)))]
        x = np.concatenate(out + [np.zeros(SR // 3)])
        for delay, g in ((0.09, 0.25), (0.17, 0.12)):
            s = int(delay * SR)
            x[s:] += x[:-s] * g
        write(f"Bird_{k + 1}", x, 0.5)


def steps():
    for k in range(5):
        t = t_of(0.24)
        env = lambda a, d: np.minimum(t / a, 1) * np.exp(-t * d)
        n = len(t)
        write(f"Step_Grass_{k + 1}", band(n, 900, 5200, -0.3) * env(0.02, rng.uniform(22, 30)) * slow(n, (5, 9), 0.5) + band(n, 70, 190) * env(0.006, 40) * 0.5, 0.45)
        write(f"Step_Dirt_{k + 1}", band(n, 300, 2400, -0.4) * env(0.008, rng.uniform(28, 36)) + band(n, 60, 170) * env(0.005, 38) * 0.8, 0.5)
        write(f"Step_Stone_{k + 1}", band(n, 1200, 5200, -0.2) * env(0.002, rng.uniform(55, 75)) + np.sin(math.tau * rng.uniform(170, 215) * t) * env(0.002, 60) * 0.6, 0.5)
        f = rng.uniform(150, 200)
        write(f"Step_Wood_{k + 1}", sum(np.sin(math.tau * f * r * t) * env(0.002, d) * a for r, d, a in ((1, 26, 1), (2.31, 38, 0.5), (4.1, 60, 0.22))) + band(n, 500, 2600) * env(0.002, 70) * 0.35, 0.55)


def bell(freq, dur, decay, partials=((1, 1, 1), (2.01, 0.45, 1.7), (3.02, 0.22, 2.4), (5.4, 0.08, 4))):
    t = t_of(dur)
    return sum(np.sin(math.tau * freq * r * t) * a * np.exp(-t * decay * k) for r, a, k in partials) * np.minimum(t / 0.004, 1)


def melody(notes, dur, decay, tail=0.0):
    x = np.zeros((2, int(SR * (dur + tail))))
    for start, freq, gain in notes:
        b = bell(freq, dur - start + tail, decay) * gain
        i = int(start * SR)
        pan = rng.uniform(0.35, 0.65)
        x[0, i:i + len(b)] += b[:x.shape[1] - i] * (1 - pan)
        x[1, i:i + len(b)] += b[:x.shape[1] - i] * pan
    for d, g in ((0.061, 0.3), (0.113, 0.22), (0.197, 0.15), (0.331, 0.1)):
        s = int(d * SR)
        x[:, s:] += x[::-1, :-s] * g
    return x


def feedback():
    n = lambda semis: 440 * 2 ** (semis / 12)
    write("Aether_Discover", melody([(0, n(5), 0.5), (0.16, n(12), 0.4), (0.34, n(16), 0.35)], 2.2, 2.2), 0.45)
    write("Aether_Collect", melody([(0, n(5), 0.8), (0.07, n(9), 0.7), (0.14, n(12), 0.7), (0.22, n(17), 0.8), (0.34, n(21), 0.45)], 2.4, 2.4), 0.7)
    t = t_of(0.28)
    cloth = lambda up: band(len(t), 500, 3800, -0.3) * np.sin(math.pi * (t / 0.28) ** (0.55 if up else 1.5)) ** 2
    write("UI_Open", cloth(True) + bell(n(0), 0.28, 14) * 0.25, 0.35)
    write("UI_Close", cloth(False) + bell(n(-5), 0.28, 14) * 0.22, 0.32)
    write("UI_Confirm", bell(n(12), 0.22, 22) + np.pad(bell(n(19), 0.16, 24), (int(SR * 0.22) - int(SR * 0.16), 0)) * 0.6, 0.35)
    write("UI_Denied", bell(n(-9), 0.3, 13) + np.pad(bell(n(-14), 0.2, 13), (int(SR * 0.3) - int(SR * 0.2), 0)) * 0.8, 0.35)
    t = t_of(0.8)
    write("Aether_Gather", band(len(t), 1400, 6000, -0.2) * np.sin(math.pi * t / 0.8) ** 2 * 0.4 + np.sin(math.tau * (300 * t + 260 * t * t)) * np.sin(math.pi * t / 0.8) ** 2 * 0.25, 0.3)


def music():
    """72 s loop in D mixolydian: slow pads under a sparse harp. Tails wrap around the loop point."""
    beat, bars = 60 / 60, 18
    n = int(SR * beat * 4 * bars)
    mix = np.zeros((2, n))
    midi = lambda m: 440 * 2 ** ((m - 69) / 12)
    chords = [(50, 57, 62, 66), (48, 55, 60, 64), (43, 55, 59, 62), (50, 57, 62, 69), (47, 54, 62, 66), (43, 50, 59, 67), (48, 55, 64, 67), (45, 57, 61, 64), (50, 57, 62, 66)]

    def add(start, sound, pan):
        idx = (int(start * SR) + np.arange(len(sound))) % n
        np.add.at(mix[0], idx, sound * math.cos(pan * math.pi / 2))
        np.add.at(mix[1], idx, sound * math.sin(pan * math.pi / 2))
    for c in range(bars // 2):
        chord, start, dur = chords[c % len(chords)], c * 8 * beat, 8 * beat + 3
        t = t_of(dur)
        env = np.minimum(t / 2.6, 1) * np.minimum((dur - t) / 3.0, 1)
        for i, m in enumerate(chord):
            f = midi(m)
            pad = sum(np.sin(math.tau * f * (1 + d) * t + rng.random() * 6) * (1 / h ** 1.8) for h0 in (1, 2, 3) for h, d in ((h0, 0.0011), (h0, -0.0013)) for f in (midi(m) * h0,))
            add(start, pad * env * 0.045, 0.3 + 0.13 * i)
        scale = [m + 12 for m in chord] + [chord[2] + 24, chord[1] + 24]
        for step in range(16):
            if rng.random() < (0.62 if step % 4 == 0 else 0.30):
                add(start + step * beat / 2 + rng.uniform(-0.012, 0.018), bell(midi(scale[rng.integers(0, len(scale))]), 4.0, 1.5, ((1, 1, 1), (2, 0.35, 1.8), (3, 0.12, 2.6))) * rng.uniform(0.07, 0.15), rng.uniform(0.25, 0.75))
    for d, g in ((0.23, 0.28), (0.41, 0.2), (0.67, 0.14), (1.03, 0.09)):
        mix += np.roll(mix[::-1], int(d * SR), 1) * g
    write("Music_Brumeval", mix, 0.7)


def image(path, rgba):
    h, w = rgba.shape[:2]
    img = bpy.data.images.new("i", w, h, alpha=True)
    img.pixels.foreach_set(np.clip(rgba, 0, 1).astype(np.float32).ravel())
    img.file_format = "PNG"
    img.save(filepath=path)


def sprites():
    s = 128
    y, x = np.mgrid[0:s, 0:s] / (s - 1) * 2 - 1
    r = np.sqrt(x * x + y * y)
    a = np.clip(1 - r, 0, 1) ** 1.8
    image(OUT + "/VFX/T_SoftDot.png", np.stack([np.ones_like(a)] * 3 + [a], -1))
    leaf = np.clip((1 - (np.abs(x) / np.maximum(0.45 * (1 - y * y), 1e-3)) ** 2) * 6, 0, 1) * (np.abs(y) < 0.95)
    vein = 1 - 0.35 * np.exp(-(x * 22) ** 2)
    image(OUT + "/VFX/T_Leaf.png", np.stack([vein] * 3 + [leaf], -1))
    # Item icon: faceted shard rendered as shaded polygons.
    s = 256
    y, x = np.mgrid[0:s, 0:s] / (s - 1) * 2 - 1
    out = np.zeros((s, s, 4))

    def tri(points, colour):
        (ax, ay), (bx, by), (cx, cy) = points
        den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        u = ((by - cy) * (x - cx) + (cx - bx) * (y - cy)) / den
        v = ((cy - ay) * (x - cx) + (ax - cx) * (y - cy)) / den
        m = np.clip(np.minimum(np.minimum(u, v), 1 - u - v) * 160 + 0.5, 0, 1)[..., None]
        shade = np.array(colour)[None, None] * (0.85 + 0.35 * (y[..., None] * 0.5 + 0.5))
        out[..., :3] = out[..., :3] * (1 - m) + shade * m
        out[..., 3:] = np.maximum(out[..., 3:], m)

    def crystal(cx, cy, w, h, lean):
        p = lambda u, v: (cx + u * w + lean * (v + 1) * 0.5, cy + v * h)
        tl, tr, bl, br, tip, mid_t, mid_b = p(-1, 0.45), p(1, 0.55), p(-0.75, -1), p(0.75, -1), p(0.1, 1), p(-0.1, 0.3), p(-0.05, -1.08)
        for q, c in (((tl, mid_t, mid_b), (0.16, 0.42, 0.82)), ((tl, mid_b, bl), (0.16, 0.42, 0.82)), ((mid_t, tr, br), (0.07, 0.20, 0.52)), ((mid_t, br, mid_b), (0.07, 0.20, 0.52)), ((tl, tip, mid_t), (0.62, 0.92, 1.0)), ((tip, tr, mid_t), (0.28, 0.62, 0.92))):
            tri(q, c)
    crystal(-0.40, -0.28, 0.17, 0.42, -0.20)
    crystal(0.42, -0.22, 0.16, 0.46, 0.22)
    crystal(0.0, 0.05, 0.25, 0.76, 0.03)
    tri(((-0.55, -0.70), (0.58, -0.68), (0.02, -0.88)), (0.85, 0.66, 0.32))
    image(OUT + "/Icons/Icon_AetherShard.png", out)


def living():
    """Sounds added in phase 2: doors, clothes, quests, the Lumelin and conversations."""
    def creak(d, f0, f1, knocks):
        t = t_of(d)
        n = len(t)
        # Stick-slip: a pulse train whose rate wanders, ringing through wood.
        rate = f0 + (f1 - f0) * t / d + 9 * np.sin(math.tau * 1.7 * t) + 5 * np.sin(math.tau * 4.3 * t)
        pulses = (np.diff(np.floor(np.cumsum(rate) / SR), prepend=0) > 0).astype(float) * rng.uniform(0.4, 1, n)
        ring = sum(np.sin(math.tau * f * t[:2600]) * np.exp(-t[:2600] * k) * a for f, k, a in ((430, 60, 1), (910, 90, 0.6), (1720, 140, 0.35)))
        x = np.convolve(pulses, ring)[:n] * np.sin(math.pi * np.clip(t / d, 0, 1)) ** 0.7 * 0.35
        for at, g in knocks:
            i = int(at * SR)
            k = t_of(0.3)
            hit = (np.sin(math.tau * 92 * k) * np.exp(-k * 26) + np.sin(math.tau * 205 * k) * np.exp(-k * 40) * 0.5 + band(len(k), 200, 1600) * np.exp(-k * 60) * 0.5) * g
            m = min(len(hit), n - i)
            x[i:i + m] += hit[:m]
        return x
    write("Door_Open", creak(1.15, 34, 62, ((0.0, 0.5),)), 0.5)
    write("Door_Close", creak(1.25, 58, 30, ((0.82, 1.5), (0.87, 0.6))), 0.55)
    write("Door_Locked", creak(0.5, 1, 1, ((0.0, 0.7), (0.13, 0.9), (0.27, 0.5))), 0.4)
    write("Chest_Open", creak(1.0, 46, 80, ((0.0, 0.7), (0.7, 0.6))), 0.5)
    for name, up in (("Cloth_Equip", True), ("Cloth_Remove", False)):
        t = t_of(0.42)
        p = t / 0.42
        x = band(len(t), 450, 4200, -0.3) * np.sin(math.pi * p ** (0.6 if up else 1.4)) ** 2 * slow(len(t), (5, 9, 14), 0.6)
        snap = t_of(0.09)
        i = int((0.27 if up else 0.05) * SR)
        x[i:i + len(snap)] += (np.sin(math.tau * 640 * snap) * np.exp(-snap * 70) + band(len(snap), 900, 3000) * np.exp(-snap * 90)) * 0.35
        write(name, x, 0.42)
    n = lambda semis: 440 * 2 ** (semis / 12)
    write("Quest_Updated", melody([(0, n(0), 0.5), (0.18, n(7), 0.5)], 1.6, 2.6), 0.4)
    write("Quest_Completed", melody([(0, n(-7), 0.6), (0.16, n(0), 0.6), (0.32, n(5), 0.6), (0.5, n(9), 0.7), (0.5, n(12), 0.45), (0.82, n(17), 0.5)], 3.4, 1.7), 0.65)
    t = t_of(0.12)
    write("Talk", bell(n(-12), 0.3, 18) * 0.7 + np.pad(band(len(t), 700, 3500) * np.exp(-t * 60) * 0.2, (0, int(SR * 0.3) - len(t))), 0.25)
    for k in range(4):
        # Soft two-note trill, between a fox kit and a dove.
        out = []
        for _ in range(rng.integers(1, 3)):
            d = rng.uniform(0.13, 0.24)
            t = t_of(d)
            f = rng.uniform(820, 1060) * (1 + 0.22 * np.sin(math.pi * t / d)) * (1 + 0.035 * np.sin(math.tau * rng.uniform(24, 31) * t))
            phase = math.tau * np.cumsum(f) / SR
            out += [(np.sin(phase) + 0.28 * np.sin(2 * phase) + 0.1 * np.sin(3 * phase)) * np.sin(math.pi * t / d) ** 0.9, np.zeros(int(SR * 0.05))]
        write(f"Lumelin_Call_{k + 1}", np.concatenate(out + [np.zeros(SR // 8)]), 0.4)


ambience()
birds()
steps()
feedback()
music()
sprites()
living()
print("AUDIO done", len(os.listdir(OUT + "/Audio")))
