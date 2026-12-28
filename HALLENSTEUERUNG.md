# Hallensteuerung

Dieses Dokument legt fest, was gebaut wird, bevor gebaut wird. Es ist die Abnahmegrundlage.
Der erste Anlauf liegt als Archiv auf dem Tag `show-archiv-2026-10-15` (Branch `feature/s6-show-module`, nie auf `main`, nie auf Prod).

## Warum neu

Der erste Anlauf hat die Musikbedienung im neuen Bord nachgebaut, statt das bestehende Soundboard zu verwenden. Daraus folgten die Fehler im Betrieb: eine erfundene dritte Registerkarte, Musik, die Sekunden nach dem Klick startet, und ein sichtbarer Audio-Player, den das Soundboard nie hatte. Ursache waren zwei Festlegungen, die nie hinterfragt wurden: kein JavaScript im neuen Modul, und das Bord bildet alles ab, auch die Musik.

## Der Agent

Ein lokal laufendes Programm auf dem Rechner in der Halle. Er ist die Zentrale und läuft vollständig ohne Internet weiter.

- Sendet Befehle an die **LED-Wand** (sedna, TCP 27182), an **vMix** (TCP-API) und an **grandMA3** (OSC über UDP, Standard 8000) für die Moving Heads.
- Empfängt das Signal der **Matchuhr**: iCast über UDP und Bodet ScorePad über TCP, dazu der Suchlauf, der Sender, Port, Transport und Codierung selbst erkennt.
- Nimmt Befehle eines **lokalen Companion-Moduls** entgegen und meldet ihm laufend Farben, Symbole und Beschriftungen der Tasten.
- Hostet die **Matchuhr als Webseite** für einen TV-Screen.
- Hostet das **Bord**.
- **Zwischenspeicher**: die Musikstücke aus dem Blob Storage liegen lokal, damit sie ohne Netz und ohne Wartezeit starten.
- **Ohne Internet**: zuletzt geholte Hallenkonfiguration, Spielkonfiguration und Musik bleiben nutzbar, Bord, Uhr, vMix, LED und Streamdecks laufen weiter. Sobald die Verbindung zurück ist, gleicht er ab.

## Hallenkonfiguration

Es gibt n Hallen. Jede Halle legt fest:

- **Schnittstellen**: Musik (immer vorhanden), LED-Wand, vMix, Matchuhr inklusive Typ (iCast, Bodet ScorePad). Oberseen ist Bodet.
- **Streamdecks**: welche vorhanden sind und in welcher der beiden Grössen (Mk2 5 × 3, XL 8 × 4). Jedes Deck hat seine **eigene Startseite**, die Unterseiten teilen sich alle Decks derselben Grösse.
- **Tasten** je Deck und Seite.
- **Seiten**, hierarchisch verschachtelt.

Regeln für jede Seite:

- **PANIC** liegt fix auf jeder Seite und beendet alles.
- Jede Unterseite hat einen **Zurück**-Knopf eine Ebene höher.
- Eine Aktion kann so definiert sein, dass sie nach dem Ausführen **automatisch auf die Hauptseite** zurückspringt.

Gepflegt wird das im **Umbraco-Backoffice unter dem Reiter „Show“**, mit einer Unterseite für die Musik.

## Das Bord

Das Bord bildet die Matchuhr ab und darunter alle Streamdecks, die für diese Halle konfiguriert sind, Taste für Taste, mit denselben Farben, Symbolen und Beschriftungen. Alles ist auch auf dem Bord bedienbar.

- **Lokal beim Agenten**: die volle Halle.
- **In der Cloud**: dasselbe Bord, dort aber nur für Hallenkonfigurationen, die ausschliesslich Musik abspielen (Beispiel Oberseen, bedient am iPad).
- **Zugang mit Passwort**, lokal wie in der Cloud.
- Eine Halle ohne physisches Streamdeck bekommt trotzdem ein Deck mit einer Grösse konfiguriert, damit das Bord weiss, wie viele Tasten es zeigt.
- **Kacheln passen sich der Bildschirmgrösse an**: das Raster behält Zeilen und Spalten des Decks, die Kacheln wachsen mit dem Fenster. Die Beschriftung wird so gross wie möglich gesetzt und nie abgeschnitten, sie verkleinert sich erst, wenn sie sonst nicht mehr in die Kachel passt. Auf dem Streamdeck selbst rechnet der Agent dasselbe beim Erzeugen des Tastenbildes.

### Spielkonfiguration auf dem Bord

Auf dem Bord, nicht im Admin:

