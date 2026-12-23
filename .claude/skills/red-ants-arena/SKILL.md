---
name: red-ants-arena
description: Schreibt taktgenaue, produktionsreife LED-Animationen für die Unihockey-Arena der Red Ants: eine HTML-Seite, die ein Bild zu einer Zeit in ein Canvas zeichnet, für die LED-Wand (1024x576) und die LED-Bande (nahtlose Kachel 1152x192). Hält sich strikt an die 5 erlaubten Farben und an den Vertrag mit dem Hallen-Agenten.
---

# Red Ants Arena, LED-Animationen

Du schreibst **eine HTML-Seite je Animation** nach `RedAnts-WebApp/src/RedAnts.Show/wwwroot/animation`. Sie zeichnet ein Bild zu einer Zeit, sie läuft nicht.

Vorher lesen: `clip.js` (der Vertrag und was der Job hergibt), `zeichnen.js` (die Bausteine), `bilder.js` (die geteilten Bilder) und `bilder.js` als Beispiel dafür, wie ein Bild aufgebaut ist.

## 1. Der Vertrag

Der Agent hält die Zeit an und spult jedes Einzelbild einzeln vor. Dieselbe Zeit muss darum immer dasselbe Bild ergeben, unabhängig von der Rechnerleistung. Keine `setTimeout`, keine `requestAnimationFrame`-Schleife, kein `Date.now()` in der Zeichnung.

Eine Seite beschreibt **beide Flächen**, denn die Halle führt sie in einem NDI-Bild zusammen und sie müssen auf demselben Takt schneiden:

```js
hallenClip({
  wort: 'TOOOR!',
  dauer: 5600,
  hoch: 576,
  wand: (ctx, ms, job, W, H) => …,
  bande: (ctx, ms, job, W, H, lage) => …,
});
```

`lage` sagt der Kachel, wo sie auf dem durchgehenden Streifen liegt: `lage.x` ihr Anfang, `lage.lang` die ganze Länge, `lage.luecke` das Fenster des Screens. **Immer durchreichen**, sonst läuft kein Effekt über die Halle und die Bande schneidet ihre Worte am Screen an.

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
* `1024 × 576` mit eingeblendetem Scoreboard, `1024 × 768` im Vollbild. Welche Höhe eine Animation will, sagt sie mit `hoch`; `?hoch=` sticht.
* Safe Zone für Texte, Zahlen, Zeichen, Balken: X `102` bis `922`, Y `63` bis `463`.
* **WIN4 Stratos, gemessen am 22.12.2026:** zeigt alle 576 Zeilen, unverzerrt und unbeschnitten.
* **AXA-Arena, nicht gemessen:** im Code stehen 1280 × 628, woraus der Agent mit `LedWidth / 1024` einen Ausschnitt von 502 Zeilen rechnet. Das ist eine Codezahl, keine Hallenzahl. Die Safe Zone hält deshalb Abstand.
* Hintergründe, Blitze und Wischer über die ganze Fläche, nicht nur über die Safe Zone.
* **Die Wand behält ihre ganze Höhe.** Der Screen steht mitten in der Bandenlinie, aber er gibt dafür keine Zeile ab: die Bande hört links und rechts von ihm auf. Dass die Linie trotzdem durchläuft, machen zwei Dinge, nicht ein reservierter Streifen: beide haben denselben Grund, und die Bande lässt jedes Wort weg, das sonst an der Kante des Screens abbräche (`ganzDa()` in `bilder.js`, gespeist aus `lage.luecke`).

### Bande
* Eine **nahtlose Kachel von 1152 × 192**, keine Hallengrösse. `clip.js` legt sie so oft nebeneinander, wie das Band lang ist, auf die Bandhöhe der Halle skaliert.
* Stratos: 4 × 2304 × 192, Streifen 10240 lang (zwei Elemente links, zwei rechts, dazwischen das 1024 breite Fenster des Screens, auf dem keine Bande steht). AXA: 6 × 960 × 90, ungemessen.
* **Nahtlos ist Pflicht.** Die letzte Kachel wird angeschnitten. Praktisch: zwei Felder zu `576` mit dem Wort je in der Mitte, Trennzeichen auf `0`, `576` und `1152`.
* **Die Bande trägt auch die Sponsoren der Spielerin** (`werbung: true`): jedes zweite Feld ist statt des Wortes eine weisse Platte mit einem Logo, ruhig und ohne Takt, denn Werbung soll lesbar bleiben. Welches Logo in ein Feld kommt, hängt an seiner Stelle auf dem Streifen (`lage.x`), nicht an der Kachel, damit in der Halle A, B, C, A nebeneinander stehen und nicht überall dasselbe.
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
* **Ein Fokus je Bild.** Auf der Wand ein einzelnes starkes Element: Wort, Zahl oder Zeichen. Ticker gehören auf die Bande. Ausnahme ist das Schlussbild, das neun Sekunden steht.
* **Eine Animation mit Spielerin hat genau eine Einleitung.** Ein Einschlag, ein Zeichen oder eine Trillerpfeife, höchstens 800 ms, danach steht das Foto. Wer dreimal schneidet, bevor die Spielerin kommt, lässt die Halle warten. Kader und Starting Six haben gar keine, dort steht die Karte vom ersten Bild an.
* **Kein schwarzer Grund.** Eine Flaeche ist Dunkelrot, Signalrot oder (nur bei den Gegnerinnen) das alte Grau. Schwarz bleibt dem Teil des Hallenbildes vorbehalten, auf dem gar nichts steht.
* **Das Schlussbild mit Spielerin ist geteilt** (`karte()` in `zeichnen.js`): links das Portrait, so gross wie die Spalte es zulässt, darunter der Name auf zwei Zeilen; rechts eine reservierte Spalte mit den Sponsoren, jedes Logo auf einer eigenen weissen Platte mit runden Ecken. Die Spalte behält ihre Breite, auch bei nur einem Logo. Logos stehen nie direkt auf dem Rot.
* **Das Vereinszeichen nur auf Weiss**, nie direkt auf Rot oder Schwarz. `zeichenAufWeiss()` macht das.
* **Keine weichen Schatten, kein Glühen.**
* **Jeder Anlass bekommt sein eigenes Zeichen.** Nicht alles darf gleich aussehen: Stern für Best Player, sechs Punkte für die Startformation, Raster für den Kader, Pfeil für den Assist, Schild für die Parade, Schallwellen für Make some Noise. Die Zeichen stehen in `zeichnen.js` und sind gezeichnet, nicht Bilder.
* **Was den Gegnerinnen gilt, ist die alte graue Tafel** (`gastBild`), nicht das Vereinsbild: Verlauf `#23211F` nach `#171513`, Panel rechts, Titel `#D8D4CD`, Text `#A8A39B`, Name `#F0ECE4`. Ruhig, nur Blenden, keine Schnitte und keine Blitze. Diese Grautöne sind die einzige erlaubte Ausnahme von den fünf Farben, und sie gelten nur dort.
* **Das Schlussbild ohne Spielerin** ist das Zeichen auf einer weissen Platte mit runden Ecken, pulsierend, mit Ringen, die nach aussen laufen (`zeichenBild`).

