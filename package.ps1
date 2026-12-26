# Checks the programs in bin\ and packs them into dist\ for a release. Run build.ps1 first.
#   package.ps1            uses the version in common\Version.cs
#   package.ps1 v1.0.0     also makes sure that this is that version
param([string]$Tag)
$ErrorActionPreference = 'Stop'
$programs = 'xroach', 'xsnow', 'xneko', 'xeyes', 'xantfarm', 'xbirds'
Push-Location $PSScriptRoot
try {
    if ((Get-Content common\Version.cs -Raw) -notmatch 'AssemblyInformationalVersion\("([^"]+)"\)') { throw 'No version in common\Version.cs' }
    $version = $Matches[1]
    if ($Tag -and $Tag -ne "v$version") { throw "The tag is $Tag, but common\Version.cs says $version" }

    foreach ($p in $programs) {
        $info = (Get-Item "bin\$p.exe").VersionInfo
        if ($info.ProductName -ne 'WindoX11Toys' -or $info.ProductVersion -ne $version -or $info.FileVersion -ne "$version.0") {
            throw "bin\$p.exe is $($info.ProductName) $($info.ProductVersion) ($($info.FileVersion)), not WindoX11Toys $version. Build it again."
        }
        # Does nothing if the program is not running, but shows that it starts.
        $run = Start-Process "bin\$p.exe" -ArgumentList '-exit' -PassThru
        if (-not $run.WaitForExit(30000)) { $run.Kill(); throw "bin\$p.exe -exit does not end" }
        if ($run.ExitCode -ne 0) { throw "bin\$p.exe -exit failed with code $($run.ExitCode)" }
    }

    $name = "WindoX11Toys-$version"
    if (Test-Path dist) { Remove-Item dist -Recurse -Force }
    New-Item -ItemType Directory "dist\$name\bin" | Out-Null
    Copy-Item README.md, LICENSE "dist\$name"
    foreach ($p in $programs) {
        New-Item -ItemType Directory "dist\$name\$p" | Out-Null
        Copy-Item "$p\README.md" "dist\$name\$p"
        foreach ($more in "GRAPHICS.md", "sheet.png", "australia.png") { if (Test-Path "$p\$more") { Copy-Item "$p\$more" "dist\$name\$p" } }
        if (Test-Path "$p\LICENSE") { Copy-Item "$p\LICENSE" "dist\$name\$p" }
        Copy-Item "bin\$p.exe" "dist\$name\bin"
    }
    Compress-Archive "dist\$name" "dist\$name.zip"
    $hash = (Get-FileHash "dist\$name.zip" -Algorithm SHA256).Hash.ToLowerInvariant()
    Set-Content "dist\$name.zip.sha256" "$hash  $name.zip`n" -Encoding ascii -NoNewline
    Write-Host "Packed dist\$name.zip, SHA-256 $hash"
} finally { Pop-Location }
