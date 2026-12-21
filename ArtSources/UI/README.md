# Registri del villaggio

L'interfaccia corrente usa le [cornici dipinte e la tipografia Alegreya](BrushTypography20261221/README.md).
I PNG a 16 × 16 descritti sotto documentano il precedente set di registri.

Il concept originale generato con image_gen è in [ledger_ai.png](ledger_ai.png).
Il [prompt](prompt.txt) indica la griglia prevista per la bozza. Le placche,
la greca e i rilievi sono stati ridisegnati a mano sulla griglia finale in
[Export-LedgerUI.ps1](../../Tools/Art/Export-LedgerUI.ps1).
Eseguire lo script PowerShell per rigenerare i PNG in
`Game/Assets/Art/Resources/VillageUI`.

Tutti gli sprite hanno canvas e ingombro di 16×16 px, pivot centrale, alpha
binaria e al massimo quattro colori opachi. I margini di 7 px proteggono
gli angoli e il centro 2×2 si estende alle dimensioni del controllo IMGUI.

| File | Funzione | Colori HEX |
|---|---|---|
| panel.png | Copertina del registro e finestre | 282536, 414052, A08A72, E2BE88 |
| card.png | Sezione interna | 282536, 414052, 665656 |
| button.png | Comando principale | 282536, 414052, 665656, A08A72 |
| quiet.png | Comando secondario | 282536, 414052, 665656 |
| hover.png | Puntatore o focus | 414052, 665656, E2BE88 |
| pressed.png | Pressione | 282536, 665656, E2BE88 |
