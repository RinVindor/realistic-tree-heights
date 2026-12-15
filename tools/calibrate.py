"""Find the trunk-widthloss height factor that brings each vanilla generator's
median height to its real-world target (1 block = 1 m).

Usage: python calibrate.py <treegen dir> <treengenproperties.json> [N]
Prints a table and the JSON block used for the mod's default config.
Factors apply as: trunk widthloss /= factor (same rule as the mod).
"""
import sys, os, json, math, random, statistics
from multiprocessing import Pool
import json5
import sim

# Real typical mature height in metres (middle of the reference range).
TARGETS = {
    'silverbirch': 20, 'riverbirch': 20, 'himalayanbirch': 17.5, 
    'englishoak': 25, 'oldenglishoak': 30, 'walnut': 25,
    'sugarmaple': 25, 'norwaymaple': 25, 'crimsonkingmaple': 13.5,
    'japanesemaple': 8, 'mountainmaple': 5.5,
    'scotspine': 30, 'fir': 40, 'mountainpine': 11.5, 'bristleconepine': 10,
    'larch': 35, 'deepforestlarch': 35, 'redwoodpine': 75,
    'greenspirecypress': 25, 'baldcypress': 30, 'baldcypressswamp': 30,
    'acacia': 12, 'pricklymoses': 3.5, 'truemulga': 10,
    'purpleheart': 40, 'ebony': 20,
    'kapok': 50, 'vineykapok': 25, 'largekapok': 65, 'largekapok2': 65, 'oldkapok': 60,
}
# Set by hand in factors.json, not calibrated: willow 1.5. Its shape is changed by src/Shapes.cs (short
# trunk, domed weeping crown), which sim.py doesn't model; checked with tools/EngineCheck instead.
# Which treengenproperties entry describes the "typical" tree (index among entries for that generator).
ENTRY = {'oldenglishoak': 1}

def size_range(props, g):
    entries = [v for k in ('treegens', 'shrubgens') for v in props[k] if v['generator'] == g]
    if not entries: return 0.2, 1.0, 0.5
    v = entries[min(ENTRY.get(g, 0), len(entries) - 1)]
    return v.get('minsize', 0.2), v.get('maxsize', 1.0), v.get('suitabilitysizebonus', 0.5)

def stats(path, rng, f, n):
    cfg = sim.load(path, f); r = random.Random(1); mn, mx, bon = rng
    hs, cs, bs = [], [], []
    for _ in range(n):
        h, _, c = sim.grow(cfg, mn + r.random() * (mx - mn) + bon * r.random() ** 2, r)
        hs.append(h); cs.append(c); bs.append(sim.grow.blocks)
    hs.sort()
    return hs[len(hs) // 2], hs[int(len(hs) * .9)], max(hs), statistics.median(cs), statistics.median(bs)

def median(path, rng, f, n):
    return stats(path, rng, f, n)[:2]

def calibrate(args):
    g, path, rng, n = args
    target = TARGETS[g]
    lo, hi = math.log(0.1), math.log(12.0)
    for _ in range(9):
        mid = (lo + hi) / 2
        m, _ = median(path, rng, math.exp(mid), n)
        if m < target: lo = mid
        else: hi = mid
    f = round(math.exp((lo + hi) / 2), 2)
    v = stats(path, rng, 1.0, n); s = stats(path, rng, f, n)
    return g, target, f, v, s

if __name__ == '__main__':
    tg, props_path = sys.argv[1], sys.argv[2]
    n = int(sys.argv[3]) if len(sys.argv) > 3 else 200
    props = sim.lc(json5.load(open(props_path)))
    jobs = [(g, os.path.join(tg, g + '.json'), size_range(props, g), n)
            for g in TARGETS if (not os.environ.get('ONLY') or g in os.environ['ONLY'].split(',')) and os.path.exists(os.path.join(tg, g + '.json'))]
    with Pool() as p:
        res = sorted(p.map(calibrate, jobs))
    print('| Generator | Target m | Factor | Vanilla median / p90 / max | New median / p90 / max | Crown width vanilla -> new | Blocks vanilla -> new |')
    print('| --- | --- | --- | --- | --- | --- | --- |')
    for g, t, f, v, s in res:
        print(f'| {g} | {t} | {f} | {v[0]} / {v[1]} / {v[2]} | {s[0]} / {s[1]} / {s[2]} | {v[3]:.0f} -> {s[3]:.0f} | {v[4]:.0f} -> {s[4]:.0f} |')
    print(json.dumps({g: f for g, t, f, v, s in res}, indent=2))
