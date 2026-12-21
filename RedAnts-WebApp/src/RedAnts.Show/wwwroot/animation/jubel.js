/* ==========================================================================
   Bausteine für den Torjubel
   --------------------------------------------------------------------------
   Aus den Vereinsvorlagen kommen die Farben, nicht die Machart. Und die Machart
   ist hier: Takt.

   KEIN EINLAUFEN   Nichts schiebt sich herein, nichts wischt, nichts gleitet.
                    Ein Bild ist da oder es ist nicht da. Was hereinfährt, sieht
                    aus wie eine Folienüberblendung und wirkt auch so.
   AUFTAUCHEN       Was erscheint, kommt von klein auf gross und schiesst dabei
                    ein Stück über sein Mass hinaus. Von gross auf klein sieht
                    aus, als ob etwas zurückweicht; von klein auf gross sieht
                    aus, als ob etwas kommt.
   PULS             Und es bleibt nicht stehen. Auf jedem Takt zieht es wieder
                    an. Eine Halle lebt vom Takt, nicht von Ruhe im Bild.
   BLITZ            Auf jedem Schnitt ein weisser Blitz über zwei Einzelbilder.
                    Er macht aus einem Wechsel einen Knall.
   EINE SACHE       Pro Bild steht eine Sache: das Wort oder das Zeichen. Eine
                    Vereinszeile dazu wird auf dieser Fläche zu klein und nimmt
                    dem Wort die Wucht.

   Der Takt ist 460 ms. Jeder Schnitt und jeder Puls sitzt darauf.

   Es gilt eine Regel für alles hier: was erst später kommen soll, ist am
   Element selbst unsichtbar. fill forwards füllt nur nach vorne; vor dem Start
   zeigt ein Element seinen eigenen Stil.

   TAKT                  460 ms, der Takt des ganzen Clips
   bild(p, css)          eine Ebene über der Bühne, unsichtbar
   schnitt(el, von, bis) hart an, hart aus. Kein Übergang.
   blitz(p, at)          weisser Blitz über zwei Einzelbilder
   auf(el, at, o)        auftauchen: von klein auf Mass, mit Schuss
   sog(el, von, bis, o)  weiterwachsen ueber die ganze Szene
   puls(el, von, bis)    auf jedem Takt wieder anziehen
   wort(p, text, o)      die grosse Zeile, sofort da
   fahrt(p, von, bis, at, dur)  langsame Fahrt quer durchs Bild
   splitter(el, at, dur, o)     zerspringt in diagonale Scherben und zurueck
   kacheln(p, text, at, dur, o) dasselbe Wort als Muster mit versetztem Umriss
   streifen(p, at, dur, o)      dicke Streifen fahren schraeg durchs Bild
   marke(p, src, o)      das Vereinszeichen, sofort da
   ========================================================================== */

const TAKT = 460;
const HART = 'cubic-bezier(.16,.9,.28,1)';
const T_BEIGE = '#E3D8B2';

function bild(parent, css) {
  return div(parent, Object.assign({ inset: '0', overflow: 'hidden', opacity: '0' }, css || {}));
}

// Hart an, hart aus: eine Millisekunde, kein Übergang. Beide Bewegungen füllen
// nach vorne, darum gilt zwischen von und bis die erste und danach die zweite.
function schnitt(el, von, bis) {
  // Ein Schnitt auf null hat kein Vorher: das Element steht von Anfang an da,
  // sonst ist das erste Einzelbild des Clips leer.
  if (von <= 0) el.style.opacity = '1';
  else A(el, [{ opacity: 0 }, { opacity: 1 }], 1, von, { fill: 'forwards', e: 'linear' });
  if (bis != null) A(el, [{ opacity: 1 }, { opacity: 0 }], 1, bis, { fill: 'forwards', e: 'linear' });
  return el;
}

// Der Blitz auf dem Schnitt: zwei Einzelbilder weiss, dann weg.
function blitz(parent, at, staerke) {
  const el = div(parent, { inset: '0', background: '#FFFFFF', opacity: '0', pointerEvents: 'none' });
  A(el, [{ opacity: staerke == null ? .62 : staerke }, { opacity: 0 }], 90, at, { e: 'linear', fill: 'none' });
  return el;
}

