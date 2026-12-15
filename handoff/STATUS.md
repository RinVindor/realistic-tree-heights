# Status

Updated 2026-12-15. Update this file at the end of every session.

## Versions

| Version | Date | Contents |
| --- | --- | --- |
| 0.1.0 | 2026-12-14 | Realistic heights for all vanilla trees, unknown-generator scaling, compensation for other tree mods |
| 0.2.0 | 2026-12-15 | `RealisticWidths` (on by default): wider crowns via `CrownFactors`, thick trunks via `TrunkDiameters` |
| 0.2.1 | 2026-12-15 | 2x2 trunks hold until halfway into the crown |
| 0.2.2 | 2026-12-15 | `RealisticShapes` (on by default): willow reshaped to a short trunk under a domed weeping crown (`src/Shapes.cs`); willow factors hand-set (height 1.5, crown 2.5) |
| 0.2.3 | 2026-12-15 | Existing configs pick up changed defaults (`SupersededDefaults`); 0.2.2 in game still used the old willow factors from the saved config |

Both zips are in `/mnt/project-files/realistic-tree-heights/`. `main` is at 0.2.0.

## Verified

- EngineCheck numbers in `tools/calibration.md` (300 trees per generator). Those were taken with the
  1.23.0-pre3 files, which match 1.22.7 for tree generation. Rerun against 1.22.7 and 1.23.0-pre4 when
  next touching heights.

## Open

- 0.2.2 willow shape: checked with EngineCheck on 1.23.0-pre4 only (no willow in 1.22.7). Waiting on the
  user's in-game look at it; tune `Shapes.WillowStructure` if it still looks off.

- Re-verify heights and widths against 1.23.0-pre4 specifically.
- No mod portal release yet; that's the user's call.
