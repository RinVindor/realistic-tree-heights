"""Makes the art and names for the added trees' own wood (src/AddedWood.cs): assets/game/{textures,shapes,lang}.

Everything is drawn here from scratch, in the layout the game's block shapes expect; nothing is copied from the
game's textures. Only the names need a game install, to know which name keys a wood has:

    python tools/gen_wood.py --vs PATH_1.22.7 --vs PATH_1.23.0-pre5      (names, textures and shapes)
    python tools/gen_wood.py                                             (textures and shapes only)

Needs numpy and Pillow.
"""
import argparse
import json
import re
from pathlib import Path

import numpy as np
from PIL import Image

OUT = Path(__file__).resolve().parent.parent / "assets" / "game"
N = 32

# kin: the game's wood whose name keys are followed, as in src/AddedWood.cs.
WOODS = {
    # Rhizophora mangle: red-brown heartwood, thin pale sapwood; smooth grey bark with level cracks showing red.
    "redmangrove": dict(
        name="Red mangrove", kin="ebony", seed=11,
        wood=[(74, 32, 24), (108, 50, 36), (134, 67, 47), (156, 84, 60), (182, 108, 80)],
        sap=(188, 150, 112), bark=[(62, 48, 42), (98, 86, 78), (126, 116, 106), (146, 138, 127), (170, 163, 150)],
        crack=(104, 52, 38), lichen=(168, 172, 148), bark_kind="cracked", banded=0.10,
        leaf=dict(length=6.8, width=2.8), propagule=[(66, 84, 34), (98, 120, 48), (128, 146, 66)], cap=(104, 62, 36)),
    # Avicennia germinans: dark olive-brown wood in clear bands; dark bark broken into small square scales.
    "blackmangrove": dict(
        name="Black mangrove", kin="ebony", seed=47,
        wood=[(48, 42, 28), (74, 66, 43), (96, 87, 58), (117, 107, 74), (142, 132, 96)],
        sap=(168, 156, 120), bark=[(26, 22, 19), (46, 40, 35), (64, 57, 50), (82, 74, 65), (104, 95, 84)],
        crack=(24, 19, 16), lichen=(112, 78, 46), bark_kind="scaly", banded=0.34,
        leaf=dict(length=6.2, width=2.2), propagule=[(92, 108, 62), (126, 142, 88), (158, 172, 118)], cap=(86, 76, 48)),
    # Cryptomeria japonica: pinkish-brown heartwood in clear bands; brown bark that peels in long strips; short curved
    # needles all round cord-like shoots; round cones with prickly scales.
    "sugi": dict(
        name="Sugi", kin="redwood", seed=83,
        wood=[(122, 66, 46), (158, 92, 64), (184, 116, 82), (204, 138, 100), (222, 162, 124)],
        sap=(226, 198, 156), bark=[(56, 35, 26), (86, 55, 40), (112, 75, 56), (136, 97, 75), (162, 122, 98)],
        crack=(42, 26, 20), bark_kind="fibrous", furrow=0.35, strips=9, banded=0.30,
        needles=dict(shoot=13, droop=0.9, needle=2.6, angle=0.7, twigs=2, twig=6),
        cone=[(74, 50, 32), (112, 78, 48), (150, 112, 70)], cone_size=(2.0, 2.0)),
    # Chamaecyparis obtusa: pale yellow-pink wood, fine and even; red-brown bark in wide strips; flat fans of tiny scales;
    # small round cones.
    "hinoki": dict(
        name="Hinoki", kin="redwood", seed=101,
        wood=[(176, 134, 92), (202, 162, 116), (218, 182, 138), (230, 198, 156), (240, 214, 178)],
        sap=(243, 226, 194), bark=[(60, 31, 24), (92, 48, 36), (120, 66, 50), (146, 88, 69), (174, 118, 97)],
        crack=(44, 22, 18), bark_kind="fibrous", furrow=0.22, strips=6, banded=0.16,
        needles=dict(shoot=11, droop=0.3, needle=1.0, angle=0.9, twigs=5, twig=5),
        cone=[(84, 52, 34), (124, 82, 54), (160, 116, 80)], cone_size=(1.6, 1.6)),
    # Abies firma: whitish wood without a dark heart; grey bark with resin blisters and shallow cracks; stiff needles in two
    # flat rows; upright, barrel-shaped cones.
    "momifir": dict(
        name="Momi fir", kin="redwood", seed=131, resin=True,
        wood=[(168, 146, 114), (192, 172, 140), (208, 190, 160), (220, 205, 178), (232, 220, 198)],
        sap=(236, 227, 207), bark=[(72, 66, 62), (100, 93, 87), (124, 116, 108), (146, 138, 130), (170, 162, 152)],
        crack=(58, 50, 46), lichen=(150, 156, 138), bark_kind="plates", banded=0.26,
        needles=dict(shoot=12, droop=0.15, needle=3.4, angle=1.2, twigs=0, twig=0),
        cone=[(92, 84, 44), (132, 120, 66), (168, 152, 94)], cone_size=(1.8, 3.6)),
    # Sequoiadendron giganteum: dark red wood; thick, spongy cinnamon bark in deep furrows; bunches of cords covered in
    # small pointed scales; egg-shaped woody cones.
    "giantsequoia": dict(
        name="Giant sequoia", kin="redwood", seed=163,
        wood=[(96, 42, 30), (126, 58, 42), (148, 74, 54), (168, 92, 70), (190, 116, 92)],
        sap=(214, 178, 138), bark=[(64, 28, 18), (102, 46, 28), (136, 66, 40), (162, 86, 56), (188, 112, 78)],
        crack=(40, 18, 12), bark_kind="fibrous", furrow=0.75, strips=5, banded=0.20,
        needles=dict(shoot=11, droop=-0.5, needle=1.4, angle=0.6, twigs=4, twig=7),
        cone=[(80, 54, 34), (118, 84, 52), (150, 114, 74)], cone_size=(2.3, 3.0)),
}


