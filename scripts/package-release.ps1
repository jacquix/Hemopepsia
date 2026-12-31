# Build Hemopepsia and package the install-ready files into a zip.
#
# Usage:
#   pwsh ./scripts/package-release.ps1
#   pwsh ./scripts/package-release.ps1 -Configuration Debug
param(
    [string]$Configuration = "Release",
    [string]$OutputPath = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$dotnet = Join-Path $env:LOCALAPPDATA "Meitou\shared\dotnet\dotnet.exe"
$solution = Join-Path $root "Hemopepsia.sln"
$modDir = Join-Path $root "mod\Hemopepsia"

if (-not (Test-Path -LiteralPath $dotnet -PathType Leaf)) {
    throw "dotnet not found at $dotnet"
}

$buildArgs = @("build", $solution, "-c", $Configuration, "--nologo", "-v:minimal")
& $dotnet @buildArgs
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build failed with exit code $LASTEXITCODE"
}

$manifestPath = Join-Path $modDir "meitou.json"
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$version = [string]$manifest.version
if ([string]::IsNullOrWhiteSpace($version)) {
    throw "meitou.json has no version; cannot name the release archive."
}

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path (Join-Path $root "release") ("Hemopepsia-" + $version + ".zip")
}
$OutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$outputDirectory = Split-Path -Parent $OutputPath
if (-not (Test-Path -LiteralPath $outputDirectory)) {
    New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
}

$files = @(
    "meitou.json",
    "Hemopepsia.mod",
    "Hemopepsia.Meitou.dll",
    "Hemopepsia.Core.dll",
    "witness_phrases.txt",
    "blood_bag_phrases.txt"
)
foreach ($file in $files) {
    $path = Join-Path $modDir $file
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Required packaged file is missing: $path"
    }
}

$tempZip = $OutputPath + ".tmp"
if (Test-Path -LiteralPath $tempZip) {
    Remove-Item -LiteralPath $tempZip -Force
}
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::Open(
    $tempZip,
    [System.IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in $files) {
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
            $archive,
            (Join-Path $modDir $file),
            "Hemopepsia/" + $file,
            [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
}
finally {
    $archive.Dispose()
}

if (Test-Path -LiteralPath $OutputPath) {
    Remove-Item -LiteralPath $OutputPath -Force
}
Move-Item -LiteralPath $tempZip -Destination $OutputPath
if (Test-Path -LiteralPath $tempZip) {
    Remove-Item -LiteralPath $tempZip -Force -ErrorAction SilentlyContinue
}

$archive = Get-Item -LiteralPath $OutputPath
$hash = (Get-FileHash -LiteralPath $OutputPath -Algorithm SHA256).Hash.ToLowerInvariant()
Write-Host ("Packaged {0} files ({1} bytes) into {2}" -f $files.Count, $archive.Length, $OutputPath)
Write-Host "SHA256 $hash"
