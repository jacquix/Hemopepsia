# Hemopepsia — Developer Status

> **Snapshot:** 2026-12-26
> **Phase:** minimal independent Meitou code-mod skeleton.

## Current state

- Workspace root: `C:\Projects\Hemopepsia`; local Git repository (`main`), no
  remote configured yet.
- Code mod pinned to Meitou **0.51.0** (`Meitou.References` 0.51.0,
  `gameVersion >=0.51.0 <0.52.0`, `apiVersion` 3).
- The local SDK is an independent copy at `.dotnet/`; the local Meitou
  v0.51.0 docs snapshot (116 files) is at `meitou-resources/docs/`.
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

## Changelog

| Date | Change |
| --- | --- |
| 2026-12-26 | **D1 — Independent minimal Meitou code-mod skeleton.** Created solution, Core/adapter/tests projects, manifest, `.mod` stub, local SDK/docs snapshot and adapted helper scripts. No gameplay behavior yet. |
