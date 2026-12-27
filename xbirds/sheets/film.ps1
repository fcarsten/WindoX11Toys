# Checks how birds move: lists where a picture differs most from the one before, and draws some movements picture by picture.
#   .\xbirds\sheets\film.ps1 eagle,magpie              into dist\tools
#   .\xbirds\sheets\film.ps1 eagle -Minutes 60         watches them for longer
param([Parameter(Mandatory)][string[]]$Only, [int]$Minutes = 20)
$ErrorActionPreference = 'Stop'
$exe = & "$PSScriptRoot\build.ps1"
& $exe film (Split-Path $exe) $Minutes @Only
if ($LASTEXITCODE) { throw 'Drawing the films failed' }
