/* ==========================================================================
   Eine Animation ist eine Seite, die die Halle zu einer Zeit zeichnet
   --------------------------------------------------------------------------
   Der Agent haelt die Zeit an und spult jedes Einzelbild einzeln vor. Eine
   Animation muss deshalb nicht laufen koennen, sondern nur antworten. Sie
   beschreibt beide Flaechen der Halle in einer Datei:

     hallenClip({ wort, dauer, wand(ctx, ms, job, W, H), bande(ctx, ms, job, W, H) })

   Beide gehoeren zusammen und nicht in zwei Dateien. Drei Gruende:

     * Die Halle fuehrt sie zusammen. Die WIN4 Stratos bekommt ein einziges
       NDI-Bild: oben links der Screen, rechts daneben schwarz, darunter die
       vier Bandenstreifen. Zwei Dateien muessten erst wieder zusammengesetzt
       werden, und genau das will der komprimierte Weg vermeiden.
     * Sie muessen auf demselben Takt schneiden. Aus einer Datei teilen sie
       sich dieselbe Zeit und koennen gar nicht auseinanderlaufen; als zwei
       Clips, die nacheinander starten, schon.
     * Ein Effekt, der ueber die ganze Halle laeuft, braucht ein gemeinsames
       Koordinatensystem. Jede Kachel weiss durch lage, wo sie auf dem Streifen
       liegt und wo der Screen ihn unterbricht.

   WELCHE FLAECHE GEZEICHNET WIRD
   ------------------------------
   Der Aufrufer waehlt sie mit ?flaeche=

     wand    1024 x 576, der Ausschnitt, den der Agent heute fotografiert.
             Voreinstellung.
     bande   bw x (bh * bn), die gestapelten Streifen der Halle.
     halle   das kombinierte Bild: 2304 breit, oben links die Wand, rechts
             daneben schwarz, ab der Wandhoehe die Streifen.

   DER VERTRAG MIT DEM AGENTEN
   ---------------------------
     window.clip     = { ready: true, duration: <Millisekunden> }
     window.clipSeek = ms => <dieses Bild zeichnen>

   clipSeek gibt es, weil eine Animation mit eigener Uhr nicht in
   document.getAnimations() steht. Der Agent ruft beides auf.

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
   ========================================================================== */

const CLIP_FARBEN = {
  dunkel: '#690907',
  signal: '#C7171A',
  beige: '#E3D8B2',
  schwarz: '#000000',
  weiss: '#FFFFFF',
};

const WAND_BREIT = 1024;
// Zwei Hoehen: mit eingeblendetem Scoreboard bleiben 576 Zeilen, im Vollbild
// deckt der Screen es zu und hat 768. Welche eine Animation will, sagt sie
// selbst; ?hoch= sticht, damit eine Halle, die nur 576 kann, nicht abschneidet.
const WAND_HOCH = 576;
const VOLL_HOCH = 768;
const KACHEL_BREIT = 1152;
const KACHEL_HOCH = 192;

/* Wo die Bandenelemente in der Halle haengen.
   Das Transportbild stapelt sie untereinander, in der Halle haengen sie
   nebeneinander. Welcher Block wohin gehoert, steht hier und nur hier.

   WIN4 Stratos: zwei Elemente links, zwei rechts vom Screen. Der Screen steht
   mitten in der Linie, also ist der Streifen 10240 lang und nicht 9216:

     Bande 1 | Bande 2 |   Screen   | Bande 3 | Bande 4
      2304      2304        1024       2304      2304

   Das Fenster des Screens gehoert der Wand und wird von der Bande nicht
   gezeichnet; die Wand verliert dadurch keine Zeile. Damit die Linie trotzdem
   durchlaeuft, haben beide denselben Grund, und die Bande laesst jedes Wort
   aus, das sonst an der Kante des Screens abbricht.

   NICHT ABGELESEN: dass der erste Block des Transportbildes auf dem linken
   aeusseren Element landet. Umkehren heisst, hier bloecke zu setzen.

   AXA-Arena: ungemessen; dort stehen dieselben Werte, bis jemand nachmisst. */
const BAND_LAGE = { bloecke: null, fuss: 1024, nach: 2 };

function clipParams() {
  return new URLSearchParams(location.search);
}

function clipVorschau() {
  return clipParams().has('preview') || window.__preview === true;
}

function clipFlaeche() {
  const p = clipParams();
  return p.get('flaeche') || window.__flaeche || (window.__band ? 'bande' : 'wand');
}

