# Native 24x24 transparent sprites with a two-pixel margin and the village palette.
param([string]$Root = (Join-Path $PSScriptRoot '../..'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$colors = 'E2BE88','A08A72','704B39','282536','F0E6D0','5C5A66','A2522C','D78949' |
    ForEach-Object { [Drawing.ColorTranslator]::FromHtml("#$_") }
$poses = [ordered]@{
    mill = @(
        '...44..........4....'
        '...044........40....'
        '....044..22..440....'
        '.....0427662440.....'
        '......02776240......'
        '.....2762772662.....'
        '....276662226662....'
        '...22222230222222...'
        '.....1042232401.....'
        '.....1042044201.....'
        '....440200440241....'
        '...44020440104241...'
        '...40244004414244...'
        '..4020441222101244..'
        '..4.14402333204424..'
        '....104023232001....'
        '...14040232320051...'
        '...50400233320115...'
        '...11511233321551...'
        '...55222533352255...'
    )
    bakery = @(
        '...............51...'
        '..............54....'
        '...............4....'
        '.............2222...'
        '.............1551...'
        '....2222222221012...'
        '...27767767771012...'
        '..277677677667662...'
        '.27767767766766762..'
        '2766766766766766762.'
        '2222222222222222222.'
        '.20000000444400012..'
        '.20444112000044412..'
        '.21042222222100112..'
        '.20021555551200012..'
        '.20115333335120012..'
        '.21553677363552012..'
        '.2153374077335177072'
        '.2222222222222222222'
        '.5511511551155155252'
    )
    coop = @(
        '....................'
        '....................'
        '......22222.........'
        '....220070022.......'
        '...27007007072......'
        '..2700700700772.....'
        '.270070070070772....'
        '27007007007007072...'
        '.222222222222222....'
        '..2011213321102.....'
        '..2101213321012.....'
        '..2222200022222.....'
        '..2..2107012..2.....'
        '.12..2011102..2..12.'
        '.222227000722222222.'
        '.12..2111112...6.12.'
        '.12.6.20002.4.44712.'
        '.12447.121..4444.12.'
        '22222222222222222222'
        '.22.....22......22..'
    )
}
$out = [IO.Directory]::CreateDirectory((Join-Path $Root 'Game/Assets/Art/Resources/Buildings')).FullName
$preview = [IO.Directory]::CreateDirectory((Join-Path $Root 'ArtSources/Housing')).FullName
$sheet = [Drawing.Bitmap]::new(864,288)
$g = [Drawing.Graphics]::FromImage($sheet)
$g.Clear([Drawing.ColorTranslator]::FromHtml('#8A9B63'))
$offset = 0
foreach ($key in $poses.Keys) {
    $sprite = [Drawing.Bitmap]::new(24,24)
    $y = 2
    foreach ($row in $poses[$key]) {
        if ($row.Length -ne 20) { throw "$key row $y has $($row.Length) pixels" }
        for ($i=0; $i -lt 20; $i++) {
            if ($row[$i] -eq '.') { continue }
            $color = $colors[[int]::Parse($row[$i])]
            $sprite.SetPixel(($i+2),$y,$color)
            $brush = [Drawing.SolidBrush]::new($color)
            $g.FillRectangle($brush, ($offset+($i+2)*12), ($y*12), 12, 12)
            $brush.Dispose()
        }
        $y++
    }
    $sprite.Save((Join-Path $out "$key.png"),[Drawing.Imaging.ImageFormat]::Png)
    $sprite.Dispose()
    $offset += 288
}
$sheet.Save((Join-Path $preview 'grain-workshops.png'),[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose()
$sheet.Dispose()
