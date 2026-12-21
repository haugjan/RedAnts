/* ==========================================================================
   Start einer Banden-Animation
   --------------------------------------------------------------------------
   Eine Bandenvorlage (tor-bande.html, …) ruft am Ende

     band({ word: 'Tooor!', fn: (S, job) => { … } })

   S ist der lange Streifen eines Segments: 192 hoch, S.len lang. fn wird für
   jedes Segment einmal aufgerufen und zeichnet jedes Mal dasselbe. Die Halle
   setzt die Segmente nebeneinander wieder zum langen Streifen zusammen, und
   eine Bewegung über S.len läuft deshalb über eine ganze Bandenseite.

   Links und rechts der Wand hängt dieselbe Bande und zeigt dasselbe. Was hier
   entsteht, erscheint also zweimal, spiegelbildlich um die Wand herum: etwas,
   das von einer Seite zur anderen wandert, kann es nicht geben.

   Die Masse kommen vom Agenten als bw (Breite eines Segments), bh (Höhe) und
   bn (Anzahl), entweder in der Adresszeile oder, wo es keine gibt, als
   window.__band = { bw, bh, bn }. Ohne Angabe gilt Stratos.

   Bausteine, Zeiten in Millisekunden ab Start:
     S.len                    Länge des gedachten Streifens, also einer Seite
     S.add(css, html, cls)    neues Kästchen im Streifen
     S.run(text, css)         das laufende Wort als Kette mit Rauten dazwischen;
                              el.tile ist die Breite einer Kachel
     A(el, keyframes, dauer, start, { e, fill })   Web-Animation
     STR                      Farben aus den Vorlagen: top, mid, seam,
                              seammid, base, beige, stroke

   Der Vertrag mit dem Agenten ist derselbe wie bei den Wandanimationen: die
   Seite setzt am Schluss window.clip = { ready: true, duration: <ms> } und
   bewegt alles über die Web-Animations-API, denn der Agent hält die Zeit an
   und spult jedes Einzelbild einzeln vor.
   ========================================================================== */

const STR = { top: '#D3595A', mid: '#A02E2F', seam: '#881F1E', seammid: '#711412', base: '#5A0709', beige: '#E3D8B2', stroke: '#2A0203' };
const EO = 'cubic-bezier(.16,.84,.24,1)';
const CALM = 'cubic-bezier(.35,0,.25,1)';

function A(el, kf, d, t, o = {}) {
  return el ? el.animate(kf, { duration: d, delay: t, easing: o.e || EO, fill: o.fill || 'both' }) : null;
}

// Dieselben Bausteine wie auf der Wand, nur auf 192 Zeilen. Es gilt dieselbe
// Regel: was erst später kommen soll, ist am Element selbst unsichtbar, denn
// fill forwards füllt nur nach vorne.

// Ein neues Kästchen. Dasselbe wie in engine.js, aber die Bandenseiten laden
// engine.js nicht: sie bringen ihre Bühne selbst mit.
function div(parent, css, html, cls) {
  const d = document.createElement('div');
  if (cls) d.className = cls;
  if (typeof css === 'string') d.style.cssText = css; else Object.assign(d.style, css || {});
  if (html != null) d.innerHTML = html;
  parent.appendChild(d);
  return d;
}

// Die Extrusion, die der Schrift Tiefe gibt.
function tiefe(px, farbe) {
  const teile = [];
  for (let i = 1; i <= px; i++) teile.push(`${i}px ${i}px 0 ${farbe || STR.base}`);
  teile.push(`${px + 2}px ${px + 2}px 0 ${STR.stroke}`);
  return teile.join(',');
}

// Eine Ebene über dem ganzen Streifen, zunächst unsichtbar.
function ebene(S, css) {
  return S.add(Object.assign({ left: '0', top: '0', width: S.len + 'px', height: '192px', opacity: '0' }, css || {}));
}

function szene(el, von, bis) {
  A(el, [{ opacity: 0 }, { opacity: 1 }], 1, von, { fill: 'forwards', e: 'linear' });
  if (bis != null) A(el, [{ opacity: 1 }, { opacity: 0 }], 1, bis, { fill: 'forwards', e: 'linear' });
  return el;
}

