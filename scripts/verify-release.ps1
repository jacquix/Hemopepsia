# Run meitou-tools mod-check over a save matrix and print a compact summary.
#
# Defaults:
#   version       Meitou.References in the adapter csproj
#   saves         Opportunix autosave0 autosave1 autosave2 quicksave
#   mod           the packaged folder under mod/Hemopepsia
#   tools         %LOCALAPPDATA%\Meitou\versions\<version>\meitou-tools.exe
#   saves root    %LOCALAPPDATA%\Meitou\save
#   artifacts     artifacts/meitou/<version>/<label>/
#
# A run that differs between one and four threads but also reports "the game
# alone differs too" is classified UPSTREAM (non-zero exit), never as a pass
# unless -AllowUpstreamDivergence is explicitly supplied.
#
# Usage:
#   .\scripts\verify-release.ps1
#   .\scripts\verify-release.ps1 -Version 0.44.1 -Label postdeploy -Installed
#   .\scripts\verify-release.ps1 -Saves Opportunix -Label smoke
param(
    [string]$Version = "",
    [string[]]$Saves = @("Opportunix", "autosave0", "autosave1", "autosave2", "quicksave"),
    [string]$ModPath = "",
    [string]$SaveRoot = "",
    [string]$ToolsPath = "",
    [string]$Label = "packaged",
    [string]$ArtifactDir = "",
    [int]$Ticks = 600,
    [int]$Threads = 4,
    [switch]$Installed,
    [switch]$AllowUpstreamDivergence
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($Version)) {
    $projectPath = Join-Path $PSScriptRoot "..\src\Hemopepsia.Meitou\Hemopepsia.Meitou.csproj"
    $projectText = [System.IO.File]::ReadAllText((Resolve-Path -LiteralPath $projectPath))
    $match = [regex]::Match(
        $projectText,
        '<PackageReference\s+Include="Meitou\.References"\s+Version="([^"]+)"')
    if (-not $match.Success) {
        throw "Could not read Meitou.References from $projectPath; pass -Version."
    }
    $Version = $match.Groups[1].Value
}
$Version = $Version.Trim() -replace '^[vV]', ''
if ($Version -notmatch '^\d+\.\d+\.\d+$') {
    throw "Version '$Version' is not a three-part Meitou version."
}
if ($Ticks -le 0) {
    throw "-Ticks must be positive."
}
if ($Threads -le 1) {
    throw "-Threads must be greater than 1 (meitou-tools requires a comparison thread count)."
}
if ($Saves.Count -eq 0) {
    throw "At least one save is required."
}

$root = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($SaveRoot)) {
    $SaveRoot = Join-Path $env:LOCALAPPDATA "Meitou\save"
}
if ([string]::IsNullOrWhiteSpace($ToolsPath)) {
    $ToolsPath = Join-Path (Join-Path "$env:LOCALAPPDATA\Meitou\versions" $Version) "meitou-tools.exe"
}
if ([string]::IsNullOrWhiteSpace($ModPath)) {
    if ($Installed) {
        $ModPath = "C:\Games\Kenshi\mods\Hemopepsia"
    }
    else {
        $ModPath = Join-Path $root "mod\Hemopepsia"
    }
}
if (-not (Test-Path -LiteralPath $ToolsPath -PathType Leaf)) {
    throw "meitou-tools not found at $ToolsPath"
}
if (-not (Test-Path -LiteralPath (Join-Path $ModPath "meitou.json") -PathType Leaf)) {
    throw "No packaged mod at $ModPath (meitou.json missing)."
}
if ([string]::IsNullOrWhiteSpace($ArtifactDir)) {
    $ArtifactDir = Join-Path (Join-Path (Join-Path $root "artifacts\meitou") $Version) $Label
}
New-Item -ItemType Directory -Path $ArtifactDir -Force | Out-Null

$results = New-Object System.Collections.ArrayList
$failed = $false
$summaryLines = New-Object System.Collections.Generic.List[string]
$summaryLines.Add("Meitou mod-check: version $Version, label $Label")
$summaryLines.Add("Tools: $ToolsPath")
$summaryLines.Add("Mod: $ModPath")
$summaryLines.Add("Saves root: $SaveRoot; ticks $Ticks; threads $Threads")
$summaryLines.Add("AllowUpstreamDivergence: $AllowUpstreamDivergence; * = baseline game alone differs")
$summaryLines.Add("")

