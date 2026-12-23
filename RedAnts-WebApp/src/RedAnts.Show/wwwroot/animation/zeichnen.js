/* ==========================================================================
   Die Bausteine, aus denen die Animationen gezeichnet werden
   --------------------------------------------------------------------------
   Farben, Zeitkurven und die wiederkehrenden Bilder. Jede Funktion zeichnet
   in den uebergebenen ctx und haelt sich an die fuenf erlaubten Farben.

   Der Kern der Hohlkugel stammt aus Jans Vorlage
   red_ants_torjubel_einschlag_hohlkugel_3d.html und ist unveraendert
   uebernommen: 26 Loecher nach dem goldenen Winkel, je Bild in 3D gedreht und
   mit destination-out ausgestanzt, dazu das mitrotierende Gitter. Das ist
   gerechnete 3D, kein nachgebautes Bild.

   Schrift ist Poppins, aufrecht. 900 fuer Emotion, 700 und 600 fuer Sachliches.
   ========================================================================== */

const F = CLIP_FARBEN;
const TAKT = 460;

// Beide klemmen auf 0 bis 1. Ohne das liefert eine Zeit vor dem Beginn einen
// Wert unter null, und was daran haengt, wird zu klein statt gar nicht da zu
// sein. Jans Vorlage klemmt genauso.
function imBereich(t) { return Math.max(0, Math.min(1, t)); }
function ruhigRaus(t) { return 1 - Math.pow(1 - imBereich(t), 3); }
function scharfRein(t) { const x = imBereich(t); return x * x * x; }

// Auf jedem Takt kurz anziehen und wieder loslassen.
function takten(ms, ab, hub) {
  if (ms < ab) return 1;
  const phase = ((ms - ab) % TAKT) / TAKT;
  return phase < 0.25 ? 1 + (hub - 1) * (1 - phase / 0.25) : 1;
}

// Auftauchen durch Wachsen, mit kurzem Ueberschwinger.
function wachsen(ms, ab, dauer) {
  if (ms < ab) return 0;
  const t = Math.min(1, (ms - ab) / dauer);
  return 0.58 + ruhigRaus(t) * 0.42 + Math.sin(t * Math.PI) * 0.08;
}

function flaeche(ctx, farbe, W, H) {
  ctx.fillStyle = farbe;
  ctx.fillRect(0, 0, W, H);
}

// Drei Bilder Weiss. Der Schnitt, den man spuert.
function blitz(ctx, ms, ab, W, H, dauer) {
  const lang = dauer || 70;
  if (ms < ab || ms >= ab + lang) return;
  ctx.fillStyle = 'rgba(255,255,255,' + (1 - (ms - ab) / lang).toFixed(3) + ')';
  ctx.fillRect(0, 0, W, H);
}

// Der Kameraruck beim Einschlag: kurz, hart, und danach wieder ruhig.
function ruck(ctx, ms, ab, W, H, lang, weite) {
  const dauer = lang || 260;
  let x = 0, y = 0, mass = 1;
  if (ms >= ab && ms < ab + dauer) {
    const k = 1 - (ms - ab) / dauer;
    x = Math.sin((ms - ab) * 0.16) * (weite || 20) * k;
    y = Math.cos((ms - ab) * 0.12) * (weite || 20) * 0.7 * k;
    mass = 1 + 0.05 * k;
  }
  ctx.translate(W / 2 + x, H / 2 + y);
  ctx.scale(mass, mass);
  ctx.translate(-W / 2, -H / 2);
}

// Die Safe Zone ist 820 breit. Was darueber hinausginge, wird kleiner gesetzt,
// statt am Rand abgeschnitten zu werden: ein langer Vereinsname oder ein langes
// Ereignis darf das Bild nicht sprengen.
const SAFE = 820;

function passend(ctx, text, groesse, gewicht, platz) {
  const breit = platz || SAFE;
  let g = groesse;
  ctx.font = gewicht + ' ' + g + 'px Poppins, sans-serif';
  const gemessen = ctx.measureText(text).width;
  if (gemessen > breit) {
    g = Math.floor(g * breit / gemessen);
    ctx.font = gewicht + ' ' + g + 'px Poppins, sans-serif';
  }
  return g;
}

