/* ==========================================================================
   Die Bilder, aus denen die Animationen bestehen
   --------------------------------------------------------------------------
   Was uns gehoert, folgt der Torvorlage: harte Schnitte auf dem Takt,
   Weiss-Blitze am Schnitt, Kameraruck, ein Fokus-Splitter, und am Schluss ein
   ruhiges Bild, das neun Sekunden haengen bleibt. Jeder Anlass bekommt dabei
   sein eigenes Zeichen, damit nicht alles gleich aussieht.

   Was den Gegnerinnen gilt, sieht anders aus: die alte graue Tafel, ruhig,
   fast ohne Bewegung. Ein Gegentor ist kein eigener Treffer, und es soll sich
   auch nicht so anfuehlen.

   Die fliegende Hohlkugel bleibt den eigenen Toren vorbehalten.

   DIE FAMILIEN
   ------------
     torBild      Tor, Tor Heim: Kugel, Wort, Splitter, Schluss
     jubelBild    Assist, Big Save: Zeichen des Anlasses, Wort, Splitter, Spielerin
     listeBild    Best Player, Kader, Starting Six: ruhiger, mit ihrem Zeichen
     strafeBild   Strafe Heim: Trillerpfeife, die Spielerin, dann Boxplay
     gastBild     alles, was den Gegnerinnen gilt: die alte graue Tafel
     ansageBild   Powerplay, Boxplay allein: Trillerpfeife, ohne Spielerin
     rufBild      Eigentor, Make some Noise: nur das Wort
     tafelBild    Gewinnspiel: ein Wort, ein Satz, das Zeichen, dann steht es
     timeoutBild  Timeout: ohne Schnitt, die Seite traegt die Farbe
     gastroBild   die Karte des Win4: zwei Spalten mit Preisen
     bandenBild   die Bandenkachel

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

/* Die Farben der alten Gast-Tafel, aus animation.css uebernommen. Sie stehen
   ausserhalb der fuenf Vereinsfarben, und das ist Absicht: die Gegnerinnen
   bekommen kein Vereinsrot, sondern das Grau, das sie immer hatten. */
const GRAU = {
  obenGrund: '#23211F',
  untenGrund: '#171513',
  panelOben: '#2C2A27',
  panelMitte: '#46433E',
  panelUnten: '#6B665F',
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
   Best Player, Kader, Starting Six der Red Ants. Hier wird jemand vorgestellt,
   nicht gejubelt: ein Schnitt weniger, das Zeichen des Anlasses neben dem
   Wort, und die Spielerin steht laenger.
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
    karte(ctx, ms, sofort ? -1000 : S2, job, W, H, { farbe: p.schrift, werbung: true });
  }

  [S1, S2].filter(t => t > 0).forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Strafe Heim. Die Trillerpfeife, dann die bestrafte Spielerin, und zuletzt
   das, worauf es der Halle ankommt: Boxplay.
   -------------------------------------------------------------------------- */
