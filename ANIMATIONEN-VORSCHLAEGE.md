# Vorschläge zur Auswahl

Zehn gebaute Varianten, keine Skizzen: jede läuft, jede ist Bild für Bild gerendert, so wie der Agent es tut. Zu entscheiden ist in drei Teilen. Das Konzept dahinter steht in [ANIMATIONEN.md](ANIMATIONEN.md).

Die Vorlagen liegen im Ordner `vorschlaege/` und noch nicht in `wwwroot/animation`. Was ausgewählt wird, zieht dorthin um, der Rest wird gelöscht. Variante A ist die Ausnahme: sie ist bereits das heutige `tor.html`.

## Zum Anschauen

Die Filme liegen in `Downloads\RedAnts-Animationen` und sind alle so lang wie der echte Clip:

| Datei | Inhalt |
|---|---|
| `RedAnts-Tor-bisher-vs-neu.mp4` | Oben das heutige Tor, unten Variante A |
| `RedAnts-Wand-A-B-C-D.mp4` | Die vier Wand-Varianten mit Spielerin, als Viererbild |
| `RedAnts-Sofort-S1-S2-S3.mp4` | Die drei Varianten für «Tor sofort», untereinander |
| `RedAnts-Bande-B1-B2-B3.mp4` | Die drei Banden-Varianten, untereinander, abgerollt |
| `RedAnts-Halle-Sofort-S1-B2.mp4` | Hallenbild der Empfehlung für «Tor sofort» |
| `RedAnts-Halle-Tor-B-B1.mp4` | Hallenbild der Empfehlung für «Tor mit Spielerin» |
| `RedAnts-Halle-Tor-D-B3.mp4` | Hallenbild der ruhigen Mischung |

Das Hallenbild ist das, worauf es ankommt. Es zeigt links und rechts je 2200 Pixel der abgerollten Bande neben der Wand, auf der Höhe, auf der sie in der Halle hängt.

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

Vier Flächen schlagen nacheinander um, jedes Mal mit Wischern dazwischen: Bordeaux mit laufendem Wort, Beige mit Kachelmuster, Rot mit zurücklaufendem Wort, dann Bordeaux, auf dem das Wort einschlägt und atmen bleibt. Darüber Konfetti und zwei Fahnenläufe.

**Dafür:** Das Lauteste, und am nächsten am Vorbild. Genau die Stelle, an der diese Energie hingehört.
**Dagegen:** Vier Umschläge in zweieinhalb Sekunden sind viel. Auf einer Wand dieser Grösse ist das eine Entscheidung, kein Detail.

### S2 · Dreifache Welle

Dieselbe Welle wie heute beim Tor, dreimal: rot, sandfarben, bordeaux. Jede kommt aus der anderen Richtung, jede trägt das Wort grösser, jede schlägt härter ein. Die letzte bleibt stehen und atmet.

**Dafür:** Baut auf dem auf, was es schon gibt. Die Steigerung ist sofort lesbar.
**Dagegen:** Weniger überraschend als S1.

### S3 · Herzschlag

Eine Fläche, ein Wort, fünf Schläge. Kein Farbwechsel, dafür ein roter Schub von unten bei jedem Schlag, Konfetti durchgehend, zwei Fahnenläufe als einziger Schnitt.

**Dafür:** Das Klarste. Auf 1024 Pixel Breite aus dreissig Metern Entfernung gewinnt oft das Einfachste.
**Dagegen:** Weniger Abwechslung, wenn der Clip zweimal in einer Minute läuft.

---

## Teil 3: Die Bande

Alle drei tragen denselben Verlauf und schliessen damit nahtlos an die Wand an. Nachgemessen: Bandenoberkante `(232, 205, 202)`, Wand auf Zeile 384 `(232, 205, 202)`; Bandenunterkante `(231, 185, 183)`, Wandunterkante `(231, 185, 183)`.

### B1 · Laufendes Wort

Das Wort als endlose Kette mit roten Rauten dazwischen, ruhig nach links laufend. Einmal wandert ein heller Glanz durch.

**Dafür:** Läuft immer, stört nie, bleibt auch bei einem Versatz zur Wand richtig. Die sichere Wahl für den Clip mit der Spielerin, wo die Wand die Geschichte erzählt.

### B2 · Umschlag

Dieselbe Kette, aber sie steht. Dafür schlägt die Bande sieben Mal um, von Bordeaux auf Beige und zurück, und das Wort kehrt sich mit um. Bei jedem Umschlag ein kurzer Stoss.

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
