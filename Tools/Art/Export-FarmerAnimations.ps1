# Redraw the farmer concept on the existing approved 16px villager frames.
# Hats and farm tools are placed as whole pixels; no smoothing or ground is added.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$frames = Join-Path $root 'Game/Assets/Art/Characters/Resources/VillagerPng'
$art = Join-Path $root 'ArtSources/Characters/Animations'
$dark = [Drawing.ColorTranslator]::FromHtml('#704B39')
$skin = [Drawing.ColorTranslator]::FromHtml('#E2BE88')
$green = [Drawing.ColorTranslator]::FromHtml('#3C654C')
$straw = [Drawing.ColorTranslator]::FromHtml('#A08A72')
$clips = [ordered]@{
    farmer_idle = @('idle_0','idle_1','idle_2','idle_3','idle_4','idle_5')
    farmer_walk = @('walk_0','walk_1','walk_2','walk_3')
    farmer_prepare = @('food_0','food_1','food_2','food_1')
    farmer_sow = @('food_0','food_1','food_2','food_3')
    farmer_harvest = @('food_0','food_1','food_2','food_1')
}
foreach ($clip in $clips.Keys) {
    $sources = $clips[$clip]
    $sheet = [Drawing.Bitmap]::new(16 * $sources.Count, 16)
    try {
        for ($frame = 0; $frame -lt $sources.Count; $frame++) {
            $source = [Drawing.Bitmap]::new((Join-Path $frames ($sources[$frame] + '.png')))
            $sprite = [Drawing.Bitmap]::new(16, 16)
            try {
                $top = 16; $left = 16; $right = -1
                for ($y=0; $y -lt 16; $y++) { for ($x=0; $x -lt 16; $x++) {
                    $p=$source.GetPixel($x,$y); $sprite.SetPixel($x,$y,$p)
                    if ($p.A -gt 0) { $top=[Math]::Min($top,$y) }
                }}
                # The upper three rows contain the head; center the same hat on it.
                for ($y=$top; $y -le [Math]::Min(15,$top+2); $y++) { for ($x=0; $x -lt 16; $x++) {
                    if ($source.GetPixel($x,$y).A -gt 0) { $left=[Math]::Min($left,$x); $right=[Math]::Max($right,$x) }
                }}
                $center=[int][Math]::Floor(($left+$right)/2)
                $hatY=[Math]::Max(1,$top-1)
                for ($x=$center-3; $x -le $center+3; $x++) { if($x -ge 0 -and $x -lt 16){$sprite.SetPixel($x,$hatY,$straw)} }
                for ($x=$center-2; $x -le $center+1; $x++) { if($x -ge 0 -and $x -lt 16){$sprite.SetPixel($x,$hatY-1,$skin)} }
                # The little apron is on the torso, never the head or foot row.
                for ($y=10; $y -le 11; $y++) { for ($x=7; $x -le 8; $x++) {
                    $body=$source.GetPixel($x,$y)
                    if ($body.A -gt 0 -and (($body.R -eq 226 -and $body.G -eq 190) -or
                        ($body.R -eq 160 -and $body.G -eq 138))) { $sprite.SetPixel($x,$y,$green) }
                }}
                # Work poses use the existing body/foot anchors. Distinct tool pixels
                # identify preparation and harvesting without introducing background.
                if ($clip -eq 'farmer_prepare') {
                    if ($frame -eq 0 -or $frame -eq 3) { $points=@(@(11,10),@(12,9),@(13,8),@(13,7),@(14,7)) }
                    else { $points=@(@(11,12),@(12,13),@(13,14),@(14,14)) }
                    foreach($p in $points){$sprite.SetPixel($p[0],$p[1],$dark)}
                    $p=$points[$points.Count-1]; $sprite.SetPixel($p[0],$p[1],$straw)
                    # Join the handle to the hand in the raised and lowered poses.
                    if ($frame -eq 0) { $sprite.SetPixel(10,10,$skin) }
                    if ($frame -eq 2) { $sprite.SetPixel(10,12,$skin) }
                }
                if ($clip -eq 'farmer_sow' -and ($frame -eq 1 -or $frame -eq 2)) {
                    $sprite.SetPixel(12,14,$dark); if($frame -eq 2){$sprite.SetPixel(14,14,$straw)}
                }
                if ($clip -eq 'farmer_harvest') {
                    for($y=10;$y -le 14;$y++){ $sprite.SetPixel(13,$y,$straw) }
                    $sprite.SetPixel(12,10,$skin); $sprite.SetPixel(14,11,$skin)
                    for($x=10;$x -le 12;$x++){ if($sprite.GetPixel($x,11).A -eq 0){$sprite.SetPixel($x,11,$skin)} }
                }
                # The older food-gathering poses contain isolated shoe pixels.
                # Connect only the feet, not the intentionally scattered seeds.
                if ($clip -in @('farmer_prepare','farmer_sow','farmer_harvest')) {
                    foreach ($x in @(6,9)) {
                        $foot = $sprite.GetPixel($x,14)
                        if ($foot.A -eq 0) { continue }
                        $connected = $false
                        for ($dx=-1; $dx -le 1; $dx++) {
                            if ($sprite.GetPixel($x+$dx,13).A -gt 0) { $connected = $true }
                        }
                        if (-not $connected) { $sprite.SetPixel($x,13,$foot) }
                    }
                }
                for($y=0;$y -lt 16;$y++){for($x=0;$x -lt 16;$x++){
                    $sheet.SetPixel($frame*16+$x,$y,$sprite.GetPixel($x,$y))
                }}
                $target=Join-Path $frames ($clip+'_'+$frame+'.png')
                $sprite.Save($target,[Drawing.Imaging.ImageFormat]::Png)
                $meta=$target+'.meta'
                if (-not (Test-Path -LiteralPath $meta)) {
                    $template=[IO.File]::ReadAllText((Join-Path $frames 'food_0.png.meta'))
                    $template=[regex]::Replace($template,'(?m)^guid: .+$','guid: '+[guid]::NewGuid().ToString('N'))
                    $template=$template.Replace('second: food_0_0','second: '+$clip+'_'+$frame+'_0')
                    $template=[regex]::Replace($template,'(?m)[ \t]+\r?$','')
                    [IO.File]::WriteAllText($meta,$template)
                }
            } finally { $source.Dispose(); $sprite.Dispose() }
        }
        $sheet.Save((Join-Path $art ($clip+'-sheet.png')),[Drawing.Imaging.ImageFormat]::Png)
        $preview=[Drawing.Bitmap]::new($sheet.Width*12,192)
        try {
            for($y=0;$y -lt $preview.Height;$y++){for($x=0;$x -lt $preview.Width;$x++){
                $preview.SetPixel($x,$y,$sheet.GetPixel([int][Math]::Floor($x/12),[int][Math]::Floor($y/12)))
            }}
            $preview.Save((Join-Path $art ($clip+'-preview.png')),[Drawing.Imaging.ImageFormat]::Png)
        } finally { $preview.Dispose() }
    } finally { $sheet.Dispose() }
}
