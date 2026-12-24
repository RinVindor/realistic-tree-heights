# Calibration

## Current numbers (0.6.0)

`tools/EngineCheck` with 300 trees per generator, using the game's own TreeGen code, on Vintage Story 1.23.0-pre4 files.
1.22.7 gives the same numbers; it has no willow. Heights in blocks above ground.

Factors are calibrated to `tools/targets.json` at the sizes worldgen really gives each tree (`tools/sizes.json`),
which `EngineCheck calibrate` takes from the game's own `WgenTreeSupplier`. Up to 0.5.0 the tools assumed a size
bonus averaging a third of its maximum. The game gives a bigger bonus to trees with a low spawn weight, so most
trees came out taller than their target. The third column below is 0.5.0 measured at the real sizes.

| Generator | Target | 0.5.0, median / p90 / max | 0.6.0, median / p90 / max | Unmodded, median / p90 / max | Blocks per tree, unmodded -> heights only |
| --- | --- | --- | --- | --- | --- |
| acacia | 12 | 10 / 16 / 21 | 12 / 19 / 25 | 5 / 9 / 12 | 42 -> 76 |
| baldcypress | 30 | 34 / 40 / 43 | 30 / 35 / 37 | 15 / 17 / 18 | 50 -> 88 |
| baldcypressswamp | 30 | 32 / 39 / 43 | 30 / 35 / 39 | 13 / 16 / 17 | 39 -> 77 |
| bristleconepine | 10 | 13 / 18 / 19 | 10 / 13 / 15 | 9 / 13 / 14 | 59 -> 61 |
| crimsonkingmaple | 13.5 | 16 / 20 / 21 | 14 / 17 / 19 | 11 / 13 / 14 | 111 -> 129 |
| deadacacia | - | 9 / 13 / 14 | 11 / 15 / 16 | 5 / 7 / 7 | 7 -> 18 |
| deadkapok | 30 | 39 / 54 / 61 | 30 / 42 / 47 | 17 / 25 / 27 | 55 -> 89 |
| deepforestlarch | 35 | 27 / 46 / 64 | 33 / 56 / 79 | 11 / 18 / 25 | 18 -> 44 |
| dwarfbirch | - | 1 / 3 / 4 | 1 / 3 / 4 | 1 / 3 / 4 | 9 -> 9 |
| ebony | 20 | 28 / 38 / 41 | 19 / 27 / 28 | 12 / 16 / 18 | 195 -> 344 |
| englishoak | 25 | 33 / 45 / 50 | 24 / 33 / 37 | 12 / 16 / 18 | 353 -> 798 |
| fir | 40 | 36 / 55 / 71 | 39 / 59 / 77 | 12 / 19 / 25 | 110 -> 346 |
| greenspirecypress | 25 | 26 / 33 / 43 | 25 / 32 / 42 | 7 / 10 / 14 | 7 -> 25 |
| himalayanbirch | 17.5 | 21 / 30 / 33 | 17 / 25 / 27 | 5 / 7 / 8 | 40 -> 77 |
| japanesemaple | 8 | 13 / 19 / 21 | 8 / 12 / 13 | 9 / 13 / 14 | 162 -> 149 |
| kapok | 50 | 49 / 78 / 102 | 48 / 76 / 99 | 9 / 14 / 18 | 54 -> 147 |
| larch | 35 | 41 / 58 / 65 | 34 / 48 / 54 | 13 / 19 / 21 | 115 -> 191 |
| largekapok | 65 | 64 / 70 / 75 | 66 / 73 / 79 | 28 / 30 / 31 | 1763 -> 2674 |
| largekapok2 | 65 | 65 / 66 / 68 | 65 / 67 / 68 | 35 / 35 / 36 | 1878 -> 2551 |
| mountainmaple | 5.5 | 7 / 10 / 12 | 6 / 8 / 9 | 9 / 13 / 14 | 73 -> 56 |
| mountainpine | 11.5 | 14 / 21 / 26 | 11 / 17 / 22 | 9 / 14 / 17 | 27 -> 28 |
| norwaymaple | 25 | 30 / 42 / 48 | 24 / 34 / 38 | 16 / 22 / 25 | 86 -> 104 |
| oldenglishoak | 30 | 29 / 33 / 35 | 30 / 34 / 35 | 20 / 23 / 24 | 1237 -> 2099 |
| oldkapok | 60 | 63 / 93 / 101 | 58 / 86 / 94 | 27 / 42 / 49 | 2955 -> 6274 |
| pricklymoses | 3.5 | 3 / 5 / 8 | 4 / 7 / 10 | 2 / 4 / 6 | 5 -> 8 |
| purpleheart | 40 | 49 / 63 / 68 | 40 / 51 / 55 | 22 / 28 / 30 | 368 -> 518 |
| redwoodpine | 75 | 72 / 110 / 147 | 73 / 111 / 149 | 28 / 43 / 59 | 321 -> 529 |
| riverbirch | 20 | 22 / 32 / 37 | 20 / 27 / 31 | 10 / 14 / 16 | 61 -> 83 |
| scotspine | 30 | 32 / 46 / 59 | 29 / 42 / 54 | 19 / 28 / 36 | 99 -> 126 |
| silverbirch | 20 | 18 / 27 / 33 | 19 / 29 / 36 | 9 / 14 / 17 | 49 -> 75 |
| sugarmaple | 25 | 27 / 35 / 44 | 25 / 33 / 42 | 10 / 13 / 15 | 90 -> 162 |
| sugarmaplesmall | - | 5 / 8 / 9 | 5 / 8 / 9 | 5 / 8 / 9 | 16 -> 16 |
| truemulga | 10 | 10 / 15 / 18 | 10 / 15 / 17 | 3 / 5 / 5 | 7 -> 17 |
| vineykapok | 25 | 29 / 45 / 50 | 24 / 37 / 42 | 5 / 9 / 10 | 46 -> 136 |
| walnut | 25 | 36 / 47 / 49 | 25 / 32 / 33 | 16 / 20 / 21 | 365 -> 609 |
| willow | 12.5 | 18 / 24 / 25 | 11 / 16 / 17 | 10 / 14 / 15 | 136 -> 258 |