function clipBandMasse() {
  const p = clipParams(), opt = window.__band || {};
  const zahl = (name, fallback) => Number(p.get(name) || opt[name] || fallback);
  return {
    bw: zahl('bw', 2304),
    bh: zahl('bh', 192),
    bn: zahl('bn', 4),
    fuss: zahl('bf', BAND_LAGE.fuss),
    nach: zahl('bs', BAND_LAGE.nach),
    bloecke: opt.bloecke || BAND_LAGE.bloecke,
  };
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
  const schnitte = ['900 100px Poppins', '700 100px Poppins', '600 100px Poppins', '500 100px Poppins', '300 100px Poppins'];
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

// Zeit und Masse melden und, nur in der Vorschau, von selbst laufen.
//
// Die Masse und die beiden Angaben stehen hier und nicht im Kopf der Seite: die Animation
// baut ihre Buehne selbst, aus dem, was sie braucht, und den Massen, die die Halle mitgibt.
// Nur sie weiss am Ende, wie gross das Bild ist und was darin steckt; der Agent liest es ab.
function clipMelde(zeichneBild, dauer, breit, hoch, bande, scoreboard) {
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
  window.clip = { ready: true, duration: dauer, width: breit, height: hoch, band: bande === true, scoreboard: scoreboard !== false };
}

function clipFehler(e) {
  window.clip = { ready: false, error: String(e && e.stack || e) };
}

/* Die Bande: eine nahtlose Kachel, so oft nebeneinander gelegt, wie das Band
   lang ist, auf die Bandhoehe der Halle skaliert.

     Stratos  4 x 2304 x 192, Kachel 1152 -> 8 Stueck auf 9216
     AXA      6 x  960 x  90, Kachel  540 -> 10.67 Stueck auf 5760

   Gezaehlt wird ueber die Elementgrenzen hinweg, nicht je Element neu: das Band
   ist ein einziger Streifen, und das Stapeln ist nur die Art, wie er versendet
   wird. Die letzte Kachel darf mitten durchgeschnitten sein, weil ihre beiden
   Kanten zusammenpassen. */
function bandStapel(ctx, masse, oben, zeichne, ms, job) {
  // Eine Animation, die nur den Screen beschreibt, laesst die Bande der Halle: dann gibt es
  // hier nichts zu zeichnen, und das ist kein Fehler.
  if (!zeichne) return;
  const { bw, bh, bn, fuss, nach, bloecke } = masse;
  const mass = bh / KACHEL_HOCH, breit = KACHEL_BREIT * mass;
  for (let i = 0; i < bn; i++) {
    const platz = bloecke ? bloecke[i] : i;
    const beginn = platz * bw + (nach > 0 && platz >= nach ? fuss : 0);
    ctx.save();
    ctx.beginPath();
    ctx.rect(0, oben + i * bh, bw, bh);
    ctx.clip();
    ctx.translate(0, oben + i * bh);
    ctx.scale(mass, mass);
    for (let n = Math.floor(beginn / breit); n * breit < beginn + bw; n++) {
      ctx.save();
      ctx.translate((n * breit - beginn) / mass, 0);
      zeichne(ctx, ms, job, KACHEL_BREIT, KACHEL_HOCH, {
        x: n * KACHEL_BREIT,
        lang: bandLang(masse),
        luecke: fuss > 0 ? { von: nach * bw, bis: nach * bw + fuss } : null,
      });
      ctx.restore();
    }
    ctx.restore();
  }
}

// Die Laenge des durchgehenden Streifens, Screen-Fuss eingerechnet.
function bandLang(masse) {
  return masse.bw * masse.bn + (masse.fuss || 0);
}

/* Eine Animation, die beide Flaechen der Halle beschreibt. */
function hallenClip(o) {
  (async () => {
    const flaeche = clipFlaeche();
    const masse = clipBandMasse();

    // Die Animation sagt, was sie braucht, und nichts wird daraus erraten:
    //
    //   mitScoreboard   bleibt das Scoreboard eingeblendet? Dann hat der Screen
    //                   576 Zeilen, sonst deckt er es zu und hat 768.
    //   mitBande        laeuft die Bande mit? Dann gehoert sie ins selbe Bild.
    //
    // Aus diesen beiden waehlt die Halle ihre Playlist. Der Agent liest sie ab,
    // statt sie aus der Bildhoehe zu schliessen, denn zwei Angaben, die
    // dasselbe meinen, laufen frueher oder spaeter auseinander.
    const mitScoreboard = o.mitScoreboard !== false;
    const mitBande = o.mitBande !== false;
    const ganz = Number(clipParams().get('hoch') || (mitScoreboard ? WAND_HOCH : VOLL_HOCH));
    const [job] = await Promise.all([clipJob(), clipSchrift()]);
    job.wort = o.wort || '';

    // Die Wand behaelt ihre ganze Hoehe. Der Streifen laeuft hinter ihr durch:
    // auf den Elementen links und rechts, und im Fenster des Screens steht das
    // Bild der Wand. Zusammen liest es sich, weil beide denselben Grund haben
    // und die Bande die Worte auslaesst, die sonst an der Kante abbrechen.
    const wandBild = (ctx, ms) => {
      ctx.save();
      ctx.beginPath();
      ctx.rect(0, 0, WAND_BREIT, ganz);
      ctx.clip();
      o.wand(ctx, ms, job, WAND_BREIT, ganz);
      ctx.restore();
    };

    let breit, hoch, male;
    if (flaeche === 'bande') {
      breit = masse.bw;
      hoch = masse.bh * masse.bn;
      male = (ctx, ms) => bandStapel(ctx, masse, 0, o.bande, ms, job);
    } else if (flaeche === 'halle') {
      // Das kombinierte Bild der Halle: die Wand oben links, rechts daneben
      // bleibt es schwarz, ab der Wandhoehe liegen die vier Streifen.
      //
      // Auch eine Animation ohne Bande wird hier so gross gebaut. Die Ausgabe des Agenten
      // hat immer die Masse der ganzen Halle, und ein kleineres Bild zoege sie darauf
      // auseinander: die Spielerin stuende gestaucht zwischen zwei schwarzen Balken. Ohne
      // Bande bleibt der untere Teil schwarz, und die Halle oeffnet ohnehin die Playlist
      // ohne Bande, weil window.clip.band das sagt.
      breit = masse.bw;
      hoch = ganz + masse.bh * masse.bn;
      male = (ctx, ms) => {
        wandBild(ctx, ms);
        if (mitBande) bandStapel(ctx, masse, ganz, o.bande, ms, job);
      };
    } else {
      breit = WAND_BREIT;
      hoch = ganz;
      male = wandBild;
    }

    const ctx = clipBuehne(breit, hoch).getContext('2d');
    clipMelde(ms => {
      ctx.save();
      ctx.clearRect(0, 0, breit, hoch);
      male(ctx, ms);
      ctx.restore();
    }, o.dauer, breit, hoch, mitBande, mitScoreboard);
  })().catch(clipFehler);
}
