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

## Was den Clip des Partnervereins trägt

Beim zweiten, genaueren Durchsehen (Bildausschnitt nur die Wand, sechs Bilder je Sekunde) sind vier Dinge aufgefallen, die vorher fehlten. Sie und nicht die Farbe sind der Unterschied:

1. **Die Schrift ist riesig und angeschnitten.** Sie steht nicht mit Luft in der Mitte, sondern läuft links und rechts aus dem Bild. Lesbar wird sie, weil sie wandert. Bei HCR ist die Versalhöhe gut 60 Prozent der Wandhöhe, das Wort breiter als die Wand.
2. **Sie hat Tiefe.** Hinter jedem Buchstaben liegt eine Extrusion nach rechts unten, am Schluss eine harte Kante. Dazu ein versetzter Umriss als Geist.
3. **Sie zerspringt.** Diagonale Scherben schieben sich gegeneinander und wieder zusammen. Das ist der eine Effekt, der den Clip ausmacht, und er kostet nichts ausser `clip-path`.
4. **Es wird geschnitten, nicht geblendet,** ungefähr jede Sekunde: Wort, Kachelmuster, Streifen, Vereinszeichen, Wort.

Alles vier steckt jetzt in `jubel.js` als Bausteine (`riese`, `splitter`, `muster`, `schraeg`, `marke`, `szene`) und in `band.js` als deren Gegenstück auf 192 Zeilen.

## Die vier Spielarten

| | Wand | Bande | Was sie macht |
|---|---|---|---|
| **1 Splitter** | `tor-splitter.html` | `tor-splitter-bande.html` | Ein Bild, ein Effekt: das Wort steht riesig und zerspringt dreimal, jedes Mal weiter und aus der anderen Schräge. |
| **2 Schnitt** | `tor-schnitt.html` | `tor-schnitt-bande.html` | Der Takt des Vorbilds. Alle gut eine Sekunde ein anderes Bild, die Streifen wischen über den Schnitt. |
| **3 Durchzug** | `tor-durchzug.html` | `tor-durchzug-bande.html` | Bewegung statt Schnitt: das Wort fährt dreimal quer durch, jedes Mal grösser und schneller, der letzte bleibt stehen und zerspringt zweimal. |
| **4 Muster** | `tor-muster.html` | `tor-muster-bande.html` | Viele kleine statt eines grossen. Das Wort kachelt das Bild, zweimal fährt ein Riese auf eigener Fläche darüber hinweg. |

Wand und Bande schneiden auf denselben Millisekunden. Dauer zwischen 6,9 und 7,7 Sekunden; die Wand hält ihr Endbild bis zur neunten Sekunde.

## Eine Datei zum Öffnen

Die Vorschau ist **eine** HTML-Datei von rund 0,5 MB, die sich per Doppelklick öffnet. Sie braucht keinen Server und lädt nichts nach: Schriften stecken als data-URI darin, ebenso die gemeinsamen js- und css-Dateien, die zehn Vorlagen und ein Beispieljob mit einem freigestellten Portrait.

Sie zeigt die fünf Spielarten untereinander, jede als Hallenbild, und lässt eine auswählen («Diese nehmen»). Dazu drei Ausschnitte bis zur echten Proportion, «nochmal» je Variante und eine Schleife, die von selbst läuft.

Gebaut wird sie mit

```
python RedAnts-WebApp/docs/animation/vorschau-bauen.py [zieldatei.html]
```

Jede Fläche läuft darin in einem iframe mit `srcdoc`. Die Vorlage wird unverändert übernommen, nur ihre Verweise auf `fonts.css`, `animation.css` und die Skripte werden durch deren Inhalt ersetzt, und statt des Jobs vom Server steht ein fester Job drin. Die Vorlagen bleiben damit die einzige Quelle: was in der Datei läuft, ist genau das, was der Agent rendert.

Weil eine Seite in `srcdoc` keine Adresszeile hat, nimmt `band.js` die Bandenmasse auch als `window.__band = { bw, bh, bn }` entgegen. Das behebt denselben Mangel in der Backoffice-Vorschau, die ebenfalls `srcdoc` benutzt.