`dwarfbirch` and `sugarmaplesmall` are shrubs and stay as they are. `deadacacia` has acacia's factor, `deadkapok`'s target keeps
the snag below the living canopy.

Sizes hardly depend on the climates assumed: with much more or much less high ground, medians move by about 3%
(redwood 5%). River birch and Norway maple have other spawn weights in 1.22.7 than in 1.23, and so
other sizes. The factors aim between the two: river birch and Norway maple come out about 10% shorter than the table in 1.22.7, and
about 10% taller in 1.23.

### Widths

| Generator | Height median | Crown | Trunk blocks at the base | 2x2 core | Blocks per tree |
| --- | --- | --- | --- | --- | --- |
| acacia | 12 -> 12 | 15 -> 15 | 1 (1) -> 1 (1) | - | 76 -> 76 |
| baldcypress | 30 -> 30 | 10 -> 10 | 1 (1) -> 1 (4) | 37% of trees, 70 % up | 88 -> 94 |
| baldcypressswamp | 30 -> 30 | 9 -> 9 | 1 (1) -> 1 (4) | 37% of trees, 73 % up | 77 -> 83 |
| bristleconepine | 10 -> 10 | 7 -> 7 | 1 (1) -> 1 (1) | - | 61 -> 61 |
| crimsonkingmaple | 14 -> 14 | 8 -> 10 | 1 (1) -> 1 (1) | - | 129 -> 186 |
| deadacacia | 11 -> 11 | 6 -> 6 | 1 (1) -> 1 (1) | - | 18 -> 18 |
| deadkapok | 30 -> 30 | 8 -> 8 | 1 (1) -> 1 (1) | - | 89 -> 89 |
| deepforestlarch | 33 -> 33 | 5 -> 5 | 1 (1) -> 1 (1) | - | 44 -> 44 |
| dwarfbirch | 1 -> 1 | 3 -> 3 | 0 (1) -> 0 (1) | - | 9 -> 9 |
| ebony | 19 -> 19 | 11 -> 9 | 1 (1) -> 1 (1) | - | 344 -> 243 |
| englishoak | 24 -> 24 | 11 -> 15 | 1 (1) -> 1 (4) | 2% of trees, 100 % up | 798 -> 1366 |
| fir | 39 -> 39 | 7 -> 7 | 1 (1) -> 1 (4) | 15% of trees, 100 % up | 346 -> 346 |
| greenspirecypress | 25 -> 25 | 1 -> 1 | 0 (1) -> 0 (1) | - | 25 -> 25 |
| himalayanbirch | 17 -> 17 | 11 -> 11 | 1 (1) -> 1 (1) | - | 77 -> 77 |
| japanesemaple | 8 -> 8 | 11 -> 11 | 5 (8) -> 5 (8) | 89% of trees, 100 % up | 149 -> 149 |
| kapok | 48 -> 48 | 7 -> 19 | 1 (1) -> 4 (16) | 58% of trees, 100 % up | 147 -> 796 |
| larch | 34 -> 34 | 9 -> 9 | 1 (1) -> 1 (1) | - | 191 -> 191 |
| largekapok | 66 -> 66 | 24 -> 24 | 4 (4) -> 12 (12) | 100% of trees, 97 % up | 2674 -> 2738 |
| largekapok2 | 65 -> 65 | 23 -> 23 | 4 (4) -> 12 (12) | 100% of trees, 100 % up | 2551 -> 2591 |
| mountainmaple | 6 -> 6 | 7 -> 7 | 1 (1) -> 1 (1) | - | 56 -> 56 |
| mountainpine | 11 -> 11 | 6 -> 6 | 1 (1) -> 1 (1) | - | 28 -> 28 |
| norwaymaple | 24 -> 24 | 6 -> 11 | 1 (1) -> 1 (1) | - | 104 -> 389 |
| oldenglishoak | 30 -> 30 | 39 -> 39 | 4 (4) -> 12 (12) | 100% of trees, 89 % up | 2099 -> 2104 |
| oldkapok | 58 -> 58 | 31 -> 31 | 4 (4) -> 4 (4) | 100% of trees, 100 % up | 6274 -> 6274 |
| pricklymoses | 4 -> 4 | 3 -> 3 | 0 (0) -> 0 (0) | - | 8 -> 8 |
| purpleheart | 40 -> 40 | 15 -> 16 | 1 (1) -> 1 (4) | 30% of trees, 75 % up | 518 -> 599 |
| redwoodpine | 73 -> 73 | 15 -> 15 | 4 (4) -> 12 (24) | 100% of trees, 100 % up | 529 -> 689 |
| riverbirch | 20 -> 20 | 8 -> 14 | 1 (1) -> 1 (1) | - | 83 -> 285 |
| scotspine | 29 -> 29 | 11 -> 7 | 1 (1) -> 1 (1) | - | 126 -> 82 |
| silverbirch | 19 -> 20 | 6 -> 10 | 1 (1) -> 1 (1) | - | 75 -> 155 |
| sugarmaple | 25 -> 25 | 8 -> 13 | 1 (1) -> 1 (1) | - | 162 -> 316 |
| sugarmaplesmall | 5 -> 5 | 4 -> 4 | 0 (3) -> 0 (3) | - | 16 -> 16 |
| truemulga | 10 -> 10 | 6 -> 6 | 1 (1) -> 1 (1) | - | 17 -> 17 |
| vineykapok | 24 -> 24 | 21 -> 21 | 1 (1) -> 1 (1) | - | 136 -> 136 |
| walnut | 25 -> 25 | 15 -> 15 | 1 (1) -> 1 (1) | - | 609 -> 597 |
| willow | 11 -> 13 | 10 -> 15 | 1 (1) -> 1 (4) | 8% of trees, 100 % up | 258 -> 729 |

