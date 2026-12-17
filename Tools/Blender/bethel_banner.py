# Béthel banner texture (3.1A): gold gate, star and braid on the CC0 rough linen, on the Quaternius banner UV island.
# blender -b --factory-startup -P Tools/Blender/bethel_banner.py -- <rough_linen_diff.jpg> <Content/Textures/World/T_BethelBanner.png>
import bpy, numpy as np, sys
linen_path, out = sys.argv[-2], sys.argv[-1]
N = 1024
img = bpy.data.images.load(linen_path)
w, h = img.size
lin = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)[:, :, :3]
lum = lin.mean(axis=2)
# Tile the weave three times across the texture (same density as the old _BaseMap scale of 3).
ys = (np.arange(N) * 3 * h // N) % h; xs = (np.arange(N) * 3 * w // N) % w
weave = lum[np.ix_(ys, xs)]
weave = 0.82 + 0.36 * (weave - weave.mean()) / (weave.std() * 3 + 1e-6)
indigo = np.array([0.105, 0.150, 0.300])  # linear-ish deep indigo
gold = np.array([0.62, 0.45, 0.16]); dark_gold = np.array([0.30, 0.20, 0.07])
tex = indigo[None, None, :] * weave[:, :, None]

# Banner region in UV (Quaternius cloth): u 0.018..0.227, v 0.62..0.997; metric canvas 0.81 m x 2.25 m.
u0, u1, v0, v1 = 0.018, 0.227, 0.62, 0.997
W, H = 810, 2250  # 1 px = 1 mm, y down from the top (z = 0.7)
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
mask_gold = np.zeros((H, W), bool); mask_dark = np.zeros((H, W), bool)
def rect(x0, y0, x1, y1, m): m |= (xx >= x0) & (xx <= x1) & (yy >= y0) & (yy <= y1)
# Hem and border: a gold braid 28 mm wide, 34 mm in from the edges, down to where the point begins (y 1930).
for m in (mask_gold,):
    rect(34, 340, 62, 1900, m); rect(W - 62, 340, W - 34, 1900, m); rect(34, 340, W - 34, 368, m)
    # Point: two diagonal braids meeting at the bottom tip.
    tipy = 2210
    for side in (-1, 1):
        x0 = 48 if side < 0 else W - 48
        t = np.clip((yy - 1900) / (tipy - 1900), 0, 1)
        cx = x0 + (W / 2 - x0) * t
        m |= (np.abs(xx - cx) < 16) & (yy >= 1900) & (yy <= tipy)
# The gate of Béthel: two crenellated towers and an arched gateway with its portcullis.
cx, base, top = W / 2, 1480, 760
tw = 120
for side in (-1, 1):
    x0 = cx + side * 150 - tw / 2
    rect(x0, top + 90, x0 + tw, base, mask_gold)
    for k in range(3):
        rect(x0 + k * 46, top + 30, x0 + k * 46 + 28, top + 90, mask_gold)
    rect(x0 + 45, top + 200, x0 + 75, top + 290, mask_dark)  # arrow slit
rect(cx - 110, top + 260, cx + 110, base, mask_gold)  # curtain wall
for k in range(5):
    rect(cx - 110 + k * 46, top + 210, cx - 110 + k * 46 + 28, top + 260, mask_gold)
arch = ((xx - cx) ** 2 / 85 ** 2 + (yy - (base - 300)) ** 2 / 110 ** 2 <= 1) & (yy <= base - 300)
door = arch | ((np.abs(xx - cx) <= 85) & (yy >= base - 300) & (yy <= base))
mask_dark |= door
grid = door & (((xx - cx + 85) % 34 < 7) | ((yy - (base - 410)) % 40 < 7))
rect(cx - 230, base, cx + 230, base + 30, mask_gold)  # ground line
# A star of guidance above the gate.
sy = 560
star = np.zeros((H, W), bool)
for a in range(4):
    ang = a * np.pi / 4
    d = np.abs((xx - cx) * np.sin(ang) - (yy - sy) * np.cos(ang)); r = np.hypot(xx - cx, yy - sy)
    star |= (d < np.maximum(0, 18 - r * 0.2)) & (r < 90)
mask_gold |= star
canvas = np.zeros((H, W, 3), np.float32); have = np.zeros((H, W), np.float32)
canvas[mask_gold] = gold; have[mask_gold] = 1
canvas[mask_dark] = dark_gold * 0.5; have[mask_dark] = 1
canvas[grid] = gold * 0.8
# Resample to the UV region and paste (the texture's v axis is bottom-up).
px0, px1 = int(u0 * N), int(u1 * N); py0, py1 = int(v0 * N), int(v1 * N)
rw, rh = px1 - px0, py1 - py0
sx = (np.arange(rw) * W / rw).astype(int); sy_ = ((rh - 1 - np.arange(rh)) * H / rh).astype(int)
reg_c = canvas[np.ix_(sy_, sx)]; reg_h = have[np.ix_(sy_, sx)]
sub = tex[py0:py1, px0:px1]
wv = weave[py0:py1, px0:px1][:, :, None]
tex[py0:py1, px0:px1] = sub * (1 - reg_h[:, :, None]) + reg_c * (0.85 + 0.25 * (wv - 0.82)) * reg_h[:, :, None]
outimg = bpy.data.images.new("banner", N, N)
px = np.concatenate([np.clip(tex, 0, 1), np.ones((N, N, 1), np.float32)], axis=2)
outimg.pixels[:] = px.ravel()
outimg.filepath_raw = out; outimg.file_format = 'PNG'; outimg.save()
print("SAVED", out)
