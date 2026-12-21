/* ==========================================================================
   Bausteine für den Torjubel
   --------------------------------------------------------------------------
   Abgeschaut beim Clip des Partnervereins, gebaut in unseren Farben. Was ihn
   trägt, sind vier Dinge:

   1. Die Schrift ist riesig und angeschnitten. Sie steht nicht mit Luft in der
      Mitte, sondern läuft links und rechts aus dem Bild. Lesbar wird sie, weil
      sie wandert.
   2. Sie hat Tiefe: hinter jedem Buchstaben eine Extrusion aus dem dunkelsten
      Wert der Palette, dazu ein versetzter Umriss als Geist.
   3. Sie zerspringt. Diagonale Scherben schieben sich gegeneinander und wieder
      zusammen. Das ist der eine Effekt, der den Clip ausmacht.
   4. Es wird geschnitten, nicht geblendet, ungefähr jede Sekunde.

   Eine Regel gilt für alles hier: **was erst später kommen soll, ist am
   Element selbst unsichtbar.** Eine Bewegung mit fill forwards füllt nur nach
   vorne; vor ihrem Start zeigt das Element seinen eigenen Stil. Wer das
   vergisst, hat alle Szenen ab der ersten Sekunde übereinander im Bild.

   szene(el, von, bis)            schaltet eine Szene hart ein und wieder aus
   flaeche(p, css)                eine Fläche über der ganzen Bühne, unsichtbar
   riese(p, text, o)              die grosse Schrift mit Extrusion und Geist
   splitter(el, at, dur, o)       zerspringt in diagonale Scherben und zurück
   muster(p, text, at, dur, o)    gekacheltes Wort mit versetztem Geist
   schraeg(p, at, dur, o)         dicke Streifen fahren über das ganze Bild
   marke(p, src, at, dur)         das Vereinszeichen gross in der Mitte
   ========================================================================== */

const T_BEIGE = '#E3D8B2';
const T_TIEF = '#5A0709';
const T_KANTE = '#2A0203';

// Die Extrusion: eine Treppe aus Kopien nach rechts unten, am Schluss eine
// harte Kante. Je tiefer, desto schwerer steht das Wort im Bild.
function tiefe(px, farbe) {
  const teile = [];
  for (let i = 1; i <= px; i++) teile.push(`${i}px ${i}px 0 ${farbe || T_TIEF}`);
  teile.push(`${px + 3}px ${px + 3}px 0 ${T_KANTE}`);
  return teile.join(',');
}

// Eine Fläche, die erst sichtbar wird, wenn eine Szene sie einschaltet.
function flaeche(parent, css) {
  return div(parent, Object.assign({ inset: '0', overflow: 'hidden', opacity: '0' }, css || {}));
}

// Hart ein, hart aus. Beide Bewegungen füllen nach vorne, darum gilt zwischen
// von und bis die erste und nach bis die zweite.
function szene(el, von, bis) {
  A(el, [{ opacity: 0 }, { opacity: 1 }], 1, von, { fill: 'forwards', e: 'linear' });
  if (bis != null) A(el, [{ opacity: 1 }, { opacity: 0 }], 1, bis, { fill: 'forwards', e: 'linear' });
  return el;
}

// Die grosse Schrift als ein Stück: Geist und Wort liegen in derselben Hülle,
// damit eine Bewegung beide trägt. Die Hülle darf breiter sein als die Bühne.
function riese(parent, text, o) {
  o = o || {};
  const size = o.size || 330;
  const schrift = {
    whiteSpace: 'nowrap', fontFamily: 'var(--font)', fontWeight: 800,
    fontSize: size + 'px', lineHeight: 1, letterSpacing: '-.035em',
  };
  const huelle = div(parent, Object.assign({ left: '50%', top: '50%' }, schrift, {
    transform: 'translate(-50%,-50%)', transformOrigin: '50% 50%',
  }));
  if (o.geist !== 0) {
    const d = o.geist || 26;
    div(huelle, Object.assign({ left: d + 'px', top: d + 'px' }, schrift, {
      color: 'transparent', WebkitTextStroke: '3px ' + (o.geistfarbe || '#E3D8B240'),
    }), text);
  }
  const zeile = div(huelle, Object.assign({ position: 'relative' }, schrift, {
    color: o.color || T_BEIGE,
    textShadow: o.flach ? 'none' : tiefe(o.tiefe || 16, o.schatten),
  }));
  zeile.innerHTML = [...text].map(c =>
    `<span style="position:relative;display:inline-block">${c === ' ' ? '&nbsp;' : c}</span>`).join('');
  huelle.letters = [...zeile.children];
  huelle.zeile = zeile;
  return huelle;
}

