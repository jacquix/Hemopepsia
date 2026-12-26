# Hemopepsia — Developer Status

> **Snapshot:** 2026-12-26
> **Phase:** minimal skeleton; feasibility assessment and working design recorded.

## Current state

- Workspace root: `C:\Projects\Hemopepsia`; local Git repository (`main`), no
  remote configured yet.
- Code mod pinned to Meitou **0.51.0** (`Meitou.References` 0.51.0,
  `gameVersion >=0.51.0 <0.52.0`, `apiVersion` 3 for the minimal surface). The
  v0.51.0 runtime's API level is 11; later hooks will require raising the
  manifest declaration when they are used.
- The shared per-user SDK is `%LOCALAPPDATA%\Meitou\shared\dotnet\dotnet.exe`;
  the shared Meitou v0.51.0 docs snapshot (116 files) is at
  `%LOCALAPPDATA%\Meitou\shared\docs\v0.51.0\`.
- `HemopepsiaMod` implements `IMod` and registers a no-op `IWorldReady`
  system (`HemopepsiaSystem`). No gameplay behavior exists yet.
- `DESIGN.md` records the feasibility assessment and working design for
  `Hemo Wishlist.txt`; the open questions in it are not yet approved
  behaviour.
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

## D3 — Design and feasibility assessment

Recorded the planning findings for `Hemo Wishlist.txt` in `DESIGN.md`, based on
the pinned Meitou v0.51.0 documentation and static inspection of the installed
v0.51.0 runtime. All four wishlist areas are feasible, but the feature set is
substantial. The highest-risk points are the new-game checkbox integration,
vanilla-faithful blood-loss/death handling, and the still-open rate, target
and crime-policy rules. The document also contains the provisional operating
model, proposed implementation phases and decisions that must be confirmed
before implementation.

Added `DESIGN.md` to the README and AGENTS guide, and clarified that the
skeleton manifest declares API 3 while the v0.51.0 runtime's API level is 11.
No code, manifest or packaged binary changed.

Verification: documentation-only change; `git diff --check` clean and the
unchanged baseline still passes **2/2 tests**.

## Changelog

| Date | Change |
| --- | --- |
| 2026-12-26 | **D3 — Design and feasibility assessment.** Added `DESIGN.md` with wishlist feasibility, technical risks, provisional design, staged plan and open decisions; linked it from README and AGENTS and updated status/API wording. Documentation only; no gameplay implementation. |
| 2026-12-26 | **D2 — Shared user-level SDK and docs cache.** Moved the canonical SDK/docs to `%LOCALAPPDATA%\Meitou\shared`, removed verified-identical Hemopepsia duplicates (~855 MB saved), updated docs sync/README/AGENTS/SETUP to shared paths. Mod binaries unchanged. |
| 2026-12-26 | **D1 — Independent minimal Meitou code-mod skeleton.** Created solution, Core/adapter/tests projects, manifest, `.mod` stub, local SDK/docs snapshot and adapted helper scripts. No gameplay behavior yet. |
