param(
    [string]$GameExe,
    [string]$Runtime,
    [string]$CacheDir = (Join-Path $env:LOCALAPPDATA 'KPort\cache'),
    [string]$DataDir = (Join-Path $env:LOCALAPPDATA 'KPort\userdata'),
    [string]$LogDir = (Join-Path $env:LOCALAPPDATA 'KPort\logs'),
    [switch]$NoDialog,
    [switch]$ValidateOnly
)
$ErrorActionPreference = 'Stop'

if (-not $Runtime) {
    $Runtime = Join-Path $PSScriptRoot 'KPort.exe'
    if (-not (Test-Path -LiteralPath $Runtime -PathType Leaf)) {
        $Runtime = Join-Path $PSScriptRoot 'target\diag\victory.exe'
    }
}
if (-not (Test-Path -LiteralPath $Runtime -PathType Leaf)) {
    throw 'KPort runtime not found. Extract the complete release ZIP or build the source first.'
}
if (-not $GameExe) {
    if ($NoDialog -or $ValidateOnly) { throw 'Supply -GameExe with the path to your own game executable.' }
    Add-Type -AssemblyName System.Windows.Forms
    $picker = New-Object System.Windows.Forms.OpenFileDialog
    $picker.Title = 'KPort - select your game executable'
    $picker.Filter = 'Game executable (game_scarlett_master.exe)|game_scarlett_master.exe|Executables (*.exe)|*.exe'
    $picker.CheckFileExists = $true
    try {
        if ($picker.ShowDialog() -ne [System.Windows.Forms.DialogResult]::OK) { return }
        $GameExe = $picker.FileName
    } finally { $picker.Dispose() }
}
if (-not (Test-Path -LiteralPath $GameExe -PathType Leaf)) { throw 'The selected game executable does not exist.' }
$GameExe = (Resolve-Path -LiteralPath $GameExe).Path
$Runtime = (Resolve-Path -LiteralPath $Runtime).Path
if ($GameExe -eq $Runtime) { throw 'Select the game executable, not KPort.exe.' }

$profilePath = Join-Path $PSScriptRoot 'settings\native-1080p.json'
$profile = Get-Content -LiteralPath $profilePath -Raw | ConvertFrom-Json
$settings = @{}
foreach ($property in $profile.PSObject.Properties) {
    if ($property.Name -notlike 'VICTORY_*' -or $property.Value -isnot [string]) {
        throw 'Invalid runtime profile.'
    }
    $settings[$property.Name] = $property.Value
}
foreach ($key in @('VICTORY_KEYS', 'VICTORY_KEYS_FILE', 'VICTORY_ROUTE_KEYS', 'VICTORY_ROUTE_START_FILE', 'VICTORY_ROUTE_ONLY')) {
    if ($settings.ContainsKey($key)) { throw 'The public play profile must not inject scripted inputs.' }
}
if ($settings.VICTORY_CARD_COMPARE_EVERY -ne '0' -or $settings.VICTORY_CARD_COMPARE_HOT -ne '0') {
    throw 'The preview requires full copy-back comparisons.'
}
$settings.VICTORY_GAME_DIR = [IO.Path]::GetDirectoryName($GameExe)
$settings.VICTORY_CACHE_DIR = [IO.Path]::GetFullPath($CacheDir)
$settings.VICTORY_DATA_DIR = [IO.Path]::GetFullPath($DataDir)
$logRoot = [IO.Path]::GetFullPath($LogDir)
if ($ValidateOnly) {
    [pscustomobject]@{ product='KPort'; runtime=$Runtime; game=$GameExe; console='series-x';
        cache=$settings.VICTORY_CACHE_DIR; userdata=$settings.VICTORY_DATA_DIR;
        settings=$settings; process_ram_cap=$false; scripted_input=$false } | ConvertTo-Json -Depth 4
    return
}
foreach ($folder in @($settings.VICTORY_CACHE_DIR, $settings.VICTORY_DATA_DIR, $logRoot)) {
    New-Item -ItemType Directory -Path $folder -Force | Out-Null
}
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss-fff'
$runLog = Join-Path $logRoot ('KPort-' + $stamp + '.log')
Write-Host 'KPort | 1080p preview | NVIDIA | controller supported'
Write-Host ('Cache: ' + $settings.VICTORY_CACHE_DIR)
Write-Host ('Log:   ' + $runLog)
Write-Host 'First launch can take several minutes while shaders are prepared.'

$saved = @{}
foreach ($item in @(Get-ChildItem Env:VICTORY_*)) { $saved[$item.Name] = $item.Value }
Push-Location $PSScriptRoot
try {
    foreach ($item in @(Get-ChildItem Env:VICTORY_*)) {
        [Environment]::SetEnvironmentVariable($item.Name, $null, 'Process')
    }
    foreach ($key in $settings.Keys) { [Environment]::SetEnvironmentVariable($key, $settings[$key], 'Process') }
    # Windows PowerShell exposes native stderr as error records even when
    # the runtime is just writing ordinary diagnostic log lines.
    $launchErrorPreference = $ErrorActionPreference
    try {
        $ErrorActionPreference = 'Continue'
        & $Runtime run $GameExe --execute --console series-x 2>&1 | ForEach-Object { $_.ToString() } | Tee-Object -FilePath $runLog
        $runtimeExitCode = $LASTEXITCODE
    } finally { $ErrorActionPreference = $launchErrorPreference }
    if ($runtimeExitCode -ne 0) { Write-Host ('KPort exited with code ' + $runtimeExitCode + '. See ' + $runLog) }
} finally {
    Pop-Location
    foreach ($item in @(Get-ChildItem Env:VICTORY_*)) {
        [Environment]::SetEnvironmentVariable($item.Name, $null, 'Process')
    }
    foreach ($key in $saved.Keys) { [Environment]::SetEnvironmentVariable($key, $saved[$key], 'Process') }
}
if ($null -ne $runtimeExitCode) { exit $runtimeExitCode }
