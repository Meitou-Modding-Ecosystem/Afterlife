# Agent instructions

A [MeitouClient](https://github.com/Meitou-Modding-Ecosystem/MeitouClient) code mod repo in the Meitou-Modding-Ecosystem org. GPL-3.0-or-later.
`CLAUDE.md` is canonical; keep `AGENTS.md` identical. Everything above `## This repo

- Afterlife (`Afterlife/`, mod id and slug `afterlife`; docs `docs/afterlife.md`): the sarcophagus and Undertaker job, gear lockers, grave goods
  chest, grave markers, tombstones and the book of the dead. Records are made in the data phase (the lockers' item lists in the late pass); no
  `.mod` ships. No frameworks: `engine` follows the newest upstream tag (`engine-update.yml`). Number block 5900-5999.
- Storage and Repopulate The Wasteland are optional and never referenced: Storage sees the lockers as storages with item lists, RTW is called
  by reflection (`Burial/RtwLineage.cs`).
- Costs, storage sizes, the body search reach and the ghost event's odds are the owner's numbers: ask, don't invent them. Until there are models,
  the buildings copy the game's looks.