// Ein Wort, mittig, das beim Auftauchen waechst und auf dem Takt anzieht.
function wort(ctx, text, x, y, groesse, farbe, mass, platz) {
  if (!text) return;
  ctx.save();
  ctx.translate(x, y);
  ctx.scale(mass || 1, mass || 1);
  passend(ctx, text, groesse, 900, platz);
  ctx.fillStyle = farbe;
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
  ctx.fillText(text, 0, 0);
  ctx.restore();
}

function zeile(ctx, text, x, y, groesse, farbe, gewicht, platz) {
  if (!text) return;
  passend(ctx, text, groesse, gewicht || 600, platz);
  ctx.fillStyle = farbe;
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
  ctx.fillText(text, x, y);
}

// Ein Bild in seinen Kasten, ohne es zu verzerren. lot sagt, wo es im Kasten
// haengt: 0 oben, 0.5 mittig, 1 unten. Portraits der Spielerinnen sind einmal
// knapp hochformatig und einmal ganzkoerperlang; auf dieselbe Grundlinie
// gestellt stehen beide gleich gut neben dem Namen.
function einpassen(ctx, bild, x, y, breit, hoch, fuellen, lot) {
  if (!bild) return;
  const mass = fuellen
    ? Math.max(breit / bild.naturalWidth, hoch / bild.naturalHeight)
    : Math.min(breit / bild.naturalWidth, hoch / bild.naturalHeight);
  const b = bild.naturalWidth * mass, h = bild.naturalHeight * mass;
  ctx.save();
  if (fuellen) { ctx.beginPath(); ctx.rect(x, y, breit, hoch); ctx.clip(); }
  ctx.drawImage(bild, x + (breit - b) / 2, y + (hoch - h) * (lot === undefined ? 0.5 : lot), b, h);
  ctx.restore();
}

// Das Vereinszeichen gehoert auf Weiss, nie direkt auf Rot oder Schwarz.
function zeichenAufWeiss(ctx, bild, cx, cy, breit, hoch, mass) {
  ctx.save();
  ctx.translate(cx, cy);
  ctx.scale(mass || 1, mass || 1);
  ctx.fillStyle = F.weiss;
  ctx.beginPath();
  ctx.roundRect(-breit / 2, -hoch / 2, breit, hoch, 18);
  ctx.fill();
  if (bild) einpassen(ctx, bild, -breit / 2 + 24, -hoch / 2 + 24, breit - 48, hoch - 48, false);
  ctx.restore();
}

// Eine weisse Platte mit runden Ecken. Ein Sponsorenlogo steht nur darauf, nie
// direkt auf dem Rot: nur so bleibt es in seinen eigenen Farben lesbar.
function platte(ctx, x, y, breit, hoch, mass, bild) {
  const m = mass === undefined ? 1 : mass;
  if (m <= 0) return;
  ctx.save();
  ctx.translate(x + breit / 2, y + hoch / 2);
  ctx.scale(m, m);
  ctx.fillStyle = F.weiss;
  ctx.beginPath();
  ctx.roundRect(-breit / 2, -hoch / 2, breit, hoch, hoch * 0.17);
  ctx.fill();
  const luft = hoch * 0.13;
  if (bild) einpassen(ctx, bild, -breit / 2 + luft, -hoch / 2 + luft, breit - luft * 2, hoch - luft * 2, false);
  ctx.restore();
}

