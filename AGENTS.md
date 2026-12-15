# AGENTS.md: entry point for agents

**New here? Read the handoff kit first: [`handoff/CONTEXT.md`](handoff/CONTEXT.md).** It explains how this
repo is organised for agents (ICM), how to set up your first session, and the build loop.

## Where am I

Realistic Tree Heights, a server-side Vintage Story code mod (C#, .NET 10). It makes trees grow to
real height (1 block = 1 m) and, with `RealisticWidths`, closer to real trunk and crown widths.
Targets Vintage Story 1.22.7 and 1.23.0-pre4. Player-facing docs are in [`README.md`](README.md).

## Where things live

| Path | What it is |
| --- | --- |
| `src/` | The mod. `RealisticTreeHeightsModSystem.cs` is the Harmony patch, `Defaults.cs` is generated. |
| `tools/` | Python simulator and calibrators, `EngineCheck/` (runs the game's real TreeGen). |
| `tools/calibration.md` | Latest measured heights and widths. |
| `handoff/` | The agent handoff kit: guides, stage contracts, shared facts, status. |

## Where to go for a task

| Task | Read |
| --- | --- |
| First session in this repo | [`handoff/01_first-session/CONTEXT.md`](handoff/01_first-session/CONTEXT.md) |
| Change code, factors or widths | [`handoff/02_build-loop/CONTEXT.md`](handoff/02_build-loop/CONTEXT.md) |
| Ship a new version | [`handoff/03_release/CONTEXT.md`](handoff/03_release/CONTEXT.md) |
| How the mod works inside | [`handoff/_shared/mod-internals.md`](handoff/_shared/mod-internals.md) |
| What's done and what's open | [`handoff/STATUS.md`](handoff/STATUS.md) |

## Rules that always apply

- Never hand-edit `src/Defaults.cs`; regenerate it with `tools/gen_defaults.py`.
- Never use the old 1.23.0-pre3 install. Check against 1.22.7 and 1.23.0-pre4.
- You can add files to the user's `VintagestoryData/Mods` folder but not delete them. Ask the user to
  remove old zips.
- Work on a branch and deliver through a pull request.
