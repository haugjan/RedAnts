/* ==========================================================================
   Die Trillerpfeife der Strafen-Ankuendigung
   --------------------------------------------------------------------------
   Unveraendert aus Jans Vorlage
   red_ants_strafe_ank_ndigung_powerplay_boxplay.html uebernommen: eine
   gezeichnete Pfeife, die zittert, waehrend Schallwellen aus dem Luftaustritt
   laufen. Kein Bild, sondern Vektoren, und darum auf jeder Flaeche scharf.

     pfeife(ctx, cx, cy, scale, vibratePhase, akzent)

   phase laeuft von 0 bis 1 ueber die Szene und treibt Zittern und Wellen.
   ========================================================================== */

function pfeife(ctx, cx, cy, scale, vibratePhase, akzent) {
  ctx.save();
  const vibX = Math.sin(vibratePhase * 58) * 5.0;
  const vibY = Math.cos(vibratePhase * 50) * 3.5;
  const vibRot = Math.sin(vibratePhase * 64) * 0.032;

  ctx.translate(cx + vibX, cy + vibY);
  ctx.rotate(vibRot);
  ctx.scale(scale, scale);

  // Schallwellen-Bögen aus dem Luftaustritts-Fenster oben
  // Der Rest von % behaelt in JavaScript das Vorzeichen, und ein negativer
  // Anteil ergaebe einen negativen Radius. Darum erst nach vorne holen.
  const waveT = ((vibratePhase * 3.4) % 1 + 1) % 1;
  for (let i = 0; i < 4; i++) {
    const p = (waveT + i * 0.25) % 1;
    const r = 34 + p * 185;
    ctx.save();
    ctx.translate(-12, -54);
    ctx.rotate(-1.05);
    ctx.strokeStyle = i % 2 === 0 ? F.beige : akzent;
    ctx.globalAlpha = (1 - p) * 0.95;
    ctx.lineWidth = 10 * (1 - p) + 2.5;
    ctx.lineCap = 'square';
    ctx.beginPath();
    ctx.arc(0, 0, r, -0.58, 0.58);
    ctx.stroke();
    ctx.restore();
  }

  const rayPulse = 0.5 + 0.5 * Math.sin(vibratePhase * 42);
  ctx.save();
  ctx.translate(-12, -54);
  ctx.rotate(-1.05);
  ctx.strokeStyle = F.weiss;
  ctx.lineWidth = 4.5;
  ctx.globalAlpha = 0.85 * rayPulse;
  [-0.45, 0, 0.45].forEach(ang => {
    ctx.beginPath();
    ctx.moveTo(Math.cos(ang) * 40, Math.sin(ang) * 40);
    ctx.lineTo(Math.cos(ang) * (76 + 26 * rayPulse), Math.sin(ang) * (76 + 26 * rayPulse));
    ctx.stroke();
  });
  ctx.restore();

  // --- TRILLERPFEIFE VEKTOR-SILHOUETTE ---
  ctx.lineJoin = 'round';
  ctx.lineCap = 'round';

  // 1. Subtiler hinterer Schatten/Kontur der linken Flanke der Schallkammer
  ctx.fillStyle = F.schwarz;
  ctx.strokeStyle = F.schwarz;
  ctx.lineWidth = 10;
  ctx.beginPath();
  ctx.moveTo(-26, 20);
  ctx.lineTo(28, 72);
  ctx.lineTo(52, 48);
  ctx.closePath();
  ctx.fill();
  ctx.stroke();

  // 2. Seitliche Flanke / Mundstück-Wand (links unten nach rechts oben)
  ctx.fillStyle = akzent;
  ctx.strokeStyle = F.schwarz;
  ctx.lineWidth = 9;
  ctx.beginPath();
  ctx.moveTo(-164, 48);
  ctx.lineTo(-104, 108);
  ctx.lineTo(-4, 18);
  ctx.lineTo(-64, -40);
  ctx.closePath();
  ctx.fill();
  ctx.stroke();

  // 3. Runde Schallkammer (Flanke hinten rechts)
  ctx.fillStyle = akzent;
  ctx.strokeStyle = F.schwarz;
  ctx.lineWidth = 9;
  ctx.beginPath();
  ctx.arc(54, 18, 78, -Math.PI * 0.62, Math.PI * 0.86);
  ctx.lineTo(-4, 18);
  ctx.closePath();
  ctx.fill();
  ctx.stroke();

  // 4. Oberseite des Mundstücks + obere Wölbung in #E3D8B2
  ctx.fillStyle = F.beige;
  ctx.strokeStyle = F.schwarz;
  ctx.lineWidth = 9;
  ctx.beginPath();
  ctx.moveTo(-164, 48);
  ctx.lineTo(-104, 108);
  ctx.lineTo(-4, 18);
  // Obere Wölbung über die Schallkammer nach hinten rechts
  ctx.bezierCurveTo(32, -16, 104, -56, 132, -18);
  ctx.lineTo(84, -74);
  ctx.bezierCurveTo(46, -110, -24, -78, -64, -40);
  ctx.closePath();
  ctx.fill();
  ctx.stroke();

  // Feine #FFFFFF Glanzkante entlang der oberen Mundstück-Kante
  ctx.strokeStyle = F.weiss;
  ctx.lineWidth = 4;
  ctx.beginPath();
  ctx.moveTo(-148, 44);
  ctx.lineTo(-56, -34);
  ctx.bezierCurveTo(-18, -66, 36, -92, 74, -64);
  ctx.stroke();

  // 5. Vordere Mundstück-Öffnung (links unten) in #000000 mit feiner #FFFFFF Glanzkante
  ctx.fillStyle = F.schwarz;
  ctx.strokeStyle = F.schwarz;
  ctx.lineWidth = 6;
  ctx.beginPath();
  ctx.moveTo(-164, 48);
  ctx.lineTo(-104, 108);
  ctx.lineTo(-116, 118);
  ctx.lineTo(-176, 58);
  ctx.closePath();
  ctx.fill();
  ctx.stroke();

  ctx.strokeStyle = F.weiss;
  ctx.lineWidth = 2.5;
  ctx.beginPath();
  ctx.moveTo(-162, 54);
  ctx.lineTo(-112, 104);
  ctx.stroke();

  // 6. Luftaustritts-Fenster oben auf dem Mundstück in #000000 mit #FFFFFF Glanzkante
  ctx.fillStyle = F.schwarz;
  ctx.strokeStyle = F.schwarz;
  ctx.lineWidth = 5;
  ctx.beginPath();
  ctx.moveTo(-42, -52);
  ctx.lineTo(8, -2);
  ctx.lineTo(-12, 16);
  ctx.lineTo(-62, -34);
  ctx.closePath();
  ctx.fill();
  ctx.stroke();

  ctx.strokeStyle = F.weiss;
  ctx.lineWidth = 2.5;
  ctx.beginPath();
  ctx.moveTo(-58, -32);
  ctx.lineTo(-14, 12);
  ctx.stroke();

  // 7. Dezente Glanzlinie auf der vorderen Schallkammer-Wölbung
  ctx.strokeStyle = F.weiss;
  ctx.lineWidth = 3.5;
  ctx.beginPath();
  ctx.arc(54, 18, 66, -Math.PI * 0.45, -Math.PI * 0.08);
  ctx.stroke();

  ctx.restore();
}