# --- building blocks -------------------------------------------------------------------------------------------

def noise(rng, n, cells):
    """Smooth 1D noise in -1..1 that repeats after n pixels."""
    p = rng.uniform(-1, 1, cells)
    x = np.arange(n) * cells / n
    i = x.astype(int)
    f = x - i
    f = f * f * (3 - 2 * f)
    return p[i % cells] * (1 - f) + p[(i + 1) % cells] * f


def grain(rng, banded):
    """Wood grain along x, -1..1: tone per row, streaks along the row, and a little speckle. Repeats both ways."""
    rows = 0.35 * noise(rng, N, 5) + 0.35 * noise(rng, N, 16) + rng.uniform(-0.18, 0.18, N)
    rows += banded * np.sin(np.arange(N) * 2 * np.pi * 6 / N + noise(rng, N, 4) * 2)
    g = np.tile(rows[:, None], (1, N))
    for y in range(N):
        g[y] += 0.22 * noise(rng, N, int(rng.integers(3, 8)))
    g += rng.normal(0, 0.07, (N, N))
    for _ in range(7):  # pores
        g[rng.integers(N), rng.integers(N)] -= 0.5
    return np.clip(g, -1, 1)


def paint(v, ramp):
    """Turns values -1..1 into colours along a five-colour ramp."""
    r = np.array(ramp, float)
    x = (np.clip(v, -1, 1) + 1) / 2 * (len(r) - 1)
    i = np.minimum(x.astype(int), len(r) - 2)
    return r[i] + (r[i + 1] - r[i]) * (x - i)[..., None]


def shade(a, x0, y0, x1, y1, k):
    """Multiplies the brightness of a rectangle (ends excluded)."""
    a[y0:y1, x0:x1] *= k


def seams(a, at, width=1):
    """Gaps between upright boards: a dark line with a lit edge to its right."""
    for x in at:
        shade(a, x, 0, x + width, N, 0.5)
        shade(a, x - 1, 0, x, N, 0.82)
        shade(a, x + width, 0, min(N, x + width + 1), N, 1.16)


def sunk(a, x0, y0, x1, y1, floor=0.8, edge=0.55, lit=1.15):
    """A panel set back into the wood: shadow along the top and left, light on the lower and right rim."""
    shade(a, x0, y0, x1, y1, floor)
    shade(a, x0, y0, x1, y0 + 1, edge / floor)
    shade(a, x0, y0 + 1, x0 + 1, y1, (edge + 0.15) / floor)
    shade(a, x0, y1, x1 + 1, y1 + 1, lit)
    shade(a, x1, y0, x1 + 1, y1, lit)


def rim(a, x0, y0, x1, y1, lit=1.18):
    """A thin raised moulding around a panel."""
    for r in ((x0, y0, x1, y0 + 1), (x0, y1 - 1, x1, y1), (x0, y0, x0 + 1, y1), (x1 - 1, y0, x1, y1)):
        shade(a, *r, lit)


def hole(a, *rects):
    """Adds transparency, cut out at the rectangles."""
    alpha = np.full((N, N, 1), 255.0)
    for x0, y0, x1, y1 in rects:
        alpha[y0:y1, x0:x1] = 0
    return np.concatenate([np.clip(a, 0, 255), alpha], axis=2)


def fibrous_bark(w, rng):
    """Bark in long upright strips that peel: fibres, dark furrows that wander sideways, and strips with a lit edge."""
    v = np.zeros((N, N))
    for x in range(N):
        v[:, x] = rng.uniform(-0.45, 0.45) + 0.35 * noise(rng, N, int(rng.integers(2, 5))) + rng.normal(0, 0.1, N)
    a = paint(v, w["bark"])
    for i in range(w["strips"]):
        base = (i + rng.uniform(0.2, 0.8)) * N / w["strips"]
        path = base + 1.5 * noise(rng, N, 3)
        depth = np.clip(0.55 + 0.6 * noise(rng, N, 4) + 0.5 * w["furrow"], 0, 1)
        for y in range(N):
            x = int(path[y]) % N
            k = depth[y] * (0.55 + 0.45 * w["furrow"])
            a[y, x] = (1 - k) * a[y, x] + k * np.array(w["crack"])
            if w["furrow"] > 0.5:  # a deep furrow has a shaded side
                a[y, (x - 1) % N] *= 1 - 0.45 * depth[y]
            a[y, (x + 1) % N] *= 1 + 0.18 * depth[y]
    for _ in range(int(14 * (1 - w["furrow"]))):  # ends of loose strips
        y, x, n = rng.integers(N), rng.integers(N), rng.integers(3, 8)
        for dy in range(n):
            a[(y + dy) % N, x] *= 1.22
        a[(y + n) % N, x] *= 0.55
    return a


