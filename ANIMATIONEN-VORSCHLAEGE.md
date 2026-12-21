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

## Die fünf Spielarten

| | Wand | Bande | Was sie macht |
|---|---|---|---|
| **1 Welle** | `tor-welle.html` | `tor-welle-bande.html` | Die Fläche flutet schräg herein, das Wort setzt sich von links, der Fuss glüht dreimal nach. Die ruhigste. |
| **2 Stampf** | `tor-stampf.html` | `tor-stampf-bande.html` | Jeder Buchstabe fällt einzeln von oben ein, jeder mit einem Kameraruck, der letzte am härtesten. Danach wippt das Wort im Takt, dazu drei Fahnenläufe. Die lauteste. |
| **3 Puls** | `tor-puls.html` | `tor-puls-bande.html` | Kein Schnitt, nur Takt: alle 1150 ms ein heller Schub von unten, das Wort zieht zweimal an wie ein Herzschlag. Wand und Bande schlagen auf denselben Takt. |
| **4 Aufriss** | `tor-aufriss.html` | `tor-aufriss-bande.html` | Der Grund ist tief, und das helle Rot reisst in drei Wellen von unten herauf und trägt das Wort mit sich. Danach atmet das Bild. |
| **5 Kachel** | `tor-kachel.html` | `tor-kachel-bande.html` | Das Wort füllt die Fläche als laufendes Muster, Streifen wischen durch, dann schlägt das grosse Wort darüber ein. Die Idee aus dem Clip des Partnervereins, in unseren Farben. |

Dauer zwischen 6,4 und 7,7 Sekunden. Die Wand hält ihr Endbild bis zur neunten Sekunde, der Clip plus eine Sekunde Standbild muss darunter bleiben.

## Anschauen

Alle zehn liegen in `RedAnts-WebApp/src/RedAnts.Show/wwwroot/animation` und sind damit dort, wo der Agent sie holt und das Backoffice sie zeigt.

Zum Vergleichen gibt es zwei Seiten im Prüfstand:

- **Hallenbild**: Bande links, Wand, Bande rechts, Unterkanten auf gleicher Höhe. Drei Ausschnitte (eng, mittel, ganze Halle) und eine Schaltfläche, die alle fünf noch einmal startet. Es läuft von selbst in der Schleife, man muss nichts vergrössern.
- **Übersicht**: jede einzelne Vorlage als spielende Kachel, Wand in 16:9 und Bande in 3:1.

Die Bandenvorschau rollt die Seite ab: band.js gestaltet immer eine Seite, also die Hälfte aller Segmente, und zwei Segmente zu je 4608 ergeben genau einen Streifen von 4608 Länge.

## Was noch zu entscheiden ist

1. **Welche der fünf.** Danach fliegen die anderen vier raus, damit die Liste im Backoffice nicht zuwächst.
2. **Die Schriftlage.** Die Vereinsvorlagen setzen «Tooor!» aufrecht und gemischt, die bisherige Engine kursiv und in Versalien. Die fünf Varianten folgen den Vorlagen, also aufrecht. Die bestehenden Clips (`tor.html`, `assist.html`, …) stehen noch auf kursiv und Versalien.
3. **Mit oder ohne Spielerin.** Die fünf hier sind alle ohne: sie laufen im Moment des Treffers, bevor jemand weiss, wer getroffen hat, und werden einmal pro Halle gerendert statt einmal pro Spielerin. Der Clip mit der Spielerin ist weiterhin `tor.html` und kommt danach.

## Eine Datei zum Öffnen

Die Vorschau ist **eine** HTML-Datei von rund 0,5 MB, die sich per Doppelklick öffnet. Sie braucht keinen Server und lädt nichts nach: Schriften stecken als data-URI darin, ebenso die gemeinsamen js- und css-Dateien, die zehn Vorlagen und ein Beispieljob mit einem freigestellten Portrait.

Sie zeigt die fünf Spielarten untereinander, jede als Hallenbild, und lässt eine auswählen («Diese nehmen»). Dazu drei Ausschnitte bis zur echten Proportion, «nochmal» je Variante und eine Schleife, die von selbst läuft.

Gebaut wird sie mit

```
python RedAnts-WebApp/docs/animation/vorschau-bauen.py [zieldatei.html]
```

Jede Fläche läuft darin in einem iframe mit `srcdoc`. Die Vorlage wird unverändert übernommen, nur ihre Verweise auf `fonts.css`, `animation.css` und die Skripte werden durch deren Inhalt ersetzt, und statt des Jobs vom Server steht ein fester Job drin. Die Vorlagen bleiben damit die einzige Quelle: was in der Datei läuft, ist genau das, was der Agent rendert.

Weil eine Seite in `srcdoc` keine Adresszeile hat, nimmt `band.js` die Bandenmasse auch als `window.__band = { bw, bh, bn }` entgegen. Das behebt denselben Mangel in der Backoffice-Vorschau, die ebenfalls `srcdoc` benutzt.
