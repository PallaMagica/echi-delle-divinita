# Original 16 px poses. Each row begins at x=5. The final row is always y=14.
param([string]$OutputRoot = (Join-Path $PSScriptRoot '../../Game/Assets/Art/Characters/Resources/VillagerPng'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$previewRoot = Join-Path $PSScriptRoot '../../ArtSources/Characters/Animations'
[IO.Directory]::CreateDirectory($OutputRoot) | Out-Null
[IO.Directory]::CreateDirectory($previewRoot) | Out-Null
# A hair/leather, B shadow, C skin, D cloth, E trim, F silver, G silver shadow.
# Six resting poses followed by contact, passing, opposite contact and passing.
$poses = [ordered]@{
    toddler = @(
        '.AAA .ACC .CDC .DED ..CC'
        '.AAA .ACC .CDE .DDC ..CC'
        '..AA .ACC .CDDC .DED ..CC'
        '..AA .AAC .CDD .DEC ..CC'
        '.AAA .ACC .CDD .CDC ..CC'
        '.AAA .ACC .CDC .DDD ..CC'
        '.AAA .ACC CDDC .DED .B..C'
        '..AA .ACC .CDD .DEC ..CB'
        '.AAA .ACC .DDCC .DED .C..B'
        '..AA .ACC .DDC .CED ..BC'
    )
    child = @(
        '..AA .AAA .ACC .CDC .DED ..CC'
        '.AAA .AAA .ACC .CDD .DEC ..CC'
        '.AAA .AAC .ACC ..DDC .CED ..CC'
        '..AA .AAC .ACC .CDD .DEC ..CC'
        '..AA .AAA .ACC .CDD .CDC ..CC'
        '..AA .AAA .ACC .CDC .DDD ..CC'
        '..AA .AAA .ACC CDDC .DED .B..C'
        '.AAA .AAA .ACC .CDD .CED ..CB'
        '..AA .AAA .ACC .DDCC .DED .C..B'
        '..AA .AAC .ACC .DDC .DEC ..BC'
    )
    teen = @(
        '..AAA .AAAA .ABCC ..BC .BDD .CDEC ..DD ..CC'
        '..AAA .AAAA .ABCC ..BC .CDDC .BDE ..DD ..CC'
        '.AAAA .AAAC .ABCC ..CC .CDD ..DEC ..DD ..CC'
        '..AAA .AAAC .ABCC ..BC .BDD .CDEC ..DD ..CC'
        '..AAA .AAAA .ABCC ..BC .BDD .CDE ..DDC ..CC'
        '..AAA .AAAA .ABCC ..BC .BDD .CDEB ..DD ..CC'
        '.AAAA .AAAC .ABCC .BDC CDDDB ..ED .B..C .B..C'
        '..AAA .AAAA .ABCC ..BC .CDD ..EDB ..DC ..CC'
        '.AAAA .AAAC .ABCC ..BC .BDDC ..ED .C..B .CC.B'
        '..AAA .AAAA .ABCC ..BC ..DD .BEDC ..CD ..BC'
    )
    elder = @(
        '...FF ..GFFF ..GCC ..BFF .DDDG .CEDCA .DDD.A ..BC.A ..BC.A'
        '..FFF ..GFFF ..GCC ..BFF .DDDG .BEDCA .CDD.A ..BC.A ..BC.A'
        '..FFF ..GFFG ..GCC .DBFF .CDDG ..EDCA .DDD.A ..BC.A ..BC.A'
        '...FF ..GFFF ..GCC ..BFF .CDDG .BEDCA .DDD.A ..BC.A ..BC.A'
        '...FF ..GFFF ..GCC ..BFF .DDDG .BEDCA .CDD.A ..BC.A ..BC.A'
        '...FF ..GFFG ..GCC ..BFF .DDDG .CEDCA .DDD.A ..BC.A ..BC.A'
        '...FF ..GFFF ..GCC ..BFF .DDDG C.ED.CA .DDD..A .B..C.A .B..C.A'
        '..FFF ..GFFF ..GCC ..BFF .DDDG .CEDCA .DDD.A ..CB.A ..CB.A'
        '..FFF ..GFFF ..GCC ..BFF .DDDG .BEDCA .CDD.A .C..BA .CC.BA'
        '...FF ..GFFF ..GCC ..BFF .DDDG .CEDCA .DDD.A ..BC.A ..BC..A'
    )
}
$colors = @{ A='704B39'; B='A08A72'; C='E2BE88'; F='F4E4C2'; G='B4AB97' }
$sheet = [Drawing.Bitmap]::new(1000,800)
$graphics = [Drawing.Graphics]::FromImage($sheet)
try {
    $graphics.Clear([Drawing.ColorTranslator]::FromHtml('#80965D'))
    $row = 0
    foreach ($era in @('', 'era_')) {
        foreach ($stage in $poses.Keys) {
            $colors.D = if ($era) { 'A2522C' } else { '3C654C' }
            $colors.E = if ($stage -eq 'teen') { '704B39' } else { 'DDA34D' }
            for ($i=0; $i -lt 10; $i++) {
                $clip = if ($i -lt 6) { "idle_$i" } else { "walk_$($i-6)" }
                $file = Join-Path $OutputRoot "${era}${stage}_$clip.png"
                $lines = $poses[$stage][$i].Split(' ')
                $image = [Drawing.Bitmap]::new(16,16)
                try {
                    $y = 15 - $lines.Length
                    foreach ($line in $lines) {
                        $x = 5
                        foreach ($key in $line.ToCharArray()) {
                            if ($key -ne '.') {
                                $hex = $colors[[string]$key]
                                if (!$hex -or $x -gt 15) { throw "Invalid pixel at $x,$y" }
                                $color = [Drawing.ColorTranslator]::FromHtml("#$hex")
                                $image.SetPixel($x,$y,$color)
                                $brush = [Drawing.SolidBrush]::new($color)
                                $graphics.FillRectangle($brush, ($i*100+($x-2)*8), ($row*100+($y-4)*8), 8, 8)
                                $brush.Dispose()
                            }
                            $x++
                        }
                        $y++
                    }
                    $image.Save($file,[Drawing.Imaging.ImageFormat]::Png)
                } finally { $image.Dispose() }
            }
            $row++
        }
    }
    $sheet.Save((Join-Path $previewRoot 'villager-ages-preview.png'),[Drawing.Imaging.ImageFormat]::Png)
} finally { $graphics.Dispose(); $sheet.Dispose() }
