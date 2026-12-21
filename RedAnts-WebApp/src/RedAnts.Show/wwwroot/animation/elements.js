/* ==========================================================================
   Deklarative Animationen
   --------------------------------------------------------------------------
   Der Clip beschreibt im <body>, vor den drei <script>-Tags, welche Elemente
   er zeigt und wie jedes hereinkommt:

     <animation side="home">
       <wave></wave>
       <banner anim="fade" at="1070" dur="120">Tooor!</banner>
       <number anim="zoom" at="950"></number>
       <photo anim="rise" at="1050"></photo>
       <name anim="slide" at="1390"></name>
       <sponsors anim="slide" at="1550"></sponsors>

       <confetti at="990"></confetti>
       <jubel at="2420"></jubel>
     </animation>

   Was dasteht, wird gezeigt; was fehlt, kommt gar nicht erst ins Bild. Wo ein
   Element sitzt und wie es aussieht, bestimmt weiterhin animation.css. Ein
   Element ohne anim überlässt seine Bewegung dem <reveal>, eines mit anim
   bewegt sich selbst.

   Elemente Heim:  banner (Banderole mit Titel), photo, name, number, sponsors
   Elemente Gast:  banner, photo, name, number, club (Logo und Vereinsname),
                   sub (Strich und Untertitel), powerplay
   Eigenschaften:  anim  fade, zoom, punch, rise, slide, wipe, type, none
                   at    Millisekunden ab Start
                   dur   Dauer in Millisekunden (sonst das Übliche der Bewegung)
                   from  Richtung für slide und wipe: left, right, top, bottom
                   step  Abstand der Buchstaben bei type
   <banner>        der Titel steht als Text im Tag, sub="…" ist der Untertitel
                   (ohne Angabe das Strafmass aus dem Job)
   <animation>     side (Standard "home"), cls, variant, still
   Effekte, die nicht zu einem einzelnen Element gehören. Ihre Zeiten sind,
   wie überall hier, Millisekunden ab Start des Clips:
   <wave>          die rote Welle, die den Titel ins Bild trägt; double und
                   stomp sind die beiden Spielarten aus dem Katalog
   <stripes>       drei Fahnenstreifen fahren durchs Bild, at = wann,
                   times = wie oft, every = Abstand
   <confetti>      at = wann es zu regnen beginnt, seed = andere Schnipsel.
                   Mehrere <confetti> hintereinander geben mehrere Schübe.
   <push>          die Kamera setzt sich langsam auf das volle Bild: at, dur,
                   from (Anfangsmass, Standard 1.035). Das ist es, was einem Clip
                   Dauer gibt, ohne das stehende Endbild anzuschneiden.
   <pulse>         roter Schub von unten wie der Lärm in der Halle: at,
                   times = wie viele Schläge, every = Abstand
   <jubel>         at = ab wann die Spielerin mitwackelt, repeat = wiederkehrend,
                   times = wie oft, every = Abstand
   <reveal>        as = Name eines Bausteins aus engine.js (tafel, calmHome,
                   six_home, …), eines Katalog-Eintrags "V.xyz" oder einer
                   Funktion, die der Clip selbst in einem eigenen <script>
                   definiert. Der Fluchtweg für ein echtes Einzelstück wie die
                   einstürzende Mauer bei der Strafe. Ein Element mit eigenem
                   anim animiert der Baustein nicht mehr mit.
                   arg = JSON-Wert als zweites Argument.

   Texte dürfen {{ ein Ausdruck mit job }} sein, siehe strafe-heim.html.
   ========================================================================== */