### The mod's own generators

| Generator | Height | Crown | Trunk at the base | Blocks per tree | ms per tree |
| --- | --- | --- | --- | --- | --- |
| willow (mod generator) | 14 / 18 / 19 | 15 / 20 | 1 (4) | 498 | 0.9 |
| englishoak (mod generator) | 22 / 31 / 34 | 22 / 30 | 4 (11) | 900 | 1.2 |
| englishoak (mod generator, SlimBranches off) | 22 / 30 / 35 | 21 / 30 | 4 (11) | 935 | 1.5 |
| sugi (added species) | 34 / 47 / 51 | 8 / 12 | 1 (4) | 386 | 0.3 |
| hinoki (added species) | 24 / 33 / 36 | 7 / 9 | 1 (1) | 200 | 0.1 |
| momifir (added species) | 33 / 46 / 50 | 10 / 15 | 1 (4) | 443 | 0.3 |
| giantsequoia (added species) | 68 / 87 / 92 | 20 / 27 | 35 (122) | 1716 | 2.1 |
| redmangrove (added species) | 13 / 19 / 21 | 10 / 12 | 10 (15) | 142 | 0.2 |
| blackmangrove (added species) | 10 / 15 / 16 | 9 / 15 | 1 (1) | 201 | 0.2 |