1. Spiel von der **swissunihockey-API** laden.
2. Oder eine **Spielkonfigurationsdatei** einlesen.
3. Danach ist alles **überschreibbar**, insbesondere Kommentatoren, Schiedsrichter, Teamnamen, **Teamkürzel**, **Teamfarbe für Heim und Gast**, Kader, Aufstellung und Topscorer.

Teamkürzel und Teamfarbe gehen an vMix und an die LED-Wand, sie bestimmen also, wie Scoreboard und Einblender aussehen. Beide sind je Spiel einstellbar, die Halle gibt nur den Vorschlag für die Heimmannschaft vor.

Der Eintrag `00=` aus der Spielkonfigurationsdatei ist der **Topscorer** der Mannschaft; die Nummer 00 wird nie als Rückennummer vergeben. Beim Einlesen gilt:

- **Der Name steht im Abschnitt auch mit der echten Nummer** (so macht es der Generator von TCunihockey): die echte Nummer gilt, der Kader bekommt keine 00, und `00` in Aufstellung, Linie oder Torhüterliste wird zu dieser Nummer.
- **Der Name steht nur als `00=`** (so macht es der Generator von unihockey.live, er ersetzt die echte Nummer): die Spielerin bleibt als 00 im Kader, damit sie wählbar ist. Erfunden wird nichts.

Auf den Tasten der Spielerliste trägt sie in beiden Fällen **„Topscorer"** statt einer Nummer. An vMix geht die 00, weil dort das entsprechende Logo erwartet wird; an die LED-Wand geht ihre echte Nummer, und **ohne echte Nummer bleibt sie auf der LED-Wand aus** — eine Playlist `STR_RA_00` gibt es nicht. Eine von Hand gesetzte Wahl überlebt ein erneutes Laden des Spiels.

**Ohne saubere Angaben lässt sich das Spiel nicht speichern.** Die Maske `⚙ Spiel` prüft je Mannschaft mit Kader:

| Lage | Meldung |
|---|---|
| Eine Spielerin steht noch als `00` im Kader | „… ist als 00 erfasst. Bitte die echte Rückennummer eintragen." |
| Kein Topscorer gewählt | „Topscorer fehlt. Bitte auswählen." |
| Gewählte Nummer steht nicht im Kader | „Topscorer mit Nummer … steht nicht im Kader." |

Die erste Meldung kommt vor der zweiten: zuerst die Nummer nachtragen, danach den Topscorer bestätigen. Eine Mannschaft ganz ohne Kader wird nicht geprüft.

### Schnell am Spiel, ruhig beim Aufruf

Das Spielgeschehen und die Aufrufe des Speakers sind getrennt, weil zwischen Tor und Aufruf Minuten liegen können und das Spiel längst wieder läuft.

**Während des Spiels** — schnell, ohne Nachfragen:

```
Tor drücken      → Musik und Einblender Tor         sofort
Schützin wählen  → sie erscheint auf vMix           sofort
                 → zurück auf der Startseite
```

Das gilt für **Heim und Gast** gleichermassen. Auf die LED-Wand geht dabei niemand.

**Wenn der Speaker so weit ist** — über die Taste `Spieler (LED)`:

```
Spieler (LED) → Tor · Assist · Strafe · Opening → Spielerin wählen → auf die LED-Wand
```

Nach jeder Spielerin bist du zurück bei der Wahl `Tor · Assist · Strafe · Opening`, kannst also direkt die nächste aufrufen — etwa zuerst die Schützin unter „Tor", dann die Vorlage unter „Assist".

**Beim Opening bleibst du auf der Spielerliste**, damit du beim Einlauf Spielerin für Spielerin durchgehen kannst, ohne jedes Mal neu zu wählen.

Es gibt kein Zeitlimit mehr. Die alte Sprecherseite, die nach drei Minuten verfiel und das Deck solange blockierte, ist weg.

### Welches Bild auf der LED-Wand

Nach der Spielerinnenwahl hängt es davon ab, was die Taste war:

| Taste | LED-Wand |
|---|---|
| Tor | `STR_RA_<Nr>` — die Tor-Animation |
| Assist | `STR_RA_EIN_<Nr>` — nur das Bild |
| Best Player, Starting Six, Strafe, Name | `STR_RA_EIN_<Nr>` — nur das Bild |

Hat die Halle eine eigene Vorlage `spielerin`, gilt die für alle Fälle. Fehlt auch `einlauf`, geht ausser beim Tor nichts hinaus und das Bild der Taste selbst bleibt stehen. Gästespielerinnen kommen nie auf die LED-Wand.

### Teamlogos in den Einblendern

