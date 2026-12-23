# LED-Animationen: Wand und Bande

Dieses Dokument legt fest, was gebaut wird, bevor gebaut wird. Es ist die Abnahmegrundlage für den Branch `haugjan/Neue-Animationen`.

Anlass ist ein Clip des Partnervereins HC Rychenberg (`VID_20261220_172331205.mp4`): grosse Kinetik, Farbumschläge, laufende Wortmuster, durchgehend in Bewegung. Übernommen wird davon die Energie, nicht die Gestaltung. Poppins, das dunkle Rot und das Beige bleiben, wie sie sind.

## Stand: eine Animation ist eine Seite, die ein Bild zu einer Zeit zeichnet

**22.12.2026.** Zwei Anläufe liegen dahinter. Zuerst eine handgeschriebene Maschine von 180 KB (`engine.js`, `runtime.js`, `elements.js`), die nach mehreren Entwurfsrunden an ihre Grenze kam. Dann Lottie, am selben Tag wieder ausgebaut: es beantwortet die Frage «wo gestalte ich das ausserhalb des Codes», und die ist richtig für jemanden mit After Effects, aber falsch, wenn eine KI die Animationen schreibt. Der Beleg war der eine Entwurf, der wirklich ankam: er kam als Canvas-Seite, wurde in 938 KB Lottie übersetzt, verlor dabei seine gerechnete 3D-Kugel und hätte so laufen können, wie er war.

Geblieben ist, was daran gut war:

- die handgeschriebene Maschine ist weg
- der Agent kann seit dem Umbau **jede** Seite bildgenau zurückspulen, auch eine mit eigener Uhr: er ruft `window.clipSeek(ms)` auf. Vorher ging nur, was über die Web-Animations-API lief, eine Canvas-Animation also gar nicht
- der Job kommt als dokumentiertes Objekt an, mit geladenen Bildern statt Verweisen
- die Hallenmasse stehen an einer Stelle
- die gerechnete Hohlkugel aus deiner Vorlage läuft unverändert, nicht ausgebacken

| Datei | Wofür |
|---|---|
| `clip.js` | Job laden, Schrift und Bilder holen, Bühne bauen, Dauer und Zeitsprung melden |
| `zeichnen.js` | Farben, Zeitkurven, wiederkehrende Bilder, die Hohlkugel |
| `pfeife.js` | die gezeichnete Trillerpfeife der Ankündigungen |
| `bilder.js` | die Bilder, die sich mehrere Animationen teilen |
| 19 Seiten | je eine kurze Datei, die ein Bild mit ihrem Wort aufruft |

### Wand und Bande sind eine Animation

**Sie gehören zusammen und stehen darum in einer Datei.** Drei Gründe:

1. **Die Halle führt sie zusammen.** Die WIN4 Stratos bekommt ein einziges NDI-Bild: oben links der Screen, rechts daneben schwarz, darunter die vier Bandenstreifen. Zwei Dateien müssten erst wieder zusammengesetzt werden, und genau das will der komprimierte Weg vermeiden, weil er H.264 sonst nicht mehr undekodiert durchreichen kann.
2. **Sie müssen auf demselben Takt schneiden.** Aus einer Datei teilen sie sich dieselbe Zeit und können gar nicht auseinanderlaufen; als zwei Clips, die nacheinander starten, schon.
3. **Ein Effekt über die ganze Halle braucht ein gemeinsames Koordinatensystem.**

Eine Animation beschreibt deshalb beide Flächen:

```js
hallenClip({ wort, dauer, hoch, wand(ctx, ms, job, W, H), bande(ctx, ms, job, W, H, lage) })
```

Welche Fläche gezeichnet wird, wählt der Aufrufer mit `?flaeche=`: `wand` (1024 × 576, Voreinstellung), `bande` (die gestapelten Streifen) oder `halle` (das kombinierte Bild).

