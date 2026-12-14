# Realistic Tree Heights

A small server-side Vintage Story mod that grows trees to their real-life height, with 1 block = 1 m.
A typical English oak becomes about 25 m instead of 9 m, a coast redwood about 75 m instead of 30 m.

Works with Vintage Story **1.22.x** and **1.23**. Only the server (or single-player) needs it.

## How it works

Vintage Story builds every tree from a generator file in `worldgen/treegen/*.json`. The trunk grows one
block at a time and loses `widthloss` of its width each step, so its height is roughly
`size * sizeMultiplier / widthloss`.

After the game loads its tree generators, the mod divides each trunk's `widthloss` by a height factor.
The trunk gets taller by that factor while branch lengths, and so the crown, stay close to vanilla.
(Raising `sizeMultiplier` instead would widen crowns as much as it raises height.) Generators whose trunk
uses a `widthlossCurve` below 1 get a larger `sizeMultiplier` instead, because a smaller `widthloss`
can make those trunks grow without end.

Because it works on the loaded generators rather than on vanilla files:

- **Trees from other mods are scaled too.** Any generator loaded from `worldgen/treegen/` gets the
  `UnknownGeneratorFactor` (2.5 by default), unless you give it its own factor. Shrub-sized generators
  (`sizeMultiplier` under 0.5) are left alone.
- **Other tree mods don't stack.** If another mod (for example Lakul's Enhanced Vanilla Trees) already
  changed a vanilla tree's `sizeMultiplier` or trunk `widthloss`, the factor is reduced so the tree still
  lands near real height. Turn this off with `CompensateForOtherTreeMods: false`.
- Saplings planted by players use the same generators, so they grow to the new heights too.
- Already generated chunks don't change. Explore new terrain or start a new world.

## Config

`VintagestoryData/ModConfig/realistictreeheights.json` is created on first start.

| Setting | Default | Meaning |
| --- | --- | --- |
| `Enabled` | `true` | Turn the mod off without removing it. |
| `GlobalMultiplier` | `1.0` | Multiplies every factor. `0.5` gives half of real height. |
| `UnknownGeneratorFactor` | `2.5` | Height factor for generators with no entry in `Generators`. |
| `UnknownMinSizeMultiplier` | `0.5` | Unknown generators with a smaller `sizeMultiplier` count as shrubs and are skipped. `0` scales all. |
| `CompensateForOtherTreeMods` | `true` | See above. |
| `LogChanges` | `true` | Write one line per scaled generator to `server-main.log`. |
| `Generators` | vanilla table | Height factor per generator, relative to vanilla. `1.0` leaves a tree unchanged. |

Generator keys are codes like `game:englishoak` or `somemod:sometree`; a key without a domain means `game:`.
To find a modded generator's code, look for `[RealisticTreeHeights] <code>: ...` lines in `server-main.log`.

Changes take effect on the next world load. Check a tree in game with `/wgen tree <name> <size>`.

## Default factors

Calibrated with `tools/calibrate.py` so that the median tree of each generator reaches the real typical
mature height, then checked with the game's own `TreeGen` code (`tools/EngineCheck`, 300 trees each,
open ground, Vintage Story 1.23.0-pre3 files, which are identical to 1.22.7). Heights are blocks above
ground. `tools/calibration.md` has the full numbers, including crown widths and blocks per tree.