// Auftauchen: von klein auf Mass, mit einem Schuss darüber hinaus. Von gross
// auf klein zu kommen sieht aus, als ob etwas zurückweicht; von klein auf gross
// sieht aus, als ob etwas kommt. Das ist der ganze Unterschied.
function auf(el, at, o) {
  o = o || {};
  A(el, [{ opacity: 0 }, { opacity: 1 }], o.blende == null ? 260 : o.blende, at, { e: 'linear', fill: 'both' });
  // Die Beschleunigung sitzt an jedem Punkt einzeln und nicht ueber der ganzen
  // Bewegung: eine Beschleunigung ueber alles verschiebt die Zwischenpunkte, und
  // dann ist das Wachsen nach zwei Einzelbildern vorbei statt nach acht.
  return A(el, [
    { transform: 'scale(' + (o.von || .58) + ')', easing: 'cubic-bezier(.24,.58,.34,1)' },
    { transform: 'scale(' + (o.ueber || 1.05) + ')', offset: .7, easing: 'cubic-bezier(.4,0,.5,1)' },
    { transform: 'scale(1)' },
  ], o.dur || 460, at, { e: 'linear', fill: 'both' });
}

// Ein Schub, der über die ganze Szene weiterwächst. Er liegt auf einer eigenen
// Hülle, damit der Puls daneben auf seinem Mass bleibt.
function sog(el, von, bis, o) {
  o = o || {};
  return A(el, [
    { transform: 'scale(1)' },
    { transform: 'scale(' + (o.bis || 1.08) + ')' },
  ], bis - von, von, { e: 'linear', fill: 'both' });
}

// Auf jedem Takt wieder anziehen. Mit fill none sitzt das Element zwischen den
// Schlägen auf seinem Mass, es driftet also nicht weg.
function puls(el, von, bis, o) {
  o = o || {};
  const takt = o.takt || TAKT, hub = o.hub || 1.07;
  for (let t = von; t < bis; t += takt)
    A(el, [
      { transform: 'scale(' + hub + ')' },
      { transform: 'scale(1)' },
    ], o.dur || 190, t, { e: HART, fill: 'none' });
  return el;
}

// Die grosse Zeile. Sie steht sofort da, in voller Grösse, und wird nicht
// hereingeschoben.
function wort(parent, text, o) {
  o = o || {};
  return div(parent, Object.assign({
    left: '0', right: '0', top: (o.top == null ? 150 : o.top) + 'px',
    textAlign: o.satz || 'center',
    fontFamily: 'var(--font)', fontWeight: 800, fontSize: (o.size || 300) + 'px',
    lineHeight: .92, letterSpacing: '-.035em', whiteSpace: 'nowrap',
    color: o.farbe || T_BEIGE,
  }, o.css || {}), text);
}

// Das Vereinszeichen, gross und mittig. Es ist für Weiss gezeichnet, darum
// bekommt es eine weisse Fläche und keinen roten Grund.
// Zentriert wird über flex und nicht über translate: schlag() und puls()
// schreiben transform, und ein translate darin würde beim Schlag verloren gehen.
function marke(parent, src, o) {
  if (!src) return null;
  o = o || {};
  return div(parent, { inset: '0', display: 'flex', alignItems: 'center', justifyContent: 'center' },
    '<img src="' + src + '" style="position:relative;display:block;height:' + (o.hoch || 440) + 'px;width:auto">');
}

/* --------------------------------------------------------------------------
   Was der Clip des Partnervereins zusätzlich füllt. Alles flach: keine
   Extrusion, kein Schlagschatten, kein Leuchten. Die Wucht kommt aus Grösse,
   Bewegung und Schnitt, nicht aus Effekten auf der Schrift.
   -------------------------------------------------------------------------- */

// Langsame Fahrt quer durchs Bild. Sie liegt auf einer eigenen Hülle, weil der
// Puls dieselbe Eigenschaft schreibt und die beiden sich sonst überschreiben.
function fahrt(parent, von, bis, at, dur) {
  const el = div(parent, { inset: '0', transform: 'translateX(' + von + 'px)' });
  A(el, [{ transform: 'translateX(' + von + 'px)' }, { transform: 'translateX(' + bis + 'px)' }],
    dur, at, { e: 'linear', fill: 'both' });
  return el;
}

