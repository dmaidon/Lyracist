# Edited on Dec 2, 2026 @ 12:02:00 -> Point ISCC script path to C:\VB26\Publish\DealOrNoDeal_Publish.iss
$ErrorActionPreference = "Stop"

$ProjectPath = "C:\VB26\Lyracist\DealOrNoDeal\DealOrNoDeal.csproj"
$PublishDir  = "C:\VB26\Release\DOND\Publish\win-x64"
$IssScript   = "C:\VB26\Publish\DealOrNoDeal_Publish.iss"
$IsccPath    = "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"

Write-Host "=== 1. Cleaning previous standalone publish folder ===" -ForegroundColor Cyan
if (Test-Path $PublishDir) {
    Remove-Item -Path $PublishDir -Recurse -Force
}

Write-Host "=== 2. Publishing self-contained win-x64 Release to $PublishDir ===" -ForegroundColor Cyan
dotnet publish $ProjectPath `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishReadyToRun=true `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -o $PublishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

Write-Host "=== 3. Compiling Inno Setup standalone installer ===" -ForegroundColor Cyan
if (!(Test-Path $IsccPath)) {
    throw "Inno Setup compiler not found at $IsccPath"
}

& $IsccPath $IssScript
if ($LASTEXITCODE -ne 0) {
    throw "ISCC failed with exit code $LASTEXITCODE"
}

Write-Host "=== DONE! Standalone publish & installer created ===" -ForegroundColor Green
Write-Host "  Publish folder : $PublishDir"
Write-Host "  Installer EXE  : C:\VB26\Publish\DealOrNoDeal_Setup-1.0.0.exe"
