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
     bild(S, css)             eine Ebene ueber dem Streifen, unsichtbar
     schnitt(el, von, bis)    hart an, hart aus
     blitz(S, p, at)          weisser Blitz ueber zwei Einzelbilder
     auf(el, at, o)           auftauchen: von klein auf Mass
     sog(el, von, bis, o)     weiterwachsen ueber die ganze Szene
     puls(el, von, bis)       auf jedem Takt wieder anziehen
     kette(S, p, text, o)     das Wort als Kette ueber den Streifen
     marken(S, p, src, o)     eine Reihe des Vereinszeichens
     A(el, keyframes, dauer, start, { e, fill })   Web-Animation
     weiss(S, p, o)           weisse Flaeche ueber den ganzen Streifen
     marken(S, p, src, at, o) eine Reihe des Vereinszeichens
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

// Dieselben Bausteine wie auf der Wand, nur auf 192 Zeilen, und mit derselben
// Machart: nichts laeuft ein, alles schlaegt ein und zieht auf jedem Takt wieder
// an. Was erst spaeter kommen soll, ist am Element selbst unsichtbar, denn fill
// forwards fuellt nur nach vorne.

const TAKT = 460;
const HART = 'cubic-bezier(.16,.9,.28,1)';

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
function bild(S, css) {
  return S.add(Object.assign({ left: '0', top: '0', width: S.len + 'px', height: '192px', opacity: '0' }, css || {}));
}

function schnitt(el, von, bis) {
  // Ein Schnitt auf null hat kein Vorher: sonst ist das erste Einzelbild leer.
  if (von <= 0) el.style.opacity = '1';
  else A(el, [{ opacity: 0 }, { opacity: 1 }], 1, von, { fill: 'forwards', e: 'linear' });
  if (bis != null) A(el, [{ opacity: 1 }, { opacity: 0 }], 1, bis, { fill: 'forwards', e: 'linear' });
  return el;
}

function blitz(S, parent, at, staerke) {
  const el = div(parent, { left: '0', top: '0', width: S.len + 'px', height: '192px',
    background: '#FFFFFF', opacity: '0' });
  A(el, [{ opacity: staerke == null ? .62 : staerke }, { opacity: 0 }], 90, at, { e: 'linear', fill: 'none' });
  return el;
}

// Auftauchen: von klein auf Mass, mit einem Schuss darueber hinaus. Die Kette
// und die Zeichenreihe sind ueber translateY zentriert, darum traegt jedes
// Keyframe diese Verschiebung mit; ein blosses scale() wuerde sie loeschen.
function auf(el, at, o) {
  o = o || {};
  const t = o.mit == null ? 'translateY(-50%) ' : o.mit;
  A(el, [{ opacity: 0 }, { opacity: 1 }], o.blende == null ? 260 : o.blende, at, { e: 'linear', fill: 'both' });
  // Die Beschleunigung sitzt an jedem Punkt einzeln und nicht ueber der ganzen
  // Bewegung: eine Beschleunigung ueber alles verschiebt die Zwischenpunkte, und
  // dann ist das Wachsen nach zwei Einzelbildern vorbei statt nach zehn.
  return A(el, [
    { transform: t + 'scale(' + (o.von || .58) + ')', easing: 'cubic-bezier(.24,.58,.34,1)' },
    { transform: t + 'scale(' + (o.ueber || 1.05) + ')', offset: .7, easing: 'cubic-bezier(.4,0,.5,1)' },
    { transform: t + 'scale(1)' },
  ], o.dur || 460, at, { e: 'linear', fill: 'both' });
}

function sog(el, von, bis, o) {
  o = o || {};
  const t = (o && o.mit) == null ? 'translateY(-50%) ' : o.mit;
  return A(el, [{ transform: t + 'scale(1)' }, { transform: t + 'scale(' + (o.bis || 1.08) + ')' }],
    bis - von, von, { e: 'linear', fill: 'both' });
}

function puls(el, von, bis, o) {
  o = o || {};
  const takt = o.takt || TAKT, hub = o.hub || 1.07;
  const m = o.mit == null ? 'translateY(-50%) ' : o.mit;
  for (let t = von; t < bis; t += takt)
    A(el, [{ transform: m + 'scale(' + hub + ')' }, { transform: m + 'scale(1)' }],
      o.dur || 190, t, { e: HART, fill: 'none' });
  return el;
}

// Das Wort als Kette ueber den ganzen Streifen. Ein einzelnes Wort waere auf
// viereinhalbtausend Pixeln Laenge verloren.
function kette(S, parent, text, o) {
  o = o || {};
  const size = o.size || 118;
  const schrift = {
    whiteSpace: 'nowrap', fontFamily: 'var(--font)', fontWeight: 800,
    fontSize: size + 'px', lineHeight: 1, letterSpacing: '-.03em', color: o.farbe || STR.beige,
  };
  const trenner = o.trenner == null ? '&nbsp;&nbsp;&#8226;&nbsp;&nbsp;' : o.trenner;
  const probe = div(parent, Object.assign({ visibility: 'hidden', left: '0', top: '0' }, schrift), text + trenner);
  const kachel = probe.scrollWidth;
  probe.remove();
  const el = div(parent, Object.assign({ left: '0', top: '50%', transform: 'translateY(-50%)' }, schrift),
    (text + trenner).repeat(Math.ceil(S.len / kachel) + 2));
  el.kachel = kachel;
  return el;
}

// Eine Reihe des Vereinszeichens ueber den Streifen, auf weissem Grund.
function marken(S, parent, src, o) {
  if (!src) return null;
  o = o || {};
  const hoch = o.hoch || 164, luft = o.luft || 230, schritt = hoch + luft;
  const reihe = div(parent, { left: '0', top: '50%', width: S.len + 'px', height: hoch + 'px',
    transform: 'translateY(-50%)' });
  for (let x = luft / 2; x < S.len; x += schritt)
    div(reihe, { left: x + 'px', top: '0' },
      '<img src="' + src + '" style="position:relative;display:block;height:' + hoch + 'px;width:auto">');
  return reihe;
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