**Die Wand behält ihre ganze Höhe.** Der Screen steht mitten in der Linie, die durch die Halle geht, gibt dafür aber keine Zeile ab: die Bande hört links und rechts von ihm auf. Dass die Linie trotzdem durchläuft, machen zwei Dinge und nicht ein reservierter Streifen:

1. Beide haben denselben Grund, also setzt sich die Farbe über den Screen hinweg fort.
2. Die Bande lässt jedes Wort und jedes Trennzeichen weg, das sonst an der Kante des Screens abbräche. Jede Kachel bekommt dazu ihre `lage` (`x`, `lang`, `luecke`) und fragt `ganzDa()`.

Alle Masse der Bilder hängen an der Höhe und nicht an festen Zeilen, denn die Wand ist einmal 576 und einmal 768 hoch.

### Zwei Screen-Hoehen

Der Screen laeuft in zwei Groessen, und jede Animation sagt selbst, welche sie will:

| | Hoehe | Animationen |
|---|---|---|
| **Vollbild**, Scoreboard zugedeckt | 1024 × 768 | Tor, Eigentor, Strafe Gast Vollbild, Strafe Heim Vollbild, Starting Six (Heim und Gast), Best Player (Heim und Gast), Make some Noise |
| **mit Scoreboard** | 1024 × 576 | Tor Heim, Gegentor, Assist (Heim und Gast), Big Save, Kader (Heim und Gast), Strafe (Heim und Gast) |

Der Gedanke dahinter: wo der Spielstand gerade zaehlt, bleibt er sichtbar; wo der Moment allein steht oder jemand vorgestellt wird, deckt der Screen ihn zu. `?hoch=` sticht die Angabe der Animation, damit eine Halle, die nur 576 kann, nicht unten abschneidet.

**Eigentor ist keine eigene Animation mehr**, sondern Tor mit einem anderen Wort: dieselbe Kugel, derselbe Einschlag. Ein Eigentor der Gegnerinnen ist ein Treffer fuer uns.

**Waehrend die Kugel auf der Wand einschlaegt, rollt unten eine ueber das ganze Band.** Sie laeuft genau einmal und nicht in jeder Kachel: die Kachel erfaehrt beim Zeichnen, wo sie auf dem Streifen liegt, und setzt den Ball nur, wenn er bei ihr vorbeikommt. Damit kann die Kachel auch etwas tragen, das sich ueber die ganze Halle erstreckt.

### Der Satz

Was uns gehört, folgt der Torvorlage: harte Schnitte auf dem Takt, Weiss-Blitze am Schnitt, Kameraruck, Fokus-Splitter, ein ruhiges Schlussbild. Jeder Anlass bekommt dabei **sein eigenes Zeichen**, damit nicht alles gleich aussieht: ein Pfeil für den Assist, ein Schild für die Parade, Schallwellen für Make some Noise, die fliegende Hohlkugel für die eigenen Tore.

**Vor einer Spielerin steht genau eine Einleitung**, höchstens 800 ms lang, denn das Foto ist das, worauf die Halle wartet. Kader und Starting Six haben gar keine. **Schwarz kommt nicht vor**: eine Fläche ist Dunkelrot, Signalrot oder, nur bei den Gegnerinnen, das alte Grau.

**Was den Gegnerinnen gilt, sieht anders aus.** Dort steht die alte graue Tafel wieder: Verlauf von `#23211F` nach `#171513`, das Panel rechts mit dem Foto, Zeichen und Verein oben links, darunter Titel, Strich, Nummer und Name in `#D8D4CD`, `#A8A39B` und `#F0ECE4`. Keine Schnitte, keine Blitze, kein Splitter, alles blendet nur auf. Ein Gegentor ist kein eigener Treffer und soll sich auch nicht so anfühlen. Diese Grautöne stehen bewusst ausserhalb der fünf Vereinsfarben.

**Das Schlussbild ohne Spielerin** ist das Zeichen auf einer weissen Platte mit runden Ecken, das im Takt pulsiert, während Ringe nach aussen laufen.

