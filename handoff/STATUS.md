# Status

Updated 2026-12-23. Update this file at the end of every session.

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
| 0.5.0 | 2026-12-23 | Four added species: sugi, hinoki, momi fir, giant sequoia (`src/NewTrees.cs`, `src/ConiferGenerator.cs`), in worldgen and `/wgen tree`; `AddedTrees` config. Built on 0.4.3 |
| 0.4.3 | 2026-12-23 | The mod's oaks and willows fall in one piece when chopped: numbered leaves per tree, no logs hanging from leaves. Chop test in EngineCheck |
| 0.4.0 | 2026-12-17 | Own English oak generator (`src/OakGenerator.cs`): short trunk, heavy twisting limbs, broad lumpy crown about as wide as tall. Shared base `src/OwnTreeGenerator.cs`; willow output unchanged |
| 0.3.0 | 2026-12-16 | Own willow generator (`src/WillowGenerator.cs`) replaces the game's willow: short trunk, arching limbs, domed crown, hanging curtains. User chose this over voxelized 3D models or more TreeGen tuning |

Zips are in `/mnt/project-files/realistic-tree-heights/`. `main` is at 0.4.1. PR #9 (0.4.2, looser old-growth spacing, default `CrownSpacing` 0.55) is open.

## Verified

- EngineCheck numbers in `tools/calibration.md` (300 trees per generator). Those were taken with the
  1.23.0-pre3 files, which match 1.22.7 for tree generation. Rerun against 1.22.7 and 1.23.0-pre4 when
  next touching heights.

## Open

- 0.5.0 added species: EngineCheck passes on 1.22.7 and 1.23.0-pre4, and dedicated servers of both versions generated
  terrain with them without errors. Nobody has looked at them in game yet. They have no wood or seeds of their own (they drop
  redwood or pine seeds); that would need new blocks and make the mod a required client download, so it's the user's call.

- 0.4.1 spacing: checked with EngineCheck on 1.23.0-pre4 (patch applies, placement simulation). Waiting on the
  user's look at a new world. 1.22.7 has the same `GetRandomGenForClimate` signature but wasn't built against.

- 0.4.3 chopping: checked with the game's own axe code on 1.22.7 and 1.23.0-pre4 (`tools/calibration.md`), not
  in game. Trees grown by an older version keep their old leaves. About 1 oak in 5 is over the axe's limit of
  2500 blocks, so part of its crown is left to decay; chopping a typical mod oak takes about 3x a vanilla oak.
- The mod's own generators still place no vines or moss, which the game's oak (both) and willow (moss) have.

- 0.3.0 willow generator: checked with EngineCheck on 1.23.0-pre4 only (no willow in 1.22.7). Waiting on
  the user's in-game look. Same approach could later cover other species (user's idea: match 3D models).

- 0.4.0 English oak generator: EngineCheck on 1.23.0-pre4, shape checked on 1.22.7 too. Waiting on the user's
  in-game look. `oldenglishoak` still uses the game's generator. Tree spacing / crowns merging is a separate thread.
- Re-verify heights and widths against 1.23.0-pre4 specifically.
- No mod portal release yet; that's the user's call.
