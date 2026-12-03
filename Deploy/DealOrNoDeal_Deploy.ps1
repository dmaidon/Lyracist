# Created on Dec 2, 2026 @ 12:02:00 -> Deploy Deal or No Deal self-contained win-x64 release to LUCY while preserving live DB, recovery checkpoint, settings, logs, and uninstaller
param(
    [switch]$SkipPublish
)

$ProjectPath = "C:\VB26\Lyracist\DealOrNoDeal\DealOrNoDeal.csproj"
$Target      = "\\LUCY\C_Lucy\DealOrNoDeal"
$Source      = "C:\VB26\Release\DOND\Publish\win-x64"
$LogFile     = "C:\Temp\Deploy-DealOrNoDeal.log"

# Subfolders synced from publish output (Data, Settings, and Logs on LUCY are NEVER overwritten)
$Folders = @("Assets", "Licenses", "runtimes")

$LogDir = Split-Path -Path $LogFile -Parent
if (!(Test-Path $LogDir)) {
    New-Item -ItemType Directory -Path $LogDir -Force | Out-Null
}

function Log($msg) {
    $formatted = "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')  $msg"
    Add-Content -Path $LogFile -Value $formatted
    Write-Host $msg
}

function Run-RoboCopy {
    param(
        [string]$Src,
        [string]$Dst,
        [string]$Label,
        [string[]]$Files = @(),
        [bool]$ForceCopy = $false,
        [string[]]$ExcludeFiles = @()
    )

    Log "===== $Label ====="

    $argsList = @($Src, $Dst)
    if ($Files.Count -gt 0) {
        $argsList += $Files
    }

    if ($ForceCopy) {
        # ALWAYS overwrite target app binaries/configs
        $argsList += @("/COPY:DAT", "/DCOPY:DA", "/R:1", "/W:1", "/NFL", "/NDL")
    }
    else {
        # Timestamp & size based — skips unchanged .NET runtime DLLs for fast LAN deploys
        if ($Files.Count -eq 0) {
            $argsList += "/E"
        }
        $argsList += @("/FFT", "/NFL", "/NDL", "/R:1", "/W:1")
    }

    if ($ExcludeFiles.Count -gt 0) {
        $argsList += "/XF"
        $argsList += $ExcludeFiles
    }

    & robocopy @argsList
    $ExitCode = $LASTEXITCODE
    Log "Robocopy exit code: $ExitCode"

    if ($ExitCode -ge 8) {
        Log "ERROR: Robocopy reported failure (exit code $ExitCode) during '$Label'. Is DealOrNoDeal.exe currently running on LUCY?"
        exit $ExitCode
    }
}

Log "================ RUN START ================"

if (!$SkipPublish) {
    Log "Publishing self-contained win-x64 Release to $Source..."
    & dotnet publish $ProjectPath `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -p:PublishReadyToRun=true `
        -p:DebugType=none `
        -p:DebugSymbols=false `
        -o $Source

    if ($LASTEXITCODE -ne 0) {
        Log "ERROR: dotnet publish failed with exit code $LASTEXITCODE"
        exit $LASTEXITCODE
    }
}

if (!(Test-Path $Source)) {
    Log "ERROR: Source missing: $Source. Run without -SkipPublish or run Build-DealOrNoDeal-Release.ps1 first."
    exit 1
}

# Check network connectivity to destination host
$Server = "LUCY"
$ShareRoot = "\\LUCY\C_Lucy"

if (!(Test-Connection -ComputerName $Server -Count 1 -Quiet)) {
    # Advisory only: many Windows laptops drop ICMP while the SMB share is perfectly reachable.
    Log "WARN: Host '$Server' did not answer ping; checking the share directly."
}

# Check share root access and provide actionable diagnostics on failure
$ShareAccessible = $false
try {
    $ShareAccessible = Test-Path $ShareRoot -ErrorAction Stop
}
catch {
    Log "ERROR: Cannot access share '$ShareRoot': $($_.Exception.Message)"
}

if (!$ShareAccessible) {
    Log "ERROR: Cannot access '$ShareRoot'. Authentication failed or share not found on '$Server'."
    Log "HINT: Check if credentials expired in Windows Credential Manager: 'cmdkey /delete:LUCY' then 'net use \\$Server\C_Lucy /user:<user> <password>'."
    exit 1
}

# Ensure target and writable runtime subdirectories exist (never overwriting existing Data/Settings/Logs)
foreach ($Dir in @($Target, (Join-Path $Target "Data"), (Join-Path $Target "Settings"), (Join-Path $Target "Logs"))) {
    if (!(Test-Path $Dir)) {
        try {
            Log "Creating directory '$Dir'..."
            New-Item -ItemType Directory -Path $Dir -Force | Out-Null
        }
        catch {
            Log "ERROR: Failed to create directory '$Dir': $($_.Exception.Message)"
            exit 1
        }
    }
}

# 1. Core DealOrNoDeal app files & license notices — ALWAYS overwrite
Run-RoboCopy -Src $Source -Dst $Target -Label "Core App Files" `
    -Files @("DealOrNoDeal.exe", "DealOrNoDeal.dll", "DealOrNoDeal.deps.json", "DealOrNoDeal.runtimeconfig.json", "LICENSE", "THIRD-PARTY-NOTICES.txt") `
    -ForceCopy $true -ExcludeFiles @("*.pdb")

# 2. Supporting runtime & library DLLs — copy only new or changed files (keeps deploys fast over LAN)
Run-RoboCopy -Src $Source -Dst $Target -Label "Runtime & Library DLLs" `
    -Files @("*.dll") `
    -ForceCopy $false -ExcludeFiles @("DealOrNoDeal.dll", "*.pdb", "unins000.*", "createdump.exe")

# 3. Supporting folders — timestamp-based sync
foreach ($Folder in $Folders) {
    $Src = Join-Path $Source $Folder
    $Dst = Join-Path $Target $Folder

    if (!(Test-Path $Src)) {
        Log "INFO: Optional folder not present in publish output (skipping): $Src"
        continue
    }

    Run-RoboCopy -Src $Src -Dst $Dst -Label "Folder: $Folder" -ForceCopy $false
}

Log "Protected on LUCY (never overwritten): Data\dealornodeal.db*, Data\dealornodeal_recovery.json, Settings\*, Logs\*, unins000.*"
Log "================ RUN COMPLETE ================"
Write-Host "Deal or No Deal deployment to LUCY complete." -ForegroundColor Green

# - C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe -ExecutionPolicy Bypass -File "C:\VB26\Lyracist\Deploy\DealOrNoDeal_Deploy.ps1"
