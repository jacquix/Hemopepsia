# Sync the Meitou documentation for a release into the user's shared docs cache
# (%LOCALAPPDATA%\Meitou\shared\docs\v<version>).
#
# The full docs folder is a local, git-ignored, per-version reference shared by
# the Meitou mod workspaces. The code-mod API reference is docs/modding.md;
# there is no separate modding.txt copy.
#
# Usage:
#   pwsh ./scripts/sync-meitou-docs.ps1
#   pwsh ./scripts/sync-meitou-docs.ps1 -Version 0.53.0
#   pwsh ./scripts/sync-meitou-docs.ps1 -Version 0.53.0 -Repository VlcekM/MeitouClient
#
# -Version defaults to the Meitou.References pin in the adapter project.
# The GitHub tag is always v<Version>; downloads use the public GitHub API and
# raw.githubusercontent.com, so no checkout of the MeitouClient repo is needed.
param(
    [string]$Version = "",
    [string]$Repository = "VlcekM/MeitouClient",
    [string]$Root = "",
    [string]$SharedRoot = ""
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

if ([string]::IsNullOrWhiteSpace($Root)) {
    $Root = Split-Path -Parent $PSScriptRoot
}
$rootFull = [System.IO.Path]::GetFullPath($Root)
$projectPath = Join-Path $rootFull "src\Hemopepsia.Meitou\Hemopepsia.Meitou.csproj"
if ([string]::IsNullOrWhiteSpace($SharedRoot)) {
    $SharedRoot = if (-not [string]::IsNullOrWhiteSpace($env:MEITOU_SHARED_ROOT)) {
        $env:MEITOU_SHARED_ROOT
    } else {
        Join-Path $env:LOCALAPPDATA "Meitou\shared"
    }
}
$SharedRoot = [System.IO.Path]::GetFullPath($SharedRoot)

if ([string]::IsNullOrWhiteSpace($Version)) {
    $project = Get-Content -LiteralPath $projectPath -Raw
    $match = [regex]::Match(
        $project,
        '<PackageReference\s+Include="Meitou\.References"\s+Version="([^"]+)"')
    if (-not $match.Success) {
        throw "Could not read the Meitou.References version from $projectPath; pass -Version explicitly."
    }
    $Version = $match.Groups[1].Value
}
$Version = ($Version.Trim() -replace '^[vV]', '')
$tag = "v$Version"

$headers = @{
    "User-Agent" = "Hemopepsia-docs-sync"
    "Accept" = "application/vnd.github+json"
}
if (-not [string]::IsNullOrWhiteSpace($env:GITHUB_TOKEN)) {
    $headers["Authorization"] = "Bearer $($env:GITHUB_TOKEN)"
}

$ref = Invoke-RestMethod `
    -Uri "https://api.github.com/repos/$Repository/git/ref/tags/$tag" `
    -Headers $headers
$commitSha = $ref.object.sha
if ($ref.object.type -eq "tag") {
    $annotated = Invoke-RestMethod `
        -Uri "https://api.github.com/repos/$Repository/git/tags/$commitSha" `
        -Headers $headers
    $commitSha = $annotated.object.sha
}

$treeUri = "https://api.github.com/repos/$Repository/git/trees/${commitSha}?recursive=1"
Write-Host "Fetching $Repository docs for $tag ($commitSha)..."
try {
    $tree = Invoke-RestMethod -Uri $treeUri -Headers $headers
}
catch {
    throw "Could not list $Repository docs at $tag ($treeUri): $($_.Exception.Message)"
}
$blobs = @(
    $tree.tree |
        Where-Object {
            $_.type -eq "blob" -and
            $_.path.StartsWith("docs/", [System.StringComparison]::Ordinal)
        }
)
if ($blobs.Count -eq 0) {
    throw "No docs/ files found at $tag in $Repository."
}

$docsRoot = Join-Path $SharedRoot "docs"
$target = Join-Path $docsRoot ("v" + $Version)
$staging = Join-Path $docsRoot (".docs-sync-" + [guid]::NewGuid().ToString("N"))
$stagingFull = [System.IO.Path]::GetFullPath($staging)
New-Item -ItemType Directory -Path $docsRoot -Force | Out-Null
New-Item -ItemType Directory -Path $staging -Force | Out-Null

try {
    foreach ($blob in $blobs) {
        $relative = $blob.path.Substring("docs/".Length)
        $destination = [System.IO.Path]::GetFullPath((Join-Path $staging $relative))
        if (-not $destination.StartsWith(
                $stagingFull + [System.IO.Path]::DirectorySeparatorChar,
                [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing a docs path outside the staging folder: $($blob.path)"
        }
        $segments = $blob.path.Split('/') |
            ForEach-Object { [uri]::EscapeDataString($_) }
        $rawUri = "https://raw.githubusercontent.com/$Repository/$commitSha/$($segments -join '/')"
        $parent = Split-Path -Parent $destination
        if (-not [string]::IsNullOrEmpty($parent)) {
            New-Item -ItemType Directory -Path $parent -Force | Out-Null
        }
        Invoke-WebRequest -Uri $rawUri -OutFile $destination -Headers @{ "User-Agent" = $headers["User-Agent"] }
    }

    if (Test-Path -LiteralPath $target) {
        Remove-Item -LiteralPath $target -Recurse -Force
    }
    Move-Item -LiteralPath $staging -Destination $target
}
finally {
    if (Test-Path -LiteralPath $staging) {
        Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Write-Host "Synced $($blobs.Count) docs files for $tag to $target."
Write-Host "Code-mod API reference: $(Join-Path $target 'modding.md')"