// Zerspringen: die Hülle wird in Scherben kopiert, jede mit einem diagonalen
// Ausschnitt in Bühnenkoordinaten, und die Scherben schieben sich gegeneinander.
// Das Original ist so lange weg; die Scherben sind nur so lange da.
function splitter(el, at, dur, o) {
  o = o || {};
  const n = o.n || 7, weite = o.weite || 150, schraege = o.schraege || 170;
  const H = 576, W = 1024;
  const rahmen = div(el.parentElement, { inset: '0', opacity: '0' });
  for (let i = 0; i < n; i++) {
    const x0 = i * W / n, x1 = (i + 1) * W / n;
    const fenster = div(rahmen, {
      inset: '0',
      clipPath: `polygon(${x0}px 0, ${x1}px 0, ${x1 - schraege}px ${H}px, ${x0 - schraege}px ${H}px)`,
    });
    const kopie = el.cloneNode(true);
    fenster.appendChild(kopie);
    const r = (i % 2 ? 1 : -1) * (weite * (0.45 + (i % 3) * 0.32));
    A(fenster, [
      { transform: 'translate(0,0)' },
      { transform: `translate(${r}px, ${r * 0.34}px)`, offset: .4 },
      { transform: `translate(${r * 0.18}px, ${r * 0.06}px)`, offset: .72 },
      { transform: 'translate(0,0)' },
    ], dur, at, { e: 'cubic-bezier(.3,.9,.3,1)', fill: 'none' });
  }
  // Umschalten: Original weg, Scherben da, und am Ende zurück.
  A(rahmen, [{ opacity: 1 }, { opacity: 1 }], dur, at, { fill: 'none', e: 'linear' });
  A(el, [{ opacity: 0 }, { opacity: 0 }], dur, at, { fill: 'none', e: 'linear' });
  return rahmen;
}

// Das Kachelmuster: Reihen des Wortes, jede mit einem versetzten Geist. Die
// Reihen laufen abwechselnd auseinander, die Kacheln springen nacheinander an.
function muster(parent, text, at, dur, o) {
  o = o || {};
  const wrap = flaeche(parent, { background: o.grund || 'var(--mid)' });
  const reihen = o.reihen || 4, spalten = o.spalten || 4, size = o.size || 76;
  const schrift = {
    fontFamily: 'var(--font)', fontWeight: 800, fontSize: size + 'px',
    lineHeight: 1, letterSpacing: '-.03em', whiteSpace: 'nowrap',
  };
  const alle = [];
  for (let r = 0; r < reihen; r++) {
    const row = div(wrap, {
      left: '-20%', top: (14 + r * (576 / reihen)) + 'px', width: '140%',
      display: 'flex', justifyContent: 'space-around',
    });
    for (let c = 0; c < spalten; c++) {
      const zelle = div(row, { position: 'relative', opacity: '0' });
      div(zelle, Object.assign({ left: (size * .16) + 'px', top: (size * .5) + 'px' }, schrift, {
        color: 'transparent', WebkitTextStroke: '2px #E3D8B259',
      }), text);
      div(zelle, Object.assign({ position: 'relative' }, schrift, { color: T_BEIGE }), text);
      alle.push(zelle);
    }
    A(row, [{ transform: 'translateX(0)' }, { transform: `translateX(${r % 2 ? 130 : -130}px)` }],
      dur, at, { e: 'linear', fill: 'forwards' });
  }
  // Immer dieselbe Reihenfolge, sonst flackert der Clip beim Rendern.
  const R = rng(9);
  alle.map(z => [z, R()]).sort((a, b) => a[1] - b[1])
    .forEach(([z], i) => A(z, [{ opacity: 0 }, { opacity: 1 }], 1, at + 60 + i * 24, { e: 'linear', fill: 'forwards' }));
  return wrap;
}

// Dicke Streifen fahren über das ganze Bild. Ihre Ruhelage liegt links
// ausserhalb, denn mit fill none stehen sie vor und nach dem Lauf dort, wo das
// Element selbst steht.
function schraeg(parent, at, dur, o) {
  o = o || {};
  const weg = 1600;
  const wrap = div(parent, {
    inset: '-200px', overflow: 'hidden', background: o.grund || T_TIEF,
    transform: `translateX(${-weg}px)`,
  });
  const breit = o.breit || 140;
  for (let i = 0; i < 16; i++)
    div(wrap, {
      left: (i * breit * 2 - 400) + 'px', top: '-300px', width: breit + 'px', height: '1400px',
      background: o.farbe || T_BEIGE, transform: 'rotate(-38deg)',
    });
  A(wrap, [{ transform: `translateX(${-weg}px)` }, { transform: `translateX(${weg}px)` }],
    dur, at, { e: o.e || 'cubic-bezier(.5,.02,.4,1)', fill: 'none' });
  return wrap;
}

// Das Vereinszeichen gross in der Mitte, mit einem harten Schlagschatten.
function marke(parent, src, at, dur) {
  if (!src) return null;
  const el = div(parent, { left: '50%', top: '50%', transform: 'translate(-50%,-50%)', opacity: '0' },
    `<img src="${src}" style="position:relative;display:block;width:380px;filter:drop-shadow(18px 18px 0 ${T_TIEF})">`);
  A(el, [
    { opacity: 0, transform: 'translate(-50%,-50%) scale(1.6) rotate(-10deg)' },
    { opacity: 1, transform: 'translate(-50%,-50%) scale(.95) rotate(3deg)', offset: .52 },
    { opacity: 1, transform: 'translate(-50%,-50%) scale(1) rotate(0deg)' },
  ], 420, at);
  for (let i = 0; i * 1300 < dur - 420; i++)
    A(el, [
      { transform: 'translate(-50%,-50%) rotate(0deg) scale(1)' },
      { transform: 'translate(-50%,-50%) rotate(-3deg) scale(1.04)', offset: .5 },
      { transform: 'translate(-50%,-50%) rotate(0deg) scale(1)' },
    ], 1300, at + 420 + i * 1300, { e: 'ease-in-out', fill: 'none' });
  return el;
}
