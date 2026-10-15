// Browser helpers the Blazor components call through JS interop: storage, theme stylesheet swap, media
// queries, sizes, focus and document-level keyboard/pointer listeners. Business logic stays in C#.
window.salesApp = (() => {
  const store = (kind) => (kind === 'browser' ? window.localStorage : window.sessionStorage);

  // Storage: every call is guarded, because storage can be unavailable (private mode, blocked site data).
  function storageGet(kind, key) {
    try { return store(kind).getItem(key); } catch { return null; }
  }
  function storageSet(kind, key, value) {
    try { store(kind).setItem(key, value); return true; } catch { return false; }
  }
  function storageRemove(kind, key) {
    try { store(kind).removeItem(key); } catch { /* storage unavailable */ }
  }
  /** Removes keys that start with `prefix` other than `keep` (stale-dataset invalidation). */
  function storageRemoveOthers(kind, prefix, keep) {
    try {
      const s = store(kind);
      for (let i = s.length - 1; i >= 0; i--) { const k = s.key(i); if (k && k.startsWith(prefix) && k !== keep) s.removeItem(k); }
    } catch { /* storage unavailable */ }
  }

  // Theme: Syncfusion's Blazor theme ships light and dark as two files, so the link's href is swapped; the
  // app tokens follow data-theme on <html>. The new sheet loads before the old one is dropped (no flash).
  const THEME_HREF = { light: '_content/Syncfusion.Blazor.Themes/tailwind3.css', dark: '_content/Syncfusion.Blazor.Themes/tailwind3-dark.css' };
  function currentTheme() { return document.documentElement.dataset.theme === 'dark' ? 'dark' : 'light'; }
  function applyTheme(theme) {
    const root = document.documentElement;
    root.dataset.theme = theme;
    root.classList.toggle('e-dark-mode', theme === 'dark');
    try { localStorage.setItem('oexl-theme', theme); } catch { /* storage unavailable */ }
    const old = document.getElementById('sf-theme');
    const href = THEME_HREF[theme];
    if (!old || old.getAttribute('href') === href) return Promise.resolve();
    return new Promise((resolve) => {
      const next = old.cloneNode();
      next.removeAttribute('id');
      next.setAttribute('href', href);
      const done = () => { old.remove(); next.id = 'sf-theme'; resolve(); };
      next.addEventListener('load', done, { once: true });
      next.addEventListener('error', done, { once: true });
      old.after(next);
    });
  }
  function readToken(name) { return getComputedStyle(document.documentElement).getPropertyValue(name).trim(); }

  // Media queries: the component is told now and on every change.
  const watchers = new Map();
  let nextWatch = 1;
  function watchMedia(query, dotnet, method) {
    const media = window.matchMedia(query);
    const notify = () => dotnet.invokeMethodAsync(method, media.matches);
    // Some engines skip the change event under size emulation or zoom; a resize listener keeps step either way.
    let last = media.matches;
    const onResize = () => { if (media.matches !== last) { last = media.matches; notify(); } };
    const onChange = () => { last = media.matches; notify(); };
    media.addEventListener('change', onChange);
    window.addEventListener('resize', onResize);
    const id = nextWatch++;
    watchers.set(id, () => { media.removeEventListener('change', onChange); window.removeEventListener('resize', onResize); });
    return { id, matches: media.matches };
  }
  function matches(query) { return window.matchMedia(query).matches; }
  function unwatch(id) { watchers.get(id)?.(); watchers.delete(id); }

  // Size of an element, reported now and whenever it changes (Dashboard Layout cell ratio).
  function observeWidth(element, dotnet, method) {
    if (!element) return 0;
    let frame = 0;
    const ro = new ResizeObserver(() => {
      cancelAnimationFrame(frame);
      frame = requestAnimationFrame(() => { if (element.clientWidth) dotnet.invokeMethodAsync(method, element.clientWidth); });
    });
    ro.observe(element);
    const id = nextWatch++;
    watchers.set(id, () => { ro.disconnect(); cancelAnimationFrame(frame); });
    return id;
  }

  // Charts and the Dashboard Layout re-measure only on a window resize. Docking the navigation changes the
  // content width without one, so announce it once the width transition has finished.
  function resizeAfterTransition(selector) {
    const el = document.querySelector(selector);
    let done = false;
    const announce = () => { if (done) return; done = true; window.dispatchEvent(new Event('resize')); };
    const onEnd = (e) => { if (e.target === el && e.propertyName === 'margin-left') announce(); };
    el?.addEventListener('transitionend', onEnd);
    setTimeout(() => { el?.removeEventListener('transitionend', onEnd); announce(); }, 400); // reduced motion: no transition
  }
  function dispatchResize() { window.dispatchEvent(new Event('resize')); }

  function focus(selector) { const el = document.querySelector(selector); if (el) { el.focus(); return true; } return false; }
  /** Focuses the first match once it exists (a timer, not animation frames, which pause in hidden pages). */
  function focusWhenReady(selector, tries = 40) {
    const attempt = (n) => { const el = document.querySelector(selector); if (el) el.focus(); else if (n > 0) setTimeout(() => attempt(n - 1), 100); };
    setTimeout(() => attempt(tries), 50);
  }

  // Narrow navigation drawer: Escape and an outside click close it.
  function drawerListeners(dotnet, sidebarId, buttonId) {
    const onKey = (e) => { if (e.key === 'Escape') dotnet.invokeMethodAsync('CloseDrawerFromJs', true); };
    const onPointer = (e) => {
      const t = e.target;
      if (!(t instanceof Node)) return;
      if (document.getElementById(sidebarId)?.contains(t) || document.getElementById(buttonId)?.contains(t)) return;
      dotnet.invokeMethodAsync('CloseDrawerFromJs', false);
    };
    document.addEventListener('keydown', onKey);
    document.addEventListener('mousedown', onPointer);
    document.addEventListener('touchstart', onPointer);
    const id = nextWatch++;
    watchers.set(id, () => { document.removeEventListener('keydown', onKey); document.removeEventListener('mousedown', onPointer); document.removeEventListener('touchstart', onPointer); });
    return id;
  }

  // AI Assist: Escape closes the panel from anywhere, unless something on top of it (a dialog, a popup
  // list) is open; the button's name and state follow the panel.
  function escapeListener(dotnet, method) {
    const onKey = (e) => {
      if (e.key !== 'Escape' || e.defaultPrevented) return;
      if (document.querySelector('.e-dialog.e-popup-open, .e-popup.e-popup-open')) return;
      dotnet.invokeMethodAsync(method);
    };
    document.addEventListener('keydown', onKey);
    const id = nextWatch++;
    watchers.set(id, () => document.removeEventListener('keydown', onKey));
    return id;
  }
  function setAttributes(id, attrs) {
    const el = document.getElementById(id);
    if (!el) return;
    for (const [k, v] of Object.entries(attrs)) el.setAttribute(k, v);
  }
  function setText(selector, text) { const el = document.querySelector(selector); if (el) el.textContent = text; }
  /** Sets the text once the element exists (popups render after the open event). */
  function setTextWhenReady(selector, text, tries = 20) {
    const attempt = (n) => { const el = document.querySelector(selector); if (el) el.textContent = text; else if (n > 0) setTimeout(() => attempt(n - 1), 50); };
    attempt(tries);
  }
  function hideEmptyEditorRow(formSelector) {
    const form = document.querySelector(formSelector);
    const row = form?.querySelector('input[name=""], input:not([name])')?.closest('tr');
    if (row) row.hidden = true;
  }
  function setTitle(title) { document.title = title; }
  /** Removes the startup screen after the next paint, so what it covered has laid out first. */
  function removeBoot() {
    requestAnimationFrame(() => requestAnimationFrame(() => document.getElementById('app-boot')?.remove()));
  }

  return {
    storageGet, storageSet, storageRemove, storageRemoveOthers,
    currentTheme, applyTheme, readToken,
    watchMedia, matches, unwatch, observeWidth, resizeAfterTransition, dispatchResize,
    focus, focusWhenReady, drawerListeners, escapeListener, setAttributes, setText, setTextWhenReady, hideEmptyEditorRow, setTitle, removeBoot
  };
})();
