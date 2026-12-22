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

  for (const ebene of daten.layers || []) {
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

/* Eine Animation abspielen. Die Buehne ist so gross wie die Datei, darum
   bestimmt die Datei, welche Flaeche sie meint:

     Wand    1024 × 576. Das ist der Ausschnitt, den der Agent fotografiert;
             sichtbar bleibt davon je nach Halle nur der obere Teil.
     Bande   2304 × 768, also vier Streifen zu 2304 × 192 uebereinander, welche
             die Steuerung zu einem langen Band aufrollt. Die Stapelung steht
             in der Datei, hier wird nichts gekachelt. */
function lottieClip(datei, o) {
  (async () => {
    o = o || {};
    const daten = await hole(datei, o.wort);
    const box = buehne(daten.w || 1024, daten.h || 576);
    await schriftBereit(daten);
    melde([await spiele(box, daten)], dauerIn(daten));
  })().catch(fehler);
}