At the real sizes, 0.5.0 grew oaks of 30 / 36 / 37 blocks with 2826 blocks each, 62% of them over the axe's limit,
and willows of 20 / 26 / 28.

### Chopping

| Generator | Blocks per tree | Left median / p90 | Trees with logs left above the stump | Trees over the axe's limit (left median) | Chopping time (x one log) |
| --- | --- | --- | --- | --- | --- |
| englishoak (game, unscaled) | 380 | 0.1 / 1.0 | 0% | 0% (0%) | 21 |
| englishoak (mod generator) | 972 | 0.4 / 0.8 | 0% | 17% (25%) | 33 |
| englishoak (mod generator, SlimBranches off) | 1073 | 0.3 / 0.8 | 0% | 19% (24%) | 35 |
| willow (game, unscaled) | 143 | 18.6 / 35.0 | 13% | 0% (0%) | 12 |
| willow (mod generator) | 514 | 4.3 / 7.8 | 0% | 0% (0%) | 23 |
| sugi (added species) | 434 | 0.4 / 1.1 | 0% | 0% (0%) | 21 |
| hinoki (added species) | 208 | 0.2 / 0.8 | 0% | 0% (0%) | 15 |
| momifir (added species) | 473 | 0.3 / 0.8 | 0% | 0% (0%) | 22 |
| giantsequoia (added species) | 1751 | 3.2 / 4.7 | 0% | 30% (31%) | 47 |
| redmangrove (added species) | 160 | 0.0 / 0.0 | 0% | 0% (0%) | 15 |
| blackmangrove (added species) | 221 | 0.1 / 1.6 | 0% | 0% (0%) | 17 |

### Slim branches (0.9.0)

100 oaks, same on 1.22.7 and 1.23.0-pre4, with the game's own collision and axe code:

- 213 branch blocks per oak (median), all joined to the trunk or a branch at least as thick. A player can land on 51 of them
  (6/16 or thicker, not upright, room to stand). At 18 of 4685 joints another branch is in the way of walking on.
- Chopping one of two oaks 10 blocks apart, 60 pairs: the neighbour's trunk is never cut (SlimBranches off: 40 of 60), and 26%
  of its wood falls too (off: 58%).

For the red mangrove, "left" counts leaves only: the feet of its prop roots stay standing on the ground.

### Mangroves (0.7.0)

Median height above the surface in water 0 / 1 / 2 / 3 deep: red 14 / 14 / 14 / 14, black 11 / 11 / 11 / 11.

Dedicated servers, 12 spots each of 5x5 chunks on warm sea coasts (landcover 50%): 1.22.7 grew 0 to 56 red and 0 to 29 black
mangroves per spot, 1.23.0-pre4 0 to 124 and 0 to 34. The coast pass took under 1 ms per chunk. In worlds without sea, tropical spots
grew 0 to 26 red mangroves in fresh water.

### Spacing

| CrownSpacing | Trees per ha | Big trees per ha | Median distance to nearest tree | Big crowns merged | Clark-Evans |
| --- | --- | --- | --- | --- | --- |
| 0 (game) | 685 | 294 | 2.0 m | 100% | 0.99 |
| 0.4 | 389 | 128 | 3.2 m | 94% | 1.28 |
| 0.55 | 300 | 87 | 3.6 m | 76% | 1.32 |
| 0.7 | 238 | 64 | 4.1 m | 52% | 1.34 |
| 1.0 | 163 | 37 | 5.4 m | 9% | 1.39 |

### After another tree mod

