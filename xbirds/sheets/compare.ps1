# Shows which poses look different from an earlier version, before on the left and after on the right.
#   .\xbirds\sheets\compare.ps1                      all birds, with the last commit
#   .\xbirds\sheets\compare.ps1 eagle -With v1.2.0   one bird, with a tag or another commit
#   .\xbirds\sheets\compare.ps1 eagle -Size 1        as on a screen at 100%, enlarged
param([string[]]$Only = @(), [string]$With = 'HEAD', [ValidateRange(1, 9)][int]$Size = 4)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot)
$work = Join-Path $root 'dist\tools'
$old = Join-Path $work 'before'
New-Item -ItemType Directory -Force $work | Out-Null
if (Test-Path $old) { Remove-Item -Recurse -Force $old }
git -C $root archive --format=zip -o "$old.zip" $With common xbirds
if ($LASTEXITCODE) { throw "There is no version $With with xbirds" }
Expand-Archive "$old.zip" $old
$versions = @{ before = (& "$PSScriptRoot\build.ps1" -Source $old -Name 'sheets-before'); after = (& "$PSScriptRoot\build.ps1") }
foreach ($v in 'before', 'after') {
    & $versions[$v] poses "$work\$v.poses" $Size @Only
    if ($LASTEXITCODE) { throw "Drawing the birds $v failed" }
}
& $versions.after compare "$work\before.poses" "$work\after.poses" "$work\compare.png"
if ($LASTEXITCODE) { throw 'Comparing failed' }
