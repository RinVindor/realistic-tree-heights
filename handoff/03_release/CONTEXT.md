# 03 Release: ship a version

Run after the change is merged to `main` and the user wants a release.

## Inputs

| Source | File | Why |
| --- | --- | --- |
| Status | [`../STATUS.md`](../STATUS.md) | What's in this version |
| Manifest | `../../modinfo.json` | Version number |
| Player docs | `../../README.md` | Tables and notes players read |

## Process

1. Bump `"version"` in `modinfo.json` (semantic: patch for fixes, minor for new features or new defaults).
2. Make sure the README tables match `tools/calibration.md` and the version line names the game
   versions that were checked.
3. Build from `main`: `dotnet build -c Release -p:VintageStoryPath=<vs>`.
4. Copy `bin/RealisticTreeHeights_<version>.zip` to `/mnt/project-files/realistic-tree-heights/`
   (earlier releases are kept there) and, if the user wants it installed, to their `Mods` folder
   (stage 02, step 6 has the rules).
5. Update `handoff/STATUS.md`: new version, date, what it contains.
6. Deliver the version bump and STATUS update as a PR.

## Outputs

| Artifact | Where |
| --- | --- |
| Mod zip | `bin/`, project files, optionally the user's `Mods` folder |
| Version bump and status | a PR to `main` |

## Check

- The zip's `modinfo.json` carries the new version, and the zip holds the DLL, PDB, `modinfo.json` and `assets/`.
- The user confirms the release, or a mod portal upload, which only they do.
