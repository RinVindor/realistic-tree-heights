# Calibration

## Game engine check

`tools/EngineCheck` with 300 trees per generator, using the game's own TreeGen code. Heights in blocks above ground (median / 90th percentile / max).

| Generator | Vanilla | With the mod | Blocks per tree, vanilla -> mod |
| --- | --- | --- | --- |
| acacia | 7 / 10 / 13 | 12 / 18 / 23 | 77 -> 111 |
| baldcypress | 12 / 15 / 18 | 29 / 36 / 42 | 35 -> 73 |
| baldcypressswamp | 12 / 15 / 18 | 31 / 38 / 44 | 33 -> 73 |
| bristleconepine | 7 / 10 / 13 | 10 / 14 / 19 | 28 -> 38 |
| crimsonkingmaple | 9 / 12 / 14 | 14 / 18 / 22 | 69 -> 95 |
| deadacacia | 3 / 5 / 7 | 7 / 10 / 13 | 4 -> 10 |
| deadkapok | 13 / 21 / 26 | 30 / 45 / 59 | 31 -> 65 |
| deepforestlarch | 14 / 21 / 28 | 36 / 55 / 70 | 31 -> 58 |
| dwarfbirch | 2 / 3 / 4 | 2 / 3 / 4 | 14 -> 14 |
| ebony | 8 / 13 / 17 | 20 / 30 / 39 | 66 -> 195 |
| englishoak | 9 / 14 / 18 | 26 / 38 / 49 | 161 -> 550 |
| fir | 14 / 20 / 26 | 40 / 58 / 74 | 142 -> 423 |
| greenspirecypress | 7 / 10 / 15 | 25 / 33 / 45 | 7 -> 25 |
| himalayanbirch | 4 / 6 / 8 | 17 / 26 / 32 | 24 -> 60 |
| japanesemaple | 6 / 10 / 14 | 8 / 15 / 20 | 54 -> 85 |
| kapok | 10 / 15 / 20 | 53 / 84 / 112 | 72 -> 175 |
| larch | 11 / 16 / 21 | 33 / 49 / 64 | 68 -> 136 |
| largekapok | 28 / 30 / 31 | 64 / 70 / 75 | 1763 -> 2616 |
| largekapok2 | 35 / 35 / 36 | 65 / 66 / 68 | 1878 -> 2541 |
| mountainmaple | 7 / 11 / 14 | 6 / 9 / 11 | 45 -> 42 |
| mountainpine | 7 / 12 / 17 | 12 / 18 / 26 | 16 -> 24 |
| norwaymaple | 13 / 20 / 25 | 26 / 38 / 48 | 62 -> 85 |
| oldenglishoak | 21 / 23 / 24 | 30 / 33 / 35 | 1251 -> 2134 |
| oldkapok | 26 / 42 / 54 | 61 / 91 / 117 | 2589 -> 5404 |
| pricklymoses | 3 / 5 / 6 | 4 / 6 / 8 | 7 -> 10 |
| purpleheart | 17 / 24 / 29 | 40 / 54 / 66 | 187 -> 326 |
| redwoodpine | 30 / 46 / 63 | 76 / 117 / 158 | 366 -> 583 |
| riverbirch | 8 / 12 / 16 | 20 / 29 / 38 | 44 -> 68 |
| scotspine | 18 / 28 / 38 | 29 / 46 / 62 | 86 -> 112 |
| silverbirch | 10 / 15 / 19 | 20 / 28 / 37 | 60 -> 83 |
| sugarmaple | 9 / 12 / 16 | 25 / 35 / 46 | 80 -> 149 |
| sugarmaplesmall | 5 / 7 / 10 | 5 / 7 / 10 | 14 -> 14 |
| truemulga | 3 / 4 / 6 | 10 / 15 / 20 | 7 -> 16 |
| vineykapok | 5 / 8 / 10 | 25 / 39 / 50 | 31 -> 113 |
| walnut | 10 / 15 / 21 | 24 / 36 / 47 | 109 -> 294 |
| willow | 7 / 11 / 14 | 12 / 19 / 24 | 61 -> 129 |