| Generator | Real target, m | Vanilla median, m | New median (90th pct), m | Factor |
| --- | --- | --- | --- | --- |
| acacia | 12 | 7 | 12 (18) | 1.89 |
| baldcypress | 30 | 12 | 29 (36) | 2.3 |
| baldcypressswamp | 30 | 12 | 31 (38) | 2.41 |
| bristleconepine | 10 | 7 | 10 (14) | 1.4 |
| crimsonkingmaple | 13.5 | 9 | 14 (18) | 1.74 |
| deadacacia | - | 3 | 7 (10) | 1.89 |
| deadkapok | - | 13 | 30 (45) | 2.5 |
| deepforestlarch | 35 | 14 | 36 (55) | 2.51 |
| dwarfbirch | - | 2 | 2 (3) | 1.0 |
| ebony | 20 | 8 | 20 (30) | 2.28 |
| englishoak | 25 | 9 | 26 (38) | 2.7 |
| fir | 40 | 14 | 40 (58) | 2.86 |
| greenspirecypress | 25 | 7 | 25 (33) | 3.8 |
| himalayanbirch | 17.5 | 4 | 17 (26) | 4.31 |
| japanesemaple | 8 | 6 | 8 (15) | 1.48 |
| kapok | 50 | 10 | 53 (84) | 8.61 |
| larch | 35 | 11 | 33 (49) | 2.97 |
| largekapok | 65 | 28 | 64 (70) | 2.83 |
| largekapok2 | 65 | 35 | 65 (66) | 1.88 |
| mountainmaple | 5.5 | 7 | 6 (9) | 0.83 |
| mountainpine | 11.5 | 7 | 12 (18) | 1.48 |
| norwaymaple | 25 | 13 | 26 (38) | 1.89 |
| oldenglishoak | 30 | 21 | 30 (33) | 1.68 |
| oldkapok | 60 | 26 | 61 (91) | 3.38 |
| pricklymoses | 3.5 | 3 | 4 (6) | 1.23 |
| purpleheart | 40 | 17 | 40 (54) | 2.91 |
| redwoodpine | 75 | 30 | 76 (117) | 2.44 |
| riverbirch | 20 | 8 | 20 (29) | 2.33 |
| scotspine | 30 | 18 | 29 (46) | 1.63 |
| silverbirch | 20 | 10 | 20 (28) | 1.95 |
| sugarmaple | 25 | 9 | 25 (35) | 3.96 |
| sugarmaplesmall | - | 5 | 5 (7) | 1.0 |
| truemulga | 10 | 3 | 10 (15) | 3.96 |
| vineykapok | 25 | 5 | 25 (39) | 5.29 |
| walnut | 25 | 10 | 24 (36) | 2.26 |
| willow | 17.5 | 7 | 18 (25) | 2.48 |

Set by hand: `dwarfbirch` and `sugarmaplesmall` stay as they are (shrubs; a smaller dwarf birch stops
placing any blocks), `deadacacia` 1.89 (as acacia), `deadkapok` 2.5 (the snag stays below the living canopy). Ferns and bamboo don't use
treegen files.

## Things to know

- Big trees reach past their chunk and need more blocks per tree, so world generation is somewhat slower.
- Default world height is 256 with sea level near 110. The tallest redwoods and kapoks can reach the top
  of the world on high ground; the game simply stops placing blocks there.
- Trunks stay 1 block wide (redwood 2x2). Only height changes.
- Vanilla also spawns small oaks and kapoks from its shrub list. They use the same generators, so they
  scale too and read as young trees.
- Only trees built from `worldgen/treegen/*.json` are affected. Generators written as code (vanilla ferns
  and bamboo, or a mod's own C# generator) are left alone.

## Building

Needs the .NET 10 SDK and a Vintage Story install (for `VintagestoryAPI.dll`, `Mods/VSEssentials.dll`,
`Lib/0Harmony.dll`).

```
dotnet build -c Release -p:VintageStoryPath="C:\path\to\Vintagestory"
```

or set the `VINTAGE_STORY` environment variable. The mod zip is written to `bin/RealisticTreeHeights_<version>.zip`;
drop it in `VintagestoryData/Mods`.

## Tools

`tools/` holds the Python tree simulator used to pick the factors (`pip install json5`):

- `sim.py <treegen dir> <treengenproperties.json>`: port of the game's `TreeGen.growBranch`; prints median,
  90th percentile and max height per generator. `N=<samples>`, `ONLY=<gen1,gen2>`.
- `calibrate.py <treegen dir> <treengenproperties.json> [N]`: finds each generator's factor for its target
  height (targets are in the file) and prints the table and JSON.
- `gen_defaults.py <treegen dir> tools/factors.json src/Defaults.cs`: writes the built-in defaults.
- `EngineCheck/`: grows every vanilla tree with the game's real `TreeGen` code in an empty in-memory world,
  before and after the mod's scaling, and prints the heights. Takes seconds. Run
  `dotnet run -c Release -p:VintageStoryPath=<game folder> -- <game folder> [samples]`
  (needs `Lib/protobuf-net.dll` from the game too).
- `patch.py`: applies another mod's JSON patches to copies of vanilla files, to simulate them.
