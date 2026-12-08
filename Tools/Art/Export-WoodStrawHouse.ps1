# Export the approved AI master onto the project's 24px grid and five-color palette.
# No smoothing or dithering: runtime alpha is binary and every texel is intentional.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$projectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$sourcePath = Join-Path $projectRoot 'ArtSources/Housing/wood_straw_house_ai.png'
$outputPath = Join-Path $projectRoot 'Game/Assets/Art/Resources/Buildings/wood_straw_house.png'
$previewPath = Join-Path $projectRoot 'ArtSources/Housing/wood_straw_house_preview.png'
$palette = @('E2BE88', 'A08A72', '704B39', '282536', '3C654C') | ForEach-Object {
    [System.Drawing.ColorTranslator]::FromHtml("#$_")
}
$source = [System.Drawing.Bitmap]::new($sourcePath)
$sprite = [System.Drawing.Bitmap]::new(24, 24)
$preview = [System.Drawing.Bitmap]::new(384, 384)
try {
    $left = $source.Width; $top = $source.Height; $right = -1; $bottom = -1
    for ($y = 0; $y -lt $source.Height; $y++) {
        for ($x = 0; $x -lt $source.Width; $x++) {
            if ($source.GetPixel($x, $y).A -lt 128) { continue }
            $left = [Math]::Min($left, $x); $right = [Math]::Max($right, $x)
            $top = [Math]::Min($top, $y); $bottom = [Math]::Max($bottom, $y)
        }
    }
    if ($right -lt $left) { throw 'The approved master has no opaque pixels.' }
    $width = $right - $left + 1; $height = $bottom - $top + 1
    $scale = 20.0 / [Math]::Max($width, $height)
    $targetWidth = [int][Math]::Round($width * $scale)
    $targetHeight = [int][Math]::Round($height * $scale)
    $offsetX = [int][Math]::Floor((24 - $targetWidth) / 2.0)
    $offsetY = 22 - $targetHeight
    for ($y = 0; $y -lt $targetHeight; $y++) {
        for ($x = 0; $x -lt $targetWidth; $x++) {
            $sx = $left + [int][Math]::Floor(($x + 0.5) * $width / $targetWidth)
            $sy = $top + [int][Math]::Floor(($y + 0.5) * $height / $targetHeight)
            $pixel = $source.GetPixel($sx, $sy)
            if ($pixel.A -lt 128) { continue }
            $nearest = $palette[0]; $distance = [double]::PositiveInfinity
            foreach ($color in $palette) {
                $candidate = [Math]::Pow($pixel.R - $color.R, 2) +
                    [Math]::Pow($pixel.G - $color.G, 2) + [Math]::Pow($pixel.B - $color.B, 2)
                if ($candidate -lt $distance) { $distance = $candidate; $nearest = $color }
            }
            $sprite.SetPixel($offsetX + $x, $offsetY + $y, $nearest)
        }
    }
    $sprite.Save($outputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    for ($y = 0; $y -lt 384; $y++) {
        for ($x = 0; $x -lt 384; $x++) {
            $preview.SetPixel($x, $y, $sprite.GetPixel([int][Math]::Floor($x / 16.0), [int][Math]::Floor($y / 16.0)))
        }
    }
    $preview.Save($previewPath, [System.Drawing.Imaging.ImageFormat]::Png)
    Write-Output "Exported 24x24 sprite: $outputPath"
}
finally { $source.Dispose(); $sprite.Dispose(); $preview.Dispose() }
