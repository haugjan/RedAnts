# Vorschläge zur Auswahl

Zehn gebaute Vorlagen, keine Skizzen: jede läuft, jede ist Bild für Bild gerendert, so wie der Agent es tut. Zu entscheiden ist in drei Teilen. Das Konzept dahinter steht in [ANIMATIONEN.md](ANIMATIONEN.md).

Alle stehen auf dem neuen Grund: tiefes Bordeaux mit beiger Schrift, weil das auf der LED weiter trägt als eine helle Fläche mit dunkler Schrift.

Alle Vorlagen liegen als HTML in `RedAnts-WebApp/src/RedAnts.Show/wwwroot/animation`, also dort, wo der Agent sie holt und wo die Backoffice-Seite «Animationen» sie zeigt. Es sind echte Vorlagen, keine Entwürfe daneben: jede erfüllt den Vertrag mit dem Agenten (`window.clip = { ready: true, duration }`, jede Bewegung über die Web-Animations-API) und lässt sich auf eine Taste legen oder im Backoffice von Hand ändern.

| Datei | Vorschlag |
|---|---|
| `tor.html` | A · Puls |
| `tor-uebergabe.html` | B · Bande übernimmt |
| `tor-kinetik.html` | C · Kinetik |
| `tor-licht.html` | D · Licht |
| `tor-sofort-umschlaege.html` | S1 · Umschläge |
| `tor-sofort-welle.html` | S2 · Dreifache Welle |
| `tor-sofort-herzschlag.html` | S3 · Herzschlag |
| `tor-bande-wort.html` | B1 · Laufendes Wort |
| `tor-bande-umschlag.html` | B2 · Umschlag |
| `tor-bande-streifen.html` | B3 · Streifen und Wort |

Dazu drei gemeinsame Dateien: `band.js` und `band.css` (die Bandenbühne) und `kinetik.js` (die Umschläge für die Wand).

Was ausgewählt ist, bleibt. Der Rest wird gelöscht, damit die Liste im Backoffice nicht zuwächst.

## Zum Anschauen

Die Vorlagen sind HTML und spielen im Browser. Der Prüfstand im Scratchpad serviert den Ordner samt Beispieljob:

```
node harness/serve.js <pfad-zu>/wwwroot/animation <pfad-zu>/assets 8787
```

Danach zeigt **`http://localhost:8787/`** alle Vorlagen als Kacheln, Wand in 16:9 und Bande in 3:1, jede spielend. Ein Klick öffnet eine einzeln und gross.

Im Backoffice gehen sie denselben Weg wie bisher: «Show» → «Animationen», Vorschau je Clip, Bearbeiten im Textfeld, Zurücksetzen auf den Standard.

Eine Banden-Vorlage trägt `<meta name="surface" content="bande">`. Daran erkennt die Cloud, dass sie nicht auf die Wand gehört, und bietet sie nicht mehr als Medium für die Wand an. Eine Wandvorlage sagt mit `<meta name="band" content="tor-bande-wort">`, welche Bandenvorlage zu ihr gehört.

---

## Teil 1: Die Wand, wenn die Spielerin bekannt ist

### A · Puls

Die heutige Komposition, durchgehend in Bewegung gebracht. Die Banderole bleibt, wo sie ist.

```
0,0  rote Vorwelle, TOOOR! stampft Buchstabe für Buchstabe
1,1  die Fläche fällt in die Banderole zusammen
1,3  Spielerin, Nummer, Name, Sponsoren
2,4  Jubel, danach dreimal wiederholt
2,5  Streifenlauf, Wiederholung bei 4,6
1,2  Herzschlag von unten, vier Schläge
2,9  und 4,3  zweiter und dritter Konfettischub
7,4  Ende
```

**Dafür:** Das kleinste Risiko. Nichts verschiebt sich, es wird nur lebendig.
**Dagegen:** Banderole und Bande sagen gleichzeitig dasselbe. Die rechte Bildhälfte bleibt dünn.

### B · Bande übernimmt

Die Banderole trägt das Wort nur noch für den Einstieg und fährt dann nach links hinaus, zur Bande. Was frei wird, bekommt die Spielerin: der Name rückt gross nach oben, die Nummer wächst auf 400 Pixel, die Sponsoren rücken nach.

```
0,0  wie A
1,1  die Fläche fällt in die Banderole zusammen
1,3  Spielerin
2,1  die Banderole fährt nach links hinaus
2,4  das Namensschild wischt oben links auf, gross
2,7  Sponsoren
2,9  Jubel, danach dreimal wiederholt
7,5  Ende
```

