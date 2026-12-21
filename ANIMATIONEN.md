# LED-Animationen: Wand und Bande

Dieses Dokument legt fest, was gebaut wird, bevor gebaut wird. Es ist die Abnahmegrundlage für den Branch `haugjan/Neue-Animationen`.

Anlass ist ein Clip des Partnervereins HC Rychenberg (`VID_20261220_172331205.mp4`): grosse Kinetik, Farbumschläge, laufende Wortmuster, durchgehend in Bewegung. Übernommen wird davon die Energie, nicht die Gestaltung. Poppins, das dunkle Rot und das Beige bleiben, wie sie sind.

## Befund

Alle dreizehn Clips wurden lokal Bild für Bild gerendert und durchgesehen. Zwei Dinge stechen heraus.

**Der Clip ist nach einem Drittel fertig.** Beim Tor endet die letzte Bewegung bei 3,24 Sekunden, die Datei dauert aber 6,15 Sekunden und die Wand hält das Endbild danach bis zur neunten Sekunde. Knapp sechs von neun Sekunden sind ein Standbild. Der Grund steckt in `engine.js`: der wiederkehrende Jubel lief über `setTimeout`, und der Agent hält die Zeit an und spult jedes Einzelbild einzeln vor. Ein Timer läuft dabei nie. Gerendert wurde deshalb immer nur der erste Wackler.

**Die Fläche ist zu gross für den Inhalt.** Die Spielerin steht links, die Banderole oben links, Nummer und Sponsoren rechts. Dazwischen liegt beige Fläche, die nichts tut.

Dazu ein dritter Befund, der nichts mit der Gestaltung zu tun hat, aber jetzt wichtig wird (siehe «Die Unterkante», Phase 4).

## Die zwei Flächen teilen sich die Arbeit

Eine Halle hat zwei LED-Flächen: die Wand und die Bande links und rechts davon. Die Unterkanten liegen auf gleicher Höhe. Bisher trägt die Wand alles und die Bande nichts.

Neu teilen sie sich die Aufgabe:

- **Die Wand gehört der Spielerin.** Foto, Name, Nummer, Sponsoren.
- **Die Bande trägt das Ereignis.** «Tooor!», «Assist», «Strafe», als laufendes Wort über die ganze Hallenbreite.

Damit darf die Banderole von der Wand verschwinden, und die Wand bekommt Platz. Beides zusammen gelesen ergibt ein Bild über die ganze Breite statt zwei Bilder nebeneinander.

## Zwei Animationen für das Tor

Das Tor fällt, bevor jemand weiss, wer getroffen hat. Darum zwei Schritte statt einem:

1. **Tor sofort** (`tor-sofort.html` plus `tor-sofort-bande.html`): im Moment des Tores gedrückt. Kein Foto, kein Name, keine Nummer. Nur Jubel, auf Wand und Bande zugleich. Weil kein Bezug zu einer Spielerin besteht, wird dieser Clip einmal pro Halle gerendert statt einmal pro Spielerin und ist deshalb immer da, auch wenn der Kader gerade gewechselt hat.
2. **Tor mit Spielerin** (`tor.html` plus `tor-bande.html`): wenn die Torschützin feststeht. Wand zeigt die Spielerin, Bande trägt «Tooor!».

Dasselbe Paar gilt sinngemäss für Assist und Big Save, dort aber ohne den Sofort-Schritt: die laufen ohnehin erst, wenn die Spielerin bekannt ist.

Technisch braucht «Tor sofort» keine neue Tastenart. Eine Taste mit `led.medium` und dem Ziel `vorlage:tor-sofort` zeigt sie, denselben Weg nimmt heute schon das Eigentor.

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

Die Wand ist beige (`--paper #ECEAE5`) mit einem roten Schimmer von unten (`.glow`, `linear-gradient(0deg, #D7262F40 0%, #D7262F1c 45%, #D7262F00 85%)`). An der Unterkante ergibt das rund `#E7B9B8`.

