/* ==========================================================================
   Lottie als Animationsformat
   --------------------------------------------------------------------------
   Eine Animation ist hier keine handgeschriebene HTML-Seite mehr, sondern eine
   Lottie-Datei: eine JSON, die die Bewegung als Vektoren und Keyframes
   beschreibt. Gestaltet wird sie ausserhalb (Lottie Creator, Lottielab, After
   Effects mit Bodymovin), bei uns wird sie nur noch abgespielt.

   Eine Animation besteht damit aus zwei Dateien:

     tor.html         zehn Zeilen: Titel, Beschreibung, Seite, und der Aufruf
     spielerin.json   die Bewegung, die ausgetauscht werden kann

   Die HTML bleibt, weil das Backoffice daraus Liste, Beschriftung und Vorschau
   liest und weil der Agent eine Seite aufruft. Geaendert wird die JSON.

   Mehrere Animationen duerfen sich dieselbe JSON teilen; darum steht das Wort
   im Aufruf und nicht in der Datei. Soll eine Animation ein eigenes Aussehen
   bekommen, zeigt ihr Aufruf auf eine eigene Datei, zum Beispiel tor.json. Nur
   diese eine Zeile aendert sich.

   DATEN AUS DEM JOB
   -----------------
   Was die Spielerin betrifft, traegt die Lottie-Datei nur Platzhalter. Gefuellt
   wird vor dem Abspielen, ueber die Namen der Ebenen und der Bilder:

     Textebene  job.wort      das Ereignis, zum Beispiel «Tooor!»
                job.vorname   job.nachname   job.nummer
                job.verein    job.strafe
     Bild       job.foto      job.logo
                job.sponsor1  job.sponsor2   job.sponsor3

   Eine Ebene, fuer die der Job nichts hergibt, wird unsichtbar statt leer
   stehen zu bleiben: eine Spielerin ohne Portrait zeigt kein Kaestchen.

   Ersetzt wird in der JSON, bevor Lottie sie laedt, nicht nachtraeglich am
   gerenderten Bild. Das ist der verlaesslichere Weg: nachtraeglich muesste man
   die Ebene ueber ihren Index finden, und bei Text muessten alle Zeichen schon
   im Export enthalten sein.

   Darum zwei Regeln fuer jeden, der eine Datei liefert:
     * Schrift als Schrift exportieren, nicht in Kurven umwandeln. Sonst laesst
       sich der Text nicht austauschen und Umlaute in Namen fehlen.
     * Schrift ist Poppins und in aller Regel nicht kursiv.

   DER VERTRAG MIT DEM AGENTEN
   ---------------------------
   Der Agent haelt die Zeit an und spult jedes Einzelbild einzeln vor. Lottie
   laeuft aber nicht ueber die Web-Animations-API, sondern ueber eine eigene Uhr
   und steht deshalb nicht in document.getAnimations(). Darum meldet diese Datei
   zusaetzlich

     window.clipSeek = ms => …

   und der Agent ruft das nach jedem Setzen der Zeit auf. goToAndStop springt
   absolut auf eine Zeit, nicht relativ weiter; genau deshalb passt Lottie
   ueberhaupt in diese Kette.
   ========================================================================== */

const LOTTIE_JOB = 'job.';

async function ladeJob() {
  const params = new URLSearchParams(location.search);
  const id = params.get('job') || window.__job || '';
  try {
    return await (await fetch('job/' + encodeURIComponent(id), { cache: 'no-store' })).json();
  } catch (e) {
    return {};
  }
}

const PENALTIES = { '2': '2 Minuten', '22': '2+2 Minuten', '10': '10 Minuten', 'match': 'Matchstrafe' };

function fuelle(daten, job, wort) {
  const werte = {
    'job.wort': wort || '',
    'job.vorname': job.first || '',
    'job.nachname': job.last || '',
    'job.nummer': job.number ? '#' + job.number : '',
    'job.verein': job.club || '',
    'job.strafe': PENALTIES[job.penalty] || '',
  };
  const bilder = {
    'job.foto': job.photo,
    'job.logo': job.logo,
    'job.sponsor1': (job.sponsors || [])[0],
    'job.sponsor2': (job.sponsors || [])[1],
    'job.sponsor3': (job.sponsors || [])[2],
  };

  const leer = new Set();

  for (const asset of daten.assets || []) {
    if (!asset.id || !asset.id.startsWith(LOTTIE_JOB)) continue;
    const url = bilder[asset.id];
    if (url) { asset.p = url; asset.u = ''; asset.e = 1; }
    else leer.add(asset.id);
  }

  // Die Bande besteht aus vier Ebenen, die denselben gestalteten Streifen
  // zeigen. Der Streifen ist ein Pre-Comp und seine Ebenen stehen unter den
  // Bildern, nicht in der obersten Liste: auch dort muss gefuellt werden.
  const listen = [daten.layers || []];
  for (const asset of daten.assets || []) if (asset.layers) listen.push(asset.layers);

  for (const ebenen of listen) for (const ebene of ebenen) {
    if (!ebene.ks) continue;
    if (ebene.ty === 5 && ebene.nm && ebene.nm.startsWith(LOTTIE_JOB)) {
      const text = werte[ebene.nm] || '';
      if (text) for (const k of ((ebene.t || {}).d || {}).k || []) k.s.t = text;
      else ebene.ks.o = { a: 0, k: 0 };
    }
    if (ebene.ty === 2 && leer.has(ebene.refId)) ebene.ks.o = { a: 0, k: 0 };
  }
  return daten;
}

