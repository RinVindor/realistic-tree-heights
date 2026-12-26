# Mod internals and engine quirks

Stable reference for anyone changing `src/`. Player-facing behaviour is in `../../README.md`; this file
is the why behind the code.

## How the patch works

- Server-side `ModSystem` (`src/RealisticTreeHeightsModSystem.cs`). Clients need the mod too (`side` Universal, `requiredOnClient`): for
  the added woods' textures, shapes and names, and since 0.9.0 for the class of the branch blocks (`src/TreeBranch.cs`), the only code that
  runs there.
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

## Shapes (`RealisticShapes`)

- `src/Shapes.cs` changes the branching of generators that look wrong at real size. Order per generator:
  `Scale` (height), `ShapeBeforeWidths`, `ApplyWidths`, `ShapeAfterWidths`. Trunk changes go before
  widths so trunk columns copy the reshaped main trunk; anything that depends on the crown factor goes
  after.
- A shape only applies if the config still has the vanilla layout it was made for (`Shapes.Fits`), so a
  tree another mod rebuilt is left alone.
- **Own generators.** With `RealisticShapes`, `ReplaceGenerators` swaps the generators listed in
  `OwnGenerators` (`game:willow` -> `WillowGenerator`, `game:englishoak` -> `OakGenerator`) in
  `sapi.World.TreeGenerators` after scaling. Both derive from `OwnTreeGenerator`, which does the placing and
  the forest floor; a subclass only returns block offsets and kinds from `Shape`. A config height or crown
  factor other than the default scales the tree by its ratio to the default. The willow: It builds the
  tree geometrically (trunk, Bezier limbs, a half-ellipsoid crown of leaves, curtains), takes block ids
  from the willow config (`topLeavesBlockId` via reflection; 1.22.x lacks it), only places into air,
  replaceable blocks or (for logs) leaves, and calls the internal `ForestFloorSystem` methods by
  reflection for the forest floor. `/wgen tree willow` uses it too. The oak (`OakGenerator`): short trunk,
  3-5 main limbs grown as steered random walks towards targets in the crown (so they twist), each forking
  2-3 times, 1-2 near-level low limbs off the trunk, and leaf clumps over the top and sides of a flattened
  dome whose reach varies with direction; leaves, branchy leaves and logs from the englishoak config
  (works on 1.22.7 and 1.23). The TreeGen shape below is the
  fallback if the willow can't be read.
- **Chopping.** `ItemAxe.FindTree` goes from the cut through touching blocks of the same
  `treeFellingGroupCode`, never from leaves back to branchy leaves or from either back to logs, takes at most
  about 2500 blocks, and only goes sideways twice as far as it is above the cut. It finds leaves by a number:
  the game gives each tree one of seven (`leaves-grown1-oak` to `leaves-grown7-oak`). Leaves without a number
  (`leaves-grown-oak`, what `treeBlocks.leavesBlockId` holds) stay in the air. So `OwnTreeGenerator` picks a
  number per tree and `JoinToTrunk` turns logs not joined to the trunk by logs into branchy leaves, and
  branchy leaves not joined to a log into plain ones. Oak limbs also stay above the axe's sideways limit.
  A new generator gets this from the base class; add it to the chop test in EngineCheck.
