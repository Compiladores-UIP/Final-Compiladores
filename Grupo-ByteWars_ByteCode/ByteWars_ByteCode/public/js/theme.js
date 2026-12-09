/* Cambio de tema claro/oscuro para el portal BYTE WARS.
 * La preferencia se guarda en localStorage; si no existe, se usa la del sistema.
 */
(function () {
  'use strict';
  var KEY = 'bytewars.theme.v1';
  var root = document.documentElement;

  function isLight() {
    return root.dataset.theme === 'light';
  }

  function themeButton() {
    return document.getElementById('theme-toggle');
  }

  function apply(theme, persist) {
    var t = theme === 'light' ? 'light' : 'dark';
    root.dataset.theme = t;
    if (persist) {
      try { localStorage.setItem(KEY, t); } catch (e) { /* almacenamiento no disponible */ }
    }
    var b = themeButton();
    if (b) {
      b.textContent = t === 'light' ? '☾' : '☀';
      var label = t === 'light' ? 'Cambiar a modo oscuro' : 'Cambiar a modo claro';
      b.setAttribute('aria-label', label);
      b.setAttribute('title', label);
    }
    var meta = document.querySelector('meta[name="theme-color"]');
    if (meta) meta.setAttribute('content', t === 'light' ? '#f2f6fc' : '#050d1b');
  }

  function toggle() {
    apply(isLight() ? 'dark' : 'light', true);
  }

  function init() {
    var b = themeButton();
    if (b) b.addEventListener('click', toggle);
    apply(isLight() ? 'light' : 'dark', false);
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
  else init();

  window.BwTheme = { apply: apply, toggle: toggle, isLight: isLight };
})();
