# Torjubel: fünf Spielarten zur Auswahl

Fünf Varianten desselben Moments, je als Paar: eine Vorlage für die Wand und eine für die Bande. Alle laufen, alle sind Bild für Bild gerendert, so wie der Agent es tut. Das Konzept dahinter steht in [ANIMATIONEN.md](ANIMATIONEN.md).

## Die Farben kommen aus den Vereinsvorlagen

Nachgemessen an `RA_26-27_WIN4_Screen_1024x576` und `RA_26-27_WIN4_LED-Banden_4608x192`. Es ist ein einziger Verlauf und ein einziges Beige, keine zweite Rotfamilie:

| Marke | Wert | Wo |
|---|---|---|
| `--top` | `#D3595A` | Wand oben |
| `--mid` | `#A02E2F` | Wand Mitte, Zeile 288 |
| `--seam` | `#881F1E` | Wand Zeile 384 = Bandenoberkante |
| `--base` | `#5A0709` | Wand und Bande unten |
| `--beige` | `#E3D8B2` | jede Schrift |
| `--stroke` | `#2A0203` | Kontur um die Schrift, wie in den Vorlagen |

Gemessen am eigenen gerenderten Bild: Wand oben `(210, 88, 89)` gegen Vorlage `(211, 89, 90)`, Mitte `(160, 46, 47)` gegen `(160, 46, 47)`, Naht `(136, 33, 34)` gegen Bandenoberkante `(135, 30, 29)`, Unterkante beide `(90, 7, 9)`.

## Links und rechts hängt dieselbe Bande

Nachgemessen an `RA_26-27_WIN4_LED-Banden_2304x768_Toor_rot.mp4`: rollt man die vier gestapelten Segmente aus, ist die erste Hälfte Pixel für Pixel die zweite (mittlere Abweichung 1,5 von 255, also Kompressionsrauschen). Gestaltet wird deshalb **eine** Bandenseite, 4608 × 192 in Stratos, und sie erscheint links wie rechts gleich.

Daraus folgt eine Regel für jeden Entwurf: etwas, das von der linken Seite durch die Wand zur rechten wandert, kann es nicht geben. Es erschiene zweimal. Was auf der Bande passiert, passiert spiegelbildlich um die Wand herum.

## Was hier Machart heisst

Aus den Vereinsvorlagen kommen die Farben, nicht die Machart. Zweimal ist das schiefgegangen, bevor es stand:

1. Beim ersten Anlauf war die Machart der Vereinsvorlage mitgekommen: ein Wort mittig auf einer Fläche, sonst nichts.
2. Beim zweiten kamen Effekte dazu, unter anderem eine Extrusion hinter der Schrift. Die liest sich als WordArt und nicht als Gestaltung.

Was jetzt gilt, steht als Regelsatz oben in `jubel.js` und in `band.js`:

| Regel | Was sie heisst |
|---|---|
| **Raster** | Alles sitzt auf einem Rand von 56 Pixeln und auf derselben Grundlinie. Nichts steht zufällig. |
| **Hierarchie** | Nie nur ein Wort. Darüber eine Dachzeile, klein, versal, weit gesperrt, dazwischen ein Strich. Erst das macht aus einem Wort ein Bild. |
| **Flächen** | Flach und hart begrenzt über dem Verlauf. Keine Schlagschatten, keine vorgetäuschte Tiefe, kein Leuchten. |
| **Maske** | Schrift kommt hinter einer harten Kante hervor. Sie wird nicht grossgezogen und nicht eingeblendet. |
| **Eine Achse** | Was hereinkommt, kommt aus derselben Richtung. |
| **Halten** | Vierhundert Millisekunden Bewegung, dann anderthalb Sekunden Ruhe. Dauerbewegung ist das Gegenteil von Ruhe im Bild. |

Kein Konfetti, keine Scherben, keine Extrusion, kein Partikel. Zwei Beschleunigungen für alles: `cubic-bezier(.76,0,.24,1)` für harte Wischer, `cubic-bezier(.16,.84,.24,1)` für alles, was hereinkommt und sich setzt.

## Die vier Systeme

