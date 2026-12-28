# RedAnts Show-Agent

The hall agent is the local half of the Show module: a headless .NET service on the streaming notebook that executes what the cloud (`show.redants.ch`, module `RedAnts.Show`) has configured for its hall. It talks to the devices that are only reachable in the hall and reports back.

| Direction | What |
|---|---|
| Cloud → agent | `Sync` (hall settings, scenes, active game), `Run` (scene id plus arguments), `Panic`, `Press` (deck and key number) and `View` (the live deck of one layout, answered by the agent) over the SignalR hub `/hubs/halle` |
| Agent → cloud | `Report(kind, json)`: `status` (lamps for vMix, Uhr, LED plus details), `score`, `clock`, `deck`, `overlay`, `sound`, `log` |
| Agent → vMix | scoreboard fields from the hall clock, overlay titles for scenes (TCP 8099, `SetText`/`SetColor`/`SetImage`, `OverlayInput<n>In/Out`) |
| Agent → LED wall | sedna presenter commands (TCP 27182), templates per event from the hall settings |
| Agent → grandMA3 | command-line commands as OSC `/cmd` messages over UDP (default 8000, optional prefix), for the moving heads in the Stratos |
| Hall clock → agent | iCast telegrams on UDP 50085 (the clock broadcasts, sedna listens there too) (UTF-32 BE) or a Bodet ScorePad on TCP 4001, both documented below; manual score fallback on the deck when no telegram arrives |
| Companion → agent | the fixed 32-key deck: `GET /deck/view?since=`, `GET /deck/image?key=`, `POST /deck/press/{1..32}` on `http://localhost:5150` (Companion module `companion-module-redants-halle`) |

Music never runs on the agent: `sound.*` steps are reported to the cloud, the DJ board in the browser plays them.

## Installation in der Halle auf einen Blick

Das Programm heisst **Red Ants Board** (intern weiterhin Show-Agent). Einmal pro Notebook installieren, danach reicht ein Doppelklick.

