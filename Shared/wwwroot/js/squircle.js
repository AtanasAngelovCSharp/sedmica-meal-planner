// Squircle corners for web views without CSS corner-shape (Safari / iOS).
// Takes the border-radius from style.css and cuts the element to the curve
// |x|^4 + |y|^4 = 1, the same one as "corner-shape: squircle". Only looks: with
// this file missing, the app simply has ordinary round corners.
(function () {
  if (window.CSS && CSS.supports && CSS.supports("corner-shape", "squircle")) return;
  if (!window.ResizeObserver) return;

  const SELECTOR = [
    "week-nav", "data-source-bar", "day-pick", "meal-hero", "meal-hero-label", "meal-row", "meal-row-thumb",
    "meal-hero .meal-remove", "macro-stat", "btn-soft", "auth-btn-primary", "book-choose-btn", "delete-account-confirm",
    "logout-btn", "copy-btn", "pantry-form-save", "pantry-form-cancel", "confirm-danger", "auth-input", "pantry-input",
    "instructions-input", "auth-error", "auth-info", "shop-progress", "shop-bar", "shop-row .check", "empty-card",
    "pantry-slot", "fridge-card", "fridge-thumb", "recommend-match", "recipe-filter-chip", "profile-language-chip",
    "view-toggle", "recipe-list-tile", "recipe-list-photo", "favorite-star", "recipe-edit-btn", "recipe-share-btn",
    "recipe-delete-btn", "share-banner", "recipe-book-form", "ingredient-chip", "photo-upload-thumb",
    "photo-upload-placeholder", "modal-close", "detail-page", "detail-body", "macros-modal-page", "picker-page",
    "confirm-card", "confirm-dialog", "credits-thumb", "book-spread", "book-leaf-face", "book-nav-arrow", "profile-card",
    "auth-card", "language-option", "onboarding-choice", "promo-group", "bottom-nav", "nav-btn",
  ].map((c) => "." + c).join(",");

  const STEPS = 12;
  function path(w, h, radii) {
    const max = Math.min(w, h) / 2;
    const points = [];
    // Corners clockwise from top right: [centre side x, centre side y, radius]
    const corners = [[1, 0, radii[1]], [1, 1, radii[2]], [0, 1, radii[3]], [0, 0, radii[0]]];
    corners.forEach(([right, bottom, radius], c) => {
      const r = Math.min(radius, max);
      const cx = right ? w - r : r, cy = bottom ? h - r : r;
      for (let i = 0; i <= (r ? STEPS : 0); i++) {
        const a = r ? (c + i / STEPS) * Math.PI / 2 : (c + 0.5) * Math.PI / 2;
        const s = Math.sin(a), k = -Math.cos(a);
        points.push((cx + Math.sign(s) * Math.sqrt(Math.abs(s)) * r).toFixed(2) + " " +
                    (cy + Math.sign(k) * Math.sqrt(Math.abs(k)) * r).toFixed(2));
      }
    });
    return 'path("M' + points.join("L") + 'Z")';
  }

  function cut(el) {
    const w = el.offsetWidth, h = el.offsetHeight;
    if (!w || !h) return;
    el.style.borderRadius = ""; // back to the value from style.css
    const st = getComputedStyle(el);
    const radii = [st.borderTopLeftRadius, st.borderTopRightRadius, st.borderBottomRightRadius, st.borderBottomLeftRadius]
      .map((v) => parseFloat(v) || 0);
    el.style.clipPath = radii.some((r) => r) ? path(w, h, radii) : "";
    // The ordinary round corner lies inside the squircle and would win.
    el.style.borderRadius = "0";
  }

  const seen = new WeakSet();
  const sizes = new ResizeObserver((entries) => entries.forEach((e) => cut(e.target)));
  function scan() {
    document.querySelectorAll(SELECTOR).forEach((el) => {
      if (seen.has(el)) return;
      seen.add(el);
      cut(el); // now, so it never paints with ordinary corners first
      sizes.observe(el);
    });
  }
  // Runs before the next paint, once per batch of changes.
  new MutationObserver(scan).observe(document.documentElement, { childList: true, subtree: true });
  scan();
  // A stylesheet that arrives later, or an iPad window resize, can change radii.
  window.addEventListener("load", () => document.querySelectorAll(SELECTOR).forEach(cut));
})();
