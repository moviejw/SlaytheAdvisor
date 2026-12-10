<#
Build the source-published SpireDuel AI integration.
Produces dist\SpireAdvisor\ and dist\SpireDuelAIBridge\ without modifying a game install.
#>
param([string]$RefsDir = "")

$ErrorActionPreference = 'Stop'
$repoDir = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$buildAdvisor = Join-Path $PSScriptRoot 'build_mod.ps1'
$bridgeProject = Join-Path $repoDir 'duel\SpireDuelAIBridge.csproj'
$bridgeDist = Join-Path $repoDir 'dist\SpireDuelAIBridge'

$advisorArgs = @('-File', $buildAdvisor)
if ($RefsDir) { $advisorArgs += @('-RefsDir', $RefsDir) }
& powershell -NoProfile -ExecutionPolicy Bypass @advisorArgs
if ($LASTEXITCODE -ne 0) { throw 'SpireAdvisor build failed.' }

$dotnetArgs = @('build', $bridgeProject, '-c', 'Release', '-nodeReuse:false', '-p:UseSharedCompilation=false')
if ($RefsDir) { $dotnetArgs += "-p:Sts2RefsDir=$RefsDir" }
& dotnet @dotnetArgs
if ($LASTEXITCODE -ne 0) { throw 'SpireDuelAIBridge build failed.' }

if (Test-Path -LiteralPath $bridgeDist) { Remove-Item -LiteralPath $bridgeDist -Recurse -Force }
New-Item -ItemType Directory -Path $bridgeDist | Out-Null
Copy-Item -LiteralPath (Join-Path $repoDir 'duel\SpireDuelAIBridge.json') -Destination $bridgeDist
Copy-Item -LiteralPath (Join-Path $repoDir 'duel\Run-SpireDuel-AI.cmd') -Destination $bridgeDist
Copy-Item -LiteralPath (Join-Path $repoDir 'duel\README.ko.md') -Destination $bridgeDist
Copy-Item -LiteralPath (Join-Path $repoDir 'duel\bin\Release\net9.0\SpireDuelAIBridge.dll') -Destination $bridgeDist
Write-Host "Packaged SpireDuel AI bridge -> $bridgeDist"
