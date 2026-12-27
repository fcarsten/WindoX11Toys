# Draws the large sheets with all poses of every bird, to check the drawings.
#   .\xbirds\sheets\make.ps1                  all birds
#   .\xbirds\sheets\make.ps1 eagle,buzzard    only these
#   .\xbirds\sheets\make.ps1 -Overview        xbirds\sheet.png and xbirds\australia.png
# -Out: another folder than the one of the project
param([string[]]$Only = @(), [string]$Out, [switch]$Overview)
$ErrorActionPreference = 'Stop'
if (-not $Out) { $Out = if ($Overview) { Split-Path $PSScriptRoot } else { $PSScriptRoot } }
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
$exe = & "$PSScriptRoot\build.ps1"
if ($Overview) { & $exe overview $Out } else { & $exe sheets $Out @Only }
if ($LASTEXITCODE) { throw 'Drawing the sheets failed' }
