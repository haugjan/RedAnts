const SPRUCH = 'Mauer steht!';
const PENALTIES = { '2': '2 Minuten', '22': '2+2 Minuten', '10': '10 Minuten', 'match': 'Matchstrafe' };
const CONFETTI = ['#D7262F', '#7A0B0F', '#E6DAB0', '#ffffff', '#D7262F'];

function fitTxt(el, max, min = 40) {
  let s = max; el.style.fontSize = s + 'px';
  while (el.scrollWidth > el.clientWidth + 1 && s > min) { s -= 2; el.style.fontSize = s + 'px'; }
}

function wallHome(E) {
  const wall = div(E.fx, { left: '-40px', right: '-40px', top: '200px', height: '376px' }); const r = rng(4);
  for (let row = 0; row < 6; row++) for (let i = 0; i < 10; i++) {
    const b = div(wall, { left: (i * 124 - (row % 2 ? 62 : 0)) + 'px', top: (270 - row * 50) + 'px', width: '118px', height: '44px', borderRadius: '4px', background: (row * 3 + i) % 7 === 2 ? STR.red : STR.bord });
    A(b, [{ transform: 'translateY(-420px)', opacity: 0 }, { transform: 'translateY(6px)', opacity: 1, offset: .8 }, { transform: 'none', opacity: 1 }], 320, row * 170 + r() * 90);
  }
  const box = { left: '60px', right: '60px', textAlign: 'center', padding: '0 .1em' };
  const t = txt(wall, 'Boxplay', Object.assign({ top: '30px', fontSize: '120px', color: '#fff' }, box));
  const t2 = txt(wall, SPRUCH, Object.assign({ top: '166px', fontSize: '60px', color: STR.sand }, box)); fitTxt(t2, 60);
  A(t, [{ opacity: 0, transform: 'scale(1.3)' }, { opacity: 1, transform: 'none' }], 300, 1150);
  A(t2, [{ opacity: 0 }, { opacity: 1 }], 300, 1350, { e: 'linear' });
  kick(E, 1180, .5);
  A(wall, [{ transform: 'none' }, { transform: 'translateY(440px)' }], 480, 2350, { e: 'cubic-bezier(.6,0,.9,.5)', fill: 'forwards' });
  str_home(E, 2500, {});
}

function powerplayGast(E) {
  const T = tafel(E);
  const box = div(E.fx, { left: '560px', top: '26px', width: '440px', height: '110px' });
  txt(box, 'Powerplay lädt …', { left: '0', top: '0', fontSize: '32px', fontStyle: 'normal', fontWeight: 600, textTransform: 'none', color: STR.g2 });
  const bar = div(box, { left: '0', top: '46px', width: '432px', height: '54px', border: `4px solid ${STR.g1}`, borderRadius: '8px' });
  for (let i = 0; i < 5; i++) {
    const s = div(bar, { left: (5 + i * 84) + 'px', top: '5px', width: '76px', height: '36px', borderRadius: '4px', background: STR.bord });
    s.style.opacity = 0;
    A(s, [{ opacity: 1 }, { opacity: 1 }], 1, T + 400 + i * 260, { fill: 'forwards', e: 'linear' });
  }
  A(box, [{ opacity: 0 }, { opacity: 1, offset: .12 }, { opacity: 1, offset: .9 }, { opacity: 0 }], 1900, T + 100, { e: 'linear' });
  str_pp(E, T + 1850);
}

function bestPlayerHome(E) {
  const w0 = wave; let S = null; wave = (...a) => S != null ? S : (S = w0(...a));
  try { V.bp7(E); return V.bp4(E); } finally { wave = w0; }
}