// Die letzte Zahl einer Lottie-Datei ist op, und op gehoert nicht mehr dazu:
// das letzte Bild ist op - 1. Der Agent fotografiert genau bei dieser Dauer und
// haelt das Bild danach stehen, darum muss sie auf ein Bild zeigen, das es gibt.
function dauerIn(daten) {
  const fr = daten.fr || 25;
  return Math.max(0, Math.round(((daten.op || 0) - (daten.ip || 0) - 1) / fr * 1000));
}

function vorschau() {
  return new URLSearchParams(location.search).has('preview') || window.__preview === true;
}

// Die Buehne, auf der gespielt wird: so gross wie die Flaeche, beim Vorschauen
// auf das Fenster skaliert.
function buehne(breit, hoch) {
  const box = document.createElement('div');
  box.id = 'solo';
  box.style.width = breit + 'px';
  box.style.height = hoch + 'px';
  document.body.appendChild(box);
  document.body.classList.add('solo');
  if (vorschau()) {
    const fit = () => {
      if (!innerWidth) { requestAnimationFrame(fit); return; }
      box.style.transformOrigin = '0 0';
      box.style.transform = 'scale(' + (innerWidth / breit) + ')';
    };
    fit();
    addEventListener('resize', fit);
  }
  return box;
}

// Alle Abspieler gemeinsam auf eine Zeit setzen und dem Agenten melden, wie
// lange der Clip ist.
function melde(spieler, dauer) {
  window.clipSeek = ms => spieler.forEach(a => a.goToAndStop(Math.max(0, ms), false));
  window.clipSeek(0);
  if (vorschau()) spieler.forEach(a => a.play());
  window.clip = { ready: true, duration: dauer };
}

function fehler(e) {
  window.clip = { ready: false, error: String(e && e.stack || e) };
}

async function hole(datei, wort) {
  const [job, roh] = await Promise.all([ladeJob(), (await fetch(datei, { cache: 'no-store' })).json()]);
  return fuelle(roh, job, wort);
}

// Lottie misst jeden Buchstaben selbst, bevor es ihn setzt. Misst es mit einer
// Ersatzschrift, weil Poppins noch nicht da ist, steht der Text falsch im Raum.
// document.fonts.ready wartet nur auf das, was die Seite schon angefordert hat,
// darum werden die Schnitte hier ausdruecklich geholt.
async function schriftBereit(daten) {
  const schnitte = new Set();
  for (const f of ((daten.fonts || {}).list) || []) schnitte.add((f.fWeight || '400') + ' 100px ' + (f.fFamily || 'Poppins'));
  if (!schnitte.size) schnitte.add('400 100px Poppins');
  try { await Promise.all([...schnitte].map(s => document.fonts.load(s))); } catch (e) { /* dann eben ohne */ }
  await document.fonts.ready;
}

// Wer die Daten mitgibt, bekommt DOMLoaded noch waehrend loadAnimation, also
// bevor man zuhoeren kann. Darum zuerst fragen, dann erst warten.
function spiele(feld, daten) {
  const anim = lottie.loadAnimation({
    container: feld, renderer: 'svg', loop: false, autoplay: false, animationData: daten,
  });
  if (anim.isLoaded) return Promise.resolve(anim);
  return new Promise(r => anim.addEventListener('DOMLoaded', () => r(anim)));
}

/* Eine Animation fuer die Wand: 1024 × 576. Das ist der Ausschnitt, den der
   Agent fotografiert. Sichtbar bleibt davon je nach Halle nur der obere Teil,
   in der AXA-Arena 502 Zeilen, und zwar unverzerrt: 1024 × 502 hat genau das
   Verhaeltnis ihrer 1280 × 628. Darum reicht eine Datei fuer beide Hallen,
   solange das Wichtige oben steht. */
function lottieClip(datei, o) {
  (async () => {
    o = o || {};
    const daten = await hole(datei, o.wort);
    const box = buehne(daten.w || 1024, daten.h || 576);
    await schriftBereit(daten);
    melde([await spiele(box, daten)], dauerIn(daten));
  })().catch(fehler);
}

