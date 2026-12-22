/* ==========================================================================
   Eine Animation ist eine Seite, die ein Bild zu einer Zeit zeichnet
   --------------------------------------------------------------------------
   Der Agent haelt die Zeit an und spult jedes Einzelbild einzeln vor. Eine
   Animation muss deshalb nicht laufen koennen, sondern nur antworten:

     zeichne(ctx, ms, job, W, H)

   Dieselbe Zeit ergibt immer dasselbe Bild, unabhaengig davon, wie schnell
   der Rechner ist. Alles andere, Job laden, Schrift holen, Bilder holen,
   Buehne bauen, Zeit melden, macht diese Datei.

   DER VERTRAG MIT DEM AGENTEN
   ---------------------------
     window.clip     = { ready: true, duration: <Millisekunden> }
     window.clipSeek = ms => <dieses Bild zeichnen>

   clipSeek gibt es, weil eine Animation mit eigener Uhr nicht in
   document.getAnimations() steht. Der Agent ruft beides auf, wer nur das eine
   kennt, ignoriert das andere.

   DER JOB
   -------
   Was zeichne() bekommt, ist fertig aufbereitet; Bilder sind geladen, nicht
   erst angefordert:

     job.wort        das Ereignis, zum Beispiel «TOOOR!»
     job.vorname     job.nachname   job.nummer   job.verein   job.strafe
     job.foto        job.logo       Bild oder null
     job.sponsoren   Liste von Bildern, kann leer sein

   Fehlt etwas, ist es leer oder null. Eine Animation prueft das selbst und
   laesst die Stelle weg, statt einen Platzhalter zu zeichnen.

   DIE FLAECHEN
   ------------
     Wand   wandClip(...)   1024 x 576. Das ist der Ausschnitt, den der Agent
            fotografiert. Die WIN4 Stratos zeigt alle 576 Zeilen, die
            AXA-Arena die oberen rund 500, unverzerrt, weil 1024 x 502 genau
            ihr Verhaeltnis ist. Eine Datei reicht fuer beide Hallen.
     Bande  bandenClip(...) eine nahtlose Kachel, die so oft nebeneinander
            gelegt wird, wie das Band lang ist. Siehe BAND_LAGE.
   ========================================================================== */

const CLIP_FARBEN = {
  dunkel: '#690907',
  signal: '#C7171A',
  beige: '#E3D8B2',
  schwarz: '#000000',
  weiss: '#FFFFFF',
};

/* Wo die Bandenelemente in der Halle haengen.
   Das Transportbild stapelt sie untereinander, in der Halle haengen sie
   nebeneinander. Welcher Block wohin gehoert, steht hier und nur hier.

   WIN4 Stratos: zwei Elemente links, zwei rechts vom Screen, und der Fuss des
   Screens laeuft nahtlos dazwischen. Der durchgehende Streifen ist damit
   10240 lang und nicht 9216:

     Bande 1 | Bande 2 | Screen-Fuss | Bande 3 | Bande 4
      2304      2304        1024        2304      2304

   NICHT ABGELESEN: dass der erste Block des Transportbildes auf dem linken
   aeusseren Element landet. Umkehren heisst, hier bloecke zu setzen.

   AXA-Arena: ungemessen. Ohne Angabe haengen die Elemente am Stueck. */
const BAND_LAGE = { bloecke: null, fuss: 0, nach: 0 };

function clipParams() {
  return new URLSearchParams(location.search);
}

function clipVorschau() {
  return clipParams().has('preview') || window.__preview === true;
}

async function clipJob() {
  const id = clipParams().get('job') || window.__job || '';
  let roh = {};
  try { roh = await (await fetch('job/' + encodeURIComponent(id), { cache: 'no-store' })).json(); }
  catch (e) { roh = {}; }

  const strafen = { '2': '2 Minuten', '22': '2+2 Minuten', '10': '10 Minuten', 'match': 'Matchstrafe' };
  const [foto, logo, ...werbung] = await Promise.all(
    [roh.photo, roh.logo, ...(roh.sponsors || [])].map(ladeBild));

  return {
    wort: '',
    vorname: roh.first || '',
    nachname: roh.last || '',
    nummer: roh.number ? '#' + roh.number : '',
    verein: roh.club || '',
    strafe: strafen[roh.penalty] || '',
    foto, logo,
    sponsoren: werbung.filter(Boolean),
  };
}

function ladeBild(quelle) {
  if (!quelle) return Promise.resolve(null);
  return new Promise(fertig => {
    const bild = new Image();
    bild.onload = () => fertig(bild);
    bild.onerror = () => fertig(null);
    bild.src = quelle;
  });
}

