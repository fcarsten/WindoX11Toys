# Builds the drawing tools, for the other scripts in this folder. Returns the path of the program.
# -Source: a folder with common and xbirds of another version, to draw its birds with the tools of this one.
param([string]$Source = (Split-Path (Split-Path $PSScriptRoot)), [string]$Name = 'sheets')
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
$exe = Join-Path $root "dist\tools\$Name.exe"
New-Item -ItemType Directory -Force (Split-Path $exe) | Out-Null
$tools = 'Tools', 'Sheets', 'Overview', 'Compare', 'Film' | ForEach-Object { "$PSScriptRoot\$_.cs" }
& $csc /nologo /target:exe /optimize+ /unsafe /warn:4 /main:WindoX11Toys.XBirds.Tools "/out:$exe" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "$Source\common\*.cs" "$Source\xbirds\*.cs" $tools "$root\tests\xbirds\SimulatedDesktop.cs" | Out-Host
if ($LASTEXITCODE) { throw 'Building the drawing tools failed' }
$exe
