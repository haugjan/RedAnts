# LED-Animationen: Wand und Bande

Dieses Dokument legt fest, was gebaut wird, bevor gebaut wird. Es ist die Abnahmegrundlage für den Branch `haugjan/Neue-Animationen`.

Anlass ist ein Clip des Partnervereins HC Rychenberg (`VID_20261220_172331205.mp4`): grosse Kinetik, Farbumschläge, laufende Wortmuster, durchgehend in Bewegung. Übernommen wird davon die Energie, nicht die Gestaltung. Poppins, das dunkle Rot und das Beige bleiben, wie sie sind.

## Stand: die Animationen laufen auf Lottie

**22.12.2026.** Der Weg über handgeschriebenes HTML ist beendet. Jede Animation besteht jetzt aus einer kurzen HTML-Datei und einer **Lottie-Datei** (JSON), die ausserhalb gestaltet wird. Gestaltet wird nach dem Skill `red-ants-lottie-arena` unter `.claude/skills/`: fünf Farben, Poppins aufrecht, Overscan, Safe Zone, Prüfskript.

Sieben Dateien tragen die sechzehn Animationen:

| Datei | Typ | Wofür |
|---|---|---|
| `tor.json` | A | der Jubel im Moment des Treffers, ohne Spielerin |
| `jubel.json` | A | Torschützin, Assist, Big Save: derselbe Takt, am Schluss die Spielerin |
| `ruf.json` | A | Eigentor, Make some Noise: nur das Wort |
| `feier.json` | B | Best Player, Starting Six, Kader der Red Ants |
| `strafe.json` | D | die eigene Strafe, warnend |
| `sachlich.json` | E | alles, was den Gegnerinnen gilt: schwarz, weiss, beige |
| `bande.json` | A | die Bandenkachel |
| `tor-einschlag.json` | A | der Entwurf mit der Hohlkugel, zum Vergleich neben `tor.json` |

Die HTML-Datei einer Animation sagt nur, welche Lottie-Datei sie spielt und mit welchem Wort. Soll eine Animation ein eigenes Aussehen bekommen, zeigt diese eine Zeile auf eine eigene Datei.

### Zwei Tor-Animationen

`tor` fällt in dem Moment, in dem das Tor fällt, und zeigt darum keine Spielerin: wer getroffen hat, steht da noch nicht fest. `torschuetzin` kommt danach, mit Foto, Nummer und Name. Offen ist, wie das Board die zweite auslöst; `ClipKinds` im Agenten kennt sie noch nicht.

### Eine Datei für beide Hallen

Das war die offene Frage, sie ist entschieden.

**Wand:** der Agent fotografiert immer 1024 × 576. Die Stratos zeigt alle 576 Zeilen, die AXA-Arena die oberen 502, und 1024 × 502 hat genau das Verhältnis ihrer 1280 × 628. Derselbe Entwurf passt also unverzerrt in beide Hallen, wenn alles, was zählt, in den oberen 502 Zeilen steht und Hintergründe im Overscan 1600 × 900 liegen.

**Bande:** eine Bande hat keine Länge, also bekommt sie keine. Gestaltet wird eine nahtlose **Kachel von 1152 × 192**, und `lottie-host.js` legt sie so oft nebeneinander, wie das Band lang ist, auf die Bandhöhe der Halle skaliert und über die Segmentgrenzen hinweg durchgezählt. In der Stratos sind das acht Kacheln auf 9216 × 192, in der AXA-Arena zehneinhalb auf 5760 × 90. Die angeschnittene fällt nicht auf, weil die beiden Kanten der Kachel zusammenpassen. Keine Datei wird je doppelt geführt.

Entfallen sind `engine.js`, `runtime.js`, `elements.js`, `jubel.js`, `kinetik.js`, `band.js`, `animation.css` und `band.css` sowie die drei Torjubel-Varianten `tor-schlag`, `tor-voll` und `tor-bruch`. Sie stehen weiterhin in der Geschichte des Branches.

## Befund

