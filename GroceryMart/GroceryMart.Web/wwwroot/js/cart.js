(function () {
  'use strict';

  var gm = window.GroceryMart || {};

  function csrfToken() {
    var m = document.querySelector('meta[name="csrf-token"]');
    return m ? m.content : '';
  }

  // POST a form-encoded body to the cart endpoints and return the parsed JSON.
  // Throws if the server did not answer with JSON (for example an admin being redirected to Access Denied).
  function postCart(url, data) {
    return fetch(url, {
      method: 'POST',
      credentials: 'same-origin',
      headers: {
        'RequestVerificationToken': csrfToken(),          // the anti-forgery check reads this header
        'Content-Type': 'application/x-www-form-urlencoded',
        'X-Requested-With': 'XMLHttpRequest'
      },
      body: new URLSearchParams(data)
    }).then(function (res) {
      var isJson = (res.headers.get('content-type') || '').indexOf('application/json') !== -1;
      if (res.redirected || !res.ok || !isJson) {
        throw new Error(res.status === 400 ? 'Please refresh the page and try again.' : 'Cart is not available for this account.');
      }
      return res.json();
    });
  }

  function formatMoney(text) { return '₹' + text; }

  /* ---------- "Add" buttons on product cards ---------- */
  document.addEventListener('click', function (e) {
    var btn = e.target.closest('[data-add-to-cart]');
    if (!btn || btn.disabled) return;

    var original = btn.textContent;
    btn.disabled = true;
    btn.textContent = 'Adding...';

    postCart('/Cart/Add', { productId: btn.dataset.productId, quantity: 1 })
      .then(function (r) {
        if (gm.updateCartBadge) gm.updateCartBadge(r.count, r.success);
        if (gm.toast) gm.toast(r.message, r.success ? 'success' : 'warning');
      })
      .catch(function (err) { if (gm.toast) gm.toast(err.message, 'error'); })
      .finally(function () { btn.disabled = false; btn.textContent = original; });
  });

  /* ---------- Cart page: + / - / remove ---------- */
  var page = document.getElementById('cart-page');
  if (!page) return;

  function row(productId) { return page.querySelector('[data-item-row="' + productId + '"]'); }

  function applyResult(productId, r) {
    if (gm.updateCartBadge) gm.updateCartBadge(r.count, false);

    var el = row(productId);
    if (r.success && el) {
      if (r.quantity === 0) {
        el.remove();
        if (!page.querySelector('[data-item-row]')) { location.reload(); return; }   // cart is now empty
      } else {
        el.querySelector('[data-qty]').textContent = r.quantity;
        el.querySelector('[data-line-total]').textContent = formatMoney(r.lineTotal);
        el.dataset.qty = r.quantity;
      }
    }
    page.querySelectorAll('[data-subtotal]').forEach(function (s) { s.textContent = formatMoney(r.subtotal); });
    page.querySelectorAll('[data-item-count]').forEach(function (s) { s.textContent = r.count; });

    if (r.message && gm.toast) {
      gm.toast(r.message, r.success ? 'success' : 'warning');
    }
  }

  function setBusy(el, busy) {
    el.querySelectorAll('button').forEach(function (b) { b.disabled = busy; });
    el.classList.toggle('opacity-60', busy);
  }

  page.addEventListener('click', function (e) {
    var step = e.target.closest('[data-qty-delta]');
    var remove = e.target.closest('[data-remove]');
    var target = step || remove;
    if (!target) return;

    var itemRow = target.closest('[data-item-row]');
    var productId = itemRow.dataset.itemRow;
    setBusy(itemRow, true);

    var request = remove
      ? postCart('/Cart/Remove', { productId: productId })
      : postCart('/Cart/Update', { productId: productId, quantity: parseInt(itemRow.dataset.qty, 10) + parseInt(step.dataset.qtyDelta, 10) });

    request
      .then(function (r) { applyResult(productId, r); })
      .catch(function (err) { if (gm.toast) gm.toast(err.message, 'error'); })
      .finally(function () { if (document.body.contains(itemRow)) setBusy(itemRow, false); });
  });
})();