**Dafür:** Genau die Aufteilung, um die es geht. Die beiden Flächen sagen zwei Dinge statt zweimal dasselbe, und die Spielerin bekommt die ganze Wand.
**Dagegen:** Hängt daran, dass die Bande läuft. Fällt sie aus, fehlt das Ereigniswort nach 2,7 Sekunden ganz.

### C · Kinetik

Die Grammatik aus dem HCR-Clip, in unseren Farben: Umschläge, ein Wort, das quer durchfährt, ein Kachelmuster aus demselben Wort. Erst danach kommt die Spielerin.

```
0,0  Bordeaux füllt schräg, TOOOR! TOOOR! fährt quer durch
1,0  Streifen wischen auf Beige um
1,1  Kachelmuster TOOOR! in fünf Reihen, auseinanderlaufend
2,0  Umschlag auf Rot, TOOOR! schlägt mittig ein
2,5  die Kinetik räumt ab, die Spielerin steht dahinter bereit
3,0  Name, Sponsoren
7,8  Ende
```

**Dafür:** Am nächsten am Vorbild. Die ersten zweieinhalb Sekunden sind eine Show.
**Dagegen:** Die Spielerin steht 2,5 Sekunden kürzer im Bild. Für den zweiten Schritt, bei dem es um sie geht, ist das verkehrt herum: diese Energie gehört in «Tor sofort».

### D · Licht

Keine zusätzliche Schrift. Zwei Scheinwerfer streichen durchs Bild, die Ränder gehen leicht zu, der Fuss wird tiefer, der Puls schlägt öfter.

**Dafür:** Ruhig und hochwertig. Funktioniert auch bei Assist, Best Player und Starting Six, wo lautes Konfetti nicht passt.
**Dagegen:** Als Torjubel zu leise. Taugt eher als Grundton für die ruhigen Clips.

---

## Teil 2: Tor sofort, ohne Spielerin

Der Clip im Moment des Treffers, bevor jemand weiss, wer getroffen hat. Keine Daten, nichts, was fehlen kann, einmal pro Halle gerendert und damit immer da.

### S1 · Umschläge

Vier Flächen schlagen nacheinander um, jedes Mal mit Wischern dazwischen: Bordeaux mit laufendem Wort, Rot mit Kachelmuster, der tiefe Grund mit zurücklaufendem Wort, dann Bordeaux, auf dem das Wort einschlägt und atmen bleibt. Die Schrift ist durchgehend beige, die Helligkeit kommt aus den Wischern in Sand und Creme. Darüber Konfetti und zwei Fahnenläufe.

**Dafür:** Das Lauteste, und am nächsten am Vorbild. Genau die Stelle, an der diese Energie hingehört.
**Dagegen:** Vier Umschläge in zweieinhalb Sekunden sind viel. Auf einer Wand dieser Grösse ist das eine Entscheidung, kein Detail.

### S2 · Dreifache Welle

Dieselbe Welle wie heute beim Tor, dreimal: rot, bordeaux, tiefer Grund. Jede kommt aus der anderen Richtung, jede trägt das Wort grösser, jede schlägt härter ein. Die letzte bleibt stehen und atmet.

**Dafür:** Baut auf dem auf, was es schon gibt. Die Steigerung ist sofort lesbar.
**Dagegen:** Weniger überraschend als S1.

### S3 · Herzschlag

Eine Fläche, ein Wort, fünf Schläge. Kein Farbwechsel, dafür ein roter Schub von unten bei jedem Schlag, Konfetti durchgehend, zwei Fahnenläufe als einziger Schnitt.

**Dafür:** Das Klarste. Auf 1024 Pixel Breite aus dreissig Metern Entfernung gewinnt oft das Einfachste.
**Dagegen:** Weniger Abwechslung, wenn der Clip zweimal in einer Minute läuft.

---

## Teil 3: Die Bande

Alle drei tragen denselben Verlauf und schliessen damit nahtlos an die Wand an. Nachgemessen am gerenderten Bild: Bandenoberkante `(123, 16, 21)`, Wand auf Zeile 384 `(123, 16, 21)`; Bandenunterkante `(160, 25, 32)`, Wandunterkante `(160, 25, 31)`.

### B1 · Laufendes Wort

Das Wort in Beige als endlose Kette mit sandfarbenen Rauten dazwischen, ruhig nach links laufend. Einmal wandert ein heller Glanz durch.

**Dafür:** Läuft immer, stört nie, bleibt auch bei einem Versatz zur Wand richtig. Die sichere Wahl für den Clip mit der Spielerin, wo die Wand die Geschichte erzählt.

