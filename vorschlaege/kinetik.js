/* ==========================================================================
   Kinetik-Bausteine für die Wand
   --------------------------------------------------------------------------
   Die Grammatik aus dem HCR-Clip, in den Farben der Red Ants: Flächen, die
   schräg umschlagen, ein Wort, das quer durchfährt, und ein Kachelmuster aus
   demselben Wort. Alles auf der Ebene .fx, damit es über dem Bild liegt und
   am Schluss verschwinden kann.
   ========================================================================== */

// Eine Fläche wischt schräg herein und bleibt stehen. Gibt sie zurück.
// Der geschlossene Zustand steht am Element selbst: eine Bewegung mit fill
// forwards füllt nur nach vorne, die Fläche stünde sonst von Anfang an da.
function flood(parent, color, at, dur = 300, back = false) {
  const shut = back ? 'polygon(104% 0, 104% 0, 124% 100%, 124% 100%)' : 'polygon(-8% 0, -8% 0, -28% 100%, -28% 100%)';
  const open = 'polygon(-8% 0, 124% 0, 104% 100%, -28% 100%)';
  const el = div(parent, { inset: '0', background: color, clipPath: shut });
  A(el, [{ clipPath: shut }, { clipPath: open }], dur, at, { e: 'cubic-bezier(.7,0,.25,1)', fill: 'forwards' });
  return el;
}

// Drei schräge Streifen fahren als Übergang durchs Bild. Ihre Ruhelage liegt
// links ausserhalb des Bildes, denn mit fill none stehen sie vor und nach dem
// Lauf genau dort, wo das Element selbst steht.
function wipeBars(parent, cols, at, dur = 460) {
  cols.forEach((c, i) => {
    const bar = div(parent, {
      left: '-40%', top: '0', width: '58%', height: '576px', background: c,
      transform: 'skewX(-14deg) translateX(-120%)',
    });
    A(bar, [{ transform: 'skewX(-14deg) translateX(-120%)' }, { transform: 'skewX(-14deg) translateX(260%)' }],
      dur, at + i * 70, { e: 'cubic-bezier(.55,.05,.3,1)', fill: 'none' });
  });
}

// Das Wort als Kette, die quer durchs Bild fährt.
function marquee(parent, text, at, dur, css, dist) {
  const row = div(parent, Object.assign({
    left: '0', top: '0', height: '576px', display: 'flex', alignItems: 'center',
    whiteSpace: 'nowrap', fontFamily: 'var(--font)', fontStyle: 'italic', fontWeight: 900,
    textTransform: 'uppercase', lineHeight: 1, letterSpacing: '-.02em',
  }, css || {}), (`<span style="position:relative;padding-right:64px">${text}</span>`).repeat(6));
  A(row, [{ transform: 'translateX(0)' }, { transform: `translateX(${dist}px)` }], dur, at, { e: 'linear', fill: 'forwards' });
  return row;
}

// Das Kachelmuster: dasselbe Wort in Reihen, die abwechselnd auseinanderlaufen.
function tiles(parent, text, at, dur, css) {
  const wrap = div(parent, { inset: '0', overflow: 'hidden' });
  for (let r = 0; r < 5; r++) {
    const row = div(wrap, Object.assign({
      left: '-30%', top: (14 + r * 112) + 'px', whiteSpace: 'nowrap',
      fontFamily: 'var(--font)', fontStyle: 'italic', fontWeight: 900, fontSize: '58px',
      lineHeight: 1, textTransform: 'uppercase', opacity: r % 2 ? .55 : 1,
    }, css || {}), (`<span style="position:relative;padding-right:56px">${text}</span>`).repeat(9));
    const way = r % 2 ? 260 : -260;
    A(row, [{ transform: 'translateX(0)' }, { transform: `translateX(${way}px)` }], dur, at, { e: 'linear', fill: 'forwards' });
  }
  return wrap;
}
