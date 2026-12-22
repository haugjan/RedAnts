/* ==========================================================================
   Die fuenf Bilder, aus denen die Animationen bestehen
   --------------------------------------------------------------------------
   Jede Animation ist eine kurze Seite, die eines dieser Bilder mit ihrem Wort
   aufruft. Mehrere teilen sich eines, darum steht das Wort in der Seite und
   nicht hier. Soll eine Animation ein eigenes Aussehen bekommen, schreibt sie
   ihr zeichne() selbst, wie tor.html es tut.

     jubelBild     Torschuetzin, Assist, Big Save: Takt und Schnitte wie beim
                   Tor, am Schluss die Spielerin
     rufBild       Eigentor, Make some Noise: nur das Wort
     feierBild     Best Player, Starting Six, Kader der Red Ants: ruhiger
                   Aufbau, schraege Banderole
     strafeBild    die eigene Strafe: schwarzer Grund, dunkelroter Kern
     sachlichBild  alles, was den Gegnerinnen gilt: schwarz, weiss, beige,
                   kein Rot. Ein Gegentor ist kein eigener Treffer.
     bandenBild    die Bandenkachel: ein Ticker, der sich nahtlos wiederholt

   Das letzte Bild jeder Animation bleibt neun Sekunden auf der Wand stehen
   und muss darum ruhig sein. Alles, was zaehlt, liegt ueber 500, weil die
   AXA-Arena unten abschneidet.
   ========================================================================== */

function jubelBild(ctx, ms, job, W, H) {
  const S1 = 700, S2 = 1400, S3 = 2100, ENDE = 5600;
  ruck(ctx, ms, S1, W, H, 200, 14);

  if (ms < S1) {
    flaeche(ctx, F.dunkel, W, H);
    wort(ctx, job.wort, W / 2, H / 2 + 10, 196, F.beige, wachsen(ms, 0, 220));
  } else if (ms < S2) {
    flaeche(ctx, F.weiss, W, H);
    const puls = takten(ms, S1, 1.06);
    if (job.logo) einpassen(ctx, job.logo, W / 2 - 250 * puls, H / 2 - 170 * puls, 500 * puls, 340 * puls, false);
  } else if (ms < S3) {
    flaeche(ctx, F.signal, W, H);
    wort(ctx, job.wort, W / 2, H / 2 + 10, 212, F.beige, wachsen(ms, S2, 200) * takten(ms, S2, 1.07));
  } else {
    flaeche(ctx, F.dunkel, W, H);
    karte(ctx, ms, S3, job, W, H, { werbung: true });
  }

  blitz(ctx, ms, S1, W, H);
  blitz(ctx, ms, S2, W, H);
  blitz(ctx, ms, S3, W, H);
}

function rufBild(ctx, ms, job, W, H) {
  const S1 = 900, S2 = 1800, S3 = 2700, ENDE = 5600;
  ruck(ctx, ms, S1, W, H, 220, 16);
  const zeilen = String(job.wort || '').split('\r');
  const setze = (groesse, farbe, mass) => {
    const hoehe = groesse * 1.04;
    zeilen.forEach((z, i) => wort(ctx, z, W / 2, H / 2 + 10 + (i - (zeilen.length - 1) / 2) * hoehe, groesse, farbe, mass));
  };

  if (ms < S1) {
    flaeche(ctx, F.dunkel, W, H);
    setze(158, F.beige, wachsen(ms, 0, 240));
  } else if (ms < S2) {
    flaeche(ctx, F.weiss, W, H);
    const puls = takten(ms, S1, 1.06);
    if (job.logo) einpassen(ctx, job.logo, W / 2 - 250 * puls, H / 2 - 170 * puls, 500 * puls, 340 * puls, false);
  } else if (ms < S3) {
    flaeche(ctx, F.signal, W, H);
    setze(172, F.beige, wachsen(ms, S2, 200) * takten(ms, S2, 1.07));
  } else {
    flaeche(ctx, F.dunkel, W, H);
    const breite = Math.min(820, 820 * Math.min(1, (ms - S3) / 300));
    ctx.save();
    ctx.translate(W / 2, 112);
    ctx.rotate(-0.052);
    ctx.fillStyle = F.signal;
    ctx.fillRect(-breite / 2, -8, breite, 16);
    ctx.restore();
    setze(180, F.beige, wachsen(ms, S3, 220));
  }

  blitz(ctx, ms, S1, W, H);
  blitz(ctx, ms, S2, W, H);
  blitz(ctx, ms, S3, W, H);
}

