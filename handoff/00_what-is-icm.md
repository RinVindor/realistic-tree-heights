# What ICM is, and how this repo uses it

**ICM, Interpretable Context Methodology**, is a way to organise work for AI agents with plain folders
and Markdown instead of an agent framework. It was written up by Jake Van Clief and David McDermott
([paper, arXiv:2603.16021](https://arxiv.org/abs/2603.16021),
[reference repo](https://github.com/RinDig/Interpretable-Context-Methodology)). The idea is that one
agent, reading the right files at the right moment, can do multi-step work that would otherwise need
several agents and an orchestrator. The folder structure does the orchestration.

## The core ideas

- **One folder, one job.** Each stage folder handles one step and says so in its own `CONTEXT.md`.
- **Numbering is order.** `01_`, `02_`, `03_` run in that order.
- **Every stage has a contract.** Its `CONTEXT.md` has four parts: Inputs (exact files to read),
  Process (steps), Outputs (what it writes, where) and Check (how you know it worked, before moving on).
- **Layered context.** Read only what you need, from the top down, and stop once you have enough:

  | Layer | File | Question it answers |
  | --- | --- | --- |
  | 0 | `AGENTS.md` (and `CLAUDE.md`, which points to it) | Where am I? |
  | 1 | `handoff/CONTEXT.md` | Where do I go? |
  | 2 | `handoff/0N_*/CONTEXT.md` | What do I do? |
  | 3 | `handoff/_shared/*`, `README.md`, `tools/calibration.md` | What rules and facts apply? |
  | 4 | Source files, build output, logs | What am I working on? |

- **Factory vs. product.** Stable reference material (layer 3: how the engine works, where the game is,
  calibration targets) is kept apart from what each run produces (layer 4: code changes, zips, numbers).
- **Plain text, one home per fact.** Each fact lives in one file; other files link to it.
- **Status lives on disk.** What is done and open is in `handoff/STATUS.md`, not in anyone's memory.

## How this repo bends it

ICM was designed for content pipelines whose stages write to `output/` folders. Here the product is
code, so stages write to the repo itself (`src/`, `tools/`), to `bin/` (the mod zip, ignored by git) and
to a pull request. There are no `output/` folders. The checks are mostly scripts (`dotnet build`,
`EngineCheck`) plus one human check: the user tries the zip in game.

## Keeping the kit honest

When you learn something a later agent would otherwise have to rediscover, put it in its one home:
engine facts in `_shared/mod-internals.md`, paths and access in `_shared/environment.md`, progress in
`STATUS.md`, a changed step in the stage's `CONTEXT.md`. Keep `AGENTS.md` short: it routes, it doesn't
explain.
