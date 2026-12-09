/* BYTE WARS — orquestación de la interfaz, el módulo WASM y el juego. */
(function () {
  'use strict';

  const $ = (s) => document.querySelector(s);

  const EXAMPLES = {
    basico: `// BYTE WARS — ejemplo básico
// Mueve la nave, dispara y espera entre acciones.
START
SET speed 3
REPEAT 5 {
  MOVE RIGHT
  SHOOT
  WAIT 10
}
WHILE health > 0 {
  IF enemy_ahead() {
    SHOOT
  } ELSE {
    WAIT 3
  }
  WAIT 2
}
END
`,
    cazador: `// BYTE WARS — cazador
// Persigue al enemigo más cercano y dispara cuando lo tiene delante.
START
WHILE health > 0 {
  IF enemy_ahead() {
    SHOOT
  } ELSE {
    IF enemy_left() {
      MOVE LEFT
    } ELSE {
      IF enemy_right() {
        MOVE RIGHT
      }
    }
  }
  WAIT 4
}
END
`,
    defensivo: `// BYTE WARS — defensivo
// Prioriza sobrevivir: escudo cuando la salud baja y disparos cuando hay un enemigo delante.
START
WHILE health > 0 {
  IF health < 40 {
    SHIELD
  }
  IF enemy_ahead() {
    SHOOT
  } ELSE {
    WAIT 3
  }
  IF enemy_left() {
    MOVE LEFT
  }
  IF enemy_right() {
    MOVE RIGHT
  }
  WAIT 2
}
END
`,
    patrulla: `// BYTE WARS — patrulla
// Patrón repetido: barre la pantalla disparando de un lado al otro.
START
WHILE health > 0 {
  REPEAT 8 {
    SHOOT
    WAIT 6
    MOVE RIGHT
  }
  REPEAT 8 {
    SHOOT
    WAIT 6
    MOVE LEFT
  }
}
END
`,
    errores: `// BYTE WARS — ejemplo con errores
// Sirve para demostrar los diagnósticos del compilador.
START
SET x 3
IF x < 5 {
  SHOOT
END
`,
  };

  const STORAGE_KEY = 'bytewars.source.v1';
  const SEED = 12345;

  const state = {
    module: null,
    ready: false,
    compiled: false,
    compileData: null,
    session: false,
    paused: false,
    raf: 0,
    last: 0,
    speed: 1,
    level: 1,
    frame: null,
    overlayAction: null,
    counting: false,
    countdownTimer: 0,
    countdownCancel: null,
  };

  let editor = null;

  const esc = (s) => String(s ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
  const pad4 = (n) => String(Math.max(0, n | 0)).padStart(4, '0');
  const pad6 = (n) => String(Math.max(0, n | 0)).padStart(6, '0');
  const fmt = (n) => (Number.isInteger(n) ? String(n) : Number(n).toFixed(2).replace(/\.?0+$/, ''));

  function badge(el, text, kind) {
    if (!el) return;
    el.textContent = text;
    el.className = 'bw-badge' + (kind ? ' ' + kind : '');
  }

  function showCallout(message) {
    const el = $('#wasm-callout');
    if (!el) return;
    if (message) el.innerHTML = message;
    el.hidden = false;
  }

  function stopLoop() {
    if (state.raf) cancelAnimationFrame(state.raf);
    state.raf = 0;
  }

  function isOver(frame) {
    const s = frame && frame.vm ? frame.vm.status : '';
    return s === 'victoria' || s === 'derrota' || s === 'error';
  }

  function statusKind(s) {
    if (s === 'victoria') return 'ok';
    if (s === 'derrota' || s === 'error') return 'bad';
    if (s === 'esperando' || s === 'halt' || s === 'pausa' || s === 'preparando') return 'wait';
    return '';
  }

  function isMobile() {
    return !!(window.matchMedia && window.matchMedia('(max-width: 760px)').matches);
  }

  function isFocusOpen() {
    const panel = document.querySelector('.bw-panel-game');
    return !!(panel && panel.classList.contains('bw-focus'));
  }

  function cancelCountdown() {
    if (state.countdownTimer) {
      clearTimeout(state.countdownTimer);
      state.countdownTimer = 0;
    }
    const cancel = state.countdownCancel;
    state.countdownCancel = null;
    if (cancel) cancel(false);
    state.counting = false;
    const el = $('#countdown');
    if (el) el.hidden = true;
  }

  function runCountdown() {
    cancelCountdown();
    return new Promise((resolve) => {
      const el = $('#countdown');
      const num = $('#countdown-num');
      if (!el || !num) { resolve(true); return; }
      let n = 3;
      let settled = false;
      state.counting = true;

      const finish = (completed) => {
        if (settled) return;
        settled = true;
        if (state.countdownTimer) {
          clearTimeout(state.countdownTimer);
          state.countdownTimer = 0;
        }
        state.counting = false;
        state.countdownCancel = null;
        el.hidden = true;
        updateButtons();
        resolve(completed);
      };

      state.countdownCancel = () => finish(false);

      const show = () => {
        num.textContent = String(n);
        num.style.animation = 'none';
        void num.offsetWidth;
        num.style.animation = '';
      };

      const step = () => {
        n -= 1;
        if (n >= 1) {
          show();
          state.countdownTimer = setTimeout(step, 1000);
        } else {
          finish(true);
        }
      };

      el.hidden = false;
      show();
      updateButtons();
      state.countdownTimer = setTimeout(step, 1000);
    });
  }

  function openGameFocus() {
    const panel = document.querySelector('.bw-panel-game');
    if (!panel || isFocusOpen()) return;
    if (document.activeElement && document.activeElement.blur) document.activeElement.blur();
    panel.classList.add('bw-focus');
    panel.setAttribute('role', 'dialog');
    panel.setAttribute('aria-modal', 'true');
    document.body.classList.add('bw-focus-open');
    const btn = $('#btn-focus');
    if (btn) {
      btn.textContent = '✕';
      btn.setAttribute('aria-label', 'Cerrar pantalla completa');
    }
    updateButtons();
    requestAnimationFrame(() => {
      BwRender.resize();
      if (state.frame) renderFrame(state.frame);
      const close = $('#focus-close');
      if (close) close.focus({ preventScroll: true });
    });
  }

  function closeGameFocus() {
    const panel = document.querySelector('.bw-panel-game');
    if (!panel || !isFocusOpen()) return;
    if (state.counting) {
      cancelCountdown();
      state.session = false;
      state.paused = false;
      state.frame = null;
      stopLoop();
      renderIdle();
    }
    panel.classList.remove('bw-focus');
    panel.removeAttribute('role');
    panel.removeAttribute('aria-modal');
    document.body.classList.remove('bw-focus-open');
    const btn = $('#btn-focus');
    if (btn) {
      btn.textContent = '⛶';
      btn.setAttribute('aria-label', 'Ver juego en pantalla completa');
    }
    updateButtons();
    requestAnimationFrame(() => {
      BwRender.resize();
      if (state.frame) renderFrame(state.frame);
      const source = document.querySelector('.bw-panel-source');
      if (source) source.scrollIntoView({ behavior: 'smooth', block: 'start' });
    });
  }

  function toggleGameFocus() {
    if (isFocusOpen()) closeGameFocus();
    else openGameFocus();
  }

  /* ───────── Carga del módulo ───────── */
  function boot() {
    if (typeof window.ByteWarsModule !== 'function') {
      showCallout('<b>No se encontró el módulo WebAssembly.</b> Ejecuta <code>npm run build:bytewars</code> y recarga la página.');
      badge($('#compile-badge'), 'sin WASM', 'bad');
      return;
    }
    window.ByteWarsModule({ locateFile: (p) => 'wasm/' + p }).then((m) => {
      state.module = m;
      state.ready = true;
      $('#wasm-callout').hidden = true;
      compileOnly(true);
      renderIdle();
    }).catch((err) => {
      console.error(err);
      showCallout('<b>No se pudo cargar WebAssembly.</b> Abre la página desde un servidor HTTP (<code>npm start</code>), no con <code>file://</code>.');
      badge($('#compile-badge'), 'error de carga', 'bad');
    });
  }

  /* ───────── Compilación ───────── */
  function compileOnly(silent) {
    if (!state.ready) return false;
    cancelCountdown();
    const wasPaused = state.paused;
    state.paused = true;
    stopLoop();
    let ok = false;
    let data = null;
    try {
      ok = state.module.ccall('bw_compile', 'number', ['string'], [editor.getValue()]) === 1;
      data = JSON.parse(state.module.ccall('bw_get_compile_json', 'string', [], []));
    } catch (e) {
      console.error(e);
      renderErrors([{ phaseName: 'cliente', line: 0, col: 0, message: 'No se pudo compilar: ' + e.message }]);
      badge($('#compile-badge'), 'error', 'bad');
      return false;
    }
    state.compiled = ok;
    state.compileData = data;
    state.session = false;
    state.frame = null;
    state.paused = wasPaused;
    renderCompile(data, ok, silent);
    renderIdle();
    updateButtons();
    return ok;
  }

  function renderCompile(data, ok, silent) {
    const phase = data.phaseName || 'ninguna';
    badge($('#compile-badge'), ok ? 'compilado' : 'error · ' + phase, ok ? 'ok' : 'bad');

    renderErrors(data.errors || []);
    renderCode(data.code || []);
    renderTokens(data.tokens || []);
    $('#ast-text').textContent = data.astText || 'Sin árbol sintáctico.';
    renderSymbols(data.vars || [], null);
    badge($('#code-count'), (data.code || []).length + ' instr.');
    if (ok && !silent) {
      $('#errors').innerHTML = `<div class="bw-ok">Compilación exitosa: ${(data.code || []).length} instrucciones generadas.</div>`;
    }
  }

  function renderErrors(errors) {
    const box = $('#errors');
    if (!errors.length) { box.innerHTML = ''; return; }
    box.innerHTML = errors.map((e) => {
      const pos = e.line ? ` <span class="bw-pos">línea ${e.line}${e.col ? ', col ' + e.col : ''}</span>` : '';
      return `<div class="bw-error"><b>${esc(e.phaseName || 'error')}</b> ${esc(e.message || e)}${pos}</div>`;
    }).join('');
  }

  function renderCode(code) {
    const box = $('#code-list');
    if (!code.length) {
      box.innerHTML = '<div class="bw-empty" style="padding:12px">Compila un programa para ver el bytecode.</div>';
      return;
    }
    box.innerHTML = code.map((c) => {
      const arg = c.operand ? esc(c.operand) : '';
      return `<div class="bw-instr" data-addr="${c.addr}" role="listitem"><span class="addr">${pad4(c.addr)}</span><span class="op">${esc(c.op)}</span><span class="arg">${arg}</span></div>`;
    }).join('');
  }

  function renderTokens(tokens) {
    const body = $('#token-body');
    const list = tokens.filter((t) => t.type !== 'EOF');
    if (!list.length) {
      body.innerHTML = '<tr><td colspan="4" class="bw-empty">Sin tokens.</td></tr>';
      return;
    }
    body.innerHTML = list.map((t, i) =>
      `<tr><td>${i + 1}</td><td><code>${esc(t.type)}</code></td><td>${esc(t.lexeme)}</td><td>${t.line}:${t.col}</td></tr>`).join('');
  }

  function renderSymbols(vars, frameVars) {
    const body = $('#symbol-body');
    const values = {};
    if (frameVars) for (const v of frameVars) values[v.name] = v.value;
    if (!vars.length) {
      body.innerHTML = '<tr><td colspan="3" class="bw-empty">Sin variables.</td></tr>';
      return;
    }
    body.innerHTML = vars.map((v) => {
      const value = Object.prototype.hasOwnProperty.call(values, v.name) ? fmt(values[v.name]) : '—';
      return `<tr><td>${esc(v.name)}${v.readonly ? ' <span class="bw-ro">solo lectura</span>' : ''}</td><td>${v.readonly ? 'reservada' : 'usuario'}</td><td>${esc(value)}</td></tr>`;
    }).join('');
  }

  function renderVmVariables(vars, withValues) {
    const box = $('#vm-vars');
    if (!vars || !vars.length) {
      box.innerHTML = '<span class="bw-empty">sin variables</span>';
      return;
    }
    box.innerHTML = vars.map((v) => {
      const value = withValues ? fmt(v.value) : '—';
      return `<div class="bw-vrow"><span class="name">${esc(v.name)}</span><span class="val">${esc(value)}</span>${v.readonly ? '<span class="ro">RO</span>' : '<span></span>'}</div>`;
    }).join('');
  }

  function renderIdle() {
    badge($('#vm-status'), 'listo');
    $('#vm-instruction').textContent = '—';
    $('#vm-pc').textContent = '0000';
    $('#vm-ticks').textContent = '0';
    $('#focus-instruction').textContent = '—';
    $('#focus-pc').textContent = '0000';
    $('#focus-ticks').textContent = '0';
    $('#focus-status').textContent = 'listo';
    $('#focus-status').className = 'bw-game-vm-status';
    $('#vm-stack').innerHTML = '<span class="bw-empty">vacía</span>';
    $('#vm-note').className = 'bw-note';
    $('#vm-note').textContent = state.compiled ? 'Listo para ejecutar. Pulsa «Compilar y ejecutar».' : 'Compila un programa para comenzar.';
    if (state.compileData) renderSymbols(state.compileData.vars || [], null);
    renderVmVariables(state.compileData ? state.compileData.vars || [] : [], false);
    highlightAddr(-1);
    if (editor) editor.setActiveLine(0);
    BwRender.draw({ game: { px: 240, py: 560, health: 100, shield: 0, enemies: [], bullets: [], explosions: [], hitFlash: 0 } }, performance.now());
  }

  /* ───────── Ejecución ───────── */
  async function startGame() {
    if (!state.ready) return;
    if (!state.compiled) {
      if (!compileOnly()) return;
    }
    cancelCountdown();
    stopLoop();
    state.level = Number($('#level').value) || 1;
    let ok = false;
    try {
      ok = state.module.ccall('bw_start', 'number', ['number', 'number'], [state.level, SEED]) === 1;
    } catch (e) {
      console.error(e);
    }
    if (!ok) {
      renderErrors([{ phaseName: 'inicio', message: 'No se pudo iniciar la partida. Revisa la compilación.' }]);
      return;
    }
    state.session = true;
    state.paused = false;
    hideOverlay();
    const frame = getFrame();
    renderFrame(frame);
    openGameFocus();
    const completed = await runCountdown();
    if (!completed || !state.session) return;
    state.last = performance.now();
    updateButtons();
    state.raf = requestAnimationFrame(loop);
  }

  function loop(ts) {
    if (!state.session || state.paused) { state.raf = 0; return; }
    const now = ts || performance.now();
    let dt = (now - state.last) * state.speed;
    state.last = now;
    if (!isFinite(dt) || dt < 0) dt = 0;
    if (dt > 100) dt = 100;
    state.module.ccall('bw_update', 'number', ['number'], [dt]);
    const frame = getFrame();
    renderFrame(frame);
    if (isOver(frame)) {
      state.session = false;
      state.paused = false;
      stopLoop();
      updateButtons();
      showResult(frame);
      return;
    }
    state.raf = requestAnimationFrame(loop);
  }

  function pauseToggle() {
    if (!state.session || state.counting) return;
    if (state.paused) {
      state.paused = false;
      state.last = performance.now();
      hideOverlay();
      updateButtons();
      state.raf = requestAnimationFrame(loop);
    } else {
      state.paused = true;
      stopLoop();
      updateButtons();
      const frame = state.frame || getFrame();
      showOverlay('pause', 'PAUSA', 'La simulación está detenida. Reanuda para continuar.', 'Reanudar', () => pauseToggle());
      renderFrame(frame);
    }
  }

  function stepGame() {
    if (!state.ready || state.counting) return;
    if (!state.compiled) {
      if (!compileOnly()) return;
    }
    stopLoop();
    if (!state.session) {
      state.level = Number($('#level').value) || 1;
      const ok = state.module.ccall('bw_start', 'number', ['number', 'number'], [state.level, SEED]) === 1;
      if (!ok) return;
      state.session = true;
    }
    state.paused = true;
    state.module.ccall('bw_step', 'number', [], []);
    const frame = getFrame();
    renderFrame(frame);
    updateButtons();
    if (isOver(frame)) showResult(frame);
    else hideOverlay();
  }

  function resetGame() {
    if (!state.ready) return;
    if (!state.compiled && !compileOnly()) return;
    cancelCountdown();
    stopLoop();
    state.level = Number($('#level').value) || 1;
    const ok = state.module.ccall('bw_start', 'number', ['number', 'number'], [state.level, SEED]) === 1;
    if (!ok) return;
    state.session = true;
    state.paused = true;
    hideOverlay();
    const frame = getFrame();
    renderFrame(frame);
    updateButtons();
    $('#vm-note').textContent = 'Partida reiniciada. Pulsa «Paso a paso» o «Reanudar».';
    $('#vm-note').className = 'bw-note';
  }

  function getFrame() {
    try {
      return JSON.parse(state.module.ccall('bw_get_frame_json', 'string', [], []));
    } catch (e) {
      console.error(e);
      return { vm: { status: 'error', statusCode: 6, pc: 0, stack: [], vars: [], steps: 0, ticks: 0, wait: 0, budgetHits: 0, error: { message: e.message, line: 0 } }, game: { health: 0, shield: 0, score: 0, level: 1, enemies: [], bullets: [], explosions: [], px: 240, py: 560, hitFlash: 0 } };
    }
  }

  function renderFrame(frame) {
    state.frame = frame;
    const vm = frame.vm || {};
    const game = frame.game || {};
    const code = state.compileData ? state.compileData.code || [] : [];
    const cur = code[vm.pc];

    const visualStatus = state.counting ? 'preparando' : state.paused ? 'pausa' : (vm.status || '—');
    badge($('#vm-status'), visualStatus, statusKind(visualStatus));
    $('#vm-instruction').textContent = cur ? `${pad4(cur.addr)}  ${cur.op}${cur.operand ? ' ' + cur.operand : ''}` : '—';
    $('#vm-pc').textContent = pad4(vm.pc || 0);
    $('#vm-ticks').textContent = String(vm.ticks || 0);
    $('#focus-instruction').textContent = cur ? `${pad4(cur.addr)}  ${cur.op}${cur.operand ? ' ' + cur.operand : ''}` : '—';
    $('#focus-pc').textContent = pad4(vm.pc || 0);
    $('#focus-ticks').textContent = String(vm.ticks || 0);
    const focusStatus = $('#focus-status');
    focusStatus.textContent = visualStatus;
    focusStatus.className = 'bw-game-vm-status' + (statusKind(visualStatus) ? ' ' + statusKind(visualStatus) : '');

    const stack = vm.stack || [];
    $('#vm-stack').innerHTML = stack.length
      ? stack.map((v) => `<span>${esc(fmt(v))}</span>`).join('')
      : '<span class="bw-empty">vacía</span>';

    renderSymbols(state.compileData ? state.compileData.vars || [] : [], vm.vars || []);
    renderVmVariables(vm.vars || [], true);
    renderVmNote(vm);

    highlightAddr(vm.pc);
    if (editor) editor.setActiveLine(cur ? cur.line : 0);

    BwRender.draw(frame, performance.now());
    renderHud(game);
    badge($('#game-status'), state.counting ? 'preparando' : state.paused ? 'pausa' : gameStatusText(vm.status), statusKind(visualStatus));
    if (isOver(frame)) showResult(frame);
  }

  function renderVmNote(vm) {
    const note = $('#vm-note');
    if (state.counting) {
      note.className = 'bw-note wait';
      note.textContent = 'Cuenta regresiva: la partida comienza en 3…';
      return;
    }
    if (vm.status === 'error') {
      const e = vm.error || {};
      note.className = 'bw-note bad';
      note.textContent = `Error de ejecución${e.line ? ' (línea ' + e.line + ')' : ''}: ${e.message || 'desconocido'}`;
      return;
    }
    if (vm.status === 'esperando') {
      note.className = 'bw-note wait';
      note.textContent = `WAIT activo: la VM espera ${vm.wait} tick${vm.wait === 1 ? '' : 's'} de juego antes de continuar.`;
      return;
    }
    if (vm.status === 'halt') {
      note.className = 'bw-note';
      note.textContent = 'El programa llegó a HALT/END. Se reiniciará automáticamente para seguir controlando la nave.';
      return;
    }
    if (vm.status === 'victoria') {
      note.className = 'bw-note ok';
      note.textContent = 'Victoria: la nave sobrevivió a todas las oleadas.';
      return;
    }
    if (vm.status === 'derrota') {
      note.className = 'bw-note bad';
      note.textContent = 'Derrota: la salud llegó a 0 o un enemigo cruzó la línea de defensa.';
      return;
    }
    if (vm.budgetHits > 0) {
      note.className = 'bw-note wait';
      note.textContent = `La VM alcanzó el límite de instrucciones por tick ${vm.budgetHits} vez/veces. El juego sigue avanzando para evitar bloqueos.`;
      return;
    }
    note.className = 'bw-note';
    note.textContent = `Ejecutando: ${vm.steps || 0} instrucciones acumuladas.`;
  }

  function gameStatusText(status) {
    switch (status) {
      case 'victoria': return 'victoria';
      case 'derrota': return 'derrota';
      case 'error': return 'error';
      case 'esperando': return 'en curso';
      case 'halt': return 'reiniciando';
      default: return 'en curso';
    }
  }

  function renderHud(game) {
    const hp = Math.max(0, Math.min(100, game.health ?? 100));
    $('#health-bar').style.width = hp + '%';
    $('#health-val').textContent = String(hp);
    $('#shield-bar').style.width = game.shield ? '100%' : '0%';
    $('#shield-val').textContent = game.shield ? 'activo' : '—';
    $('#score-val').textContent = pad6(game.score || 0);
    $('#level-val').textContent = String(game.level || 1);
  }

  function highlightAddr(pc) {
    const rows = document.querySelectorAll('#code-list .bw-instr');
    rows.forEach((row) => row.classList.toggle('active', Number(row.dataset.addr) === pc));
    const active = document.querySelector('#code-list .bw-instr.active');
    if (active) {
      const box = $('#code-list');
      const top = active.offsetTop;
      if (top < box.scrollTop || top > box.scrollTop + box.clientHeight - 28) {
        box.scrollTop = Math.max(0, top - box.clientHeight / 2);
      }
    }
  }

  function updateButtons() {
    const canUse = state.ready && !state.counting;
    const pausedText = state.counting ? 'Preparando…' : (state.paused && state.session ? 'Reanudar' : 'Pausa');
    $('#btn-run').disabled = !canUse;
    $('#btn-step').disabled = !canUse;
    $('#btn-reset').disabled = !canUse;
    $('#btn-pause').disabled = !state.session || state.counting;
    $('#btn-pause').textContent = pausedText;
    $('#focus-pause').disabled = !state.session || state.counting;
    $('#focus-pause').textContent = pausedText;
    $('#focus-step').disabled = !canUse;
    $('#focus-reset').disabled = !canUse;

    const fab = $('#btn-view-game');
    const canViewResult = !!(state.frame && isOver(state.frame));
    const showFab = isMobile() && !isFocusOpen() && (state.session || canViewResult);
    fab.hidden = !showFab;
    fab.textContent = state.session ? '▶ Ver juego' : '▶ Ver resultado';
    document.body.classList.toggle('bw-fab-open', showFab);
  }

  /* ───────── Overlay ───────── */
  function showOverlay(kind, title, text, buttonLabel, action) {
    const ov = $('#overlay');
    ov.className = 'bw-overlay ' + kind;
    $('#overlay-title').textContent = title;
    $('#overlay-text').textContent = text;
    $('#overlay-btn').textContent = buttonLabel || 'Cerrar';
    state.overlayAction = action || hideOverlay;
    ov.hidden = false;
  }

  function hideOverlay() {
    $('#overlay').hidden = true;
    state.overlayAction = null;
  }

  function showResult(frame) {
    const vm = frame.vm || {};
    if (vm.status === 'victoria') {
      showOverlay('victory', 'VICTORIA', `La nave sobrevivió. Puntuación final: ${frame.game?.score || 0}.`, 'Reiniciar', resetGame);
    } else if (vm.status === 'derrota') {
      showOverlay('defeat', 'DERROTA', `La nave cayó. Puntuación: ${frame.game?.score || 0}. Ajusta tu estrategia y vuelve a intentarlo.`, 'Reiniciar', resetGame);
    } else if (vm.status === 'error') {
      const e = vm.error || {};
      showOverlay('error', 'ERROR DE EJECUCIÓN', `${e.message || 'Error desconocido'}${e.line ? ' (línea ' + e.line + ')' : ''}.`, 'Reiniciar', resetGame);
    }
  }

  /* ───────── Controles y pestañas ───────── */
  function initTabs() {
    const tabs = [...document.querySelectorAll('.bw-tabs button')];
    function show(id) {
      tabs.forEach((t) => t.setAttribute('aria-selected', String(t.dataset.bwt === id)));
      document.querySelectorAll('.bw-tab-panel').forEach((p) => { p.hidden = p.id !== 'bwt-' + id; });
    }
    tabs.forEach((t) => t.addEventListener('click', () => show(t.dataset.bwt)));
    if (tabs[0]) show(tabs[0].dataset.bwt);
  }

  function saveSource() {
    try { localStorage.setItem(STORAGE_KEY, editor.getValue()); } catch (e) { /* almacenamiento no disponible */ }
  }

  function loadSource() {
    try {
      const v = localStorage.getItem(STORAGE_KEY);
      if (v && v.trim()) return v;
    } catch (e) { /* almacenamiento no disponible */ }
    return EXAMPLES.basico;
  }

  function loadExample(key) {
    editor.setValue(EXAMPLES[key] || EXAMPLES.basico);
    saveSource();
    state.compiled = false;
    state.session = false;
    state.paused = false;
    stopLoop();
    hideOverlay();
    compileOnly(true);
  }

  function markStale() {
    cancelCountdown();
    state.compiled = false;
    state.session = false;
    state.paused = false;
    state.frame = null;
    stopLoop();
    badge($('#compile-badge'), 'sin compilar');
    updateButtons();
    $('#btn-pause').textContent = 'Pausa';
  }

  function init() {
    editor = BwEditor.create({
      textarea: $('#source'),
      highlight: $('#highlight'),
      gutter: $('#gutter'),
      onInput: markStale,
      onChange: saveSource,
      onRun: startGame,
      onStep: stepGame,
      onPause: pauseToggle,
      onReset: resetGame,
    });
    editor.setValue(loadSource());

    BwRender.init($('#game'));
    initTabs();

    $('#btn-run').addEventListener('click', startGame);
    $('#btn-step').addEventListener('click', stepGame);
    $('#btn-pause').addEventListener('click', pauseToggle);
    $('#btn-reset').addEventListener('click', resetGame);
    $('#btn-focus').addEventListener('click', toggleGameFocus);
    $('#btn-view-game').addEventListener('click', openGameFocus);
    $('#focus-pause').addEventListener('click', pauseToggle);
    $('#focus-step').addEventListener('click', stepGame);
    $('#focus-reset').addEventListener('click', resetGame);
    $('#focus-close').addEventListener('click', closeGameFocus);
    $('#overlay-btn').addEventListener('click', () => { if (state.overlayAction) state.overlayAction(); });
    $('#examples').addEventListener('change', (e) => loadExample(e.target.value));
    $('#level').addEventListener('change', () => {
      state.level = Number($('#level').value) || 1;
      resetGame();
    });
    $('#speed').addEventListener('input', (e) => {
      state.speed = Number(e.target.value) || 1;
      $('#speed-out').textContent = state.speed + '×';
    });
    document.addEventListener('visibilitychange', () => {
      if (!document.hidden) return;
      if (state.counting) {
        cancelCountdown();
        state.session = false;
        state.paused = false;
        stopLoop();
        updateButtons();
      } else if (state.session && !state.paused) {
        pauseToggle();
      }
    });
    document.addEventListener('keydown', (e) => {
      if (e.key === 'Escape' && isFocusOpen()) closeGameFocus();
    });
    window.addEventListener('resize', () => {
      if (state.frame) renderFrame(state.frame);
    });

    boot();
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
  else init();
})();
