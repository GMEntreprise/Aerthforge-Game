"""Original synthesised sounds of the town's life (phases 1.4 to 1.7 in Unity): the belfry's bell and the inn
musician's two tunes (a plucked lute, Karplus-Strong). No sample, no recording: entirely made here.
Kept apart from build_audio.py and build_village_audio.py so that earlier sounds are never regenerated.
Usage: blender -b --factory-startup -P Tools/Blender/build_life_audio.py -- <Assets/Aetherforge/Content>"""
import math, sys, wave
import numpy as np

OUT = sys.argv[-1]
SR = 44100
rng = np.random.default_rng(14)


def write(name, x, peak=0.8):
    x = np.atleast_2d(x)
    x = x / max(np.abs(x).max(), 1e-6) * peak
    with wave.open(f"{OUT}/Audio/{name}.wav", "wb") as w:
        w.setnchannels(x.shape[0])
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x.T * 32767).astype("<i2").tobytes())


def bell(seconds=6.0, fundamental=196.0):
    """One stroke of a bronze bell: inharmonic partials (hum, prime, tierce, quint, nominal) with their own decays."""
    t = np.arange(int(SR * seconds)) / SR
    partials = [(0.5, 0.6, 0.35), (1.0, 1.0, 0.55), (1.183, 0.7, 0.8), (1.506, 0.45, 1.1), (2.0, 0.6, 1.3), (2.514, 0.3, 1.9), (3.011, 0.2, 2.6)]
    x = np.zeros_like(t)
    for ratio, gain, decay in partials:
        # A slight beating between two close components, as in a real casting.
        f = fundamental * ratio
        x += gain * (np.sin(2 * math.pi * f * t) + 0.3 * np.sin(2 * math.pi * (f + 0.7) * t)) * np.exp(-t * decay)
    strike = rng.standard_normal(len(t)) * np.exp(-t * 60) * 0.25
    return x + strike


def pluck(freq, seconds, brightness=0.5):
    """Karplus-Strong plucked string."""
    n = int(SR / freq)
    buf = rng.uniform(-1, 1, n) * brightness + (1 - brightness) * np.sin(np.linspace(0, 2 * math.pi, n))
    out = np.zeros(int(SR * seconds))
    for i in range(len(out)):
        out[i] = buf[i % n]
        buf[i % n] = 0.996 * 0.5 * (buf[i % n] + buf[(i + 1) % n])
    return out * np.exp(-np.arange(len(out)) / SR * 1.2)


NOTE = {n: 440.0 * 2 ** ((i - 9) / 12) for i, n in enumerate("C C# D D# E F F# G G# A A# B".split())}


def freq(name):
    pitch, octave = name[:-1], int(name[-1])
    return NOTE[pitch] * 2 ** (octave - 4)


def tune(melody, bass, beat, repeats=2):
    """A melody over a plucked bass, played twice with a slight change of touch, then a held last note."""
    bars = []
    for r in range(repeats):
        total = int(SR * beat * sum(d for _, d in melody)) + SR * 2
        x = np.zeros(total)
        pos = 0.0
        for note, dur in melody:
            if note != "-":
                s = pluck(freq(note), dur * beat + 1.2, 0.55 + 0.1 * r)
                i = int(pos * SR)
                x[i:i + len(s)] += s[:max(0, total - i)] * 0.6
            pos += dur * beat
        pos = 0.0
        for note, dur in bass:
            s = pluck(freq(note), dur * beat + 1.5, 0.3)
            i = int(pos * SR)
            x[i:i + len(s)] += s[:max(0, total - i)] * 0.45
            pos += dur * beat
        bars.append(x)
    x = np.concatenate(bars)
    # A small room: two early reflections.
    room = x.copy()
    for delay, gain in ((0.023, 0.25), (0.041, 0.15)):
        d = int(delay * SR)
        room[d:] += x[:-d] * gain
    return np.stack([room, np.roll(room, int(0.006 * SR))])


write("Bell_Stroke", bell(), 0.85)

# Two original tunes in D dorian, three-four and two-four, for the evening at the inn.
morning = [("D4", 1), ("F4", 1), ("A4", 1), ("G4", 2), ("F4", 1), ("E4", 1), ("D4", 1), ("C4", 1), ("D4", 3),
           ("A4", 1), ("C5", 1), ("D5", 1), ("C5", 2), ("A4", 1), ("G4", 1), ("A4", 1), ("F4", 1), ("E4", 3),
           ("D4", 1), ("F4", 1), ("G4", 1), ("A4", 2), ("C5", 1), ("A4", 1), ("G4", 1), ("E4", 1), ("D4", 3)] * 2
morning_bass = [("D3", 3), ("D3", 3), ("C3", 3), ("D3", 3), ("F3", 3), ("C3", 3), ("G3", 3), ("A3", 3), ("D3", 3)] * 2
write("Music_Inn_Morning", tune(morning, morning_bass, 0.42), 0.7)

river = [("A4", 1), ("A4", 0.5), ("G4", 0.5), ("F4", 1), ("D4", 1), ("E4", 1), ("F4", 0.5), ("G4", 0.5), ("A4", 2),
         ("C5", 1), ("A4", 1), ("G4", 1), ("E4", 1), ("F4", 1), ("E4", 0.5), ("D4", 0.5), ("D4", 2),
         ("D5", 1), ("C5", 1), ("A4", 1), ("G4", 1), ("A4", 1), ("F4", 1), ("E4", 2), ("D4", 4)] * 2
river_bass = [("D3", 2), ("A2", 2), ("D3", 2), ("C3", 2), ("F3", 2), ("C3", 2), ("G2", 2), ("D3", 2), ("A2", 2), ("D3", 2), ("C3", 2), ("D3", 4)] * 2
write("Music_Inn_River", tune(river, river_bass, 0.36), 0.7)
print("LIFE AUDIO written")
