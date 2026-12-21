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

Aus den Vereinsvorlagen kommen die Farben, nicht die Machart. Bis das stand, ist es dreimal in die falsche Richtung gegangen, und jede Richtung war aus demselben Grund falsch:

1. **Zu nah an der Vereinsvorlage**: ein Wort mittig auf einer Fläche, sonst nichts.
2. **Effekte statt Gestaltung**: eine Extrusion hinter der Schrift, Scherben, Konfetti. Das liest sich als WordArt.
3. **Wischer und Einschübe**: Platten, die hereinwischen, Bänder, die hereinfahren, Schrift, die sich hereinschiebt. Das sind Folienübergänge, und so wirken sie auch.

Was eine Halle trägt, ist keine Gestaltung im Sitzen, sondern **Takt**. Der Regelsatz steht oben in `jubel.js` und `band.js`:

| Regel | Was sie heisst |
|---|---|
| **Kein Einlaufen** | Nichts schiebt sich herein, nichts wischt, nichts gleitet. Ein Bild ist da oder es ist nicht da. |
| **Schlag** | Was erscheint, schlägt ein: von 1.14 auf 1.00 in 170 ms, hart heraus. Das ist der Unterschied zwischen einem Treffer und einem Bummler. |
| **Puls** | Und es bleibt nicht stehen. Auf jedem Takt zieht es wieder an. |
| **Blitz** | Auf jedem Schnitt ein weisser Blitz über zwei Einzelbilder. Er macht aus einem Wechsel einen Knall. |
| **Eine Sache** | Pro Bild steht eine Sache: das Wort oder das Zeichen. Eine Vereinszeile dazu wird auf dieser Fläche zu klein und nimmt dem Wort die Wucht. |

Der Takt ist **460 ms**. Jeder Schnitt und jeder Puls sitzt darauf, auf der Wand wie auf der Bande. Alle Clips sind deshalb exakt 7,09 Sekunden lang, also sechzehn Takte.

Das Vereinszeichen steht auf **Weiss**, nie auf dem Rot. Es ist für Weiss gezeichnet, und auf dem tiefen Rot kämpft es gegen den Grund. Weil Wand und beide Banden gleichzeitig umschlagen, wird in diesem Moment die ganze Halle weiss.

## Die drei Spielarten

| | Wand | Bande | Takt |
|---|---|---|---|
| **1 Schlag** | `tor-schlag.html` | `tor-schlag-bande.html` | Alle vier Takte ein Schnitt: Wort, Zeichen, Wort, Zeichen. Der Grundtakt. |
| **2 Stakkato** | `tor-stakkato.html` | `tor-stakkato-bande.html` | Alle zwei Takte ein Schnitt, acht Bilder. Das Wort wechselt dabei seine Grösse. Das schnellste. |
| **3 Negativ** | `tor-negativ.html` | `tor-negativ-bande.html` | Auf jedem einzelnen Takt kippt das ganze Bild: beige auf Rot, dunkel auf Weiss. Zwölf Umschläge, dann das Zeichen. |

## Eine Datei zum Öffnen

Die Vorschau ist **eine** HTML-Datei von rund 0,5 MB, die sich per Doppelklick öffnet. Sie braucht keinen Server und lädt nichts nach: Schriften stecken als data-URI darin, ebenso die gemeinsamen js- und css-Dateien, die zehn Vorlagen und ein Beispieljob mit einem freigestellten Portrait.

Sie zeigt die fünf Spielarten untereinander, jede als Hallenbild, und lässt eine auswählen («Diese nehmen»). Dazu drei Ausschnitte bis zur echten Proportion, «nochmal» je Variante und eine Schleife, die von selbst läuft.

Gebaut wird sie mit

```
python RedAnts-WebApp/docs/animation/vorschau-bauen.py [zieldatei.html]
```

Jede Fläche läuft darin in einem iframe mit `srcdoc`. Die Vorlage wird unverändert übernommen, nur ihre Verweise auf `fonts.css`, `animation.css` und die Skripte werden durch deren Inhalt ersetzt, und statt des Jobs vom Server steht ein fester Job drin. Die Vorlagen bleiben damit die einzige Quelle: was in der Datei läuft, ist genau das, was der Agent rendert.

Weil eine Seite in `srcdoc` keine Adresszeile hat, nimmt `band.js` die Bandenmasse auch als `window.__band = { bw, bh, bn }` entgegen. Das behebt denselben Mangel in der Backoffice-Vorschau, die ebenfalls `srcdoc` benutzt.
