"""Calibrate the width settings: crown factors (branch widthLoss /= factor) so each generator's median
crown reaches its real-world width, with the mod's height factors applied, and report trunk widths
from the trunk diameters. 1 block = 1 m.

Usage: python calibrate_widths.py <treegen dir> <treengenproperties.json> [N]
Prints a table and the JSON for widths.json.
"""
import sys, os, json, math, random, statistics
from multiprocessing import Pool
import json5
import sim
from calibrate import size_range

HERE = os.path.dirname(os.path.abspath(__file__))
HEIGHT = json.load(open(os.path.join(HERE, 'factors.json')))

# Real crown width (m, edge to edge) of a typical mature tree, middle of the reference range,
# leaning to forest-grown trees since worldgen places them in forests.
CROWN = {
    'silverbirch': 10, 'riverbirch': 14, 'englishoak': 16, 'walnut': 15,
    'sugarmaple': 13, 'norwaymaple': 12, 'crimsonkingmaple': 10,
    'scotspine': 8, 'purpleheart': 16, 'ebony': 10,
    'kapok': 20,  # low end of 20-40 m: a wider kapok crown costs 10+ times the blocks
}
# willow: crown 2.5 set by hand in widths.json (its shape comes from src/Shapes.cs, which sim.py doesn't model).
# Not set on purpose: himalayanbirch, japanesemaple, oldenglishoak and vineykapok get their extra width
# from leaning or forked trunks, not branch length, so shorter branches can't narrow them (they only
# strip leaves). largekapok / largekapok2 are already 24-25 m wide, inside the real range.
# Real trunk diameter (m) at breast height of a typical (median-size) tree. Trees without an entry keep
# a 1-block trunk. Larger trees of a generator get a wider base, smaller ones stay 1 block.
TRUNK = {
    'redwoodpine': 4.0, 'largekapok': 3.0, 'largekapok2': 3.0, 'oldenglishoak': 3.0,
    'kapok': 2.0, 'baldcypress': 1.6, 'baldcypressswamp': 1.6, 'purpleheart': 1.4,
    'willow': 1.3, 'englishoak': 1.2, 'fir': 1.2, 'walnut': 1.0,
}

def typical_size(rng, n=2001):
    mn, mx, bon = rng; r = random.Random(7)
    xs = sorted(mn + r.random() * (mx - mn) + bon * r.random() ** 2 for _ in range(n))
    return round(xs[n // 2], 3)

def stats(path, rng, h, c, d, ts, n):
    cfg = sim.load(path, h, c, d, ts); r = random.Random(1); mn, mx, bon = rng
    cs, bs, hs, base = [], [], [], []
    for _ in range(n):
        hh, _, cc = sim.grow(cfg, mn + r.random() * (mx - mn) + bon * r.random() ** 2, r)
        hs.append(hh); cs.append(cc); bs.append(sim.grow.blocks); base.append(sim.grow.base)
    base.sort()
    return statistics.median(hs), statistics.median(cs), statistics.median(bs), base[len(base) // 2], base[-1]

def calibrate(args):
    g, path, rng, n = args
    h = HEIGHT.get(g, 1.0); ts = typical_size(rng); d = TRUNK.get(g, 0.0)
    f = 1.0
    if g in CROWN:
        lo, hi = math.log(0.25), math.log(6.0)
        for _ in range(8):
            mid = (lo + hi) / 2
            if stats(path, rng, h, math.exp(mid), 0.0, ts, n)[1] < CROWN[g]: lo = mid
            else: hi = mid
        f = round(math.exp((lo + hi) / 2), 2)
    return g, ts, f, d, stats(path, rng, h, 1.0, 0.0, ts, n), stats(path, rng, h, f, d, ts, n)

if __name__ == '__main__':
    tg, props_path = sys.argv[1], sys.argv[2]
    n = int(sys.argv[3]) if len(sys.argv) > 3 else 150
    props = sim.lc(json5.load(open(props_path)))
    only = os.environ.get('ONLY', '').split(',') if os.environ.get('ONLY') else None
    names = sorted(set(CROWN) | set(TRUNK) | set(HEIGHT))
    jobs = [(g, os.path.join(tg, g + '.json'), size_range(props, g), n) for g in names
            if (not only or g in only) and os.path.exists(os.path.join(tg, g + '.json'))]
    with Pool() as p:
        res = p.map(calibrate, jobs)
    print('| Generator | Crown target m | Crown factor | Crown with heights only -> with widths, m | Trunk diameter m | Trunk blocks at the base, median (max) | Blocks per tree |')
    print('| --- | --- | --- | --- | --- | --- | --- |')
    for g, ts, f, d, a, b in res:
        print(f"| {g} | {CROWN.get(g, '-')} | {f} | {a[1]:.0f} -> {b[1]:.0f} | {d or '-'} | {a[3]} -> {b[3]} ({b[4]}) | {a[2]:.0f} -> {b[2]:.0f} |")
    out = {'crown': {g: f for g, ts, f, d, a, b in res if f != 1.0},
           'trunk': {g: d for g, ts, f, d, a, b in res if d},
           'typicalSize': {g: ts for g, ts, f, d, a, b in res}}
    print(json.dumps(out, indent=2))