// Zerspringen: das Bild wird in diagonale Scherben kopiert, die sich
// gegeneinander schieben und wieder zusammensetzen. Das ist der eine Effekt,
// der den Clip des Partnervereins ausmacht.
function splitter(el, at, dur, o) {
  o = o || {};
  const n = o.n || 7, weite = o.weite || 170, schraege = o.schraege || 180, W = 1024, H = 576;
  const rahmen = div(el.parentElement, { inset: '0', opacity: '0' });
  for (let i = 0; i < n; i++) {
    const x0 = i * W / n, x1 = (i + 1) * W / n;
    const fenster = div(rahmen, {
      inset: '0',
      clipPath: 'polygon(' + x0 + 'px 0, ' + x1 + 'px 0, ' + (x1 - schraege) + 'px ' + H + 'px, ' + (x0 - schraege) + 'px ' + H + 'px)',
    });
    fenster.appendChild(el.cloneNode(true));
    const r = (i % 2 ? 1 : -1) * (weite * (0.45 + (i % 3) * 0.32));
    A(fenster, [
      { transform: 'translate(0,0)' },
      { transform: 'translate(' + r + 'px,' + (r * 0.34) + 'px)', offset: .4 },
      { transform: 'translate(' + (r * 0.18) + 'px,' + (r * 0.06) + 'px)', offset: .72 },
      { transform: 'translate(0,0)' },
    ], dur, at, { e: 'cubic-bezier(.3,.9,.3,1)', fill: 'none' });
  }
  // Umschalten: Original weg, Scherben da, danach zurück.
  A(rahmen, [{ opacity: 1 }, { opacity: 1 }], dur, at, { fill: 'none', e: 'linear' });
  A(el, [{ opacity: 0 }, { opacity: 0 }], dur, at, { fill: 'none', e: 'linear' });
  return rahmen;
}

// Das Kachelbild: dasselbe Wort in Reihen, jede mit einem versetzten Umriss
// dahinter. Die Kacheln springen im Takt an, die Reihen laufen auseinander.
function kacheln(parent, text, at, dur, o) {
  o = o || {};
  const reihen = o.reihen || 4, spalten = o.spalten || 3, size = o.size || 104;
  const schrift = {
    fontFamily: 'var(--font)', fontWeight: 800, fontSize: size + 'px',
    lineHeight: 1, letterSpacing: '-.03em', whiteSpace: 'nowrap',
  };
  const alle = [];
  for (let r = 0; r < reihen; r++) {
    const row = div(parent, {
      left: '-22%', top: (10 + r * (576 / reihen)) + 'px', width: '144%',
      display: 'flex', justifyContent: 'space-around',
    });
    for (let c = 0; c < spalten; c++) {
      const zelle = div(row, { position: 'relative', opacity: '0' });
      div(zelle, Object.assign({ left: (size * .16) + 'px', top: (size * .5) + 'px' }, schrift, {
        color: 'transparent', WebkitTextStroke: '2px #E3D8B255',
      }), text);
      div(zelle, Object.assign({ position: 'relative' }, schrift, { color: T_BEIGE }), text);
      alle.push(zelle);
    }
    A(row, [{ transform: 'translateX(0)' }, { transform: 'translateX(' + (r % 2 ? 140 : -140) + 'px)' }],
      dur, at, { e: 'linear', fill: 'forwards' });
  }
  // Immer dieselbe Reihenfolge, sonst flackert der Clip beim Rendern.
  const R = rng(9);
  alle.map(z => [z, R()]).sort((a, b) => a[1] - b[1])
    .forEach(([z], i) => A(z, [{ opacity: 0 }, { opacity: 1 }], 1, at + 40 + i * 28, { e: 'linear', fill: 'forwards' }));
  return parent;
}

// Dicke Streifen fahren schräg über das ganze Bild. Ihre Ruhelage liegt
// ausserhalb, denn mit fill none stehen sie vor und nach dem Lauf dort, wo das
// Element selbst steht.
function streifen(parent, at, dur, o) {
  o = o || {};
  const weg = 1700;
  const wrap = div(parent, {
    inset: '-200px', overflow: 'hidden', background: o.grund || 'var(--base)',
    transform: 'translateX(' + -weg + 'px)',
  });
  const breit = o.breit || 150;
  for (let i = 0; i < 16; i++)
    div(wrap, {
      left: (i * breit * 2 - 400) + 'px', top: '-300px', width: breit + 'px', height: '1500px',
      background: o.farbe || T_BEIGE, transform: 'rotate(-38deg)',
    });
  A(wrap, [{ transform: 'translateX(' + -weg + 'px)' }, { transform: 'translateX(' + weg + 'px)' }],
    dur || 420, at, { e: 'cubic-bezier(.5,.02,.4,1)', fill: 'none' });
  return wrap;
}
