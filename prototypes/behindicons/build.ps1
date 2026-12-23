# Builds the prototype, and with -StandIn also the stand-in desktop for tests.
param([switch]$StandIn)
$ErrorActionPreference = 'Stop'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
Push-Location $PSScriptRoot
try {
    $refs = '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll'
    & $csc /nologo /target:exe /optimize+ /unsafe /warn:4 /out:behindicons.exe /win32manifest:..\..\common\app.manifest $refs ..\..\common\*.cs *.cs
    if ($LASTEXITCODE -ne 0) { throw 'Building behindicons failed' }
    if ($StandIn) {
        & $csc /nologo /target:exe /out:standin\standin.exe /win32manifest:..\..\common\app.manifest $refs standin\StandIn.cs
        if ($LASTEXITCODE -ne 0) { throw 'Building the stand-in failed' }
    }
} finally { Pop-Location }
