(function () {
  'use strict';

  /* ---------- Toasts ---------- */
  var toastStyles = {
    success: 'border-primary bg-primary-light text-primary-dark',
    error: 'border-danger bg-red-50 text-danger',
    warning: 'border-warning bg-amber-50 text-warning'
  };

  function showToast(message, type) {
    var root = document.getElementById('toast-root');
    if (!root || !message) return;

    var el = document.createElement('div');
    el.setAttribute('role', 'status');
    el.className = 'pointer-events-auto translate-x-full rounded-lg border-l-4 px-4 py-3 text-sm font-medium shadow-lg transition-all duration-300 ' +
      (toastStyles[type] || toastStyles.success);
    el.textContent = message;
    root.appendChild(el);

    void el.offsetWidth;
    el.classList.remove('translate-x-full');

    setTimeout(function () {
      el.classList.add('translate-x-full', 'opacity-0');
      setTimeout(function () { el.remove(); }, 300);
    }, 4000);
  }

  var toastRoot = document.getElementById('toast-root');
  if (toastRoot && toastRoot.dataset.message) {
    showToast(toastRoot.dataset.message, toastRoot.dataset.type);
  }

  /* ---------- Cart badge ---------- */
  function updateCartBadge(count, animate) {
    var badge = document.getElementById('cart-count');
    if (!badge) return;

    badge.textContent = count;
    badge.classList.toggle('hidden', count <= 0);
    badge.classList.toggle('inline-flex', count > 0);

    if (animate && count > 0) {
      badge.classList.remove('animate-bounce-once');
      void badge.offsetWidth;
      badge.classList.add('animate-bounce-once');
    }
  }

  /* ---------- Page loader bar ---------- */
  var loader = document.getElementById('page-loader');

  function startLoader() {
    if (!loader) return;
    loader.classList.remove('hidden');
    loader.classList.add('animate-loader');
  }

  function stopLoader() {
    if (!loader) return;
    loader.classList.add('hidden');
    loader.classList.remove('animate-loader');
  }

  document.addEventListener('click', function (e) {
    var a = e.target.closest('a[href]');
    if (!a || e.defaultPrevented || e.button !== 0) return;
    if (e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
    if ((a.target && a.target !== '_self') || a.hasAttribute('download')) return;

    var url = new URL(a.href, location.href);
    if (url.origin !== location.origin) return;
    if (url.pathname === location.pathname && url.search === location.search) return;

    startLoader();
  });

  /* ---------- Loading buttons: <button data-loading-btn> ---------- */
  function setLoading(btn) {
    if (btn.disabled) return;
    btn.dataset.originalHtml = btn.innerHTML;
    btn.disabled = true;
    btn.innerHTML = '<span class="mr-2 inline-block h-4 w-4 animate-spin rounded-full border-2 border-white border-t-transparent align-middle"></span>Please wait...';
  }

  function resetLoadingButtons() {
    document.querySelectorAll('[data-loading-btn]').forEach(function (btn) {
      if (btn.dataset.originalHtml !== undefined) {
        btn.innerHTML = btn.dataset.originalHtml;
        delete btn.dataset.originalHtml;
      }
      btn.disabled = false;
    });
  }

  document.addEventListener('submit', function (e) {
    var form = e.target;
    // Wait until every submit handler (e.g. client-side validation) has run.
    setTimeout(function () {
      if (e.defaultPrevented) return;
      form.querySelectorAll('[data-loading-btn]').forEach(setLoading);
      startLoader();
    }, 0);
  });

  // Back/forward cache restores the page as it was left, so undo loading state.
  window.addEventListener('pageshow', function () {
    stopLoader();
    resetLoadingButtons();
  });

  /* ---------- Mobile menu ---------- */
  document.querySelectorAll('[data-menu-toggle]').forEach(function (btn) {
    btn.addEventListener('click', function () {
      var menu = document.getElementById(btn.getAttribute('aria-controls'));
      if (!menu) return;
      var isOpen = menu.classList.toggle('hidden') === false;
      btn.setAttribute('aria-expanded', String(isOpen));
    });
  });

  /* ---------- Dropdown menus: <div data-dropdown> with [data-dropdown-toggle] and [data-dropdown-menu] ---------- */
  function closeDropdowns(except) {
    document.querySelectorAll('[data-dropdown]').forEach(function (dd) {
      if (dd === except) return;
      var menu = dd.querySelector('[data-dropdown-menu]');
      var toggle = dd.querySelector('[data-dropdown-toggle]');
      if (menu) menu.classList.add('hidden');
      if (toggle) toggle.setAttribute('aria-expanded', 'false');
    });
  }

  document.addEventListener('click', function (e) {
    var toggle = e.target.closest('[data-dropdown-toggle]');
    if (!toggle) { closeDropdowns(null); return; }
    var dd = toggle.closest('[data-dropdown]');
    var menu = dd.querySelector('[data-dropdown-menu]');
    closeDropdowns(dd);
    var open = menu.classList.toggle('hidden') === false;
    toggle.setAttribute('aria-expanded', String(open));
  });

  document.addEventListener('keydown', function (e) {
    if (e.key !== 'Escape') return;
    var openToggle = document.querySelector('[data-dropdown-toggle][aria-expanded="true"]');
    closeDropdowns(null);
    if (openToggle) openToggle.focus();
  });

  window.GroceryMart = { toast: showToast, updateCartBadge: updateCartBadge };
})();

/* ---------- Confirm popup: <form data-confirm="Question?"> (markup lives in _ConfirmModal.cshtml) ---------- */
(function () {
  var modal = document.getElementById('confirm-modal');
  if (!modal) return;
  var titleEl = document.getElementById('confirm-title');
  var msgEl = document.getElementById('confirm-message');
  var iconEl = document.getElementById('confirm-icon');
  var okBtn = document.getElementById('confirm-ok');
  var cancelBtn = document.getElementById('confirm-cancel');
  var pending = null;        // { form, submitter, opener }

  var TONES = {
    danger:  { ok: 'bg-danger hover:bg-red-700', icon: 'bg-red-50 text-danger', glyph: '!' },
    primary: { ok: 'bg-primary hover:bg-primary-dark', icon: 'bg-primary-light text-primary', glyph: '?' }
  };

  function open(form, submitter) {
    var tone = TONES[form.dataset.confirmTone] || TONES.primary;
    titleEl.textContent = form.dataset.confirmTitle || 'Are you sure?';
    msgEl.textContent = form.dataset.confirm;                         // textContent: the text can never inject HTML
    okBtn.textContent = form.dataset.confirmButton || 'Confirm';
    okBtn.className = 'rounded-lg px-4 py-2.5 text-sm font-semibold text-white transition ' + tone.ok;
    iconEl.className = 'mb-4 flex h-11 w-11 items-center justify-center rounded-full text-xl font-bold ' + tone.icon;
    iconEl.textContent = tone.glyph;
    pending = { form: form, submitter: submitter || null, opener: document.activeElement };
    modal.classList.remove('hidden');
    modal.classList.add('flex');
    modal.setAttribute('aria-hidden', 'false');
    document.body.classList.add('overflow-hidden');
    cancelBtn.focus();                                                // the safe choice has the focus
  }

  function close() {
    modal.classList.add('hidden');
    modal.classList.remove('flex');
    modal.setAttribute('aria-hidden', 'true');
    document.body.classList.remove('overflow-hidden');
    if (pending && pending.opener && pending.opener.focus) pending.opener.focus();
    var p = pending; pending = null; return p;
  }

  // Capture phase: runs before the loading-spinner handler, so a cancelled popup leaves no spinner behind.
  document.addEventListener('submit', function (e) {
    var form = e.target;
    if (!form.dataset || !form.dataset.confirm) return;
    if (form.dataset.confirmed === '1') { delete form.dataset.confirmed; return; }
    e.preventDefault();
    open(form, e.submitter);
  }, true);

  okBtn.addEventListener('click', function () {
    var p = close();
    if (!p) return;
    p.form.dataset.confirmed = '1';
    if (p.form.requestSubmit) p.form.requestSubmit(p.submitter); else p.form.submit();
  });
  cancelBtn.addEventListener('click', close);
  modal.addEventListener('mousedown', function (e) { if (e.target === modal) close(); });   // click on the dark backdrop

  document.addEventListener('keydown', function (e) {
    if (!pending) return;
    if (e.key === 'Escape') { e.preventDefault(); close(); return; }
    if (e.key === 'Tab') {                                            // keep Tab inside the dialog
      var items = [cancelBtn, okBtn], i = items.indexOf(document.activeElement);
      e.preventDefault();
      items[(i + (e.shiftKey ? -1 : 1) + items.length) % items.length].focus();
    }
  });
})();
