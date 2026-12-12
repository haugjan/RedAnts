/* ==========================================================================
   Start einer Animation und die Bausteine, die jede Animationsdatei nutzt
   --------------------------------------------------------------------------
   Eine Animationsdatei (tor.html, strafe-heim.html, …) ruft am Ende

     animation({ side, cls, head, sub, still, parts, fn })

   mit diesen Feldern:
     side   'home' für die Red Ants, 'away' für die Gegnerinnen
     cls    zusätzliche Klassen der Bühne, siehe animation.css:
            pen (Strafe), flat (gerade Banderole), bp (Best Player),
            bigsave, ppon / ppbig (Powerplay-Banderole), bpg
     head   Titel in der Banderole, Text oder Funktion(job) => Text
     sub    Untertitel, Text oder Funktion(job); ohne Angabe das Strafmass
     still  true: Standbild statt Ablauf (Starting Six, Kader)
     parts  Set der Elemente, die ins Bild kommen (banner, photo, name,
            number, sponsors, club, sub, powerplay); ohne Angabe alle
     fn     der Ablauf: fn(E) baut die Effekte auf; gibt sie { j: ms }
            zurück, beginnt ab ms der Jubel (Spielerin wackelt mit)

   job ist das, was das Board liefert: clip, penalty ('2', '22', '10',
   'match'), first, last, number, photo, sponsors, club, logo.

   E sind die Elemente der Bühne: E.fx (Effekt-Ebene über allem),
   E.fxb (hinter dem Gast-Panel), E.cam, E.band, E.head, E.pp, E.pwrap …

   Bausteine aus engine.js, Zeiten in Millisekunden ab Start:
     wave(E)                     Welle mit Titel, danach steht die Spielerin;
                                 gibt den Zeitpunkt S zurück, ab dem sie steht
     confetti(E, t, farben)      Konfetti ab t
     tafel(E)                    Gast: graue Tafel, Name und Nummer Buchstabe
                                 für Buchstabe; gibt die Endzeit zurück
     kick(E, t, stärke)          kurzer Kameraruck bei t (stärke 0 bis 1)
     str_home(E, t)              Heim-Strafe: Banderole und Spielerin ab t
     str_pp(E, t)                Powerplay-Banderole des Gasts ab t
     six_home(E, t)              Standbild Heim für Starting Six und Kader
     V.sn1(E), V.bg13(E), V.bp4(E), V.bp7(E)
                                 fertige Varianten aus dem Katalog in engine.js
     div(parent, css, html, klasse)   neues Kästchen, css als Objekt
     txt(parent, text, css)           neuer Text
     A(el, keyframes, dauer, start, { e: easing, fill })   Web-Animation
     rng(seed)                   Zufallszahlen, die bei jedem Rendern gleich
                                 ausfallen (wichtig, sonst flackert der Clip)
     STR                         Farben: bord, red, sand, paper, ink, g1, g2, g3

   Der Vertrag mit dem Board, den animation() erfüllt: die Seite setzt am Ende

     window.clip = { ready: true, duration: <Millisekunden> }

   und führt jede Bewegung über die Web-Animations-API oder CSS-Animationen,
   denn das Board hält sie an und spult jedes Einzelbild einzeln vor. Wer das
   selbst erfüllt, braucht diese Datei nicht: eine eigenständige HTML-Datei,
   die Stil, Schrift und Ablauf mitbringt, geht genauso. Ohne Spielerinnen-
   Bezug gehört sie zu den LED-Medien statt zu den Animationen.
   ========================================================================== */

const PENALTIES = { '2': '2 Minuten', '22': '2+2 Minuten', '10': '10 Minuten', 'match': 'Matchstrafe' };
const CONFETTI = ['#D7262F', '#7A0B0F', '#E6DAB0', '#ffffff', '#D7262F'];

// Verkleinert die Schrift eines Texts, bis er in sein Kästchen passt.
function fitTxt(el, max, min = 40) {
  let s = max; el.style.fontSize = s + 'px';
  while (el.scrollWidth > el.clientWidth + 1 && s > min) { s -= 2; el.style.fontSize = s + 'px'; }
}

function animation(def) {
  start(def).catch(e => { window.clip = { ready: false, error: String(e && e.stack || e) }; });
}

// Lädt den Job, baut die Bühne, startet den Ablauf und meldet dem Board,
// wie lange der Clip dauert. Der Agent hält die Animationen angehalten und
// schiebt sie Bild für Bild weiter; nur die Vorschau im Backoffice lässt sie laufen.
async function start(def) {
  const params = new URLSearchParams(location.search);
  // window.__job/__preview let a page embedded via <iframe srcdoc> (the live editor preview,
  // which has no URL of its own) pass the same two values the query string normally carries.
  const id = params.get('job') || window.__job || '';
  const job = await (await fetch('job/' + encodeURIComponent(id), { cache: 'no-store' })).json();
  const text = value => typeof value === 'function' ? value(job) : value;
  const v = {
    k: 'clip', side: def.side || 'home', cls: def.cls || '', head: text(def.head) || '',
    sub: def.sub === undefined ? PENALTIES[job.penalty] || '' : text(def.sub) || '', fn: def.fn,
  };
  V.clip = def.fn; VARS.clip = v;
  TEAM.name = job.club || ''; TEAM.logo = job.logo || '';
  const player = { id: 'clip', first: job.first || '', last: job.last || '', num: job.number || '', photo: job.photo || '', sponsors: job.sponsors || [] };
  HOME.length = 0; HOME.push(player); TEAM.players = [player];
  const box = document.createElement('div'); box.id = 'solo';
  const has = def.parts ? (n => def.parts.has(n)) : ALL_PARTS;
  box.innerHTML = `<div class="stage">${v.side === 'home' ? stageHome(has) : stageAway(has)}</div>`;
  document.body.appendChild(box); document.body.classList.add('solo');
  const preview = params.has('preview') || window.__preview === true;
  if (preview) {
    // A freshly inserted iframe (the live editor preview) can report innerWidth 0 for its first
    // frame or two, before the browser has laid it out; scaling by that would hide everything.
    const fit = () => {
      if (!innerWidth) { requestAnimationFrame(fit); return; }
      box.style.transformOrigin = '0 0';
      box.style.transform = `scale(${innerWidth / 1024})`;
    };
    fit(); addEventListener('resize', fit);
  }
  const st = box.querySelector('.stage');
  await document.fonts.ready;
  await build(st, v, player);
  await Promise.all([...document.images].map(i => i.complete ? 0 : new Promise(r => i.onload = i.onerror = r)));
  play(st, 'clip', 0);
  if (def.still) document.getAnimations().forEach(a => a.effect.updateTiming({ delay: 0, endDelay: 0, duration: 0, iterations: 1, fill: 'forwards' }));
  const end = Math.max(0, ...document.getAnimations().map(a => a.effect.getComputedTiming().endTime || 0));
  if (preview) document.getAnimations().forEach(a => a.play());
  window.clip = { ready: true, duration: end };
}