Die Logos kommen aus dem **Bildordner der Halle** (`⚙ Halle`), eine Datei je Teamkürzel: `RAW.png`, `BEBU.png`. Dasselbe Verzeichnis versorgt die Uhr oben, den Resultatbalken unten und die Einblender für Coach, Timeout, Best Player und Spielerin. Fehlt der Ordner, bleiben die Bildflächen leer, der Rest wird trotzdem angezeigt. Fehlt nur eine Datei, bleibt dieses eine Logo leer — der Dateiname ist das Kürzel in Grossbuchstaben, Leerzeichen werden zu `_`.

### Hallen ohne Spielerinnen

Jede Halle sagt unter `⚙ Halle` → Angebot, ob sie **mit Spielerinnen** arbeitet. Ohne sie fragt keine Taste mehr nach einer Person:

| Taste | mit Spielerinnen | ohne Spielerinnen |
|---|---|---|
| Tor, Strafe, Best Player | Musik und Einblender, danach die Spielerliste | nur Musik und Einblender |
| Spielerin (LED), Starting 6 | öffnet die Auswahl | verschwindet, sofern die Taste sonst nichts tut |
| Best Player **Gast** | sendet den Einblender direkt | sendet den Einblender direkt |

Eine Taste bleibt also stehen, solange sie ohne Spielerwahl noch etwas zu tun hat — Musik oder LED-Vorlage. Eine Taste, die ausschliesslich der Auswahl dient, wird ausgeblendet, wie jede Taste ohne ihr Gerät.

**Best Player Gast** fragt grundsätzlich nie nach einer Person, auch nicht in einer Halle mit Spielerinnen: der Druck spielt die Befehlsfolge der Taste und blendet den Best-Player-Titel mit der Gästemannschaft ein. Bei uns wird kein Gast namentlich gewürdigt, und die LED-Wand zeigt ohnehin nur eigene Spielerinnen.

### Hallen ausblenden

Eine Halle, die du gerade nicht brauchst, blendest du unter `⚙ Halle` → Sichtbarkeit aus, statt sie zu löschen. Sie bleibt mit allen Einstellungen erhalten und im Backoffice bearbeitbar, erscheint aber nicht mehr in der Hallenauswahl beim Start des Bords.

## Licht (grandMA3)

In der Stratos kommen vier Moving Heads dazu. Sie hängen an **grandMA3 onPC** auf dem Regie-Notebook; der Agent spricht nicht mit den Scheinwerfern, sondern schickt grandMA3 Befehle seiner Kommandozeile per **OSC über UDP** (Adresse `/cmd`, Standardport 8000). Die Lichtstimmungen baut der Lichttechniker in grandMA3 als Sequenzen; der Agent ruft sie nur auf. Damit ändert sich am Agenten nichts, wenn Modell, Patch oder Stimmungen wechseln.

- **Halle**: `⚙ Halle` → Angebot → *Lichtshow*, darunter grandMA3 Host, OSC Port, OSC Präfix und der Befehl für das **Grundlicht**.
- **Tastenbefehle**: `Licht: grandMA3-Befehl` (`licht.befehl`) schickt den Text des Schritts, zum Beispiel `Go+ Sequence "Tor"`; `Licht: Grundlicht` (`licht.grund`) schickt den Grundlicht-Befehl der Halle. Eine Taste kann so in derselben Folge Musik, Einblender, LED und Licht auslösen.
- **PANIC** schickt das Grundlicht mit. Ist keins eingetragen, bleibt das Licht, wie es ist.
- **Ohne Lichtshow** in der Halle werden Licht-Schritte übersprungen, und eine Taste, die nur Licht macht, verschwindet.
- **Einrichtung in grandMA3**: Menu → In & Out → OSC → *Enable Input*; in einer Zeile Port und Präfix wie im Backoffice, Modus UDP, *Receive Command* auf Yes. Als Host die IP der Schnittstelle, die grandMA3 verwendet. Zum Prüfen *EchoInput* einschalten, dann zeigt der System Monitor jeden Befehl.
- **Ausgabe**: grandMA3 onPC gibt nur mit angeschlossener MA-Hardware (DMX-key, Node oder Wing) DMX aus. Ohne sie nimmt grandMA3 die Befehle an, die Scheinwerfer bleiben aber stehen.
- UDP meldet nichts zurück: der Zustand „Licht“ auf dem Bord sagt nur, was zuletzt geschickt wurde.

## Matchuhr

Die Matchuhr ist die Quelle der Wahrheit für **Zeit, Spielstand, Drittel und laufende Strafen**. Der Spielstand kommt also nicht mehr von Hand, sondern aus dem Telegramm.

