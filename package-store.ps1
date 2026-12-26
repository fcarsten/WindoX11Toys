# Packs the programs in bin\ into dist\ as packages for the Microsoft Store: one with the remakes of
# X11 programs, and one with xbirds. Run build.ps1 first.
# Needs the Windows SDK. The packages are not signed, because the Store does that.
$ErrorActionPreference = 'Stop'
# The names and identities have to be the same as in Partner Center.
$products = [ordered]@{
    RetroX11DesktopToys = @{
        Name = 'Retro X11 Desktop Toys'
        Identity = 'Carsten.RetroX11DesktopToys'
        Programs = [ordered]@{
            xroach   = 'Roaches that hide under your windows'
            xsnow    = 'Snow on your desktop and your windows'
            xneko    = 'A cat that follows the mouse pointer'
            xeyes    = 'Eyes that follow the mouse pointer'
            xantfarm = 'Ants that dig tunnels on your desktop'
        }
    }
    xbirds = @{
        Name = 'xbirds'
        Identity = 'Carsten.xbirds'
        Provisional = $true              # remove this line when both are from Partner Center
        Programs = [ordered]@{ xbirds = 'Birds that live on your desktop and your windows' }
    }
}
$sdk = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" | Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1
if (-not $sdk) { throw 'The Windows SDK is not installed' }
$tools = $sdk.DirectoryName
function Invoke-Tool([string]$tool, [string[]]$arguments) {
    $output = & "$tools\$tool" @arguments 2>&1
    if ($LASTEXITCODE -ne 0) { throw "$tool failed:`n$($output -join "`n")" }
}
Push-Location $PSScriptRoot
try {
    if ((Get-Content common\Version.cs -Raw) -notmatch 'AssemblyInformationalVersion\("(\d+\.\d+\.\d+)"\)') { throw 'No version in common\Version.cs' }
    $version = $Matches[1]
    if (Test-Path dist\store) { Remove-Item dist\store -Recurse -Force }
    foreach ($file in $products.Keys) {
        $product = $products[$file]
        $layout = "$PSScriptRoot\dist\store\$file"
        $config = "$PSScriptRoot\dist\priconfig.xml"
        $package = "$PSScriptRoot\dist\$file-$version.msix"
        New-Item -ItemType Directory $layout | Out-Null

        $applications = foreach ($p in $product.Programs.Keys) {
            if ((Get-Item "bin\$p.exe").VersionInfo.ProductVersion -ne $version) { throw "bin\$p.exe is not version $version. Build it again." }
            Copy-Item "bin\$p.exe" $layout
            # A folder in the Start menu, if there is more than one program.
            $group = if ($product.Programs.Count -gt 1) { " VisualGroup=`"$($product.Name)`"" }
            # The startup task needs the name of the program, see StorePackage.cs.
            @"
    <Application Id="$p" Executable="$p.exe" EntryPoint="Windows.FullTrustApplication">
      <uap3:VisualElements DisplayName="$p" Description="$($product.Programs[$p])" BackgroundColor="transparent"
        Square150x150Logo="Assets\$p-150.png" Square44x44Logo="Assets\$p-44.png"$group />
      <Extensions>
        <desktop:Extension Category="windows.startupTask" Executable="$p.exe" EntryPoint="Windows.FullTrustApplication">
          <desktop:StartupTask TaskId="$p" Enabled="false" DisplayName="$p" />
        </desktop:Extension>
        <uap3:Extension Category="windows.appExecutionAlias" Executable="$p.exe" EntryPoint="Windows.FullTrustApplication">
          <uap3:AppExecutionAlias><desktop:ExecutionAlias Alias="$p.exe" /></uap3:AppExecutionAlias>
        </uap3:Extension>
      </Extensions>
    </Application>
"@
        }
        $template = (Get-Content store\AppxManifest.template.xml -Raw) -replace '<!--.*?-->\s*', ''
        $manifest = $template.Replace('{VERSION}', "$version.0").Replace('{IDENTITY}', $product.Identity).Replace('{NAME}', $product.Name).Replace('{APPLICATIONS}', ($applications -join "`r`n"))
        Set-Content "$layout\AppxManifest.xml" $manifest -Encoding utf8
        Copy-Item LICENSE "$layout\LICENSE.txt"
        if ($product.Programs.Contains('xsnow')) { Copy-Item xsnow\LICENSE "$layout\LICENSE-xsnow.txt" }

        & powershell.exe -NoProfile -ExecutionPolicy Bypass -File store\make-icons.ps1 -Out "$layout\Assets" -Programs ($product.Programs.Keys -join ',')
        if ($LASTEXITCODE -ne 0) { throw 'Drawing the icons failed' }

        Invoke-Tool makepri.exe @('createconfig', '/cf', $config, '/dq', 'en-US', '/o')
        # Otherwise it puts some sizes of the icons into files of their own, for packages that we do not make.
        $settings = [xml](Get-Content $config -Raw)
        [void]$settings.resources.RemoveChild($settings.resources.packaging)
        $settings.Save($config)
        Invoke-Tool makepri.exe @('new', '/pr', $layout, '/cf', $config, '/mn', "$layout\AppxManifest.xml", '/of', "$layout\resources.pri", '/o')
        Invoke-Tool makeappx.exe @('pack', '/d', $layout, '/p', $package, '/o')
        Remove-Item $config
        Write-Host "Packed $package"
        if ($product.Provisional) { Write-Warning "$($product.Identity) is only a guess. Reserve the name in Partner Center, and enter the name and identity from there in package-store.ps1." }
    }
} finally { Pop-Location }
