"""Original synthesised sounds of the living village (phase 2.5): knocking, water, objects, furniture.
Kept apart from build_audio.py so that earlier sounds are never regenerated.
Usage: blender -b -P build_village_audio.py -- <content dir>"""
import math, sys, wave
import numpy as np

OUT = sys.argv[-1]
SR = 44100
rng = np.random.default_rng(25)
t_of = lambda s: np.arange(int(SR * s)) / SR


def write(name, x, peak=0.8):
    x = np.atleast_2d(x)
    x = x / max(np.abs(x).max(), 1e-6) * peak
    with wave.open(f"{OUT}/Audio/{name}.wav", "wb") as w:
        w.setnchannels(x.shape[0])
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes((x.T * 32767).astype("<i2").tobytes())


def band(n, lo, hi, tilt=0.0):
    f = np.fft.rfftfreq(n, 1 / SR)
    spec = np.exp(1j * rng.random(len(f)) * math.tau) * np.maximum(f, 1) ** tilt
    spec *= 1 / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 4)
    x = np.fft.irfft(spec, n)
    return x / np.abs(x).max()


def knock(at, gain, wood=1.0):
    """A knuckle on a wooden door: low body resonance and a short bright click."""
    k = t_of(0.35)
    hit = (np.sin(math.tau * 118 * wood * k) * np.exp(-k * 22) + 0.6 * np.sin(math.tau * 251 * wood * k) * np.exp(-k * 35)
           + 0.4 * band(len(k), 400, 2600) * np.exp(-k * 90))
    return at, hit * gain


def place(events, duration):
    x = np.zeros(int(SR * duration))
    for at, sound in events:
        i = int(at * SR)
        m = min(len(sound), len(x) - i)
        x[i:i + m] += sound[:m]
    return x


def drops(n, rate, lo, hi):
    """Many tiny water drops: decaying sine chirps rising in pitch, as bubbles do."""
    x = np.zeros(n)
    count = int(n / SR * rate)
    for _ in range(count):
        i = rng.integers(0, n - 4000)
        d = rng.uniform(0.01, 0.05)
        t = t_of(d)
        f0 = rng.uniform(lo, hi)
        chirp = np.sin(math.tau * np.cumsum(f0 * (1 + 2.5 * t / d)) / SR) * np.exp(-t / d * 4) * rng.uniform(0.2, 1)
        x[i:i + len(chirp)] += chirp
    return x


# Three knocks, the second firmest.
write("Door_Knock", place([knock(0.0, 0.8), knock(0.24, 1.0, 1.03), knock(0.47, 0.75, 0.98)], 1.0), 0.6)

# Hands scooping water, then a few drops falling back.
n = int(SR * 1.4)
t = np.arange(n) / SR
scoop = band(n, 300, 5000, -0.2) * np.exp(-((t - 0.25) / 0.12) ** 2) * 0.7 + drops(n, 60, 700, 2200) * np.exp(-((t - 0.45) / 0.35) ** 2)
write("Water_Scoop", scoop, 0.5)

# The fountain: continuous fall into the basin, loop-safe.
n = SR * 6
loop = band(n, 250, 6000, -0.35) * 0.55 + drops(n, 140, 500, 1800) * 0.5
write("Fountain_Loop", np.stack([loop, np.roll(loop, SR // 3)]), 0.45)

# Picking up and setting down: a soft clay or wood contact.
k = t_of(0.25)
take = band(len(k), 600, 4000) * np.exp(-k * 40) * 0.5 + np.sin(math.tau * 310 * k) * np.exp(-k * 30) * 0.3
write("Object_Take", take, 0.35)
put = np.sin(math.tau * 140 * k) * np.exp(-k * 28) + 0.5 * np.sin(math.tau * 420 * k) * np.exp(-k * 50) + band(len(k), 200, 2000) * np.exp(-k * 70) * 0.4
write("Object_Place", put, 0.45)

# A chair set down on its four feet, the second pair a little later.
feet = [knock(0.0, 0.7, 0.8), knock(0.06, 0.55, 0.86), knock(0.15, 0.5, 0.78), knock(0.19, 0.4, 0.84)]
scrape = band(int(SR * 0.6), 150, 1800) * np.exp(-((t_of(0.6) - 0.3) / 0.2) ** 2) * 0.25
write("Chair_Place", place(feet, 0.6) + scrape, 0.5)
# Light rain: a dense hiss of drops, darker under a roof (the same loop played quieter), loop-safe.
n = SR * 8
hiss = band(n, 900, 9000, -0.5) * 0.35 + drops(n, 420, 1400, 4200) * 0.25
write("Rain_Loop", np.stack([hiss, np.roll(hiss, SR // 2)]), 0.4)

# Fishing: the cast whistle and the float plopping, a splash when a fish bites, the reel's ratchet.
t = t_of(0.5)
whistle = band(len(t), 1500, 6000) * np.exp(-((t - 0.15) / 0.08) ** 2) * 0.4
write("Fishing_Cast", np.concatenate([whistle, drops(int(SR * 0.4), 30, 600, 1200)]), 0.45)
write("Fishing_Bite", drops(int(SR * 0.6), 90, 500, 1500) + band(int(SR * 0.6), 300, 3000) * np.exp(-t_of(0.6) * 12) * 0.4, 0.5)
ratchet = np.zeros(int(SR * 0.5))
for i in range(0, len(ratchet) - 400, int(SR * 0.025)):
    k = t_of(0.008)
    ratchet[i:i + len(k)] += np.sin(math.tau * 2800 * k) * np.exp(-k * 600)
write("Fishing_Reel", ratchet, 0.35)
write("Fishing_Catch", drops(int(SR * 1.0), 160, 400, 1800) + band(int(SR * 1.0), 200, 4000) * np.exp(-t_of(1.0) * 5) * 0.5, 0.55)
print("VILLAGE AUDIO done")