def bark(w, rng):
    """Upright trunk bark, 32x32, repeats both ways."""
    if w["bark_kind"] == "fibrous":
        return fibrous_bark(w, rng)
    v = rng.normal(-0.05, 0.24, (N, N)) + 0.3 * noise(rng, N, 6)[None, :]
    a = paint(v, w["bark"])
    if w["bark_kind"] == "plates":
        for _ in range(9):  # shallow upright cracks
            x, y, n = rng.integers(N), rng.integers(N), rng.integers(7, 17)
            for dy in range(n):
                if rng.random() < 0.2:
                    x += rng.choice((-1, 1))
                a[(y + dy) % N, x % N] = np.array(w["crack"]) * rng.uniform(0.9, 1.3)
                a[(y + dy) % N, (x + 1) % N] *= 1.13
        for _ in range(16):  # resin blisters: short level bumps
            y, x = rng.integers(N, size=2)
            a[y, x] *= 1.2
            a[y, (x + 1) % N] *= 1.2
            a[(y + 1) % N, x] *= 0.78
            a[(y + 1) % N, (x + 1) % N] *= 0.78
        for _ in range(4):  # lichen
            y, x = rng.integers(N, size=2)
            for _ in range(12):
                dy, dx = rng.normal(0, 1.6, 2).round().astype(int)
                p = (y + dy) % N, (x + dx) % N
                a[p] = 0.55 * a[p] + 0.45 * np.array(w["lichen"])
    elif w["bark_kind"] == "scaly":
        # Small scales in staggered columns, split by dark cracks.
        for i, x in enumerate((0, 6, 11, 16, 22, 27)):
            off = rng.integers(0, 6)
            for y in range(N):
                a[y, (x + (1 if rng.random() < 0.2 else 0)) % N] = np.array(w["crack"]) * rng.uniform(0.9, 1.4)
            for y in range(off, N + off, 6):
                wid = 5 if i % 2 == 0 else 4
                yy = y + int(rng.integers(0, 2))
                for dx in range(wid + 1):
                    a[yy % N, (x + dx) % N] = np.array(w["crack"]) * rng.uniform(0.9, 1.5)
                    a[(yy + 1) % N, (x + dx) % N] *= 1.18
        for _ in range(10):  # orange-brown inner bark where scales fell off
            y, x = rng.integers(N, size=2)
            a[y, x] = a[(y + 1) % N, x] = w["lichen"]
    else:
        for _ in range(26):  # short level cracks and lenticels
            y, x, n = rng.integers(N), rng.integers(N), rng.integers(2, 7)
            for dx in range(n):
                a[y, (x + dx) % N] = np.array(w["crack"]) * rng.uniform(0.75, 1.1)
                a[(y + 1) % N, (x + dx) % N] *= 1.1
        for _ in range(5):  # lichen
            y, x = rng.integers(N, size=2)
            for _ in range(14):
                dy, dx = rng.normal(0, 1.7, 2).round().astype(int)
                p = (y + dy) % N, (x + dx) % N
                a[p] = 0.45 * a[p] + 0.55 * np.array(w["lichen"])
    return a


def end_grain(w, rng, size, radius, sapwood):
    """Growth rings of a cut log: heartwood, a pale sapwood ring, and whatever lies outside left as NaN."""
    c = (size - 1) / 2
    y, x = np.mgrid[0:size, 0:size].astype(float)
    ang = np.arctan2(y - c, x - c)
    wob = 0.6 * np.sin(ang * 3 + rng.uniform(0, 6)) + 0.4 * np.sin(ang * 5 + rng.uniform(0, 6))
    r = np.hypot(x - c, y - c) + wob * (size / 32)
    v = (0.3 + w["banded"]) * np.sin(r * (2.3 if size == 32 else 3)) + rng.normal(0, 0.14, (size, size)) - 0.15
    for _ in range(3):  # drying cracks
        d = np.angle(np.exp(1j * (ang - rng.uniform(-np.pi, np.pi))))
        v[(np.abs(d) * np.maximum(r, 1) < 0.5) & (r > radius * 0.55)] -= 0.5
    a = paint(v, w["wood"])
    if sapwood:
        ring = (r > radius - max(1.2, size * 0.055)) & (r <= radius)
        a[ring] = np.array(w["sap"]) * (1 + 0.1 * v[ring])[:, None]
        a[r > radius] = np.nan
    return a


