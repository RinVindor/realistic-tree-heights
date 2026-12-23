# Realistic Tree Heights

> **Agents and new contributors:** start with the handoff kit in [`handoff/CONTEXT.md`](handoff/CONTEXT.md)
> (also linked from [`AGENTS.md`](AGENTS.md)). It covers how the repo is organised (ICM), first-session
> setup and the build loop. The rest of this README is for players.

A small server-side Vintage Story mod that grows trees to their real-life height, with 1 block = 1 m.
A typical English oak becomes about 25 m instead of 9 m, a coast redwood about 75 m instead of 30 m.
Trunks and crowns get closer to real widths too: big redwoods, kapoks and oaks grow trunks wider than
one block, and crowns that are too narrow for their species spread wider.

It also adds four species the game doesn't have: **sugi**, **hinoki**, **momi fir** and **giant sequoia** (below).

Works with Vintage Story **1.22.x** and **1.23** (built and checked against 1.22.7 and 1.23.0-pre4). Only the server (or single-player) needs it.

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
| `RealisticWidths` | `true` | Wider trunks and crowns (below). `false` changes heights only. |
| `RealisticShapes` | `true` | Grow trees that look wrong at real size in their real form (below): the willow and the English oak. `false` keeps vanilla shapes. |
| `CrownFactors` | vanilla table | Crown width factor per generator: branches grow that many times longer. `1.0` leaves the crown as it is. |
| `TrunkDiameters` | vanilla table | Real trunk diameter in metres of a typical tree. Trees with an entry get trunks wider than 1 block. `0` keeps the generator's own trunk. |
| `AddedTrees` | all `1.0` | How common each species the mod adds is, compared with the default. `2.0` is twice as likely, `0` never grows in new terrain. |
| `CrownSpacing` | `0.55` | Space out trees in new forest by crown size, to old-growth densities (below). Higher spaces trees more; `0`: off, trees are placed as the game does. |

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
| willow | 10-15 (weeping) | 7 | 12 (19) | 1.5, set by hand |

Set by hand: `dwarfbirch` and `sugarmaplesmall` stay as they are (shrubs; a smaller dwarf birch stops
placing any blocks), `deadacacia` 1.89 (as acacia), `deadkapok` 2.5 (the snag stays below the living canopy), `willow` 1.5 (see Shapes). Ferns and bamboo don't use
treegen files.

## Widths

With `RealisticWidths` on (the default), two more changes are made after the height change.

**Crowns.** Each branch's `widthLoss` is divided by the generator's crown factor, so branches grow that
much longer. Trunk height doesn't change. Calibrated so the median crown reaches a typical real crown
width, checked with the game's `TreeGen`:

| Generator | Real crown, m | Crown with heights only -> with widths, blocks | Crown factor | Blocks per tree |
| --- | --- | --- | --- | --- |
| englishoak | 15-25 (forest 10-15) | 9 -> 15 | 1.74 | 515 -> 1373 |
| norwaymaple | 10-15 | 5 -> 11 | 2.5 | 84 -> 383 |
| sugarmaple | 11-15 | 7 -> 12 | 1.58 | 144 -> 277 |
| walnut | 12-20 | 9 -> 15 | 1.5 | 286 -> 581 |
| kapok | 20-40 | 7 -> 19 | 2.63 | 180 -> 812 |
| purpleheart | 15-20 | 11 -> 14 | 1.31 | 321 -> 504 |
| willow | 10-15 | 7 -> 17 | 2.5, set by hand | 129 -> 603 |
| riverbirch | 12-18 | 7 -> 11 | 1.9 | 66 -> 185 |
| silverbirch | 8-12 | 7 -> 9 | 1.41 | 80 -> 140 |
| crimsonkingmaple | 8-12 | 7 -> 9 | 1.48 | 93 -> 158 |
| ebony | 8-12 | 9 -> 9 | 1.17 | 185 -> 230 |
| scotspine | 6-10 | 10 -> 7 | 0.77 | 111 -> 81 |