- Die Uhr **zählt immer aufwärts**.
- Verlängerung und Penaltyschiessen sind Abschnitt `4` und `5` im Telegramm, Beschriftung „Verlängerung“ und „Penaltyschiessen“.
- Den **Scoreboard-Einblender in vMix schreibt der Agent** aus dem Uhrtelegramm.
- Die Uhr-Webseite zeigt Zeit, Stand, Drittel, Teams und Logos.

## Musik

Technisch **eins zu eins wie das heutige DJ-Bord**: der Song startet in der Klick-Geste, vorgeladen, ohne Netzrunde, ohne sichtbaren Player.

- **Einzelstücke oder Playlists**, sequenziell oder zufällig.
- Jedes Stück mit **Cue-Start und Cue-Ende**.
- Verwaltet unter **Show, Musik**: eine Liste mit Name, Stücken und Zufall, dazu Hochladen und Spotify. Welche Taste welchen Eintrag spielt, steht unter **Decks**.
- **Steuerung**: Stopp, Fade-out, nächstes Stück, vorheriges Stück, Pause und Weiter.
- **Laufanzeige** mit Titel, Interpret und Restzeit, die laufende Taste ist erkennbar.
- **Langer Druck** auf eine Playlist öffnet die Einzelauswahl der Songs.
- **Spotify** nur im Cloud-Bord, lokal beim Agenten nicht.
- Die Musik läuft auf dem Gerät, das das Bord anzeigt, beziehungsweise auf dem Agenten.

## Tasten

### Frei definierbare Tasten

Eine Taste führt eine **Abfolge vordefinierter Befehle** aus, zum Beispiel Musik auslösen, dann etwas in vMix einblenden, dann auf der LED-Wand.

### Feste Spezialtasten

Verhalten fest, Position frei wählbar.

| Taste | Verhalten |
|---|---|
| **Tor Heim** | Spielt Musik (Song konfigurierbar), blendet auf der LED-Wand ein (konfigurierbar), öffnet die Spielerliste der Heimmannschaft inklusive **Eigentor** und **Topscorer**. Nach der Wahl geht die Spielerin an vMix und an die LED-Wand, in der Farbe und mit dem Kürzel der Mannschaft. Unten zeigt ein toter Knopf mit schwarzem Hintergrund an, dass gerade ein Tor gewählt wird. |
| **Tor Gast** | Wie Tor Heim, mit der Gästemannschaft. |
| **Strafe Heim** | Wie Tor Heim, aber zwischen Taste und Spielerwahl kommt die Strafenseite: 2', 2'+2', 10', Spieldauer. |
| **Strafe Gast** | Wie Strafe Heim, mit der Gästemannschaft. |
| **Best Player Heim / Gast** | Wie Tor, ohne Musik und ohne Eigentor. |
| **Einblender an/aus** | Zeigt rot, wenn etwas eingeblendet ist, sonst grün, und schaltet auf Knopfdruck um. |
| **Uhr an/aus** | Zeigt, ob die Uhr eingeblendet ist, und schaltet um. |
| **Musik an/aus** | Zeigt, ob Musik läuft, und schaltet sie aus. |
| **Automodus Pausenmusik** | Zeigt, ob der Automodus an ist, und legt die Playlist fest. Automodus heisst: solange die Uhr zwischen 00:00 und der Drittelsdauer steht, läuft bei einem Spielunterbruch automatisch Musik. Vor dem Spiel und nach Ablauf des Drittels nicht. |
| **Starting 6** | Öffnet eine Unterseite mit den sechs Spielerinnen. Ein Weiter-Knopf oder ein Klick auf eine Spielerin blendet sie in vMix als Starting Six ein, wahlweise auch auf der LED-Wand, dort nur für die Heimmannschaft. Die gerade gezeigte Spielerin leuchtet. |
| **Starting 6 Gast** | Die Gästemannschaft hat keine Spielerliste auf der LED-Wand. Die Taste stellt stattdessen das Logo des Gastes auf die LED-Wand. |
| **Logo Gast** | Trägt das Logo und das Kürzel der Mannschaft, die im geladenen Spiel als Gast steht, und stellt dieses Logo auf Knopfdruck auf die LED-Wand. Der Agent erkennt die Mannschaft an ihrer swissunihockey-Team-ID, sonst am Namen, und startet die Vorlage `gast-…`. Ist der Gast nicht hinterlegt, zeigt die Taste „⚙ Spiel“ und lässt sich nicht drücken. |
| **Musiksteuerung** | Je eine Taste für Stopp, Fade-out, nächstes Stück, vorheriges Stück und Pause. |