(function () {
  const root = document.querySelector('animation');
  if (!root) return;

  const side = root.getAttribute('side') || 'home';

  // Tag -> das Stück der Bühne, das es animiert. sponsors sind mehrere Kacheln.
  const PICK = {
    home: {
      banner: E => E.band,
      photo: E => E.panel,
      name: E => E.namebox,
      number: E => E.num,
      sponsors: E => E.sps,
    },
    away: {
      banner: E => E.head,
      photo: E => E.apanel,
      name: E => [E.first, E.last],
      number: E => E.numrow,
      club: E => [E.tlogo, E.tname],
      sub: E => [E.rule, E.sub],
      powerplay: E => E.pp,
    },
  }[side];

  // Das Foto besteht aus Hintergrund und Bild, die zusammen hereinkommen.
  const EXTRA = { home: { photo: E => E.pwrap }, away: { photo: E => E.awrap } }[side] || {};

  const FROM = { home: { name: 'left', sponsors: 'right', banner: 'left', photo: 'bottom', number: 'right' }, away: {} }[side] || {};

  function expr(value) {
    if (value == null) return value;
    const m = /^\{\{([\s\S]*)\}\}$/.exec(value.trim());
    if (!m) return value;
    return job => new Function('job', `return (${m[1]});`)(job);
  }

  function resolve(name) {
    if (!name) return null;
    if (name.startsWith('V.')) return V[name.slice(2)];
    return window[name];
  }

  // Die Zielwerte kommen aus animation.css, damit die Nummer bei ihren 14 % landet
  // und nicht bei voller Deckung.
  const opacityOf = el => parseFloat(getComputedStyle(el).opacity) || 1;
  const keep = el => {
    const t = getComputedStyle(el).transform;
    return t && t !== 'none' ? ' ' + t : '';
  };
  const OFF = { left: 'translateX(-125%)', right: 'translateX(125%)', top: 'translateY(-125%)', bottom: 'translateY(105%)' };
  const OVER = { left: 'translateX(10px)', right: 'translateX(-10px)', top: 'translateY(6px)', bottom: 'translateY(-16px)' };
  const CUT = { left: 'inset(0 100% 0 0)', right: 'inset(0 0 0 100%)', top: 'inset(0 0 100% 0)', bottom: 'inset(100% 0 0 0)' };

  const MOVES = {
    none: () => {},
    fade: (el, o) => A(el, [{ opacity: 0 }, { opacity: opacityOf(el) }], o.dur || 900, o.at, { e: 'ease-out' }),
    zoom: (el, o) => A(el, [{ opacity: 0, transform: `scale(1.18)${keep(el)}` }, { opacity: opacityOf(el), transform: `none${keep(el)}` }],
      o.dur || 2400, o.at, { e: 'cubic-bezier(.2,.7,.2,1)' }),
    punch: (el, o) => A(el, [{ opacity: 0, transform: `scale(2.6)${keep(el)}` },
      { opacity: opacityOf(el), transform: `scale(.92)${keep(el)}`, offset: .6 },
      { opacity: opacityOf(el), transform: `none${keep(el)}` }], o.dur || 460, o.at),
    rise: (el, o) => MOVES.slide(el, { ...o, dur: o.dur || 620, from: 'bottom' }),
    slide: (el, o) => {
      const k = keep(el), d = o.from || 'left';
      return A(el, [{ transform: OFF[d] + k }, { transform: OVER[d] + k, offset: .75 }, { transform: 'none' + k }], o.dur || 560, o.at);
    },
    wipe: (el, o) => A(el, [{ clipPath: CUT[o.from || 'left'] }, { clipPath: 'inset(0 0 0 0)' }], o.dur || 800, o.at, { e: CALM }),
    // Buchstabe für Buchstabe, wie die Tafel beim Gast-Bild
    type: (el, o) => {
      const letters = o.E.letters.length ? o.E.letters : [el];
      letters.forEach((l, i) => A(l, [{ opacity: 0 }, { opacity: 1 }], o.dur || 160, o.at + i * (o.step || 110), { e: 'linear' }));
    },
  };

  // Alle Kinder einmal durchgehen: Elemente auf der einen Seite, Effekte auf der anderen.
  // Konfetti und Streifen dürfen mehrmals dastehen, jedes mit seiner eigenen Zeit.
  const EFFECTS = ['reveal', 'confetti', 'jubel', 'wave', 'stripes', 'push', 'pulse'];
  const MANY = ['confetti', 'stripes'];
  const listed = [];
  const effects = {};
  let bannerEl = null;
  for (const child of root.children) {
    const tag = child.tagName.toLowerCase();
    if (EFFECTS.includes(tag)) {
      if (MANY.includes(tag)) (effects[tag] ||= []).push(child);
      else effects[tag] = child;
      continue;
    }
    if (!PICK[tag]) { console.error('Kein Element namens', tag, 'auf der Seite', side); continue; }
    if (tag === 'banner') bannerEl = child;
    listed.push({ tag, el: child });
  }

  const parts = new Set(listed.map(x => x.tag));
  const skip = {};
  for (const x of listed) if (x.el.hasAttribute('anim')) skip[x.tag] = true;

  const variant = root.getAttribute('variant');
  const base = variant ? (VARS[variant] || {}) : {};
  const cls = [base.cls, root.getAttribute('cls')].filter(Boolean).join(' ').trim();
  const bannerText = bannerEl && bannerEl.textContent.trim();
  const head = bannerText ? expr(bannerText) : base.head;
  const sub = bannerEl && bannerEl.hasAttribute('sub') ? expr(bannerEl.getAttribute('sub')) : undefined;

  function enter(E) {
    for (const { tag, el } of listed) {
      const name = el.getAttribute('anim');
      if (!name) continue;
      const move = MOVES[name];
      if (!move) { console.error('Keine Bewegung namens', name); continue; }
      const o = {
        at: Number(el.getAttribute('at') || 0),
        dur: el.hasAttribute('dur') ? Number(el.getAttribute('dur')) : 0,
        step: el.hasAttribute('step') ? Number(el.getAttribute('step')) : 0,
        from: el.getAttribute('from') || FROM[tag],
        E,
      };
      const targets = [PICK[tag](E), EXTRA[tag] && EXTRA[tag](E)].flat().filter(Boolean);
      // Mehrere Sponsorenkacheln kommen nacheinander, alles andere gleichzeitig.
      targets.forEach((target, i) => move(target, tag === 'sponsors' ? { ...o, at: o.at + i * 110 } : o));
    }
  }

  const ms = (el, name) => Number(el.getAttribute(name) || 0);
  const count = (el, name, fallback) => el.hasAttribute(name) ? Number(el.getAttribute(name)) : fallback;

  function fn(E) {
    let S = 0;
    // Die Annäherung zuerst: eine spätere Bewegung auf derselben Eigenschaft gewinnt,
    // und die Rucke der Welle sollen über ihr liegen, nicht unter ihr.
    if (effects.push) push(E, ms(effects.push, 'at'), count(effects.push, 'dur', 6000), count(effects.push, 'from', 1.035));
    if (effects.wave) S = wave(E, { skip, double: effects.wave.hasAttribute('double'), stomp: effects.wave.hasAttribute('stomp') });
    if (effects.reveal) {
      const node = effects.reveal;
      const target = resolve(node.getAttribute('as'));
      if (!target) console.error('Kein Baustein namens', node.getAttribute('as'));
      else {
        const arg = node.getAttribute('arg');
        const out = arg != null ? target(E, JSON.parse(arg), skip)
          : Object.keys(skip).length ? target(E, { skip })
            : target(E);
        if (typeof out === 'number') S = out;
      }
    }
    enter(E);
    for (const node of effects.stripes || []) stripes(E, ms(node, 'at'), count(node, 'times', 1), count(node, 'every', 1500));
    (effects.confetti || []).forEach((node, i) => confetti(E, ms(node, 'at'), CONFETTI, count(node, 'seed', 17 + i * 24)));
    if (effects.pulse) pulse(E, ms(effects.pulse, 'at'), count(effects.pulse, 'times', 3), count(effects.pulse, 'every', 1200));
    if (effects.jubel) return {
      j: ms(effects.jubel, 'at'),
      rep: effects.jubel.hasAttribute('repeat'),
      times: count(effects.jubel, 'times', 0),
      every: count(effects.jubel, 'every', 0),
    };
    return S;
  }

  animation({
    side,
    cls,
    head,
    sub,
    still: root.hasAttribute('still'),
    parts,
    fn,
  });
})();
