# -*- coding: utf-8 -*-
"""Baut aus dem Animationsordner EINE Datei, die sich ohne Server oeffnen laesst.

    python RedAnts-WebApp/docs/animation/vorschau-bauen.py [zieldatei.html]

Alles steckt drin: Schriften als data-URI, die gemeinsamen js- und css-Dateien,
die zehn Vorlagen und ein Beispieljob. Jede Flaeche laeuft in einem iframe mit
srcdoc, damit sie dieselbe Buehne bekommt wie beim Agenten. Darum braucht die
fertige Datei keinen Server: sie laedt nichts nach.
"""
import base64
import json
import os
import re
import sys

HIER = os.path.dirname(os.path.abspath(__file__))
ORDNER = os.path.normpath(os.path.join(HIER, "..", "..", "src", "RedAnts.Show", "wwwroot", "animation"))
ZIEL = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HIER, "RedAnts-Torjubel-Vorschau.html")
BILDER = os.path.join(HIER, "beispiel")

PAARE = [
    ("tor-welle", "Welle", "Die Fl\u00e4che flutet schr\u00e4g herein, das Wort setzt sich von links, der Fuss gl\u00fcht dreimal nach. Die ruhigste."),
    ("tor-stampf", "Stampf", "Jeder Buchstabe f\u00e4llt einzeln von oben ein, jeder mit einem Kameraruck, der letzte am h\u00e4rtesten. Die lauteste."),
    ("tor-puls", "Puls", "Kein Schnitt, nur Takt: alle 1150 ms ein heller Schub von unten, das Wort zieht zweimal an wie ein Herzschlag."),
    ("tor-aufriss", "Aufriss", "Der Grund ist tief, das helle Rot reisst in drei Wellen von unten herauf und tr\u00e4gt das Wort mit sich."),
    ("tor-kachel", "Kachel", "Das Wort f\u00fcllt die Fl\u00e4che als laufendes Muster, Streifen wischen durch, dann schl\u00e4gt das grosse Wort dar\u00fcber ein."),
]


def lies(name):
    with open(os.path.join(ORDNER, name), encoding="utf-8") as f:
        return f.read()


def schriften():
    """fonts.css mit eingebetteten Schriften. Nur die westlichen Zeichen, die
    erweiterten braucht hier niemand und sie verdoppeln die Datei."""
    css = lies("fonts.css")
    raus = []
    for regel in css.split("\n"):
        if "@font-face" not in regel:
            if not regel.startswith("@"):
                raus.append(regel)
            continue
        treffer = re.search(r'url\("fonts/([^"]+)"\)', regel)
        if not treffer or treffer.group(1).endswith("-latin-ext.woff2"):
            continue
        pfad = os.path.join(ORDNER, "fonts", treffer.group(1))
        if not os.path.exists(pfad):
            # poppins-900-latin.woff2 fehlt im Ordner; der Schnitt 900 aufrecht
            # kommt in den Vorlagen nicht vor.
            print("fehlt, uebersprungen:", treffer.group(1))
            continue
        with open(pfad, "rb") as f:
            roh = base64.b64encode(f.read()).decode("ascii")
        raus.append(regel.replace(treffer.group(0), 'url("data:font/woff2;base64,%s")' % roh))
    return "\n".join(raus)


def bild(name):
    with open(os.path.join(BILDER, name), "rb") as f:
        art = "image/png" if name.endswith(".png") else "image/jpeg"
        return "data:%s;base64,%s" % (art, base64.b64encode(f.read()).decode("ascii"))


QUELLEN = {
    "fonts.css": schriften(),
    "animation.css": lies("animation.css"),
    "band.css": lies("band.css"),
    "engine.js": lies("engine.js"),
    "runtime.js": lies("runtime.js"),
    "elements.js": lies("elements.js"),
    "jubel.js": lies("jubel.js"),
    "band.js": lies("band.js"),
}

for name, _, _ in PAARE:
    QUELLEN[name + ".html"] = lies(name + ".html")
    QUELLEN[name + "-bande.html"] = lies(name + "-bande.html")

JOB = {
    "clip": "tor", "penalty": "", "first": "Lena", "last": "Brunnschweiler", "number": "17",
    "photo": bild("portrait.png"),
    "sponsors": [bild("sponsor-gold.png"), bild("sponsor-silber.png")],
    "club": "Red Ants Rychenberg Winterthur", "logo": bild("team-redants.png"),
}

