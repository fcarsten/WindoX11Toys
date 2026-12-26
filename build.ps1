# Builds the programs into bin\ with the C# compiler that ships with Windows. No SDK needed.
#   build.ps1            builds all of them
#   build.ps1 xsnow      builds one
param([string[]]$Programs = @('xroach', 'xsnow', 'xneko', 'xeyes', 'xantfarm', 'xbirds'))
$ErrorActionPreference = 'Stop'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
Push-Location $PSScriptRoot
try {
    New-Item -ItemType Directory -Force bin | Out-Null
    foreach ($p in $Programs) {
        if (-not (Test-Path "$p\Program.cs")) { throw "There is no program called '$p'" }
        & $csc /nologo /target:winexe /optimize+ /unsafe /warn:4 "/out:bin\$p.exe" /win32manifest:common\app.manifest "/win32icon:$p\$p.ico" `
            /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll common\*.cs "$p\*.cs"
        if ($LASTEXITCODE -ne 0) { throw "Building $p failed. If it is running, exit it first: bin\$p.exe -exit" }
        Write-Host "Built $PSScriptRoot\bin\$p.exe"
    }
} finally { Pop-Location }