- **Slim branches (`SlimBranches`).** `treebranch-{wood}-{size}-{parent}`: one straight piece of wood from the
  block's centre to the centre of the block it grows from (26 directions, `d`/`une`/...; five sizes in sixteenths). No block
  entity, unlike fruit trees. `SlimLimbs` turns limb paths into chains of them, never thicker than the piece before.
  - Collision: the game only asks a block about the space inside it, so `BlockTreeBranch` adds the near half of every branch
    that grows from it, by looking at its neighbours. Slopes are quarter-block steps, under the player's step height (0.6).
  - Chopping: same felling group as the oak, and `treeFellingGroupSpreadIndex` falls with size, so the axe goes from thick to
    thin only and a crown that touches the next oak doesn't take that oak's trunk.
  - Material: 8/16 and thicker is Wood; 6 and 4 are Leaves, so the axe wears less and the game's own trunks can grow through.
    `leavesbranchy` has a full solid cube, plain leaves none; the slim oak uses only plain ones.
  - The blocks exist for every wood in the game's list (`loadFromProperties`), mangroves and other mods' woods included. Names:
    `WOODS` in `tools/gen_branches.py`. No branch may have a spread index above 3, the lowest of the grown logs, or the axe stops at the trunk.
  - Seeds: `SEEDS` in `tools/gen_branches.py` copies the game's chances for branchy leaves, which these blocks replace. Compare it with
    `blocktypes/plant/leaves/branchy.json` on a new game version.
  - The mod's own generators call `SlimLimbs` themselves. Every other tree is wrapped in `SlimTreeGenerator`, a copy of
    `TreeGen.growBranch` (same steps, same random numbers) that keeps each limb's path. Compare it with the game's code on a new game
    version. `AddSlimBranches` runs last, because the added species need the game's own `TreeGen` (`SlimTreeGenerator.Unwrap`).
  - A limb is wood for 80% of the game's logs and branchy leaves, and at least half its length; the rest is plain leaves. The top of a
    trunk below log width is a limb too, and so is one of several trunks once it is 2 blocks from its foot.
  - Shinobi Arts (the user's other mod) lands players on these: it relies on the `treebranch-` code, the two felling attributes
    (index 2 or more from 6/16 up), and collision boxes that aren't a full cube. Keep them stable.
- Willow TreeGen shape (fallback, 1.23 only). Vanilla willow: four trunks, `branchSpacing` 0 and
  `branchWidthLossMul` 0.5, so each trunk ends in one ring of 10+ level limbs at half its length; made
  taller, that is a pole with an umbrella. The shape makes the trunks leaders (3 limbs per 0.12 of length,
  width x0.9 per limb), starts limbs at 0.55 rad from vertical bending outwards (`angleVertEvolve` linear
  1.1), and grows the hanging branches (branches[1], `gravityDrag` 2) from 30% out each limb, wider towards
  the tip (`branchWidthMultiplierEvolve` linear 3 from 0.3), at 1.3x vanilla length whatever the crown
  factor.
- `tools/sim.py` doesn't model shapes. EngineCheck does, so the willow's fallback factors are calibrated like the rest.

## Added species (`src/NewTrees.cs`, `src/ConiferGenerator.cs`)

- `AddNewTrees` registers `game:sugi`, `game:hinoki`, `game:momifir` and
  `game:giantsequoia` after every `LoadTreeGenerators`, with the forest floor of `redwoodpine`
  or `fir` and their own wood (below). They sit in the `game` domain because `/wgen tree` only looks there.
- Worldgen: a postfix on the internal `WgenTreeSupplier.LoadTrees` appends their `TreeVariant`s to
  `treeGenProps.TreeGens`. A species with `AddedTrees` 0 is left out of the list, because the game still
  picks a tree of weight 0 when nothing else fits.
- `SuitabilitySizeBonus` is 0 on purpose: the game's bonus depends on spawn weight, so with it a rare tree
  always comes out larger than `MaxSize`. Size 1 is a tree of `TypicalHeight`.
- They grow whatever `RealisticShapes` says (there is no vanilla shape to go back to).
- To add another conifer: one entry in `NewTrees.All`, a wood (below), plus `factors.json` (1.0) and `widths.json` (`crown` 1.0,
  `crownWidth`, `typicalSize`), regenerate `Defaults.cs`, add it to `AddedTrees`. EngineCheck covers it by itself. Calibrating
  leaves these entries alone.

## Mangroves (`src/MangroveGenerator.cs`, `src/MangroveCoast.cs`)

- Entries in `NewTrees.All` with a `MangroveForm`. Every added species' form is a `TreeForm` that creates its own
  `AddedTreeGenerator`, so a new kind of tree needs a form, a generator and an entry.
- The game's tree pass skips ground with fertility 0. The sea floor and beaches are sand (0), lake beds are mostly
  `muddygravel` (30), so vanilla never plants a tree in the sea. `MangroveCoast` is the mod's own Vegetation pass for the sea
  coast; the red mangrove's `TreeVariant` (habitat Water) covers fresh water through the game's list. The game's own
  water trees stop at 24 C. `CoastOnly` keeps the black mangrove out of that list.
- `MangroveCoast` leaves a chunk at once if the region's `OceanMap` is 0 around it. It skips sandy beaches
  (`BeachMap` over 0.5, as in `GenBlockLayers.GenBeach`) and asks `GenVegetationAndPatches.patchMod` (private, by reflection)
  so nothing grows into story locations. 1.23 has a separate `SeedWorldgen`, read by reflection because 1.22 lacks it.
- `OwnTreeGenerator.ShapeAt` lets a tree adapt to its place (water depth); `AfterPlacing` runs once its blocks are in.
- EngineCheck's `MangroveCheck` grows them in a small sea; `ENGINECHECK_DUMP=<folder>` writes the blocks as CSV for drawing.

## Spacing (`CrownSpacing`)

- `src/Spacing.cs`. Worldgen trees come from `GenVegetationAndPatches.genTrees` (VSEssentials): about
  `treesPerChunk` (gaussian 70 +- 40) random spots per chunk, each kept with chance forest^2, no spacing check.
- Hook: a Harmony postfix on `WgenTreeSupplier.GetRandomGenForClimate` (big, so not inlined; the one-line
  `GetRandomTreeGenForClimate` and `TreeGenInstance.GrowTree` could be inlined, so they aren't patched).
  When `gens` is `treeGenProps.TreeGens` (not shrubs) it wraps the returned instance's `treeGen` in a
  `SpacedTree`, which grows the tree only if `TryReserve` finds room. `sapi.World.TreeGenerators` is
  untouched, so saplings and `/wgen tree` work as before, and the mod's own generators (willow, oak) are spaced too.
- Rule (0.4.2): skip if distance < `CrownSpacing` x (0.5 + 0.5u) x 2 x min(r_new, r_old), u random per new
  tree from the worldgen random. 0.4.1 used `CrownSpacing` x (r_new + r_old) at 0.8: user found it too sparse
  and too even. Default 0.55 matches European old-growth medians (~340 trees/ha, ~75 large); a config still at
  0.8 is reset to the new default on load.
- Radius = `Defaults.CrownWidths` (EngineCheck crown medians with the mod applied, `crownWidth` in
  `tools/widths.json`) / 2 x size / `TypicalSizes`, times configured/default crown factor. Unknown
  generators: 10 blocks wide. Re-measure `crownWidth` when crown factors or shapes change; a new species
  generator needs its own entry.
- Positions live in memory per chunk (last 16384 chunks), so chunks from an earlier session are unknown.

## Changing a default


The config file stores every default it was first written with (`Generators`, `CrownFactors`,
`TrunkDiameters`), so a new default never reaches an existing install by itself. When you change one,
add the old value to `SupersededDefaults` in `RealisticTreeHeightsModSystem.cs`: on load, a config value
still equal to the old default is updated, and a value the player chose is kept. This runs once per file
(`ConfigVersion`), so raise `CurrentConfigVersion` too. The existing rows are for version 0 files: give new
rows their own `ConfigVersion < n` step in `UpdateConfig`, or a player's later choice gets overwritten. (0.2.2 shipped the willow
shape without this at first, and the user's world kept the old willow factors.)

## Data flow for the defaults

```
targets.json --+
               +--> EngineCheck calibrate --> sizes.json, factors.json, widths.json --> gen_defaults.py --> src/Defaults.cs
game files   --+                                                                        (generated, don't edit)
```

**Tree sizes.** Worldgen's size roll is MinSize to MaxSize plus a bonus of `SuitabilitySizeBonus` x (0.7 - suitability x
weight / 100) / 0.7 (`WgenTreeSupplier.GetRandomGenForClimate`), so rare trees nearly always get the full bonus.
`tools/sizes.json` holds the sizes that code gives, averaged over 1.22.7 and 1.23. Never assume a size formula in a tool: draw from it.

`tools/sim.py` is a Python port of `TreeGen.growBranch` for quick experiments. `tools/EngineCheck`
runs the real game code and is the source of truth when the two disagree.

## Added woods (`src/AddedWood.cs`, `assets/`, `tools/gen_wood.py`)

- A server `ModSystem` at order 0.1: after JSON patches (0.05), before the game reads blocks and items (0.2). It edits the loaded
  assets in memory. `worldproperties/block/wood.json` gets the added woods; most wood blocks follow from that list.
- Files that name woods one by one (40 in 1.22.7, 80 in 1.23.0-pre4) get an entry per wood wherever they name its **kin** (`AddedWood.Woods`: ebony for the mangroves, redwood for the conifers), by rule:
  object keys, texts in lists, creative stacks, and `|redwood|` in `@` regular expressions. That avoids a set of JSON patches per game version.
  Only the game's own domain is edited. Skipped: clutter, clothes, loot, redwood's quarter trunks (`logsection`) and
  the recipes for them, and the maps where the kin's value doesn't suit (`SkippedMaps`). Seed chance and growth time follow `SeedKin`.
- Saplings: `treeGenByType` gets the wood's own code, so a wood must be named after its tree.
- Momi fir also gets the game's resin logs, by the same rule with pine as kin, in that one file. The conifers' branchy leaves use redwood's shapes with their own textures.
- Entries go **before** the kin's, because in `...ByType` maps the first match wins.
- The blocks are in the `game` domain (`game:log-grown-redmangrove-ud`), as those files are. Textures must exist at the
  paths the kin has in the client install (`assets/survival/textures`); check that on a new game version. The server install has no textures.
- `tools/gen_wood.py` draws the textures from scratch (never copy the game's art) and takes the name keys from both versions' `en.json`; run it again on a new game version,
  or new items made of these woods show a raw key as their name.
- `NewTrees.Species.Wood` names the wood; `WithOwnWood` falls back to the source tree's blocks with a warning if the blocks are missing.
- Tannin: `assets/realistictreeheights/recipes/barrel/mangrovetannin.json`, a copy of the oak recipes' amounts.
- To add a wood: a row in `AddedWood.Woods`, one in `gen_wood.py`, one in `gen_branches.py` (name and seed chance), and `Wood` in `NewTrees.All`. To check it, start a server and compare
  the blocks and items that have the kin's name with those that have the new wood's.
