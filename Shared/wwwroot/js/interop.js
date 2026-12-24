// Minimal interop for the things C# cannot do on its own: talk to the
// browser's localStorage API, and read OS-level media-query preferences.
// No app logic lives here — see Services/*.cs.
window.mealAppStorage = {
  get: (key) => window.localStorage.getItem(key),
  set: (key, value) => window.localStorage.setItem(key, value),
  remove: (key) => window.localStorage.removeItem(key),
};

window.mealAppInterop = {
  // navigator.clipboard is missing in some app web views (it needs a "secure"
  // page), so fall back to selecting a hidden field. Returns true on success.
  copyText: async (text) => {
    try {
      if (navigator.clipboard) { await navigator.clipboard.writeText(text); return true; }
    } catch { /* fall through */ }
    const el = document.createElement("textarea");
    el.value = text;
    el.readOnly = true;
    el.style.cssText = "position:fixed;top:0;opacity:0;font-size:16px";
    document.body.appendChild(el);
    el.select();
    el.setSelectionRange(0, text.length);
    let ok = false;
    try { ok = document.execCommand("copy"); } catch { /* not supported */ }
    el.remove();
    return ok;
  },
  // Tells the app when it returns to the foreground after a minute or more.
  onResume: (dotnet) => {
    let hiddenAt = 0;
    document.addEventListener("visibilitychange", () => {
      if (document.hidden) { hiddenAt = Date.now(); return; }
      if (hiddenAt && Date.now() - hiddenAt > 60000) dotnet.invokeMethodAsync("OnAppResumed");
      hiddenAt = 0;
    });
  },
  prefersReducedMotion: () => window.matchMedia("(prefers-reduced-motion: reduce)").matches,
  scrollToTop: () => window.scrollTo(0, 0),
  scrollToId: (id) => document.getElementById(id)?.scrollIntoView({ behavior: "smooth", block: "start" }),
};
