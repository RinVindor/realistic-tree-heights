# 02 Build loop: change, build, verify, hand to the user

The loop for every change to the mod or its numbers. Repeat steps 2 to 5 until the check passes.

## Inputs

| Source | File | Why |
| --- | --- | --- |
| How the mod works | [`../_shared/mod-internals.md`](../_shared/mod-internals.md) | Before touching `src/` |
| Environment | [`../_shared/environment.md`](../_shared/environment.md) | Where the zip goes, what you can't do on the PC |
| Last measured numbers | `../../tools/calibration.md` | Baseline to compare against |
| The code | `../../src/`, `../../tools/` | What you're changing (load only the files you need) |

## Process

1. **Branch** from `origin/main` (or the branch your task names).
2. **Make the change.**
   - Code: edit `src/*.cs`.
   - Heights and crowns: change a target in `tools/targets.json`, then run EngineCheck (step 4) with
     `calibrate <other game folder>` after the sample count, for example `-- <1.23> 200 calibrate <1.22.7>` (about
     2 minutes). It rewrites `tools/sizes.json`, `tools/factors.json` and `tools/widths.json`, and keeps entries
     without a target. Copy the oak's and willow's crown medians into `crownWidth` by hand.
   - Then: `python3 tools/gen_defaults.py <vs>/assets/survival/worldgen/treegen tools/factors.json src/Defaults.cs tools/widths.json`.
     Never edit `src/Defaults.cs` by hand.
3. **Build:** `dotnet build -c Release -p:VintageStoryPath=<vs>`. Fix warnings you introduced.
4. **Verify with the real engine:**
   `cd tools/EngineCheck && dotnet run -c Release -p:VintageStoryPath=<vs> -- <vs> 300` (about 30 s).
   It exits with an error if a median height is off its target, a crown doesn't match the one spacing uses, the
   game's tree sizes have changed, or chopping one of the mod's own trees leaves part of it standing.
   Compare with `tools/calibration.md`. If the numbers changed on purpose, paste the new tables into
   `tools/calibration.md` and update the README tables that quote them. Watch for runaway trunks:
   any max height in the hundreds or thousands means a `widthlossCurve` trunk escaped (see internals).
5. **Check both game versions** when the change touches engine behaviour (reflection, Harmony, TreeGen):
   rebuild and rerun EngineCheck with the 1.23.0-pre5 files.
6. **Hand the zip to the user for an in-game test.**
   - Cloud session: copy `bin/RealisticTreeHeights_<version>.zip` to `/mnt/project-files/realistic-tree-heights/`,
     then into the user's `VintagestoryData/Mods` folder with the device tools.
   - You can't delete or overwrite files there. If a zip with the same mod id is already in `Mods`,
     give the new one a distinct name (for example `RealisticTreeHeights_0.2.1-test1.zip`) and ask the user
     to remove the old one, or the game loads two copies.
   - Tell the user to start a new world (old chunks don't change) and try `/wgen tree <name> <size>`.
     Their `server-main.log` (in `VintagestoryData/Logs`) shows one `[RealisticTreeHeights]` line per generator.
7. **Open or update the pull request** with what changed and the EngineCheck numbers.

## Outputs

| Artifact | Where |
| --- | --- |
| Code and data changes | `src/`, `tools/`, a branch and a PR |
| Updated measurements | `tools/calibration.md`, README tables |
| Test zip | `bin/`, project files, the user's `Mods` folder |

## Check

- Build succeeds on 1.22.7 (and 1.23.0-pre5 when engine behaviour is involved).
- EngineCheck shows no runaway trees, and medians match targets (heights within about 10%).
- The user has tried it in game, or the PR says plainly that nobody has yet.
- `handoff/STATUS.md` says what you did and what's still open.