// Das Bild, das am Schluss stehenbleibt:
//
//   links   das Portrait, so gross wie die Spalte es zulaesst, darunter der Name
//   rechts  die Sponsoren, je auf einer weissen Platte
//
// Das Ereignis steht nicht noch einmal darauf. Es war die ganze Animation lang gross zu
// sehen und laeuft als Ticker weiter ueber die Bande; auf der Karte naehme es nur den
// Platz weg, der dem Portrait gehoert.
//
// Die rechte Spalte ist reserviert. Sie behaelt ihre Breite, auch wenn eine
// Spielerin nur einen Sponsor mitbringt: der Stapel rueckt dann in die Mitte,
// damit jedes Logo ueberall gleich gross erscheint. Bringt sie gar keinen mit,
// ruecken Portrait und Name in die Bildmitte, statt eine leere Spalte zu
// bewachen. Bei einer Strafe steht dort das Strafmass.
//
// Alle Masse haengen an von/bis, dem nutzbaren Streifen: die Wand ist einmal
// 576 und einmal 768 hoch, und bei der Strafe liegt die Karte in einem Kasten,
// der nicht die ganze Wand ist.
function karte(ctx, ms, ab, job, W, H, o) {
  o = o || {};
  const ton = o.farbe || F.beige;
  const auf = (verzug, dauer) => Math.min(1, Math.max(0, (ms - ab - verzug) / (dauer || 180)));
  const von = o.von === undefined ? H * 0.045 : o.von;
  const bis = o.bis === undefined ? H - H * 0.045 : o.bis;
  const hoch = bis - von;

  const werbung = o.werbung ? job.sponsoren.slice(0, 3) : [];
  const strafe = o.strafe && job.strafe ? job.strafe : '';
  const rechts = werbung.length > 0 || strafe.length > 0;

  const rand = W * 0.04;
  const spalteB = W * 0.435;
  const spalteX = W - rand - spalteB;
  const linksB = rechts ? spalteX - rand * 2 : W - rand * 2;
  const mitte = rechts ? rand + linksB / 2 : W / 2;

  // Ohne Namen gehoert die ganze Hoehe dem Portrait: so steht die Werbung
  // neben einer Spielerin, die man ansieht, und nicht neben einem Ausweis.
  const nameH = o.ohneName ? 0 : hoch * 0.27;
  const fotoHoch = hoch - nameH;

  if (job.foto) {
    const m = wachsen(ms, ab, 260);
    if (m > 0) {
      ctx.save();
      ctx.globalAlpha = auf(0);
      ctx.translate(mitte, von + fotoHoch);
      ctx.scale(m, m);
      einpassen(ctx, job.foto, -linksB / 2, -fotoHoch, linksB, fotoHoch, false, 1);
      ctx.restore();
    }
  }

  if (!o.ohneName) [job.vorname, job.nachname].forEach((text, i) => {
    ctx.save();
    ctx.globalAlpha = auf(260 + i * 140);
    zeile(ctx, text, mitte, bis - nameH + nameH * (0.27 + i * 0.46), nameH * 0.4, ton, 800, linksB);
    ctx.restore();
  });

  if (strafe) {
    const plattenH = hoch * 0.33;
    const oben = von + (hoch - plattenH) / 2;
    ctx.save();
    ctx.globalAlpha = auf(560);
    platte(ctx, spalteX, oben, spalteB, plattenH, wachsen(ms, ab + 560, 240));
    zeile(ctx, strafe, spalteX + spalteB / 2, oben + plattenH / 2, plattenH * 0.33, F.dunkel, 800, spalteB * 0.8);
    ctx.restore();
    return;
  }

  // Die Plattenhoehe steht fest, auch bei weniger als drei: drei Logos sollen
  // nicht kleiner sein als eines.
  const luecke = hoch * 0.035;
  const plattenH = (hoch - luecke * 2) / 3;
  const stapel = werbung.length * plattenH + (werbung.length - 1) * luecke;
  werbung.forEach((bild, n) => {
    ctx.save();
    ctx.globalAlpha = auf(500 + n * 150);
    platte(ctx, spalteX, von + (hoch - stapel) / 2 + n * (plattenH + luecke), spalteB, plattenH,
      wachsen(ms, ab + 500 + n * 150, 240), bild);
    ctx.restore();
  });
}

// Der Ticker der Bande: ein Wort alle 576 Pixel, damit die Kachel nahtlos ist.
function ticker(ctx, text, W, H, groesse, farbe, versatz, punktFarbe) {
  // Ein Wort je Feld, und es muss hineinpassen: sonst stossen «BEST PLAYER»
  // und das naechste ohne Luecke aneinander und das Band wird zur Textwand.
  passend(ctx, text, groesse, 900, 576 - 110);
  ctx.fillStyle = farbe;
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
  const feld = 576;
  const schub = ((versatz || 0) % feld + feld) % feld;
  for (let x = -feld; x < W + feld; x += feld) ctx.fillText(text, x + feld / 2 - schub, H / 2);
  ctx.fillStyle = punktFarbe || F.beige;
  for (let x = -feld; x <= W + feld; x += feld) {
    ctx.beginPath();
    ctx.arc(x - schub, H / 2, 9, 0, Math.PI * 2);
    ctx.fill();
  }
}

