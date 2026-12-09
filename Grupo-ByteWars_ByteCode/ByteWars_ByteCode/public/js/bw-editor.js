/* Editor BWL: resaltado, números de línea, autoindentación y atajos. */
(function () {
  'use strict';

  const KEYWORDS = new Set(['START', 'END', 'SET', 'MOVE', 'SHOOT', 'SHIELD', 'WAIT', 'REPEAT', 'WHILE', 'IF', 'ELSE', 'TRUE', 'FALSE', 'AND', 'OR', 'NOT']);
  const RE = /(\/\/.*$)|(\b(?:START|END|SET|MOVE|SHOOT|SHIELD|WAIT|REPEAT|WHILE|IF|ELSE|TRUE|FALSE|AND|OR|NOT)\b)|(\b(?:enemy_ahead|enemy_left|enemy_right|random)\b)|(\b(?:UP|DOWN|LEFT|RIGHT)\b)|(\b\d+(?:\.\d+)?\b)|(&&|\|\||==|!=|<=|>=|[+\-*\/%<>!=])/gi;

  const esc = (s) => String(s).replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));

  function highlightLine(line) {
    let out = '';
    let last = 0;
    RE.lastIndex = 0;
    let m;
    while ((m = RE.exec(line)) !== null) {
      out += esc(line.slice(last, m.index));
      let cls = '';
      if (m[1]) cls = 'tok-com';
      else if (m[2]) cls = 'tok-kw';
      else if (m[3]) cls = 'tok-fn';
      else if (m[4]) cls = 'tok-dir';
      else if (m[5]) cls = 'tok-num';
      else if (m[6]) cls = 'tok-op';
      out += `<span class="${cls}">${esc(m[0])}</span>`;
      last = m.index + m[0].length;
      if (m[1]) break;
      if (RE.lastIndex === m.index) RE.lastIndex++;
    }
    out += esc(line.slice(last));
    return out || ' ';
  }

  function create(options) {
    const textarea = options.textarea;
    const highlight = options.highlight;
    const gutter = options.gutter;
    let activeLine = 0;
    let changeTimer = null;

    function render() {
      const value = textarea.value;
      const lines = value.split('\n');
      highlight.innerHTML = lines.map((line, i) => `<span class="bw-line" data-line="${i + 1}">${highlightLine(line)}</span>`).join('');
      gutter.innerHTML = lines.map((_, i) => `<span data-line="${i + 1}">${i + 1}</span>`).join('');
      if (activeLine) setActiveLine(activeLine);
      syncScroll();
    }

    function syncScroll() {
      highlight.scrollTop = textarea.scrollTop;
      highlight.scrollLeft = textarea.scrollLeft;
      gutter.scrollTop = textarea.scrollTop;
    }

    function setActiveLine(n) {
      activeLine = n || 0;
      const lines = highlight.querySelectorAll('.bw-line');
      const nums = gutter.querySelectorAll('span');
      lines.forEach((el) => el.classList.toggle('active', Number(el.dataset.line) === activeLine));
      nums.forEach((el) => el.classList.toggle('active', Number(el.dataset.line) === activeLine));
      if (activeLine && lines[activeLine - 1]) {
        const el = lines[activeLine - 1];
        const top = el.offsetTop;
        const view = textarea.scrollTop;
        const height = textarea.clientHeight;
        if (top < view || top > view + height - 24) textarea.scrollTop = Math.max(0, top - height / 2);
        syncScroll();
      }
    }

    function insertText(text) {
      const start = textarea.selectionStart;
      const end = textarea.selectionEnd;
      textarea.setRangeText(text, start, end, 'end');
      textarea.dispatchEvent(new Event('input', { bubbles: true }));
    }

    function onKeyDown(e) {
      if (e.key === 'Tab') {
        e.preventDefault();
        insertText('  ');
        return;
      }
      if (e.key === 'Enter' && !e.ctrlKey && !e.metaKey) {
        const value = textarea.value;
        const start = textarea.selectionStart;
        const lineStart = value.lastIndexOf('\n', start - 1) + 1;
        const before = value.slice(lineStart, start);
        const indent = (before.match(/^[ \t]*/) || [''])[0];
        const opens = /\{\s*$/.test(before);
        const next = value.slice(textarea.selectionEnd);
        if (opens) {
          e.preventDefault();
          insertText('\n' + indent + '  ');
          return;
        }
        if (/^\s*\}/.test(next) && before.trim() === '') {
          e.preventDefault();
          const dedent = indent.length >= 2 ? indent.slice(2) : '';
          insertText('\n' + dedent);
          return;
        }
      }
      if ((e.ctrlKey || e.metaKey) && e.key === 'Enter') {
        e.preventDefault();
        if (options.onRun) options.onRun();
      } else if (e.key === 'F8') {
        e.preventDefault();
        if (options.onStep) options.onStep();
      } else if (e.key === 'F5') {
        e.preventDefault();
        if (options.onPause) options.onPause();
      } else if ((e.ctrlKey || e.metaKey) && (e.key === 'r' || e.key === 'R')) {
        e.preventDefault();
        if (options.onReset) options.onReset();
      }
    }

    textarea.addEventListener('input', () => {
      render();
      if (options.onInput) options.onInput(textarea.value);
      if (options.onChange) {
        clearTimeout(changeTimer);
        changeTimer = setTimeout(() => options.onChange(textarea.value), 180);
      }
    });
    textarea.addEventListener('scroll', syncScroll);
    textarea.addEventListener('keydown', onKeyDown);
    window.addEventListener('resize', render);

    function setValue(v) {
      textarea.value = v;
      activeLine = 0;
      render();
      textarea.scrollTop = 0;
      textarea.scrollLeft = 0;
      syncScroll();
    }

    render();

    return {
      getValue: () => textarea.value,
      setValue,
      render,
      setActiveLine,
      focus: () => textarea.focus(),
      syncScroll,
    };
  }

  window.BwEditor = { create };
})();
