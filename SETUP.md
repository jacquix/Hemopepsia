# Hemopepsia setup

## Installed toolchain

The machine-specific locations below use placeholders:
`[Kenshi installation folder]`, `[Meitou shared folder]` and
`[Meitou tools folder]`.

- **Kenshi:** `[Kenshi installation folder]`
- **Meitou:** `[Kenshi installation folder]\mods` is the mod root; the
  versioned tools live at `[Meitou tools folder]\meitou-tools.exe`.
- **Project pin:** `Meitou.References` **0.56.0** in
  `src/Hemopepsia.Meitou/Hemopepsia.Meitou.csproj`; manifest
  `gameVersion >=0.56.0 <0.57.0`, `apiVersion` 11.
- **Shared SDK:** `[Meitou shared folder]\dotnet\dotnet.exe` (outside
  the repository; `MEITOU_SHARED_ROOT` or `-SharedRoot` overrides the root).
- **Docs snapshot:** `[Meitou shared folder]\docs\v0.56.0\` — 118 files
  fetched for Meitou v0.56.0; see `modding.md` for the code-mod API.

## Default install folder

`[Kenshi installation folder]\mods\Hemopepsia`

`scripts/deploy.sh` full-replaces this folder from `mod/Hemopepsia`. It refuses
to run while Meitou or `meitou-tools` is running, and preserves existing
`logs/` in the installed folder.

## Enabling

The packaged mod is not added to the game's `data\mods.cfg`
automatically. Enable **Hemopepsia** in the Meitou launcher (or add
`Hemopepsia.mod` to `mods.cfg` in load order) when it should load in game.
`meitou-tools mod-check ... --mod <folder>` loads the code mod directly for a
headless check without changing the launcher's enabled list.

## Refreshing Meitou docs

```powershell
./scripts/sync-meitou-docs.ps1
```

It reads the Meitou.References pin from the adapter project and syncs the
release's `docs/` into the user-local versioned cache
`[Meitou shared folder]\docs\v<version>\`. Pass `-SharedRoot` or set
`MEITOU_SHARED_ROOT` to use another shared root.