// Die ausgestanzte Aussenschale entsteht auf einem eigenen Feld, weil
// destination-out sonst alles mitnaehme, was schon darunter liegt.
const kugelFeld = document.createElement('canvas');
const kugelFeldCtx = kugelFeld.getContext('2d');

// 26 gleichmässig auf der Einheitskugel verteilte Löcher (Fibonacci-Verteilung)
const HOLES = [];
const HOLE_COUNT = 26;
const GOLDEN_ANGLE = Math.PI * (3 - Math.sqrt(5));
for (let i = 0; i < HOLE_COUNT; i++) {
  const y = 1 - (i / (HOLE_COUNT - 1)) * 2;
  const rAtY = Math.sqrt(Math.max(0, 1 - y * y));
  const theta = GOLDEN_ANGLE * i;
  HOLES.push({
    x: Math.cos(theta) * rAtY,
    y: y,
    z: Math.sin(theta) * rAtY,
  });
}

function rotate3D(x, y, z, cosX, sinX, cosY, sinY) {
  const x1 = x * cosY + z * sinY;
  const z1 = -x * sinY + z * cosY;
  const y2 = y * cosX - z1 * sinX;
  const z2 = y * sinX + z1 * cosX;
  return { x: x1, y: y2, z: z2 };
}

// Dezentes mitrotierendes IFF-Gittermuster (Breiten- und Längengrade)
function gitter(ctx, r, cosX, sinX, cosY, sinY) {
  ctx.save();
  ctx.strokeStyle = 'rgba(0, 0, 0, 0.14)';
  ctx.lineWidth = Math.max(1, r * 0.012);
  ctx.lineCap = 'round';
  const steps = 48;

  // Breitengrade
  const lats = [-0.66, -0.33, 0, 0.33, 0.66];
  for (let li = 0; li < lats.length; li++) {
    const lat = lats[li] * (Math.PI / 2);
    const y = Math.sin(lat);
    const ringR = Math.cos(lat);
    let drawing = false;
    ctx.beginPath();
    for (let s = 0; s <= steps; s++) {
      const theta = (s / steps) * Math.PI * 2;
      const p = rotate3D(Math.cos(theta) * ringR, y, Math.sin(theta) * ringR, cosX, sinX, cosY, sinY);
      if (p.z > 0) {
        if (!drawing) { ctx.moveTo(p.x * r, p.y * r); drawing = true; }
        else { ctx.lineTo(p.x * r, p.y * r); }
      } else {
        drawing = false;
      }
    }
    ctx.stroke();
  }

  // Längengrade
  const lngCount = 8;
  for (let li = 0; li < lngCount; li++) {
    const phi = (li / lngCount) * Math.PI * 2;
    const cosP = Math.cos(phi), sinP = Math.sin(phi);
    let drawing = false;
    ctx.beginPath();
    for (let s = 0; s <= steps; s++) {
      const lat = -Math.PI / 2 + (s / steps) * Math.PI;
      const ringR = Math.cos(lat);
      const y = Math.sin(lat);
      const p = rotate3D(cosP * ringR, y, sinP * ringR, cosX, sinX, cosY, sinY);
      if (p.z > 0) {
        if (!drawing) { ctx.moveTo(p.x * r, p.y * r); drawing = true; }
        else { ctx.lineTo(p.x * r, p.y * r); }
      } else {
        drawing = false;
      }
    }
    ctx.stroke();
  }
  ctx.restore();
}

