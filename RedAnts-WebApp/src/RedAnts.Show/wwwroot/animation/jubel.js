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
