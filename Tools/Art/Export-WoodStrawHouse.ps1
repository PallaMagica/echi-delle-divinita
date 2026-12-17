# Export the new AI master onto the project's 24px grid and four-color palette.
# No smoothing or dithering: runtime alpha is binary and every texel is intentional.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$projectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$sourcePath = Join-Path $projectRoot 'ArtSources/Housing/wood_straw_house_v2_ai.png'
$outputPath = Join-Path $projectRoot 'Game/Assets/Art/Resources/Buildings/wood_straw_house.png'
$previewPath = Join-Path $projectRoot 'ArtSources/Housing/wood_straw_house_preview.png'
$palette = @('E2BE88', 'A08A72', '704B39', '282536') | ForEach-Object {
    [System.Drawing.ColorTranslator]::FromHtml("#$_")
}
$source = [System.Drawing.Bitmap]::new($sourcePath)
$sprite = [System.Drawing.Bitmap]::new(24, 24)
$preview = [System.Drawing.Bitmap]::new(384, 384)
try {
    # Crop the generated house, excluding isolated semi-transparent edge artefacts.
    $left = 105; $top = 147; $width = 1036; $height = 1028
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