// Realistischer 3D-Unihockeyball (3-Ebenen-Hohlkugel-Technik)
function kugel3d(ctx, cx, cy, r, rotX, rotY, bgColor) {
  if (r < 2) return;
  const cosX = Math.cos(rotX), sinX = Math.sin(rotX);
  const cosY = Math.cos(rotY), sinY = Math.sin(rotY);
  const holeBaseR = r * 0.165;
  const wallThickness = Math.max(1.2, r * 0.032);

  const backHoles = [];
  const frontHoles = [];
  for (let i = 0; i < HOLES.length; i++) {
    const h = HOLES[i];
    const p = rotate3D(h.x, h.y, h.z, cosX, sinX, cosY, sinY);
    if (p.z < -0.02) backHoles.push(p);
    else if (p.z > 0.02) frontHoles.push(p);
  }

  ctx.save();
  ctx.translate(cx, cy);

  // EBENE 1: Innenraum / Rückwand + hintere Löcher (z < -0.02)
  ctx.save();
  ctx.beginPath();
  ctx.arc(0, 0, r * 0.992, 0, Math.PI * 2);
  ctx.clip();

  const innerGrad = ctx.createRadialGradient(r * 0.22, r * 0.25, r * 0.08, 0, 0, r);
  innerGrad.addColorStop(0, F.weiss);
  innerGrad.addColorStop(0.28, F.beige);
  innerGrad.addColorStop(0.68, 'rgba(0, 0, 0, 0.72)');
  innerGrad.addColorStop(1, 'rgba(0, 0, 0, 0.88)');
  ctx.fillStyle = innerGrad;
  ctx.fillRect(-r, -r, r * 2, r * 2);

  ctx.fillStyle = 'rgba(0, 0, 0, 0.32)';
  ctx.fillRect(-r, -r, r * 2, r * 2);

  for (let i = 0; i < backHoles.length; i++) {
    const p = backHoles[i];
    const nz = Math.abs(p.z);
    const px = p.x * r * 0.92;
    const py = p.y * r * 0.92;
    const angle = Math.atan2(p.y, p.x);
    ctx.save();
    ctx.translate(px, py);
    ctx.rotate(angle);
    ctx.beginPath();
    ctx.ellipse(0, 0, holeBaseR * 0.9 * nz, holeBaseR * 0.9, 0, 0, Math.PI * 2);
    ctx.fillStyle = bgColor || F.dunkel;
    ctx.fill();
    ctx.lineWidth = Math.max(0.8, r * 0.012);
    ctx.strokeStyle = 'rgba(255, 255, 255, 0.25)';
    ctx.stroke();
    ctx.restore();
  }
  ctx.restore();

  // EBENE 2: Plastik-Wandstärke für vordere Löcher (z > 0.02)
  for (let i = 0; i < frontHoles.length; i++) {
    const p = frontHoles[i];
    const px = p.x * r * 0.955;
    const py = p.y * r * 0.955;
    const angle = Math.atan2(p.y, p.x);
    ctx.save();
    ctx.translate(px - p.x * wallThickness, py - p.y * wallThickness);
    ctx.rotate(angle);
    ctx.beginPath();
    ctx.ellipse(0, 0, holeBaseR * p.z, holeBaseR, 0, 0, Math.PI * 2);
    ctx.lineWidth = Math.max(1.5, wallThickness * 1.15);
    ctx.strokeStyle = 'rgba(227, 216, 178, 0.95)';
    ctx.stroke();
    ctx.restore();
  }

  // EBENE 3: Aussenschale auf Offscreen-Canvas mit destination-out
  const size = Math.ceil(r * 2 + 8);
  if (kugelFeld.width !== size || kugelFeld.height !== size) {
    kugelFeld.width = size;
    kugelFeld.height = size;
  } else {
    kugelFeldCtx.clearRect(0, 0, size, size);
  }

  const half = size / 2;
  kugelFeldCtx.save();
  kugelFeldCtx.translate(half, half);

  kugelFeldCtx.beginPath();
  kugelFeldCtx.arc(0, 0, r, 0, Math.PI * 2);
  const outerGrad = kugelFeldCtx.createRadialGradient(-r * 0.34, -r * 0.34, r * 0.06, 0, 0, r);
  outerGrad.addColorStop(0, F.weiss);
  outerGrad.addColorStop(0.55, F.weiss);
  outerGrad.addColorStop(0.84, 'rgba(227, 216, 178, 0.92)');
  outerGrad.addColorStop(1, 'rgba(0, 0, 0, 0.32)');
  kugelFeldCtx.fillStyle = outerGrad;
  kugelFeldCtx.fill();

  // Mitrotierendes IFF-Gittermuster auf die Aussenschale
  kugelFeldCtx.save();
  kugelFeldCtx.beginPath();
  kugelFeldCtx.arc(0, 0, r, 0, Math.PI * 2);
  kugelFeldCtx.clip();
  gitter(kugelFeldCtx, r, cosX, sinX, cosY, sinY);
  kugelFeldCtx.restore();

  // Vordere Löcher echt ausstanzen
  kugelFeldCtx.globalCompositeOperation = 'destination-out';
  for (let i = 0; i < frontHoles.length; i++) {
    const p = frontHoles[i];
    const px = p.x * r * 0.955;
    const py = p.y * r * 0.955;
    const angle = Math.atan2(p.y, p.x);
    kugelFeldCtx.save();
    kugelFeldCtx.translate(px, py);
    kugelFeldCtx.rotate(angle);
    kugelFeldCtx.beginPath();
    kugelFeldCtx.ellipse(0, 0, holeBaseR * p.z, holeBaseR, 0, 0, Math.PI * 2);
    kugelFeldCtx.fillStyle = F.schwarz;
    kugelFeldCtx.fill();
    kugelFeldCtx.restore();
  }
  kugelFeldCtx.globalCompositeOperation = 'source-over';
  kugelFeldCtx.restore();

  ctx.drawImage(kugelFeld, -half, -half);

  // Scharfer Aussenrand für LED-Wand
  ctx.beginPath();
  ctx.arc(0, 0, r, 0, Math.PI * 2);
  ctx.lineWidth = Math.max(1.2, r * 0.015);
  ctx.strokeStyle = 'rgba(227, 216, 178, 0.85)';
  ctx.stroke();

  ctx.restore();
}