/* Wo die Bandenelemente in der Halle haengen.
   --------------------------------------------------------------------------
   Das Transportbild stapelt die Elemente untereinander, in der Halle haengen
   sie nebeneinander. Welcher Block wohin gehoert, steht hier und nur hier.

   WIN4 Stratos: zwei Elemente links, zwei rechts vom Screen, und der Fuss des
   Screens laeuft nahtlos dazwischen. Der durchgehende Streifen ist damit
   10240 lang und nicht 9216:

     Bande 1 | Bande 2 | Screen-Fuss | Bande 3 | Bande 4
      2304      2304        1024        2304      2304

   NICHT ABGELESEN: dass der erste 192er-Block des Transportbildes auf dem
   linken aeusseren Element landet. Das Testbild der Halle beschriftet jeden
   Streifen mit seiner Nummer; bis das jemand abgelesen hat, ist die Reihenfolge
   eine begruendete Annahme. Sie umzudrehen heisst, hier BLOECKE zu drehen.

   AXA-Arena: ungemessen. Weder Laenge noch Reihenfolge noch Hoehe sind bestaetigt;
   die 6 x 960 x 90 im Code sind eine Codezahl, keine Hallenzahl. Ohne Angabe
   haengen die Elemente am Stueck, was dem heutigen Verhalten entspricht. */
const BAND_LAGE = {
  bloecke: null,   // Reihenfolge der Transportbloecke, null = der Reihe nach
  fuss: 0,         // Breite des Zwischenstuecks (Stratos: 1024)
  nach: 0,         // nach wie vielen Elementen es liegt (Stratos: 2), 0 = keines
};

function bandLage(params, opt) {
  const zahl = (name, fallback) => Number(params.get(name) || opt[name] || fallback);
  return {
    bw: zahl('bw', 2304),
    bh: zahl('bh', 192),
    bn: zahl('bn', 4),
    fuss: zahl('bf', BAND_LAGE.fuss),
    nach: zahl('bs', BAND_LAGE.nach),
    bloecke: opt.bloecke || BAND_LAGE.bloecke,
  };
}

/* Eine Animation fuer die Bande.
   Eine Bande hat keine Laenge, also bekommt sie keine: gestaltet wird eine
   nahtlose Kachel, und hier wird sie so oft nebeneinander gelegt, wie das Band
   lang ist, auf die Bandhoehe skaliert.

     Stratos  4 x 2304 x 192, Kachel 1152 -> 8 Stueck auf 9216
     AXA      6 x  960 x  90, Kachel  540 -> 10.67 Stueck auf 5760

   Gezaehlt wird ueber die Elementgrenzen hinweg, nicht je Element neu: das Band
   ist ein einziger Streifen, und das Stapeln ist nur die Art, wie er versendet
   wird. Die letzte Kachel darf mitten durchgeschnitten sein, weil ihre beiden
   Kanten zusammenpassen.

   Was eine Kachel nicht kann: ein einmaliger Effekt ueber die ganze Halle. Dafuer
   muesste die Datei so lang sein wie das Band, und das waere je Halle eine eigene. */
function lottieBand(datei, o) {
  (async () => {
    o = o || {};
    const lage = bandLage(new URLSearchParams(location.search), window.__band || {});
    const { bw, bh, bn } = lage;

    const daten = await hole(datei, o.wort);
    const kachel = daten.w || 1152, hoch = daten.h || 192;
    const mass = bh / hoch;
    const breit = kachel * mass;

    const box = buehne(bw, bh * bn);
    await schriftBereit(daten);

    const felder = [];
    for (let i = 0; i < bn; i++) {
      const platz = lage.bloecke ? lage.bloecke[i] : i;
      const beginn = platz * bw + (lage.nach > 0 && platz >= lage.nach ? lage.fuss : 0);
      const reihe = document.createElement('div');
      Object.assign(reihe.style, { position: 'absolute', left: '0', top: (i * bh) + 'px', width: bw + 'px', height: bh + 'px', overflow: 'hidden' });
      box.appendChild(reihe);
      for (let n = Math.floor(beginn / breit); n * breit < beginn + bw; n++) {
        const feld = document.createElement('div');
        Object.assign(feld.style, {
          position: 'absolute', left: '0', top: '0', width: kachel + 'px', height: hoch + 'px',
          transformOrigin: '0 0',
          transform: 'translateX(' + (n * breit - beginn) + 'px) scale(' + mass + ')',
        });
        reihe.appendChild(feld);
        felder.push(feld);
      }
    }
    melde(await Promise.all(felder.map(feld => spiele(feld, JSON.parse(JSON.stringify(daten))))), dauerIn(daten));
  })().catch(fehler);
}
