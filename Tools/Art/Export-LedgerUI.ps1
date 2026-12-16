# Hand-pixelled quadrants from ArtSources/UI/ledger_ai.png. Mirror them around
# the flat center so IMGUI can stretch the inner 2x2 without stretching corners.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$target = Join-Path $PSScriptRoot '../../Game/Assets/Art/Resources/VillageUI'
[System.IO.Directory]::CreateDirectory($target) | Out-Null
$ink = @{}
@{ D='282536'; S='414052'; B='665656'; C='A08A72'; G='E2BE88' }.GetEnumerator() | ForEach-Object {
    $ink[$_.Key] = [System.Drawing.ColorTranslator]::FromHtml('#' + $_.Value)
}

function Write-LedgerSprite([string]$name, [string[]]$rows, [switch]$invert) {
    $bitmap = [System.Drawing.Bitmap]::new(16, 16)
    try {
        for ($y=0; $y -lt 16; $y++) {
            for ($x=0; $x -lt 16; $x++) {
                $u = [Math]::Min($x,15-$x)
                $v = [Math]::Min($y,15-$y)
                $symbol = [string]$rows[$v][$u]
                if ($symbol -eq '.') { continue }
                if ($symbol -eq '+') {
                    $lit = if ($v -le $u) { $y -lt 8 } else { $x -lt 8 }
                    $symbol = if ($lit -xor $invert.IsPresent) { 'G' } else { 'B' }
                }
                $bitmap.SetPixel($x,$y,$ink[$symbol])
            }
        }
        $bitmap.Save((Join-Path $target "$name.png"),[System.Drawing.Imaging.ImageFormat]::Png)
    } finally { $bitmap.Dispose() }
}

Write-LedgerSprite panel @(
    '.CCCCDDD',
    'CGGCDSSS',
    'CGCDSDDD',
    'CCDSCCCD',
    'CDSDCDCD',
    'DSDCCDDD',
    'DSDDDDDD',
    'DSDDDDDD'
)
Write-LedgerSprite card @(
    '..BBBBBB',
    '.BDDDDDD',
    'BDBBSSSS',
    'BDBSSSSS',
    'BDSSSSSS',
    'BDSSSSSS',
    'BDSSSSSS',
    'BDSSSSSS'
)
Write-LedgerSprite quiet @(
    '..SSSSSS',
    '.SBDDDDD',
    'SBDDDDDD',
    'SDDDDDDD',
    'SDDDDDDD',
    'SDDDDDDD',
    'SDDDDDDD',
    'SDDDDDDD'
)
Write-LedgerSprite button @(
    '..CCCCCC',
    '.CBDDDDD',
    'CBDSSSSS',
    'CDSSSSSS',
    'CDSSSSSS',
    'CDSSSSSS',
    'CDSSSSSS',
    'CDSSSSSS'
)
$edge = @(
    '..++++++',
    '.+G+++++',
    '+G+SSSSS',
    '++SSSSSS',
    '++SSSSSS',
    '++SSSSSS',
    '++SSSSSS',
    '++SSSSSS'
)
Write-LedgerSprite hover $edge
Write-LedgerSprite pressed ($edge -replace 'S','D') -invert