// Logo oder sauberer aufrechter Typografie-Platzhalter auf #FFFFFF

/* --------------------------------------------------------------------------
   Die Zeichen der Anlaesse
   --------------------------------------------------------------------------
   Nicht jeder Anlass soll gleich aussehen. Jeder bekommt sein eigenes Zeichen,
   gezeichnet statt als Bild, damit es auf jeder Flaeche scharf bleibt und
   seine Farbe von der Palette nimmt.

   Alle nehmen dieselben Angaben: Mitte, Groesse, Farbe und eine Phase von 0
   bis 1 ueber ihren Auftritt, aus der sie ihre Bewegung holen.
   -------------------------------------------------------------------------- */

// Best Player: ein Stern, der sich dreht und auf dem Takt anzieht.
function stern(ctx, cx, cy, r, farbe, phase) {
    ctx.save();
    ctx.translate(cx, cy);
    ctx.rotate(phase * 0.5);
    ctx.fillStyle = farbe;
    ctx.beginPath();
    for (let i = 0; i < 10; i++) {
        const w = (i / 10) * Math.PI * 2 - Math.PI / 2;
        const rad = i % 2 ? r * 0.44 : r;
        const x = Math.cos(w) * rad, y = Math.sin(w) * rad;
        i ? ctx.lineTo(x, y) : ctx.moveTo(x, y);
    }
    ctx.closePath();
    ctx.fill();
    ctx.restore();
}

// Starting Six: sechs Punkte, die nacheinander aufgehen. Die Aufstellung.
function sechs(ctx, cx, cy, r, farbe, phase) {
    ctx.save();
    ctx.fillStyle = farbe;
    const abstand = r * 0.78;
    for (let i = 0; i < 6; i++) {
        const an = Math.min(1, Math.max(0, phase * 7 - i));
        if (an <= 0) continue;
        ctx.globalAlpha = an;
        ctx.beginPath();
        ctx.arc(cx + (i - 2.5) * abstand, cy, r * 0.26 * an, 0, Math.PI * 2);
        ctx.fill();
    }
    ctx.restore();
}

// Kader: ein Raster aus Punkten, die von links nach rechts aufgehen.
function raster(ctx, cx, cy, r, farbe, phase) {
    ctx.save();
    ctx.fillStyle = farbe;
    const spalten = 6, reihen = 2, abstand = r * 0.62;
    for (let y = 0; y < reihen; y++) for (let x = 0; x < spalten; x++) {
        const an = Math.min(1, Math.max(0, phase * 9 - (x + y * 0.5)));
        if (an <= 0) continue;
        ctx.globalAlpha = an * 0.9;
        ctx.beginPath();
        ctx.arc(cx + (x - (spalten - 1) / 2) * abstand, cy + (y - (reihen - 1) / 2) * abstand, r * 0.17, 0, Math.PI * 2);
        ctx.fill();
    }
    ctx.restore();
}

