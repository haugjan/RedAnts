/* ==========================================================================
   Bausteine für die Torjubel-Varianten
   --------------------------------------------------------------------------
   Fünf Spielarten desselben Moments, auf Wand und Bande. Alle arbeiten mit
   derselben Palette: ein Verlauf von --top über --mid nach --base und ein
   einziges Beige. Ein zweiter Rotton kommt nicht vor; was heller wirken soll,
   nimmt --top, was dunkler wirken soll, nimmt --base.

   word(parent, text, css)      das Wort, beige mit Kontur wie in den Vorlagen
   sheet(parent, css)           eine Fläche über der ganzen Bühne
   bars(parent, at, cols, dur)  schräge Streifen fahren als Übergang durch
   tiles(parent, text, at, dur) dasselbe Wort als Kachelmuster
   swell(el, at, dur, from, to) ein Atemzug: hinein, kurz darüber, zurück
   ========================================================================== */

const STROKE = '#2A0203';

function word(parent, text, css) {
  return div(parent, Object.assign({
    fontFamily: 'var(--font)', fontWeight: 700, whiteSpace: 'nowrap', lineHeight: 1,
    letterSpacing: '-.01em', color: 'var(--beige)',
    paintOrder: 'stroke fill', WebkitTextStroke: '7px ' + STROKE,
  }, css || {}), text);
}

function sheet(parent, css) {
  return div(parent, Object.assign({ inset: '0' }, css || {}));
}

// Schräge Streifen als Schnitt. Ihre Ruhelage liegt links ausserhalb des Bildes,
// denn mit fill none stehen sie vor und nach dem Lauf genau dort, wo sie stehen.
function bars(parent, at, cols, dur = 440) {
  cols.forEach((c, i) => {
    const bar = div(parent, {
      left: '-40%', top: '-10%', width: '56%', height: '120%', background: c,
      transform: 'skewX(-14deg) translateX(-130%)',
    });
    A(bar, [{ transform: 'skewX(-14deg) translateX(-130%)' }, { transform: 'skewX(-14deg) translateX(270%)' }],
      dur, at + i * 70, { e: 'cubic-bezier(.55,.05,.3,1)', fill: 'none' });
  });
}

// Dasselbe Wort als Muster, Reihe für Reihe in die Gegenrichtung.
function tiles(parent, text, at, dur, size = 58, rows = 5) {
  const wrap = div(parent, { inset: '0', overflow: 'hidden' });
  for (let r = 0; r < rows; r++) {
    const row = word(wrap, (`<span style="position:relative;padding-right:56px">${text}</span>`).repeat(10), {
      left: '-30%', top: (10 + r * (576 / rows)) + 'px', fontSize: size + 'px',
      opacity: r % 2 ? .5 : 1, WebkitTextStroke: '4px ' + STROKE,
    });
    A(row, [{ transform: 'translateX(0)' }, { transform: `translateX(${r % 2 ? 300 : -300}px)` }], dur, at, { e: 'linear', fill: 'forwards' });
  }
  return wrap;
}

function swell(el, at, dur, from = 1, to = 1.06, keep = '') {
  return A(el, [
    { transform: `${keep} scale(${from})` },
    { transform: `${keep} scale(${to})`, offset: .34 },
    { transform: `${keep} scale(${from})` },
  ], dur, at, { e: 'ease-in-out', fill: 'none' });
}