| | Wand | Bande | Was es ist |
|---|---|---|---|
| **A Raster** | `tor-raster.html` | `tor-raster-bande.html` | Eine redaktionelle Seite. Flache Platte, Dachzeile, Strich, Schlagzeile linksbündig hinter harter Kante. Zweiter Takt gespiegelt und grösser. Die Bande trägt die Dachzeile, solange die Wand die Schlagzeile trägt, und im zweiten Takt tauschen sie. |
| **B Achse** | `tor-achse.html` | `tor-achse-bande.html` | Eine Richtung, eine Schräge. Ein schräges Band trägt alles herein, die Schlagzeile sitzt darauf, ein dünner Strich läuft voraus. Zweiter Takt in der Gegenschräge. Die Bande führt denselben Winkel fort. |
| **C Rahmen** | `tor-rahmen.html` | `tor-rahmen-bande.html` | Der ruhigste. Vier Striche ziehen einen Rahmen auf, die Zeile steht darin, unten eine Lasche mit der Dachzeile. Zweiter Takt: der Rahmen schliesst sich auf eine Platte. Die Bande führt die beiden waagrechten Striche weiter. |
| **D Puls** | `tor-puls.html` | `tor-puls-bande.html` | Die Marke trägt das Bild. Sie steht gross auf dem Grund und zieht im Takt von 1180 ms an; der Vereinsname läuft als Kette darunter durch und auf beiden Banden weiter. |

Dauer rund 6,6 Sekunden, Wand und Bande schneiden auf denselben Millisekunden.

### Wie das Zeichen steht

Eine helle Scheibe unter der Marke sieht aus wie ein Aufkleber. Der Clip des Partnervereins zeigt, wie es geht: das Zeichen steht **gross und direkt auf dem Grund**, mit einem harten versetzten Schatten, und wächst langsam weiter, statt einmal aufzuploppen. Darunter läuft der Vereinsname als Kette durch.

Nachgeprüft, ob unsere Marke das auf dem tiefen Rot trägt: ja. Sie trägt sich über ihre eigenen weissen Konturen und über den weissen Ball. `logo-redants-white.png` ist dafür unbrauchbar, das ist eine flache Silhouette, in der Ameise und Wortmarke verschwinden.

Das Zeichen kommt aus dem Job (`TEAM.logo`), also aus dem Kader im Backoffice. Liegt dort ein kleines Logo, wird es bei 392 Pixeln Höhe weich.

### Die Dachzeile

Sie stand bei 21 Pixeln und war auf einer Wand, die aus dreissig Metern gelesen wird, zu klein. Sie steht jetzt bei 30 bis 32 Pixeln, und wo sie Präsenz braucht, läuft sie wie beim Vorbild als Kette über die ganze Breite statt einmal in einer Ecke.

## Eine Datei zum Öffnen

Die Vorschau ist **eine** HTML-Datei von rund 0,5 MB, die sich per Doppelklick öffnet. Sie braucht keinen Server und lädt nichts nach: Schriften stecken als data-URI darin, ebenso die gemeinsamen js- und css-Dateien, die zehn Vorlagen und ein Beispieljob mit einem freigestellten Portrait.

Sie zeigt die fünf Spielarten untereinander, jede als Hallenbild, und lässt eine auswählen («Diese nehmen»). Dazu drei Ausschnitte bis zur echten Proportion, «nochmal» je Variante und eine Schleife, die von selbst läuft.

Gebaut wird sie mit

```
python RedAnts-WebApp/docs/animation/vorschau-bauen.py [zieldatei.html]
```

Jede Fläche läuft darin in einem iframe mit `srcdoc`. Die Vorlage wird unverändert übernommen, nur ihre Verweise auf `fonts.css`, `animation.css` und die Skripte werden durch deren Inhalt ersetzt, und statt des Jobs vom Server steht ein fester Job drin. Die Vorlagen bleiben damit die einzige Quelle: was in der Datei läuft, ist genau das, was der Agent rendert.

Weil eine Seite in `srcdoc` keine Adresszeile hat, nimmt `band.js` die Bandenmasse auch als `window.__band = { bw, bh, bn }` entgegen. Das behebt denselben Mangel in der Backoffice-Vorschau, die ebenfalls `srcdoc` benutzt.