Another tree mod already changed these trees; the mod compensates so the result is the same as on vanilla files:

| Generator | Before | With the mod | Blocks |
| --- | --- | --- | --- |
| englishoak (other mod: sizeMultiplier 1.6, widthloss 0.08) | 16 / 23 / 30 | 26 / 38 / 49 | 511 -> 904 |
| scotspine (other mod: sizeMultiplier 1.3, widthloss 0.044) | 24 / 37 / 49 | 30 / 46 / 62 | 157 -> 166 |
| redwoodpine (other mod: sizeMultiplier 1.82, widthloss 0.03) | 48 / 74 / 101 | 76 / 117 / 158 | 466 -> 583 |

## Simulator calibration

Output of `python calibrate.py <treegen dir> <treengenproperties.json> 150` on Vintage Story 1.23.0-pre3 files (identical in 1.22.7). Heights are blocks above ground; crown width is the median spread in blocks; blocks per tree is the median number placed (a rough worldgen cost).

| Generator | Target m | Factor | Vanilla median / p90 / max | New median / p90 / max | Crown width vanilla -> new | Blocks per tree vanilla -> new |
| --- | --- | --- | --- | --- | --- | --- |
| acacia | 12 | 1.89 | 6 / 10 / 13 | 12 / 18 / 23 | 13 -> 19 | 196 -> 273 |
| baldcypress | 30 | 2.3 | 12 / 16 / 18 | 29 / 37 / 43 | 10 -> 10 | 39 -> 86 |
| baldcypressswamp | 30 | 2.41 | 13 / 15 / 18 | 31 / 38 / 42 | 10 -> 10 | 40 -> 83 |
| bristleconepine | 10 | 1.4 | 7 / 11 / 13 | 9 / 13 / 19 | 6 -> 6 | 35 -> 46 |
| crimsonkingmaple | 13.5 | 1.74 | 8 / 12 / 14 | 14 / 18 / 21 | 7 -> 8 | 96 -> 172 |
| deepforestlarch | 35 | 2.51 | 15 / 22 / 27 | 38 / 56 / 67 | 8 -> 8 | 34 -> 64 |
| ebony | 20 | 2.28 | 8 / 14 / 17 | 19 / 31 / 39 | 8 -> 9 | 81 -> 193 |
| englishoak | 25 | 2.7 | 9 / 13 / 17 | 26 / 37 / 48 | 9 -> 11 | 288 -> 1304 |
| fir | 40 | 2.86 | 13 / 19 / 25 | 40 / 62 / 74 | 8 -> 10 | 161 -> 644 |
| greenspirecypress | 25 | 3.2 (raised to 3.8 after the engine check) | 7 / 10 / 13 | 25 / 32 / 40 | 2 -> 2 | 7 -> 25 |
| himalayanbirch | 17.5 | 4.31 | 4 / 6 / 7 | 17 / 26 / 32 | 8 -> 20 | 41 -> 97 |
| japanesemaple | 8 | 1.48 | 6 / 10 / 14 | 8 / 14 / 19 | 10 -> 12 | 80 -> 112 |
| kapok | 50 | 8.61 | 10 / 15 / 18 | 56 / 83 / 121 | 8 -> 9 | 136 -> 316 |
| larch | 35 | 2.97 | 10 / 16 / 21 | 33 / 52 / 61 | 8 -> 9 | 89 -> 174 |
| largekapok | 65 | 2.83 | 28 / 30 / 31 | 64 / 70 / 77 | 24 -> 25 | 12366 -> 13778 |
| largekapok2 | 65 | 1.88 | 35 / 35 / 36 | 65 / 66 / 67 | 24 -> 24 | 8112 -> 8976 |
| mountainmaple | 5.5 | 0.83 | 7 / 11 / 13 | 6 / 8 / 12 | 5 -> 5 | 97 -> 81 |
| mountainpine | 11.5 | 1.48 | 7 / 12 / 16 | 11 / 19 / 23 | 6 -> 9 | 17 -> 22 |
| norwaymaple | 25 | 1.89 | 13 / 20 / 24 | 25 / 38 / 47 | 5 -> 5 | 104 -> 144 |
| oldenglishoak | 30 | 1.68 | 21 / 23 / 25 | 29 / 33 / 34 | 28 -> 42 | 2584 -> 4093 |
| oldkapok | 60 | 3.38 | 26 / 40 / 57 | 53 / 89 / 108 | 30 -> 29 | 7536 -> 7589 |
| pricklymoses | 3.5 | 1.23 | 3 / 5 / 6 | 4 / 6 / 8 | 4 -> 4 | 7 -> 12 |
| purpleheart | 40 | 2.91 | 17 / 26 / 28 | 40 / 56 / 66 | 12 -> 13 | 332 -> 552 |
| redwoodpine | 75 | 2.44 | 31 / 45 / 62 | 70 / 114 / 161 | 19 -> 16 | 508 -> 594 |
| riverbirch | 20 | 2.33 | 8 / 13 / 16 | 21 / 30 / 37 | 7 -> 11 | 70 -> 116 |
| scotspine | 30 | 1.63 | 19 / 28 / 33 | 31 / 49 / 61 | 12 -> 11 | 116 -> 138 |
| silverbirch | 20 | 1.95 | 10 / 15 / 17 | 20 / 29 / 36 | 7 -> 8 | 91 -> 139 |
| sugarmaple | 25 | 3.96 | 9 / 12 / 15 | 23 / 34 / 41 | 8 -> 8 | 128 -> 170 |
| truemulga | 10 | 3.96 | 3 / 4 / 6 | 10 / 16 / 20 | 6 -> 12 | 9 -> 22 |
| vineykapok | 25 | 5.29 | 5 / 7 / 9 | 23 / 40 / 48 | 8 -> 24 | 60 -> 153 |
| walnut | 25 | 2.26 | 11 / 17 / 19 | 23 / 34 / 46 | 10 -> 11 | 153 -> 373 |
| willow | 17.5 | 2.48 | 8 / 11 / 14 | 17 / 25 / 32 | 9 -> 9 | 186 -> 212 |

