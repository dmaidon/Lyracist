# Edited on Dec 3, 2026 @ 11:41:00 -> Auto-stage installer + dond-version.json to both C:\MaidonWW\downloads and C:\MaidonWW_upload\downloads (keeping C:\MaidonWW_upload_code code-only)
param(
    [string]$ReleaseNotes = "",
    [string]$BaseDownloadUrl = "https://maidonww.com/downloads",
    [string[]]$WebsiteDownloadsDirs = @("C:\MaidonWW\downloads", "C:\MaidonWW_upload\downloads")
)

$ErrorActionPreference = "Stop"

$ProjectPath  = "C:\VB26\Lyracist\DealOrNoDeal\DealOrNoDeal.csproj"
$PublishDir   = "C:\VB26\Release\DOND\Publish\win-x64"
$IssScript    = "C:\VB26\Publish\DealOrNoDeal_Publish.iss"
$OutputDir    = "C:\VB26\Publish"
$ManifestPath = Join-Path $OutputDir "dond-version.json"
$IsccPath     = "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"

# Read Package Version (<Version>) and 4-part Build Version (<AssemblyVersion>) directly from DealOrNoDeal.csproj
[xml]$csproj = Get-Content -Path $ProjectPath -Raw
$AppVersion   = ($csproj.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
$BuildVersion = ($csproj.Project.PropertyGroup | Where-Object { $_.AssemblyVersion } | Select-Object -First 1).AssemblyVersion
if ([string]::IsNullOrWhiteSpace($AppVersion))   { $AppVersion   = "1.0.0" }
if ([string]::IsNullOrWhiteSpace($BuildVersion)) { $BuildVersion = "$AppVersion.0" }

$InstallerName = "DealOrNoDeal_Setup-$AppVersion.exe"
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

Write-Host "=== 4. Generating website update manifest ($ManifestPath) ===" -ForegroundColor Cyan
$sha256 = (Get-FileHash -Path $InstallerPath -Algorithm SHA256).Hash.ToLowerInvariant()
$cleanBaseUrl = $BaseDownloadUrl.TrimEnd('/')
$notesText = if ([string]::IsNullOrWhiteSpace($ReleaseNotes)) {
    "- Latest Deal or No Deal - Host Edition (v$AppVersion, Build $BuildVersion)`n- Includes all recent features, UI enhancements, and stability improvements."
} else {
    $ReleaseNotes.Trim()
}

$manifestObj = [ordered]@{
    version      = $AppVersion
    buildVersion = $BuildVersion
    downloadUrl  = "$cleanBaseUrl/$InstallerName"
    sha256       = $sha256
    releaseNotes = $notesText
    publishedUtc = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
}

$jsonText = $manifestObj | ConvertTo-Json -Depth 3
[System.IO.File]::WriteAllText($ManifestPath, $jsonText, (New-Object System.Text.UTF8Encoding($false)))

$stagedDirs = @()
foreach ($dir in $WebsiteDownloadsDirs) {
    if (![string]::IsNullOrWhiteSpace($dir) -and (Test-Path $dir)) {
        Write-Host "=== 5. Staging installer & update manifest to $dir ===" -ForegroundColor Cyan
        Copy-Item -Path $InstallerPath -Destination (Join-Path $dir $InstallerName) -Force
        Copy-Item -Path $ManifestPath  -Destination (Join-Path $dir "dond-version.json") -Force
        $stagedDirs += $dir
    }
}

Write-Host "=== DONE! Standalone publish, installer & website update manifest created ===" -ForegroundColor Green
Write-Host "  Package Version : $AppVersion (Build $BuildVersion)"
Write-Host "  Publish folder  : $PublishDir"
Write-Host "  Installer EXE   : $InstallerPath"
Write-Host "  SHA-256         : $sha256"
Write-Host "  Update Manifest : $ManifestPath"
foreach ($dir in $stagedDirs) {
    Write-Host "  Website Staged  : $dir\$InstallerName"
    Write-Host "                    $dir\dond-version.json"
}
Write-Host ""
Write-Host "Ready to FTP C:\MaidonWW_upload\downloads\ to $cleanBaseUrl/ on maidonww.com!" -ForegroundColor Yellow