Alle dreizehn Clips wurden lokal Bild für Bild gerendert und durchgesehen. Zwei Dinge stechen heraus.

**Der Clip ist nach einem Drittel fertig.** Beim Tor endet die letzte Bewegung bei 3,24 Sekunden, die Datei dauert aber 6,15 Sekunden und die Wand hält das Endbild danach bis zur neunten Sekunde. Knapp sechs von neun Sekunden sind ein Standbild. Der Grund steckt in `engine.js`: der wiederkehrende Jubel lief über `setTimeout`, und der Agent hält die Zeit an und spult jedes Einzelbild einzeln vor. Ein Timer läuft dabei nie. Gerendert wurde deshalb immer nur der erste Wackler.

**Die Fläche ist zu gross für den Inhalt.** Die Spielerin steht links, die Banderole oben links, Nummer und Sponsoren rechts. Dazwischen liegt beige Fläche, die nichts tut.

Dazu ein dritter Befund, der nichts mit der Gestaltung zu tun hat, aber jetzt wichtig wird (siehe «Die Unterkante», Phase 4).

## Dunkler Grund, helle Schrift

Auf der LED trägt ein dunkler Grund mit heller Schrift weiter als umgekehrt: eine grosse helle Fläche blendet und frisst die Buchstaben auf. Das Heim-Bild stand bisher auf hellem Beige mit dunkler Schrift. Es steht jetzt auf tiefem Bordeaux, und alles Geschriebene ist beige.

| Marke | Wert | Wofür |
|---|---|---|
| `--field` | `#4E0609` | Grund des Heim-Bilds |
| `--bord` | `#7A0B0F` | die Ebene darüber: Banderole, Namensschild |
| `--red` | `#D7262F` | Akzent, Schimmer von unten, Streifen |
| `--sand` | `#E6DAB0` | Streifen und Best Player |
| `--cream` | `#E8DEBB` | jede Schrift auf dunklem Grund |
| `--paper` | `#ECEAE5` | Sponsorenkacheln und alles, was hell sein muss |

Was daran hängt:

- Der **Schimmer von unten** muss kräftiger sein als vorher, sonst sieht man ihn auf dem dunklen Grund nicht (`#D7262F99` statt `#D7262F40` an der Unterkante).
- Das **Panel** hinter der Spielerin läuft nach rechts aus. Auf hellem Grund war seine Kante unsichtbar, auf dunklem stünde sie als harte Naht im Bild.
- Die **Rückennummer** ist beige mit 13 % Deckung statt bordeaux mit 14 %.
- Das **Gast-Bild** wird aus demselben Grund dunkel, aber in Graphit statt Rot: ein Gegentor soll nicht aussehen wie ein eigener Treffer.
- Die **Portraits müssen freigestellt sein.** Ein Bild mit weissem Hintergrund fiel auf dem hellen Beige nicht auf; auf dem dunklen Grund steht es als leuchtender Kasten um die Spielerin.

## Die zwei Flächen teilen sich die Arbeit

Eine Halle hat zwei LED-Flächen: die Wand und die Bande links und rechts davon. Die Unterkanten liegen auf gleicher Höhe. Bisher trägt die Wand alles und die Bande nichts.

Neu teilen sie sich die Aufgabe:

- **Die Wand gehört der Spielerin.** Foto, Name, Nummer, Sponsoren.
- **Die Bande trägt das Ereignis.** «Tooor!», «Assist», «Strafe», als laufendes Wort über die ganze Hallenbreite.

Damit darf die Banderole von der Wand verschwinden, und die Wand bekommt Platz. Beides zusammen gelesen ergibt ein Bild über die ganze Breite statt zwei Bilder nebeneinander.

## Zwei Animationen für das Tor

Das Tor fällt, bevor jemand weiss, wer getroffen hat. Darum zwei Schritte statt einem:

