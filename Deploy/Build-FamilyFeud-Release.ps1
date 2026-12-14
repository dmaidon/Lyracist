# Created on Dec 11, 2026 @ 09:05:00 -> Publish self-contained win-x64 Family Feud release and compile Inno Setup installer (optionally staged to website downloads)
param(
    [string[]]$WebsiteDownloadsDirs = @()
)

$ErrorActionPreference = "Stop"

$ProjectPath = "C:\VB26\Lyracist\FamilyFeud\FamilyFeud.csproj"
$PublishDir  = "C:\VB26\Release\FamilyFeud\Publish\win-x64"
$IssScript   = "C:\VB26\Publish\FamilyFeud_Publish.iss"
$OutputDir   = "C:\VB26\Publish"
$IsccPath    = "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"

# Read Package Version (<Version>) and 4-part Build Version (<AssemblyVersion>) directly from FamilyFeud.csproj
[xml]$csproj = Get-Content -Path $ProjectPath -Raw
$AppVersion   = ($csproj.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
$BuildVersion = ($csproj.Project.PropertyGroup | Where-Object { $_.AssemblyVersion } | Select-Object -First 1).AssemblyVersion
if ([string]::IsNullOrWhiteSpace($AppVersion))   { $AppVersion   = "1.0.0" }
if ([string]::IsNullOrWhiteSpace($BuildVersion)) { $BuildVersion = "$AppVersion.0" }

$InstallerName = "FamilyFeud_Setup-$AppVersion.exe"
$InstallerPath = Join-Path $OutputDir $InstallerName

Write-Host "=== 1. Cleaning previous standalone publish folder ===" -ForegroundColor Cyan
if (Test-Path $PublishDir) {
    Remove-Item -Path $PublishDir -Recurse -Force
}

Write-Host "=== 2. Publishing self-contained win-x64 Release (v$AppVersion / Build $BuildVersion) to $PublishDir ===" -ForegroundColor Cyan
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

Write-Host "=== 3. Compiling Inno Setup standalone installer ($InstallerName) ===" -ForegroundColor Cyan
if (!(Test-Path $IsccPath)) {
    throw "Inno Setup compiler not found at $IsccPath"
}

& $IsccPath "/DMyAppVersion=$AppVersion" $IssScript
if ($LASTEXITCODE -ne 0) {
    throw "ISCC failed with exit code $LASTEXITCODE"
}

if (!(Test-Path $InstallerPath)) {
    throw "Expected installer not found at $InstallerPath"
}

$sha256 = (Get-FileHash -Path $InstallerPath -Algorithm SHA256).Hash.ToLowerInvariant()

$stagedDirs = @()
foreach ($dir in $WebsiteDownloadsDirs) {
    if (![string]::IsNullOrWhiteSpace($dir) -and (Test-Path $dir)) {
        Write-Host "=== 4. Staging installer to $dir ===" -ForegroundColor Cyan
        Copy-Item -Path $InstallerPath -Destination (Join-Path $dir $InstallerName) -Force
        $stagedDirs += $dir
    }
}

Write-Host "=== DONE! Standalone publish & installer created ===" -ForegroundColor Green
Write-Host "  Package Version : $AppVersion (Build $BuildVersion)"
Write-Host "  Publish folder  : $PublishDir"
Write-Host "  Installer EXE   : $InstallerPath"
Write-Host "  SHA-256         : $sha256"
foreach ($dir in $stagedDirs) {
    Write-Host "  Website Staged  : $dir\$InstallerName"
}

# - C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe -ExecutionPolicy Bypass -File "C:\VB26\Lyracist\Deploy\Build-FamilyFeud-Release.ps1"