/* Eigentor des Gegners: kein Bild einer Spielerin, sondern ganzflächig «Eigentor!» in Bordeaux mit Konfetti */
function ownGoal(E) {
  const wall = div(E.fx, { inset: '0', background: STR.bord });
  const t = txt(wall, 'Eigentor!', { left: '0', right: '0', top: '170px', textAlign: 'center', fontSize: '170px', color: '#fff', transform: 'rotate(-4deg)' });
  A(wall, [{ clipPath: 'inset(0 100% 0 0)' }, { clipPath: 'inset(0 0% 0 0)' }], 320, 0, { e: 'cubic-bezier(.7,0,.3,1)', fill: 'forwards' });
  A(t, [{ opacity: 0, transform: 'rotate(-4deg) scale(1.4)' }, { opacity: 1, transform: 'rotate(-4deg)' }], 320, 220, { fill: 'forwards' });
  kick(E, 260, .5);
  confetti(E, 380, CONFETTI);
}

/* «Make Some Noise» zur Einlaufmusik (N1 «Bass-Beben»): Bordeaux flutet das Bild, die Schrift knallt rein,
   dann bebt alles auf jeden Bass-Schlag (rund 125 BPM) und «NOISE!» pumpt mit. */
const NOISE_BEAT = 480;
function noiseShake(e, t, amp, dur, seed) {
  const r = rng(seed + Math.round(t)), kf = [], n = 9;
  for (let i = 0; i <= n; i++) {
    const a = amp * (1 - i / n);
    kf.push({ transform: i === n ? 'none' : `translate(${((r() * 2 - 1) * a).toFixed(1)}px,${((r() * 2 - 1) * a).toFixed(1)}px) rotate(${((r() * 2 - 1) * a * .08).toFixed(2)}deg)` });
  }
  A(e, kf, dur, t, { e: 'linear', fill: 'none' });
}
function noiseSlam(e, t, from) {
  A(e, [{ opacity: 0, transform: `scale(${from})` }, { opacity: 1, transform: 'scale(.94)', offset: .7 }, { opacity: 1, transform: 'scale(1)' }], 260, t, { e: 'cubic-bezier(.5,0,.75,0)' });
}
function makeSomeNoise(E) {
  const wrap = div(E.fx, { inset: '0' });
  const bg = div(wrap, { inset: '-30px', background: STR.bord });
  A(bg, [{ clipPath: 'inset(0 0 100% 0)' }, { clipPath: 'inset(0 0 0% 0)' }], 260, 0, { e: 'cubic-bezier(.7,0,.3,1)' });
  const a = txt(wrap, 'Make some', { left: '0', right: '0', top: '120px', textAlign: 'center', fontSize: '120px', lineHeight: .92, letterSpacing: '-.02em' });
  const b = txt(wrap, 'Noise!', { left: '0', right: '0', top: '250px', textAlign: 'center', fontSize: '210px', lineHeight: .92, letterSpacing: '-.02em', color: STR.sand });
  noiseSlam(a, 200, 2.2); noiseSlam(b, 420, 2.6);
  noiseShake(wrap, 420, 22, 420, 0);
  const t0 = 900;
  for (let i = 0; i < 9; i++) {
    noiseShake(wrap, t0 + i * NOISE_BEAT, i % 2 ? 7 : 14, 300, i + 1);
    A(b, [{ transform: 'scale(1.1)' }, { transform: 'scale(1)' }], NOISE_BEAT * .8, t0 + i * NOISE_BEAT, { e: 'cubic-bezier(.2,.8,.3,1)', fill: 'none' });
  }
}

function rain(E) {
  const r = rng(7);
  for (let i = 0; i < 260; i++) {
    const h = 50 + r() * 80, x = r() * 1024, dur = 420 + r() * 260, t = 200 + 3000 * Math.pow(r(), 1.5);
    const d = div(E.fx, { left: x + 'px', top: '0', height: h + 'px', opacity: .55 + r() * .45 }, null, 'drop');
    A(d, [{ transform: `translateY(${-h - 20}px)` }, { transform: `translateY(${576 + 20}px)` }], dur, t, { e: 'linear' });
  }
}

