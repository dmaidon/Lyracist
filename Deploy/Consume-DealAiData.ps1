# Edited on Dec 7, 2026 @ 12:00:00 -> Check LUCY first, skip unreadable files, and remove files only after the output is saved
param(
    [string]$AiDataPath = "",
    [switch]$IncludeInProgress,
    [string]$SaveSummaryPath = ""
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($AiDataPath)) {
    $candidates = @(
        "\\LUCY\C_Lucy\DealOrNoDeal\Data\AiData",
        "C:\VB26\Release\DOND\Release\net10.0-windows\Data\AiData",
        "C:\VB26\Release\DOND\Debug\net10.0-windows\Data\AiData"
    )
    foreach ($c in $candidates) {
        if (Test-Path $c) {
            $AiDataPath = $c
            break
        }
    }
}

if ([string]::IsNullOrWhiteSpace($AiDataPath) -or -not (Test-Path $AiDataPath)) {
    Write-Host "No AiData directory found."
    exit 0
}

# 1. Purge any stray files older than 30 days first
$cutoffUtc = (Get-Date).ToUniversalTime().AddDays(-30)
Get-ChildItem -Path $AiDataPath -File -Recurse -ErrorAction SilentlyContinue | Where-Object {
    $_.Extension -in @('.json', '.tmp') -and $_.LastWriteTimeUtc -lt $cutoffUtc
} | ForEach-Object {
    Remove-Item $_.FullName -Force -ErrorAction SilentlyContinue
}

# 2. Read completed game_*.json files and immediately clean them up after reading
$consumed = @()
$consumedFiles = @()
$skippedInProgress = 0

Get-ChildItem -Path $AiDataPath -Filter "game_*.json" -File | Sort-Object Name | ForEach-Object {
    $file = $_
    try {
        $doc = Get-Content -Path $file.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
    } catch {
        Write-Warning "Skipped unreadable file $($file.Name): $($_.Exception.Message)"
        return
    }
    if ($null -ne $doc) {
        $isDone = ($doc.IsCompleted -eq $true) -or ($doc.Outcome -ne "InProgress")
        if (-not $IncludeInProgress -and -not $isDone) {
            $skippedInProgress++
            return
        }
        $consumed += $doc
        $consumedFiles += $file
    }
}

$outputObj = [PSCustomObject]@{
    ConsumedAtUtc     = (Get-Date).ToUniversalTime().ToString("o")
    SourceDirectory   = $AiDataPath
    ConsumedGameCount = $consumed.Count
    SkippedInProgress = $skippedInProgress
    Games             = $consumed
}

$jsonOut = $outputObj | ConvertTo-Json -Depth 12

if (-not [string]::IsNullOrWhiteSpace($SaveSummaryPath)) {
    Set-Content -Path $SaveSummaryPath -Value $jsonOut -Encoding UTF8
    # The summary is on disk, so the originals can go
    $consumedFiles | ForEach-Object { Remove-Item -Path $_.FullName -Force }
} elseif ($consumedFiles.Count -gt 0) {
    # Output only goes to the pipeline: keep the originals in Consumed\ until the 30-day purge
    $archive = Join-Path $AiDataPath "Consumed"
    New-Item -ItemType Directory -Path $archive -Force | Out-Null
    $consumedFiles | ForEach-Object { Move-Item -Path $_.FullName -Destination $archive -Force }
}

Write-Output $jsonOut