Conifers, acacia and the large kapoks are already about right and are left alone. Himalayan birch,
Japanese maple, the old English oak and the viney kapok get their width from leaning or forked trunks,
which shorter branches can't narrow, so they are left alone too. A wider kapok crown (real ones reach
40 m) would cost over ten times the blocks per tree, so kapok aims at the low end, 20 m.

**Trunks.** For generators listed in `TrunkDiameters`, extra trunk columns are added around the main
trunk, level by level: 2x2 from a real diameter of 1.6 m, a round 4-wide trunk from 2.8 m, a full 4x4
from 3.8 m and a round 6-wide base from 4.8 m. The trunk width at the base of a typical tree stands for
the configured diameter, and each level's columns only place logs while the trunk is still that wide.
So bigger trees of a kind get a wider base, small ones stay 1 block wide, and the trunk narrows with
height. A trunk that starts 2x2 stays 2x2 until it is halfway from its first branches to the top of
its logs, so it never narrows to one block below the crown, which looks odd in blocks. The wider levels
still step in by width, and no extra column rises above the main trunk's logs. The extra columns are
plain grown logs of the tree's wood, grow straight up, carry no branches, and end in logs, not leaves.

| Generator | Real trunk, m | Diameter setting, m | Trunk blocks at the base, median (largest) |
| --- | --- | --- | --- |
| redwoodpine | 3-5 (8.9) | 4.0 | 16 (24), was 4 |
| largekapok / largekapok2 | up to 3 above buttresses | 3.0 | 12, was 4 |
| oldenglishoak | 2-4 | 3.0 | 12, was 4 |
| kapok | up to 3 above buttresses | 2.0 | 4 (16), was 1 |
| baldcypress / baldcypressswamp | 1-2, flared base | 1.6 | 1 (4) |
| purpleheart | 1-1.5 | 1.4 | 1 (4) |
| willow | 1-2 | 1.3 | 1 (4) |
| englishoak | 1-1.5 | 1.2 | 1 (4) |
| fir | up to 1.5 (3.8) | 1.2 | 1 (4) |
| walnut | 0.6-1 (1.5) | 1.0 | 1 (4) |

Other trees keep 1-block trunks: a block is the smallest step, so birches and small maples can't get
thinner. To give a modded tree a thick trunk, add its generator code to `TrunkDiameters`.

## Shapes

With `RealisticShapes` on (the default), trees whose vanilla structure looks wrong once it is real size
get their branching changed. Making a tree taller only stretches the parts it already has, and for some
trees that gives a shape no real tree has.

**Willow** (1.23). The game's tree generator grows straight limbs that turn at a fixed rate, so it
can't make a weeping willow: stretched to real height, the vanilla willow became a tall bare pole with a
flat umbrella on top. With `RealisticShapes` the mod grows willows with its own generator
(`src/WillowGenerator.cs`), from the parts of a real weeping willow:

- a short trunk, a fifth to a quarter of the height, 2x2 from 15 m;
- three to six limbs that rise from the top of the trunk and arch outwards under a rounded, domed crown,
  plus a leader into the middle of the dome;
- hanging curtains of leaves from the outer part of the crown, longest at the edge, where they reach
  close to the ground, so the trunk stays visible underneath.

Typical willow: 15 m tall with a 16 m crown (real: 10-15 m, crown as wide or wider), about 600 blocks
and under 1 ms per tree. A `Generators` entry for `game:willow` other than the default scales its height, and a
`CrownFactors` entry other than the default scales its crown.
Logs, leaves and the branchy top leaves come from the willow's own treegen file, and the forest floor
under it is made as for other trees. If the game's willow can't be read (another mod replaced it), the
mod falls back to reshaping the game's own generator.

