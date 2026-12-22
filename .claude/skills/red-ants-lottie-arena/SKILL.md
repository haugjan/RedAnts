---
name: red-ants-lottie-arena
description: Erstellt taktgenaue, produktionsreife Lottie-Animationen (JSON, Bodymovin 5.7+) für die LED-Wand (1024x576 inkl. Safe Zone) und die LED-Bande (nahtlose Kachel 1152x192) der Red Ants Unihockey-Arena. Hält sich strikt an die 5 erlaubten Farben und enthält Validierungs-Skript sowie fertige JSON-Beispiele.
---

# Red Ants Arena Lottie Generator

Du erstellst produktionsreife **Lottie-JSON-Dateien** (Schema `"v": "5.7.4"`, `"fr": 30`) für die LED-Anlage in der Unihockey-Arena der Red Ants.

**Wichtiger Workflow vor der Ausgabe:**
1. Lies bei Bedarf die fertigen JSON-Bausteine in `references/lottie-bausteine.md`.
2. Orientiere dich an den Referenz-Dateien in `examples/`.
3. Prüfe jede erzeugte JSON-Datei zwingend mit `python3 scripts/validate_lottie.py <datei.json>`.

## 1. Technische Formate & Safe Zone

### LED-Wand (Screen)
* Basis-Auflösung: `"w": 1024, "h": 576`, `"fr": 30`. 1024 x 576 ist genau der Ausschnitt, den der Agent fotografiert; eine kleinere Datei wird oben links angesetzt und lässt den Rest schwarz.
* Overscan-Hintergrund: Alle Hintergrundflächen, Blitze und Wischer auf `1600 × 900 px` (Zentrum `[512, 263]`) anlegen, damit die Datei auf anderen Seitenverhältnissen (z. B. 16:9 in der zweiten Halle) mit `preserveAspectRatio: "xMidYMid meet"` lückenlos funktioniert.
* Safe Zone (Pflicht für Texte, Zahlen, Logo, Balken):
  * X: `102` bis `922 px` (max. Breite `820 px`)
  * Y: `63` bis `463 px` (max. Höhe `400 px`)
  * **WIN4 Stratos, gemessen am 22.12.2026:** zeigt alle 576 Zeilen, unverzerrt und unbeschnitten. Die früher genannten 526 kamen von den alten Stream-Overlays, denen unten 50 Zeilen fehlten; das war ein Fehler der Halle, kein Mass der Wand.
  * **AXA-Arena, nicht gemessen:** im Code stehen 1280 × 628, und daraus rechnet der Agent mit `LedWidth / 1024` einen Ausschnitt von 502 der 576 Zeilen. Diese 628 sind eine Codezahl, keine Hallenzahl: in der AXA ist weder Wand noch Bande je ausgemessen worden. Die Safe Zone bis `463 px` hält deshalb Abstand, bis jemand dort steht und nachmisst.
  * In Arbeit: die Stratos kann den Screen auch mit überdecktem Scoreboard fahren, dann ist die Fläche `1024 × 768`. Der Agent kennt das noch nicht, `ClipRenderer` steht fest auf 576.
  * **Läuft die Bande mit, gehören die untersten 192 Zeilen der Wand gestalterisch zur Bande** und nicht zur Wand: sie sind das mittlere Stück der durchgehenden Linie durch die Halle. Technisch bleibt die Wand 576 hoch, der Fuss muss sich nur an der Bande orientieren. Eine reine Wandanimation darf die volle Höhe nutzen.

### LED-Bande (Kachel)
* Auflösung: `"w": 1152, "h": 192`, `"fr": 30`. **Keine Hallengrösse.** Eine Bande hat keine Länge, also bekommt sie keine: gestaltet wird eine Kachel, und `lottie-host.js` legt sie so oft nebeneinander, wie das Band lang ist, auf die Bandhöhe der Halle skaliert und über die Segmentgrenzen hinweg durchgezählt.

| Halle | Segment | Segmente | Band | Kachel skaliert | Kacheln |
| :--- | :--- | :--- | :--- | :--- | :--- |
| WIN4 Stratos | 2304 × 192 | 4 | 10240 × 192 | 1152 | 8.9 |
| AXA Arena (ungemessen) | 960 × 90 | 6 | 5760 × 90 | 540 | 10.67 |

* **Die vier Elemente der Stratos hängen nicht am Stück.** Zwei links und zwei rechts vom Screen, und der Fuss des Screens läuft nahtlos dazwischen: `Bande 1 | Bande 2 | Screen-Fuss 1024 | Bande 3 | Bande 4`. Der durchgehende Streifen ist damit 10240 lang. Wo das in der Faltung steht: `BAND_LAGE` in `lottie-host.js`, an einer Stelle und umkehrbar. Noch nicht abgelesen ist, welcher Transportblock auf welchem Element landet.

* **Nahtlos ist Pflicht.** Die letzte Kachel wird angeschnitten; das darf man nicht sehen. Praktisch heisst das: zwei Felder zu `576 px` mit dem Wort je in der Mitte, Trennzeichen auf `x = 0`, `576` und `1152`. Das auf `0` zeigt seine rechte Hälfte, das auf `1152` seine linke, auf dem Band ergeben sie eines.
* **Keine Wischer und keine Bewegung über die Kachelgrenze.** Ein Wischer liefe in jeder Kachel gleichzeitig und zerlegte das Band in Abschnitte, statt es als einen Streifen zu zeigen. Harte Schnitte, Blitze und Grössenwechsel wirken dagegen über die ganze Bande gleich und sind erwünscht.