## 6. Bausteine

Aus `zeichnen.js`: `flaeche`, `blitz` (drei Bilder Weiss), `ruck` (Kameraruck), `wort`, `zeile`, `passend` (setzt kleiner statt abzuschneiden), `einpassen`, `zeichenAufWeiss`, `karte` (die Spielerinnen-Karte), `ticker` (die Bande), `kugel3d` (die gerechnete Hohlkugel aus der Vereinsvorlage: 26 Löcher nach dem goldenen Winkel, je Bild in 3D gedreht und ausgestanzt), dazu `ruhigRaus`, `scharfRein`, `takten`, `wachsen` und `TAKT`. Aus `pfeife.js`: `pfeife` (die gezeichnete Trillerpfeife der Ankündigungen).

Aus `bilder.js` die Bilder, die sich mehrere Animationen teilen, dazu die beiden Paletten `HEIM` und `GAST`:

| Bild | Wofür | Aufbau |
| :--- | :--- | :--- |
| `torBild` | Tor, Tor Heim, Gegentor | Kugel, Wort, Splitter, Schluss |
| `jubelBild` | Assist Heim, Assist Gast, Big Save | Wort, Zeichen, Splitter, Spielerin |
| `listeBild` | Best Player, Starting Six, Kader | ruhiger, ein Schnitt weniger |
| `strafeBild` | Strafe Heim, Strafe Gast | wer bestraft wurde |
| `ansageBild` | Strafe Gast Vollbild, Strafe Heim Vollbild | Trillerpfeife, ohne Spielerin |
| `werbungBild` | Werbung | Portrait und Sponsoren, 8 s ruhig, kein Name, kein Schnitt |
| `rufBild` | Eigentor, Make some Noise | nur das Wort |
| `bandenBild` | die Bandenkachel | Ticker, nahtlos |

## 7. Begriffe und Takte

**Der Name sagt, ob eine Spielerin kommt.** Jeder Titel endet auf «· mit Spielerin» oder «· ohne Spielerin», und die Fassung ohne Spielerin heisst «Vollbild», weil sie die ganze Wand nimmt. **Powerplay gehört zur Strafe des Gegners, Boxplay zur eigenen.** Die beiden sagen, was aus einer Strafe folgt; wer bestraft wurde, zeigen Strafe Gast und Strafe Heim. Gegentor und Tor Gast sind dasselbe, es gibt nur eine Animation dafür.

* **Laut** (`tor`, `tor-heim`, `gegentor`, `assist`, `assist-gast`, `bigsave`, `noise`, `eigentor`): `5600 ms`, harte Schnitte, Weiss-Blitze, Kameraruck, Fokus-Splitter.
* **Vorstellend** (`bp-*`, `six-*`, `kader-*`, `strafe-*`): `5000 ms`, ein Schnitt weniger, die Spielerin steht länger.
* **Ankündigend** (`powerplay`, `boxplay`): `6800 ms`, Trillerpfeife, fünf Bilder, Schluss ist das Zeichen auf Weiss.

## 8. Prüfen, nicht glauben

Eine Animation gilt erst als fertig, wenn **jedes** ihrer Einzelbilder durch dieselbe Kette gelaufen ist wie beim Agenten: laden, auf `window.clip` warten, Zeit setzen **und** `window.clipSeek` rufen, zeichnen. Ein Fehler in einem einzigen Bild macht in der Halle einen schwarzen Clip.

Zwei Fallen, die das schon gefunden hat:

1. **Schrift auf gleichfarbigem Grund.** Ein schwarzes Wort über einer weissen Fläche, die noch wächst, steht so lange schwarz auf schwarz, wie die Fläche schmaler ist als das Wort. Prüfe die Übergänge, nicht nur das Schlussbild.
2. **Negative Zeit.** `requestAnimationFrame` meldet die Zeit des Bildbeginns, und die kann vor einem `performance.now()` von der Zeile davor liegen. Alles, was `%` auf die Zeit anwendet, muss das Vorzeichen vorher nach vorne holen, sonst entstehen negative Radien und Grössen.
