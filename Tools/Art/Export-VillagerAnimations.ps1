# Normalize ImageGen's 2x2 masters to individual 16px PNG frames.
# Use one scale for the entire character, with the hips centered and feet fixed.
param([string[]]$Clips = @('idle','walk','wood','stone','food'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$sourceRoot = Join-Path $projectRoot 'ArtSources/Characters/Animations'
$outputRoot = Join-Path $projectRoot 'Game/Assets/Art/Characters/Resources/VillagerPng'
$palette = @('704B39','E2BE88','3C654C','A08A72','C75F68') | ForEach-Object {
    [Drawing.ColorTranslator]::FromHtml("#$_")
}
$scalePerCell = 10.0 / 370.0 # upright body in the 640px master cell
foreach ($clip in $Clips) {
    if ($clip -eq 'idle') {
        # The reviewed native sheet is canonical: never resample the AI master over it.
        $approved = [Drawing.Bitmap]::new((Join-Path $sourceRoot 'idle-approved-sheet.png'))
        $idlePreview = [Drawing.Bitmap]::new(1152,192)
        try {
            if ($approved.Width -ne 96 -or $approved.Height -ne 16) { throw 'Expected six approved 16px idle frames.' }
            for ($f=0;$f -lt 6;$f++) {
                $idleFrame = [Drawing.Bitmap]::new(16,16)
                try {
                    for ($y=0;$y -lt 16;$y++) {for ($x=0;$x -lt 16;$x++) {
                        $idleFrame.SetPixel($x,$y,$approved.GetPixel($f*16+$x,$y))
                    }}
                    $idleFrame.Save((Join-Path $outputRoot "idle_$f.png"),[Drawing.Imaging.ImageFormat]::Png)
                } finally {$idleFrame.Dispose()}
            }
            $approved.Save((Join-Path $sourceRoot 'idle-sheet.png'),[Drawing.Imaging.ImageFormat]::Png)
            for ($y=0;$y -lt 192;$y++) {for ($x=0;$x -lt 1152;$x++) {
                $idlePreview.SetPixel($x,$y,$approved.GetPixel([int][Math]::Floor($x/12.0),[int][Math]::Floor($y/12.0)))
            }}
            $idlePreview.Save((Join-Path $sourceRoot 'idle-preview.png'),[Drawing.Imaging.ImageFormat]::Png)
        } finally {$approved.Dispose();$idlePreview.Dispose()}
        continue;
    }
    $master = [Drawing.Bitmap]::new((Join-Path $sourceRoot "$clip-master.png"))
    $sheet = [Drawing.Bitmap]::new(64,16)
    try {
        $cellWidth = [int]($master.Width/2); $cellHeight = [int]($master.Height/2)
        $scale = $scalePerCell * 640.0 / $cellHeight
        for ($frame=0; $frame -lt 4; $frame++) {
            $originX = ($frame%2)*$cellWidth; $originY = [int][Math]::Floor($frame/2.0)*$cellHeight
            $hipsTotal=0.0; $hipsCount=0; $feet=-1
            for($y=0; $y -lt $cellHeight; $y++) {for($x=0; $x -lt $cellWidth; $x++) {
                $p=$master.GetPixel($originX+$x,$originY+$y)
                if($p.A -lt 224) {continue}
                # The shorts provide a stable body anchor even when tools change sides.
                if($p.G -gt $p.R*1.05 -and $p.G -gt $p.B*1.15 -and $p.G -lt 145) {
                    $hipsTotal+=$x; $hipsCount++
                }
                if($p.R -gt 140 -and $p.G -gt 110 -and $p.B -gt 65 -and $p.R -gt $p.G*1.1) {
                    $feet=[Math]::Max($feet,$y)
                }
            }}
            if($hipsCount -eq 0 -or $feet -lt 0) {throw "Missing character anchors in $clip frame $frame"}
            $hips=$hipsTotal/$hipsCount
            $sprite=[Drawing.Bitmap]::new(16,16)
            try {
                for($y=0; $y -lt 16; $y++) {for($x=0; $x -lt 16; $x++) {
                    $sx=[int][Math]::Floor($hips+($x-7.5)/$scale)
                    $sy=[int][Math]::Floor($feet+($y-14.0)/$scale)
                    if($sx -lt 0 -or $sy -lt 0 -or $sx -ge $cellWidth -or $sy -ge $cellHeight) {continue}
                    $pixel=$master.GetPixel($originX+$sx,$originY+$sy)
                    if($pixel.A -lt 192) {continue}
                    $nearest=$palette[0]; $distance=[double]::PositiveInfinity
                    foreach($color in $palette) {
                        $d=[Math]::Pow($pixel.R-$color.R,2)+[Math]::Pow($pixel.G-$color.G,2)+[Math]::Pow($pixel.B-$color.B,2)
                        if($d -lt $distance) {$distance=$d; $nearest=$color}
                    }
                    $sprite.SetPixel($x,$y,$nearest)
                    $sheet.SetPixel($frame*16+$x,$y,$nearest)
                }}
                $sprite.Save((Join-Path $outputRoot "${clip}_${frame}.png"),[Drawing.Imaging.ImageFormat]::Png)
            } finally {$sprite.Dispose()}
        }
        $sheet.Save((Join-Path $sourceRoot "$clip-sheet.png"),[Drawing.Imaging.ImageFormat]::Png)
        $preview=[Drawing.Bitmap]::new(768,192)
        try {
            for($y=0;$y -lt 192;$y++) {for($x=0;$x -lt 768;$x++) {
                $preview.SetPixel($x,$y,$sheet.GetPixel([int][Math]::Floor($x/12.0),[int][Math]::Floor($y/12.0)))
            }}
            $preview.Save((Join-Path $sourceRoot "$clip-preview.png"),[Drawing.Imaging.ImageFormat]::Png)
        } finally {$preview.Dispose()}
    } finally {$master.Dispose(); $sheet.Dispose()}
}
$frameTotal = ($Clips | ForEach-Object { if ($_ -eq 'idle') {6} else {4} } | Measure-Object -Sum).Sum
Write-Output "Exported $frameTotal PNG animation frames, 16x16, binary alpha and world palette."