1. **Installieren:** PowerShell öffnen, die Zeile unter [Board starten](#board-starten) einfügen und Enter drücken. Danach liegt auf dem Desktop genau eine Verknüpfung **„Red Ants Board"** mit dem Ameisen-Icon.
2. **Halle wählen:** Der Browser öffnet `http://localhost:5150/bord` und fragt als Erstes **„Welche Halle?"**. Beim allerersten Mal will er einmal das **Bord-Passwort** (dasselbe wie für `show.redants.ch/bord`); danach zeigt er alle Hallen aus dem Backoffice als grosse Buttons. **Ein Klick** verbindet das Board mit der Halle, den Agent-Schlüssel holt es selbst aus der Cloud. Die zuletzt benutzte Halle ist rot umrandet.
3. **Bord benutzen:** Nach dem Klick erscheint das Bord. Das PowerShell-Fenster offen lassen, solange die Show läuft.
   Die **Matchuhr** läuft zusätzlich auf Port 80: `http://localhost/` (oder `/uhr`), zum Beispiel als Browser-Input in vMix. Ist Port 80 belegt, meldet das Board das im Fenster und die Uhr bleibt unter `http://localhost:5150/uhr`. Anderer Port: `clockPort` in `data\agent.json`, `0` schaltet ihn ab.
4. **Companion einrichten** (nur mit Streamdeck):
   - Im Bord ganz unten (kleine graue Zeile unter den Tasten) auf **„Companion-Modul"** klicken: Das lädt das neuste Modul `redants-halle-*.tgz` (sonst von den Releases [`halle-companion-v…`](https://github.com/haugjan/RedAnts/releases)). In Companion unter **Modules → Import** importieren.
   - Unter **Connections** je Streamdeck eine Instanz „RedAnts Halle" anlegen: **Agent** `http://localhost:5150`, **Deck** `mk2` für das Streamdeck mit 15 Tasten, `xl` für das mit 32 Tasten.
   - Unter **Buttons → Presets → RedAnts Halle** die Presets „Taste 1", „Taste 2", … der Reihe nach auf die Tasten ziehen, zeilenweise von links oben (Mk2: Taste 1–5 obere Reihe, 6–10 Mitte, 11–15 unten). Das geschieht einmal; was auf den Tasten steht, schickt das Board.
   - Nach einem Board-Update mit neuen Tastenbildern die Connection einmal aus- und wieder einschalten, weil Companion die Bilder zwischenspeichert.
5. **Nächstes Mal:** Doppelklick auf **„Red Ants Board"**. Es holt automatisch die neuste Version und fragt wieder nach der Halle.

**Halle wechseln, während das Board läuft:** oben links auf den Hallennamen (▾) klicken und bestätigen. Das Board startet neu und zeigt wieder „Welche Halle?".

**Ohne Internet:** Erreicht das Board die Cloud nicht, bietet die Hallenwahl „Ohne Internet in <letzte Halle> starten" an.

## Bedienung für Helfer (Streamdeck)

**Merksatz Tor: „Tor drücken – Schützin und Assist antippen – grünen Knopf drücken, wenn der Speaker den Namen sagt.“**

| Taste | Was sofort passiert | Danach auf dem Streamdeck |
|---|---|---|
| **Tor Red Ants** | Leinwand „Tor“ + Tor-Sound | 1. Torschützin antippen → sofort auf den Livestream · 2. Assist antippen (oder „Kein Assist“) · 3. grüner Knopf „LED Torschützin“ drücken, wenn der Speaker sie nennt · 4. grüner Knopf „LED Assist“ · 5. „✓ Fertig“ |
| **Tor Red Ants, Halle ohne LED** | Tor-Sound | Torschützin antippen → Livestream, fertig (kein Assist, kein Speaker-Knopf) |
| **Tor Gast** | Leinwand „Tor Gast“ + Sound | Torschützin antippen → nur Livestream, fertig |
| **Strafe** | Strafe-Sound + Leinwand „Strafe“ | Dauer wählen (2', 2'+2', 10', Spieldauer) → Spielerin antippen → Livestream; bei den Red Ants zusätzlich die Spielerin auf der Leinwand |
| **Starting 6 (Red Ants)** | Sound + Leinwand + Livestream „Starting 6“ | „▶▶ Weiter“ oder direkt auf einen Namen → diese Spielerin auf Livestream und Leinwand; nach der sechsten „✓ Fertig“ |
| **Starting 6 Gast** | nur was auf der Taste eingestellt ist (z.B. Sound) | nichts weiter |

- **Wohin die Spielerin kommt:** Im Backoffice unter Show → Decks hat jede Spielerinnen-Taste (Tor, Strafe, Best Player, Spielerin, Starting 6) die Häkchen "Livestream" und "LED-Wand". Nur LED = nur Leinwand. Ohne beides öffnet die Taste keine Auswahl und spielt nur ihre Befehle (z.B. Sound). Beim Tor gibt es Assist und Speaker-Knopf nur mit LED.
- **Kleines Streamdeck (Mk2):** Statt Namen kommt ein Ziffernblock. Rückennummer tippen, das Feld zeigt Nummer und Name, darauf drücken. ⌫ löscht eine Ziffer.
- **Vertippt:** „◀ Zurück“ bricht ab, nichts wird angezeigt. Bleibt der Speaker-Knopf 3 Minuten liegen, geht das Deck von selbst zur Startseite.
- **„Starting 6 fehlt“:** Im Bord unter ⚙ Spiel bei sechs Spielerinnen die Position 1–6 eintragen.
- Was beim ersten Druck sofort passiert (Sound, Leinwand, Livestream), stellt man im Backoffice bei der Taste ein. Die Spielerinnen kommen auf die Leinwand mit der LED-Vorlage `spielerin`, sonst `tor` (`start playlist -n "STR_RA_{player.number00}"`), der Assist mit `assist`, sonst derselben. Spielerinnen gibt es auf der Leinwand nur für die Red Ants.
## Belegung des Streamdeck XL am Spieltag

Fünf Tabs, 8 × 4 Tasten, «Zurück» auf Platz 17 und PANIC auf Platz 25. Das Raster zählt zeilenweise:
erste Reihe 1 bis 8, zweite 9 bis 16, dritte 17 bis 24, vierte 25 bis 32. Diese Belegung wird einmal
geschrieben (`DeckPlanTopUp`) und ist danach Konfiguration: im Backoffice unter Show → Buttons und
Show → Belegung zu ändern, ohne eine Zeile Code.

| Tab | Reihe | Tasten |
|---|---|---|
| **Vor dem Spiel** | 1 | Aufwärmen · Gastro (Win4) · Gewinnspiel Werbung · Sponsorenvideo · Kadervorstellung Gast · Kadervorstellung Red Ants |
| | 2 | Die nummerierte Reihe «Einlaufen»: Mobiliar · Wartesong · LIDL Welcome · Einlaufmusik · Torbeschwörung · Starting Six Gegner · Starting Six Red Ants · Bully |
| **Während dem Spiel** | 1 | Platz 7 Spielunterbruch automatisch, Platz 8 Spielunterbruch |
| | 2 | Tor RA · Tor Speaker (rot) · Strafe RA · Strafe Speaker (rot) · Strafe Speaker (blau) · Strafe Gast · Tor Speaker (blau) · Tor Gast |
| | 3 | Timeout (rot) · Empty Net (rot) · Big Save · Timeout (blau) · Empty Net (blau) · Werbeschlaufe |
| **1. Pause** | 1 | 1. Pause (mit Gewinnspiel, nur L-UPL) · Pause (ohne Gewinnspiel) · Musik während Pause |
| **2. Pause** | 1 | Pause (ohne Gewinnspiel) · 2. Pause (1. Teil) · Musik während Gewinnspiel · 2. Pause (2. Teil) |
| **Nach dem Spiel** | 1 | Best Player (blau) · Best Player (rot) · LIDL Ende · Nach Spiel (Sieg) · Nach Spiel (Niederlage) |

- **Rot ist Red Ants, blau der Gast.** Zwei Tasten dürfen gleich heissen: die Farbe sagt, welche Seite gemeint ist.
- **Keine Zeitangaben.** Ein Ablauf wartet auf das Ende des Musikstücks (`warten.musik`) oder auf das Ende des Films (`warten.inhalt`) und geht danach weiter. Nur ein Standbild in einer Schlaufe braucht eine Zahl, weil ein Bild von sich aus nicht aufhört.
- **Jede Aktion endet beim Grundbild.** Wo ein Ablauf fertig ist, steht `led.stopp` als letzter Schritt: Screen und Bande gehen auf das Standardbild der Halle zurück.
- **Eine laufende Taste leuchtet.** Solange eine Befehlsfolge läuft oder ihr Stück spielt, steht die Taste auf Gelb, auf dem Streamdeck wie im Bord.
- **Was die Tasten brauchen:** die LED-Medien «FP Screen», «Ochsner», «Kempa», «Update», «ELPAG», «Mobiliar», «LIDL», «LIDL Anfang», «Gewinnspiel» und «Timeout Screen», jedes mit seiner Bande gepaart (Show → LED-Medien, «Bande zur Wand»). Fehlt eines, wird die Belegung nicht geschrieben und das Log nennt die fehlenden Namen.

## LED-Animationen über NDI

Statt der vorbereiteten sedna-Playlists pro Spielerin kann das Board animierte Clips selbst als NDI-Quelle senden. Das gilt für Tor, Assist, Strafe (2', 2'+2', 10', Matchstrafe), Starting 6 und Best Player, mit dieser Variante auch für die Gegnerinnen.

- **Einschalten:** in der Hallenwahl unter „LED-Animationen“. Dort stehen auch NDI-Rechnername und Quellname. Sie folgen dem Schema **`Grafik (<Anlage> <Fläche>)`**: die WIN4 Stratos sendet als `Grafik (Stratos Screen)` und `Grafik (Stratos Bande)`, die AXA-Arena als `Grafik (AXA Screen)` und `Grafik (AXA Bande)`. Genau diese Namen sucht die Halle, und genau diese stehen im NDI Studio Monitor. Eine Halle ohne eigene Angabe fällt auf die Stratos-Namen zurück und wie lange das Endbild zusätzlich zu den 9 Sekunden stehen bleibt, die jede Einblendung mindestens dauert.
- **Clips erzeugen:** ebenfalls in der Hallenwahl, „nur fehlende“ oder „alle neu“. Das Board rendert im Hintergrund mit Chrome oder Edge für jede Spielerin des geladenen Spiels und jede Situation einen Clip (H.264, 1920×996, 50 fps, so lang wie die Animation plus eine Sekunde Endbild) nach `data\clips`. Zuerst kommen die dringenden Clips (Tor, Assist, Gegentor, 2'-Strafe), der Status meldet „Spiel bereit“, sobald sie da sind, der Rest folgt im Hintergrund; 30 Clips brauchen wenige Minuten. Die Red Ants bleiben gespeichert, pro Spiel kommen die Gegnerinnen dazu. Fotos, Sponsoren und Vereinslogos kommen aus der Spielerinnen-Erfassung (Backoffice → Show → Spielerinnen) und liegen in `data\roster`.
- **Ein Bild für die ganze Halle.** Die Halle kann keine zwei NDI-Quellen nebeneinander zeigen, also rendert der Agent das kombinierte Bild: oben der Screen, darunter die vier gestapelten Bandenstreifen, zusammen 2304 × 1344 mit eingeblendetem Scoreboard und 2304 × 1536 im Vollbild. Wie gross es ist, sagt die Animation selbst (`window.clip` meldet `width` und `height`), nicht eine Angabe, die jemand doppelt pflegen muss.
- **Welche Playlist die Halle öffnet, sagt die Animation**, nicht die Bildgrösse: sie meldet, ob die Bande in ihrem Bild steckt und ob das Scoreboard eingeblendet bleibt (`mitBande`, `mitScoreboard` in der Seite, `band` und `scoreboard` in `window.clip`). Aus der Höhe zu schliessen wäre geraten, und zwei Angaben, die dasselbe meinen, laufen auseinander. Der Agent merkt sich die Angabe beim Rendern neben dem Clip und liest sie beim Abspielen wieder. Die vier Vorlagen werden mitgeliefert; fehlt in einer Halle die passende, nimmt er die erste, die sie kennt.

  | LED-Vorlage | Playlist in sedna | Bild |
  |---|---|---|
  | `live-scoreboard` | `STR_RA_Grafik_Screen_Scoreboard` | 2304 × 1344 |
  | `live-voll` | `STR_RA_Grafik_Screen` | 2304 × 1536 |
  | `live-bande-scoreboard` | `STR_RA_Grafik_Screen_Bande_Scoreboard` | 2304 × 1344 |
  | `live-bande-voll` | `STR_RA_Grafik_Screen_Bande` | 2304 × 1536 |

- **Zurück auf das Grundbild** geht die Halle mit der Vorlage, die in der Hallenwahl als Standardbild steht (`spiel-nla` → `STR_Default_Game_NLA`). Dorthin kehren PANIC und der Tastenbefehl `led.stopp` zurück, und beide nehmen dabei auch das NDI-Bild des Agenten weg: eine Quelle, die weitersendet, ist eine laufende Animation.

- **Ablauf:** Zeigt das Board eine Spielerin auf der LED-Wand, legt es den Clip auf NDI, schaltet die Wand mit der passenden LED-Vorlage um, spielt den Clip, hält das Endbild bis zu den 9 Sekunden plus Nachhaltezeit und geht dann mit dem Standardbild zurück zum Spiel. Strafe und Best Player kommen sofort beim Antippen auf die Wand (wenn die Taste „LED-Wand“ angehakt hat), Starting 6 bei jeder Spielerin, Tor und Assist über „Spielerin → Tor/Assist“, damit man den Speaker abwarten kann.
- **Fehlt ein Clip:** Das Board rendert in rund einer Sekunde das Endbild der Animation, zeigt es als Standbild auf der Wand und erzeugt den Clip gleich danach im Hintergrund, beim nächsten Mal läuft er animiert. Erst wenn auch das nicht geht (kein Chrome oder Edge), kommt die Spielerin wie bisher über die LED-Vorlagen (nur Red Ants).
- **Rückfall:** Ist die Variante aus oder NDI nicht installiert, kommt die Spielerin wie bisher über die LED-Vorlagen (nur Red Ants).
- **Vorlagen:** Jede Animation ist eine eigene HTML-Datei (`tor.html`, `strafe-heim.html` …), die ein Bild zu einer Zeit zeichnet. Dazu die gemeinsamen Dateien `clip.js` (Job laden, Schrift und Bilder holen, Bühne bauen, Dauer und Zeitsprung melden), `zeichnen.js` (Farben, Zeitkurven, wiederkehrende Bilder), `bilder.js` (die fünf Bilder, die sich mehrere Animationen teilen) und `fonts.css`. Das Backoffice verwaltet sie unter Show → Animationen (bearbeiten, hochladen, Vorschau, zurück auf Standard). Das Board holt sich geänderte Vorlagen von selbst nach `data\animation` und rendert nur die betroffenen Clips neu; ohne Änderung im Backoffice nimmt es die eingebauten Dateien.
- **Werbeschlaufe:** der Tastenbefehl «LED: Werbeschlaufe über die Spielerinnen» (`led.werbung`) zeigt eine Spielerin nach der anderen mit ihren Sponsoren, acht Sekunden jede, und fängt danach wieder von vorn an. Kein Name, keine Nummer, kein Schnitt: sie läuft während des Spiels und soll den Blick nicht vom Feld ziehen. Sie braucht kein Ziel, denn wer gezeigt wird, steht im Spiel, und sie läuft, bis die nächste LED-Aktion sie ablöst.
- **Prüfen:** `http://localhost:5150/animation` listet die Clips des Spiels und spielt sie nur auf dem NDI-Signal ab, ohne die Wand umzuschalten; `/animation/status` zeigt Quelle und Fortschritt.
- **Voraussetzungen:** Windows, die NDI-6-Runtime (kommt mit vMix oder den NDI Tools) und Chrome oder Edge.

### Proben ohne Halle

Zum Prüfen der Show ausserhalb der Halle gibt es den **Probebetrieb**: `Start-ShowAgent.ps1 -Probe` (oder `rehearsal: true` in `data\agent.json`, als Schalter `--probe`). Dann

- schickt der Agent keinen Befehl mehr an die LED-Wand der Halle, sondern schreibt ihn nur ins Log und in `/status` (`ledTarget` meldet «Probebetrieb»),
- laufen die Animationen auch dann, wenn die Halle in der Cloud keine Spielerinnen-Animationen angehakt hat und ihr die LED-Vorlage `live` fehlt,
- bleiben beide NDI-Quellen genau wie in der Halle, Wand und Bande getrennt.

Abgreifen lässt sich das Bild mit jedem NDI-Empfänger im selben Netz, etwa dem NDI Studio Monitor oder vMix. Die Quellen heissen so, wie sie in der Hallenwahl stehen; beim Start schreibt das Board sie ins Log («LED-Animationen senden als NDI-Quelle …»). Die Einstellungen der Halle in der Cloud bleiben unangetastet, der Schalter gilt nur für diesen Rechner.

Wer stattdessen den ganzen Weg bis zum Befehl prüfen will, lässt den **Simulator** laufen (`RedAnts.Show.Simulator`): er hört als sedna-Stellvertreter auf TCP 27182, als vMix-Stellvertreter auf TCP 8099 und zeigt jeden Befehl an. Dafür muss die Halle `sednaHost` auf `127.0.0.1` zeigen, wie es die Halle WIN4 auf DEV tut.

## Board starten

**Auf dem Notebook in der Halle die Desktop-Verknüpfung „Red Ants Board" doppelklicken.** Sie lädt vor jedem Start die neuste Version, dann folgt die Hallenwahl im Browser.

Liegt noch keine Verknüpfung da, einmal installieren: PowerShell öffnen und diese Zeile einfügen (das `&` gehört dazu, sonst meldet PowerShell „is not recognized as the name of a cmdlet"):

```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force; irm https://raw.githubusercontent.com/haugjan/RedAnts/main/RedAnts-WebApp/src/RedAnts.Show.Agent/Start-ShowAgent.ps1 -OutFile "$env:TEMP\Start-ShowAgent.ps1"; & "$env:TEMP\Start-ShowAgent.ps1"
```

Das Skript selbst: [Start-ShowAgent.ps1](Start-ShowAgent.ps1) ([direkt herunterladen](https://raw.githubusercontent.com/haugjan/RedAnts/main/RedAnts-WebApp/src/RedAnts.Show.Agent/Start-ShowAgent.ps1)). Es

1. lädt die neuste Version nach `%LOCALAPPDATA%\RedAnts\ShowAgent`,
2. legt die Desktop-Verknüpfung „Red Ants Board" an und räumt die alten Verknüpfungen „Show-Agent …" und „Show-Bord" weg,
3. startet das Board mit der Hallenwahl und öffnet sie im Browser.

Ein Update braucht nichts weiter als einen Neustart über die Verknüpfung: das Skript vergleicht die installierte Version mit dem neusten Release und holt sie bei Bedarf. Ist GitHub nicht erreichbar, startet die installierte Version weiter.

## Welche Halle?

- Die Hallen kommen aus dem Backoffice (Show → Hallen) über `GET /bord/hallen`, der Agent-Schlüssel der gewählten Halle über `GET /bord/hallen/{id}/agent`. Beide liegen hinter dem Bord-Passwort der Cloud. Welche Decks eine Halle auf dem Bord und an den Streamdecks zeigt, steht ebenfalls dort («Decks in dieser Halle»); der Agent bekommt nur diese.
- Das Bord-Passwort, die gewählte Halle und ihr Schlüssel stehen in `data\agent.json` (`cloudPassword`, `hallId`, `key`, `hallName`). Ein Passwort aus der früheren `data\hallen.json` übernimmt das Skript beim ersten Start.
- Die Cloud ist `https://show.redants.ch`; `-Cloud https://show-dev.redants.ch` für Tests. Wer `admin[-dev].redants.ch` angibt, landet automatisch auf der passenden `show`-Adresse.
- Das Programm startet mit `--choose-hall` in der Hallenwahl; ohne den Schalter (Linux-Dienst, `-Silent`) nimmt es die gespeicherte Halle. Beendet es sich mit Code 3, startet das Skript es neu in der Hallenwahl.

### Schalter des Skripts

| Schalter | Wirkung |
|---|---|
| `-Hall <kennung>` | startet ohne Menü in dieser Halle (so laufen die Hallen-Verknüpfungen) |
| `-Key <schlüssel>` | nimmt eine neue Halle gleich auf, zusammen mit `-Hall` |
| `-Cloud <url>` | andere Cloud, etwa `https://show-dev.redants.ch` |
| `-Silent` | keine Hallenwahl, keine Rückfrage: nimmt die zuletzt benutzte Halle |
| `-Autostart` | legt zusätzlich „Red Ants Board" in den Autostart (mit `-Silent`, also ohne Hallenwahl) |
| `-NoUpdate` | startet die installierte Version ohne Suche nach einer neuen |
| `-NoShortcut` | legt keine Verknüpfungen an |
| `-NoBrowser` | öffnet das Bord nicht automatisch im Browser |
| `-CheckOnly` | prüft Update und Konfiguration, startet den Agenten nicht |
| `-InstallDir <pfad>` | installiert woanders hin als `%LOCALAPPDATA%\RedAnts\ShowAgent` |
| `-Probe` | Probebetrieb: kein Befehl an die LED-Wand, nur die NDI-Quellen (siehe «Proben ohne Halle») |
| `-KeineProbe` | schaltet den Probebetrieb wieder aus |

### Wenn PowerShell streikt

| Meldung | Grund |
|---|---|
| `... is not recognized as the name of a cmdlet` | der Pfad wurde ohne `&` aufgerufen: `& "C:\...\Start-ShowAgent.ps1"` |
| `running scripts is disabled on this system` | `Set-ExecutionPolicy -Scope Process Bypass -Force` voranstellen (gilt nur für dieses Fenster) |
| Das Fenster schliesst sofort | die Verknüpfung benutzen; sie bleibt bei einem Fehler offen stehen |

## Was wo liegt

| Pfad | Inhalt |
|---|---|
| `%LOCALAPPDATA%\RedAnts\ShowAgent` | `RedAnts.Show.Agent.exe`, `Start-ShowAgent.ps1`, `release.txt` |
| `…\data\agent.json` | aktive Halle: `cloudUrl`, `hallId`, `key`, `deckPort`, dazu `bind` und `boardPassword` fürs Hallennetz |
| `…\data\hallen.json` | nur noch von früheren Versionen: daraus übernimmt das Skript einmal das Bord-Passwort |
| `…\data\payload.json` | letzte Konfiguration aus der Cloud, damit der Agent auch offline startet |
| `…\data\musik` | zwischengespeicherte Stücke |

## Ports

| Richtung | Port |
|---|---|
| Companion, Bord, Uhr, Spielmaske, Status | TCP 5150 auf dem Agenten (lokal; mit `bind` plus `boardPassword` im Hallennetz) |
| Matchuhr iCast → Agent | UDP 50085 (Broadcast, sedna hört mit) |
| Bodet ScorePad → Agent | TCP 4001, der Agent hört, die Uhr verbindet sich |
| Agent → vMix | TCP 8099 |
| Agent → sedna LED-Wand | TCP 27182 |
| Agent → grandMA3 (Licht) | UDP 8000 (OSC, in grandMA3 «Receive Command» auf Yes) |
| Agent → Cloud | HTTPS zu `show.redants.ch` (WebSocket für den Hub) |

`http://localhost:5150/status` zeigt, was der Agent sieht: Hub, Uhr, vMix, LED und das laufende Spiel. Eine Taste, deren Gerät die Halle nicht anbietet, bleibt leer statt zu scheitern; die Uhr wird nur gelesen, nie gestellt.

## Linux

```bash
./install-show-agent.sh --cloud https://show.redants.ch --hall <kennung> --key <schlüssel> --service
```

`--service` registriert den systemd-Benutzerdienst `redants-show-agent` (`systemctl --user status redants-show-agent`, Log mit `journalctl --user -u redants-show-agent -f`). Danach startet `start-show-agent.sh` den Agenten und lädt vorher die neuste Version.

## Board and match clock

The agent serves two pages of its own, both reachable from any browser in the hall network:

- `/bord` is the deck as a web page and replaces a Streamdeck: one tab per configured layout, the same keys with the same icons, plus score, time, period and the state pills above them. A press runs exactly what the Streamdeck key would run. The cloud shows the same board at `show.redants.ch/bord`.
- `/uhr` is a full screen match clock for a TV next to the court, Teko digits in fixed cells, the penalties of both sides with their player numbers, team logos or abbreviations around the score, the period label, amber during a break, red in the last minute and a lamp that says how long the clock has been silent.
- `/spiel` edits the game of the hall on the agent itself: title, referees, commentators and per team name, abbreviation, colour, coach, top scorer, starting six and roster. It works without the internet; the change goes to the cloud as soon as it is reachable, and a newer game from the cloud wins. Loading another game (swissunihockey, a game config file, by hand) stays in the cloud.

On a Linux box that drives the TV, `start-clock.sh` shows `/uhr` full screen: it picks Chromium (or what `--browser` names), waits until the clock answers, keeps the screen awake, hides the cursor and starts the browser again if it dies. `--url http://<agent>:5150/uhr` points it at another machine, `--service` registers the systemd user service `redants-uhr` so the TV comes back on its own after a power cut.

The three pages listen on `localhost` only. `agent.json` moves them into the hall network with `bind` (for example `0.0.0.0`), but only together with `boardPassword`: without a password the agent says so on the console and stays on `localhost`.

A hall only starts what it offers. Sound, match clock (with its type), vMix, LED wall and light show are switched per hall in the backoffice; the agent skips the links it does not offer, refuses scene steps that need them and leaves the matching deck keys empty.

## What a key can do

A key has a kind (`leer`, `Musik`, `Befehlsfolge`, `Feste Funktion`, `Seite öffnen`, `Anzeige`), set in the backoffice under Show > Decks. A command sequence runs step by step; a fixed function runs its sequence first and then takes over.

| Command | Target | Behaviour |
|---|---|---|
| `musik.start` | a music entry | reported to the cloud, the board in the browser plays it |
| `musik.stopp`, `musik.fade` | | the same way, stop and fade out |
| `vmix.ein` | `title:<kind>` | fills the fields of the hall's vMix title of that kind with the expanded templates and brings its overlay channel in |
| `vmix.text` | `title:<kind>`, default `message` | shows that title with the text typed on the key, for a note like "Empty Net" |
| `vmix.aus` | `title:<kind>` or empty | takes that channel out, empty takes out every configured channel |
| `led.start` | `led:<event>` | looks up the hall's LED template for the event, expands placeholders and sends it to sedna |
| `led.stopp` | | back to the hall's standard picture: the agent's own NDI picture goes away, the band signal with it, and the wall returns to the default playlist |
| `led.medium` | `medium:<id>` or `vorlage:<clip>` | a picture or clip from the LED media with the band that belongs to it, or an animation that places no player, as one picture of the hall |
| `led.bande` | `medium:<id>` or empty | the band alone; empty takes the signal away so the hall's own loop returns |
| `led.schleife` | `schleife:<id>,<id>,…` | those media one after another, each with its band, repeating until the next LED action; `warten` carries how long a still picture stands |
| `led.werbung` | | every player of the own team with her sponsors, eight seconds each, repeating until the next LED action |
| `licht.befehl` | the step's text | sends the text as a grandMA3 command line (`Go+ Sequence "Tor"`) over OSC; skipped when the hall offers no light |
| `licht.grund` | | sends the hall's base-light command, the same one PANIC sends |
| `warten` | milliseconds | pause |
| `warten.musik` | | until the music has finished, so no duration has to be typed |
| `warten.inhalt` | | until what is on the wall has finished, same reason |

The fixed functions carry their own flow: goal, penalty (2', 2'+2', 10', Spieldauer), best player, player, Starting 6 and the spectator counter open the player list on the deck or count on, the state keys switch overlay, clock, music and the automatic break music, and the music keys are stop, fade out, next, previous and pause.

Placeholders in LED commands and title fields: `{player.number}`, `{player.name}`, `{player.position}`, `{player.sponsor}`, `{player.photo}`, `{sponsor.background}`, `{sponsor.border}`, `{team.short}`, `{team.long}`, `{team.coach}`, `{team.logo}`, `{team.logofile}`, `{team.starting6}`, `{home.*}`, `{away.*}`, `{score}`, `{score.home}`, `{score.away}`, `{clock}`, `{period}`, `{period.label}`, `{penalty}`, `{text}`, `{event}`, `{side}`, `{game.title}`, `{game.league}`, `{game.location}`, `{referee1}`, `{referee2}`, `{commentator1}`, `{commentator2}`.

`{player.number}` is `00` for the team's top scorer whatever her real number is, because the swiss unihockey titles show the top scorer logo in place of the number; `{player.number00}` keeps her real number for the LED wall. `{player.topscorer}` is `on` or `off`, and a title field named `<image>.Visible` (shipped as `ImgTopscorer.Visible`) is sent as `SetImageVisibleOn` or `SetImageVisibleOff` for `<image>.Source` instead of a value.

`{player.sponsor}` follows the TCunihockey convention for personal sponsors: the hall names a folder on the vMix computer per side and how many logos each number has (`[Home]` `7=2`, `00=1` for the top scorer, `coach=1`), and the title gets `<folder>\<number>_1.png` when the hall shows sponsors on that title (goal, penalty, name, best player; the coach always). The top scorer is looked up as `00` whatever her real number is. `{sponsor.background}` is white when a logo is set and transparent otherwise, `{sponsor.border}` the hall's border colour (default `#FFF000`, the L-UPL women scheme) with the same alpha, so the sponsor box disappears for a player without a logo. A player with several logos starts with the first; the fixed function `sponsor-vor` ("Nächster Sponsor") swaps the image of the title on air to the next one and shows `2/3` on its key, and it is dead while nobody with more than one logo is on air.

The scoreboard is a title of kind `scoreboard`: its fields map the clock slots (`time`, `period`, `homeScore`, `awayScore`, `homeName`, `awayName`, `homePen1`…`awayPen2`, `homePen1Fill`…) to vMix field names, `{0}` in a name expands to one field per digit (`M10`, `M01`, `T`, `S10`, `S01`). Without a configured scoreboard title the swiss unihockey `LUPL-SU_scoreboard_clock.gtzip` layout is used.

## Deck

A deck is a Streamdeck Mk2 (5 × 3 keys) or a Streamdeck XL (8 × 4). Its size is chosen when it is created and stays fixed. Every deck has its own start page; its sub-pages belong to the size, so every deck with the same number of keys offers the same pages. PANIC and Zurück sit on a fixed place per deck, Zurück only on sub-pages, where it is split: the name of the key that opened the page above, "Zurück" below. A key whose device the hall does not offer stays empty, and the keys are the same on the Streamdeck, on the agent's board and on the cloud board.

## Match clock telegrams

### iCast

UDP, UTF-32 big endian, every 100 ms, fields separated by `;`:

```
19:38;2;6;3;;;;;0;0;RED;UBO;GAME TIME;0;-6;0;-2;0;0;1
```

| Index | Meaning |
|---|---|
| 0 | Time: `mm:ss`, in the last minute `ss.z` (tenths, shown red); game time counts up, break and timeout count down |
| 1 / 2 | Goals home / away |
| 3 | Period: 1-3 thirds, 4 overtime, 5 penalty shootout (5 is an assumption) |
| 4 / 5 | Penalty home 1 / 2: `<number> <mm:ss>`, empty without a penalty |
| 6 / 7 | Penalty away 1 / 2 |
| 8 / 9 | Penalty lamp home / away |
| 10 / 11 | Abbreviation home / away |
| 12 | Mode: `GAME TIME`, `INTERMISSION`, `TIME-OUT`; per iCast also Warmup, Time to Warmup, Time to Face-Off, Local Time |
| 13 / 15 | Shots home / away (in handball mode the number of timeouts) |
| 14 / 16 | Saves home / away |
| 17 / 18 | Third penalty home / away: `<number> <mm:ss>` |
| 19 | Flag "end of game time", active for one second |
| 20 | Flag "end of timeout", active for one second |

Fields 0-12 and 13-20 are documented in the manual of iCast Sweden AB (Scoreboard Handball, version 2.0, in the
livestream folder under "11 Scoreboard Synchronisierung"); the penalty lamps 8 / 9 come from the existing Node-RED
flow for vMix and have not been verified against a real penalty.

**There is no "clock is running" signal.** The clock sends ten telegrams per second, standing still as well, and no
field changes on start or stop. The two flags only report the end of the game time and of the timeout. Whether the
clock runs can therefore only be seen from the time moving on: once per second during play, in tenths in the last
minute. When the hall clock shows the time of day it sends nothing.

### Bodet ScorePad

The ScorePad opens a TCP connection from its RJ45 port to the agent. It is set up in the `Menu technicien` (code 4934)
under `communication Protocols`: add the protocol **TV**, enter the IP address and port of this machine, start the
sport. The output exists on the MAIN keyboard only.

Every message is one frame:

```
01      7f        02     47      31 31 ...        03     2d
SOH   address    STX    CTRL    message          ETX    LRC
```

The LRC is the XOR of all bytes after SOH up to and including ETX, then `LRC = LRC and 0x7f`, and
`IF LRC < 32 THEN LRC = LRC + 32`. The first two message bytes are the message number as ASCII digits. A space
(`0x20`) stands for a leading zero in numeric fields, `'7'` is the identifier for floorball.

Byte positions are indices in the whole frame starting at 0:

| Message | Index | Meaning |
|---|---|---|
| **11** score | 6 / 7 | status word (bit 1: 1 = clock stopped) / sport |
| | 8-9 / 10-11 | minutes / seconds |
| | 12-14 / 15-17 | goals home / away, three digits |
| | 18 | number of the running period |
| **12** penalties home | 7 / 8 / 9-10 | indicator / minutes / seconds of the first penalty |
| | 11 / 12 / 13-14 | the same for the second penalty |
| **13** penalties away | like 12 | |
| **14** third penalty | 7-10 / 11-14 | third penalty home / away |
| **15** player numbers | 7-12 / 13-18 | tens and ones per penalty, home / away; `20H 20H` = no number |

In the last minute the clock runs in tenths. Index 10 then carries the separator `'D'` (`0x44`) instead of a digit,
and the time reads as `ss.z`, for example `56.4`.

The indicator of a penalty is a seven-segment code blinking between two values (such as `0x81` and `0x80`), so the
clock page does not rely on it and shows a penalty as long as its time is not `00:00`.

Unlike iCast the ScorePad sends neither team abbreviations nor a mode in these messages; home and away are set in the
hall configuration. The layout comes from Bodet's own description (document 608264B, "Scorepad Network output and
protocols"), reached through the Internet Archive because `static.bodet-sport.com` no longer resolves. The documented
example `01 7f 02 47 31 31 80 37 20 34 30 37 20 30 31 20 30 30 31 03 2d` reads as `04:07`, score `1:0`, first period,
and its LRC `0x2d` recomputes; a test covers both.

## Release

`.github/workflows/show-agent-release.yml` builds a self-contained `win-x64` single-file package on every change under `RedAnts-WebApp/src/RedAnts.Show.Agent/` and publishes it under the tag `show-agent-v<major.minor.run>`; the major and minor come from `<Version>` in the csproj.
