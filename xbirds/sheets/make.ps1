# Draws the large sheets with all poses of every bird, to check the drawings.
#   .\xbirds\sheets\make.ps1                  all birds
#   .\xbirds\sheets\make.ps1 eagle,buzzard    only these
param([string[]]$Only = @(), [string]$Out = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
$exe = Join-Path $root 'dist\sheets.exe'
New-Item -ItemType Directory -Force (Split-Path $exe), $Out | Out-Null
& $csc /nologo /target:exe /optimize+ /unsafe /warn:4 /main:WindoX11Toys.XBirds.Sheets "/out:$exe" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "$root\common\*.cs" "$root\xbirds\*.cs" "$PSScriptRoot\Sheets.cs"
if ($LASTEXITCODE) { throw 'csc failed' }
& $exe $Out @Only
if ($LASTEXITCODE) { throw 'Drawing the sheets failed' }
