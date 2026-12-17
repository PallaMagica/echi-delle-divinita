# Apply the agricultural-era woven tunic to the approved 16px animation poses.
# Pixel positions, transparency, tools, face, and feet stay anchored to the source.
param([string]$OutputRoot = (Join-Path $PSScriptRoot '../../Game/Assets/Art/Characters/Resources/VillagerPng'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$sourceRoot = Join-Path $projectRoot 'Game/Assets/Art/Characters/Resources/VillagerPng'
[IO.Directory]::CreateDirectory($OutputRoot) | Out-Null
$green = [Drawing.ColorTranslator]::FromHtml('#3C654C')
$skin = [Drawing.ColorTranslator]::FromHtml('#E2BE88')
$oldCloth = [Drawing.ColorTranslator]::FromHtml('#A08A72')
$tunic = [Drawing.ColorTranslator]::FromHtml('#A2522C')
$belt = [Drawing.ColorTranslator]::FromHtml('#704B39')
foreach ($clip in @('idle','walk','wood','stone','food')) {
    $count = if ($clip -eq 'idle') { 6 } else { 4 }
    for ($frame = 0; $frame -lt $count; $frame++) {
        $source = [Drawing.Bitmap]::new((Join-Path $sourceRoot "${clip}_${frame}.png"))
        $output = [Drawing.Bitmap]::new(16, 16)
        try {
            if ($source.Width -ne 16 -or $source.Height -ne 16) { throw "Unexpected frame size: $clip $frame" }
            $top = 16; $left = 16; $right = -1
            for ($y=0; $y -lt 16; $y++) { for ($x=0; $x -lt 16; $x++) {
                $p = $source.GetPixel($x,$y)
                $output.SetPixel($x,$y,$p)
                if ($p.A -eq 255 -and $p.ToArgb() -eq $green.ToArgb()) {
                    $top = [Math]::Min($top,$y); $left = [Math]::Min($left,$x); $right = [Math]::Max($right,$x)
                }
            }}
            if ($right -lt $left) { throw "Missing original clothing anchor: $clip $frame" }
            for ($y=0; $y -lt 16; $y++) { for ($x=0; $x -lt 16; $x++) {
                $p = $source.GetPixel($x,$y)
                if ($p.A -ne 255) { continue }
                if ($p.ToArgb() -eq $green.ToArgb()) { $output.SetPixel($x,$y,$tunic); continue }
                # Only dress the torso immediately above the hips; never draw beyond the original silhouette.
                if ($y -ge $top-2 -and $y -lt $top -and $x -ge $left -and $x -le $right -and
                    ($p.ToArgb() -eq $skin.ToArgb() -or $p.ToArgb() -eq $oldCloth.ToArgb())) {
                    $output.SetPixel($x,$y,$tunic)
                }
            }}
            # One belt pixel, at the edge of the original waist, avoids obscuring the rest of the garment.
            for ($x=$left; $x -le $right; $x++) {
                if ($source.GetPixel($x,$top).ToArgb() -eq $green.ToArgb()) { $output.SetPixel($x,$top,$belt); break }
            }
            $output.Save((Join-Path $OutputRoot "era_${clip}_${frame}.png"), [Drawing.Imaging.ImageFormat]::Png)
        } finally { $output.Dispose(); $source.Dispose() }
    }
}
