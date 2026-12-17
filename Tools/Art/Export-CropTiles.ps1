# Export the generated field concept to repeatable 16px game tiles.
# Pixel-center sampling and a fixed palette prevent blurred or semi-transparent edges.
param([string]$OutputRoot = (Join-Path $PSScriptRoot '../..'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$sourcePath = Join-Path $PSScriptRoot '../../ArtSources/Farming/fields_concept_ai.png'
$output = Join-Path $OutputRoot 'Game/Assets/Art/Resources/Farming'
$previewPath = Join-Path $OutputRoot 'ArtSources/Farming/fields_preview.png'
[IO.Directory]::CreateDirectory($output) | Out-Null
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($previewPath)) | Out-Null
$palette = '282536','704B39','A08A72','3C654C','63905A','E2BE88' | ForEach-Object {
    [Drawing.ColorTranslator]::FromHtml("#$_")
}
$crops = [ordered]@{
    preparation = 53
    sowing = 478
    growing = 900
    harvesting = 1323
    ready = 1745
}
$source = [Drawing.Bitmap]::new($sourcePath)
$sheet = [Drawing.Bitmap]::new(16 * 5, 16)
try {
    $number = 0
    foreach ($name in $crops.Keys) {
        $tile = [Drawing.Bitmap]::new(16, 16)
        try {
            for ($y=0; $y -lt 16; $y++) {
                for ($x=0; $x -lt 16; $x++) {
                    $sx = $crops[$name] + [int][Math]::Floor(($x + .5) * 372 / 16)
                    $sy = 166 + [int][Math]::Floor(($y + .5) * 392 / 16)
                    $pixel = $source.GetPixel($sx, $sy)
                    $best = $palette[0]; $distance = [double]::PositiveInfinity
                    foreach ($p in $palette) {
                        $d = [Math]::Pow($pixel.R-$p.R,2) + [Math]::Pow($pixel.G-$p.G,2) + [Math]::Pow($pixel.B-$p.B,2)
                        if ($d -lt $distance) { $distance = $d; $best = $p }
                    }
                    $tile.SetPixel($x, $y, $best)
                }
            }
            # Treat the concept's furrows as continuous rows, not independent
            # square patches. Repeating the tile must not draw a chessboard.
            for ($y=0; $y -lt 16; $y++) {
                $soil = if (($y % 4) -eq 1) { $palette[0] } else { $palette[1] }
                for ($x=0; $x -lt 16; $x++) { $tile.SetPixel($x,$y,$soil) }
            }
            # Keep seeds and growing shoots legible at native size, even on a
            # small field. Every mark is placed on the actual 16px grid.
            if ($name -eq 'sowing') {
                foreach ($y in 4,8,12) { foreach ($x in 2,6,10,14) { $tile.SetPixel($x,$y,$palette[5]) } }
            }
            if ($name -eq 'growing') {
                foreach ($y in 4,8,12) { foreach ($x in 2,6,10,14) {
                    $tile.SetPixel($x,$y,$palette[4]); $tile.SetPixel($x,($y-1),$palette[3])
                    if ($x -lt 15) { $tile.SetPixel(($x+1),($y-1),$palette[4]) }
                } }
            }
            if ($name -eq 'harvesting') {
                foreach ($y in 4,8,12) { foreach ($x in 2,6,10,14) {
                    $tile.SetPixel($x,$y,$palette[2])
                    $tile.SetPixel($x,($y-1),$palette[5])
                    $tile.SetPixel(($x-1),($y-2),$palette[5])
                    $tile.SetPixel(($x+1),($y-2),$palette[5])
                } }
            }
            if ($name -eq 'ready') {
                foreach ($y in 5,12) { foreach ($x in 4,12) {
                    $tile.SetPixel($x,$y,$palette[5]); $tile.SetPixel(($x-1),$y,$palette[2]);
                    $tile.SetPixel(($x+1),$y,$palette[2]); $tile.SetPixel($x,($y-1),$palette[5]);
                } }
            }
            # Opposite borders match so repeating a tile has no broken seam.
            for ($i=0; $i -lt 16; $i++) { $tile.SetPixel(15,$i,$tile.GetPixel(0,$i)) }
            for ($i=0; $i -lt 16; $i++) { $tile.SetPixel($i,15,$tile.GetPixel($i,0)) }
            for ($y=0; $y -lt 16; $y++) { for ($x=0; $x -lt 16; $x++) {
                $sheet.SetPixel($number * 16 + $x, $y, $tile.GetPixel($x,$y))
            } }
            $tile.Save((Join-Path $output "field_$name.png"), [Drawing.Imaging.ImageFormat]::Png)
        } finally { $tile.Dispose() }
        $number++
    }
    $preview = [Drawing.Bitmap]::new(16 * 5 * 16, 16 * 16)
    try {
        for ($y=0; $y -lt $preview.Height; $y++) {
            for ($x=0; $x -lt $preview.Width; $x++) {
                $preview.SetPixel($x, $y, $sheet.GetPixel(($x -shr 4), ($y -shr 4)))
            }
        }
        $preview.Save($previewPath, [Drawing.Imaging.ImageFormat]::Png)
    } finally { $preview.Dispose() }
} finally { $sheet.Dispose(); $source.Dispose() }

# Small transparent construction marker: grid-aligned reproduction of the
# generated stake concept. Placed in the four corners until initial preparation
# is completed, then removed from view without changing simulation state.
$stake = [Drawing.Bitmap]::new(16, 16)
try {
    $dark=$palette[0]; $wood=$palette[1]; $light=$palette[2]; $cloth=$palette[5]
    for ($y=4; $y -le 12; $y++) { $stake.SetPixel(7,$y,$dark); $stake.SetPixel(8,$y,$wood) }
    $stake.SetPixel(8,4,$light)
    foreach ($x in 8,9,10,11) { $stake.SetPixel($x,6,$cloth); $stake.SetPixel($x,7,$cloth) }
    $stake.SetPixel(10,8,$cloth)
    $stake.Save((Join-Path $output 'field_stake.png'),[Drawing.Imaging.ImageFormat]::Png)
} finally { $stake.Dispose() }