Set by hand (not calibrated): `dwarfbirch` 1.0 and `sugarmaplesmall` 1.0 (shrubs, left as they are), `deadacacia` 1.89 (same as acacia), `deadkapok` 2.5 (snag stays below the living canopy).

## Widths

`tools/EngineCheck` with 200 trees per generator on Vintage Story 1.23.0-pre4 files, with the height factors applied.

| Generator | Height median | Crown | Trunk blocks at the base | Blocks per tree |
| --- | --- | --- | --- | --- |
| acacia | 12 -> 12 | 16 -> 16 | 1 (1) -> 1 (1) | 106 -> 106 |
| baldcypress | 29 -> 29 | 9 -> 9 | 1 (1) -> 1 (4) | 72 -> 74 |
| baldcypressswamp | 30 -> 30 | 9 -> 9 | 1 (1) -> 1 (4) | 72 -> 74 |
| bristleconepine | 9 -> 9 | 5 -> 5 | 1 (1) -> 1 (1) | 37 -> 37 |
| crimsonkingmaple | 13 -> 13 | 7 -> 9 | 1 (1) -> 1 (1) | 93 -> 158 |
| deadacacia | 7 -> 7 | 4 -> 4 | 1 (1) -> 1 (1) | 10 -> 10 |
| deadkapok | 30 -> 30 | 5 -> 5 | 1 (1) -> 1 (1) | 65 -> 65 |
| deepforestlarch | 36 -> 36 | 6 -> 6 | 1 (1) -> 1 (1) | 57 -> 57 |
| dwarfbirch | 2 -> 2 | 5 -> 5 | 0 (1) -> 0 (1) | 14 -> 14 |
| ebony | 19 -> 19 | 9 -> 9 | 1 (1) -> 1 (1) | 185 -> 230 |
| englishoak | 25 -> 25 | 9 -> 15 | 1 (1) -> 1 (4) | 515 -> 1373 |
| fir | 39 -> 39 | 9 -> 9 | 1 (1) -> 1 (4) | 417 -> 417 |
| greenspirecypress | 25 -> 25 | 1 -> 1 | 0 (1) -> 0 (1) | 25 -> 25 |
| himalayanbirch | 17 -> 17 | 10 -> 10 | 1 (1) -> 1 (1) | 57 -> 57 |
| japanesemaple | 8 -> 8 | 9 -> 9 | 4 (7) -> 4 (7) | 81 -> 81 |
| kapok | 52 -> 53 | 7 -> 19 | 1 (1) -> 4 (16) | 180 -> 812 |
| larch | 32 -> 32 | 7 -> 7 | 1 (1) -> 1 (1) | 133 -> 133 |
| largekapok | 64 -> 64 | 24 -> 24 | 4 (4) -> 12 (12) | 2594 -> 2650 |
| largekapok2 | 65 -> 65 | 23 -> 23 | 4 (4) -> 12 (12) | 2541 -> 2581 |
| mountainmaple | 6 -> 6 | 5 -> 5 | 1 (1) -> 1 (1) | 42 -> 42 |
| mountainpine | 11 -> 11 | 5 -> 5 | 1 (1) -> 1 (1) | 24 -> 24 |
| norwaymaple | 25 -> 25 | 5 -> 11 | 1 (1) -> 1 (1) | 84 -> 383 |
| oldenglishoak | 30 -> 30 | 38 -> 38 | 4 (4) -> 12 (12) | 2105 -> 2129 |
| oldkapok | 60 -> 60 | 30 -> 30 | 4 (4) -> 4 (4) | 4910 -> 4910 |
| pricklymoses | 4 -> 4 | 3 -> 3 | 0 (0) -> 0 (0) | 10 -> 10 |
| purpleheart | 40 -> 40 | 11 -> 14 | 1 (1) -> 1 (4) | 321 -> 504 |
| redwoodpine | 74 -> 74 | 16 -> 16 | 4 (4) -> 16 (24) | 553 -> 749 |
| riverbirch | 20 -> 20 | 7 -> 11 | 1 (1) -> 1 (1) | 66 -> 185 |
| scotspine | 28 -> 28 | 10 -> 7 | 1 (1) -> 1 (1) | 111 -> 81 |
| silverbirch | 19 -> 19 | 7 -> 9 | 1 (1) -> 1 (1) | 80 -> 140 |
| sugarmaple | 25 -> 25 | 7 -> 12 | 1 (1) -> 1 (1) | 144 -> 277 |
| sugarmaplesmall | 4 -> 4 | 4 -> 4 | 0 (3) -> 0 (3) | 14 -> 14 |
| truemulga | 10 -> 10 | 6 -> 6 | 1 (1) -> 1 (1) | 16 -> 16 |
| vineykapok | 25 -> 25 | 21 -> 21 | 1 (1) -> 1 (1) | 114 -> 114 |
| walnut | 23 -> 23 | 9 -> 15 | 1 (1) -> 1 (4) | 286 -> 581 |
| willow | 12 -> 14 | 7 -> 17 | 1 (1) -> 1 (4) | 129 -> 603 |

