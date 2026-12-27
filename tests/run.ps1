# Builds the tests and runs them. Nothing appears on the desktop, no settings are changed, and running toys are left alone.
#   .\tests\run.ps1                      all tests, several at the same time
#   .\tests\run.ps1 swoop-magpie,mix     only these, also as part of a name
#   .\tests\run.ps1 -Seed 5              the same with other birds
#   .\tests\run.ps1 -List                the names
param([string[]]$Only = @(), [int]$Seed = 0, [switch]$List)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
$exe = Join-Path $root 'dist\tests\xbirds-tests.exe'
New-Item -ItemType Directory -Force (Split-Path $exe) | Out-Null
& $csc /nologo /target:exe /optimize+ /unsafe /warn:4 /main:WindoX11Toys.XBirds.Tests.Program "/out:$exe" "/win32manifest:$root\common\app.manifest" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "$root\common\*.cs" "$root\xbirds\*.cs" "$PSScriptRoot\xbirds\*.cs"
if ($LASTEXITCODE) { throw 'Building the tests failed' }
if ($List) { & $exe -list } else { & $exe -seed $Seed @Only }
exit $LASTEXITCODE
