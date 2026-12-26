# Draws the icons for the Store package with the code of the programs in bin\.
# package-store.ps1 runs it, in Windows PowerShell because the programs use the .NET Framework.
# With -Logo it only draws the logos for the Store pages, and with -Ico the icons of the program files:
#   powershell -File store\make-icons.ps1 -Out . -Ico
# After that, build the programs again.
param([Parameter(Mandatory)][string]$Out, [string]$Programs = 'xroach,xsnow,xneko,xeyes,xantfarm', [switch]$Logo, [switch]$Ico)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$any = [Reflection.BindingFlags]'Public,NonPublic,Static,Instance'
$bin = Join-Path (Split-Path $PSScriptRoot) 'bin'
$types = @{}
$options = @{}
foreach ($p in @(@('xroach', 'XRoach'), @('xsnow', 'XSnow'), @('xneko', 'XNeko'), @('xeyes', 'XEyes'), @('xantfarm', 'XAntFarm'), @('xbirds', 'XBirds'))) {
    $code = [Reflection.Assembly]::LoadFile("$bin\$($p[0]).exe")
    $space = "WindoX11Toys.$($p[1])."
    $types[$p[0]] = { param($name) $code.GetType($space + $name, $true) }.GetNewClosure()
    $options[$p[0]] = [Activator]::CreateInstance((& $types[$p[0]] 'Options'))
}

function Invoke-Static($type, [string]$method, [object[]]$values) {
    $m = $type.GetMethods($any) | Where-Object { $_.Name -eq $method -and $_.IsStatic } | Select-Object -First 1
    $wanted = $m.GetParameters()
    $all = New-Object 'object[]' $wanted.Count
    for ($i = 0; $i -lt $wanted.Count; $i++) {
        $all[$i] = if ($i -ge $values.Count) { $wanted[$i].DefaultValue }
            elseif ($values[$i] -is [ValueType] -and $wanted[$i].ParameterType.IsPrimitive) { [Convert]::ChangeType($values[$i], $wanted[$i].ParameterType) }
            else { $values[$i].psobject.BaseObject }
    }
    $m.Invoke($null, $all)
}

function New-Picture([int]$width) {
    New-Object Drawing.Bitmap $width, $width, ([Drawing.Imaging.PixelFormat]::Format32bppPArgb)
}

function Open-Picture($picture) {
    $g = [Drawing.Graphics]::FromImage($picture)
    $g.SmoothingMode = 'AntiAlias'
    $g.InterpolationMode = 'HighQualityBicubic'
    $g.PixelOffsetMode = 'HighQuality'
    $g
}

# The same pictures as in the notification area, in any size.
function Get-Icon([string]$program, [int]$size) {
    $opt = $options[$program]
    if ($program -eq 'xsnow') { return Invoke-Static (& $types.xsnow 'Art') 'Icon' @($size, $opt.SnowColor) }
    if ($program -eq 'xantfarm') { return Invoke-Static (& $types.xantfarm 'FarmView') 'Icon' @($size, $opt) }
    if ($program -eq 'xbirds') { return Invoke-Static (& $types.xbirds 'Aviary') 'Icon' @($size) }
    if ($program -eq 'xroach') {
        $art = [Activator]::CreateInstance((& $types.xroach 'RoachArt'), $any, $null, [object[]]@($opt.RoachColor, $opt.GutsColor), $null)
        return Invoke-Static (& $types.xroach 'SpriteSet') 'RoachImage' @($size, $art, -45)
    }
    $picture = New-Picture $size
    $g = Open-Picture $picture
    if ($program -eq 'xneko') { [void](Invoke-Static (& $types.xneko 'Cat') 'Draw' @($g, $size, [Enum]::Parse((& $types.xneko 'Pose'), 'Sit'), $false, $opt)) }
    else {
        $g.TranslateTransform(0, $size / 8)
        [void](Invoke-Static (& $types.xeyes 'Eyes') 'Draw' @($g, $size, ($size * 0.75), ($size * 1.875), ($size * 0.9375), $opt))
    }
    $g.Dispose()
    $picture
}

function Save-Picture($picture, [string]$name) {
    $picture.Save((Join-Path $Out "$name.png"), [Drawing.Imaging.ImageFormat]::Png)
    $picture.Dispose()
}

