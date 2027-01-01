# Afterlife

A [MeitouClient](https://github.com/Meitou-Modding-Ecosystem/MeitouClient) code mod (`afterlife`) that lets an outpost prepare its dead for a
proper burial. GPL-3.0-or-later. How it plays: [docs/afterlife.md](docs/afterlife.md).

- An undertaker at a **sarcophagus** brings the outpost's dead to it and prepares each one for 20 minutes down to 1 minute by Labouring.
- What the dead wore and carried goes into the **gear lockers** (one per kind of gear), the **grave goods chests** and the sarcophagus within
  20 metres, nearest first, instead of burning with the body as in the corpse furnace.
- Each burial leaves a **grave marker** named for the dead, and the **book of the dead** keeps who they were and their skills.
- Grave markers build **tombstones** (Headstone, Grave slab, Memorial stone).
- Works with Storage's hauling network and keeps the buried in Repopulate The Wasteland's family tree; needs neither.

Working on the repo:

- Build and run locally with Visual Studio, VS Code or the terminal (this repo's engine or the installed launcher, deployed to the game): [docs/play.md](docs/play.md).
- Setting up the repos on your machine: [docs/local-development.md](docs/local-development.md).
- Instructing agents on a change that spans repos: [docs/agents-across-repos.md](docs/agents-across-repos.md).
- Agent rules for the engine pin, versions, CI and releases: [CLAUDE.md](CLAUDE.md) (same as `AGENTS.md`); step-by-step procedures:
  `.claude/skills/meitou-engine-release`.
- Checking a built mod against the newest Meitou release (CI does it on every PR): [docs/refcheck.md](docs/refcheck.md).
- Publishing the mod to the Steam Workshop for the first time, then on every release: [docs/steam-workshop.md](docs/steam-workshop.md).
- Turning `.glb` models into buildable structures, no FCS needed: [docs/structures.md](docs/structures.md).

## Numbers

Block 5900-5999 ([mod number blocks](https://github.com/TheIvoryDisaster/GutenStructure/blob/beta/docs/numbers.md)); `NumbersTests` checks
the list against the block.

| Number | Pool | Use |
| --- | --- | --- |
| 5900 | Task type | Undertaker job (`AddJobType`) |

## Layout

- `engine/`: MeitouClient as a git submodule, pinned to the engine commit the mod builds against. `git pull` does not move it: after
  every pull run `powershell -ExecutionPolicy Bypass -File tools\Update-Local.ps1 -Clean -Build`
  ([keep clones current](docs/local-development.md#keep-clones-current)).
- `Afterlife/`: the mod's project (`Records/` the data phase, `Burial/` the Undertaker job, burials and the book of the dead, `Ui/` the
  markers' names), `meitou.json`, `changes.json` (the What's new list, newest first) and `Locale/` (its texts in each language). `Afterlife.Tests/`: its tests (synthetic worlds, no game install needed).
  `<Mod>.Data/` (optional): a generator that writes `<Mod>.mod` from the installed game. `<Mod>/Structures/` (optional): `.glb` models
  imported as buildable structures on deploy ([docs/structures.md](docs/structures.md)).
- `meitou.lock.json`: the framework releases the mods build against
  ([framework lock](https://github.com/TheIvoryDisaster/GutenStructure/blob/beta/docs/framework-lock.md)); the Framework update workflow moves it
  to new releases and merges when CI passes ([framework update](https://github.com/TheIvoryDisaster/GutenStructure/blob/beta/docs/framework-update.md)).
- `Play/`: one-click build, deploy and run.
- `tools/`: `Update-Local.ps1`, the local pull and engine-pin check ([keep clones current](docs/local-development.md#keep-clones-current));
  `Install-KenshiCommands.ps1`, the shared PowerShell commands ([kenshi commands](docs/local-development.md#kenshi-commands));
  `Switch-Engine.ps1` and `Use-ForkEngine.ps1`, local engine switching ([play every mod on the fork](docs/local-development.md#play-every-mod-on-the-fork));
  `refcheck.sh` and `RefCheck/`, the engine-reference check ([docs/refcheck.md](docs/refcheck.md)); `StructureImport/`, the model import ([docs/structures.md](docs/structures.md)); `Import-Armour.ps1`, worn armour from a Blender rig file with the newest Blendshi ([docs/armour.md](docs/armour.md)); `Export-Look.ps1` and `LookExport/`, a dressed race as Blendshi's look.json ([docs/look-export.md](docs/look-export.md)); `model-info.py` and `prepare-model.py`,
  model checks and texture shrinking ([docs/model-prep.md](docs/model-prep.md)).
- `Directory.Build.props` imports the engine's, so mods build with the game's settings (warnings are errors).
- `Directory.Build.rsp` stamps the engine references as the oldest Meitou release the mods support, equal to each `gameVersion` floor: the
  game refuses a mod referencing a newer engine stamp, and the submodule builds `1.0.0.0`
  ([versioning](https://github.com/TheIvoryDisaster/GutenStructure/blob/beta/docs/versioning.md)). The Meitou compatibility workflow checks the
  mods daily against new Meitou releases ([meitou compat](https://github.com/TheIvoryDisaster/GutenStructure/blob/beta/docs/meitou-compat.md)).

## Branches

PRs into `beta`; CI (build and tests) must pass. `beta` is promoted to `main` once tested in play, and production goes through a PR to
`release`. Each merge into `release` tags it `<slug>-v<version>` and publishes the mod's zip (`.github/workflows/release.yml`) unless that
tag exists; `tools\Tag-Release.ps1` is the manual fallback.

- A new repo gets only `beta` from the template; its first push runs `.github/workflows/branches.yml`, which creates `main` and `release`
  from `beta` (without publishing anything). Run it by hand (Actions > Permanent branches) if a branch is ever missing.
- New-repository branch protections and permanent beta/main/release reviews: [docs/branch-policy.md](docs/branch-policy.md). Templates copy source; GutenStructure applies settings through reconciliation.