| Generator | Before | With the mod | Blocks |
| --- | --- | --- | --- |
| englishoak (other mod: sizeMultiplier 1.6, widthloss 0.08) | 20 / 27 / 30 | 24 / 33 / 37 | 1068 -> 1345 |
| scotspine (other mod: sizeMultiplier 1.3, widthloss 0.044) | 25 / 37 / 48 | 29 / 42 / 55 | 171 -> 187 |
| redwoodpine (other mod: sizeMultiplier 1.82, widthloss 0.03) | 45 / 69 / 94 | 73 / 111 / 149 | 410 -> 529 |

# Earlier measurements

Taken with the old size assumption, so heights and crowns are not comparable with the tables above.

## 2x2 trunks into the crown (0.2.1)

`tools/EngineCheck` with 300 trees per generator on Vintage Story 1.22.7 files. Trees whose base is 2x2:
their share of all trees, and the median height of the 2x2 as a share of the main trunk's log height.
Before 0.2.1 the 2x2 narrowed by width alone and often ended well below the first branches.

| Generator | Trees with a 2x2 base | 2x2 height, 0.2.0 -> 0.2.1 | Blocks per tree, 0.2.0 -> 0.2.1 |
| --- | --- | --- | --- |
| baldcypress | 44% | 18% -> 73% | 76 -> 80 |
| baldcypressswamp | 44% | 17% -> 75% | 75 -> 79 |
| englishoak | 14% | 46% -> 100% | 1454 -> 1454 |
| fir | 15% | 62% -> 100% | 423 -> 423 |
| purpleheart | 37% | 47% -> 88% | 505 -> 505 |
| walnut | 6% | 19% -> 100% | 603 -> 603 |
| kapok | 62% | 100% -> 100% | 806 -> 818 |
| largekapok, largekapok2, oldenglishoak, redwoodpine | 100% | unchanged | unchanged |

100% means the main trunk's logs end inside the crown at or below the hold point, so the 2x2 runs to
the top of the logs. Heights and crowns are unchanged.

## Willow shape (0.2.2)

`tools/EngineCheck` with 300 trees on Vintage Story 1.23.0-pre4 files (willow only exists in 1.23). The
willow rows in the engine tables above are from this run; the simulator rows (factor 2.48, crown 1.62) are
from before the reshape and no longer apply. With `RealisticShapes` the willow gets a short trunk that
forks into rising limbs, a domed crown and hanging curtains (`src/Shapes.cs`). Height factor 1.5 and
crown factor 2.5 are set by hand, aiming at a weeping willow: 10-15 m tall, crown as wide as it is tall.

| | Height median / p90 / max | Crown median | Blocks per tree |
| --- | --- | --- | --- |
| Vanilla | 7 / 11 / 14 | 7 | 61 |
| 0.2.1 (factor 2.48, crown 1.62, vanilla shape) | 18 / 25 / 33 | 11 | 227 |
| 0.2.2 (factor 1.5, crown 2.5, reshaped) | 14 | 17 | 603 |

The other generators are unchanged: the 1.22.7 run matches the tables above row for row.

## Willow generator (0.3.0)

`tools/EngineCheck`, 300 trees, Vintage Story 1.23.0-pre4. With `RealisticShapes` the mod's own willow
generator replaces the game's (`src/WillowGenerator.cs`); the 0.2.2 rows above are the fallback.

| Generator | Height median / p90 / max | Crown median | Blocks per tree | ms per tree |
| --- | --- | --- | --- | --- |
| willow (mod generator) | 15 / 21 / 27 | 16 | 607 | 0.9 |

## Own generators (0.4.0)

`tools/EngineCheck`, 300 trees, Vintage Story 1.23.0-pre4, sizes drawn from each generator's worldgen entry.
0.4.0 adds the English oak (`src/OakGenerator.cs`); the willow's numbers are unchanged after moving the
shared placement code into `src/OwnTreeGenerator.cs`. Trunk = log blocks at 1 m above ground. For
comparison, the game's oak with heights and widths (0.3.0) was 26 m tall, 15 m crown, 1454 blocks.

| Generator | Height median / p90 / max | Crown median / p90 | Trunk at the base median (max) | Blocks per tree | ms per tree |
| --- | --- | --- | --- | --- | --- |
| willow (mod generator) | 15 / 21 / 27 | 16 / 24 | 1 (4) | 607 | 0.6 |
| englishoak (mod generator) | 23 / 35 / 37 | 23 / 33 | 4 (11) | 1194 | 0.9 |