foreach ($save in $Saves) {
    $savePath = Join-Path $SaveRoot $save
    $result = [pscustomobject]@{
        Save = $save
        Status = "MISSING"
        Green = $false
        Exit = ""
        Dropped = 0
        World = ""
        Seconds = 0
    }
    if (-not (Test-Path -LiteralPath $savePath -PathType Container)) {
        $failed = $true
        [void]$results.Add($result)
        Write-Host ("{0,-12} MISSING save folder" -f $save)
        $summaryLines.Add(("{0,-12} MISSING save folder" -f $save))
        continue
    }

    Write-Host ("[{0}] {1} ..." -f $Version, $save)
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $oldErrorAction = $ErrorActionPreference
    $oldNativeErrorAction = $null
    $hasNativeErrorAction = Test-Path variable:PSNativeCommandUseErrorActionPreference
    if ($hasNativeErrorAction) {
        $oldNativeErrorAction = $PSNativeCommandUseErrorActionPreference
    }
    $ErrorActionPreference = "Continue"
    if ($hasNativeErrorAction) {
        $PSNativeCommandUseErrorActionPreference = $false
    }
    try {
        $raw = & $ToolsPath mod-check $savePath --mod $ModPath --ticks $Ticks --threads $Threads 2>&1 | Out-String
        $code = $LASTEXITCODE
    }
    finally {
        $watch.Stop()
        $ErrorActionPreference = $oldErrorAction
        if ($hasNativeErrorAction) {
            $PSNativeCommandUseErrorActionPreference = $oldNativeErrorAction
        }
    }

    $rawLog = Join-Path $ArtifactDir ($save + ".log")
    [System.IO.File]::WriteAllText(
        $rawLog,
        $raw,
        (New-Object System.Text.UTF8Encoding($false)))

    $baseline = $raw -match '(?m)^baseline\s+the game alone differs too'
    $pass = ($code -eq 0) -and ($raw -match '(?m)^PASS\s+')
    $status = if ($pass) { "PASS" }
        elseif ($baseline) { "UPSTREAM" }
        elseif ($code -eq 1) { "MOD-FAIL" }
        else { "ERROR" }
    $acceptedUpstream = ($status -eq "UPSTREAM") -and $AllowUpstreamDivergence
    $green = $pass -or $acceptedUpstream
    if (-not $green) {
        $failed = $true
    }
    $dropped = ([regex]::Matches($raw, 'dropped its move')).Count
    $worldMatch = [regex]::Match($raw, '(?m)^world\s+(\d+)\s+characters')
    $world = if ($worldMatch.Success) { $worldMatch.Groups[1].Value } else { "?" }
    $seconds = [Math]::Round($watch.Elapsed.TotalSeconds, 1)
    $result.Status = $status
    $result.Green = $green
    $result.Exit = $code
    $result.Dropped = $dropped
    $result.World = $world
    $result.Seconds = $seconds
    [void]$results.Add($result)

    $statusLabel = if ($acceptedUpstream) { "UPSTREAM*" } else { $status }
    $line = "{0,-12} {1,-10} exit={2} dropped={3} world={4} time={5}s" -f $save, $statusLabel, $code, $dropped, $world, $seconds
    Write-Host $line
    $summaryLines.Add($line)
    if (-not $green) {
        $detail = @()
        foreach ($candidate in ($raw -split "`r?`n")) {
            if ($candidate -match '^(DIFFERS|baseline|look |PASS|FAIL|error|world )') {
                $detail += $candidate
            }
        }
        if ($detail.Count -gt 0) {
            $summaryLines.Add(("  " + (($detail | Select-Object -First 12) -join "`n  ")))
        }
    }
}

$summaryLines.Add("")
$summaryLines.Add("Artifacts: $ArtifactDir")
$summaryPath = Join-Path $ArtifactDir "summary.txt"
[System.IO.File]::WriteAllText(
    $summaryPath,
    ($summaryLines -join "`n") + "`n",
    (New-Object System.Text.UTF8Encoding($false)))

Write-Host ""
Write-Host ("Result: {0}  (artifacts: {1})" -f $(if ($failed) { "FAILED" } elseif ($AllowUpstreamDivergence -and @($results | Where-Object { $_.Status -eq "UPSTREAM" }).Count -gt 0) { "PASS (UPSTREAM* accepted: baseline game alone differs)" } else { "PASS" }), $ArtifactDir)
if ($failed) {
    $failedSaves = @($results | Where-Object { -not $_.Green } | ForEach-Object { "$($_.Save)=$($_.Status)" })
    throw ("mod-check is not green: " + ($failedSaves -join ", "))
}
