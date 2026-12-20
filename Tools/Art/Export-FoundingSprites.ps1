# Reproduce the ImageGen -> native grid -> restricted palette workflow.
param([ValidateSet('All', 'Campfire', 'StorageCart')][string]$Only = 'All')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$sourceDir = Join-Path $projectRoot 'ArtSources/Founding'
$runtimeDir = Join-Path $projectRoot 'Game/Assets/Art/Resources/Buildings'
$palette = @('E2BE88', 'A08A72', '704B39', '282536', 'E89A44', 'C96735') | ForEach-Object {
    [Drawing.ColorTranslator]::FromHtml("#$_")
}
function Get-Bounds($image, $cell, $cellWidth) {
    $left = $cellWidth; $right = -1; $top = $image.Height; $bottom = -1
    for ($y = 0; $y -lt $image.Height; $y++) {
        for ($x = 0; $x -lt $cellWidth; $x++) {
            if ($image.GetPixel($cell * $cellWidth + $x, $y).A -lt 128) { continue }
            $left = [Math]::Min($left, $x); $right = [Math]::Max($right, $x)
            $top = [Math]::Min($top, $y); $bottom = [Math]::Max($bottom, $y)
        }
    }
    if ($right -lt $left) { throw 'Empty source cell' }
    return @($left, $top, $right, $bottom)
}
function Export-Set($name, $count, $size, $colorCount, $destination) {
    $masterName = if ($name -eq 'storage_cart') { 'storage_cart_front' } else { $name }
    $source = [Drawing.Bitmap]::new((Join-Path $sourceDir "${masterName}_ai.png"))
    $sprites = @()
    $sheet = [Drawing.Bitmap]::new($size * $count, $size)
    try {
        $cellWidth = [int][Math]::Floor($source.Width / $count)
        $bounds = @()
        $left = $cellWidth; $top = $source.Height; $right = -1; $bottom = -1
        for ($i = 0; $i -lt $count; $i++) {
            $b = Get-Bounds $source $i $cellWidth
            $bounds += ,$b
            $left = [Math]::Min($left, $b[0]); $top = [Math]::Min($top, $b[1])
            $right = [Math]::Max($right, $b[2]); $bottom = [Math]::Max($bottom, $b[3])
        }
        # All cart states share a crop, scale and baseline.
        $width = $right - $left + 1; $height = $bottom - $top + 1
        $scale = ($size - 2.0) / [Math]::Max($width, $height)
        $tw = [int][Math]::Round($width * $scale); $th = [int][Math]::Round($height * $scale)
        $ox = [int][Math]::Floor(($size - $tw) / 2.0); $oy = $size - 1 - $th
        for ($i = 0; $i -lt $count; $i++) {
            $sprite = [Drawing.Bitmap]::new($size, $size)
            $sprites += $sprite
            $shiftX = [int][Math]::Round(($bounds[$i][0] + $bounds[$i][2] - $bounds[0][0] - $bounds[0][2]) / 2.0)
            $shiftY = $bounds[$i][3] - $bounds[0][3]
            for ($y = 0; $y -lt $th; $y++) {
                for ($x = 0; $x -lt $tw; $x++) {
                    $localX = $left + $shiftX + [int][Math]::Floor(($x + .5) * $width / $tw)
                    $sx = $i * $cellWidth + [Math]::Max(0, [Math]::Min($cellWidth - 1, $localX))
                    $sy = [Math]::Max(0, [Math]::Min($source.Height - 1, ($top + $shiftY + [int][Math]::Floor(($y + .5) * $height / $th))))
                    $pixel = $source.GetPixel($sx, $sy)
                    if ($pixel.A -lt 128) { continue }
                    $nearest = $palette[0]; $distance = [double]::PositiveInfinity
                    for ($p = 0; $p -lt $colorCount; $p++) {
                        $color = $palette[$p]
                        $d = [Math]::Pow($pixel.R - $color.R, 2) + [Math]::Pow($pixel.G - $color.G, 2) + [Math]::Pow($pixel.B - $color.B, 2)
                        if ($d -lt $distance) { $distance = $d; $nearest = $color }
                    }
                    $sprite.SetPixel($ox + $x, $oy + $y, $nearest)
                }
            }
            # Keep the front-facing chassis fixed; cargo changes only inside its bed.
            if ($count -gt 1 -and $i -gt 0) {
                for ($y = 0; $y -lt $size; $y++) {
                    for ($x = 0; $x -lt $size; $x++) {
                        if ($x -ge 5 -and $x -le 17 -and $y -ge 4 -and $y -le 13) { continue }
                        $sprite.SetPixel($x, $y, $sprites[0].GetPixel($x, $y))
                    }
                }
            }
            $file = if ($count -eq 1) { $destination } else { Join-Path $destination "${name}_$i.png" }
            $sprite.Save($file, [Drawing.Imaging.ImageFormat]::Png)
            for ($y = 0; $y -lt $size; $y++) {
                for ($x = 0; $x -lt $size; $x++) { $sheet.SetPixel($i * $size + $x, $y, $sprite.GetPixel($x, $y)) }
            }
        }
        $sheet.Save((Join-Path $sourceDir "${name}_sheet.png"), [Drawing.Imaging.ImageFormat]::Png)
        $preview = [Drawing.Bitmap]::new($size * $count * 12, $size * 12)
        try {
            for ($y = 0; $y -lt $preview.Height; $y++) {
                for ($x = 0; $x -lt $preview.Width; $x++) {
                    $preview.SetPixel($x, $y, $sheet.GetPixel([int][Math]::Floor($x / 12.0), [int][Math]::Floor($y / 12.0)))
                }
            }
            $preview.Save((Join-Path $sourceDir "${name}_preview.png"), [Drawing.Imaging.ImageFormat]::Png)
        } finally { $preview.Dispose() }
    } finally { $source.Dispose(); $sheet.Dispose(); foreach ($s in $sprites) { $s.Dispose() } }
}
if ($Only -ne 'StorageCart') {
    Export-Set 'campfire' 1 16 6 (Join-Path $projectRoot 'Game/Assets/Art/Terrain/IslandBiomeSprites/sprites/buildings/campfire.png')
}
if ($Only -ne 'Campfire') { Export-Set 'storage_cart' 4 24 4 $runtimeDir }
