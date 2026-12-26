# Hemopepsia setup

## Installed toolchain

- **Kenshi:** `C:\Games\Kenshi`
- **Meitou:** `C:\Games\Kenshi\mods` is the mod root; the versioned tools live
  at `%LOCALAPPDATA%\Meitou\versions\0.51.0\meitou-tools.exe`.
- **Project pin:** `Meitou.References` **0.51.0** in
  `src/Hemopepsia.Meitou/Hemopepsia.Meitou.csproj`; manifest
  `gameVersion >=0.51.0 <0.52.0`, `apiVersion` 3.
- **Local SDK:** `.dotnet/dotnet.exe` (independent copy, git-ignored).
- **Docs snapshot:** `meitou-resources/docs/` — 116 files fetched for
  Meitou v0.51.0; see `modding.md` for the code-mod API.

## Default install folder

`C:\Games\Kenshi\mods\Hemopepsia`

`scripts/deploy.sh` full-replaces this folder from `mod/Hemopepsia`. It refuses
to run while Meitou or `meitou-tools` is running, and preserves existing
`logs/` in the installed folder.

## Enabling

The packaged mod is not added to the user's `C:\Games\Kenshi\data\mods.cfg`
automatically. Enable **Hemopepsia** in the Meitou launcher (or add
`Hemopepsia.mod` to `mods.cfg` in load order) when it should load in game.
`meitou-tools mod-check ... --mod <folder>` loads the code mod directly for a
headless check without changing the launcher's enabled list.

## Refreshing Meitou docs

```powershell
./scripts/sync-meitou-docs.ps1
```

It reads the Meitou.References pin from the adapter project and syncs the
release's `docs/` into the local, git-ignored `meitou-resources/docs/`.
