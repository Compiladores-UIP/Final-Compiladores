/* Render 2D del juego BYTE WARS sobre Canvas. */
(function () {
  'use strict';

  const W = 480, H = 640;
  let canvas, ctx, dpr = 1;
  let stars = [];
  let reduced = false;

  function makeStars() {
    stars = [];
    for (let i = 0; i < 120; i++) {
      stars.push({
        x: Math.random() * W,
        y: Math.random() * H,
        z: 0.25 + Math.random() * 0.9,
        s: 0.5 + Math.random() * 1.4,
        tw: Math.random() * Math.PI * 2,
      });
    }
  }

  function resize() {
    if (!canvas) return;
    dpr = Math.min(2, window.devicePixelRatio || 1);
    canvas.width = Math.round(W * dpr);
    canvas.height = Math.round(H * dpr);
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  }

  function init(el) {
    canvas = el;
    ctx = canvas.getContext('2d');
    reduced = !!(window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches);
    makeStars();
    resize();
    window.addEventListener('resize', resize);
  }

  function drawBackground(t) {
    const bg = ctx.createLinearGradient(0, 0, 0, H);
    bg.addColorStop(0, '#07162f');
    bg.addColorStop(0.55, '#050d1e');
    bg.addColorStop(1, '#02050c');
    ctx.fillStyle = bg;
    ctx.fillRect(0, 0, W, H);

    const neb1 = ctx.createRadialGradient(90, 130, 10, 90, 130, 260);
    neb1.addColorStop(0, 'rgba(47,129,247,.16)');
    neb1.addColorStop(1, 'rgba(47,129,247,0)');
    ctx.fillStyle = neb1;
    ctx.fillRect(0, 0, W, H);

    const neb2 = ctx.createRadialGradient(400, 420, 10, 400, 420, 280);
    neb2.addColorStop(0, 'rgba(167,139,250,.12)');
    neb2.addColorStop(1, 'rgba(167,139,250,0)');
    ctx.fillStyle = neb2;
    ctx.fillRect(0, 0, W, H);

    for (const s of stars) {
      if (!reduced) s.y += s.z * 0.55;
      if (s.y > H + 4) { s.y = -4; s.x = Math.random() * W; }
      const a = 0.35 + 0.55 * s.z + Math.sin(t / 700 + s.tw) * 0.12;
      ctx.globalAlpha = Math.max(0.1, Math.min(1, a));
      ctx.fillStyle = s.z > 0.85 ? '#dff5ff' : '#8fb5df';
      ctx.fillRect(s.x, s.y, s.s, s.s * (1 + s.z));
    }
    ctx.globalAlpha = 1;

    /* Línea de defensa. */
    ctx.setLineDash([5, 10]);
    ctx.strokeStyle = 'rgba(255,93,122,.28)';
    ctx.lineWidth = 1;
    ctx.beginPath();
    ctx.moveTo(0, 612.5);
    ctx.lineTo(W, 612.5);
    ctx.stroke();
    ctx.setLineDash([]);
  }

  function drawBullet(b) {
    const friendly = b.friendly;
    ctx.save();
    ctx.shadowBlur = 14;
    ctx.shadowColor = friendly ? '#4fe3ff' : '#ff9a4d';
    const grad = ctx.createLinearGradient(b.x, b.y - 10, b.x, b.y + 10);
    if (friendly) {
      grad.addColorStop(0, '#eaffff');
      grad.addColorStop(1, '#2f81f7');
    } else {
      grad.addColorStop(0, '#fff1d6');
      grad.addColorStop(1, '#ff5d3d');
    }
    ctx.fillStyle = grad;
    if (ctx.roundRect) {
      ctx.beginPath();
      if (friendly) ctx.roundRect(b.x - 2, b.y - 9, 4, 16, 2);
      else ctx.roundRect(b.x - 2.5, b.y - 6, 5, 12, 2);
      ctx.fill();
    } else if (friendly) {
      ctx.fillRect(b.x - 2, b.y - 9, 4, 16);
    } else {
      ctx.fillRect(b.x - 2.5, b.y - 6, 5, 12);
    }
    ctx.restore();
  }

  function drawEnemy(e) {
    ctx.save();
    ctx.translate(e.x, e.y);
    const hit = e.hit > 0;
    const colors = e.type === 0 ? ['#ff8a8a', '#c62d3a'] : e.type === 1 ? ['#ffc07a', '#d65a1f'] : ['#d1b3ff', '#7c3aed'];
    ctx.shadowBlur = 12;
    ctx.shadowColor = hit ? '#ffffff' : colors[1];
    ctx.fillStyle = hit ? '#ffffff' : colors[0];
    ctx.strokeStyle = hit ? '#ffffff' : colors[1];
    ctx.lineWidth = 1.6;
    ctx.beginPath();
    if (e.type === 0) {
      ctx.moveTo(0, 16);
      ctx.lineTo(-15, -8);
      ctx.lineTo(-5, -4);
      ctx.lineTo(0, -14);
      ctx.lineTo(5, -4);
      ctx.lineTo(15, -8);
    } else if (e.type === 1) {
      ctx.moveTo(0, 18);
      ctx.lineTo(-18, 0);
      ctx.lineTo(-8, -12);
      ctx.lineTo(0, -16);
      ctx.lineTo(8, -12);
      ctx.lineTo(18, 0);
    } else {
      for (let i = 0; i < 6; i++) {
        const a = Math.PI / 6 + i * Math.PI / 3;
        const r = i % 2 ? 14 : 20;
        const x = Math.cos(a) * r, y = Math.sin(a) * r;
        if (i === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
      }
    }
    ctx.closePath();
    ctx.fill();
    ctx.stroke();

    /* Cabina. */
    ctx.shadowBlur = 0;
    ctx.fillStyle = hit ? '#03101f' : '#081a31';
    ctx.beginPath();
    ctx.ellipse(0, -2, 4.5, 3, 0, 0, Math.PI * 2);
    ctx.fill();

    /* Indicador de vida para enemigos con más de 1 punto. */
    if (e.hp > 1) {
      for (let i = 0; i < e.hp; i++) {
        ctx.fillStyle = '#ff5d7a';
        ctx.fillRect(-((e.hp - 1) * 4) / 2 + i * 4, -25, 2.5, 2.5);
      }
    }
    ctx.restore();
  }

  function drawPlayer(g, t) {
    ctx.save();
    ctx.translate(g.px, g.py);

    if (g.shield) {
      const pulse = 0.55 + Math.sin(t / 120) * 0.15;
      ctx.strokeStyle = `rgba(79,227,255,${pulse})`;
      ctx.lineWidth = 2;
      ctx.shadowBlur = 18;
      ctx.shadowColor = '#4fe3ff';
      ctx.beginPath();
      ctx.arc(0, 0, 29 + Math.sin(t / 180) * 2, 0, Math.PI * 2);
      ctx.stroke();
      ctx.fillStyle = 'rgba(79,227,255,.06)';
      ctx.fill();
    }

    /* Llama del motor. */
    const flame = 10 + Math.sin(t / 55) * 5;
    const fg = ctx.createLinearGradient(0, 14, 0, 14 + flame + 16);
    fg.addColorStop(0, 'rgba(159,246,255,.95)');
    fg.addColorStop(0.45, 'rgba(79,195,255,.75)');
    fg.addColorStop(1, 'rgba(255,122,61,0)');
    ctx.fillStyle = fg;
    ctx.beginPath();
    ctx.moveTo(-6, 14);
    ctx.lineTo(0, 14 + flame + 16);
    ctx.lineTo(6, 14);
    ctx.closePath();
    ctx.fill();

    ctx.shadowBlur = 16;
    ctx.shadowColor = g.hitFlash > 0 ? '#ff5d7a' : '#4fe3ff';
    const hull = ctx.createLinearGradient(-18, -22, 18, 20);
    hull.addColorStop(0, '#f2fbff');
    hull.addColorStop(0.45, '#9cc6ef');
    hull.addColorStop(1, '#2b5687');
    ctx.fillStyle = hull;
    ctx.strokeStyle = g.hitFlash > 0 ? '#ff5d7a' : '#bdeeff';
    ctx.lineWidth = 1.8;
    ctx.beginPath();
    ctx.moveTo(0, -24);
    ctx.lineTo(8, -6);
    ctx.lineTo(18, 10);
    ctx.lineTo(9, 8);
    ctx.lineTo(6, 16);
    ctx.lineTo(0, 12);
    ctx.lineTo(-6, 16);
    ctx.lineTo(-9, 8);
    ctx.lineTo(-18, 10);
    ctx.lineTo(-8, -6);
    ctx.closePath();
    ctx.fill();
    ctx.stroke();

    ctx.shadowBlur = 0;
    ctx.fillStyle = '#062a44';
    ctx.beginPath();
    ctx.moveTo(0, -16);
    ctx.lineTo(5, -4);
    ctx.lineTo(0, 6);
    ctx.lineTo(-5, -4);
    ctx.closePath();
    ctx.fill();
    ctx.fillStyle = '#4fe3ff';
    ctx.beginPath();
    ctx.arc(0, -6, 3.2, 0, Math.PI * 2);
    ctx.fill();
    ctx.restore();
  }

  function drawExplosion(x) {
    const life = x.life / Math.max(1, x.maxLife);
    const p = 1 - life;
    const r = 6 + p * (x.kind === 1 ? 34 : 22);
    const color = x.kind === 2 ? '79,227,255' : x.kind === 1 ? '255,122,61' : '255,209,102';
    const grad = ctx.createRadialGradient(x.x, x.y, 1, x.x, x.y, r);
    grad.addColorStop(0, `rgba(255,255,255,${life * 0.9})`);
    grad.addColorStop(0.35, `rgba(${color},${life * 0.8})`);
    grad.addColorStop(1, `rgba(${color},0)`);
    ctx.fillStyle = grad;
    ctx.beginPath();
    ctx.arc(x.x, x.y, r, 0, Math.PI * 2);
    ctx.fill();
  }

  function draw(frame, t) {
    if (!ctx) return;
    const g = frame.game || {};
    drawBackground(t);
    for (const b of g.bullets || []) drawBullet(b);
    for (const e of g.enemies || []) drawEnemy(e);
    drawPlayer(g, t);
    for (const x of g.explosions || []) drawExplosion(x);

    if (g.hitFlash > 0) {
      ctx.fillStyle = `rgba(255,40,70,${0.06 + g.hitFlash * 0.018})`;
      ctx.fillRect(0, 0, W, H);
    }

    /* Viñeta. */
    const v = ctx.createRadialGradient(W / 2, H / 2, H * 0.35, W / 2, H / 2, H * 0.78);
    v.addColorStop(0, 'rgba(0,0,0,0)');
    v.addColorStop(1, 'rgba(0,0,0,.45)');
    ctx.fillStyle = v;
    ctx.fillRect(0, 0, W, H);
  }

  window.BwRender = { init, draw, resize };
})();