### Weitere Einblender

Als frei platzierbare Tasten verfügbar, weil sie heute im Einsatz sind:

- **Coach**, **Timeout**, **Aufstellung** und **Spieler** (nur Name) je Mannschaft.
- **Kommentatoren**, **Schiedsrichter**, **Opener**, **Resultat**, **Highlight**.
- **Meldungen**: Störung Technik, Video, Audio, dazu die vordefinierten Kommentartexte.
- **Zuschauerzähler**: +100, +10, +1, −1, −10, −100 und „Anzeigen“.
- **Teamlogos**: eine Seite des XL-Decks mit je einer Taste pro Mannschaft der Gruppe, die das Logo auf die LED-Wand stellt (`led:logo` für die Red Ants, `led:gast-…` für die Gäste). Die Logos stehen zusätzlich als Icons `team-…` für jede beliebige Taste zur Verfügung.
- **Anzeigen**: Spielzeit, Drittel, Stand (beide Zahlen auf einer Taste, `3:1`), Stand Heim und Stand Gast einzeln, sowie „Auf Sendung“. Der Stand auf einer Taste spart den Platz, den zwei getrennte Anzeigen brauchten.

### In vMix

Die echten L-UPL-Einblender mit vollständiger Feldzuordnung, das Scoreboard inklusive Strafboxen, Teamlogos und die Overlay-Kanäle. Dazu **Teamkürzel und Teamfarbe je Mannschaft** aus der Spielkonfiguration.

### Die Uhr bleibt

Animationen laufen als **Overlay** über dem Spielmodus: ihr sedna-Befehl endet auf `-o`. Die Hauptplaylist (`spiel-nla`, `spiel-u21`) läuft darunter durch und wird nie gestoppt, deshalb bleibt die Uhr während Tor, Strafe, Best Player, Starting 6 und den Gastlogos sichtbar. Ohne `-o` ersetzt die Animation die Hauptplaylist und nimmt die Uhr mit — in der Halle gemessen: `start playlist -n "STR_RA_TOR"` nimmt die Uhr weg, derselbe Befehl mit `-o` nicht. **Pause und Intro laufen ebenfalls als Overlay**, seit in der Halle gemessen wurde, dass sie sonst Uhr *und* LED-Bande mitnehmen: beide hängen an der Hauptplaylist, und wer die ersetzt, löscht sie. Als Overlay bleiben Uhr und Bande darunter sichtbar, das Pausenbild legt sich darum herum.

Nur echte Vollbilder bleiben ohne Flag — Pausenloop, Pausenspiel, Sponsoren, LIDL, Mobiliar. Sie sind selbst das Hauptbild und nehmen Uhr und Bande bewusst mit.

**Nach Pause und Intro muss das Overlay wieder weg**, sonst liegt das Bild über dem Spiel. Das macht PANIC, oder eine Taste mit dem Befehl „LED-Playlist stoppen".

Die Uhr auf der LED-Wand wird **nie** ausgeblendet. PANIC hält die Musik an, nimmt die vMix-Einblender weg und setzt die LED-Wand zurück: es stoppt das **Overlay** und startet darunter wieder das **Standardbild der Halle**. Die Hauptebene wird dabei nie gestoppt, nur neu besetzt — und weil genau diese Playlist die Uhr trägt, bringt PANIC die Uhr zurück, statt sie zu gefährden. Fehlt der Halle die Vorlage, bleibt die Hauptebene unangetastet und nur das Overlay verschwindet.

Das Standardbild stellst du je Halle ein (`⚙ Halle` → LED-Wand → Standardbild): `spiel-nla` für L-UPL, `spiel-u21` für U21. Ohne Auswahl gilt `spiel-nla`.

Auch das Scoreboard in vMix bleibt stehen. Es verschwindet einzig über die feste Funktion **Uhr an/aus**, nicht über PANIC und nicht über das Ausblenden aller Einblender. Diese Taste wirkt **ausschliesslich auf vMix**: sie erreicht die LED-Wand nicht und kann die Uhr dort weder ein- noch ausschalten. Keine Taste und kein Ablauf nimmt die Uhr von der LED-Wand.

## Was entfällt

- **Uhrsteuerung vom Deck** (−1 s, +1 s, Start/Stop): die Hallenuhr ist die Quelle, sie wird am Zeitnehmertisch bedient.
- **Standkorrektur auf dem Deck**: der Stand kommt aus dem Telegramm, korrigiert wird an der Uhr.
- **Drittel setzen und Penaltys zurücksetzen**: beides steht im Telegramm.

## Abnahmekriterien