function strafeBild(ctx, ms, job, W, H, o) {
  const S1 = 800, S2 = 3400, ENDE = 5600;
  [S1, S2].forEach(t => ruck(ctx, ms, t, W, H, 180, 0));
  const p = o.p;

  if (ms < S1) {
    flaeche(ctx, p.grund, W, H);
    pfeife(ctx, W / 2 + 14, H / 2 + 24, 0.72 + 0.36 * ruhigRaus(Math.min(1, ms / 260)), ms / S1, p.linie);
  } else if (ms < S2) {
    flaeche(ctx, p.grund, W, H);
    karte(ctx, ms, S1, job, W, H, { farbe: p.schrift, strafe: true });
  } else {
    flaeche(ctx, p.laut, W, H);
    splitterWort(ctx, o.betonung, W, H, ms, S2, 168, p.lautSchrift);
    ctx.save();
    ctx.globalAlpha = blende(ms, S2 + 500, 300);
    zeile(ctx, job.strafe, W / 2, H - 92, 44, p.lautSchrift, 600);
    ctx.restore();
  }

  [S1, S2].forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Alles, was den Gegnerinnen gilt: Gegentor, Assist, Best Player, Starting
   Six, Kader und ihre Strafe.

   Die alte graue Tafel, Zug um Zug: Verlauf im Grund, Panel rechts mit dem
   Foto, Zeichen und Verein oben links, darunter Titel, Strich, Nummer und
   Name. Keine Schnitte, keine Blitze, kein Splitter; alles blendet nur auf.

   Nur bei ihrer Strafe kommt am Schluss ein eigenes Bild dazu, denn Powerplay
   gilt uns und nicht ihnen.
   -------------------------------------------------------------------------- */
function gastBild(ctx, ms, job, W, H, o) {
  o = o || {};
  const BETONUNG = 3600;

  if (o.betonung && ms >= BETONUNG) {
    const p = HEIM;
    flaeche(ctx, p.laut, W, H);
    splitterWort(ctx, o.betonung, W, H, ms, BETONUNG, 168, p.lautSchrift);
    ctx.save();
    ctx.globalAlpha = blende(ms, BETONUNG + 500, 300);
    zeile(ctx, job.strafe, W / 2, H - 92, 44, p.lautSchrift, 600);
    ctx.restore();
    blitz(ctx, ms, BETONUNG, W, H);
    return;
  }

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
  ctx.globalAlpha = blende(ms, 0, 420);
  ctx.fillStyle = panel;
  ctx.fillRect(W - 480, 0, 480, H);
  ctx.restore();

  // Das Bild steht auf der Unterkante und fuellt das Panel bis zum Rand. Bliebe darunter
  // ein Streifen des Grundes stehen, saehe es aus, als haetten die Gegnerinnen einen
  // Strich unter dem Kinn.
  if (job.foto) {
    ctx.save();
    ctx.globalAlpha = blende(ms, 240, 520);
    einpassen(ctx, job.foto, W - 480, H - 480 * k, 480, 480 * k, false, 1);
    ctx.restore();
  }

  // Bei ihrer Strafe bleibt ihr Zeichen weg. Die Ankuendigung gehoert uns, und
  // ein Vereinslogo waere an dieser Stelle Werbung fuer die Falsche.
  if (job.logo && !o.betonung) {
    ctx.save();
    ctx.globalAlpha = blende(ms, 160, 360);
    einpassen(ctx, job.logo, 40, 34 * k, 110, 104 * k, false);
    ctx.restore();
  }

  ctx.textAlign = 'left';
  ctx.textBaseline = 'top';

  ctx.save();
  ctx.globalAlpha = blende(ms, 240, 360);
  ctx.fillStyle = GRAU.text;
  passend(ctx, (job.verein || '').toUpperCase(), 24 * k, 600, 340);
  ctx.fillText((job.verein || '').toUpperCase(), 166, 62 * k);
  ctx.restore();

  // Der Titel endet vor dem Panel, wie im alten Layout: 460 statt der ganzen
  // Breite. Ein langes Wort wird kleiner gesetzt, nicht abgeschnitten.
  ctx.save();
  ctx.globalAlpha = blende(ms, 420, 420);
  ctx.fillStyle = GRAU.titel;
  passend(ctx, job.wort, 120 * k, 300, 460);
  ctx.fillText(job.wort, 34, 160 * k);
  ctx.restore();

  const strich = 60 * blende(ms, 760, 300);
  if (strich > 0) {
    ctx.fillStyle = GRAU.text;
    ctx.fillRect(40, 336 * k, strich, 4);
  }

  if (job.strafe) {
    ctx.save();
    ctx.globalAlpha = blende(ms, 860, 300);
    ctx.font = '500 ' + (30 * k) + 'px Poppins, sans-serif';
    ctx.fillStyle = GRAU.text;
    ctx.fillText(job.strafe, 116, 318 * k);
    ctx.restore();
  }

  ctx.save();
  ctx.globalAlpha = blende(ms, 980, 300);
  ctx.font = '400 ' + (44 * k) + 'px Poppins, sans-serif';
  ctx.fillStyle = GRAU.titel;
  ctx.fillText(job.nummer, 40, 356 * k);
  ctx.restore();

  ctx.save();
  ctx.globalAlpha = blende(ms, 1140, 300);
  ctx.fillStyle = GRAU.text;
  passend(ctx, (job.vorname || '').toUpperCase(), 30 * k, 500, 470);
  ctx.fillText((job.vorname || '').toUpperCase(), 40, 418 * k);
  ctx.restore();

  ctx.save();
  ctx.globalAlpha = blende(ms, 1280, 300);
  ctx.fillStyle = GRAU.name;
  passend(ctx, (job.nachname || '').toUpperCase(), 54 * k, 600, 470);
  ctx.fillText((job.nachname || '').toUpperCase(), 38, 452 * k);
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
  if (o.kugel && lage && ms < 1700) {
    const weg = scharfRein(ms / 1700) * lage.lang;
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

  deckel(ctx, ms, 220, W, gast ? GRAU.panelUnten : HEIM.linie, H * 0.42);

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
   Gastrowerbung. Die Karte des Win4 im Kleid der anderen Animationen:
   dunkelroter Grund, beige Schrift, oben das Signalband mit ESSEN, dem Zeichen
   und TRINKEN, darunter zwei Spalten mit Zeilen und Preisen, unten der Hinweis.
   Nur das Vereinszeichen steht auf Weiss, sonst keine Flaeche.

   Sie steht still. Wer eine Karte liest, will sie lesen und nicht verfolgen,
   und sie laeuft waehrend der Musik, also neben dem Geschehen und nicht darin.

   DIE PREISE STEHEN IM KOPF VON gastro.html und nirgends sonst.
   -------------------------------------------------------------------------- */
function gastroBild(ctx, ms, job, W, H, o) {
  const k = H / 768, p = HEIM;
  flaeche(ctx, p.grund, W, H);

  const rand = 54 * k, kopfOben = 26 * k, kopfHoch = 96 * k;
  ctx.fillStyle = p.linie;
  ctx.fillRect(rand, kopfOben, W - rand * 2, kopfHoch);

  const mitte = W / 2, plattenB = 132 * k, luft = 9 * k;
  platte(ctx, mitte - plattenB / 2, kopfOben + luft, plattenB, kopfHoch - luft * 2, 1, job.logo);
  kopfWort(ctx, 'ESSEN', mitte - plattenB / 2 - 26 * k, kopfOben + kopfHoch / 2, 58 * k, 'right');
  kopfWort(ctx, 'TRINKEN', mitte + plattenB / 2 + 26 * k, kopfOben + kopfHoch / 2, 58 * k, 'left');

  const spalte = (W - rand * 2 - 44 * k) / 2, oben = kopfOben + kopfHoch + 38 * k;
  gastroSpalte(ctx, o.essen, rand, oben, spalte, H, k);
  gastroSpalte(ctx, o.trinken, rand + spalte + 44 * k, oben, spalte, H, k);

  ctx.fillStyle = 'rgba(227,216,178,0.62)';
  ctx.textAlign = 'left';
  ctx.textBaseline = 'top';
  ctx.font = '600 ' + Math.round(17 * k) + 'px Poppins, sans-serif';
  umbruch(ctx, o.fuss, rand, H - 74 * k, W - rand * 2, 23 * k);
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

// Eine Spalte Zeilen: Name links, Preis rechts, dazwischen nichts als eine
// duenne Linie. Die Zeilenhoehe richtet sich nach der Anzahl, damit eine Karte
// mit zwoelf Zeilen genauso in die Flaeche passt wie eine mit acht.
function gastroSpalte(ctx, zeilen, x, oben, breit, H, k) {
  if (!zeilen || !zeilen.length) return;
  const platz = H - 92 * k - oben;
  const hoch = Math.min(54 * k, platz / zeilen.length);
  const preis = 104 * k;
  ctx.textBaseline = 'middle';
  zeilen.forEach((paar, i) => {
    const y = oben + i * hoch + hoch / 2;
    if (i > 0) {
      ctx.fillStyle = 'rgba(227,216,178,0.20)';
      ctx.fillRect(x, oben + i * hoch, breit, Math.max(1, k));
    }
    const groesse = Math.round(hoch * 0.40);
    ctx.fillStyle = F.beige;
    ctx.textAlign = 'left';
    passend(ctx, paar[0], groesse, 600, breit - preis);
    ctx.fillText(paar[0], x, y);
    ctx.textAlign = 'right';
    ctx.font = '800 ' + groesse + 'px Poppins, sans-serif';
    ctx.fillText(paar[1], x + breit, y);
  });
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
