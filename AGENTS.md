# AGENTS.md: entry point for agents

**New here? Read the handoff kit first: [`handoff/CONTEXT.md`](handoff/CONTEXT.md).** It explains how this
repo is organised for agents (ICM), how to set up your first session, and the build loop.

## Where am I

Realistic Tree Heights, a Vintage Story code mod (C#, .NET 10, Harmony). Trees grow on the server; clients need it too, for its blocks. It makes trees grow
to real height (1 block = 1 m) and, with its options on (the defaults):

- `RealisticWidths`: wider crowns and trunks wider than one block for big species;
- `RealisticShapes`: the mod's own generators for the weeping willow and the English oak, whose vanilla
  shapes look wrong at real size;
- `SlimBranches`: limbs are slim branch blocks that players can stand on;
- `CrownSpacing`: worldgen trees spaced by crown size, toward real forest density.

Targets Vintage Story 1.22.7 and 1.23.0-pre5. Player-facing docs, with every config option and the
measured tables, are in [`README.md`](README.md). The version is in `modinfo.json`.

## Where things live

| Path | What it is |
| --- | --- |
| `src/RealisticTreeHeightsModSystem.cs` | Entry point: Harmony patches, height scaling, widths, swapping in the own generators, config load, `SupersededDefaults` |
| `src/TreeHeightConfig.cs` | Config file schema (`ModConfig/realistictreeheights.json`) |
| `src/Defaults.cs` | Built-in factor tables. **Generated** by `tools/gen_defaults.py`; never edit by hand |
| `src/TrunkColumn.cs`, `src/MainTrunk.cs` | Extra trunk columns for thick trunks |
| `src/Shapes.cs` | Reshapes the game's own generator config (willow fallback) |
| `src/OwnTreeGenerator.cs` | Base class for the mod's own generators (placing, forest floor) |
| `src/WillowGenerator.cs`, `src/OakGenerator.cs` | The willow and English oak generators |
| `src/TreeBranch.cs`, `src/SlimLimbs.cs`, `src/SlimTreeGenerator.cs` | The slim branch block, turning limb paths into chains of it, and growing the game's own trees with it. Block file and shapes are **generated** by `tools/gen_branches.py` |
| `src/NewTrees.cs`, `src/ConiferGenerator.cs` | The species the mod adds (sugi, hinoki, momi fir, giant sequoia) and their generator |
| `src/MangroveGenerator.cs`, `src/MangroveCoast.cs` | The mangroves, and the pass that plants them along the sea |
| `src/AddedWood.cs`, `assets/` | The added species' own woods: added to the game's wood files at start-up. Textures, shapes and names are **generated** by `tools/gen_wood.py` |
| `src/Spacing.cs` | `CrownSpacing`: skips worldgen trees too close to an earlier one |
| `tools/` | Python simulator and calibrators; `EngineCheck/` runs the game's real `TreeGen` code |
| `tools/calibration.md` | Latest measured heights and widths |
| `handoff/` | The agent handoff kit: stage contracts, shared facts, status |

## Where to go for a task

| Task | Read |
| --- | --- |
| Review or audit the code (no build needed) | This file, then [`handoff/_shared/mod-internals.md`](handoff/_shared/mod-internals.md) and the README |
| First session in this repo (set up a build) | [`handoff/01_first-session/CONTEXT.md`](handoff/01_first-session/CONTEXT.md) |
| Change code, factors or widths | [`handoff/02_build-loop/CONTEXT.md`](handoff/02_build-loop/CONTEXT.md) |
| Ship a new version | [`handoff/03_release/CONTEXT.md`](handoff/03_release/CONTEXT.md) |
| Game versions, paths, the user's PC | [`handoff/_shared/environment.md`](handoff/_shared/environment.md) |
| What's done and what's open | [`handoff/STATUS.md`](handoff/STATUS.md) and the open pull requests |

## Reviewing

The game DLLs aren't in the repo, so a reviewer without a Vintage Story install can read the code but
can't build it. Things that are easy to get wrong here, worth checking first:

- Reflection on private game fields (`TreeGen.config`, `topLeavesBlockId`, `ForestFloorSystem`): each must
  fail safe (log and leave trees alone) if a game update renames it.
- Differences between 1.22.7 and 1.23 (1.22.7 has no willow and no `topLeavesBlockId`).
- Runaway trunks: a `widthlossCurve` below 1 can grow a trunk to the engine's 5000-block cap.
- Changed defaults without a matching `SupersededDefaults` row never reach existing installs.
- Worldgen cost: blocks per tree and per-tree time, since big trees slow world generation.
- Trees are judged against real species (heights, crown widths, forest density); the sources and targets
  are in the README and `tools/targets.json`.

Report findings as an issue or a PR comment rather than pushing to `main`.

## Rules that always apply

- Never hand-edit `src/Defaults.cs`; regenerate it with `tools/gen_defaults.py`.
- Never use the old 1.23.0-pre3 install. Check against 1.22.7 and 1.23.0-pre5.
- Never commit game DLLs or game assets.
- When you change a default in `Generators`, `CrownFactors` or `TrunkDiameters`, add the old value to
  `SupersededDefaults` and raise `CurrentConfigVersion`.
- You can add files to the user's `VintagestoryData/Mods` folder but not delete them. Ask the user to
  remove old zips.
- Work on a branch and deliver through a pull request.
- Keep this file short: it routes, it doesn't explain. Facts go in their one home under `handoff/`.
