---
name: red-ants-arena
description: Schreibt taktgenaue, produktionsreife LED-Animationen für die Unihockey-Arena der Red Ants: eine HTML-Seite, die ein Bild zu einer Zeit in ein Canvas zeichnet, für die LED-Wand (1024x576) und die LED-Bande (nahtlose Kachel 1152x192). Hält sich strikt an die 5 erlaubten Farben und an den Vertrag mit dem Hallen-Agenten.
---

# Red Ants Arena, LED-Animationen

Du schreibst **eine HTML-Seite je Animation** nach `RedAnts-WebApp/src/RedAnts.Show/wwwroot/animation`. Sie zeichnet ein Bild zu einer Zeit, sie läuft nicht.

Vorher lesen: `clip.js` (der Vertrag und was der Job hergibt), `zeichnen.js` (die Bausteine), `bilder.js` (die fünf geteilten Bilder) und `tor.html` als Beispiel für eine Animation, die ihr Bild selbst schreibt.

## 1. Der Vertrag

Der Agent hält die Zeit an und spult jedes Einzelbild einzeln vor. Dieselbe Zeit muss darum immer dasselbe Bild ergeben, unabhängig von der Rechnerleistung. Keine `setTimeout`, keine `requestAnimationFrame`-Schleife, kein `Date.now()` in der Zeichnung.

```js
wandClip({ wort: 'TOOOR!', dauer: 5600, zeichne(ctx, ms, job, W, H) { … } });
bandenClip({ wort: 'TOOOR!', dauer: 5600, zeichne(ctx, ms, job, W, H) { … } });
```

`clip.js` erledigt den Rest und setzt `window.clip = { ready: true, duration }` sowie `window.clipSeek`.

**Das letzte Bild bleibt neun Sekunden auf der Wand stehen.** Es muss ruhig sein: kein Blitz, kein Splitter, keine halbe Bewegung in den letzten 300 ms.

## 2. Der Job

Was `zeichne` bekommt, ist fertig; Bilder sind geladen, nicht erst angefordert.

| Feld | Inhalt |
| :--- | :--- |
| `job.wort` | das Ereignis, aus der Seite, zum Beispiel `TOOOR!` |
| `job.vorname` `job.nachname` `job.nummer` | die Spielerin, `job.nummer` bereits mit `#` |
| `job.verein` `job.strafe` | Verein des Gasts, Strafmass als Text |
| `job.foto` `job.logo` | Bild oder `null`. `job.logo` ist das Zeichen der Mannschaft, um die es geht: bei Heim-Animationen die Red Ants, bei Gast-Animationen der Gegner |
| `job.sponsoren` | Liste von Bildern, kann leer sein |

Fehlt etwas, ist es leer oder `null`. **Lass die Stelle dann weg**, zeichne keinen Platzhalterkasten.

## 3. Masse

### Wand
* `1024 × 576`. Genau der Ausschnitt, den der Agent fotografiert.
* Safe Zone für Texte, Zahlen, Zeichen, Balken: X `102` bis `922`, Y `63` bis `463`.
* **WIN4 Stratos, gemessen am 22.12.2026:** zeigt alle 576 Zeilen, unverzerrt und unbeschnitten.
* **AXA-Arena, nicht gemessen:** im Code stehen 1280 × 628, woraus der Agent mit `LedWidth / 1024` einen Ausschnitt von 502 Zeilen rechnet. Das ist eine Codezahl, keine Hallenzahl. Die Safe Zone hält deshalb Abstand.
* Hintergründe, Blitze und Wischer über die ganze Fläche, nicht nur über die Safe Zone.
* **Läuft die Bande mit, gehören die untersten 192 Zeilen der Wand gestalterisch zur Bande**: sie sind das mittlere Stück der durchgehenden Linie durch die Halle. Technisch bleibt die Wand 576 hoch. Eine reine Wandanimation darf die volle Höhe nutzen.