| Kriterium | Messung |
|---|---|
| Musik startet ohne spürbare Verzögerung | Start in der Klick-Geste, vorgeladen, auch ohne Internet |
| Keine fremde Oberfläche | Das Bord zeigt die Decks eins zu eins, keine zusätzlichen Reiter |
| Uhr | Zeit auf dem Bord höchstens eine Sekunde hinter der Hallenuhr |
| Einblender | Die echten L-UPL-Vorlagen, Felder stimmen mit vMix überein |
| Deck | Vollständiger Torablauf und Starting 6 |
| Netzausfall | Agent, Bord, Uhr, vMix, LED und Musik laufen weiter |
| Nichts geht verloren | Soundboard und Ticketing in Prod bleiben unberührt |

## Etappen

Jede Etappe wird lokal vorgeführt, von dir abgenommen, erst dann folgt die nächste.

1. **Gerüst**: Agent auf dem Hallen-PC, Hallenkonfiguration im Backoffice, Konfiguration lokal zwischengespeichert.
2. **Matchuhr**: iCast und Bodet, Suchlauf, Uhr-Webseite, Scoreboard in vMix.
3. **Bord und Decks**: Seiten, Tasten, Spiegelung, Companion-Modul, Spielkonfiguration laden und bearbeiten.
4. **Spezialtasten**: Tor, Strafe, Best Player, Starting 6, Zustandstasten.
5. **Musik**: Technik des DJ-Bords, lokaler Zwischenspeicher, Automodus.
6. **LED**: sedna-Anbindung und Vorlagen.
7. **Cloud-Bord** für Hallen, die nur Musik spielen.

## Companion

Ein **universelles Modul** für alles: Hallensteuerung und Musik, Halle mit und ohne Agent. Das bisherige DJ-Modul wird davon abgelöst.

- Companion führt mehrere Streamdecks als eigene Oberflächen. Weil jedes Deck seine eigene Startseite und seinen eigenen Stand in der Seitenfolge hat, wird **je Deck eine Modulinstanz** eingerichtet, die auf dieses Deck zeigt.
- Je Taste gibt es die Aktion „Taste drücken“ mit der Tastennummer und die Rückmeldung mit derselben Nummer, dazu ein fertiges Preset je Nummer. Die Zuordnung wird einmal gemacht und nie mehr angefasst.
- Was die Taste zeigt und was sie tut, entscheidet allein die Hallenkonfiguration. Das Modul kennt nur Nummern.
- Zusätzlich enthält das Modul die Musiksteuerung (Stopp, Fade-out, nächstes und vorheriges Stück, Pause) und die Seitennavigation.

## Stand vom 25.10.2026

Alle sieben Etappen sind gebaut, die Tests sind grün, und seit dem 20.10.2026 läuft die Hallensteuerung auf `main` und damit auch auf prod.

- **Hallenkonfiguration** im Backoffice unter „Show”: Angebot, Geräte, Einblender, LED-Vorlagen, Decks mit Seiten und Tasten.
- **Hallenkonfigurationen**: sechs Konfigurationen werden beim Start angelegt, jede mit eigenem Agent-Schlüssel, damit sich zwei Hallen nicht gegenseitig die Musik stoppen.
  - `win4` WIN4 Stratos: Sound, Matchuhr iCast auf UDP 50085, vMix, LED-Wand; Decks XL und Mk2.
  - `win4-sound` WIN4 nur Sound: nur Soundboard, auch im Netz unter /bord bedienbar; ein Bord-Deck.
  - `win4-livestream` WIN4 nur Livestream: vMix und Matchuhr iCast, kein Sound, keine LED, keine automatische Pausenmusik; nur das XL-Deck.
  - `oberseen` Oberseen iPad: nur Sound, im Netz bedienbar.
  - `oberseen-notebook` Oberseen Notebook: Sound und Matchuhr Bodet ScorePad über TCP 4001.
  - `rennweg-ipad` Rennweg iPad: nur Sound, im Netz bedienbar.

  Im Netz unter /bord erscheinen nur die Hallen, die ausschliesslich Musik anbieten: win4-sound, oberseen und rennweg-ipad.
