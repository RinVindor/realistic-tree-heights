#!/usr/bin/env python3
"""Writes the slim branch blocks: assets/realistictreeheights/blocktypes/treebranch.json and its shapes.

A branch block draws one straight piece of wood from the middle of its own block to the middle of the block it grows
from (its parent), which can be any of the 26 neighbours. src/TreeBranch.cs has the same sizes and directions, and
works out what is solid. Another wood needs only a name in WOODS.

Usage: python3 tools/gen_branches.py
"""
import json, math
from pathlib import Path

# Names shown in the game. The blocks themselves are made for every wood in the game's list, which src/AddedWood.cs adds to.
WOODS = {"oak": "Oak", "birch": "Birch", "maple": "Maple", "pine": "Pine", "acacia": "Acacia", "kapok": "Kapok", "baldcypress": "Bald cypress",
         "larch": "Larch", "redwood": "Redwood", "ebony": "Ebony", "walnut": "Walnut", "purpleheart": "Purpleheart", "willow": "Willow",
         "redmangrove": "Red mangrove", "blackmangrove": "Black mangrove",
         "sugi": "Sugi", "hinoki": "Hinoki", "momifir": "Momi fir", "giantsequoia": "Giant sequoia"}
SIZES = [12, 10, 8, 6, 4]  # sixteenths of a block
OUT = Path(__file__).resolve().parent.parent / "assets/realistictreeheights"

# Shape name: (length in sixteenths, pitch, yaw). The piece points east, is tilted up by pitch, then turned by yaw.
FORMS = {
    "flat": (16, 0, 0), "flatdiagonal": (16 * math.sqrt(2), 0, 45),
    "up": (16, 90, 0), "down": (16, -90, 0),
    "rise": (16 * math.sqrt(2), 45, 0), "fall": (16 * math.sqrt(2), -45, 0),
    "risediagonal": (16 * math.sqrt(3), math.degrees(math.atan(1 / math.sqrt(2))), 45),
    "falldiagonal": (16 * math.sqrt(3), -math.degrees(math.atan(1 / math.sqrt(2))), 45),
}
TURNS = {"e": 0, "n": 90, "w": 180, "s": 270, "ne": 0, "nw": 90, "sw": 180, "se": 270}


def shape(size, form):
    length, pitch, yaw = FORMS[form]
    lo, hi, over = 8 - size / 2, 8 + size / 2, size * 0.21  # over: the ends reach into the next piece, so bends have no gap
    elements = []
    for i in range(2):  # two halves, as a texture is one block long
        x1 = 8 + length / 2 * i - (over if i == 0 else 0)
        x2 = 8 + length / 2 * (i + 1) + (over if i == 1 else 0)
        end = min(16, x2 - x1)
        def bark(u): return {"texture": "#bark", "uv": [u, 0, u + size, round(end, 3)], "rotation": 90}
        faces = {"north": bark(0), "south": bark(2), "up": bark(4 if size <= 12 else 0), "down": bark(1),
                 "west": {"texture": "#end", "uv": [lo, lo, hi, hi], "enabled": i == 0},
                 "east": {"texture": "#end", "uv": [lo, lo, hi, hi], "enabled": False}}
        elements.append({"name": f"branch{i + 1}", "from": [round(x1, 3), lo, lo], "to": [round(x2, 3), hi, hi],
                         "rotationOrigin": [8, 8, 8], "rotationY": yaw, "rotationZ": round(pitch, 4), "faces": faces})
    return {"textureWidth": 16, "textureHeight": 16,
            "textures": {"bark": "game:block/wood/bark/oak", "end": "game:block/wood/treetrunk/oak"}, "elements": elements}


def directions():
    """Variant name to (form, turn). Names join up/down, north/south, east/west: 'une' is up, north and east."""
    d = {"u": ("up", 0), "d": ("down", 0)}
    for turn, y in TURNS.items():
        diagonal = "diagonal" if len(turn) == 2 else ""
        for prefix, form in (("", "flat"), ("u", "rise"), ("d", "fall")):
            d[prefix + turn] = (form + diagonal, y)
    return d