1. **Tor sofort** (`tor-sofort-*.html` plus `tor-bande-umschlag.html`): im Moment des Tores gedrückt. Kein Foto, kein Name, keine Nummer. Nur Jubel, auf Wand und Bande zugleich. Weil kein Bezug zu einer Spielerin besteht, wird dieser Clip einmal pro Halle gerendert statt einmal pro Spielerin und ist deshalb immer da, auch wenn der Kader gerade gewechselt hat.
2. **Tor mit Spielerin** (`tor.html` oder `tor-uebergabe.html` plus `tor-bande-wort.html`): wenn die Torschützin feststeht. Wand zeigt die Spielerin, Bande trägt «Tooor!».

Dasselbe Paar gilt sinngemäss für Assist und Big Save, dort aber ohne den Sofort-Schritt: die laufen ohnehin erst, wenn die Spielerin bekannt ist.

Technisch braucht «Tor sofort» keine neue Tastenart. Eine Taste mit `led.medium` und dem Ziel `vorlage:tor-sofort-umschlaege` zeigt sie, denselben Weg nimmt heute schon das Eigentor.

## Mehr Energie: die Werkzeuge

Vier neue Bausteine, deklarativ im Clip, damit sie im Backoffice von Hand lesbar und änderbar bleiben.

| Baustein | Was er tut |
|---|---|
| `<push>` | Die Kamera setzt sich langsam auf das volle Bild. Beginnt bei 1.035 und endet bei 1.0, nicht umgekehrt, denn das Endbild steht sekundenlang und darf nichts anschneiden. Das ist es, was einem Clip Dauer gibt. |
| `<pulse>` | Roter Schub von unten wie der Lärm in der Halle, zwei Schläge pro Takt. |
| `<stripes times every>` | Die drei Fahnenstreifen laufen mehrmals durch statt einmal. |
| mehrere `<confetti>` | Mehrere Schübe statt einem. Jeder Schub bekommt eigene Schnipsel. |

Dazu zwei Korrekturen an bestehenden Bausteinen:

- `<jubel repeat times every>` plant seine Wiederholungen als Bewegungen statt als Timer. Damit kommen sie im gerenderten Clip auch an.
- Die Bühne bekommt zwei Ebenen: `.zoom` trägt die Annäherung, `.beat` den roten Schub. Die Annäherung liegt bewusst nicht auf `.cam`, sonst überschreibt sie die kurzen Rucke von `kick()`.

Der Takt für die positiv besetzten Clips, am Beispiel Tor, Gesamtdauer rund 7,4 Sekunden:

```
0,00  rote Vorwelle wischt schräg herein
0,20  Bordeauxfläche, TOOOR! stampft Buchstabe für Buchstabe, Kameraruck
1,07  die Fläche fällt in die Banderole zusammen
1,15  erster Herzschlag, danach alle 1,25 s
1,30  Panel, Spielerin, Nummer
1,39  Namensschild, Sponsoren
2,42  Jubel, danach alle 1,15 s noch dreimal
2,50  Streifenlauf, Wiederholung bei 4,60
2,90  zweiter Konfettischub
4,30  dritter Konfettischub
7,40  Ende, danach steht das Bild
```

Die negativ besetzten Clips (Strafe Heim, Gegentor, Eigentor) bekommen `<push>`, aber weder `<pulse>` noch zusätzliches Konfetti. Sie sollen ruhig bleiben, nicht tot.

## Die Bande

### Masse

| Halle | Wand | Bande je Streifen | Streifen | Bande abgerollt |
|---|---|---|---|---|
| WIN4 Stratos | 1024 × 576 | 2304 × 192 | 4 | 9216 × 192 |
| WIN4 AXA Arena | 1280 × 628 | 960 × 90 | 6 | 5760 × 90 |

Die Halle will die Bande als gestapelte Streifen, nicht als einen langen Strich. Bisher löst das `BandStrips.Pack`, nachdem ein Bild oder Clip geliefert wurde.

### Die Bandenbühne