### B2 · Umschlag

Dieselbe Kette, aber sie steht. Dafür schlägt die Bande achtmal um: der tiefe Grund ist die Ruhelage, eine hellrote Fläche der Schlag, und das Wort kehrt sich dabei von Beige auf Dunkel um. Die Rotfläche bleibt jeweils kürzer stehen, als sie weg ist.

**Dafür:** Zusammen mit S1 auf der Wand schlägt die ganze Halle gleichzeitig um. Das ist der Moment, für den sich der ganze Aufwand lohnt.
**Dagegen:** Will den gleichzeitigen Start (Phase 5). Ohne ihn schlagen Wand und Bande versetzt um, und das sieht man.

### B3 · Streifen und Wort

Das Wort steht und wandert nur ganz langsam. Dafür laufen drei Fahnenstreifen dreimal der ganzen Bande entlang.

**Dafür:** Bewegung ohne Farbumschlag, verträgt einen Versatz zur Wand gut.
**Dagegen:** Die Streifen über neun Metern Länge brauchen 2,1 Sekunden für einen Durchlauf. Das ist ruhiger, als es klingt.

---

## Empfehlung

Zwei verschiedene Momente, zwei verschiedene Mischungen:

| Moment | Wand | Bande | Warum |
|---|---|---|---|
| **Tor sofort** | S1 · Umschläge | B2 · Umschlag | Beide Flächen schlagen zusammen um. Die ganze Hallenbreite macht eine Bewegung. |
| **Tor mit Spielerin** | B · Bande übernimmt | B1 · Laufendes Wort | Die Wand gehört ihr allein, die Bande trägt das Wort ruhig weiter. |
| **Assist, Big Save** | B mit dem Grundton von D | B1 | Dieselbe Aufteilung, weniger Konfetti. |
| **Strafe, Gegentor** | D ohne Puls und Konfetti | B3 ohne Streifen | Ruhig, nicht tot. |

Wenn nur eine Entscheidung getroffen werden soll: **S1 + B2 für «Tor sofort»** ist die, die den grössten Unterschied macht. Der Rest kann danach folgen.

## Was die Auswahl nach sich zieht

- **B auf der Wand** bedeutet, dass die Bande laufen muss. Fällt sie aus, fehlt das Wort. Wer das nicht will, nimmt A und lässt die Banderole stehen.
- **B2 auf der Bande** bedeutet den gleichzeitigen Start im Agenten (Phase 5 in ANIMATIONEN.md). Heute startet die Bande, bevor die Wand vorbereitet ist, mit unbestimmtem Versatz.
- **Jede Banden-Variante** bedeutet Phase 4 und 5: die Bandenbühne im Ordner `wwwroot/animation` und das Rendern in Bandengrösse im Agenten.
- Die AXA Arena schneidet die unteren 74 Zeilen der Bühne ab (Phase 7). Solange das so ist, stimmt die Naht dort nicht. In Stratos stimmt sie heute schon.

## Wie die Vorschläge gebaut sind

`vorschlaege/band.css` und `vorschlaege/band.js` sind die Bandenbühne aus ANIMATIONEN.md: `band({ word, fn })` ruft `fn` einmal je Segment auf, zeichnet jedes Mal dasselbe, und die Halle setzt die Segmente wieder zum langen Streifen zusammen. `vorschlaege/kinetik.js` sind die drei Bausteine der Umschläge: `flood` (Fläche wischt schräg herein), `wipeBars` (schräge Streifen als Übergang) und `marquee` beziehungsweise `tiles` (das Wort als Laufband oder als Kachelmuster).

Beim Vorspulen gelten zwei Regeln, an denen die ersten Fassungen gescheitert sind, und die auch für jede spätere Vorlage gelten:

- **Was mit `fill: forwards` erscheint, muss am Element selbst schon versteckt sein.** Vorwärts füllen heisst nur nach vorne; vor dem Start zeigt das Element seinen eigenen Stil. Eine Fläche ohne `clip-path` im Stil steht deshalb von der ersten Sekunde an da.
- **Was mit `fill: none` durchfährt, muss seine Ruhelage ausserhalb des Bildes haben.** Vor und nach dem Lauf steht es genau dort, wo das Element steht.

Beides fällt im Browser nicht auf, weil dort alles von selbst läuft. Beim Vorspulen fällt es sofort auf. Das ist der Grund, warum jede Variante gerendert und angeschaut wurde und nicht nur im Browser geprüft.