# Chance of a seed per thin branch: the same as the game's branchy leaves (blocktypes/plant/leaves/branchy.json in 1.23.0-pre5),
# which the slim branches replace. The added conifers have the chance of their SeedKin in src/AddedWood.cs; mangroves and
# other mods' woods get the game's general value.
SEEDS = {"*-pine-*": 0.12, "*-acacia-*": 0.12, "*-larch-*": 0.025, "*-crimsonkingmaple-*": 0.0325, "*-redwood-*": 0.004,
         "*-ebony-*": 0.01, "*-purpleheart-*": 0.01, "*-willow-*": 0.004,
         "*-sugi-*": 0.025, "*-hinoki-*": 0.025, "*-momifir-*": 0.025, "*-giantsequoia-*": 0.004, "*": 0.05}


def block():
    dirs = directions()
    thick = {f"*-{s}-*": True for s in SIZES if s >= 8}
    return {
        "code": "treebranch",
        "class": "RealisticTreeHeights.TreeBranch",
        "behaviors": [{"name": "PushEventOnBlockBroken", "properties": {"eventName": "testForDecay"}}],
        "variantgroups": [
            {"code": "wood", "loadFromProperties": "game:block/wood"},
            {"code": "size", "states": [str(s) for s in SIZES]},
            {"code": "parent", "states": list(dirs)},
        ],
        "attributes": {
            "handbook": {"exclude": True},
            "asphyxiating": False,
            # The axe goes from thick to thin and never back, so it can't cross into the next tree's trunk.
            # Grown logs have 3 (pine, larch, redwood, kapok, bald cypress) to 6, so no branch may have more than 3.
            "treeFellingGroupCode": "{wood}",
            "treeFellingGroupSpreadIndexByType": {**{k: 3 for k in thick}, "*-6-*": 2, "*": 1},
            "preventsDecay": True,
        },
        "shapeByType": {f"*-{name}": {"base": f"realistictreeheights:block/treebranch/{form}-{{size}}", **({"rotateY": turn} if turn else {})}
                        for name, (form, turn) in dirs.items()},
        "textures": {"bark": {"base": "game:block/wood/bark/{wood}"}, "end": {"base": "game:block/wood/treetrunk/{wood}"}},
        "drawtype": "JSON",
        "renderpass": "Opaque",
        "faceCullMode": "NeverCull",
        # Thin branches count as leaves: other trees' trunks may grow through them, they cost the axe no
        # durability and, as with leaves, a felled tree doesn't drop something for each of them.
        "blockmaterialByType": {**{k: "Wood" for k in thick}, "*": "Leaves"},
        "sideopaque": {"all": False}, "sidesolid": {"all": False}, "sideao": {"all": False}, "emitsideao": {"all": False},
        "replaceableByType": {**{k: 500 for k in thick}, "*": 700},
        "resistanceByType": {"*-12-*": 3, "*-10-*": 3, "*-8-*": 2, "*": 1},
        "lightAbsorption": 0,
        "dropsByType": {
            "*-12-*": [{"type": "item", "code": "game:firewood", "quantity": {"avg": 2, "var": 0}}],
            "*-10-*": [{"type": "item", "code": "game:firewood", "quantity": {"avg": 2, "var": 0}}],
            "*-8-*": [{"type": "item", "code": "game:firewood", "quantity": {"avg": 1, "var": 0}}],
            "*": [{"type": "item", "code": "game:treeseed-{wood}", "quantityByType": {k: {"avg": v, "var": 0} for k, v in SEEDS.items()}},
                  {"type": "item", "code": "game:stick", "quantity": {"avg": 1, "var": 0}}],
        },
        "sounds": {"place": "game:block/planks", "walk": "game:walk/wood", "hit": "game:block/planks", "break": "game:block/planks",
                   "byTool": {"Axe": {"hit": "game:block/chop", "break": "game:block/planks"}}},
        "combustibleProps": {"burnTemperature": 700, "burnDuration": 20},
        "materialDensity": 600,
    }


def write(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent="\t") + "\n")


write(OUT / "blocktypes/treebranch.json", block())
for s in SIZES:
    for f in FORMS:
        write(OUT / f"shapes/block/treebranch/{f}-{s}.json", shape(s, f))
write(OUT / "lang/en.json", {f"block-treebranch-{w}-*": f"{name} branch" for w, name in WOODS.items()})