// Canvas misst jeden Buchstaben selbst. Misst es mit einer Ersatzschrift, weil
// Poppins noch nicht da ist, steht der Text falsch im Raum. document.fonts.ready
// wartet nur auf das, was die Seite schon angefordert hat.
async function clipSchrift() {
  const schnitte = ['900 100px Poppins', '700 100px Poppins', '600 100px Poppins'];
  try { await Promise.all(schnitte.map(s => document.fonts.load(s))); } catch (e) { /* dann eben ohne */ }
  await document.fonts.ready;
}

function clipBuehne(breit, hoch) {
  const leinwand = document.createElement('canvas');
  leinwand.width = breit;
  leinwand.height = hoch;
  leinwand.id = 'solo';
  document.body.appendChild(leinwand);
  document.body.classList.add('solo');
  if (clipVorschau()) {
    const passe = () => {
      if (!innerWidth) { requestAnimationFrame(passe); return; }
      leinwand.style.transformOrigin = '0 0';
      leinwand.style.transform = 'scale(' + (innerWidth / breit) + ')';
    };
    passe();
    addEventListener('resize', passe);
  }
  return leinwand;
}

// Zeit melden und, nur in der Vorschau, von selbst laufen.
function clipMelde(zeichneBild, dauer) {
  window.clipSeek = ms => zeichneBild(Math.max(0, Math.min(ms, dauer)));
  window.clipSeek(0);
  if (clipVorschau()) {
    // requestAnimationFrame meldet die Zeit des Bildbeginns, und die kann vor
    // dem performance.now() von eben liegen. Ohne clipSeek, das abfaengt, kaeme
    // das erste Vorschaubild mit negativer Zeit an.
    const start = performance.now();
    const lauf = jetzt => { window.clipSeek(Math.max(0, jetzt - start) % dauer); requestAnimationFrame(lauf); };
    requestAnimationFrame(lauf);
  }
  window.clip = { ready: true, duration: dauer };
}

function clipFehler(e) {
  window.clip = { ready: false, error: String(e && e.stack || e) };
}

/* Eine Animation fuer die Wand. */
function wandClip(o) {
  (async () => {
    const breit = o.breite || 1024, hoch = o.hoehe || 576;
    const [job] = await Promise.all([clipJob(), clipSchrift()]);
    job.wort = o.wort || '';
    const ctx = clipBuehne(breit, hoch).getContext('2d');
    clipMelde(ms => {
      ctx.save();
      ctx.clearRect(0, 0, breit, hoch);
      o.zeichne(ctx, ms, job, breit, hoch);
      ctx.restore();
    }, o.dauer);
  })().catch(clipFehler);
}

/* Eine Animation fuer die Bande.
   Eine Bande hat keine Laenge, also bekommt sie keine: gezeichnet wird eine
   nahtlose Kachel, und hier wird sie so oft nebeneinander gelegt, wie das Band
   lang ist, auf die Bandhoehe der Halle skaliert.

     Stratos  4 x 2304 x 192, Kachel 1152 -> 8 Stueck auf 9216
     AXA      6 x  960 x  90, Kachel  540 -> 10.67 Stueck auf 5760

   Gezaehlt wird ueber die Elementgrenzen hinweg, nicht je Element neu: das Band
   ist ein einziger Streifen, und das Stapeln ist nur die Art, wie er versendet
   wird. Die letzte Kachel darf mitten durchgeschnitten sein, weil ihre beiden
   Kanten zusammenpassen. */
function bandenClip(o) {
  (async () => {
    const p = clipParams(), opt = window.__band || {};
    const zahl = (name, fallback) => Number(p.get(name) || opt[name] || fallback);
    const bw = zahl('bw', 2304), bh = zahl('bh', 192), bn = zahl('bn', 4);
    const fuss = zahl('bf', BAND_LAGE.fuss), nach = zahl('bs', BAND_LAGE.nach);
    const bloecke = opt.bloecke || BAND_LAGE.bloecke;

    const kw = o.breite || 1152, kh = o.hoehe || 192;
    const mass = bh / kh, breit = kw * mass;

    const [job] = await Promise.all([clipJob(), clipSchrift()]);
    job.wort = o.wort || '';
    const ctx = clipBuehne(bw, bh * bn).getContext('2d');

    clipMelde(ms => {
      ctx.save();
      ctx.clearRect(0, 0, bw, bh * bn);
      for (let i = 0; i < bn; i++) {
        const platz = bloecke ? bloecke[i] : i;
        const beginn = platz * bw + (nach > 0 && platz >= nach ? fuss : 0);
        ctx.save();
        ctx.beginPath();
        ctx.rect(0, i * bh, bw, bh);
        ctx.clip();
        ctx.translate(0, i * bh);
        ctx.scale(mass, mass);
        for (let n = Math.floor(beginn / breit); n * breit < beginn + bw; n++) {
          ctx.save();
          ctx.translate((n * breit - beginn) / mass, 0);
          o.zeichne(ctx, ms, job, kw, kh);
          ctx.restore();
        }
        ctx.restore();
      }
      ctx.restore();
    }, o.dauer);
  })().catch(clipFehler);
}
