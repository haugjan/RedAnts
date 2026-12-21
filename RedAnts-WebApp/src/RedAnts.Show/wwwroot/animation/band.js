/* ==========================================================================
   Start einer Banden-Animation
   --------------------------------------------------------------------------
   Eine Bandenvorlage (tor-bande.html, …) ruft am Ende

     band({ word: 'Tooor!', fn: (S, job) => { … } })

   S ist der lange Streifen eines Segments: 192 hoch, S.len lang. fn wird für
   jedes Segment einmal aufgerufen und zeichnet jedes Mal dasselbe. Die Halle
   setzt die Segmente nebeneinander wieder zum langen Streifen zusammen, und
   eine Bewegung über S.len läuft deshalb über die ganze Hallenbreite.

   Die Masse kommen vom Agenten als bw (Breite eines Segments), bh (Höhe) und
   bn (Anzahl). Ohne Angabe gilt Stratos.

   Bausteine, Zeiten in Millisekunden ab Start:
     S.len                    Länge des gedachten Streifens
     S.add(css, html, cls)    neues Kästchen im Streifen
     S.run(text, css)         das laufende Wort als Kette mit Rauten dazwischen
     A(el, keyframes, dauer, start, { e, fill })   Web-Animation
     STR                      Farben: bord, red, sand, paper, cream

   Der Vertrag mit dem Agenten ist derselbe wie bei den Wandanimationen: die
   Seite setzt am Schluss window.clip = { ready: true, duration: <ms> } und
   bewegt alles über die Web-Animations-API, denn der Agent hält die Zeit an
   und spult jedes Einzelbild einzeln vor.
   ========================================================================== */

const STR = { field: '#4E0609', bord: '#7A0B0F', red: '#D7262F', sand: '#E6DAB0', cream: '#E8DEBB', paper: '#ECEAE5' };
const EO = 'cubic-bezier(.16,.84,.24,1)';
const CALM = 'cubic-bezier(.35,0,.25,1)';

function A(el, kf, d, t, o = {}) {
  return el ? el.animate(kf, { duration: d, delay: t, easing: o.e || EO, fill: o.fill || 'both' }) : null;
}

function band(def) {
  go(def).catch(e => { window.clip = { ready: false, error: String(e && e.stack || e) }; });
}

async function go(def) {
  const params = new URLSearchParams(location.search);
  const id = params.get('job') || window.__job || '';
  const job = await (await fetch('job/' + encodeURIComponent(id), { cache: 'no-store' })).json().catch(() => ({}));

  const bw = Number(params.get('bw') || 2304);
  const bh = Number(params.get('bh') || 192);
  const bn = Number(params.get('bn') || 4);
  // Der gedachte Streifen ist immer 192 hoch; der Massstab bringt ihn auf die Bande.
  const unit = bh / 192;
  const len = Math.round(bw * bn / unit);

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
    strip.style.transform = `scale(${unit}) translateX(${-i * bw / unit}px)`;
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
