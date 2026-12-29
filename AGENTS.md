# Hemopepsia — Meitou code-mod workspace

Hemopepsia is an independent Kenshi code mod for Meitou. This workspace was
scaffolded as a minimal C#/.NET 11 skeleton; it shares no code, runtime state,
save data, logs or install folder with any other mod.

## Layout

| Path | Purpose |
| --- | --- |
| `DESIGN.md` | Feasibility assessment, working design, risks and staged plan for the wishlist. |
| `src/Hemopepsia.Core/` | Game-independent logic. Must not reference `Meitou.*`. |
| `src/Hemopepsia.Meitou/` | Meitou code-mod entry point, system and adapter code. |
| `tests/Hemopepsia.Tests/` | xUnit tests for the Core library and manifests. |
| `mod/Hemopepsia/` | Packaged mod folder: `meitou.json`, `.mod` stub, built DLLs. |
| `scripts/` | Docs sync, release verification and deployment helpers. |

## Local environment

The machine-specific locations below use placeholders:
`[Kenshi installation folder]`, `[Meitou shared folder]` and
`[Meitou tools folder]`.

- Meitou/Kenshi: `[Kenshi installation folder]`
- Meitou tools: `[Meitou tools folder]\meitou-tools.exe`
- Installed playable mod folder: `[Kenshi installation folder]\mods\Hemopepsia`
- Package reference: `Meitou.References` **0.58.0**
- Manifest range: `gameVersion >=0.58.0 <0.59.0`, `apiVersion` 11
- Shared per-user tools: `[Meitou shared folder]` — the .NET 11 SDK is
  `dotnet\dotnet.exe`; versioned docs are `docs\v<version>\`
  (`MEITOU_SHARED_ROOT` or `-SharedRoot` overrides the root).

## Build and test

From the repository root, using `dotnet.exe` from the shared Meitou SDK:

```powershell
dotnet build Hemopepsia.sln
dotnet test Hemopepsia.sln
```

The adapter build copies `Hemopepsia.Meitou.dll` and `Hemopepsia.Core.dll` into
`mod/Hemopepsia/`.

## Deploy and verify

Close Meitou before deploying. Deployment is an explicit full replace into
`[Kenshi installation folder]\mods\Hemopepsia`; existing logs there are
preserved.

From the repository root in Git Bash:

```bash
./scripts/deploy.sh
```

Then from PowerShell:

```powershell
.\scripts\verify-release.ps1 -Version 0.58.0 -Saves [savegame] -Label postdeploy -Installed
```

`scripts/verify-release.ps1` runs `meitou-tools mod-check` against the packaged
or installed mod. Pass `-ModPath` to check a different folder. The `.mod` stub
is an empty data-mod record container; Hemopepsia is enabled through the
Meitou launcher / `mods.cfg` like any other mod.

## Knowledge base and tools

- The full Meitou **v0.58.0** docs snapshot is in
  `[Meitou shared folder]\docs\v0.58.0\` (119 files, including
  `modding.md`, the code-mod API reference).
- `Hemo Wishlist.txt` is the desired functionality; `DESIGN.md` records the
  feasibility assessment, design decisions and implementation status. Read
  both before changing gameplay behaviour.
- Refresh it for the pinned version with `./scripts/sync-meitou-docs.ps1`.
  It reads the pin from `src/Hemopepsia.Meitou/Hemopepsia.Meitou.csproj`.
- `scripts/deploy.sh`, `scripts/verify-release.ps1` and
  `scripts/sync-meitou-docs.ps1` are adapted to the Hemopepsia paths.
- The shared per-user `.NET` SDK, shared read-only docs cache and the Meitou
  v0.58.0 install provide the build, test and headless verification toolchain.
  The tools are shared infrastructure; no source, runtime state, save data or
  install folder is linked to another mod workspace.
- Secrets and per-machine provider config (`providers.json`) are git-ignored
  and were not copied. Add them explicitly if a later feature needs them.

## Rules

- Keep `Hemopepsia.Core` free of `Meitou.*` references.
- Never write to another mod's folder or reuse its mod ID/save data.
- Keep tests deterministic (no network, wall-clock or shared mutable state).
- Update `DEV_STATUS.md` for every change; bump `DATA_SCHEMA.md` only when a
  persisted shape is introduced.
- Version every change: even a small edit or tweak bumps the patch version in
  both `ModIdentity.Version` and `mod/Hemopepsia/meitou.json`, and the release
  archive is rebuilt under that new version.
- Exception: adopting a new Meitou version (updating the reference pin, game
  range, compatibility code and docs) does **not** increment the mod version.
  Keep `ModIdentity.Version` and the manifest's `version` unchanged for a
  Meitou update adoption unless the user explicitly asks to bump it.
- Keep implementation work local: after new implementations, update only files
  on this computer (the workspace and, when applicable, the deployed mod). Do
  not create a git commit or push to GitHub unless the user explicitly requests
  a commit or push.
