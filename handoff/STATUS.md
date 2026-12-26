# Status

Updated 2026-12-25. Update this file at the end of every session.

## Versions

| Version | Date | Contents |
| --- | --- | --- |
| 0.1.0 | 2026-12-14 | Realistic heights for all vanilla trees, unknown-generator scaling, compensation for other tree mods |
| 0.2.0 | 2026-12-15 | `RealisticWidths` (on by default): wider crowns via `CrownFactors`, thick trunks via `TrunkDiameters` |
| 0.2.1 | 2026-12-15 | 2x2 trunks hold until halfway into the crown |
| 0.2.2 | 2026-12-15 | `RealisticShapes` (on by default): willow reshaped to a short trunk under a domed weeping crown (`src/Shapes.cs`); willow factors hand-set (height 1.5, crown 2.5) |
| 0.2.3 | 2026-12-15 | Existing configs pick up changed defaults (`SupersededDefaults`); 0.2.2 in game still used the old willow factors from the saved config |
| 0.4.2 | 2026-12-17 | Spacing loosened after the user found 0.4.1 too sparse and even: random tolerance per tree, spaced by the smaller crown, default 0.55 (~340 trees/ha, ~80 big, as in European old growth) |
| 0.4.1 | 2026-12-17 | `CrownSpacing` (default 0.8): worldgen trees spaced by crown size (`src/Spacing.cs`). Dense forest goes from about 680 to 115 trees per ha. User noticed real-size crowns merging |
| 0.11.0 | 2026-12-25 | Sugi, hinoki, momi fir and giant sequoia have their own wood, leaves, seeds and saplings, as the mangroves do (`src/AddedWood.cs`, which was `MangroveWood.cs`). Tree shapes unchanged |
| 0.10.1 | 2026-12-25 | For 1.23.0-pre5: names for the mangrove pans and windmill sails, and slim branches drop seeds as often as the game's branchy leaves (they gave 5% for every species). No code change |
| 0.11.2 | 2026-12-26 | A factor of 1.0 no longer means "keep the game's own tree" (user's call: the mod's trees should be the only ones). Config files with such values go back to the defaults once (`ConfigVersion` 2) |
| 0.10.0 | 2026-12-24 | `SlimBranches` for every species with limbs, the added species and other mods' trees too (`src/SlimTreeGenerator.cs`). Heights and crowns unchanged |
| 0.9.0 | 2026-12-24 | `SlimBranches` (on by default): the English oak has slim branch blocks to stand on and jump between, and a full-width trunk for two thirds of its height (`src/TreeBranch.cs`, `src/SlimLimbs.cs`). The user picked this shape from a 3D concept, for branch jumping in their Shinobi Arts mod |
| 0.8.0 | 2026-12-24 | The mangroves have their own wood, leaves, seeds and saplings (`src/MangroveWood.cs`, now `src/AddedWood.cs`; `tools/gen_wood.py`), and their logs make tannin. Players now need the mod too. Built on 0.7.0 |
| 0.7.0 | 2026-12-24 | Red and black mangroves (`src/MangroveGenerator.cs`, `src/MangroveCoast.cs`): warm sea coasts, and red ones in tropical fresh water. Built on 0.6.0 |
| 0.6.0 | 2026-12-23 | Heights and crowns recalibrated to the sizes worldgen really gives (many were 10-60% too tall in game, a few too short). Calibration now runs in EngineCheck, which fails when a height is off. `ConfigVersion`: old defaults in a config file are updated once |
| 0.5.0 | 2026-12-23 | Four added species: sugi, hinoki, momi fir, giant sequoia (`src/NewTrees.cs`, `src/ConiferGenerator.cs`), in worldgen and `/wgen tree`; `AddedTrees` config. Built on 0.4.3 |
| 0.4.3 | 2026-12-23 | The mod's oaks and willows fall in one piece when chopped: numbered leaves per tree, no logs hanging from leaves. Chop test in EngineCheck |
| 0.4.0 | 2026-12-17 | Own English oak generator (`src/OakGenerator.cs`): short trunk, heavy twisting limbs, broad lumpy crown about as wide as tall. Shared base `src/OwnTreeGenerator.cs`; willow output unchanged |
| 0.3.0 | 2026-12-16 | Own willow generator (`src/WillowGenerator.cs`) replaces the game's willow: short trunk, arching limbs, domed crown, hanging curtains. User chose this over voxelized 3D models or more TreeGen tuning |

Zips are in `/mnt/project-files/realistic-tree-heights/`. `main` is at 0.11.2 (the 0.11.1 zip was an early build without the conifer woods: don't use it).

## Verified

- EngineCheck numbers in `tools/calibration.md` (300 trees per generator), on 1.22.7 and 1.23.0-pre4.
- 1.23.0-pre5 (2026-12-25): the game's tree code is identical to pre4. EngineCheck passes, and a pre5 server grew every species and
  generated 441 chunk columns with no errors that a server without the mod doesn't have.

## Open

- 0.9.0 slim oak: the user tried it in game with Shinobi Arts 0.106.1 (87 leaps landed) and said it looks solid.
- 0.10.0 slim branches on the other species: EngineCheck passes on 1.22.7 and 1.23.0-pre4, and servers of both versions grew every
  species, by worldgen too. Not seen in the game client yet. Firs have dense whorls, so walking along their limbs is often blocked.

- 0.5.0 added species: EngineCheck passes on 1.22.7 and 1.23.0-pre4, and dedicated servers of both versions generated
  terrain with them without errors. Nobody has looked at them in game yet.
- 0.11.0 own wood for those four (the user asked for it on 2026-12-25): EngineCheck passes on 1.22.7 and 1.23.0-pre5. On servers of both,
  each wood had a version of all 401 redwood blocks and items (quarter trunks and clothes aside), every texture and shape was found, and saplings
  grew into their own species. The mangroves' blocks came out the same as in 0.10.1. The look in the game client is unchecked.

- 0.4.2 spacing: EngineCheck on 1.23.0-pre4 only. Waiting on the user's look at a new world.

- 0.4.3 chopping: checked with the game's own axe code on 1.22.7 and 1.23.0-pre4 (`tools/calibration.md`), not
  in game. Trees grown by an older version keep their old leaves. About 1 oak in 5 is over the axe's limit of
  2500 blocks, so part of its crown is left to decay; chopping a typical mod oak takes a bit under 2x a vanilla oak.
- The mod's own generators still place no vines or moss, which the game's oak (both) and willow (moss) have.

- 0.3.0 willow generator: checked with EngineCheck on 1.23.0-pre4 only (no willow in 1.22.7). Waiting on
  the user's in-game look. Same approach could later cover other species (user's idea: match 3D models).

- 0.4.0 English oak generator: EngineCheck on 1.23.0-pre4, shape checked on 1.22.7 too. Waiting on the user's
  in-game look. `oldenglishoak` still uses the game's generator. Tree spacing / crowns merging is a separate thread.
- 0.6.0 heights: medians are on target, but the largest trees still go past real records (redwood: about 1 in 15 over 116 m).
  Planted saplings are sized 0.6 to 1.1 by the game, so they now grow a bit shorter than wild trees of the rarer species.
- No mod portal release yet; that's the user's call.
