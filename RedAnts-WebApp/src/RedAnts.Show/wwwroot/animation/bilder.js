/* ==========================================================================
   Die Bilder, aus denen die Animationen bestehen
   --------------------------------------------------------------------------
   Was uns gehoert, folgt der Torvorlage: harte Schnitte auf dem Takt,
   Weiss-Blitze am Schnitt, Kameraruck, ein Fokus-Splitter, und am Schluss ein
   ruhiges Bild, das neun Sekunden haengen bleibt. Jeder Anlass bekommt dabei
   sein eigenes Zeichen, damit nicht alles gleich aussieht.

   Was den Gegnerinnen gilt, sieht anders aus: die graue Tafel, ruhig, fast
   ohne Bewegung. Ein Gegentor ist kein eigener Treffer, und es soll sich auch
   nicht so anfuehlen.

   Die fliegende Hohlkugel bleibt den eigenen Toren vorbehalten.

   DIE FAMILIEN
   ------------
     torBild        Tor: Kugel, Wort, Splitter, Schluss
     spielerinBild  Tor Speaker, Assist: ohne Vorspann, gleich die Spielerin
     jubelBild      Big Save: Zeichen des Anlasses, Wort, Splitter, Spielerin
     listeBild      Best Player, Kader, Starting Six: ruhiger, mit ihrem Zeichen
     strafeBild     Strafe Heim: die Spielerin, dann Boxplay
     gastBild       alles, was den Gegnerinnen gilt: die graue Tafel
     ansageBild     Powerplay, Boxplay allein: Trillerpfeife, ohne Spielerin
     rufBild        Eigentor, Make some Noise: nur das Wort
     tafelBild      Gewinnspiel: ein Wort, ein Satz, das Zeichen, dann steht es
     timeoutBild    Timeout: ohne Schnitt, die Seite traegt die Farbe
     gastroBild     das Buffet des Win4: eine Folge kurzer Zeilen
     bandenBild     die Bandenkachel

   Alles, was zaehlt, liegt ueber 500: die AXA-Arena schneidet unten ab.
   ========================================================================== */

const HEIM = {
  grund: F.dunkel,
  laut: F.signal,
  lautSchrift: F.weiss,
  schrift: F.beige,
  banderole: F.signal,
  linie: F.signal,
};

/* Die Farben der Gast-Tafel. Sie stehen ausserhalb der fuenf Vereinsfarben,
   und das ist Absicht: die Gegnerinnen bekommen kein Vereinsrot, sondern ihr
   eigenes Grau.

   Der Grund ist dunkel, wie er es immer war: eine Tafel, die zwischen unseren
   Bildern haengt, soll die Halle nicht aufhellen, und die Schrift steht darauf
   hell.

   Hell ist nur das Feld hinter dem Portrait. Die Koepfe der Gegnerinnen kommen
   aus fremden Mannschaftsbildern und sind oft grob freigestellt; auf dunklem
   Grund leuchtet jeder Rand um Haare und Schultern auf, vor dem hellen Feld
   verschwindet er. */
const GRAU = {
  obenGrund: '#23211F',
  untenGrund: '#171513',
  panelOben: '#F3F1ED',
  panelMitte: '#E4E1DB',
  panelUnten: '#C6C1B9',
  titel: '#D8D4CD',
  text: '#A8A39B',
  name: '#F0ECE4',
};

// Auftauchen auf dem Takt: von klein, kurz darueber hinaus, dann ruhig atmen.
function anschlag(ms, ab) {
  const seit = ms - ab;
  if (seit < 0) return 0.60;
  if (seit < 150) return 0.60 + 0.46 * ruhigRaus(seit / 150);
  if (seit < 270) return 1.06 - 0.06 * ruhigRaus((seit - 150) / 120);
  return takten(ms, ab, 1.065);
}

// Eine Blende von 0 bis 1, die bei ab beginnt.
function blende(ms, ab, dauer) {
  return Math.min(1, Math.max(0, (ms - ab) / (dauer || 240)));
}

// Das Wort, in drei Streifen zerrissen und wieder zusammengesetzt. Zweimal je
// Auftritt, damit die Szene nicht stehenbleibt.
function splitterWort(ctx, text, W, H, ms, ab, groesse, farbe) {
  const puls = takten(ms, ab, 1.07);
  const seit = ms - ab;
  let bruch = 0;
  if (seit > 120 && seit < 490) bruch = Math.sin(((seit - 120) / 370) * Math.PI);
  else if (seit > 700 && seit < 1040) bruch = Math.sin(((seit - 700) / 340) * Math.PI) * 0.85;

  [[0, H * 0.41, -68], [H * 0.41, H * 0.60, 82], [H * 0.60, H, -56]].forEach(function (s) {
    ctx.save();
    ctx.beginPath();
    ctx.rect(0, s[0], W, s[1] - s[0]);
    ctx.clip();
    wort(ctx, text, W / 2 + s[2] * bruch, H / 2 + 6, groesse, farbe, puls);
    ctx.restore();
  });
}