// Das grosse Wort als Kette über den ganzen Streifen, mit Extrusion und Geist.
function gross(S, parent, text, o) {
  o = o || {};
  const size = o.size || 150;
  const schrift = {
    whiteSpace: 'nowrap', fontFamily: 'var(--font)', fontWeight: 800,
    fontSize: size + 'px', lineHeight: 1, letterSpacing: '-.03em',
  };
  const probe = div(parent, Object.assign({ visibility: 'hidden', left: '0', top: '0' }, schrift), text + '&nbsp;&nbsp;');
  const kachel = probe.scrollWidth;
  probe.remove();
  const n = Math.ceil(S.len / kachel) + 2;
  const inhalt = (text + '&nbsp;&nbsp;').repeat(n);
  const huelle = div(parent, { left: '0', top: '50%', transform: 'translateY(-50%)' });
  if (o.geist !== 0) {
    const d = o.geist || 16;
    div(huelle, Object.assign({ left: d + 'px', top: d + 'px' }, schrift, {
      color: 'transparent', WebkitTextStroke: '2px #E3D8B240',
    }), inhalt);
  }
  div(huelle, Object.assign({ position: 'relative' }, schrift, {
    color: o.color || STR.beige, textShadow: tiefe(o.tiefe || 10, o.schatten),
  }), inhalt);
  huelle.kachel = kachel;
  return huelle;
}

// Zerspringen: Scherben mit diagonalem Ausschnitt, die sich gegeneinander
// schieben. Auf 192 Zeilen sind die Schnitte enger als auf der Wand.
function splitter(S, el, at, dur, o) {
  o = o || {};
  const n = o.n || 14, weite = o.weite || 70, schraege = o.schraege || 60, H = 192;
  const breite = S.len / n;
  const rahmen = div(el.parentElement, { left: '0', top: '0', width: S.len + 'px', height: '192px', opacity: '0' });
  for (let i = 0; i < n; i++) {
    const x0 = i * breite, x1 = (i + 1) * breite;
    const fenster = div(rahmen, {
      left: '0', top: '0', width: S.len + 'px', height: '192px',
      clipPath: `polygon(${x0}px 0, ${x1}px 0, ${x1 - schraege}px ${H}px, ${x0 - schraege}px ${H}px)`,
    });
    fenster.appendChild(el.cloneNode(true));
    const r = (i % 2 ? 1 : -1) * (weite * (0.4 + (i % 3) * 0.3));
    A(fenster, [
      { transform: 'translate(0,0)' },
      { transform: `translate(${r}px, ${r * 0.3}px)`, offset: .4 },
      { transform: `translate(${r * 0.16}px, ${r * 0.05}px)`, offset: .72 },
      { transform: 'translate(0,0)' },
    ], dur, at, { e: 'cubic-bezier(.3,.9,.3,1)', fill: 'none' });
  }
  A(rahmen, [{ opacity: 1 }, { opacity: 1 }], dur, at, { fill: 'none', e: 'linear' });
  A(el, [{ opacity: 0 }, { opacity: 0 }], dur, at, { fill: 'none', e: 'linear' });
  return rahmen;
}

// Fahnen, die der Bande entlanglaufen. Ihre Ruhelage liegt links ausserhalb des
// Streifens, denn mit fill none stehen sie vor und nach dem Lauf genau dort, wo
// das Element selbst steht.
function flags(S, at, cols) {
  (cols || [STR.beige, STR.top, STR.base]).forEach((c, i) => {
    const bar = S.add({
      left: '0', top: '-12px', width: '720px', height: '216px', background: c,
      transform: 'skewX(-18deg) translateX(-900px)',
    });
    A(bar, [
      { transform: 'skewX(-18deg) translateX(-900px)' },
      { transform: `skewX(-18deg) translateX(${S.len + 900}px)` },
    ], 1700, at + i * 110, { e: 'cubic-bezier(.5,.05,.4,1)', fill: 'none' });
  });
}

