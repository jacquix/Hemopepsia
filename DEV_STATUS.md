# Hemopepsia — Developer Status

> **Snapshot:** 2026-12-26
> **Phase:** minimal independent Meitou code-mod skeleton.

## Current state

- Workspace root: `C:\Projects\Hemopepsia`; local Git repository (`main`), no
  remote configured yet.
- Code mod pinned to Meitou **0.51.0** (`Meitou.References` 0.51.0,
  `gameVersion >=0.51.0 <0.52.0`, `apiVersion` 3).
- The shared per-user SDK is `%LOCALAPPDATA%\Meitou\shared\dotnet\dotnet.exe`;
  the shared Meitou v0.51.0 docs snapshot (116 files) is at
  `%LOCALAPPDATA%\Meitou\shared\docs\v0.51.0\`.
- `HemopepsiaMod` implements `IMod` and registers a no-op `IWorldReady`
  system (`HemopepsiaSystem`). No gameplay behavior exists yet.
- Default install target: `C:\Games\Kenshi\mods\Hemopepsia` (not auto-enabled
  in `mods.cfg`).

## D1 — Independent minimal skeleton

Created from scratch without sharing source, runtime state, save data or
install folders with another mod. `Hemopepsia.Core` holds only `ModIdentity`;
`Hemopepsia.Meitou` references Core and `Meitou.References` 0.51.0; the package
manifest uses id `hemopepsia` and entry `Hemopepsia.Meitou.HemopepsiaMod`.
Copied generic tooling was adapted to the new paths: docs sync, release
verification and the deploy script. The `.dotnet/` SDK and Meitou v0.51.0 docs
snapshot are independent local copies; secrets were not copied.

Verification: build clean (0 warnings, 0 errors), **2/2 tests** passed; local
and installed `meitou-tools` 0.51.0 `mod-check` on Opportunix passed. The
packaged and installed mod loaded as `hemopepsia` from `Hemopepsia`
(`Hemopepsia.Meitou`, `Hemopepsia.Core`). Deployed to
`C:\Games\Kenshi\mods\Hemopepsia`; it is not yet enabled in `mods.cfg` and no
in-game launch has been performed.

## D2 — Shared user-level SDK and docs cache

Both mod workspaces previously held duplicate 847.5 MB SDK copies and 7.3 MB
docs snapshots. The canonical copies moved to `%LOCALAPPDATA%\Meitou\shared\`
as `dotnet\dotnet.exe` and `docs\v0.51.0\`; Hemopepsia's local copies were
verified identical (5,480 SDK files, 116 docs files, matching `dotnet.exe`
hash) and then removed. The shared tree is 854.8 MB, saving roughly 855 MB on
`C:`. The two repos still share no source, runtime state, save data, logs or
install folders.

`scripts/sync-meitou-docs.ps1` now writes the versioned shared docs cache and
accepts `-SharedRoot` (or `MEITOU_SHARED_ROOT`). Workspace docs and build
commands point at the shared `dotnet.exe`. The skeleton still builds and tests
with the shared SDK; no mod code or installed package changed.

## Changelog

| Date | Change |
| --- | --- |
| 2026-12-26 | **D2 — Shared user-level SDK and docs cache.** Moved the canonical SDK/docs to `%LOCALAPPDATA%\Meitou\shared`, removed verified-identical Hemopepsia duplicates (~855 MB saved), updated docs sync/README/AGENTS/SETUP to shared paths. Mod binaries unchanged. |
| 2026-12-26 | **D1 — Independent minimal Meitou code-mod skeleton.** Created solution, Core/adapter/tests projects, manifest, `.mod` stub, local SDK/docs snapshot and adapted helper scripts. No gameplay behavior yet. |