Die Bande ist 192 von 576 Zeilen hoch, also das untere Drittel der Wand, und die Unterkanten liegen auf gleicher Höhe. Ihr Verlauf ist deshalb genau der Ausschnitt der Wand von Zeile 384 bis 576:

```
linear-gradient(0deg, #D7262F40 0%, #D7262F25 100%)   über --paper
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

Die Seite «Animationen» listet jede HTML-Datei des Ordners. Eine Banden-Vorlage trägt `<meta name="surface" content="bande">` und wird dort als eigene Gruppe geführt, mit einer Vorschau in Bandenform statt in Wandform. Sonst ändert sich nichts: bearbeiten, hochladen, herunterladen, zurücksetzen bleiben, wie sie sind.

## Die Unterkante

Beim Durchgehen des Rendervorgangs ist ein Fehler aufgefallen, der unabhängig von diesem Auftrag besteht, aber genau die Unterkante betrifft, um die es hier geht.

Die Bühne ist immer 1024 × 576. Der Agent rendert sie mit `Scale = LedWidth / 1024` und schneidet die Höhe bei `LedHeight / Scale` ab. In Stratos geht das auf: 1024 / 1024 = 1,0, Höhe 576, die ganze Bühne. In der AXA Arena nicht: 1280 / 1024 = 1,25, Höhe 628 / 1,25 = **502**. Die unteren 74 Zeilen der Bühne kommen dort nie auf die Wand. Das Namensschild sitzt bei `bottom: 69px`, also mitten im abgeschnittenen Bereich, und die Spielerin steht auf einer Kante, die es nicht gibt.

Solange die Wand die Unterkante nicht zeigt, kann die Bande nicht nahtlos daran anschliessen. Der Vorschlag: die Seite bekommt die sichtbare Höhe als Parameter und setzt die Bühne darauf, statt sie fest auf 576 zu lassen. `bottom: 69px` heisst dann in beiden Hallen 69 Pixel über der echten Unterkante. Das ist eine eigene Phase, weil es alle Clips betrifft und nicht nur die neuen.

## Phasen

- [x] **Phase 1: Energie in der Wand.** Neue Bausteine `push`, `pulse`, wiederholbare `stripes` und `confetti`, Jubel als geplante Bewegung, `.zoom` und `.beat` auf der Bühne, `tor.html` neu getaktet.
- [ ] **Phase 2: Der Rest der Wand.** Assist, Big Save, Best Player und Starting Six bekommen denselben Takt. Die negativ besetzten Clips bekommen nur die Annäherung. Banderole raus, wo die Bande das Ereignis trägt.
- [ ] **Phase 3: Tor sofort.** `tor-sofort.html` als Clip ohne Spielerin, mit dem vollen Umschlag-Repertoire.
- [ ] **Phase 4: Die Bandenbühne.** `band.css` und `band.js`, die ersten Vorlagen `tor-bande`, `tor-sofort-bande`, `assist-bande`, `strafe-heim-bande`, `gegentor-bande`.
- [ ] **Phase 5: Der Agent.** Rendern in Bandengrösse, Hintergrunddienst, Abspielen, gleichzeitiger Start.
- [ ] **Phase 6: Das Backoffice.** Banden-Vorlagen als eigene Gruppe mit Vorschau in Bandenform.
- [ ] **Phase 7: Die Unterkante.** Sichtbare Höhe statt fester 576, damit die AXA Arena nichts mehr abschneidet.

## Wie geprüft wird

Jede Phase wird lokal gerendert, bevor sie gilt. Der Prüfstand steht im Scratchpad: ein kleiner Server liefert den Ordner `wwwroot/animation` plus einen Beispieljob, ein Playwright-Skript lädt die Seite, wartet auf `window.clip`, spult `currentTime` ab und schiesst Einzelbilder. Das ist genau der Weg, den der Agent nimmt, und es zeigt deshalb auch, was der Agent sehen wird. Was im Browser läuft, aber beim Vorspulen stillsteht, fällt damit sofort auf. Genau so ist der Befund oben gefunden worden.