function band(def) {
  go(def).catch(e => { window.clip = { ready: false, error: String(e && e.stack || e) }; });
}

async function go(def) {
  const params = new URLSearchParams(location.search);
  const id = params.get('job') || window.__job || '';
  const job = await (await fetch('job/' + encodeURIComponent(id), { cache: 'no-store' })).json().catch(() => ({}));

  // Die Masse kommen normalerweise aus der Adresszeile. Eine Seite, die über
  // srcdoc eingesetzt ist (die Vorschau im Backoffice, die Vorschau als eine
  // einzige Datei), hat keine; sie reicht window.__band herein.
  const opt = window.__band || {};
  const bw = Number(params.get('bw') || opt.bw || 2304);
  const bh = Number(params.get('bh') || opt.bh || 192);
  const bn = Number(params.get('bn') || opt.bn || 4);
  // Der gedachte Streifen ist immer 192 hoch; der Massstab bringt ihn auf die Bande.
  // Gestaltet wird eine Seite, nicht beide: links und rechts der Wand hängt dieselbe
  // Bande und zeigt dasselbe, darum ist der Streifen halb so lang wie alle Segmente
  // zusammen, und die hintere Hälfte der Segmente zeigt ihn ein zweites Mal.
  const unit = bh / 192;
  const half = bw * bn / 2;
  const len = Math.round(half / unit);

  const box = document.createElement('div');
  box.id = 'solo';
  box.style.width = bw + 'px';
  box.style.height = (bh * bn) + 'px';
  document.body.appendChild(box);
  document.body.classList.add('solo');

  await document.fonts.ready;

  const strips = [];
  for (let i = 0; i < bn; i++) {
    const row = document.createElement('div');
    row.className = 'row';
    row.style.top = (i * bh) + 'px';
    row.style.width = bw + 'px';
    row.style.height = bh + 'px';
    const strip = document.createElement('div');
    strip.className = 'strip';
    strip.style.width = len + 'px';
    strip.style.transform = `scale(${unit}) translateX(${-((i * bw) % half) / unit}px)`;
    row.appendChild(strip);
    box.appendChild(row);
    strips.push(strip);
  }

  const preview = params.has('preview') || window.__preview === true;
  if (preview) {
    const fit = () => {
      if (!innerWidth) { requestAnimationFrame(fit); return; }
      box.style.transformOrigin = '0 0';
      box.style.transform = `scale(${innerWidth / bw})`;
    };
    fit();
    addEventListener('resize', fit);
  }

  const word = typeof def.word === 'function' ? def.word(job) : (def.word || '');
  for (const strip of strips) def.fn(api(strip, len, word), job);

  await Promise.all([...document.images].map(i => i.complete ? 0 : new Promise(r => i.onload = i.onerror = r)));
  const end = Math.max(0, ...document.getAnimations().map(a => a.effect.getComputedTiming().endTime || 0));
  if (preview) document.getAnimations().forEach(a => a.play());
  window.clip = { ready: true, duration: end };
}

function api(strip, len, word) {
  const S = {
    el: strip,
    len,
    word,
    add(css, html, cls) {
      const d = document.createElement('div');
      if (cls) d.className = cls;
      Object.assign(d.style, css || {});
      if (html != null) d.innerHTML = html;
      strip.appendChild(d);
      return d;
    },
    // Das Wort als Kette, lang genug für den ganzen Streifen plus eine Kachel
    // Vorrat, damit es ohne Naht weiterlaufen kann. Gibt die Kachelbreite mit.
    run(text, css) {
      const probe = S.add({ visibility: 'hidden' }, `<span>${text}</span><i></i>`, 'run');
      const tile = probe.scrollWidth;
      probe.remove();
      const copies = Math.ceil(len / tile) + 2;
      const el = S.add(Object.assign({ width: (tile * copies) + 'px' }, css || {}),
        `<span>${text}</span><i></i>`.repeat(copies), 'run');
      el.tile = tile;
      return el;
    },
  };
  return S;
}