| Animation | Spielerin | Bild |
|---|---|---|
| Tor | nein | `torBild`, Schluss: Zeichen mit Ringen |
| Tor Heim | ja | `torBild`, Schluss: Spielerin |
| Assist Heim | ja | `jubelBild` mit Pfeil |
| Big Save | ja | `jubelBild` mit Schild |
| Best Player Heim | ja | `listeBild`, eine kurze Banderole, dann die Spielerin |
| Starting Six Heim, Kader Heim | ja | `listeBild` mit `sofort`, die Spielerin vom ersten Bild an |
| Strafe Heim | ja | `strafeBild`: Pfeife, Spielerin, dann **Boxplay** |
| Gegentor, Assist, Best Player, Six, Kader Gast | ja | `gastBild`, die graue Tafel |
| Strafe Gast | ja | `gastBild`, am Schluss **Powerplay** im Vereinsrot |
| Strafe Gast Vollbild, Strafe Heim Vollbild | nein | `ansageBild` mit Trillerpfeife, Dateien `powerplay.html` und `boxplay.html` |
| Eigentor | nein | `torBild`, Schluss: Zeichen mit Ringen |
| Make some Noise | nein | `rufBild` mit Schallwellen |
| Werbung | ja | `werbungBild`: Portrait und Sponsoren, 8 s ruhig, ohne Namen und Nummer |

**Die Bande steckt in derselben Datei** und ist kein eigener Clip mehr. Bei uns schneidet sie auf demselben Takt wie die Wand, mit Blitz, Puls und einem hellen Block, der über den Streifen jagt; die Gast-Kacheln bleiben grau und ruhig wie ihre Tafel. Macht 19 Animationen statt 38.

### Zwei Tor-Animationen

`tor` fällt in dem Moment, in dem das Tor fällt, und zeigt darum keine Spielerin: wer getroffen hat, steht da noch nicht fest. `tor-heim` kommt danach, mit Foto, Nummer und Name. Offen ist, wie das Board die zweite auslöst: `ClipKinds` im Agenten kennt weder `tor-heim` noch `assist-gast`, `powerplay` oder `boxplay`. Das ist eine bewusste Entscheidung vom 22.12.2026, damit sich am Spieltag nichts ändert, bevor jemand die Reihenfolge festgelegt hat.

### Eine Datei für beide Hallen

**Wand:** der Agent fotografiert immer 1024 × 576. Die WIN4 Stratos zeigt alle 576 Zeilen, nachgemessen am 22.12.2026. Für die AXA-Arena steht im Code 1280 × 628, woraus sich 502 Zeilen ergeben; gemessen hat sie dort noch niemand, die Zahl ist also eine Codezahl.

**Bande:** eine Bande hat keine Länge, also bekommt sie keine. Gezeichnet wird eine nahtlose **Kachel von 1152 × 192**, und `clip.js` legt sie so oft nebeneinander, wie das Band lang ist, auf die Bandhöhe der Halle skaliert und über die Elementgrenzen hinweg durchgezählt. Dass die vier Elemente der Stratos nicht am Stück hängen, sondern zwei links und zwei rechts vom Screen mit dessen Fuss dazwischen, steht in `BAND_LAGE` an einer Stelle und lässt sich dort umdrehen.

## Befund

> Alles ab hier ist die Untersuchung, aus der der heutige Stand hervorgegangen ist. Sie
> beschreibt die Zeit, als eine Animation aus HTML und CSS bestand (`engine.js`, `band.css`,
> `--field`, `.glow`) und Wand und Bande zwei Dateien waren. Der Befund gilt, die Mittel nicht
> mehr: gezeichnet wird heute auf einem Canvas, Wand und Bande stehen in einer Datei, und die
> Wand gibt der Bande keine Zeile ab. Was davon umgesetzt ist, steht oben unter «Stand».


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
