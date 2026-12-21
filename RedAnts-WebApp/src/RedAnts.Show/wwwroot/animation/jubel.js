/* ==========================================================================
   Bausteine für den Torjubel
   --------------------------------------------------------------------------
   Aus den Vereinsvorlagen kommen die Farben, nicht die Machart. Was hier
   gebaut wird, folgt den Regeln einer Senderverpackung und nicht denen eines
   Effektpakets:

   RASTER      Alles sitzt auf einem Rand von 56 Pixeln und auf derselben
               Grundlinie. Nichts steht zufällig.
   HIERARCHIE  Nie nur ein Wort. Darüber eine Dachzeile, klein, versal und weit
               gesperrt, dazwischen ein Strich. Erst das macht aus einem Wort
               ein Bild.
   FLÄCHEN     Flach und hart begrenzt, über dem Verlauf. Keine Schlagschatten,
               keine vorgetäuschte Tiefe, kein Leuchten.
   MASKE       Schrift kommt hinter einer harten Kante hervor, sie wird nicht
               grossgezogen und nicht eingeblendet.
   EINE ACHSE  Was hereinkommt, kommt aus derselben Richtung.
   HALTEN      Vierhundert Millisekunden Bewegung, dann anderthalb Sekunden
               Ruhe. Dauerbewegung ist das Gegenteil von Ruhe im Bild.

   Es gilt eine Regel für alles hier: was erst später kommen soll, ist am
   Element selbst unsichtbar. fill forwards füllt nur nach vorne; vor dem Start
   zeigt ein Element seinen eigenen Stil.

   RAND, ZEILE          Mass des Rasters
   WISCH, EIN           die beiden Beschleunigungen
   szene(el, von, bis)  schaltet eine Szene hart ein und wieder aus
   flaeche(p, css)      eine Ebene über der ganzen Bühne, unsichtbar
   platte(p, o)         flache Fläche, wischt hart herein
   strich(p, o)         Regel, die aus einer Richtung aufzieht
   dachzeile(p, t, o)   versal, weit gesperrt, mit kette ueber die Breite
   schlagzeile(p, t, o) die grosse Zeile, linksbündig am Rand
   maske(el, at, o)     holt Schrift hinter einer harten Kante hervor
   achse(p, o)          das schräge Band, auf dem alles hereinkommt
   marke(p, src, at, dur, o)  das Vereinszeichen gross auf dem Grund
   ========================================================================== */

const RAND = 56;          // Rand der Bühne, auf den alles ausgerichtet ist
const ZEILE = 4;          // Dicke eines Strichs
const WISCH = 'cubic-bezier(.76,0,.24,1)';
const EIN = 'cubic-bezier(.16,.84,.24,1)';

const T_BEIGE = '#E3D8B2';
const T_TIEF = '#5A0709';

function flaeche(parent, css) {
  return div(parent, Object.assign({ inset: '0', overflow: 'hidden', opacity: '0' }, css || {}));
}

function szene(el, von, bis) {
  A(el, [{ opacity: 0 }, { opacity: 1 }], 1, von, { fill: 'forwards', e: 'linear' });
  if (bis != null) A(el, [{ opacity: 1 }, { opacity: 0 }], 1, bis, { fill: 'forwards', e: 'linear' });
  return el;
}

const SEITE = { links: 'inset(0 100% 0 0)', rechts: 'inset(0 0 0 100%)', oben: 'inset(0 0 100% 0)', unten: 'inset(100% 0 0 0)' };

// Eine flache Fläche, die hart hereinwischt. Kein Verlauf, keine Kante, kein
// Schatten: sie ist eine Fläche und soll auch wie eine aussehen.
function platte(parent, o) {
  o = o || {};
  const von = SEITE[o.von || 'links'];
  const el = div(parent, Object.assign({ background: o.farbe || T_TIEF, clipPath: von }, o.css || {}));
  A(el, [{ clipPath: von }, { clipPath: 'inset(0 0 0 0)' }], o.dur || 460, o.at || 0, { e: WISCH, fill: 'forwards' });
  if (o.bis != null)
    A(el, [{ clipPath: 'inset(0 0 0 0)' }, { clipPath: SEITE[o.raus || 'rechts'] }],
      o.dur || 460, o.bis, { e: WISCH, fill: 'forwards' });
  return el;
}

// Ein Strich, der aus einer Richtung aufzieht.
function strich(parent, o) {
  o = o || {};
  const el = div(parent, Object.assign({
    height: (o.dick || ZEILE) + 'px', background: o.farbe || T_BEIGE,
    transformOrigin: o.von === 'rechts' ? '100% 50%' : '0 50%', transform: 'scaleX(0)',
  }, o.css || {}));
  A(el, [{ transform: 'scaleX(0)' }, { transform: 'scaleX(1)' }], o.dur || 420, o.at || 0, { e: EIN, fill: 'forwards' });
  return el;
}