`python calibrate_widths.py <treegen dir> <treengenproperties.json> 120` (simulator):

| Generator | Crown target m | Crown factor | Crown with heights only -> with widths, m | Trunk diameter m | Trunk blocks at the base, median (max) | Blocks per tree |
| --- | --- | --- | --- | --- | --- | --- |
| acacia | - | 1.0 | 19 -> 19 | - | 1 -> 1 (1) | 288 -> 288 |
| baldcypress | - | 1.0 | 10 -> 10 | 1.6 | 1 -> 1 (4) | 87 -> 91 |
| baldcypressswamp | - | 1.0 | 10 -> 10 | 1.6 | 1 -> 4 (4) | 88 -> 92 |
| bristleconepine | - | 1.0 | 6 -> 6 | - | 1 -> 1 (1) | 47 -> 47 |
| crimsonkingmaple | 10 | 1.48 | 8 -> 11 | - | 1 -> 1 (1) | 159 -> 290 |
| deadacacia | - | 1.0 | 7 -> 7 | - | 1 -> 1 (1) | 16 -> 16 |
| deadkapok | - | 1.0 | 6 -> 6 | - | 1 -> 1 (1) | 64 -> 64 |
| deepforestlarch | - | 1.0 | 8 -> 8 | - | 1 -> 1 (1) | 65 -> 65 |
| dwarfbirch | - | 1.0 | 4 -> 4 | - | 0 -> 0 (1) | 12 -> 12 |
| ebony | 10 | 1.17 | 9 -> 10 | - | 1 -> 1 (1) | 223 -> 296 |
| englishoak | 16 | 1.74 | 11 -> 16 | 1.2 | 1 -> 1 (4) | 1304 -> 3332 |
| fir | - | 1.0 | 10 -> 10 | 1.2 | 1 -> 1 (4) | 572 -> 608 |
| greenspirecypress | - | 1.0 | 2 -> 2 | - | 0 -> 0 (1) | 28 -> 28 |
| himalayanbirch | 10 | 0.25 | 20 -> 15 | - | 1 -> 1 (1) | 100 -> 22 |
| japanesemaple | 8 | 0.25 | 13 -> 9 | - | 4 -> 4 (7) | 150 -> 42 |
| kapok | 30 | 4.32 | 9 -> 30 | 2.0 | 1 -> 4 (16) | 316 -> 10192 |
| larch | - | 1.0 | 8 -> 8 | - | 1 -> 1 (1) | 152 -> 152 |
| largekapok | 32 | 1.4 | 25 -> 32 | 3.0 | 4 -> 12 (12) | 13870 -> 42416 |
| largekapok2 | 32 | 1.43 | 24 -> 32 | 3.0 | 4 -> 12 (12) | 8979 -> 29997 |
| mountainmaple | - | 1.0 | 5 -> 5 | - | 1 -> 1 (1) | 81 -> 81 |
| mountainpine | - | 1.0 | 9 -> 9 | - | 1 -> 1 (1) | 22 -> 22 |
| norwaymaple | 12 | 2.5 | 5 -> 14 | - | 1 -> 1 (1) | 144 -> 1026 |
| oldenglishoak | 30 | 0.25 | 42 -> 42 | 3.0 | 4 -> 12 (12) | 4185 -> 364 |
| oldkapok | - | 1.0 | 29 -> 29 | - | 4 -> 4 (4) | 7698 -> 7698 |
| pricklymoses | - | 1.0 | 4 -> 4 | - | 0 -> 0 (0) | 12 -> 12 |
| purpleheart | 16 | 1.31 | 12 -> 16 | 1.4 | 1 -> 1 (4) | 508 -> 940 |
| redwoodpine | - | 1.0 | 16 -> 17 | 4.0 | 4 -> 16 (24) | 578 -> 838 |
| riverbirch | 14 | 1.9 | 11 -> 14 | - | 1 -> 1 (1) | 113 -> 390 |
| scotspine | 8 | 0.77 | 10 -> 8 | - | 1 -> 1 (1) | 130 -> 88 |
| silverbirch | 10 | 1.41 | 8 -> 10 | - | 1 -> 1 (1) | 139 -> 214 |
| sugarmaple | 13 | 1.58 | 8 -> 14 | - | 1 -> 1 (1) | 170 -> 536 |
| sugarmaplesmall | - | 1.0 | 6 -> 6 | - | 0 -> 0 (1) | 18 -> 18 |
| truemulga | - | 1.0 | 12 -> 12 | - | 1 -> 1 (1) | 19 -> 19 |
| vineykapok | 15 | 0.25 | 23 -> 21 | - | 1 -> 1 (1) | 144 -> 107 |
| walnut | 15 | 1.5 | 11 -> 15 | 1.0 | 1 -> 1 (4) | 376 -> 784 |
| willow | 14 | 1.62 | 8 -> 13 | 1.3 | 1 -> 1 (4) | 197 -> 528 |

That run had crown targets for more generators; the ones dropped from `widths.json` are explained in calibrate_widths.py. Kapok was rerun with a 20 m target: factor 2.63.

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