SEITE = """<!DOCTYPE html>
<html lang="de">
<head>
<meta charset="utf-8">
<title>Red Ants · Torjubel aussuchen</title>
<style>
  :root { --ink: #E3D8B2; --dim: #9A938A; --rot: #D3595A; --tief: #5A0709; }
  * { box-sizing: border-box; }
  body { margin: 0; padding: 0 24px 80px; background: #0E0C0D; color: var(--ink);
         font: 15px/1.55 system-ui, sans-serif; }

  header { padding: 24px 0 6px; }
  h1 { font-size: 22px; margin: 0 0 4px; }
  p.i { color: var(--dim); margin: 0; max-width: 94ch; }
  p.i b { color: var(--ink); font-weight: 600; }

  .leiste { display: flex; flex-wrap: wrap; gap: 8px; align-items: center;
            position: sticky; top: 0; background: #0E0C0DF5; padding: 12px 0 13px; z-index: 9;
            border-bottom: 1px solid #241F20; margin-bottom: 4px; }
  button { font: inherit; color: var(--ink); background: #241F20; border: 1px solid #3A3133;
           border-radius: 7px; padding: 7px 13px; cursor: pointer; }
  button:hover { border-color: var(--rot); }
  button.an { background: var(--tief); border-color: var(--rot); }
  .lab { color: var(--dim); }
  .sp { flex: 1 1 10px; }

  #wahl { color: var(--dim); }
  #wahl b { color: var(--ink); }

  /* Der Grund ist neutral grau und nicht schwarz: das tiefe Rot der Unterkante
     verschwände sonst im Hintergrund und man sähe nicht, wo eine Fläche aufhört. */
  .karte { margin: 26px 0 0; padding: 14px; border-radius: 10px;
           border: 1px solid #241F20; background: #151314; }
  .karte.gewaehlt { border-color: var(--rot); background: #1C1516; }

  .kopf { display: flex; align-items: center; gap: 12px; flex-wrap: wrap; margin-bottom: 10px; }
  .kopf .nr { width: 26px; height: 26px; border-radius: 50%; display: grid; place-items: center;
              background: var(--tief); color: var(--ink); font-size: 13px; font-weight: 700; flex: none; }
  .kopf strong { font-size: 17px; }
  .kopf span { color: var(--dim); font-size: 13.5px; flex: 1 1 320px; }

  .halle { position: relative; overflow: hidden; background: #262425; border-radius: 6px;
           border: 1px solid #3A3133; }
  .halle .inner { position: absolute; left: 0; top: 0; transform-origin: 0 0; }
  .halle .f { position: absolute; border: 0; display: block; outline: 2px solid #ffffff1f; }
  .halle .wand { bottom: 0; width: 1024px; height: 576px; }
  .halle .bande { bottom: 0; height: 192px; }

  footer { margin-top: 34px; color: var(--dim); border-top: 1px solid #241F20; padding-top: 14px; }
  footer code { color: #7E7872; }
</style>
</head>
<body>

<header>
  <h1>Welcher Torjubel soll es sein?</h1>
  <p class="i">Fünf Spielarten desselben Moments. In jeder Zeile siehst du die Halle: links und rechts der Wand hängt <b>dieselbe</b> Bande und zeigt dasselbe, die Unterkanten liegen auf gleicher Höhe. Alles läuft von selbst in der Schleife.</p>
  <p class="i">Klick bei deiner Lieblingsvariante auf <b>Diese nehmen</b>. Oben steht dann, welche es ist.</p>
</header>

<div class="leiste">
  <span class="lab">Ausschnitt</span>
  <button data-seg="1100">eng</button>
  <button data-seg="2300" class="an">mittel</button>
  <button data-seg="4608">ganze Halle</button>
  <button id="wieder">&#9654; Alle noch einmal</button>
  <button id="auto" class="an">&#8635; Wiederholt</button>
  <span class="sp"></span>
  <span id="wahl">Noch nichts gewählt</span>
</div>

<div id="liste"></div>

<footer>
  <p>Die Vorlagen liegen als HTML im Projekt unter <code>RedAnts-WebApp/src/RedAnts.Show/wwwroot/animation</code>. Diese Seite zeigt genau sie, nichts nachgebautes: Schrift, Farben und Ablauf sind dieselben, die der Agent auf die Wand rendert.</p>
</footer>

<script id="quellen" type="application/json">__QUELLEN__</script>
<script id="job" type="application/json">__JOB__</script>
<script>
const SRC = JSON.parse(document.getElementById('quellen').textContent);
const JOB = document.getElementById('job').textContent;
const PAARE = __PAARE__;

const BW = 2304, BH = 192, BN = 4;   // WIN4 Stratos
const SEITE = BW * BN / 2;           // 4608, eine Bandenseite
const WAND_B = 1024, WAND_H = 576;

// Aus einer Vorlage ein Dokument machen, das fuer sich allein laeuft: die
// Verweise auf fonts.css, animation.css und die Skripte werden durch ihren
// Inhalt ersetzt, und statt des Jobs vom Server steht ein fester Job drin.
function baue(datei, band) {
  let html = SRC[datei];
  html = html.replace(/<link rel="stylesheet" href="([^"]+)">/g,
    (_, f) => '<style>' + SRC[f] + '</style>');
  html = html.replace(/<script src="([^"]+)"><\\/script>/g,
    (_, f) => '<script>' + SRC[f] + '<\\/script>');
  const stub = '<script>window.__preview=true;'
    + (band ? 'window.__band={bw:' + SEITE + ',bh:' + BH + ',bn:2};' : '')
    + 'window.fetch=function(){return Promise.resolve({json:function(){return Promise.resolve(' + JOB + ');}});};'
    + '<\\/script>';
  return html.replace('</head>', stub + '</head>');
}

let seg = 2300, auto = true, gewaehlt = null;
const karten = [];

function karte([datei, name, text], i) {
  const el = document.createElement('div');
  el.className = 'karte';
  el.innerHTML = '<div class="kopf">'
    + '<span class="nr">' + (i + 1) + '</span>'
    + '<strong>' + name + '</strong>'
    + '<span>' + text + '</span>'
    + '<button class="nochmal">&#9654; nochmal</button>'
    + '<button class="nehmen">Diese nehmen</button>'
    + '</div>'
    + '<div class="halle"><div class="inner">'
    + '<iframe class="f bande li" scrolling="no"></iframe>'
    + '<iframe class="f wand" scrolling="no"></iframe>'
    + '<iframe class="f bande re" scrolling="no"></iframe>'
    + '</div></div>';
  document.getElementById('liste').appendChild(el);
  const k = {
    el, name, datei,
    halle: el.querySelector('.halle'), inner: el.querySelector('.inner'),
    li: el.querySelector('.li'), wandF: el.querySelector('.wand'), re: el.querySelector('.re'),
    bis: 0,
  };
  el.querySelector('.nochmal').onclick = () => spiele(k);
  el.querySelector('.nehmen').onclick = () => waehle(k);
  karten.push(k);
  lege(k);
  spiele(k);
}

function waehle(k) {
  gewaehlt = k;
  karten.forEach(x => {
    x.el.classList.toggle('gewaehlt', x === k);
    x.el.querySelector('.nehmen').classList.toggle('an', x === k);
    x.el.querySelector('.nehmen').textContent = x === k ? '✓ Gewählt' : 'Diese nehmen';
  });
  document.getElementById('wahl').innerHTML = 'Gewählt: <b>' + k.name + '</b> (' + k.datei + ')';
}

// Links sieht man das Ende der linken Bandenseite, rechts den Anfang der rechten.
// Dafuer sitzt das Fenster der linken Bande um (SEITE - seg) nach links verschoben.
function lege(k) {
  const breit = seg * 2 + WAND_B;
  k.inner.style.width = breit + 'px';
  k.inner.style.height = WAND_H + 'px';
  k.halle.style.aspectRatio = breit + ' / ' + WAND_H;
  k.li.style.width = SEITE + 'px';
  k.li.style.left = (seg - SEITE) + 'px';
  k.wandF.style.left = seg + 'px';
  k.re.style.width = SEITE + 'px';
  k.re.style.left = (seg + WAND_B) + 'px';
  const fit = () => {
    const w = k.halle.clientWidth;
    if (!w) return requestAnimationFrame(fit);
    k.inner.style.transform = 'scale(' + (w / breit) + ')';
  };
  fit();
}

function spiele(k) {
  k.bis = 0;
  k.wandF.srcdoc = baue(k.datei + '.html', false);
  const b = baue(k.datei + '-bande.html', true);
  k.li.srcdoc = b;
  k.re.srcdoc = b;
}

// Der laengste der drei Clips gibt den Takt der Wiederholung vor.
function laenge(k) {
  let ms = 0;
  for (const f of [k.wandF, k.li, k.re]) {
    try { const c = f.contentWindow.clip; if (c && c.duration > ms) ms = c.duration; } catch (e) { }
  }
  return ms;
}

function schleife() {
  for (const k of karten) {
    const ms = laenge(k);
    if (!ms) continue;
    if (!k.bis) k.bis = performance.now() + ms + 1200;
    else if (auto && performance.now() > k.bis) spiele(k);
  }
  requestAnimationFrame(schleife);
}

PAARE.forEach(karte);
addEventListener('resize', () => karten.forEach(lege));
requestAnimationFrame(schleife);

document.querySelectorAll('[data-seg]').forEach(b => b.onclick = () => {
  document.querySelectorAll('[data-seg]').forEach(x => x.classList.remove('an'));
  b.classList.add('an');
  seg = Number(b.dataset.seg);
  karten.forEach(lege);
});
document.getElementById('wieder').onclick = () => karten.forEach(spiele);
document.getElementById('auto').onclick = e => {
  auto = !auto;
  e.target.classList.toggle('an', auto);
  e.target.innerHTML = auto ? '&#8635; Wiederholt' : '&#8635; Einmal';
};
</script>
</body>
</html>
"""


def sicher(text):
    """Im JSON-Block darf kein < ueberleben: sonst beendet ein </script> aus einer
    Vorlage den Block, und ein <!-- schaltet den Parser in einen anderen Zustand.
    \\u003C ist gueltiges JSON und wird beim Parsen wieder zu <."""
    return text.replace("<", "\\u003C")


seite = SEITE
seite = seite.replace("__QUELLEN__", sicher(json.dumps(QUELLEN, ensure_ascii=False)))
seite = seite.replace("__JOB__", sicher(json.dumps(JOB, ensure_ascii=False)))
seite = seite.replace("__PAARE__", json.dumps([[a, b, c] for a, b, c in PAARE], ensure_ascii=False))

with open(ZIEL, "w", encoding="utf-8", newline="") as f:
    f.write(seite)
print("geschrieben", ZIEL, "%.1f MB" % (os.path.getsize(ZIEL) / 1024 / 1024))