Eine Banden-Animation wird gar nicht erst abgerollt gebaut und danach zerschnitten. Die Seite bekommt die Masse der Halle als Parameter und legt die Streifen selbst übereinander: `n` Zeilen, jede ein Fenster auf denselben langen Streifen, die Zeile `i` um `i · Breite` verschoben. Gerendert wird genau in der Grösse, die die Halle erwartet, und es gibt keinen Umbauschritt mehr.

Gezeichnet wird in einem gedachten Streifen der Höhe **192**, unabhängig von der Halle. Seine Länge ergibt sich aus den Hallenmassen: Stratos 9216, AXA 12288. Die Seite skaliert ihn am Schluss auf die echte Bandenhöhe. So trägt ein Satz Vorlagen beide Hallen, und die Schriftgrösse steht immer im selben Verhältnis zur Bandenhöhe.

### Nahtlos an die Wand

Die Wand steht auf tiefem Bordeaux (`--field #4E0609`) mit einem roten Schimmer von unten (`.glow`, `linear-gradient(0deg, #D7262F99 0%, #D7262F3d 45%, #D7262F00 85%)`).

Die Bande ist 192 von 576 Zeilen hoch, also das untere Drittel der Wand, und die Unterkanten liegen auf gleicher Höhe. Ihr Verlauf ist deshalb genau der Ausschnitt der Wand von Zeile 384 bis 576:

```
linear-gradient(0deg, #D7262F99 0%, #D7262F55 100%)   über --field
```

Unten stimmt der Wert damit exakt mit der Wand überein, oben trifft er den Wert, den die Wand auf Höhe der Bandenoberkante hat. Das ist die Naht, auf die es ankommt. Weil der Verlauf senkrecht verläuft und auf jedem Streifen gleich aussieht, spielt es keine Rolle, in welcher Reihenfolge die Halle die Streifen auf links und rechts verteilt, und ein abweichender Pixelabstand der Bande fällt auf 192 Zeilen nicht auf.

Das Ergebnis ist der dunkle Verlauf über die ganze Hallenbreite, Bande links, Wand, Bande rechts.

### Was auf der Bande läuft

- Derselbe Verlauf wie der Wandfuss, immer.
- Das Ereigniswort als laufendes Band, in Bordeaux auf Beige, mit einem Trennzeichen in Rot dazwischen.
- Beim Tor zusätzlich Farbumschläge (Beige auf Bordeaux und zurück) und die drei Fahnenstreifen, synchron zum Takt der Wand.
- Bei der Strafe ruhig: nur das Wort, langsam, ohne Umschlag.

## Was im Agenten dazukommt

1. `ClipRenderer` bekommt einen Weg, eine Seite in einer angegebenen Grösse zu rendern statt immer in Wandgrösse.
2. Ein neuer Dienst rendert die Banden-Vorlagen einmal pro Halle, im Hintergrund, und hält sie wie `MediaClips` unter `data\bande-clips`. Schlüssel ist der Stand der Vorlagen plus die Bandenmasse.
3. `LedBand` kann einen fertigen Clip aus dem Dateisystem abspielen, nicht nur ein hochgeladenes Medium.
4. `LedAnimator.BandWithAsync` sucht zuerst die Banden-Animation, die die Wandvorlage in `<meta name="band">` nennt, und fällt erst dann auf ein unter «LED-Medien» gekoppeltes `BandPair` zurück. Die Kopplung steht damit in der Vorlage, wo sie hingehört, und das bestehende Paar bleibt für hochgeladene Bilder und Clips.
5. **Gleichzeitiger Start.** Heute startet die Bande, bevor die Wand überhaupt vorbereitet ist: `BandWithAsync` läuft vor `PrepareAsync` und vor dem Umschalten der Halle, und das Umschalten spricht mit der sedna-Steuerung. Der Versatz ist unbestimmt. Künftig werden beide Flächen vorbereitet, dann wird umgeschaltet, dann starten beide. Ohne das gibt es kein gemeinsames Bild.

## Was im Backoffice dazukommt