// Big Save: ein Schild, auf dem ein Ball abprallt.
function schild(ctx, cx, cy, r, farbe, phase) {
    ctx.save();
    ctx.translate(cx, cy);
    ctx.fillStyle = farbe;
    ctx.beginPath();
    ctx.moveTo(0, -r);
    ctx.lineTo(r * 0.78, -r * 0.62);
    ctx.lineTo(r * 0.78, r * 0.22);
    ctx.quadraticCurveTo(r * 0.78, r * 0.86, 0, r);
    ctx.quadraticCurveTo(-r * 0.78, r * 0.86, -r * 0.78, r * 0.22);
    ctx.lineTo(-r * 0.78, -r * 0.62);
    ctx.closePath();
    ctx.fill();
    // Der Ball prallt ab: er kommt von rechts oben und kehrt um.
    const weg = Math.sin(Math.min(1, phase * 1.6) * Math.PI);
    ctx.beginPath();
    ctx.arc(r * (1.5 - weg * 1.1), -r * (0.9 - weg * 0.5), r * 0.2, 0, Math.PI * 2);
    ctx.fill();
    ctx.restore();
}

// Assist: ein Pfeil, der auf das Tor zeigt und nachsetzt.
function pfeil(ctx, cx, cy, r, farbe, phase) {
    ctx.save();
    ctx.translate(cx + ruhigRaus(Math.min(1, phase * 1.4)) * r * 0.5 - r * 0.25, cy);
    ctx.fillStyle = farbe;
    ctx.beginPath();
    ctx.moveTo(r, 0);
    ctx.lineTo(r * 0.3, -r * 0.62);
    ctx.lineTo(r * 0.3, -r * 0.24);
    ctx.lineTo(-r, -r * 0.24);
    ctx.lineTo(-r, r * 0.24);
    ctx.lineTo(r * 0.3, r * 0.24);
    ctx.lineTo(r * 0.3, r * 0.62);
    ctx.closePath();
    ctx.fill();
    ctx.restore();
}

// Make some Noise: Schallwellen, die nach aussen laufen.
function wellen(ctx, cx, cy, r, farbe, phase) {
    ctx.save();
    ctx.strokeStyle = farbe;
    ctx.lineCap = 'round';
    for (let i = 0; i < 4; i++) {
        const p = ((phase * 2.2 + i * 0.25) % 1);
        ctx.globalAlpha = (1 - p) * 0.9;
        ctx.lineWidth = 14 * (1 - p) + 3;
        ctx.beginPath();
        ctx.arc(cx, cy, r * (0.3 + p), -0.8, 0.8);
        ctx.stroke();
        ctx.beginPath();
        ctx.arc(cx, cy, r * (0.3 + p), Math.PI - 0.8, Math.PI + 0.8);
        ctx.stroke();
    }
    ctx.restore();
}

// Das Zeichen auf einer weissen Platte mit runden Ecken, und ein Ring, der
// auf jedem Takt nach aussen laeuft. Das Schlussbild der Animationen ohne
// Spielerin.
// Ringe, die auf jedem Takt nach aussen laufen. Der ruhige Grund fuer ein
// Schlussbild, das stehenbleibt.
function ringe(ctx, ms, ab, W, H, p) {
  const seit = Math.max(0, ms - ab);
  for (let i = 0; i < 2; i++) {
    const lauf = ((seit + i * TAKT) % (TAKT * 2)) / (TAKT * 2);
    ctx.save();
    ctx.globalAlpha = (1 - lauf) * 0.5;
    ctx.strokeStyle = p.linie;
    ctx.lineWidth = 10 * (1 - lauf) + 2;
    ctx.beginPath();
    ctx.arc(W / 2, H / 2, 190 + lauf * 300, 0, Math.PI * 2);
    ctx.stroke();
    ctx.restore();
  }
}

function zeichenBild(ctx, ms, ab, job, W, H, p) {
  const pal = p || HEIM;
  flaeche(ctx, pal.grund, W, H);
  ringe(ctx, ms, ab, W, H, pal);
  zeichenAufWeiss(ctx, job.logo, W / 2, H / 2, 560, 380, takten(ms, ab, 1.06));
}
