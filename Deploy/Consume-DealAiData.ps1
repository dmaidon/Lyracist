# Created on Dec 6, 2026 @ 09:22:00 -> Read completed Deal or No Deal telemetry JSON files from Data\AiData for AI Banker calibration and delete consumed files immediately
param(
    [string]$AiDataPath = "",
    [switch]$IncludeInProgress,
    [string]$SaveSummaryPath = ""
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($AiDataPath)) {
    $candidates = @(
        "C:\VB26\Release\DOND\Release\net10.0-windows\Data\AiData",
        "C:\VB26\Release\DOND\Debug\net10.0-windows\Data\AiData",
        "\\LUCY\C_Lucy\DealOrNoDeal\Data\AiData"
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
Get-ChildItem -Path $AiDataPath -File -ErrorAction SilentlyContinue | Where-Object {
    $_.Extension -in @('.json', '.tmp') -and $_.LastWriteTimeUtc -lt $cutoffUtc
} | ForEach-Object {
    Remove-Item $_.FullName -Force -ErrorAction SilentlyContinue
}

# 2. Read completed game_*.json files and immediately clean them up after reading
$consumed = @()
$skippedInProgress = 0

Get-ChildItem -Path $AiDataPath -Filter "game_*.json" -File | Sort-Object Name | ForEach-Object {
    $file = $_
    $raw = Get-Content -Path $file.FullName -Raw -Encoding UTF8
    $doc = $raw | ConvertFrom-Json
    if ($null -ne $doc) {
        $isDone = ($doc.IsCompleted -eq $true) -or ($doc.Outcome -ne "InProgress")
        if (-not $IncludeInProgress -and -not $isDone) {
            $skippedInProgress++
            return
        }
        $consumed += $doc
        Remove-Item -Path $file.FullName -Force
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
}

Write-Output $jsonOut