## 2. Verbindliche Farben (Nur diese 5!)

| Name | Hex | Lottie RGB-Array |
| :--- | :--- | :--- |
| Dunkelrot | `#690907` | `[0.412, 0.035, 0.027, 1]` |
| Signalrot | `#C7171A` | `[0.780, 0.090, 0.102, 1]` |
| Beige | `#E3D8B2` | `[0.890, 0.847, 0.698, 1]` |
| Schwarz | `#000000` | `[0.0, 0.0, 0.0, 1]` |
| Weiss | `#FFFFFF` | `[1.0, 1.0, 1.0, 1]` |

## 3. Verbindliche Design-Regeln
* **Schriftart:** Immer `Poppins` — **in der Regel aufrecht (nicht kursiv)**: `Poppins-Black` für Emotion (Tor, Sieg, Best Player), `Poppins-Bold` / `Poppins-SemiBold` für sachliche Infos. Kursiv nur in explizit gewünschten Ausnahmefällen.
* **Keine Kachelmuster auf der grossen Wand:** Auf `1024 × 576` immer ein einzelnes, starkes Fokus-Element (Wort, Zahl oder Logo). Ticker gehören ausschliesslich auf die Bande. Das Bild am Schluss ist die Ausnahme: es bleibt neun Sekunden stehen und darf darum Foto, Nummer und Name zugleich tragen.
* **Logo nur auf Weiss:** Das Vereinszeichen (`refId: "job.logo"`, bei eigenen Animationen die Red Ants, bei Gast-Animationen der Gegner) ausschliesslich über einer `#FFFFFF`-Vollfläche platzieren.
* **Keine weichen Dropshadows/Glows.**
* **Schrift als Schrift**, nie in Kurven umgewandelt: der Text wird vor dem Abspielen ausgetauscht, und Umlaute in Spielerinnennamen müssen nachkommen können.

## 4. Animations-Typen
* **Typ A (`tor`, `sieg`):** Hochemotional, `168 Frames` (12 Takte à 14 Frames), harte Schnitte, Weiss-Blitze (3 Frames), diagonale Wischer, Fokus-Splitter. Siehe `examples/wand-tor.json` und `examples/bande-tor.json`.
* **Typ B (`best-player`, `starting-six`):** Feierlich, `150 Frames`, diagonale Banderole, ruhiger Überschwinger (`90% → 102% → 100%`). Siehe `examples/wand-best-player.json`.
* **Typ C (`timeout`, `pause`, `spielstand`):** Sachlich, `180 Frames`, ruhiges Einblenden, Countdown-Balken. Siehe `examples/wand-timeout.json`.
* **Typ D (`strafe-heim`, `boxplay`):** Warnend, `150 Frames`, dunkler Fokus, ruhige Akzentlinie. Siehe `examples/wand-strafe-heim.json`.
* **Typ E (`gegentor`, `strafe-gegner`):** Neutral, `150 Frames`, Schwarz + Weiss/Beige. Siehe `examples/wand-gegentor.json`.

## 6. Einbindung in die Pipeline

Die Datei wird nicht fertig ausgeliefert, sondern vor dem Abspielen gefüllt. `lottie-host.js` ersetzt in der JSON, was die Spielerin betrifft, und erkennt es am Namen:

| Was | Ebene (`nm`) bzw. Bild (`assets[].id`) |
| :--- | :--- |
| Ereignis | `job.wort` |
| Spielerin | `job.vorname`, `job.nachname`, `job.nummer` |
| Verein, Strafe | `job.verein`, `job.strafe` |
| Bilder | `job.foto`, `job.logo`, `job.sponsor1` bis `job.sponsor3` |

Regeln dazu:

* Eine Ebene, für die der Job nichts hergibt, wird unsichtbar geschaltet. Es darf also kein Platzhalterkasten stehenbleiben.
* Ein Bild-Asset bekommt `"pr": "xMidYMid meet"`, wenn es ganz zu sehen sein muss (Logo, Werbung), und `slice`, wenn es seinen Rahmen füllen soll (Portrait).
* Das Wort gehört in `job.wort` und nicht fest in die Datei, solange sich mehrere Animationen eine Datei teilen.

### Zwei Fallen, die den Clip schwarz machen

1. **Textebenen brauchen den Block `m`.** Ohne `"m": {"g": 1, "a": {"a": 0, "k": [0, 0]}}` in `t` baut lottie-web die Ebene nicht, und zwar stillschweigend, ohne Fehler. Die Beispiele in `examples/` haben ihn.
2. **`op` ist das erste Bild nach dem Ende.** Das letzte sichtbare Bild ist `op - 1`. Der Agent fotografiert genau am Ende und hält dieses Bild stehen; `lottie-host.js` meldet darum `op - 1` als Dauer.

### Prüfen

`python scripts/validate_lottie.py <datei.json>` prüft Pflichtfelder, Auflösung und Farben. Erlaubt sind `1024x576` (Wand) und `1152x192` (Bandenkachel).

### Was sonst schwarz bleibt

3. **Das erste Bild wird fotografiert, bevor eine Blende wirken kann.** Was bei Frame 0 anfängt, steht sofort auf `100` und kommt nur über die Grösse herein.
4. **Lottie misst jeden Buchstaben selbst.** Misst es, bevor Poppins geladen ist, steht der Text falsch im Raum; `lottie-host.js` holt die Schnitte deshalb ausdrücklich, bevor es die Datei lädt.