Die Seite «Animationen» listet jede HTML-Datei des Ordners. Eine Banden-Vorlage trägt `<meta name="surface" content="bande">`; die Cloud liest das als `AnimationClip.Band` und bietet sie nicht mehr als Medium für die Wand an. Offen bleibt die Vorschau in Bandenform statt in Wandform (Phase 6). Sonst ändert sich nichts: bearbeiten, hochladen, herunterladen, zurücksetzen bleiben, wie sie sind.

## Die Unterkante

Beim Durchgehen des Rendervorgangs ist ein Fehler aufgefallen, der unabhängig von diesem Auftrag besteht, aber genau die Unterkante betrifft, um die es hier geht.

Die Bühne ist immer 1024 × 576. Der Agent rendert sie mit `Scale = LedWidth / 1024` und schneidet die Höhe bei `LedHeight / Scale` ab. In Stratos geht das auf: 1024 / 1024 = 1,0, Höhe 576, die ganze Bühne. In der AXA Arena nicht: 1280 / 1024 = 1,25, Höhe 628 / 1,25 = **502**. Die unteren 74 Zeilen der Bühne kommen dort nie auf die Wand. Das Namensschild sitzt bei `bottom: 69px`, also mitten im abgeschnittenen Bereich, und die Spielerin steht auf einer Kante, die es nicht gibt.

Solange die Wand die Unterkante nicht zeigt, kann die Bande nicht nahtlos daran anschliessen. Der Vorschlag: die Seite bekommt die sichtbare Höhe als Parameter und setzt die Bühne darauf, statt sie fest auf 576 zu lassen. `bottom: 69px` heisst dann in beiden Hallen 69 Pixel über der echten Unterkante. Das ist eine eigene Phase, weil es alle Clips betrifft und nicht nur die neuen.

## Phasen

- [x] **Phase 1: Energie in der Wand.** Neue Bausteine `push`, `pulse`, wiederholbare `stripes` und `confetti`, Jubel als geplante Bewegung, `.zoom` und `.beat` auf der Bühne, `tor.html` neu getaktet.
- [x] **Phase 1b: Dunkler Grund.** Die ganze Bühne auf tiefes Bordeaux mit beiger Schrift, das Gast-Bild auf Graphit, Bande passend dazu.
- [x] **Phase 3: Tor sofort.** Drei Varianten ohne Spielerin (`tor-sofort-umschlaege`, `-welle`, `-herzschlag`).
- [x] **Phase 4: Die Bandenbühne.** `band.css` und `band.js` liegen im Ordner, dazu drei Bandenvorlagen (`tor-bande-wort`, `-umschlag`, `-streifen`). Eine Vorlage sagt mit `<meta name="surface" content="bande">`, dass sie auf die Bande gehört, und mit `<meta name="band" content="…">`, welche Bandenvorlage zu ihr gehört.
- [ ] **Phase 2: Der Rest der Wand.** Assist, Big Save, Best Player und Starting Six bekommen denselben Takt wie das Tor. Die negativ besetzten Clips bekommen nur die Annäherung.
- [ ] **Phase 5: Der Agent.** Rendern in Bandengrösse, Hintergrunddienst, Abspielen, gleichzeitiger Start.
- [ ] **Phase 6: Das Backoffice.** Banden-Vorlagen als eigene Gruppe mit Vorschau in Bandenform (3:1 statt 16:9).
- [ ] **Phase 7: Die Unterkante.** Sichtbare Höhe statt fester 576, damit die AXA Arena nichts mehr abschneidet.

## Wie geprüft wird

Jede Phase wird lokal gerendert, bevor sie gilt. Der Prüfstand steht im Scratchpad: ein kleiner Server liefert den Ordner `wwwroot/animation` plus einen Beispieljob, ein Playwright-Skript lädt die Seite, wartet auf `window.clip`, spult `currentTime` ab und schiesst Einzelbilder. Das ist genau der Weg, den der Agent nimmt, und es zeigt deshalb auch, was der Agent sehen wird. Was im Browser läuft, aber beim Vorspulen stillsteht, fällt damit sofort auf. Genau so ist der Befund oben gefunden worden.
