# 01 First session: get to a working build

Run this once per new session or machine, until `dotnet build` works. Skip it if it already does.

## Inputs

| Source | File | Why |
| --- | --- | --- |
| Environment facts | [`../_shared/environment.md`](../_shared/environment.md) | Where the game is, what you can reach on the user's PC |
| Status | [`../STATUS.md`](../STATUS.md) | What the last session left open |
| Build file | `../../RealisticTreeHeights.csproj` | Which game DLLs it references |

## Process

1. **Read the status** and any open pull requests (`gh api repos/RinVindor/realistic-tree-heights/pulls`).
   Branch from `origin/main` unless you are told to continue a branch.
2. **Install the .NET 10 SDK** if `dotnet --version` doesn't print 10.x.
   - Cloud Linux session: `sudo apt-get update && sudo apt-get install -y dotnet-sdk-10.0`
     (works on the default cloud image; checked 2026-12-15, SDK 10.0.116).
   - Windows: install the .NET 10 SDK from Microsoft.
3. **Install the Python dependency** for the simulator tools: `pip install json5`.
4. **Get the game DLLs.** The build needs these files from a Vintage Story install, keeping the same
   relative paths:
   ```
   VintagestoryAPI.dll
   Mods/VSEssentials.dll
   Lib/0Harmony.dll
   Lib/Newtonsoft.Json.dll
   Lib/protobuf-net.dll          (EngineCheck only)
   Mods/VSSurvivalMod.dll        (EngineCheck only: the axe code for the chop test)
   assets/survival/blocktypes/   (EngineCheck only: log.json and the leaves files, for the chop test)
   assets/survival/worldgen/     (EngineCheck and the Python tools read treegen files here)
   ```
   - On the user's Windows PC the build finds them itself (see `environment.md` for the folder).
   - In a cloud session, copy them from the user's PC with the device folder tools into a local folder
     such as `~/vs-1.22.7/`, keeping the layout above. `environment.md` says which folders are already
     granted. The install root (where the DLLs are) may need a one-time folder request: ask for it read
     only and for the exact version folder. Don't commit the DLLs.
   - Do this for 1.22.7 first. Add 1.23.0-pre5 only when the task touches version differences.
5. **Build once:** `dotnet build -c Release -p:VintageStoryPath=$HOME/vs-1.22.7`
   (or `export VINTAGE_STORY=...` once and leave the flag off).
6. **Run EngineCheck once** to be sure the game code runs here:
   `cd tools/EngineCheck && dotnet run -c Release -p:VintageStoryPath=$HOME/vs-1.22.7 -- $HOME/vs-1.22.7 50`

## Outputs

| Artifact | Where |
| --- | --- |
| A working toolchain | Your session (not committed) |
| `bin/RealisticTreeHeights_<version>.zip` | Build output, ignored by git |

## Check

- `dotnet build -c Release` ends with `Build succeeded` and writes the zip under `bin/`.
- EngineCheck prints a table whose "Scaled" medians are close to `tools/calibration.md`
  (within a block or two at 50 samples; the table there uses 300).

If either fails, don't go on to stage 02. Fix the setup, and if the cause was something a later agent
would also hit, write it into `../_shared/environment.md`.