- **Decks gelten für alle Hallen**: die Decks liegen seit dem 20.10. in einer gemeinsamen Bibliothek (`Show:Decks`), die Halle wählt daraus aus. Einmal in der Bibliothek, fasst der Seeder ein Deck nicht mehr an.
- **Deck-Modell**: Seiten statt fester Kontexte, Tastenarten leer, Musik, Befehlsfolge, feste Funktion, Seite, Anzeige; PANIC und Zurück liegen je Deck fest; eine Taste kann nach dem Druck auf die Startseite zurückspringen.
- **Feste Funktionen**: Tor Heim/Gast, Strafe mit 2', 2'+2', 10' und Spieldauer, Best Player, Spielerin, Starting 6, Logo Gast, Zuschauerzähler, die Zustandstasten (Einblender, Uhr, Musik, Automodus) und die Musiksteuerung. Ihre Musik und LED-Vorlage steht als Befehlsfolge auf derselben Taste und ist im Backoffice unter Show > Decks änderbar; sie läuft beim Druck, bevor die feste Funktion übernimmt.
- **Auf Sendung**: nach der Spielerwahl zeigt eine tote Taste, was gerade eingeblendet ist (z. B. „Tor / 7 Nina Muster"); als Tastenart „Anzeige" lässt sich das auf jedes Deck legen.
- **Musik**: bleibt im Soundboard und ist eine flache Liste. Die Hallensteuerung liest die Befehle über einen Port, das Bord spielt sie mit dem Player des Soundboards, ohne sichtbaren Player und ohne Netzrunde. Welche Taste welchen Eintrag spielt, steht unter Show > Decks.
- **vMix-Titel und LED-Vorlagen** gelten für alle Hallen zusammen (Show > vMix-Titel, Show > LED-Vorlagen), dazu der Freitext-Einblender über die Befehlsfolge `vmix.text`.
- **Scoreboard**: der Agent schreibt Zeit, Stand, Drittel und die Strafboxen aus dem Uhrtelegramm direkt nach vMix.
- **Agent**: meldet sich an der Cloud an, hält die Konfiguration lokal, lädt die Musikstücke in einen Zwischenspeicher und bedient sie offline unter `/dj/sound/...`, serviert Bord, Matchuhr und Spielmaske, spricht vMix und die LED-Wand.
- **Bord**: identisch lokal und in der Cloud, zeigt alle Decks der Halle nebeneinander auf einer Seite, spiegelt jedes Deck Taste für Taste. Die Kacheln wachsen mit dem Fenster und haben alle dieselbe Grösse je Deck.
- **Nur ein Bord spielt**: die Halle merkt sich, welches Bord zuletzt bedient wurde. Startet ein zweites Bord ein Stück, verstummt das erste; Stopp, Fade, Pause und Vor wirken in jedem offenen Bord derselben Halle.
- **Zurück-Taste nur auf Unterseiten**: auf der Startseite ist der Platz der Zurück-Taste frei für eine normale Taste, auf Unterseiten wird derselbe Platz automatisch zu Zurück.
- **Mk2 der Halle WIN4**: Startseite mit „Vor/Nach Spiel / Pause“, „Special Situations“, Spielunterbruch, Automodus und der Musiksteuerung; darunter je Liga eine Dreiergruppe aus Vor Spiel, Pause und Nach Spiel. Seit dem 25.10. hängt auch **1. Liga** dort (eigene Seite mit Vor Spiel, Pause und Nach Spiel), und **Time Out** und **Penalty** liegen auf „Special Situations“. Das ergänzt eine einmalige Nachführung, die sich in den Einstellungen merkt, dass sie gelaufen ist; spätere Änderungen im Backoffice bleiben unangetastet.
- **Spielkonfiguration**: die Taste „⚙ Spiel“ öffnet im Cloud-Bord die Maske direkt auf der Seite und im Bord des Agenten dieselbe Maske lokal unter `/spiel`. Die lokale Maske läuft **ohne Internet**: sie schreibt in die Kopie des Agenten und schickt die Änderung in die Cloud, sobald der Hub wieder steht; ein neueres Spiel aus der Cloud gewinnt. Ein anderes Spiel laden (swissunihockey, Datei, von Hand) bleibt in der Cloud.
- **Zuschauerzähler**: die Taste zählt in das laufende Spiel, der Agent hält die Zahl lokal und meldet sie über den Hub. Im Backoffice listet Show > Spiele alle Spiele mit ihrer Zahl, dazu Summe und Schnitt.
- **Matchuhr**: iCast über UDP und Bodet ScorePad über TCP (der Agent hört auf dem Port, die Uhr verbindet sich); Rahmen mit SOH/STX/ETX und LRC, Zeit, Stand, Drittel, beide Strafboxen und die Nummern der bestraften Spielerinnen.
- **Spielerin an die LED-Wand**: die Auswahl im Tor-, Strafen-, Best-Player- und Spielerin-Ablauf geht nach vMix und mit der Vorlage „spielerin“ auch an sedna; LED-Vorlagen kennen dieselben Platzhalter wie die Einblender. Fehlt „spielerin“, geht beim **Tor** die nummerierte Vorlage „tor“ raus und bei Assist, Best Player, Starting 6 und Strafe die Vorlage „einlauf“ — das Bild der Spielerin ohne Toranimation. Fehlt auch „einlauf“, bleibt ausser beim Tor die Animation stehen, welche die Taste selbst gestartet hat.
- **Companion**: ein universelles Modul, je Deck eine Instanz, Presets je Tastennummer, Musiksteuerung und PANIC.
- **Zurück trägt den Seitentitel**: auf einer Unterseite ist die Zurück-Taste zweigeteilt, oben schwarz mit dem Namen der Taste, über die die Seite geöffnet wurde, unten grün mit „Zurück“. Dieselbe Unterseite lässt sich von mehreren Tasten aus öffnen; der Titel zeigt den Weg, und Zurück führt auf die zuletzt offene Seite, nicht auf eine fest eingetragene Elternseite.
- **Zwei feste Deck-Grössen**: Streamdeck Mk2 (5 × 3) und Streamdeck XL (8 × 4). Die Grösse wird beim Anlegen gewählt und lässt sich danach nicht mehr ändern; sie entscheidet auch, welche Decks sich die Seiten teilen.
- **Seiten gehören dem Raster, nicht dem Deck**: wer eine Unterseite anlegt oder ändert, tut das für jedes Deck mit gleich vielen Tasten (`Show:Sheets`, je Raster ein Satz). Nur die Startseite bleibt beim einzelnen Deck, deshalb zeigen zwei Decks desselben Rasters verschiedene Einstiege auf denselben Unterseiten. Die einmalige Umstellung hat die Seiten aus den Decks gehoben: gleiche Kennung und gleicher Inhalt wurden zu einer Seite, unterschiedlicher Inhalt blieb doppelt und trägt den Decknamen im Seitennamen. Der Stand davor liegt als `Show:DecksBeforeSharing` in den Einstellungen.
- **Tasten richten sich nach der Halle**: dasselbe Deck läuft in mehreren Hallen. Eine Befehlsfolge führt nur die Schritte aus, die die Halle anbietet (eine Taste mit Ton und vMix spielt in einer reinen Soundhalle einfach nur den Ton, ohne Fehler). Eine Taste, die ohne ihr Gerät nichts tun kann, wird ausgeblendet: feste Funktionen mit Einblender brauchen vMix, die Musiksteuerung braucht Ton, der Automodus Pausenmusik zusätzlich die Matchuhr, und Anzeigen mit Zeit, Drittel oder Stand brauchen die Matchuhr.
- **Passwort**: das Bord hängt an `Show:BoardPassword`, das die Pipeline aus dem GitHub-Secret `SHOW_BOARD_PASSWORD` in die App-Service-Einstellungen schreibt. Fehlt es, bleibt das Bord ausserhalb von Development zu (503) statt offen. Das Bord des Agenten hört nur auf `localhost`; `bind` im `agent.json` bringt es ins Hallennetz, aber nur zusammen mit `boardPassword`, sonst bleibt der Agent auf localhost. Die Maske `/spiel` hängt am selben Passwort.

## Offene Punkte

1. **Bodet in der Halle messen**: das Protokoll ist nach dem Handbuch gebaut und mit den dokumentierten Rahmen getestet, aber noch an keiner echten ScorePad in Oberseen gehört. Beim ersten Spiel dort den Rohlog (`/status`) ansehen.
2. **Sofortige Automatik braucht ein Signal, das iCast nicht sendet**: das Handbuch (Scoreboard Handball 2.0) listet alle Felder, ein Flag „Uhr läuft" ist nicht dabei; die beiden letzten Flags melden nur das Ende der Spielzeit und des Timeouts. Die Uhr sendet zwar zehnmal pro Sekunde, die Zeit selbst wechselt aber nur im Sekundentakt. Die Pausenmusik startet deshalb im Mittel nach einer halben Sekunde, in der letzten Minute (Zehntel) nach etwa einer Viertelsekunde. Beim Bodet ScorePad ist noch offen, ob das Attribut-Byte der Nachricht den Stillstand meldet.
3. **Spielerliste im Cloud-Bord**: die Spielerwahl läuft über den Agenten, ohne Agent zeigt das Bord die Seite nicht.
4. **Die 00 an vMix ist am Scoreboard geprüft, nicht an jedem Einblender**: dass vMix beim Topscorer das Logo statt der Nummer zeigt, ist mit einer echten Wahl auf dem Streamdeck bestätigt. Ob jeder weitere Titel dieselbe Erwartung hat, zeigt das erste echte Spiel.