// Eine Linie, die aufzieht. Setzt dem Schlussbild einen Deckel auf.
function deckel(ctx, ms, ab, W, farbe, y) {
  const breite = 820 * Math.min(1, Math.max(0, (ms - ab) / 320));
  if (breite <= 0) return;
  ctx.fillStyle = farbe;
  ctx.fillRect(W / 2 - breite / 2, y === undefined ? 60 : y, breite, 8);
}

/* --------------------------------------------------------------------------
   Tor, Tor Heim. Die Kugel fliegt in die Kamera, schlaegt ein, und danach
   traegt das Wort. Dies ist die Vorlage, an der sich alles Eigene ausrichtet.
   -------------------------------------------------------------------------- */
function torBild(ctx, ms, job, W, H, o) {
  // Mit Spielerin wird die Einleitung kurz gehalten: wer getroffen hat, ist das,
  // worauf die Halle wartet. Ohne Spielerin traegt das Wort laenger, denn danach
  // kommt nur noch das Zeichen.
  // Mit Spielerin gibt es genau eine Einleitung: der Einschlag, dann sie. Ohne
  // Spielerin traegt das Wort weiter, denn danach kommt nur noch das Zeichen.
  const p = o.p, karteFolgt = o.ende === 'karte';
  const S1 = karteFolgt ? 700 : 900;
  const S2 = karteFolgt ? 700 : 2500;
  const S3 = karteFolgt ? 700 : 3900;
  ruck(ctx, ms, S1, W, H);

  if (ms < S1) {
    flaeche(ctx, p.grund, W, H);
    const flug = scharfRein(ms / S1);
    kugel3d(ctx, W / 2, H / 2 + 24 * (1 - flug), 24 + 440 * flug, ms * 0.0085, ms * 0.013, p.grund);
  } else if (ms < S2) {
    flaeche(ctx, p.grund, W, H);
    wort(ctx, job.wort, W / 2, H / 2 + 10, 228, p.schrift, anschlag(ms, S1));
  } else if (ms < S3) {
    flaeche(ctx, p.laut, W, H);
    splitterWort(ctx, job.wort, W, H, ms, S2, 228, p.lautSchrift);
  } else if (karteFolgt) {
    flaeche(ctx, p.grund, W, H);
    karte(ctx, ms, S3, job, W, H, { farbe: p.schrift, werbung: true });
  } else {
    zeichenBild(ctx, ms, S3, job, W, H, p);
  }

  [S1, S2, S3].filter((t, i, alle) => alle.indexOf(t) === i).forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Assist, Big Save. Statt der Kugel steht hier das Zeichen des Anlasses: ein
   Pfeil, der nachsetzt, oder ein Schild, an dem der Ball abprallt.
   -------------------------------------------------------------------------- */
function jubelBild(ctx, ms, job, W, H, o) {
  // Eine Einleitung, nicht drei: das Zeichen des Anlasses, dann die Spielerin.
  const p = o.p, S1 = 700;
  ruck(ctx, ms, S1, W, H, 200, 14);

  if (ms < S1) {
    flaeche(ctx, p.grund, W, H);
    if (o.zeichen) o.zeichen(ctx, W / 2, H / 2, 150, p.schrift, ms / S1);
    wort(ctx, job.wort, W / 2, H / 2 + 200, 92, p.schrift, anschlag(ms, 120));
  } else {
    flaeche(ctx, p.grund, W, H);
    karte(ctx, ms, S1, job, W, H, { farbe: p.schrift, werbung: true });
  }

  blitz(ctx, ms, S1, W, H);
}

/* --------------------------------------------------------------------------
   Tor Speaker, Assist. Ohne Vorspann: keine Kugel, kein Pfeil, kein Aufbau.
   Die Spielerin steht vom ersten Bild an da, und das Ereignis steht im
   Signalband ueber ihr.

   Der Grund ist der Ablauf in der Halle: diese beiden Tasten kommen, wenn das
   Tor schon gefallen und gejubelt ist. Wer es war, ist dann die ganze Frage,
   und eine Einleitung davor waere nur Wartezeit.
   -------------------------------------------------------------------------- */
// Das Signalband ueber der Karte: das Ereignis, gross, auf dem Vereinsrot. Es
// gibt zurueck, wieviel Hoehe es der Karte wegnimmt, damit beide dieselbe Zahl
// rechnen und das Portrait nicht darunter verschwindet.
function signalband(ctx, ms, ab, job, W, H, p) {
  const hoch = H * 0.17;
  ctx.fillStyle = p.laut;
  ctx.fillRect(0, 0, W, hoch);
  wort(ctx, job.wort, W / 2, hoch / 2, hoch * 0.62, p.lautSchrift, takten(ms, ab, 1.05));
  return hoch;
}

function spielerinBild(ctx, ms, job, W, H, o) {
  const p = (o && o.p) || HEIM;
  flaeche(ctx, p.grund, W, H);

  const bandHoch = signalband(ctx, ms, 0, job, W, H, p);

  // Der Auftritt liegt vor der Zeit null: das erste Bild steht schon fertig da.
  // Unter dem Band bleibt nur wenig Luft, denn was das Band nimmt, fehlt dem
  // Portrait, und angesehen wird die Spielerin.
  karte(ctx, ms, -1000, job, W, H, {
    farbe: p.schrift,
    werbung: true,
    von: bandHoch + H * 0.03,
    bis: H - H * 0.035,
  });
}

/* --------------------------------------------------------------------------
   Best Player, Kader, Starting Six der Red Ants. Hier wird jemand vorgestellt,
   nicht gejubelt: ein Schnitt weniger, das Zeichen des Anlasses neben dem
   Wort, und die Spielerin steht laenger.

   Mit band bleibt das Ereignis im Signalband ueber ihr stehen, statt mit dem
   Vorspann zu verschwinden. Das braucht, wer die Bande nicht mitnimmt: laeuft
   dort Werbung, stuende das Wort sonst nirgends mehr.
   -------------------------------------------------------------------------- */
function listeBild(ctx, ms, job, W, H, o) {
  // Kader und Starting Six stellen eine Spielerin nach der anderen vor. Eine
  // Einleitung vor jeder waere beim dritten Mal eine Wartezeit, also faellt sie
  // dort weg und die Karte steht vom ersten Bild an.
  const p = o.p, sofort = o.sofort === true;
  const S1 = sofort ? 0 : 800, S2 = sofort ? 0 : 800;
  if (!sofort) ruck(ctx, ms, S1, W, H, 180, 10);

  const k = H / 576;
  if (ms < S1) {
    flaeche(ctx, p.grund, W, H);
    const breite = 820 * Math.min(1, ruhigRaus(ms / 380));
    ctx.save();
    ctx.translate(W / 2, 250 * k);
    ctx.rotate(-0.052);
    ctx.fillStyle = p.banderole;
    ctx.fillRect(-breite / 2, -66 * k, breite, 132 * k);
    ctx.restore();
    wort(ctx, job.wort, W / 2, 268 * k, 82 * k, p.schrift, anschlag(ms, 0), 700);
    if (o.zeichen) {
      ctx.save();
      ctx.globalAlpha = blende(ms, 260, 300);
      o.zeichen(ctx, W / 2, 414 * k, 54 * k, p.schrift, Math.max(0, (ms - 260) / 700));
      ctx.restore();
    }
  } else if (ms < S2) {
    flaeche(ctx, p.laut, W, H);
    splitterWort(ctx, job.wort, W, H, ms, S1, 150, p.lautSchrift);
  } else {
    flaeche(ctx, p.grund, W, H);
    // Sofort heisst sofort: die Karte beginnt ihren Auftritt vor dem ersten Bild,
    // damit das erste Bild schon die Spielerin zeigt und nicht eine leere Flaeche.
    const ab = sofort ? -1000 : S2;
    const bandHoch = o.band ? signalband(ctx, ms, S2, job, W, H, p) : 0;
    karte(ctx, ms, ab, job, W, H, bandHoch
      ? { farbe: p.schrift, werbung: true, von: bandHoch + H * 0.03, bis: H - H * 0.035 }
      : { farbe: p.schrift, werbung: true });
  }

  [S1, S2].filter(t => t > 0).forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Strafe Heim. Die bestrafte Spielerin, und zuletzt das, worauf es der Halle
   ankommt: Boxplay.

   Mit sofort faellt die Trillerpfeife davor weg: wer sitzt, ist die Nachricht,
   und die Halle hat den Pfiff der Schiedsrichterin gerade selbst gehoert.
   -------------------------------------------------------------------------- */
function strafeBild(ctx, ms, job, W, H, o) {
  const sofort = o.sofort === true;
  const S1 = sofort ? 0 : 800, S2 = 3400;
  [S1, S2].filter(t => t > 0).forEach(t => ruck(ctx, ms, t, W, H, 180, 0));
  const p = o.p;

  if (ms < S1) {
    flaeche(ctx, p.grund, W, H);
    pfeife(ctx, W / 2 + 14, H / 2 + 24, 0.72 + 0.36 * ruhigRaus(Math.min(1, ms / 260)), ms / S1, p.linie);
  } else if (ms < S2) {
    flaeche(ctx, p.grund, W, H);
    // Vor der Zeit null begonnen heisst: das erste Bild zeigt sie schon ganz.
    karte(ctx, ms, sofort ? -1000 : S1, job, W, H, { farbe: p.schrift, strafe: true });
  } else {
    flaeche(ctx, p.laut, W, H);
    splitterWort(ctx, o.betonung, W, H, ms, S2, 168, p.lautSchrift);
    ctx.save();
    ctx.globalAlpha = blende(ms, S2 + 500, 300);
    zeile(ctx, job.strafe, W / 2, H - 92, 44, p.lautSchrift, 600);
    ctx.restore();
  }

  [S1, S2].filter(t => t > 0).forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Alles, was den Gegnerinnen gilt: Gegentor, Assist, Best Player, Starting
   Six, Kader und ihre Strafe.

   Die graue Tafel, Zug um Zug: Verlauf im Grund, Panel rechts mit dem Foto,
   Zeichen und Verein oben links, darunter Titel, Strich, Nummer und Name.
   Keine Schnitte, keine Blitze, kein Splitter; alles blendet nur auf.

   Zwei Schalter:

     sofort     ohne Aufbau, alles steht im ersten Bild
     ohneWort   ohne den Titel, denn er laeuft schon auf der Bande
   -------------------------------------------------------------------------- */
function gastBild(ctx, ms, job, W, H, o) {
  o = o || {};
  // Wird eine Liste schnell runtergelesen, waere ein Aufbau vor jeder
  // Spielerin nur Wartezeit. Dann stehen alle Blenden von Anfang an offen.
  const auf = (ab, dauer) => (o.sofort ? 1 : blende(ms, ab, dauer));

  const k = H / 576;
  const grund = ctx.createLinearGradient(0, 0, 0, H);
  grund.addColorStop(0, GRAU.obenGrund);
  grund.addColorStop(1, GRAU.untenGrund);
  ctx.fillStyle = grund;
  ctx.fillRect(0, 0, W, H);

  const panel = ctx.createLinearGradient(0, 0, 0, H);
  panel.addColorStop(0, GRAU.panelOben);
  panel.addColorStop(0.28, GRAU.panelOben);
  panel.addColorStop(0.62, GRAU.panelMitte);
  panel.addColorStop(1, GRAU.panelUnten);
  ctx.save();
  ctx.globalAlpha = auf(0, 420);
  ctx.fillStyle = panel;
  ctx.fillRect(W - 480, 0, 480, H);
  ctx.restore();

  // Das Bild steht auf der Unterkante und fuellt das Panel bis zum Rand. Bliebe darunter
  // ein Streifen des Grundes stehen, saehe es aus, als haetten die Gegnerinnen einen
  // Strich unter dem Kinn.
  if (job.foto) {
    ctx.save();
    ctx.globalAlpha = auf(240, 520);
    einpassen(ctx, job.foto, W - 480, H - 480 * k, 480, 480 * k, false, 1);
    ctx.restore();
  }

  if (job.logo) {
    ctx.save();
    ctx.globalAlpha = auf(160, 360);
    einpassen(ctx, job.logo, 40, 34 * k, 110, 104 * k, false);
    ctx.restore();
  }

  ctx.textAlign = 'left';
  ctx.textBaseline = 'top';

  ctx.save();
  ctx.globalAlpha = auf(240, 360);
  ctx.fillStyle = GRAU.text;
  passend(ctx, (job.verein || '').toUpperCase(), 24 * k, 600, 340);
  ctx.fillText((job.verein || '').toUpperCase(), 166, 62 * k);
  ctx.restore();

  // Der Titel endet vor dem Panel, wie im alten Layout: 460 statt der ganzen
  // Breite. Ein langes Wort wird kleiner gesetzt, nicht abgeschnitten.
  if (!o.ohneWort) {
    ctx.save();
    ctx.globalAlpha = auf(420, 420);
    ctx.fillStyle = GRAU.titel;
    passend(ctx, job.wort, 120 * k, 300, 460);
    ctx.fillText(job.wort, 34, 160 * k);
    ctx.restore();
  }

  // Der Strich traegt alles, was unter ihm steht. Faellt der Titel weg, rueckt
  // der ganze Block nach oben, statt eine Luecke zu bewachen.
  const strichY = (o.ohneWort ? 285 : 336) * k;
  const strich = 60 * auf(760, 300);
  if (strich > 0) {
    ctx.fillStyle = GRAU.text;
    ctx.fillRect(40, strichY, strich, 4);
  }

  if (job.strafe) {
    ctx.save();
    ctx.globalAlpha = auf(860, 300);
    ctx.font = '500 ' + (30 * k) + 'px Poppins, sans-serif';
    ctx.fillStyle = GRAU.text;
    ctx.fillText(job.strafe, 116, strichY - 18 * k);
    ctx.restore();
  }

  ctx.save();
  ctx.globalAlpha = auf(980, 300);
  ctx.font = '400 ' + (44 * k) + 'px Poppins, sans-serif';
  ctx.fillStyle = GRAU.titel;
  ctx.fillText(job.nummer, 40, strichY + 20 * k);
  ctx.restore();

  ctx.save();
  ctx.globalAlpha = auf(1140, 300);
  ctx.fillStyle = GRAU.text;
  passend(ctx, (job.vorname || '').toUpperCase(), 30 * k, 500, 470);
  ctx.fillText((job.vorname || '').toUpperCase(), 40, strichY + 82 * k);
  ctx.restore();

  ctx.save();
  ctx.globalAlpha = auf(1280, 300);
  ctx.fillStyle = GRAU.name;
  passend(ctx, (job.nachname || '').toUpperCase(), 54 * k, 600, 470);
  ctx.fillText((job.nachname || '').toUpperCase(), 38, strichY + 116 * k);
  ctx.restore();

  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
}

/* --------------------------------------------------------------------------
   Powerplay und Boxplay allein, ohne Spielerin. Die Trillerpfeife, dann wen
   es trifft und was daraus folgt. Nach Jans Vorlage.
   -------------------------------------------------------------------------- */
function ansageBild(ctx, ms, job, W, H, o) {
  const p = o.p, S1 = 1200, S2 = 2500, S3 = 3900, S4 = 5200;
  [S1, S2, S3, S4].forEach(t => ruck(ctx, ms, t, W, H, 180, 0));

  if (ms < S1) {
    flaeche(ctx, p.grund, W, H);
    pfeife(ctx, W / 2 + 14, H / 2 + 24, 0.72 + 0.36 * ruhigRaus(Math.min(1, ms / 260)), ms / S1, p.linie);
  } else if (ms < S2) {
    flaeche(ctx, p.grund, W, H);
    const mass = anschlag(ms, S1);
    wort(ctx, o.oben, W / 2, H / 2 - 68, 154, F.beige, mass);
    wort(ctx, o.unten, W / 2, H / 2 + 82, 142, o.untenFarbe, mass);
  } else if (ms < S3) {
    flaeche(ctx, p.laut, W, H);
    wort(ctx, job.wort, W / 2, H / 2 + 6, 136, p.lautSchrift, anschlag(ms, S2));
  } else if (ms < S4) {
    flaeche(ctx, p.grund, W, H);
    splitterWort(ctx, job.wort, W, H, ms, S3, 136, p.schrift);
  } else if (o.ohneZeichen) {
    flaeche(ctx, p.grund, W, H);
    ringe(ctx, ms, S4, W, H, p);
    wort(ctx, job.wort, W / 2, H / 2 + 6, 150, p.schrift, takten(ms, S4, 1.05));
  } else {
    zeichenBild(ctx, ms, S4, job, W, H, p);
  }

  [S1, S2, S3, S4].forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Werbung. Eine Spielerin steht acht Sekunden still, damit ihre Sponsoren
   gelesen werden koennen: kein Name, keine Nummer, kein Anlass, kein Schnitt.
   Hier geht es nicht um sie, sondern um die Logos neben ihr, und ein Bild, das
   waehrend des Spiels laeuft, darf von diesem nicht ablenken.
   -------------------------------------------------------------------------- */
function werbungBild(ctx, ms, job, W, H, o) {
  const p = (o && o.p) || HEIM;
  flaeche(ctx, p.grund, W, H);
  // Der Auftritt liegt vor der Zeit null: das erste Bild steht schon fertig da.
  karte(ctx, ms, -1000, job, W, H, { farbe: p.schrift, werbung: true, ohneName: true });
}

/* --------------------------------------------------------------------------
   Eigentor, Make some Noise. Niemand wird gezeigt, das Wort traegt allein,
   bei Noise begleitet von Schallwellen.
   -------------------------------------------------------------------------- */
function rufBild(ctx, ms, job, W, H, o) {
  const p = (o && o.p) || HEIM, S1 = 900, S2 = 1800, S3 = 2700;
  ruck(ctx, ms, S1, W, H, 220, 16);
  const zeilen = String(job.wort || '').split(String.fromCharCode(13));
  const setze = (groesse, farbe, mass) => {
    const hoehe = groesse * 1.04;
    zeilen.forEach((z, i) => wort(ctx, z, W / 2, H / 2 + 10 + (i - (zeilen.length - 1) / 2) * hoehe, groesse, farbe, mass));
  };

  if (ms < S1) {
    flaeche(ctx, p.grund, W, H);
    if (o && o.zeichen) o.zeichen(ctx, W / 2, H / 2, 230, p.schrift, ms / S1);
    setze(158, p.schrift, anschlag(ms, 0));
  } else if (ms < S2) {
    zeichenBild(ctx, ms, S1, job, W, H, p);
  } else if (ms < S3) {
    flaeche(ctx, p.laut, W, H);
    setze(166, p.lautSchrift, takten(ms, S2, 1.07));
  } else {
    flaeche(ctx, p.grund, W, H);
    deckel(ctx, ms, S3, W, p.linie, 112 * (H / 576));
    if (o && o.zeichen) o.zeichen(ctx, W / 2, H / 2, 250, p.linie, Math.max(0, (ms - S3) / 1200));
    setze(176, p.schrift, anschlag(ms, S3));
  }

  [S1, S2, S3].forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Die Bandenkachel: ein Ticker, der sich nahtlos wiederholt. Keine Wischer,
   die liefen in jeder Kachel gleichzeitig und zerlegten das Band.
   Gast-Kacheln bleiben grau und ruhig, wie die Tafel auf der Wand.
   -------------------------------------------------------------------------- */
// Steht an dieser Stelle des Streifens genug Band, um etwas ganz hinzustellen?
// Vor und hinter dem Screen hoert die Flaeche auf, und was dort nur halb
// hinpasst, gehoert nicht hin.
function ganzDa(lage, inKachel, breit) {
  if (!lage || !lage.luecke) return true;
  const links = lage.x + inKachel - breit / 2, rechts = lage.x + inKachel + breit / 2;
  return rechts <= lage.luecke.von || links >= lage.luecke.bis;
}

function bandenBild(ctx, ms, job, W, H, o, lage) {
  o = o || {};
  const text = o.wort || job.wort;

  // Die Gegnerinnen bleiben auch hier ruhig: graue Tafel, ein Ticker, sonst
  // nichts. Alles andere waere lauter als ihre Wand.
  if (o.gast) {
    const grund = ctx.createLinearGradient(0, 0, 0, H);
    grund.addColorStop(0, GRAU.obenGrund);
    grund.addColorStop(1, GRAU.untenGrund);
    ctx.fillStyle = grund;
    ctx.fillRect(0, 0, W, H);
    ticker(ctx, text, W, H, H * 0.48, GRAU.titel, ms * 0.03, GRAU.text);
    return;
  }

  // Dasselbe ruhige Bild in unseren Farben: ein Wort, das durchlaeuft, und
  // sonst nichts. Fuer alles, was gelesen und nicht bejubelt wird; Schnitte
  // und Blitze waeren dort nur Unruhe neben einer Liste oder einer Karte.
  if (o.ticker) {
    flaeche(ctx, HEIM.grund, W, H);
    ticker(ctx, text, W, H, H * 0.48, F.beige, ms * 0.03, HEIM.linie);
    ctx.fillStyle = HEIM.linie;
    ctx.fillRect(0, 0, W, 8);
    ctx.fillRect(0, H - 8, W, 8);
    return;
  }

  // Waehrend des Spiels soll die Bande nicht schneiden. Dann traegt sie nur die
  // Logos, ruhig und ohne Takt, und der Grund bleibt stehen.
  if (o.ruhig) {
    flaeche(ctx, HEIM.grund, W, H);
    ctx.fillStyle = HEIM.linie;
    ctx.fillRect(0, 0, W, 8);
    ctx.fillRect(0, H - 8, W, 8);
    const logos = job.sponsoren;
    if (logos.length) for (let i = 0; i < 2; i++) {
      const mitte = i * 576 + 288, breit = 576 - 160, hochP = H * 0.74;
      const feldNr = Math.round((lage ? lage.x : 0) / 576) + i;
      if (ganzDa(lage, mitte, breit)) {
        platte(ctx, mitte - breit / 2, (H - hochP) / 2, breit, hochP, 1, logos[feldNr % logos.length]);
      }
    }
    return;
  }

  // Bei uns schneidet die Bande auf demselben Takt wie die Wand: alle zwei
  // Takte ein harter Wechsel, dazu ein Blitz und ein heller Block, der ueber
  // den Streifen jagt. Kein Wischer, der liefe in jeder Kachel gleichzeitig.
  const schnitt = TAKT * 2;
  const n = Math.floor(ms / schnitt);
  const seit = ms - n * schnitt;
  const laut = n % 2 === 1;

  flaeche(ctx, laut ? F.signal : F.dunkel, W, H);

  // Der Jaeger: ein heller Block, der von links nach rechts durch die Kachel
  // laeuft. Weil jede Kachel ihn gleichzeitig zeigt, jagen auf dem Band
  // mehrere nebeneinander, und das liest sich ueber die ganze Halle.
  const jagd = ((ms % (TAKT * 4)) / (TAKT * 4)) * (W + 420) - 210;
  ctx.save();
  ctx.globalAlpha = 0.22;
  ctx.fillStyle = F.beige;
  ctx.fillRect(jagd, 0, 210, H);
  ctx.restore();

  // Saum oben und unten, damit der Streifen eine Kante hat.
  ctx.fillStyle = laut ? F.beige : F.signal;
  ctx.fillRect(0, 0, W, 8);
  ctx.fillRect(0, H - 8, W, 8);

  // Das Wort steht in jedem zweiten Feld und zieht auf jedem Takt an. Dazwischen
  // laufen die Sponsoren der Spielerin: dieselben weissen Platten wie auf der
  // Wand, aber ruhig, denn Werbung soll lesbar bleiben und nicht mitzucken.
  // Welches Logo in ein Feld kommt, haengt an seiner Stelle auf dem Streifen,
  // nicht an der Kachel: so steht in der Halle nebeneinander A, B, C, A.
  //
  // Vor dem Screen hoert das Element auf. Was dort hineinragte, waere mitten
  // durchgeschnitten, und das sieht die Halle. Es bleibt darum ganz weg: der
  // rote Grund laeuft weiter, nur die Worte und die Platten treten zur Seite.
  const feld = 576;
  const gross = H * (laut ? 0.58 : 0.52);
  const logos = o.werbung && !o.gast ? job.sponsoren : [];
  for (let i = 0; i < 2; i++) {
    const mitte = i * feld + feld / 2;
    const feldNr = Math.round((lage ? lage.x : 0) / feld) + i;

    if (logos.length && feldNr % 2 === 1) {
      const breit = feld - 160, hochP = H * 0.74;
      if (ganzDa(lage, mitte, breit)) {
        platte(ctx, mitte - breit / 2, (H - hochP) / 2, breit, hochP, 1,
          logos[Math.floor(feldNr / 2) % logos.length]);
      }
      continue;
    }

    const puls = takten(ms, n * schnitt + i * 90, 1.09);
    const auf = anschlag(ms, n * schnitt + i * 90);
    ctx.save();
    ctx.translate(mitte, H / 2);
    ctx.scale(auf * puls, auf * puls);
    passend(ctx, text, gross, 900, feld - 120);
    if (ganzDa(lage, mitte, ctx.measureText(text).width * puls)) {
      ctx.fillStyle = laut ? F.weiss : F.beige;
      ctx.textAlign = 'center';
      ctx.textBaseline = 'middle';
      ctx.fillText(text, 0, 0);
    }
    ctx.restore();
  }

  // Die Trennzeichen sitzen auf 0, 576 und 1152, damit die Kachel nahtlos ist.
  ctx.fillStyle = laut ? F.weiss : F.signal;
  for (let x = 0; x <= W; x += feld) {
    if (!ganzDa(lage, x, H * 0.14)) continue;
    ctx.beginPath();
    ctx.arc(x, H / 2, H * 0.07, 0, Math.PI * 2);
    ctx.fill();
  }

  // Der Blitz gehoert zum Schnitt, und vor dem ersten Bild wurde nichts
  // geschnitten: sonst faengt die Bande weiss an, und genau das fotografiert
  // der Agent als erstes Bild.
  if (n > 0 && seit < 70) {
    ctx.fillStyle = 'rgba(255,255,255,' + (1 - seit / 70).toFixed(3) + ')';
    ctx.fillRect(0, 0, W, H);
  }

  // Waehrend die Kugel auf der Wand einschlaegt, rollt unten eine ueber das
  // ganze Band. Sie laeuft genau einmal, nicht in jeder Kachel: die Kachel
  // weiss durch lage, wo sie auf dem Streifen liegt, und zeichnet den Ball nur,
  // wenn er gerade bei ihr vorbeikommt.
  //
  // Sie nimmt sich dafuer Zeit und rollt gleichmaessig. Zehn Meter Bande in
  // anderthalb Sekunden sah niemand als Ball, sondern nur als hellen Streifen.
  const ROLLEN = 3400;
  if (o.kugel && lage && ms < ROLLEN) {
    const weg = (ms / ROLLEN) * lage.lang;
    const hier = weg - lage.x;
    if (hier > -H && hier < W + H) {
      kugel3d(ctx, hier, H / 2, H * 0.36, ms * 0.004, ms * 0.02, laut ? F.signal : F.dunkel);
    }
  }
}

/* --------------------------------------------------------------------------
   Eine Tafel, die gelesen wird: das Pausen-Gewinnspiel. Sie kommt wie die
   anderen Animationen herein, mit Schnitt und Blitz, und bleibt danach stehen,
   solange die Durchsage laeuft. Was zu tun ist, steht in einem Satz darunter,
   und das Vereinszeichen steht auf Weiss.
   -------------------------------------------------------------------------- */
function tafelBild(ctx, ms, job, W, H, o) {
  const p = (o && o.p) || HEIM, k = H / 768, S1 = 900, S2 = 1800;

  if (ms < S1) {
    flaeche(ctx, p.grund, W, H);
    ringe(ctx, ms, 0, W, H, p);
    wort(ctx, job.wort, W / 2, H / 2, 128 * k, p.schrift, anschlag(ms, 0));
  } else if (ms < S2) {
    flaeche(ctx, p.laut, W, H);
    wort(ctx, job.wort, W / 2, H / 2, 128 * k, p.lautSchrift, anschlag(ms, S1));
  } else {
    flaeche(ctx, p.grund, W, H);
    ringe(ctx, ms, S2, W, H, p);
    deckel(ctx, ms, S2, W, p.linie, H * 0.17);
    wort(ctx, job.wort, W / 2, H * 0.30, 112 * k, p.schrift, takten(ms, S2, 1.04));
    ctx.save();
    ctx.globalAlpha = blende(ms, S2 + 180, 340);
    zeile(ctx, o.unten, W / 2, H * 0.45, 48 * k, F.weiss, 700, W * 0.80);
    ctx.restore();
    if (job.logo) {
      const breit = 420 * k, hoch = 230 * k;
      platte(ctx, W / 2 - breit / 2, H * 0.56, breit, hoch, wachsen(ms, S2 + 300, 260), job.logo);
    }
  }

  [S1, S2].forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Timeout. Sachlich und ohne Schnitt: wer die Auszeit nimmt, steht gross da,
   darunter der Verein und sein Zeichen. Unsere traegt das Vereinsrot, ihre die
   graue Tafel der Gegnerinnen; so ist auf einen Blick klar, wessen Minute
   laeuft, auch wenn beide Tasten dasselbe Wort tragen.
   -------------------------------------------------------------------------- */
function timeoutBild(ctx, ms, job, W, H, o) {
  const gast = !!(o && o.gast), k = H / 768;

  if (gast) {
    const grund = ctx.createLinearGradient(0, 0, 0, H);
    grund.addColorStop(0, GRAU.obenGrund);
    grund.addColorStop(1, GRAU.untenGrund);
    ctx.fillStyle = grund;
    ctx.fillRect(0, 0, W, H);
  } else {
    flaeche(ctx, HEIM.grund, W, H);
    ringe(ctx, ms, 0, W, H, HEIM);
  }

  const schrift = gast ? GRAU.titel : HEIM.schrift;
  ctx.save();
  ctx.globalAlpha = blende(ms, 0, 360);
  wort(ctx, job.wort, W / 2, H * 0.31, 148 * k, schrift, gast ? 1 : anschlag(ms, 0));
  ctx.restore();

  deckel(ctx, ms, 220, W, gast ? GRAU.text : HEIM.linie, H * 0.42);

  ctx.save();
  ctx.globalAlpha = blende(ms, 300, 420);
  zeile(ctx, job.verein, W / 2, H * 0.51, 54 * k, gast ? GRAU.name : HEIM.schrift, 800);
  ctx.restore();

  if (job.logo) {
    const breit = 400 * k, hoch = 220 * k;
    platte(ctx, W / 2 - breit / 2, H * 0.60, breit, hoch, wachsen(ms, 420, 280), job.logo);
  }
}

/* --------------------------------------------------------------------------
   Gastrowerbung. Das Buffet des Win4 im Kleid der anderen Animationen:
   dunkelroter Grund, beige Schrift, zuoberst das Signalband mit ESSEN, dem
   Vereinszeichen und TRINKEN. Nur das Zeichen steht auf Weiss, sonst keine
   Flaeche.

   Darunter steht keine Karte mehr, sondern Werbung: eine kurze Zeile nach der
   anderen, «Lust auf …», «Pommes?», «Schnitzelbrot?». Wer waehrend der Musik
   kurz hochschaut, liest ein Wort und bekommt Hunger; eine Liste mit zwanzig
   Zeilen las in derselben Zeit niemand zu Ende.

   Keine Preise: die Tafel haengt eine Saison lang und eine Zahl, die nicht
   mehr stimmt, ist schlimmer als gar keine.

   DIE ZEILEN STEHEN IM KOPF VON gastro.html und nirgends sonst.
   -------------------------------------------------------------------------- */
function gastroBild(ctx, ms, job, W, H, o) {
  const p = HEIM;
  flaeche(ctx, p.grund, W, H);

  // Das Band laeuft ueber die ganze Breite und sitzt auf der Oberkante. Mit
  // Rand ringsum sah es aus wie ein Plakat, das jemand aufgeklebt hat; die
  // Halle liest einen Kopf, der die Flaeche fuellt, schneller.
  const kopfHoch = H * 0.17;
  ctx.fillStyle = p.linie;
  ctx.fillRect(0, 0, W, kopfHoch);

  const mitte = W / 2, plattenB = kopfHoch * 1.22, luft = kopfHoch * 0.1;
  platte(ctx, mitte - plattenB / 2, luft, plattenB, kopfHoch - luft * 2, 1, job.logo);
  kopfWort(ctx, 'ESSEN', mitte - plattenB / 2 - kopfHoch * 0.24, kopfHoch / 2, kopfHoch * 0.54, 'right');
  kopfWort(ctx, 'TRINKEN', mitte + plattenB / 2 + kopfHoch * 0.24, kopfHoch / 2, kopfHoch * 0.54, 'left');

  const fussY = H - H * 0.105;
  gastroFolge(ctx, ms, o.zeilen, o.wechsel, W, kopfHoch, fussY - H * 0.03);

  if (!o.fuss) return;
  ctx.fillStyle = 'rgba(227,216,178,0.62)';
  ctx.textAlign = 'left';
  ctx.textBaseline = 'top';
  ctx.font = '600 ' + Math.round(H * 0.028) + 'px Poppins, sans-serif';
  umbruch(ctx, o.fuss, W * 0.053, fussY, W - W * 0.106, H * 0.038);
}

// Eine Zeile nach der anderen: sie steigt auf, steht ihren Takt lang und geht
// wieder. Nach der letzten faengt die Folge von vorn an, damit die Tafel so
// lange haengen kann, wie die Musik dauert, ohne dass jemand ein Ende sieht.
//
// Die Schriftgroesse holt sich die Zeile aus dem Platz zwischen Band und
// Fussnote, und ein langes Wort wird kleiner gesetzt statt abgeschnitten: so
// passt «Schnitzelbrot?» genauso hin wie «Kuchen?».
function gastroFolge(ctx, ms, zeilen, wechsel, W, oben, unten) {
  if (!zeilen || !zeilen.length) return;
  const takt = wechsel || 1800;
  const n = Math.floor(ms / takt), seit = ms - n * takt;
  const hoch = unten - oben;
  const rein = ruhigRaus(Math.min(1, seit / 320));
  const raus = 1 - ruhigRaus(Math.max(0, (seit - (takt - 300)) / 300));
  ctx.save();
  ctx.globalAlpha = rein * raus;
  wort(ctx, zeilen[n % zeilen.length], W / 2, oben + hoch / 2 + (1 - rein) * hoch * 0.12,
    hoch * 0.40, F.beige, takten(ms, n * takt, 1.05), W * 0.84);
  ctx.restore();
}

function kopfWort(ctx, text, x, y, groesse, wohin) {
  ctx.save();
  ctx.font = '900 ' + Math.round(groesse) + 'px Poppins, sans-serif';
  ctx.textAlign = wohin;
  ctx.textBaseline = 'middle';
  ctx.fillStyle = F.beige;
  ctx.fillText(text, x, y);
  ctx.restore();
}

// Fliesstext ueber mehrere Zeilen, weil der Hinweis laenger ist als eine Zeile.
function umbruch(ctx, text, x, y, breit, hoch) {
  let zeile = '';
  for (const wort of String(text).split(' ')) {
    const naechste = zeile ? zeile + ' ' + wort : wort;
    if (ctx.measureText(naechste).width > breit && zeile) {
      ctx.fillText(zeile, x, y);
      y += hoch;
      zeile = wort;
    } else zeile = naechste;
  }
  if (zeile) ctx.fillText(zeile, x, y);
}