// Die Dachzeile: versal und weit gesperrt, aber nicht klein. Auf einer Wand,
// die aus dreissig Metern gelesen wird, trägt eine Zeile unter dreissig Pixeln
// nichts mehr. Mit kette wiederholt sie sich über die ganze Breite, so wie der
// Vereinsname im Clip des Partnervereins unter dem Zeichen durchläuft.
function dachzeile(parent, text, o) {
  o = o || {};
  const inhalt = o.kette
    ? (text + '&nbsp;&nbsp;&#8226;&nbsp;&nbsp;').repeat(o.kette === true ? 3 : o.kette)
    : text;
  const el = div(parent, Object.assign({
    fontFamily: 'var(--font)', fontWeight: 600, fontSize: (o.size || 32) + 'px',
    letterSpacing: '.24em', textTransform: 'uppercase', whiteSpace: 'nowrap',
    color: o.farbe || T_BEIGE, opacity: '0',
  }, o.css || {}), inhalt);
  A(el, [{ opacity: 0, transform: 'translateX(-14px)' }, { opacity: o.deckung || 1, transform: 'none' }],
    o.dur || 340, o.at || 0, { e: EIN, fill: 'forwards' });
  return el;
}

// Die grosse Zeile. Linksbündig am Rand, eng gesetzt, flach.
function schlagzeile(parent, text, o) {
  o = o || {};
  return div(parent, Object.assign({
    fontFamily: 'var(--font)', fontWeight: 800, fontSize: (o.size || 200) + 'px',
    lineHeight: .92, letterSpacing: '-.035em', whiteSpace: 'nowrap',
    color: o.farbe || T_BEIGE,
  }, o.css || {}), text);
}

// Schrift hinter einer harten Kante hervorholen: der Ausschnitt öffnet sich,
// und die Zeile schiebt sich dabei ein kleines Stück mit. Das ist der eine
// Übergang, den diese Verpackung kennt.
function maske(el, at, o) {
  o = o || {};
  const von = SEITE[o.von || 'links'], weg = o.weg == null ? 48 : o.weg;
  el.style.clipPath = von;
  A(el, [{ clipPath: von }, { clipPath: 'inset(-20% -20% -20% -20%)' }], o.dur || 560, at, { e: WISCH, fill: 'forwards' });
  A(el, [{ transform: `translateX(${o.von === 'rechts' ? weg : -weg}px)` }, { transform: 'none' }],
    (o.dur || 560) + 160, at, { e: EIN, fill: 'forwards' });
  if (o.bis != null)
    A(el, [{ clipPath: 'inset(-20% -20% -20% -20%)' }, { clipPath: SEITE[o.raus || 'rechts'] }],
      o.dur || 460, o.bis, { e: WISCH, fill: 'forwards' });
  return el;
}

// Das schräge Band, auf dem alles hereinkommt. Es ist breiter als die Bühne
// und sitzt schief, damit seine Kanten nie im Bild enden.
function achse(parent, o) {
  o = o || {};
  const el = div(parent, {
    left: '-12%', width: '124%', height: (o.hoch || 230) + 'px',
    top: (o.top == null ? 300 : o.top) + 'px',
    background: o.farbe || T_TIEF,
    transform: `rotate(${o.winkel == null ? -7 : o.winkel}deg) translateX(-118%)`,
    transformOrigin: '50% 50%',
  });
  A(el, [
    { transform: `rotate(${o.winkel == null ? -7 : o.winkel}deg) translateX(-118%)` },
    { transform: `rotate(${o.winkel == null ? -7 : o.winkel}deg) translateX(0)` },
  ], o.dur || 520, o.at || 0, { e: WISCH, fill: 'forwards' });
  if (o.bis != null)
    A(el, [
      { transform: `rotate(${o.winkel == null ? -7 : o.winkel}deg) translateX(0)` },
      { transform: `rotate(${o.winkel == null ? -7 : o.winkel}deg) translateX(118%)` },
    ], o.dur || 520, o.bis, { e: WISCH, fill: 'forwards' });
  return el;
}

// Das Vereinszeichen gross auf dem Grund, nicht auf einer Fläche. Eine helle
// Scheibe darunter sieht aus wie ein Aufkleber. Die Marke trägt sich über ihre
// eigenen weissen Konturen, ein harter versetzter Schatten gibt ihr Stand, und
// sie wächst danach langsam weiter, statt einmal aufzuploppen. Genau so steht
// das Zeichen im Clip des Partnervereins im Bild.
function marke(parent, src, at, dur, o) {
  if (!src) return null;
  o = o || {};
  const hoch = o.hoch || 430, versatz = o.versatz || 16;
  const el = div(parent, {
    left: '50%', top: (o.top == null ? 50 : o.top) + '%', width: 'max-content',
    transform: 'translate(-50%,-50%)', opacity: '0',
  }, '<img src="' + src + '" style="position:relative;display:block;height:' + hoch
    + 'px;width:auto;filter:drop-shadow(' + versatz + 'px ' + versatz + 'px 0 var(--stroke))">');

  A(el, [
    { opacity: 0, transform: 'translate(-50%,-50%) scale(.82) rotate(-5deg)' },
    { opacity: 1, transform: 'translate(-50%,-50%) scale(1.02) rotate(1.5deg)', offset: .62 },
    { opacity: 1, transform: 'translate(-50%,-50%) scale(1) rotate(0deg)' },
  ], 520, at, { e: EIN, fill: 'forwards' });
  A(el, [
    { transform: 'translate(-50%,-50%) scale(1) rotate(0deg)' },
    { transform: 'translate(-50%,-50%) scale(' + (o.wachs || 1.1) + ') rotate(-1.6deg)' },
  ], Math.max(400, dur - 520), at + 520, { e: 'linear', fill: 'forwards' });
  return el;
}