const CLIPS = {
  tor: { side: 'home', cls: '', head: 'Tooor!', fn: E => { const S = wave(E); confetti(E, S - 80, CONFETTI); return { j: S + 1350 }; } },
  assist: { side: 'home', cls: '', head: 'Assist', fn: E => { const S = wave(E); return { j: S + 1350 }; } },
  gegentor: { side: 'away', cls: '', head: 'Gegentor', fn: E => { tafel(E); rain(E); } },
  'strafe-heim': { side: 'home', cls: 'pen flat', head: 'Strafe', fn: wallHome },
  'strafe-gast': { side: 'away', cls: 'ppon ppbig', head: 'Strafe', fn: powerplayGast },
  'six-heim': { side: 'home', cls: VARS.ss10.cls, head: VARS.ss10.head, still: true, fn: E => six_home(E, 0) },
  'six-gast': { side: 'away', cls: VARS.sn1.cls, head: VARS.sn1.head, still: true, fn: E => V.sn1(E) },
  'kader-heim': { side: 'home', cls: VARS.ss10.cls, head: 'Kader', still: true, fn: E => six_home(E, 0) },
  'kader-gast': { side: 'away', cls: VARS.sn1.cls + ' nohead', head: VARS.sn1.head, still: true, fn: E => V.sn1(E) },
  'bp-heim': { side: 'home', cls: 'bp', head: 'Best Player', fn: bestPlayerHome },
  'bp-gast': { side: 'away', cls: VARS.bg13.cls, head: VARS.bg13.head, fn: E => V.bg13(E) },
  bigsave: { side: 'home', cls: 'bigsave', head: 'Big Save!', fn: E => { const S = wave(E); confetti(E, S - 80, CONFETTI); return { j: S + 1350 }; } },
  eigentor: { side: 'home', cls: '', head: 'Eigentor!', fn: ownGoal },
  noise: { side: 'home', cls: '', head: 'Make some noise!', fn: makeSomeNoise },
};

async function renderClip() {
  const params = new URLSearchParams(location.search);
  const id = params.get('job');
  const job = await (await fetch('job/' + encodeURIComponent(id), { cache: 'no-store' })).json();
  const clip = CLIPS[job.clip];
  const matchAtHome = job.clip === 'strafe-heim' && job.penalty === 'match';
  const v = { k: 'clip', side: clip.side, cls: clip.cls, head: matchAtHome ? PENALTIES.match : clip.head, sub: matchAtHome ? '' : PENALTIES[job.penalty] || '', fn: clip.fn };
  V.clip = clip.fn; VARS.clip = v;
  TEAM.name = job.club || ''; TEAM.logo = job.logo || '';
  const player = { id: 'clip', first: job.first || '', last: job.last || '', num: job.number || '', photo: job.photo || '', sponsors: job.sponsors || [] };
  HOME.length = 0; HOME.push(player); TEAM.players = [player];
  const box = document.createElement('div'); box.id = 'solo';
  box.innerHTML = `<div class="stage">${v.side === 'home' ? STAGE_HOME : STAGE_AWAY}</div>`;
  document.body.appendChild(box); document.body.classList.add('solo');
  const preview = params.has('preview');
  if (preview) {
    const fit = () => { box.style.transformOrigin = '0 0'; box.style.transform = `scale(${innerWidth / 1024})`; };
    fit(); addEventListener('resize', fit);
  }
  const st = box.querySelector('.stage');
  await document.fonts.ready;
  await build(st, v, player);
  await Promise.all([...document.images].map(i => i.complete ? 0 : new Promise(r => i.onload = i.onerror = r)));
  play(st, 'clip', 0);
  if (clip.still) document.getAnimations().forEach(a => a.effect.updateTiming({ delay: 0, endDelay: 0, duration: 0, iterations: 1, fill: 'forwards' }));
  const end = Math.max(0, ...document.getAnimations().map(a => a.effect.getComputedTiming().endTime || 0));
  if (preview) document.getAnimations().forEach(a => a.play());
  window.clip = { ready: true, duration: end };
}

renderClip().catch(e => { window.clip = { ready: false, error: String(e && e.stack || e) }; });