function feierBild(ctx, ms, job, W, H) {
  const TITEL = 1500, ENDE = 5000;
  flaeche(ctx, F.dunkel, W, H);

  if (ms < TITEL) {
    const breite = 820 * Math.min(1, ruhigRaus(ms / 420));
    ctx.save();
    ctx.translate(W / 2, 222);
    ctx.rotate(-0.052);
    ctx.fillStyle = F.signal;
    ctx.fillRect(-breite / 2, -70, breite, 140);
    ctx.restore();
    ctx.save();
    ctx.globalAlpha = Math.min(1, Math.max(0, (ms - 120) / 220));
    wort(ctx, job.wort, W / 2, 244, 86, F.beige, 0.9 + 0.1 * ruhigRaus(Math.min(1, ms / 500)));
    zeile(ctx, job.verein, W / 2, 330, 34, F.beige, 600);
    ctx.restore();
  } else {
    const saum = 1600 * Math.min(1, (ms - TITEL) / 320);
    ctx.fillStyle = F.signal;
    ctx.fillRect(W / 2 - saum / 2, 46, saum, 10);
    karte(ctx, ms, TITEL, job, W, H, { werbung: true });
  }
}

function strafeBild(ctx, ms, job, W, H) {
  const TITEL = 1600, ENDE = 5000;
  flaeche(ctx, F.schwarz, W, H);

  const kern = 430 * Math.min(1, ruhigRaus(ms / 300));
  ctx.fillStyle = F.dunkel;
  ctx.fillRect(102, 276 - kern / 2, 820, kern);

  const linie = 820 * Math.min(1, Math.max(0, (ms - 160) / 320));
  ctx.fillStyle = F.signal;
  ctx.fillRect(W / 2 - linie / 2, 60, linie, 8);

  if (ms < TITEL) {
    ctx.save();
    ctx.globalAlpha = Math.min(1, ms / 260);
    wort(ctx, job.wort, W / 2, 268, 112, F.beige, 0.9 + 0.1 * ruhigRaus(Math.min(1, ms / 480)));
    zeile(ctx, job.strafe, W / 2, 352, 44, F.beige, 600);
    ctx.restore();
  } else {
    karte(ctx, ms, TITEL, job, W, H, { strafe: true });
  }
}

function sachlichBild(ctx, ms, job, W, H) {
  const TITEL = 1500, ENDE = 5000;
  flaeche(ctx, F.schwarz, W, H);

  const linie = 820 * Math.min(1, Math.max(0, (ms - 120) / 420));
  ctx.fillStyle = F.weiss;
  ctx.fillRect(W / 2 - linie / 2, 150, linie, 6);

  if (ms < TITEL) {
    // Das Zeichen des Gasts gehoert hierhin, nicht auf die Karte: dort stiesse
    // es mit dem Wort zusammen, und gesehen hat man es dann schon.
    if (job.logo) {
      const m = Math.min(1, Math.max(0, (ms - 300) / 320));
      if (m > 0) zeichenAufWeiss(ctx, job.logo, W / 2, 300, 300 * m, 200 * m, 1);
    }
    ctx.save();
    ctx.globalAlpha = Math.min(1, ms / 240);
    wort(ctx, job.wort, W / 2, 104, 92, F.weiss, 0.9 + 0.1 * ruhigRaus(Math.min(1, ms / 500)));
    zeile(ctx, job.verein, W / 2, 452, 38, F.beige, 600);
    ctx.restore();
  } else {
    karte(ctx, ms, TITEL, job, W, H, { farbe: F.weiss, strafe: !!job.strafe });
  }
}

function bandenBild(ctx, ms, job, W, H) {
  const S1 = 1870, S2 = 3740, ENDE = 5600;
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
  blitz(ctx, ms, S1, W, H);
  blitz(ctx, ms, S2, W, H);
}
