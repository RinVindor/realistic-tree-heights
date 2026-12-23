# Handoff kit: start here

This folder lets an agent with no memory of earlier sessions pick up work on the mod. It follows
ICM (Interpretable Context Methodology): the folders are the workflow, and each one says what it
reads, what it does, what it writes and how it is checked.

## Read in this order

1. [`00_what-is-icm.md`](00_what-is-icm.md): what ICM is and how this repo uses it. Read once.
2. [`STATUS.md`](STATUS.md): what is done, what is open, and the last verified numbers.
3. The stage for your task:

| Stage | When | Contract |
| --- | --- | --- |
| 01 First session | Your session can't build yet (no .NET SDK or no game DLLs) | [`01_first-session/CONTEXT.md`](01_first-session/CONTEXT.md) |
| 02 Build loop | Any change to `src/` or `tools/`, or new factors | [`02_build-loop/CONTEXT.md`](02_build-loop/CONTEXT.md) |
| 03 Release | A change is merged and the user wants a new version | [`03_release/CONTEXT.md`](03_release/CONTEXT.md) |

Stages run in number order. Skip 01 if `dotnet build` already works in your session.

## Shared reference (stable across sessions)

| File | Holds |
| --- | --- |
| [`_shared/mod-internals.md`](_shared/mod-internals.md) | How the patch works and the engine quirks it works around |
| [`_shared/environment.md`](_shared/environment.md) | Game versions, install paths, the user's PC, what an agent can and can't do there |

Load only what your stage's Inputs table lists.