**English oak** (`englishoak`). The game's tree generator gives the oak a tall trunk with short, straight
side branches, so a scaled-up oak was a narrow column. A real open-grown English oak has a short trunk
that splits low into a few heavy, twisting limbs under a broad, lumpy crown about as wide as the tree is
tall. With `RealisticShapes` the mod grows oaks with its own generator (`src/OakGenerator.cs`):

- a short, slightly bent trunk, a fifth to a quarter of the height, 2x2 from 20 m, with a flared foot from 28 m;
- three to five main limbs from the top of the trunk that rise at 30-60 degrees and wander as they go,
  each forking into two or three smaller limbs, plus a leader into the top of the crown;
- one or two heavy low limbs off the trunk that reach out almost level;
- a crown of leaf clumps over a broad, flattened dome that reaches further on some sides than others,
  each clump joined to the nearest limb by branchy leaves. The underside stays open, so the limbs show.

Typical oak: 23 m tall with a 23 m crown (real: 20-30 m, open-grown crown 20-25 m), about 1200 blocks
(fewer than the stretched vanilla oak) and about 1 ms per tree. Height and crown follow the `game:englishoak`
`Generators` and `CrownFactors` entries in the same way as the willow. The old English oak
(`oldenglishoak`) keeps the game's generator.

## Added species

Four conifers, grown by the mod's own generator (`src/ConiferGenerator.cs`; sizes, shapes and climates in
`src/NewTrees.cs`). They appear in newly generated forest where the climate suits them. Heights are for 300
trees at worldgen sizes.

| Species | Height, median (largest), m | Real, m | Form | Grows in | Wood |
| --- | --- | --- | --- | --- | --- |
| Sugi, Japanese cedar (`sugi`) | 34 (51) | 30-50 | Straight trunk, narrow pointed cone of dense foliage | Mild, very wet, fertile ground | Redwood |
| Hinoki, Japanese cypress (`hinoki`) | 24 (36) | 20-35 | Slender trunk, narrow crown with a rounded top | Mild, wet, poorer and higher ground | Pine |
| Momi fir (`momifir`) | 33 (50) | 30-50 | Broad crown of level branches in tiers | Mild, fairly wet, mixed with broadleaved trees | Pine |
| Giant sequoia (`giantsequoia`) | 68 (92) | 76 mature, 94 record | Trunk up to 7 blocks thick on a flared foot, bare for a third or more, heavy limbs under a rounded top. A dense cone when young | Cool, moderately wet mountainsides; rare | Redwood |

- They use the wood and leaves of the closest tree in the game, so the mod stays server-side. That also means
  they drop that tree's seeds: a seed from a sugi or giant sequoia grows into the game's redwood, and one from a hinoki
  or momi fir into its Scots pine. Only `/wgen tree <code>` and new terrain grow the added species.
- `Generators` and `CrownFactors` have an entry for each (default `1.0`): `0.5` halves the height or crown.
- Chopping a giant sequoia brings down all its logs, up to about 2400 (each one wears the axe). About 1 in 3
  is over the axe's 2500-block limit, so some of its leaves stay and decay. The widest trunks leave a slanted stump.

## Spacing

Real trees in a closed forest stand about one crown width apart: crowns touch and interlock a little, but
branches shaded by a neighbour die back and crowded trees die off. The game places worldgen trees on about
70 random spots per 32x32 chunk with no check for neighbours, which in dense forest is roughly 680 trees
per hectare, 2 m apart. Small vanilla crowns hid that; at real size the crowns merge.

With `CrownSpacing` above 0, each worldgen tree gets a crown radius from its generator's measured crown
width and its size, and a random tolerance. It is left out if its trunk would stand closer to an earlier tree
than `CrownSpacing` x (0.5 to 1, by the tolerance) x the smaller tree's crown width. So two big trees keep
apart, a small tree can grow at the edge of a big one as suppressed trees do, and crowns still overlap
irregularly. Saplings, `/wgen tree` and shrubs are not affected, and only newly generated chunks change.

