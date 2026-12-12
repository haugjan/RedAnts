/* ==========================================================================
   Deklarative Animationen
   --------------------------------------------------------------------------
   Ersetzt den Aufruf animation({ side, cls, head, fn }) durch Markup im
   <body>, vor den drei <script>-Tags (engine.js, runtime.js, elements.js):

     <animation side="home" head="Tooor!">
       <reveal as="wave"></reveal>
       <confetti at="-80"></confetti>
       <jubel after="1350"></jubel>
     </animation>

   <animation>  side (Standard "home"), head, sub, cls, variant, still
                (blosses Vorhandensein der Eigenschaft genügt, kein Wert nötig)
   <reveal>     as = Name einer Funktion, die mit (E) aufgerufen wird: ein
                Baustein aus engine.js (wave, tafel, calmHome, six_home, …),
                ein Katalog-Eintrag "V.xyz", oder eine Funktion, die der Clip
                selbst in einem eigenen <script> danach definiert (das ist
                der Fluchtweg für ein echtes Einzelstück wie eine einstürzende
                Mauer). arg = JSON-Wert als zweites Argument (sechs_home
                braucht z. B. arg="0").
   <confetti>   at = Millisekunden relativ zu dem, was <reveal> zurückgibt
                (die Zeit, ab der Foto/Name/Nummer stehen)
   <jubel>      after = Millisekunden relativ dazu, repeat = wiederkehrend

   head/sub dürfen auch {{ ein Ausdruck mit job }} sein, für den einen Fall,
   wo der Text vom Strafmass abhängt (siehe strafe-heim.html).

   Bestehende Clips mit eigenem animation({ …, fn: E => { … } }) statt dieses
   Markups laufen unverändert weiter, elements.js mischt sich nur ein, wenn
   es ein <animation>-Element im Dokument findet.
   ========================================================================== */
(function () {
  const root = document.querySelector('animation');
  if (!root) return;

  function expr(value) {
    if (value == null) return value;
    const m = /^\{\{([\s\S]*)\}\}$/.exec(value.trim());
    if (!m) return value;
    const body = m[1];
    return job => new Function('job', `return (${body});`)(job);
  }

  function resolve(name) {
    if (!name) return null;
    if (name.startsWith('V.')) return V[name.slice(2)];
    return window[name];
  }

  const variant = root.getAttribute('variant');
  const base = variant ? (VARS[variant] || {}) : {};
  const explicitCls = root.getAttribute('cls');
  const cls = [base.cls, explicitCls].filter(Boolean).join(' ').trim();
  const head = root.hasAttribute('head') ? expr(root.getAttribute('head')) : base.head;
  const sub = root.hasAttribute('sub') ? expr(root.getAttribute('sub')) : undefined;

  const revealEl = root.querySelector('reveal');
  const confettiEl = root.querySelector('confetti');
  const jubelEl = root.querySelector('jubel');

  function fn(E) {
    if (!revealEl) return undefined;
    const target = resolve(revealEl.getAttribute('as'));
    if (!target) { console.error('Kein Baustein namens', revealEl.getAttribute('as')); return undefined; }
    const arg = revealEl.getAttribute('arg');
    const S = arg != null ? target(E, JSON.parse(arg)) : target(E);
    const base = typeof S === 'number' ? S : 0;
    if (confettiEl) confetti(E, base + Number(confettiEl.getAttribute('at') || 0), CONFETTI);
    if (jubelEl) return { j: base + Number(jubelEl.getAttribute('after') || 0), rep: jubelEl.hasAttribute('repeat') };
    return S;
  }

  animation({
    side: root.getAttribute('side') || 'home',
    cls,
    head,
    sub,
    still: root.hasAttribute('still'),
    fn,
  });
})();
