# Bordi dipinti e carattere dei registri

Il riferimento resta il [mockup approvato](../LayoutProposal20261220/layout-concept.png).
Questo aggiornamento conserva la disposizione e cambia il tratto delle cornici
e il carattere dei testi.

Le cornici sono generate da `VillageUIBrush.cs`: percorso leggermente ondulato,
spessore variabile, pigmento irregolare e una seconda traccia leggera del pennello.
Gli angoli arrotondati restano protetti dalla suddivisione in nove parti.
I divisori usano lo stesso tratto. Texture memorizzate in cache e rumore stabile:
il disegno non cambia a ogni frame e non usa il generatore casuale del gioco.

## Font

Scelto **Alegreya**, di Juan Pablo del Peral / Huerta Tipográfica, per il tratto
calligrafico dei registri e la leggibilità dei testi. Regular per corpo e comandi,
SemiBold per titoli. Valutato anche Cinzel: il riferimento alle iscrizioni classiche
è coerente con l'ambientazione, ma per questa interfaccia si preferisce un carattere
più adatto a testi continui e nomi degli abitanti.

Font originale versione 2.009, con licenza SIL Open Font License 1.1:

- [Progetto degli autori](https://github.com/huertatipografica/Alegreya).
- [Distribuzione Google Fonts](https://github.com/google/fonts/tree/main/ofl/alegreya).
- [Licenza originale](https://github.com/google/fonts/blob/main/ofl/alegreya/OFL.txt),
  inclusa anche accanto ai font distribuiti nel gioco.
- [Cinzel, alternativa valutata](https://github.com/google/fonts/tree/main/ofl/cinzel).

I file nel progetto sono istanze statiche dei pesi 400 e 600 del file variabile
ufficiale. La derivazione si chiama internamente **Echi Alegreya**: conserva
i caratteri originali e aggiunge sei simboli UI geometrici originali (menu,
pausa, frecce della guida, altri dettagli e cronaca). Gli accenti italiani,
le cifre e i simboli usati nei registri sono verificati nei due font. I file
sono incorporati nelle risorse Unity e non richiedono l'installazione di font.

Riproduzione con Python e `fonttools` (usato 4.69.1):

```powershell
python Tools/Art/Build-UIFont.py <Alegreya-Variable.ttf> Game/Assets/Art/Resources/VillageUI/Fonts
```

Il file di ingresso è `Alegreya[wght].ttf` dalla distribuzione Google Fonts.
Il file di licenza deve accompagnare anche le istanze generate.

## Verifica in Unity

- [Schermata reale 1672 × 900](desktop-1672x900.png).
- [Schermata reale 1280 × 720](desktop-1280x720.png).

Compilazione Unity 6000.3.28f1 e fixture `VillageUILayoutValidation.RunCapture`
eseguite su copia isolata, con esito `UI_CAPTURE_PASS`. Verificate anche le viste
a 800 × 600, inclusi scheda, guida e tracciamento del campo; nessun errore gameplay
registrato. Sono passati anche i controlli esistenti di tutorial, messaggi e sviluppo.
Il controllo dei caratteri nei due file font include gli accenti italiani e tutti
i simboli utilizzati dai controlli principali.
Il revisionatore ha approvato il confronto visivo con il mockup: tratto dipinto
percepibile, carattere leggibile e nessun taglio o sovrapposizione nelle viste controllate.
