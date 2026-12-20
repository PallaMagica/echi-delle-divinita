# Preview-only export: intentionally writes nothing under Game/Assets.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$proposalDir = Join-Path $projectRoot 'ArtSources/Housing/Proposal20261220'
$palette = @('E2BE88', 'A08A72', '704B39', '282536') | ForEach-Object { [Drawing.ColorTranslator]::FromHtml("#$_") }
$source = [Drawing.Bitmap]::new((Join-Path $proposalDir 'house_ai.png'))
$sprite = [Drawing.Bitmap]::new(24, 24)
$preview = [Drawing.Bitmap]::new(384, 384)
try {
    $left = $source.Width; $top = $source.Height; $right = -1; $bottom = -1
    for ($y = 0; $y -lt $source.Height; $y++) {
        for ($x = 0; $x -lt $source.Width; $x++) {
            if ($source.GetPixel($x, $y).A -lt 128) { continue }
            $left = [Math]::Min($left, $x); $right = [Math]::Max($right, $x)
            $top = [Math]::Min($top, $y); $bottom = [Math]::Max($bottom, $y)
        }
    }
    $width = $right - $left + 1; $height = $bottom - $top + 1
    $scale = 22.0 / [Math]::Max($width, $height)
    $tw = [int][Math]::Round($width * $scale); $th = [int][Math]::Round($height * $scale)
    $ox = [int][Math]::Floor((24 - $tw) / 2.0); $oy = 23 - $th
    for ($y = 0; $y -lt $th; $y++) {
        for ($x = 0; $x -lt $tw; $x++) {
            $sx = $left + [int][Math]::Floor(($x + .5) * $width / $tw)
            $sy = $top + [int][Math]::Floor(($y + .5) * $height / $th)
            $pixel = $source.GetPixel($sx, $sy)
            if ($pixel.A -lt 128) { continue }
            $nearest = $palette[0]; $distance = [double]::PositiveInfinity
            foreach ($color in $palette) {
                $d = [Math]::Pow($pixel.R - $color.R, 2) + [Math]::Pow($pixel.G - $color.G, 2) + [Math]::Pow($pixel.B - $color.B, 2)
                if ($d -lt $distance) { $distance = $d; $nearest = $color }
            }
            $sprite.SetPixel($ox + $x, $oy + $y, $nearest)
        }
    }
    $sprite.Save((Join-Path $proposalDir 'house_24.png'), [Drawing.Imaging.ImageFormat]::Png)
    for ($y = 0; $y -lt 384; $y++) {
        for ($x = 0; $x -lt 384; $x++) { $preview.SetPixel($x, $y, $sprite.GetPixel(($x -shr 4), ($y -shr 4))) }
    }
    $preview.Save((Join-Path $proposalDir 'house_preview.png'), [Drawing.Imaging.ImageFormat]::Png)
} finally { $source.Dispose(); $sprite.Dispose(); $preview.Dispose() }
