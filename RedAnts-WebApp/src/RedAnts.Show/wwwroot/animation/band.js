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

// Dieselben Bausteine wie auf der Wand, nur auf 192 Zeilen, und mit denselben
// Regeln: Raster, Hierarchie, flache Flaechen, harte Masken, halten statt
// dauernd bewegen. Was erst spaeter kommen soll, ist am Element selbst
// unsichtbar, denn fill forwards fuellt nur nach vorne.

const WISCH = 'cubic-bezier(.76,0,.24,1)';
const EIN = 'cubic-bezier(.16,.84,.24,1)';
const SEITE = { links: 'inset(0 100% 0 0)', rechts: 'inset(0 0 0 100%)', oben: 'inset(0 0 100% 0)', unten: 'inset(100% 0 0 0)' };

// Ein neues Kaestchen. Dasselbe wie in engine.js, aber die Bandenseiten laden
// engine.js nicht: sie bringen ihre Buehne selbst mit.
function div(parent, css, html, cls) {
  const d = document.createElement('div');
  if (cls) d.className = cls;
  if (typeof css === 'string') d.style.cssText = css; else Object.assign(d.style, css || {});
  if (html != null) d.innerHTML = html;
  parent.appendChild(d);
  return d;
}

// Eine Ebene ueber dem ganzen Streifen, zunaechst unsichtbar.
function ebene(S, css) {
  return S.add(Object.assign({ left: '0', top: '0', width: S.len + 'px', height: '192px', opacity: '0' }, css || {}));
}

function szene(el, von, bis) {
  A(el, [{ opacity: 0 }, { opacity: 1 }], 1, von, { fill: 'forwards', e: 'linear' });
  if (bis != null) A(el, [{ opacity: 1 }, { opacity: 0 }], 1, bis, { fill: 'forwards', e: 'linear' });
  return el;
}

function platte(parent, o) {
  o = o || {};
  const von = SEITE[o.von || 'links'];
  const el = div(parent, Object.assign({ background: o.farbe || STR.base, clipPath: von }, o.css || {}));
  A(el, [{ clipPath: von }, { clipPath: 'inset(0 0 0 0)' }], o.dur || 460, o.at || 0, { e: WISCH, fill: 'forwards' });
  if (o.bis != null)
    A(el, [{ clipPath: 'inset(0 0 0 0)' }, { clipPath: SEITE[o.raus || 'rechts'] }],
      o.dur || 460, o.bis, { e: WISCH, fill: 'forwards' });
  return el;
}

function strich(parent, o) {
  o = o || {};
  const el = div(parent, Object.assign({
    height: (o.dick || 4) + 'px', background: o.farbe || STR.beige,
    transformOrigin: o.von === 'rechts' ? '100% 50%' : '0 50%', transform: 'scaleX(0)',
  }, o.css || {}));
  A(el, [{ transform: 'scaleX(0)' }, { transform: 'scaleX(1)' }], o.dur || 420, o.at || 0, { e: EIN, fill: 'forwards' });
  return el;
}

// Eine Kette desselben Textes ueber den ganzen Streifen. Die Bande ist lang;
// ein einzelnes Wort darauf waere verloren.
function kette(S, parent, text, o) {
  o = o || {};
  const size = o.size || 40;
  const gesperrt = o.size && o.size > 70 ? '-.03em' : '.26em';
  const schrift = {
    whiteSpace: 'nowrap', fontFamily: 'var(--font)',
    fontWeight: o.size && o.size > 70 ? 800 : 600,
    fontSize: size + 'px', lineHeight: 1, letterSpacing: gesperrt,
    textTransform: o.size && o.size > 70 ? 'none' : 'uppercase',
    color: o.farbe || STR.beige,
  };
  const trenner = o.trenner == null ? '&nbsp;&nbsp;&#8226;&nbsp;&nbsp;' : o.trenner;
  const probe = div(parent, Object.assign({ visibility: 'hidden', left: '0', top: '0' }, schrift), text + trenner);
  const kachel = probe.scrollWidth;
  probe.remove();
  const el = div(parent, Object.assign({ left: '0', top: (o.top == null ? 70 : o.top) + 'px' }, schrift),
    (text + trenner).repeat(Math.ceil(S.len / kachel) + 2));
  el.kachel = kachel;
  if (o.maske) maske(el, o.at || 0, { dur: o.dur || 560, von: o.von });
  else {
    el.style.opacity = '0';
    A(el, [{ opacity: 0, transform: 'translateX(-14px)' }, { opacity: 1, transform: 'none' }],
      o.dur || 340, o.at || 0, { e: EIN, fill: 'forwards' });
  }
  if (o.bis != null) A(el, [{ opacity: 1 }, { opacity: 0 }], 1, o.bis, { fill: 'forwards', e: 'linear' });
  return el;
}

function maske(el, at, o) {
  o = o || {};
  const von = SEITE[o.von || 'links'], weg = o.weg == null ? 36 : o.weg;
  el.style.clipPath = von;
  A(el, [{ clipPath: von }, { clipPath: 'inset(-20% -20% -20% -20%)' }], o.dur || 560, at, { e: WISCH, fill: 'forwards' });
  A(el, [{ transform: `translateX(${o.von === 'rechts' ? weg : -weg}px)` }, { transform: 'none' }],
    (o.dur || 560) + 160, at, { e: EIN, fill: 'forwards' });
  return el;
}

// Schraege Felder, die der Bande entlanglaufen und stehen bleiben. Sie sind die
// Fortsetzung der Achse, die auf der Wand liegt.
function schraegfeld(S, parent, o) {
  o = o || {};
  const el = div(parent, {
    left: '-6%', width: '112%', height: (o.hoch || 150) + 'px', top: (o.top == null ? 22 : o.top) + 'px',
    background: o.farbe || STR.base,
    transform: `rotate(${o.winkel == null ? -7 : o.winkel}deg) translateX(-112%)`,
    transformOrigin: '50% 50%',
  });
  const w = o.winkel == null ? -7 : o.winkel;
  A(el, [{ transform: `rotate(${w}deg) translateX(-112%)` }, { transform: `rotate(${w}deg) translateX(0)` }],
    o.dur || 560, o.at || 0, { e: WISCH, fill: 'forwards' });
  if (o.bis != null)
    A(el, [{ transform: `rotate(${w}deg) translateX(0)` }, { transform: `rotate(${w}deg) translateX(112%)` }],
      o.dur || 560, o.bis, { e: WISCH, fill: 'forwards' });
  return el;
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