# All sizes in one file. The small ones are not compressed, because some programs cannot read those that are.
function Save-Ico([string]$program, [string]$file) {
    $sizes = 16, 20, 24, 32, 40, 48, 64, 256
    $images = foreach ($size in $sizes) {
        $picture = Get-Icon $program $size
        $m = New-Object IO.MemoryStream
        if ($size -gt 48) { $picture.Save($m, [Drawing.Imaging.ImageFormat]::Png) }
        else {
            $w = New-Object IO.BinaryWriter $m
            foreach ($n in 40, $size, (2 * $size)) { $w.Write([int]$n) }
            $w.Write([int16]1); $w.Write([int16]32)
            foreach ($n in 0, 0, 0, 0, 0, 0) { $w.Write([int]$n) }
            for ($y = $size - 1; $y -ge 0; $y--) { for ($x = 0; $x -lt $size; $x++) { $w.Write($picture.GetPixel($x, $y).ToArgb()) } }
            # The mask for old programs: 1 where nothing is.
            for ($y = $size - 1; $y -ge 0; $y--) {
                $row = New-Object 'byte[]' ([int][Math]::Ceiling($size / 32) * 4)
                for ($x = 0; $x -lt $size; $x++) { if ($picture.GetPixel($x, $y).A -lt 128) { $row[$x -shr 3] = $row[$x -shr 3] -bor (128 -shr ($x -band 7)) } }
                $w.Write($row)
            }
        }
        $picture.Dispose()
        , $m.ToArray()
    }
    $all = New-Object IO.MemoryStream
    $w = New-Object IO.BinaryWriter $all
    foreach ($n in 0, 1, $sizes.Count) { $w.Write([int16]$n) }
    $at = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $side = [byte]($sizes[$i] % 256)
        $w.Write($side); $w.Write($side); $w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]32)
        $w.Write([int]$images[$i].Length); $w.Write([int]$at)
        $at += $images[$i].Length
    }
    foreach ($image in $images) { $w.Write([byte[]]$image) }
    [IO.File]::WriteAllBytes($file, $all.ToArray())
}

# An icon in the middle, with room around it.
function Save-Tile([string]$program, [int]$size, [double]$part, [string]$name) {
    $picture = New-Picture $size
    $g = Open-Picture $picture
    $inner = [int]($size * $part)
    $icon = Get-Icon $program $inner
    $at = [int](($size - $inner) / 2)
    $g.DrawImage($icon, $at, $at, $inner, $inner)
    $icon.Dispose()
    $g.Dispose()
    Save-Picture $picture $name
}

# For a whole package: four of the toys on a winter day, or its only program.
function Save-Logo([int]$size, [string]$name, [string[]]$show) {
    $picture = New-Picture $size
    $g = Open-Picture $picture
    $path = New-Object Drawing.Drawing2D.GraphicsPath
    $r = $size * 0.36
    foreach ($c in @(@(0, 0, 180), @(1, 0, 270), @(1, 1, 0), @(0, 1, 90))) { $path.AddArc([single]($c[0] * ($size - $r)), [single]($c[1] * ($size - $r)), [single]$r, [single]$r, $c[2], 90) }
    $path.CloseFigure()
    $sky = New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.Rectangle 0, 0, $size, $size), ([Drawing.Color]::FromArgb(125, 180, 225)), ([Drawing.Color]::FromArgb(205, 226, 242)), 90
    $g.FillPath($sky, $path)
    $alone = $show.Count -eq 1
    $each = [int]($size * $(if ($alone) { 0.76 } else { 0.38 }))
    $i = 0
    foreach ($program in $show) {
        $icon = Get-Icon $program $each
        $from = if ($alone) { 0.12 } else { 0.1 }
        $g.DrawImage($icon, [int]($size * ($from + 0.42 * ($i % 2))), [int]($size * ($from + 0.42 * [Math]::Floor($i / 2))), $each, $each)
        $icon.Dispose()
        $i++
    }
    $g.Dispose()
    Save-Picture $picture $name
}

New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
if ($Ico) { foreach ($program in $options.Keys) { Save-Ico $program (Join-Path $Out "$program\$program.ico") }; return }
$four = 'xeyes', 'xsnow', 'xneko', 'xroach'
if ($Logo) { Save-Logo 300 'logo-300' $four; Save-Logo 300 'logo-300-xbirds' 'xbirds'; return }
$chosen = $Programs.Split(',')
foreach ($program in $chosen) {
    foreach ($scale in 100, 200, 400) {
        Save-Tile $program (44 * $scale / 100) 0.9 "$program-44.scale-$scale"
        Save-Tile $program (150 * $scale / 100) 0.6 "$program-150.scale-$scale"
    }
    # Without a plate behind them, on dark and on light.
    foreach ($size in 16, 20, 24, 32, 40, 48, 64, 256) {
        foreach ($form in '', '_altform-unplated', '_altform-lightunplated') { Save-Picture (Get-Icon $program $size) "$program-44.targetsize-$size$form" }
    }
}
foreach ($scale in 100, 200, 400) { Save-Logo (50 * $scale / 100) "StoreLogo.scale-$scale" $(if ($chosen.Count -eq 1) { $chosen } else { $four }) }
