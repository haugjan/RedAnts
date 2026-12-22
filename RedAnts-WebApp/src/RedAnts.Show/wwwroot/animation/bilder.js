/* ==========================================================================
   Die Bilder, aus denen die Animationen bestehen
   --------------------------------------------------------------------------
   Alle folgen der Torvorlage: harte Schnitte auf dem Takt, Weiss-Blitze am
   Schnitt, Kameraruck, ein Fokus-Splitter, und am Schluss ein ruhiges Bild,
   das neun Sekunden auf der Wand haengen bleibt.

   Die fliegende Hohlkugel bleibt den Toren vorbehalten. Bei Kader oder Best
   Player floege sonst ein Ball ins Bild, der nichts erzaehlt.

   ZWEI PALETTEN
   -------------
   Heim traegt Rot, Gast nicht: ein Gegentor ist kein eigener Treffer. Das
   Gast-Bild holt seinen Schlag aus der Umkehr Schwarz zu Weiss statt aus dem
   Signalrot.

   DIE FAMILIEN
   ------------
     torBild      Tor, Tor Heim, Gegentor: Kugel, Wort, Splitter, Schluss
     jubelBild    Assist, Big Save: Wort, Zeichen, Splitter, Spielerin
     listeBild    Best Player, Kader, Starting Six: ruhiger, drei Bilder
     strafeBild   Strafe Heim, Strafe Gast: die bestrafte Spielerin
     ansageBild   Powerplay, Boxplay: die Trillerpfeife, ohne Spielerin
     rufBild      Eigentor, Make some Noise: nur das Wort
     bandenBild   die Bandenkachel

   Das Wort steht in der Seite, nicht hier, weil sich mehrere Animationen ein
   Bild teilen. Alles, was zaehlt, liegt ueber 500: die AXA-Arena schneidet
   unten ab.
   ========================================================================== */

const HEIM = {
  grund: F.dunkel,
  laut: F.signal,
  lautSchrift: F.weiss,
  schrift: F.beige,
  banderole: F.signal,
  linie: F.signal,
};

const GAST = {
  grund: F.schwarz,
  laut: F.weiss,
  lautSchrift: F.schwarz,
  schrift: F.weiss,
  banderole: F.weiss,
  linie: F.weiss,
};