def leaf_sprays(w, rng, size):
    """Grey leaves in rosettes at the twig ends, which the game tints; leathery and stiff rather than drooping."""
    img = np.zeros((size, size, 4))
    length, width = w["leaf"]["length"], w["leaf"]["width"]
    if size == 64:
        length, width = length * 0.8, width * 0.8
    step = 9 if size == 32 else 8.5
    cells = int(size // step)
    pts = [((i + 0.5 + (j % 2) * 0.5) * size / cells + rng.uniform(-1.5, 1.5), (j + 0.5) * size / cells + rng.uniform(-1.5, 1.5))
           for j in range(cells) for i in range(cells)]
    rng.shuffle(pts)
    yy, xx = np.mgrid[0:size, 0:size].astype(float)
    for cx, cy in pts:
        n = int(rng.integers(5, 7))
        start = rng.uniform(0, 2 * np.pi)
        for k in rng.permutation(n):
            t = start + k * 2 * np.pi / n + rng.uniform(-0.25, 0.25)
            tone = 132 - 34 * np.sin(t) + rng.uniform(-16, 16)  # leaves pointing up catch the light
            dx = (xx - cx + size / 2) % size - size / 2  # wraps round, so the texture repeats
            dy = (yy - cy + size / 2) % size - size / 2
            along = dx * np.cos(t) + dy * np.sin(t)
            across = -dx * np.sin(t) + dy * np.cos(t)
            u = along / length
            inside = (u > 0.05) & (u < 1) & (np.abs(across) < width / 2 * np.sqrt(np.clip(4 * u * (1 - u), 0, 1)) ** 0.8 + 0.12)
            g = np.full((size, size), tone) + rng.normal(0, 4, (size, size))
            g[np.abs(across) < 0.5] += 22  # midrib
            g[u < 0.3] -= 26
            img[inside] = np.stack([g, g, g, np.full_like(g, 255)], axis=2)[inside]
    return np.clip(img, 0, 255)


def needle_sprays(w, rng, size):
    """Grey conifer foliage, which the game tints: shoots with side twigs, and needles or scales along both."""
    img = np.zeros((size, size, 4))
    k = w["needles"]
    scale = 1.0 if size == 64 else 0.8

    def dot(x, y, tone):
        img[int(y) % size, int(x) % size] = (tone, tone, tone, 255)  # wraps round, so the texture repeats

    def twig(x, y, t, length, droop, tone, needle):
        """A twig from (x, y) at angle t. Gives its points and directions."""
        out = []
        for i in range(max(2, int(length))):
            if i % 2 == 0:  # needles with gaps between them
                n = max(1, int(round(needle * (1 - 0.4 * i / length))))
                for side in (-1, 1):
                    a = t + side * k["angle"]
                    lit = 34 if np.sin(a) < 0 else -30  # needles pointing up catch the light
                    for j in range(1, n + 1):
                        dot(x + j * np.cos(a), y + j * np.sin(a), np.clip(tone + lit + 7 * j + rng.uniform(-9, 9), 48, 228))
            out.append((x, y, t))
            x, y, t = x + np.cos(t), y + np.sin(t), t + droop / length
        for px, py, _ in out:
            dot(px, py, max(46, tone - 18 + rng.uniform(-8, 8)))
        return out

    cells = 7 if size == 64 else 4
    pts = [((i + (j % 2) * 0.5) * size / cells + rng.uniform(-2, 2), (j + 0.5) * size / cells + rng.uniform(-1.5, 1.5))
           for j in range(cells) for i in range(cells)]
    rng.shuffle(pts)
    for n, (x, y) in enumerate(pts):
        t, droop = rng.uniform(-0.6, 0.35), k["droop"]
        if n % 2:  # half of them point left
            t, droop = np.pi - t, -droop
        length = k["shoot"] * scale
        tone = rng.uniform(105, 165)
        stem = twig(x, y, t, length, droop, tone, k["needle"] * scale)
        for i in range(k["twigs"]):  # side twigs, longest at the foot
            px, py, pt = stem[min(len(stem) - 1, 1 + int(i * (len(stem) - 2) / k["twigs"]))]
            twig(px, py, pt + (0.9 if i % 2 else -0.9), k["twig"] * scale * (1 - 0.5 * i / k["twigs"]), droop * 0.6, tone, k["needle"] * scale * 0.7)
    return np.clip(img, 0, 255)


def rods(w, rng, lying, b, framed):
    """The panel of a rough-hewn fence: thin split rods, tied at two places; framed: with a strip of bark along two edges."""
    a = lying * 0.92
    for y in range(0, N, 3):
        a[y:y + 3] *= rng.uniform(0.85, 1.12)
        shade(a, 0, y, N, y + 1, 1.12)
        shade(a, 0, y + 2, N, min(N, y + 3), 0.58)
    for x in (6, 25 if not framed else 21):
        shade(a, x, 0, x + 1, N, 0.45), shade(a, x + 1, 0, x + 2, N, 0.72)
    if framed:
        a[28:] = np.rot90(b)[28:]
        a[:, 28:] = b[:, 28:]
        shade(a, 0, 27, 28, 28, 0.6), shade(a, 27, 0, 28, 28, 0.6)
    return a


# --- textures --------------------------------------------------------------------------------------------------

def textures(code, w):
    """All textures of one wood: path under assets/game/textures (without .png) -> array."""
    t = {}
    rng = lambda k: np.random.default_rng(w["seed"] * 1000 + k)
    lying = lambda k: paint(grain(rng(k), w["banded"]), w["wood"])       # grain along x
    upright = lambda k: lying(k).transpose(1, 0, 2).copy()               # grain along y
    W = "block/wood/"

    # Logs
    b = bark(w, rng(1))
    t[f"{W}bark/{code}"] = b
    t[f"{W}bark/{code}-h"] = np.rot90(b).copy()
    t[f"{W}debarked/{code}"] = lying(2)
    end = end_grain(w, rng(3), N, 14.6, True)
    t[f"{W}treetrunk/{code}"] = np.where(np.isnan(end), b * 0.72, end)
    t[f"{W}treetrunk/debarked/{code}"] = end_grain(w, rng(3), N, 99, False)
    quad = np.concatenate([np.concatenate([end_grain(w, rng(4 + i + 2 * j), 16, 5.6, True) for i in (0, 1)], 1) for j in (0, 1)])
    t[f"{W}treetrunk/quad/{code}"] = np.where(np.isnan(quad), b * 0.72, quad)
    for kind, r, outer in (("placed", 6.6, b * 0.8), ("debarked", 7.4, upright(2) * 0.62)):
        q = np.concatenate([np.concatenate([end_grain(w, rng(8 + i + 2 * j), 16, r, True) for i in (0, 1)], 1) for j in (0, 1)])
        q = np.where(np.isnan(q), outer, q)
        shade(q, 0, 0, N, 1, 0.6), shade(q, 0, 16, N, 17, 0.6), shade(q, 0, 0, 1, N, 0.6), shade(q, 16, 0, 17, N, 0.6)
        t[f"{W}bark/quad/ends/{kind}/{code}"] = q
    # Two thin logs side by side, rounded by shading.
    x = (np.arange(N) % 16 + 0.5) / 16 * 2 - 1
    round_ = (0.35 + 0.8 * np.sqrt(1 - 0.92 * x * x))[None, :, None]
    for n, suffix in enumerate(("", "1")):
        t[f"{W}bark/quad/placed/{code}{suffix}"] = np.roll(b, 9 * n, 0) * round_
        t[f"{W}bark/quad/debarked/{code}{suffix}"] = np.roll(upright(12), 9 * n, 0) * round_

    # Planks: three boards, the variants differ in where a board ends.
    for n, joint in enumerate((None, (0, 4), (1, 25), (2, 13)), 1):
        a = lying(20)
        edges = (0, 10, 21, N)
        for i in range(3):
            shade(a, 0, edges[i], N, edges[i + 1], (1.06, 0.93, 1.0)[i])
            shade(a, 0, edges[i], N, edges[i] + 1, 1.15)
            shade(a, 0, edges[i + 1] - 1, N, edges[i + 1], 0.58)
        if joint:
            i, x0 = joint
            shade(a, x0, edges[i], x0 + 1, edges[i + 1] - 1, 0.62)
            shade(a, x0 + 1, edges[i], x0 + 2, edges[i + 1] - 1, 1.12)
        t[f"{W}planks/{code}{n}"] = a

    # Paths: five narrow, worn boards; variants 3, 4, 7 and 8 have moss.
    for n in range(1, 9):
        r = rng(30 + n)
        a = paint(grain(rng(30 + (n - 1) % 4), w["banded"]) * 1.1 - 0.25, w["wood"])
        grey = a.mean(axis=2, keepdims=True)
        a = 0.55 * a + 0.45 * grey if n in (3, 4, 7, 8) else 0.35 * a + 0.55 * grey
        for y in (6, 13, 19, 26, 31):
            shade(a, 0, y, N, y + 1, 0.42)
            shade(a, 0, (y + 1) % N, N, (y + 1) % N + 1, 1.16)
        for _ in range(4):
            y, x0 = r.integers(N), r.integers(N - 5)
            shade(a, x0, y, x0 + 5, y + 1, 0.7)
        if n in (3, 4, 7, 8):
            for _ in range(6 if n < 5 else 10):
                y, x0 = r.integers(3, N - 3), r.integers(4, N - 4)
                for _ in range(16):
                    dy, dx = r.normal(0, 1.8, 2).round().astype(int)
                    a[(y + dy) % N, (x0 + dx) % N] = np.array((78, 92, 34)) * r.uniform(0.7, 1.25)
        t[f"{W}path/{code}{n}"] = a

    if w["kin"] == "redwood":  # the game has no such fence for its hardest woods
        t[f"{W}roughfence/{code}"] = rods(w, rng(38), lying(38), b, False)
        t[f"{W}roughfence/{code}2"] = rods(w, rng(38), lying(38), b, True)

    # Roof shingles
    def shingles(k, rows):
        r = rng(k)
        a = upright(k) * 0.82
        for i, y in enumerate(range(0, rows, 8)):
            shade(a, 0, y + 6, N, y + 8, 0.42)
            x0 = (3 if i % 2 else 0) + int(r.integers(0, 2))
            for x1 in range(x0, N + x0, 6):
                shade(a, x1 % N, y, x1 % N + 1, y + 8, 0.45)
                k1 = r.uniform(0.9, 1.25)
                for dx in range(1, 6):
                    p = (x1 + dx) % N
                    a[y:y + 6, p] *= k1
                    a[y + 5, p] *= 1.2
        return a
    t[f"{W}shingles/{code}-top"] = shingles(41, N)
    side = upright(42)
    side[:17] = shingles(43, N)[7:24]
    for y, k in ((3, 0.45), (4, 1.15), (5, 1.35), (6, 1.0), (7, 0.5), (8, 0.42), (16, 0.42)):
        side[y] = lying(42)[y] * k
    shade(side, 0, 17, 8, 27, 0.5)
    shade(side, 1, 18, 7, 26, 2.2)
    t[f"{W}shingles/{code}-side"] = side

    # Crates
    inside = upright(50)
    seams(inside, (2, 8, 15, 21, 28))
    t[f"{W}crate/{code}-inside"] = inside * 0.92
    a = upright(50)
    seams(a, (2, 8, 15, 21, 28))
    for r_, k in (((3, 4, 29, 5), 0.45), ((28, 5, 29, 28), 0.5), ((3, 5, 4, 28), 0.7), ((3, 27, 29, 28), 0.6)):
        shade(a, *r_, k)
    shade(a, 0, 0, N, 4, 1.08), shade(a, 0, 28, N, N, 1.05)
    t[f"{W}crate/{code}-sides"] = a

    # Doors
    a = upright(60)
    shade(a, 5, 4, 29, 28, 0.8), shade(a, 5, 4, 29, 6, 0.85), shade(a, 5, 26, 29, 28, 0.85), shade(a, 5, 4, 7, 28, 0.88), shade(a, 27, 4, 29, 28, 0.88)
    t[f"{W}door/sleek/{code}"] = a
    for part in ("bottom", "middle", "top"):
        a = upright(61)
        seams(a, (2, 8, 17, 25, 31))
        wide = upright(62)
        seams(wide, (15, 31))
        for d, kind in ((a, "narrow"), (wide, "wide")):
            if part == "bottom":
                shade(d, 0, N - 1, N, N, 0.6)
            if part == "top":
                shade(d, 0, 0, N, 1, 1.18)
            t[f"{W}door/{kind}/{code}-{part}"] = d
    for n, x0 in ((1, 4), (2, 2)):
        a = upright(63)
        beam = lying(64)
        a[0:5] = beam[0:5] * 1.05
        shade(a, 0, 4, N, 5, 0.6)
        a[15:18] = beam[15:18] * 1.12
        for px in (x0, x0 + 15):
            for y0, y1 in ((6, 15), (21, 31)):
                sunk(a, px, y0, px + 11, y1, floor=0.66, edge=0.42, lit=1.1)
        t[f"{W}door/2x2gate/{code}{n}"] = a

    # Cabinets, one block: plain sides and tops, doors with a gap for the shelf edge, glass doors with openings
    C = f"{W}cabinet/1block/"
    side = upright(70)
    shade(side, 0, 0, N, 1, 1.12), shade(side, 0, N - 1, N, N, 0.85)
    t[f"{C}wood/side/{code}"] = side
    top = upright(71)
    rim(top, 0, 0, N, N, 1.1)
    shade(top, 27, 0, 28, 26, 0.8)
    t[f"{C}wood/top/wood-top1/{code}"] = hole(top, (29, 0, 30, 26), (27, 25, 32, 26))
    top2 = upright(71)
    rim(top2, 0, 0, N, N, 1.1)
    shade(top2, 0, 3, 27, 4, 0.8), shade(top2, 23, 3, 24, N, 0.85)
    t[f"{C}wood/top/wood-top2/{code}"] = top2

    def cabinet_doors(k, y0):
        a = upright(k)
        a[0:y0 - 1] = lying(k)[0:y0 - 1]
        for x0, x1 in ((2, 14), (17, 29)):
            shade(a, x0, y0, x1, 29, 0.86)
            rim(a, x0, y0, x1, 29, 1.32)
        shade(a, 15, y0 - 1, 16, 30, 0.72)
        shade(a, 0, 30, N, 31, 0.8)
        return a
    t[f"{C}doors/solid/middle/{code}"] = cabinet_doors(72, 5)
    for part in ("top", "bottom"):
        t[f"{C}doors/solid/{part}/{code}"] = hole(cabinet_doors(72, 6), (0, 2, 29, 5))
    t[f"{C}doors/solid/topbottom/{code}"] = hole(cabinet_doors(72, 9), (0, 2, 29, 8))
    for part, y0, y1 in (("top", 8, 28), ("middle", 7, 29), ("topbottom", 10, 27)):
        a = upright(73)
        a[0:y0 - 1] = lying(73)[0:y0 - 1]
        a[y1 + 1:] = lying(73)[y1 + 1:]
        panes = [(2, y0, 12, y1), (17, y0, 27, y1)]
        for x0, _, x1, _ in panes:
            rim(a, x0 - 1, y0 - 1, x1 + 1, y1 + 1, 1.18)
            shade(a, x0 - 1, y0 - 1, x1 + 1, y0, 0.65)
        t[f"{C}doors/glassframed/{part}/{code}"] = hole(a, *panes)

    # Cabinets, two blocks
    C = f"{W}cabinet/2block/"
    t[f"{C}rough-{code}"] = upright(80)
    a = upright(81)
    a[0:4] = lying(81)[0:4] * 1.05
    shade(a, 0, 4, N, 5, 0.6)
    sunk(a, 2, 7, 12, 26), sunk(a, 17, 9, 27, 29)
    shade(a, 3, 28, 11, N, 1.1), shade(a, 14, 5, 15, N, 0.75)
    t[f"{C}doors-{code}-deco1"] = a
    a = upright(82)
    a[27:] = lying(82)[27:]
    shade(a, 0, 26, 22, 27, 0.55), shade(a, 0, 27, 23, 28, 1.2)
    shade(a, 5, 0, 18, 22, 0.78), shade(a, 4, 0, 5, 26, 0.6), shade(a, 17, 0, 18, 26, 0.6), shade(a, 5, 22, 17, 23, 1.2), shade(a, 22, 0, 23, 27, 1.18)
    t[f"{C}side-bottom-{code}-deco1"] = a
    a = upright(83)
    a[0:4] = lying(83)[0:4]
    shade(a, 0, 4, 22, 5, 0.55), shade(a, 5, 5, 18, 8, 1.08)
    shade(a, 4, 9, 18, 10, 0.5), shade(a, 5, 10, 18, N, 0.78), shade(a, 4, 5, 5, N, 0.6), shade(a, 18, 5, 19, N, 1.18), shade(a, 22, 0, 23, N, 1.15)
    t[f"{C}side-top-{code}-deco1"] = a

    # Leaves and the seed or seedling
    sprays = needle_sprays if "needles" in w else leaf_sprays
    t[f"block/plant/leaves/large/{code}1"] = sprays(w, rng(90), 64)
    t[f"block/plant/leaves/small/{code}1"] = sprays(w, rng(91), 32)
    r = rng(92)
    if "cone" in w:  # overlapping scales, each with a lit lip
        seed = np.zeros((16, 16, 3))
        for y in range(16):
            for x in range(16):
                at = (x + (y // 2 % 2)) % 2
                seed[y, x] = np.array(w["cone"][2 if at and y % 2 == 0 else 1 if at else 0]) * r.uniform(0.92, 1.1)
        t[f"item/resource/seeds/{code}"] = seed
        return t
    seed = np.zeros((16, 16, 3))
    seed[:] = w["propagule"][1]
    seed[:, :8] = paint(r.uniform(-0.7, 0.7, (16, 8)) + np.linspace(0.3, -0.5, 16)[:, None], w["propagule"])
    seed[:, 8:] = np.array(w["cap"]) * r.uniform(0.8, 1.2, (16, 8, 1))
    t[f"item/resource/seeds/{code}"] = seed
    return t


# --- shapes ---------------------------------------------------------------------------------------------------

def box(name, frm, to, tex, uv=(0, 0), origin=None, rot=None, wind=0, flat=None, tint=None, uv_scale=1.0):
    """One element of a shape. flat: only these faces are drawn. uv: top left corner in the texture.
    tint: the game's colour maps for climate and season."""
    size = [round(b - a, 3) for a, b in zip(frm, to)]
    faces = {}
    for face, (w, h) in dict(north=(0, 1), east=(2, 1), south=(0, 1), west=(2, 1), up=(0, 2), down=(0, 2)).items():
        f = {"texture": "#" + tex, "uv": [uv[0], uv[1], round(uv[0] + size[w] / uv_scale, 3), round(uv[1] + size[h] / uv_scale, 3)]}
        if wind:
            f["windMode"] = [wind] * 4
        if flat and face not in flat:
            f["enabled"] = False
        faces[face] = f
    e = {"name": name, "from": frm, "to": to, "rotationOrigin": origin or frm}
    if tint:
        climate, season = tint
        e.update(climateColorMap=climate, seasonColorMap=season, renderPass=1)
    if rot:
        e.update({f"rotation{k}": v for k, v in rot.items()})
    e["faces"] = faces
    return e


def shape(textures_, elements, size=16):
    return {"textureWidth": size, "textureHeight": size, "textures": textures_, "elements": elements}


def seedling(code, scale=1.0):
    """A sprouted propagule: a thin green stem with pairs of thick leaves; the red mangrove already has its first prop roots."""
    s = lambda v: round(v * scale, 3)
    c = 8.0
    def at(x, y, z):
        return [round(c + s(x), 3), s(y), round(c + s(z), 3)]
    parts = [box("stem", at(-0.4, 0, -0.4), at(0.4, 9, 0.4), "seed", (0, 0), wind=4, uv_scale=scale)]
    if code == "redmangrove":
        for i, tilt in enumerate(({"X": 36}, {"X": -18, "Z": 31}, {"X": -18, "Z": -31})):
            parts.append(box(f"root{i}", at(-0.25, 0, -0.25), at(0.25, 4.6, 0.25), "bark", (3 * i, 0), at(0, 4, 0), tilt, uv_scale=scale))
    for i, (y, a, length) in enumerate(((5, 15, 4.5), (6.5, 105, 4.5), (8, 60, 4), (9, 150, 3.5))):
        # A pair of crossing planes with leaves at each level.
        parts.append(box(f"leaves{i}", at(-length, y - 2, 0), at(length, y + 3, 0), "leaves", ((i * 3) % 7, (i * 4) % 8), at(0, y, 0), {"Y": a}, 7, ("north",), ("climatePlantTint", "seasonalFoliage"), scale))
    return parts


def conifer_seedling(scale=1.0):
    """A young conifer: a thin trunk in a cone of foliage, on three crossing planes."""
    s = lambda v: round(v * scale, 3)
    at = lambda x, y, z: [round(8 + s(x), 3), s(y), round(8 + s(z), 3)]
    parts = [box("stem", at(-0.4, 0, -0.4), at(0.4, 9, 0.4), "bark", (4, 0), wind=4, uv_scale=scale)]
    for i, (y, length) in enumerate(((1.5, 4), (4, 3.2), (6.5, 2.2), (9, 1.1))):
        for j in range(3):
            parts.append(box(f"leaves{i}{j}", at(-length, y, 0), at(length, y + 2.8, 0), "leaves", ((i * 3 + j * 2) % 8, (i * 4 + j) % 12), at(0, y, 0),
                             {"Y": 60 * j + 15 * i}, 7, ("north",), ("climateDarkerPlantTint", "seasonalNeedles"), scale))
    return parts


def cone(width, height):
    """A cone standing on its stalk, thickest below the middle."""
    parts = []
    for i, (lo, hi, k) in enumerate(((0, 0.18, 0.62), (0.18, 0.62, 1.0), (0.62, 0.85, 0.78), (0.85, 1.0, 0.42))):
        r_ = width * k / 2
        parts.append(box(f"scales{i}", [round(8 - r_, 3), round(height * lo, 3), round(8 - r_, 3)], [round(8 + r_, 3), round(height * hi, 3), round(8 + r_, 3)],
                         "seed", (i * 2, i * 3), uv_scale=0.4))
        if i == 1:  # rounds off the corners
            q = round(width * 0.38, 3)
            parts.append(box("round", [8 - q, round(height * 0.2, 3), 8 - q], [8 + q, round(height * 0.6, 3), 8 + q], "seed", (1, 8), [8, 0, 8], {"Y": 45}, uv_scale=0.4))
    return parts


def shapes(code):
    tex = {"bark": f"block/wood/bark/{code}", "seed": f"item/resource/seeds/{code}", "leaves": f"block/plant/leaves/large/{code}1"}
    if "cone" in WOODS[code]:
        del tex["seed"]
        s = {f"block/plant/sapling/plaintree/{code}": shape(tex, conifer_seedling())}
        s[f"block/plant/sapling/plaintree/potted/{code}-large"] = shape(tex, conifer_seedling(2.0))
        s[f"item/resource/seeds/{code}"] = shape({"seed": f"item/resource/seeds/{code}"}, cone(*WOODS[code]["cone_size"]))
        return s
    s = {f"block/plant/sapling/plaintree/{code}": shape(tex, seedling(code))}
    s[f"block/plant/sapling/plaintree/potted/{code}-large"] = shape(tex, seedling(code, 2.0))
    tex = {"seed": f"item/resource/seeds/{code}"}
    c = 8.0
    if code == "redmangrove":  # a long green spike with a brown cap
        parts = [box("cap", [c - 0.4, 0.0, c - 1.9], [c + 0.4, 0.8, c - 1.2], "seed", (8, 0)),
                 box("spike", [c - 0.3, 0.1, c - 1.2], [c + 0.3, 0.7, c + 1.0], "seed", (0, 0)),
                 box("tip", [c - 0.2, 0.2, c + 1.0], [c + 0.2, 0.6, c + 1.9], "seed", (3, 4))]
    else:  # a flat, bean-like pod
        parts = [box("pod", [c - 0.7, 0.0, c - 0.9], [c + 0.7, 0.6, c + 0.8], "seed", (0, 0)),
                 box("ridge", [c - 0.4, 0.6, c - 0.6], [c + 0.4, 0.8, c + 0.6], "seed", (3, 4)),
                 box("tip", [c - 0.3, 0.1, c + 0.8], [c + 0.3, 0.5, c + 1.3], "seed", (8, 0))]
    s[f"item/resource/seeds/{code}"] = shape(tex, parts, 16)
    return s


# --- names ----------------------------------------------------------------------------------------------------

def names(installs):
    """English names: the keys each kin has in the games' own language files, with the added woods' names in them."""
    out = {}

    def add(kin, woods, wanted):
        word = re.compile(rf"(?<![A-Za-z]){kin}(?![A-Za-z])")
        for key, value in lines:
            if not word.search(key) or "clothes" in key or "clutter" in key or "logsection" in key or not wanted(key):
                continue
            for code in woods:
                name = WOODS[code]["name"]
                v = value.replace(kin.capitalize(), name).replace(kin, name[0].lower() + name[1:])
                if "treeseed" in key and "propagule" in WOODS[code]:
                    v = v.replace("seed", "propagule")
                out[word.sub(code, key)] = v

    for vs in installs:
        text = (Path(vs) / "assets/game/lang/en.json").read_text(encoding="utf-8-sig")
        lines = re.findall(r'^\s*"([^"]+)"\s*:\s*"((?:[^"\\]|\\.)*)"', text, re.M)
        lines = [(k, json.loads(f'"{v}"')) for k, v in lines]
        for kin in dict.fromkeys(w["kin"] for w in WOODS.values()):
            add(kin, [c for c, w in WOODS.items() if w["kin"] == kin], lambda key: True)
        add("pine", [c for c, w in WOODS.items() if w.get("resin")], lambda key: "log-resin" in key)
    return dict(sorted(out.items(), key=lambda kv: kv[0]))


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--vs", action="append", default=[], help="game install to take name keys from; give it once per version")
    args = p.parse_args()
    count = 0
    for code, w in WOODS.items():
        for path, a in textures(code, w).items():
            f = OUT / "textures" / (path + ".png")
            f.parent.mkdir(parents=True, exist_ok=True)
            Image.fromarray(np.clip(np.nan_to_num(a), 0, 255).astype(np.uint8)).save(f)
            count += 1
        for path, s in shapes(code).items():
            f = OUT / "shapes" / (path + ".json")
            f.parent.mkdir(parents=True, exist_ok=True)
            f.write_text(json.dumps(s, indent="\t") + "\n", encoding="utf-8")
    print(f"{count} textures")
    if args.vs:
        n = names(args.vs)
        f = OUT / "lang" / "en.json"
        f.parent.mkdir(parents=True, exist_ok=True)
        f.write_text(json.dumps(n, indent="\t", ensure_ascii=False) + "\n", encoding="utf-8")
        print(f"{len(n)} names")


if __name__ == "__main__":
    main()
