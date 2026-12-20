# Preserve the approved campfire base and use ImageGen flame color variations.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$sourceDir = Join-Path $projectRoot 'ArtSources/Founding'
$runtimeDir = Join-Path $projectRoot 'Game/Assets/Art/Resources/Buildings'
$source = [Drawing.Bitmap]::new((Join-Path $sourceDir 'campfire_idle_ai.png'))
$original = [Drawing.Bitmap]::new((Join-Path $projectRoot 'Game/Assets/Art/Terrain/IslandBiomeSprites/sprites/buildings/campfire.png'))
$sheet = [Drawing.Bitmap]::new(64, 16)
$warm = @('E2BE88', 'E89A44', 'C96735') | ForEach-Object { [Drawing.ColorTranslator]::FromHtml("#$_") }
try {
    $cw = [int][Math]::Floor($source.Width / 4.0)
    for ($i = 0; $i -lt 4; $i++) {
        $sprite = [Drawing.Bitmap]::new($original)
        try {
            if ($i -gt 0) {
                # Sample the generated warm flame only. The original stone/log
                # pixels are never repainted, including where they border the fire.
                $left = $cw; $right = -1; $top = $source.Height; $bottom = -1
                for ($y=0; $y -lt $source.Height; $y++) {
                    for ($x=0; $x -lt $cw; $x++) {
                        $p = $source.GetPixel($i * $cw + $x, $y)
                        if ($p.A -lt 128 -or $p.R -lt 175 -or $p.G -lt 90 -or $p.G -gt 210 -or $p.R - $p.B -lt 55) { continue }
                        $left = [Math]::Min($left,$x); $right = [Math]::Max($right,$x)
                        $top = [Math]::Min($top,$y); $bottom = [Math]::Max($bottom,$y)
                    }
                }
                if ($right -lt $left) { throw 'Generated flame is empty' }
                for ($y=1; $y -le 9; $y++) {
                    for ($x=3; $x -le 11; $x++) {
                        $p = $original.GetPixel($x,$y)
                        if ($p.A -eq 0 -or $p.R -notin @(226,232,201)) { continue }
                        $sx = $i * $cw + $left + [int][Math]::Floor(($x - 3 + .5) * ($right - $left + 1) / 9.0)
                        $sy = $top + [int][Math]::Floor(($y - 1 + .5) * ($bottom - $top + 1) / 9.0)
                        $sample = $source.GetPixel($sx,$sy)
                        if ($sample.A -lt 128 -or $sample.R - $sample.B -lt 55) { continue }
                        $nearest = $warm[0]; $distance = [double]::PositiveInfinity
                        foreach ($color in $warm) {
                            $d = [Math]::Pow($sample.R-$color.R,2) + [Math]::Pow($sample.G-$color.G,2) + [Math]::Pow($sample.B-$color.B,2)
                            if ($d -lt $distance) { $distance = $d; $nearest = $color }
                        }
                        $sprite.SetPixel($x,$y,$nearest)
                    }
                }
                # Small native-grid tip corrections: one-pixel flicker, no bobbing
                # of the whole fire. Changes remain above the fixed stone ring.
                switch ($i) {
                    1 { $sprite.SetPixel(8,1,[Drawing.Color]::Transparent); $sprite.SetPixel(9,2,$warm[2]) }
                    2 { $sprite.SetPixel(7,1,$warm[2]); $sprite.SetPixel(8,2,$warm[1]) }
                    3 { $sprite.SetPixel(9,3,[Drawing.Color]::Transparent); $sprite.SetPixel(7,3,$warm[1]) }
                }
                $sprite.Save((Join-Path $runtimeDir "campfire_idle_$i.png"),[Drawing.Imaging.ImageFormat]::Png)
            }
            for ($y=0; $y -lt 16; $y++) {
                for ($x=0; $x -lt 16; $x++) { $sheet.SetPixel($i*16+$x,$y,$sprite.GetPixel($x,$y)) }
            }
        } finally { $sprite.Dispose() }
    }
    $sheet.Save((Join-Path $sourceDir 'campfire_idle_sheet.png'),[Drawing.Imaging.ImageFormat]::Png)
} finally { $source.Dispose(); $original.Dispose(); $sheet.Dispose() }