The default is set from old-growth forest data. A review of old-growth stands (Burrascano et al. 2013,
Forest Ecology and Management) gives medians in Europe of about 340 trees per hectare, of which about 75 are
large (50 cm or more across). In old-growth oak-beech forest (Petritan et al. 2014) the big canopy trees stand
at random, while smaller trees cluster in between. A dense temperate forest laid out the way the game does it
(`tools/EngineCheck`):

| CrownSpacing | Trees per ha | Big trees per ha (crown 12+ blocks) | Median distance to nearest tree | Big crowns merged | Clark-Evans (1 = random) |
| --- | --- | --- | --- | --- | --- |
| 0 (game) | 683 | 247 | 2.0 m | 100% | 0.99 |
| 0.4 | 419 | 113 | 3.0 m | 91% | 1.24 |
| 0.55 (default) | 336 | 79 | 3.2 m | 77% | 1.29 |
| 0.7 | 277 | 56 | 4.0 m | 54% | 1.32 |
| 1.0 | 197 | 34 | 5.0 m | 18% | 1.35 |

"Big crowns merged" counts big trees with another big tree closer than half their two crown radii. The
crown widths are open-grown sizes, so some of that is what real forest crowns do when they squeeze together.
0.4.1 spaced trees by the sum of both crowns (113 trees per ha), which was too sparse and too even.
Tree positions are kept in memory
for the chunks generated this session, so where new chunks meet chunks generated in an earlier session,
two trees can still end up close.

## Things to know

- Big trees reach past their chunk and need more blocks per tree, so world generation is somewhat slower.
- Default world height is 256 with sea level near 110. The tallest redwoods and kapoks can reach the top
  of the world on high ground; the game simply stops placing blocks there.
- Wider crowns place more leaves (see the widths tables), which adds to worldgen time. Turn
  `RealisticWidths` off, or lower single `CrownFactors`, if world generation gets too slow.
- Oaks and willows fall in one piece when you chop them, but the game's axe takes at most about 2500 blocks at a
  time. The biggest oaks (about 1 in 5) are larger, so some of their leaves stay and decay. Big trees also take
  longer to chop: about three times as long as in the unmodded game for a typical oak.
- A tree with more than one trunk column grows through solid blocks in its way instead of stopping, as
  vanilla redwoods already do. Thick trunks can cut into cliffs.
- Vanilla also spawns small oaks and kapoks from its shrub list. They use the same generators, so they
  scale too and read as young trees.
- Only trees built from `worldgen/treegen/*.json` are affected. Generators written as code (vanilla ferns
  and bamboo, or a mod's own C# generator) are left alone.

## Building

Agents: follow [`handoff/01_first-session/CONTEXT.md`](handoff/01_first-session/CONTEXT.md) and
[`handoff/02_build-loop/CONTEXT.md`](handoff/02_build-loop/CONTEXT.md) instead of this section.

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
- `calibrate_widths.py <treegen dir> <treengenproperties.json> [N]`: finds the crown factors for the real crown
  widths in the file, reports trunk widths, and prints the JSON for `widths.json`.
- `gen_defaults.py <treegen dir> tools/factors.json src/Defaults.cs tools/widths.json`: writes the built-in defaults.
- `EngineCheck/`: grows every vanilla tree with the game's real `TreeGen` code in an empty in-memory world,
  before and after the mod's scaling, and prints the heights, then crown and trunk widths. It also chops the
  mod's own trees with the game's axe code and fails if part of a tree stays standing. Takes seconds. Run
  `dotnet run -c Release -p:VintageStoryPath=<game folder> -- <game folder> [samples]`
  (needs `Lib/protobuf-net.dll` and `Mods/VSSurvivalMod.dll` from the game too).
- `patch.py`: applies another mod's JSON patches to copies of vanilla files, to simulate them.
