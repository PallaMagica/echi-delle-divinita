# Re-export building concepts. Use -OutputRoot for a separate verification tree.
param([string]$OutputRoot = (Join-Path $PSScriptRoot '../..'))

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$sourceDir = Join-Path $PSScriptRoot '../../ArtSources/Housing'
$previewDir = [IO.Directory]::CreateDirectory((Join-Path $OutputRoot 'ArtSources/Housing')).FullName
$runtimeDir = [IO.Directory]::CreateDirectory((Join-Path $OutputRoot 'Game/Assets/Art/Resources/Buildings')).FullName

# Each source swatch maps to the same index in the project palette.
$concept = 'E2BE88','A08A72','704B39','282536','DCD1AC','646675','B75C46' | ForEach-Object {
    [Drawing.ColorTranslator]::FromHtml("#$_")
}
$palette = 'E2BE88','A08A72','704B39','282536','F0E6D0','5C5A66','A2522C' | ForEach-Object {
    [Drawing.ColorTranslator]::FromHtml("#$_")
}

function Set-BuildingPixels([int]$Left, [int]$Top, [string[]]$Rows) {
    foreach ($row in $Rows) {
        for ($dx = 0; $dx -lt $row.Length; $dx++) {
            $index = [int]::Parse($row[$dx])
            $sprite.SetPixel($Left + $dx, $Top, $palette[$index])
        }
        $Top++
    }
}

# Hand-aligned source regions, in pixels (left, top, width, height).
$boxes = [ordered]@{
    granary       = 100,152,1076,1056
    research_hall = 103,155,1048,1048
    stone_house   = 100,149,1054,1028
    stone_house_early = 103,105,1048,1045
    research_hall_early = 38,155,1178,1027
}
foreach ($name in $boxes.Keys) {
    $left, $top, $width, $height = $boxes[$name]
    $source = [Drawing.Bitmap]::new((Join-Path $sourceDir "${name}_ai.png"))
    $sprite = [Drawing.Bitmap]::new(24, 24)
    $preview = [Drawing.Bitmap]::new(384, 384)
    try {
        # Sample cell centers with no interpolation. Keep two clear pixels on each side.
        for ($y = 0; $y -lt 20; $y++) {
            $sy = [int]($top + ($y + 0.5) * $height / 20)
            for ($x = 0; $x -lt 20; $x++) {
                $sx = [int]($left + ($x + 0.5) * $width / 20)
                $c = $source.GetPixel($sx, $sy)
                if ($c.A -lt 128) { continue }
                $index = 0..($concept.Count - 1) | Sort-Object {
                    $p = $concept[$_]
                    [Math]::Pow($p.R - $c.R, 2) + [Math]::Pow($p.G - $c.G, 2) + [Math]::Pow($p.B - $c.B, 2)
                } | Select-Object -First 1
                $sprite.SetPixel($x + 2, $y + 2, $palette[$index])
            }
        }

        # Native-grid corrections documented in ArtSources/Housing/buildings-prompts.txt.
        switch ($name) {
            stone_house_early {
                # Raise the chimney one pixel and separate its cap from the thatch.
                Set-BuildingPixels 16 2 '555','141','144'
            }
            research_hall_early {
                # Keep a notched open book and a timber lintel readable at native size.
                Set-BuildingPixels 10 11 '0000','0000'
                Set-BuildingPixels 8 13 '24422442','44411444','44411444','00044000'
                Set-BuildingPixels 8 17 '22222222'
                Set-BuildingPixels 9 18 '000000'
                Set-BuildingPixels 9 19 '143341','143341','143341'
                Set-BuildingPixels 5 19 '441','144','411'
                Set-BuildingPixels 16 19 '144','441','114'
            }
            granary {
                # Wheat on timber, eave and window alignment.
                Set-BuildingPixels 8 8 (@('2222222') * 8)
                Set-BuildingPixels 9 9 '22022','02020','20002','02020','20002','22022','22022'
                Set-BuildingPixels 14 17 '20'
                Set-BuildingPixels 7 19 '44'
            }
            research_hall {
                # Open manuscript with a recessed spine, binding and paired pillars.
                Set-BuildingPixels 6 11 (@('22222222222') * 7)
                Set-BuildingPixels 7 12 '444222444','444414444','444414444','444414444','000444000'
                Set-BuildingPixels 10 17 '000'
                Set-BuildingPixels 7 19 '00','00'
                Set-BuildingPixels 15 19 '00','00'
            }
            stone_house {
                # Gable post and crossbeam.
                Set-BuildingPixels 11 7 (@('22') * 8)
                Set-BuildingPixels 5 14 '22222222222222'
            }
        }
        for ($y = 0; $y -lt 384; $y++) {
            for ($x = 0; $x -lt 384; $x++) {
                $preview.SetPixel($x, $y, $sprite.GetPixel(($x -shr 4), ($y -shr 4)))
            }
        }
        $preview.Save((Join-Path $previewDir "${name}_preview.png"), [Drawing.Imaging.ImageFormat]::Png)
        $sprite.Save((Join-Path $runtimeDir "$name.png"), [Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $source.Dispose()
        $sprite.Dispose()
        $preview.Dispose()
    }
}