## Added species (0.5.0)

`tools/EngineCheck`, 300 trees (200 for chopping). Vintage Story 1.22.7 and 1.23.0-pre4 give the same numbers.

| Generator | Height median / p90 / max | Crown median / p90 | Trunk at the base median (max) | Blocks per tree | ms per tree | Left after chopping, median / p90 | Over the axe's limit |
| --- | --- | --- | --- | --- | --- | --- | --- |
| sugi | 34 / 47 / 51 | 8 / 12 | 1 (4) | 386 | 0.3 | 0.4 / 1.1 % | 0% |
| hinoki | 24 / 33 / 36 | 7 / 9 | 1 (1) | 200 | 0.1 | 0.2 / 0.8 % | 0% |
| momifir | 33 / 46 / 50 | 10 / 15 | 1 (4) | 443 | 0.4 | 0.3 / 0.8 % | 0% |
| giantsequoia | 68 / 87 / 92 | 20 / 27 | 35 (122) | 1716 | 2.3 | 3.2 / 4.7 % | 30% (leaves only) |

Share of trees the game's own `WgenTreeSupplier` picks in dense forest, 20000 picks per row (1.22.7; before `CrownSpacing`):

| Climate at ground level | sugi | hinoki | momifir | giantsequoia |
| --- | --- | --- | --- | --- |
| Warm, very wet lowland (14 C, rain 215) | 47% | 6% | 17% | 0% |
| Mild, wet hills (12 C, rain 180) | 34% | 20% | 19% | 0% |
| Cool, moderately wet mountainside (9 C, rain 140) | 0% | 8% | 8% | 2% |
| Temperate lowland (10 C, rain 120) | 0% | 0% | 1% | 0% |
| Taiga, dry steppe, tropics | 0% | 0% | 0% | 0% |

## Chopping (0.4.3)

`tools/EngineCheck`, 200 trees each, Vintage Story 1.23.0-pre4 (1.22.7 gives the same oak numbers; it has no
willow). Trees are cut at the lowest or second block with the game's own `ItemAxe.FindTree`. "Left" is the
share of the tree's blocks still standing, for trees within the axe's limit of 2500 blocks.

| Generator | Left median / p90 | Trees with logs left above the stump | Trees over the axe's limit (left median) | Chopping time (x one log) |
| --- | --- | --- | --- | --- |
| englishoak (game, unscaled) | 0.1 / 5.0 | 0% | 0% | 12 |
| englishoak (mod generator) | 0.4 / 0.8 | 0% | 19% (36%) | 34 |
| willow (game, unscaled) | 29.4 / 61.1 | 2% | 0% | 8 |
| willow (mod generator) | 4.8 / 8.3 | 0% | 3% (20%) | 25 |

Before 0.4.3, cut at the lowest block, the mod's oak left 78.6 / 91.9 and its willow 92.3 / 94.8.
What the willow still leaves is the lowest ends of its curtains, outside the axe's reach.

## Spacing

`tools/EngineCheck` on Vintage Story 1.23.0-pre4 files, 0.4.2 rule: a dense temperate forest (englishoak, walnut,
silverbirch, sugarmaple, norwaymaple, scotspine, riverbirch, larch, fir), 16x16 chunks, 70 +- 40 spots per
chunk, all kept, measured away from the edges. Big = crown at least 12 blocks wide; merged = another big tree
closer than half the sum of their radii. Target: European old-growth medians, ~340 trees/ha and ~75 large.

| CrownSpacing | Trees per ha | Big trees per ha | Median distance to nearest tree | Big crowns merged | Clark-Evans |
| --- | --- | --- | --- | --- | --- |
| 0 (game) | 683 | 247 | 2.0 m | 100% | 0.99 |
| 0.4 | 419 | 113 | 3.0 m | 91% | 1.24 |
| 0.55 | 336 | 79 | 3.2 m | 77% | 1.29 |
| 0.7 | 277 | 56 | 4.0 m | 54% | 1.32 |
| 1.0 | 197 | 34 | 5.0 m | 18% | 1.35 |