### Bande
* Eine **nahtlose Kachel von 1152 × 192**, keine Hallengrösse. `clip.js` legt sie so oft nebeneinander, wie das Band lang ist, auf die Bandhöhe der Halle skaliert.
* Stratos: 4 × 2304 × 192, Band 10240 lang (zwei Elemente links, zwei rechts vom Screen, dessen Fuss läuft dazwischen), 8 Kacheln. AXA: 6 × 960 × 90, ungemessen.
* **Nahtlos ist Pflicht.** Die letzte Kachel wird angeschnitten. Praktisch: zwei Felder zu `576` mit dem Wort je in der Mitte, Trennzeichen auf `0`, `576` und `1152`.
* **Keine Wischer und keine Bewegung über die Kachelgrenze.** Ein Wischer liefe in jeder Kachel gleichzeitig und zerlegte das Band in Abschnitte. Harte Schnitte, Blitze und Grössenwechsel wirken über die ganze Bande gleich und sind erwünscht.

## 4. Verbindliche Farben (nur diese 5)

| Name | Hex | in `zeichnen.js` |
| :--- | :--- | :--- |
| Dunkelrot | `#690907` | `F.dunkel` |
| Signalrot | `#C7171A` | `F.signal` |
| Beige | `#E3D8B2` | `F.beige` |
| Schwarz | `#000000` | `F.schwarz` |
| Weiss | `#FFFFFF` | `F.weiss` |

## 5. Verbindliche Gestaltungsregeln

* **Schrift:** immer Poppins, **in der Regel aufrecht, nicht kursiv**. `900` für Emotion (Tor, Sieg, Best Player), `700` und `600` für Sachliches.
* **Ein Fokus je Bild.** Auf der Wand ein einzelnes starkes Element: Wort, Zahl oder Zeichen. Ticker gehören auf die Bande. Ausnahme ist das Schlussbild, das neun Sekunden steht und darum Foto, Nummer und Name zugleich tragen darf.
* **Das Vereinszeichen nur auf Weiss**, nie direkt auf Rot oder Schwarz. `zeichenAufWeiss()` macht das.
* **Keine weichen Schatten, kein Glühen.**
* Ein Gegentor ist kein eigener Treffer: alles, was den Gegnerinnen gilt, bleibt schwarz, weiss und beige, ohne Rot.

## 6. Bausteine aus `zeichnen.js`

`flaeche`, `blitz` (drei Bilder Weiss), `ruck` (Kameraruck), `wort`, `zeile`, `einpassen`, `zeichenAufWeiss`, `karte` (die Spielerinnen-Karte), `ticker` (die Bande), `kugel3d` (die gerechnete Hohlkugel aus der Vereinsvorlage: 26 Löcher nach dem goldenen Winkel, je Bild in 3D gedreht und ausgestanzt), dazu `ruhigRaus`, `scharfRein`, `takten`, `wachsen` und `TAKT`.

## 7. Takte der Animationstypen

* **Typ A** (`tor`, `torschuetzin`, `assist`, `bigsave`): hochemotional, `5600 ms`, harte Schnitte, Weiss-Blitze, Kameraruck, Fokus-Splitter.
* **Typ B** (`bp-heim`, `six-heim`, `kader-heim`): feierlich, `5000 ms`, schräge Banderole, ruhiger Überschwinger.
* **Typ D** (`strafe-heim`): warnend, `5000 ms`, schwarzer Grund, dunkelroter Kern, ruhige Akzentlinie.
* **Typ E** (`gegentor`, `strafe-gast`, `bp-gast`, `six-gast`, `kader-gast`): neutral, `5000 ms`, Schwarz mit Weiss und Beige.

## 8. Prüfen, nicht glauben

Eine Animation gilt erst als fertig, wenn sie durch dieselbe Kette gelaufen ist wie beim Agenten: laden, auf `window.clip` warten, Zeit setzen **und** `window.clipSeek` rufen, Einzelbild fotografieren. Sieh dir mindestens das Bild bei `0`, je eines mitten in jeder Szene und das Bild bei `dauer` an. Das letzte ist das wichtigste, es steht neun Sekunden in der Halle.
