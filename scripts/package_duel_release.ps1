<#
Creates a portable release archive for local SpireDuel PvP against Advisor AI.
The Steam Workshop SpireDuel dependency is deliberately not copied into the archive.
#>
param(
    [string]$RefsDir = "",
    [switch]$NoBuild
)

$ErrorActionPreference = 'Stop'
$repoDir = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$version = (Get-Content -LiteralPath (Join-Path $repoDir 'duel\SpireDuelAIBridge.json') -Raw | ConvertFrom-Json).version
$releaseName = "SpireDuelAI-v$version"
$dist = Join-Path $repoDir 'dist'
$stage = Join-Path $dist $releaseName
$zip = Join-Path $dist "$releaseName.zip"

if (-not $NoBuild) {
    $args = @('-File', (Join-Path $PSScriptRoot 'build_duel_bridge.ps1'))
    if ($RefsDir) { $args += @('-RefsDir', $RefsDir) }
    & powershell -NoProfile -ExecutionPolicy Bypass @args
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
}

$advisor = Join-Path $dist 'SpireAdvisor'
$bridge = Join-Path $dist 'SpireDuelAIBridge'
foreach ($required in @($advisor, $bridge, (Join-Path $advisor 'SpireAdvisor.dll'), (Join-Path $bridge 'SpireDuelAIBridge.dll'))) {
    if (-not (Test-Path -LiteralPath $required)) { throw "Missing build output: $required" }
}

if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
New-Item -ItemType Directory -Path (Join-Path $stage 'mods') -Force | Out-Null
Copy-Item -LiteralPath $advisor -Destination (Join-Path $stage 'mods\SpireAdvisor') -Recurse
Copy-Item -LiteralPath $bridge -Destination (Join-Path $stage 'mods\SpireDuelAIBridge') -Recurse
Copy-Item -LiteralPath (Join-Path $repoDir 'duel\README.ko.md') -Destination (Join-Path $stage 'README.ko.md')
Compress-Archive -LiteralPath $stage -DestinationPath $zip -CompressionLevel Optimal
Write-Host "Created release archive -> $zip"
