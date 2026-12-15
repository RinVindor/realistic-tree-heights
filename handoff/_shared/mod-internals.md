# Mod internals and engine quirks

Stable reference for anyone changing `src/`. Player-facing behaviour is in `../../README.md`; this file
is the why behind the code.

## How the patch works

- Server-side `ModSystem` (`src/RealisticTreeHeightsModSystem.cs`). Nothing runs on clients.
- A Harmony **postfix on `TreeGeneratorsUtil.LoadTreeGenerators`** scales every generator right after the
  game builds them (worldgen start and `/wgen treegen reload`). A second pass at
  `EnumServerRunPhase.RunGame` catches generators that other mods register later.
- Each `TreeGen` keeps its settings in a **private field `config`** (`TreeGenConfig`), read with
  `AccessTools.Field(typeof(TreeGen), "config")`. If a game update renames it, the mod logs an error and
  leaves trees alone. That's the first thing to check on a new game version.
- A `ConditionalWeakTable` remembers which configs were already scaled, so a reload never scales twice.

## Heights

- Trunk height is about `size * sizeMultiplier / widthloss`. The mod **divides trunk `widthloss` by the
  generator's height factor** (`Defaults.Factors`, overridable in config). Branches keep their lengths,
  so crowns stay close to vanilla.
- **`widthlossCurve` < 1 runs away.** Such a trunk (vanilla: `greenspirecypress`) shrinks its loss near the
  top; with a lower `widthloss` it may never run out of width and grows to the engine's 5000-block cap.
  The mod converts the curve into a plain loss that gives the same trunk length at a typical size, sets
  the curve to 1, then scales. If it can't (5000 steps or zero width), it leaves the tree alone.
- **Unknown generators** (other mods' trees) get `UnknownGeneratorFactor` (2.5) and are skipped if
  `sizeMultiplier` < `UnknownMinSizeMultiplier` (0.5), which catches shrubs.
- **Compensating for other tree mods:** `Defaults.Vanilla` stores each vanilla tree's original
  `sizeMultiplier` and trunk `widthloss`. If another mod changed them, the factor is reduced so the tree
  still lands near real height (`CompensateForOtherTreeMods`).
- Factors are clamped to 0.1 to 20.

## Widths (`RealisticWidths`)

- **Crowns:** each branch's `widthLoss` is divided by the crown factor, so branches grow longer.
- **Trunks:** generators in `TrunkDiameters` get extra trunk columns (`src/TrunkColumn.cs`, a
  `TreeGenTrunk` subclass) around the main trunk.
- Engine quirks (VSEssentials `TreeGen`, same in 1.22.7 and 1.23.0-pre4):
  - Every trunk uses `trunks[0]`'s `dieAt` and `widthloss`; per-trunk values in JSON do nothing.
  - `growBranch` stops when `getBlockId` returns 0. `TrunkColumn` returns 0 below its minimum width,
    which ends a column cleanly instead of leaving a pillar of leaves.
  - More than one trunk sets `wideTrunk`, which makes the tree grow through solid blocks.
  - Only redwood has `logsection` blocks and `logquad` has no grown variant, so extra columns use plain
    grown logs.
- Branch shortening can't narrow `himalayanbirch`, `japanesemaple`, `oldenglishoak` or `vineykapok`
  (their width comes from leaning or forked trunks). Kapok aims at a 20 m crown: 30 m cost over ten times
  the blocks.

## Data flow for the defaults

```
calibrate.py  -> tools/factors.json --+
                                      +--> gen_defaults.py --> src/Defaults.cs (generated, don't edit)
calibrate_widths.py -> tools/widths.json -+
```

`tools/sim.py` is a Python port of `TreeGen.growBranch` used by the calibrators. `tools/EngineCheck`
runs the real game code and is the source of truth when the two disagree.
