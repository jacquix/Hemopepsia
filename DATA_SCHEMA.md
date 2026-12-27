# Hemopepsia persisted data

Most Hemopepsia state uses the game's own saved fields: race ids, character
skills, status effects, modifiers recomputed after load, and ordinary
inventory items. This file records the one custom persisted shape.

## `hemopepsia.vampirism` mod save data

This `IModSaveData` entry is stored under the system name
`hemopepsia.vampirism` in the save's `meitou-mods/hemopepsia.dat` sidecar.
It records which victim has already granted feeding XP to each vampire feeder,
so the same feeder cannot earn that victim's skill progress twice across
saves or loads.

All integers are little-endian and are written with `BinaryWriter`:

| Field | Type | Meaning |
| --- | --- | --- |
| magic | uint32 | `0x484D5648` |
| version | int32 | `1` |
| feeder count | int32 | Number of feeder records that follow |
| feeder record | — | Repeated once per feeder |
| feeder lasting id | uint64 | `LastingId.Value` of the player Hemopepsia vampire |
| victim count | int32 | Number of unique victim lasting ids for this feeder |
| victim lasting ids | uint64 × count | Unique victims already credited, in ascending order |

Feeder records are written in ascending lasting-id order. The reader accepts
only the magic and version above, clears its in-memory ledger on a short,
corrupt, or unknown entry, and ignores counts outside `0..1,000,000`.
The ledger is keyed by lasting character ids rather than the per-world
`CharacterId`, and its sorted contents enter `World.StateHash`.

This shape was introduced by the Vampirism feature (D11). No other custom
sidecar shape exists.