// Auftauchen auf dem Takt: von klein, kurz darueber hinaus, dann ruhig atmen.
function anschlag(ms, ab) {
  const seit = ms - ab;
  if (seit < 150) return 0.60 + 0.46 * ruhigRaus(seit / 150);
  if (seit < 270) return 1.06 - 0.06 * ruhigRaus((seit - 150) / 120);
  return takten(ms, ab, 1.065);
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

// Das Zeichen auf reinem Weiss, ruhig im Takt. Das Schlussbild aller
// Animationen ohne Spielerin.
function zeichenBild(ctx, ms, ab, job, W, H) {
  flaeche(ctx, F.weiss, W, H);
  const puls = takten(ms, ab, 1.06);
  if (job.logo) einpassen(ctx, job.logo, W / 2 - 280 * puls, H / 2 - 190 * puls, 560 * puls, 380 * puls, false);
}

// Eine Linie, die aufzieht. Setzt dem Schlussbild einen Deckel auf.
function deckel(ctx, ms, ab, W, farbe, y) {
  const breite = 820 * Math.min(1, Math.max(0, (ms - ab) / 320));
  if (breite <= 0) return;
  ctx.fillStyle = farbe;
  ctx.fillRect(W / 2 - breite / 2, y === undefined ? 60 : y, breite, 8);
}

/* --------------------------------------------------------------------------
   Tor, Tor Heim, Gegentor. Die Kugel fliegt in die Kamera, schlaegt ein, und
   danach traegt das Wort. Dies ist die Vorlage, an der sich alles ausrichtet.
   -------------------------------------------------------------------------- */
function torBild(ctx, ms, job, W, H, o) {
  const p = o.p, S1 = 900, S2 = 2500, S3 = 3900;
  ruck(ctx, ms, S1, W, H);

  if (ms < S1) {
    flaeche(ctx, F.schwarz, W, H);
    const flug = scharfRein(ms / S1);
    kugel3d(ctx, W / 2, H / 2 + 24 * (1 - flug), 24 + 440 * flug, ms * 0.0085, ms * 0.013, F.schwarz);
  } else if (ms < S2) {
    flaeche(ctx, p.grund, W, H);
    wort(ctx, job.wort, W / 2, H / 2 + 10, 228, p.schrift, anschlag(ms, S1));
  } else if (ms < S3) {
    flaeche(ctx, p.laut, W, H);
    splitterWort(ctx, job.wort, W, H, ms, S2, 228, p.lautSchrift);
  } else if (o.ende === 'karte') {
    flaeche(ctx, p.grund, W, H);
    deckel(ctx, ms, S3, W, p.linie);
    karte(ctx, ms, S3, job, W, H, { farbe: p.schrift, banderole: p.banderole, werbung: !o.gast });
  } else {
    zeichenBild(ctx, ms, S3, job, W, H);
  }

  [S1, S2, S3].forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Assist, Big Save. Derselbe Takt, ohne Kugel: das Wort traegt von Anfang an,
   dazwischen das Zeichen, am Schluss die Spielerin.
   -------------------------------------------------------------------------- */
function jubelBild(ctx, ms, job, W, H, o) {
  const p = o.p, S1 = 700, S2 = 1600, S3 = 2500;
  ruck(ctx, ms, S1, W, H, 200, 14);

  if (ms < S1) {
    flaeche(ctx, p.grund, W, H);
    wort(ctx, job.wort, W / 2, H / 2 + 10, 200, p.schrift, anschlag(ms, 0));
  } else if (ms < S2) {
    zeichenBild(ctx, ms, S1, job, W, H);
  } else if (ms < S3) {
    flaeche(ctx, p.laut, W, H);
    splitterWort(ctx, job.wort, W, H, ms, S2, 214, p.lautSchrift);
  } else {
    flaeche(ctx, p.grund, W, H);
    deckel(ctx, ms, S3, W, p.linie);
    karte(ctx, ms, S3, job, W, H, { farbe: p.schrift, banderole: p.banderole, werbung: !o.gast });
  }

  [S1, S2, S3].forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Best Player, Kader, Starting Six. Hier wird jemand vorgestellt, nicht
   gejubelt: ein Schnitt weniger, und die Spielerin steht laenger.
   -------------------------------------------------------------------------- */
function listeBild(ctx, ms, job, W, H, o) {
  const p = o.p, S1 = 900, S2 = 1800;
  ruck(ctx, ms, S1, W, H, 180, 10);

  if (ms < S1) {
    flaeche(ctx, p.grund, W, H);
    // Die Banderole traegt nur das Heim-Bild. Auf Schwarz braucht es keine:
    // dort steht die Schrift selbst, und eine weisse Flaeche mit schwarzem Wort
    // waere genau so lange unlesbar, wie sie noch waechst.
    if (!o.gast) {
      const breite = 820 * Math.min(1, ruhigRaus(ms / 380));
      ctx.save();
      ctx.translate(W / 2, 236);
      ctx.rotate(-0.052);
      ctx.fillStyle = p.banderole;
      ctx.fillRect(-breite / 2, -72, breite, 144);
      ctx.restore();
    } else {
      deckel(ctx, ms, 0, W, p.linie, 150);
    }
    wort(ctx, job.wort, W / 2, 258, 88, p.schrift, anschlag(ms, 0));
    ctx.save();
    ctx.globalAlpha = Math.min(1, Math.max(0, (ms - 320) / 260));
    zeile(ctx, job.verein, W / 2, 372, 36, p.schrift, 600);
    ctx.restore();
  } else if (ms < S2) {
    flaeche(ctx, p.laut, W, H);
    splitterWort(ctx, job.wort, W, H, ms, S1, 150, p.lautSchrift);
  } else {
    flaeche(ctx, p.grund, W, H);
    deckel(ctx, ms, S2, W, p.linie);
    karte(ctx, ms, S2, job, W, H, { farbe: p.schrift, banderole: p.banderole, werbung: !o.gast });
  }

  [S1, S2].forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Strafe Heim, Strafe Gast. Wer bestraft wurde, nicht was daraus folgt; das
   sagen Boxplay und Powerplay. Warnend: dunkler Kern auf Schwarz.
   -------------------------------------------------------------------------- */
function strafeBild(ctx, ms, job, W, H, o) {
  const p = o.p, S1 = 900, S2 = 1800;
  ruck(ctx, ms, S1, W, H, 180, 10);

  if (ms < S1) {
    flaeche(ctx, F.schwarz, W, H);
    const kern = 430 * Math.min(1, ruhigRaus(ms / 300));
    ctx.save();
    if (o.gast) ctx.globalAlpha = 0.12;
    ctx.fillStyle = o.gast ? F.weiss : F.dunkel;
    ctx.fillRect(102, 276 - kern / 2, 820, kern);
    ctx.restore();
    deckel(ctx, ms, 160, W, p.linie);
    wort(ctx, job.wort, W / 2, 268, 118, p.schrift, anschlag(ms, 0));
    ctx.save();
    ctx.globalAlpha = Math.min(1, Math.max(0, (ms - 320) / 260));
    zeile(ctx, job.strafe, W / 2, 372, 46, p.schrift, 600);
    ctx.restore();
  } else if (ms < S2) {
    flaeche(ctx, p.laut, W, H);
    splitterWort(ctx, job.wort, W, H, ms, S1, 150, p.lautSchrift);
  } else {
    flaeche(ctx, F.schwarz, W, H);
    deckel(ctx, ms, S2, W, p.linie);
    karte(ctx, ms, S2, job, W, H, { farbe: p.schrift, banderole: p.banderole, strafe: true });
  }

  [S1, S2].forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Powerplay und Boxplay. Die Ankuendigung, nicht die Spielerin: die
   Trillerpfeife zittert, dann steht da, wen es trifft und was daraus folgt.
   Nach Jans Vorlage; das Schlussbild ist das Zeichen auf Weiss.
   -------------------------------------------------------------------------- */
function ansageBild(ctx, ms, job, W, H, o) {
  const p = o.p, S1 = 1200, S2 = 2500, S3 = 3900, S4 = 5200;
  [S1, S2, S3, S4].forEach(t => ruck(ctx, ms, t, W, H, 180, 0));

  if (ms < S1) {
    flaeche(ctx, F.schwarz, W, H);
    pfeife(ctx, W / 2 + 14, H / 2 + 24, 0.72 + 0.36 * ruhigRaus(Math.min(1, ms / 260)), ms / S1, p.linie);
  } else if (ms < S2) {
    flaeche(ctx, F.schwarz, W, H);
    const mass = anschlag(ms, S1);
    wort(ctx, o.oben, W / 2, H / 2 - 68, 154, F.beige, mass);
    wort(ctx, o.unten, W / 2, H / 2 + 82, 142, o.untenFarbe, mass);
  } else if (ms < S3) {
    flaeche(ctx, p.laut, W, H);
    wort(ctx, job.wort, W / 2, H / 2 + 6, 136, p.lautSchrift, anschlag(ms, S2));
  } else if (ms < S4) {
    flaeche(ctx, p.grund, W, H);
    splitterWort(ctx, job.wort, W, H, ms, S3, 136, p.schrift);
  } else {
    zeichenBild(ctx, ms, S4, job, W, H);
  }

  [S1, S2, S3, S4].forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Eigentor, Make some Noise. Niemand wird gezeigt, das Wort traegt allein.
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
    setze(158, p.schrift, anschlag(ms, 0));
  } else if (ms < S2) {
    zeichenBild(ctx, ms, S1, job, W, H);
  } else if (ms < S3) {
    flaeche(ctx, p.laut, W, H);
    setze(166, p.lautSchrift, takten(ms, S2, 1.07));
  } else {
    flaeche(ctx, p.grund, W, H);
    deckel(ctx, ms, S3, W, p.linie, 112);
    setze(176, p.schrift, anschlag(ms, S3));
  }

  [S1, S2, S3].forEach(t => blitz(ctx, ms, t, W, H));
}

/* --------------------------------------------------------------------------
   Die Bandenkachel: ein Ticker, der sich nahtlos wiederholt. Keine Wischer,
   die liefen in jeder Kachel gleichzeitig und zerlegten das Band.
   -------------------------------------------------------------------------- */
function bandenBild(ctx, ms, job, W, H) {
  const S1 = 1870, S2 = 3740;
  if (ms < S1) {
    flaeche(ctx, F.dunkel, W, H);
    ticker(ctx, job.wort, W, H, 92, F.beige, ms * 0.08);
  } else if (ms < S2) {
    flaeche(ctx, F.signal, W, H);
    ticker(ctx, job.wort, W, H, 104, F.beige, -(ms - S1) * 0.09);
  } else {
    flaeche(ctx, F.dunkel, W, H);
    ctx.fillStyle = F.signal;
    ctx.fillRect(0, 10, W, 10);
    ticker(ctx, job.wort, W, H, 98, F.beige, (ms - S2) * 0.05);
  }
  [S1, S2].forEach(t => blitz(ctx, ms, t, W, H));
}
