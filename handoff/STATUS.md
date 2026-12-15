# Status

Updated 2026-12-15. Update this file at the end of every session.

## Versions

| Version | Date | Contents |
| --- | --- | --- |
| 0.1.0 | 2026-12-14 | Realistic heights for all vanilla trees, unknown-generator scaling, compensation for other tree mods |
| 0.2.0 | 2026-12-15 | `RealisticWidths` (on by default): wider crowns via `CrownFactors`, thick trunks via `TrunkDiameters` |

Both zips are in `/mnt/project-files/realistic-tree-heights/`. `main` is at 0.2.0.

## Verified

- EngineCheck numbers in `tools/calibration.md` (300 trees per generator). Those were taken with the
  1.23.0-pre3 files, which match 1.22.7 for tree generation. Rerun against 1.22.7 and 1.23.0-pre4 when
  next touching heights.

## Open

- Re-verify heights and widths against 1.23.0-pre4 specifically.
- No mod portal release yet; that's the user's call.
