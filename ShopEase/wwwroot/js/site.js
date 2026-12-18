/* ShopEase interactions: add-to-cart, steppers, cart updates, coupons, dialogs, toasts. */
(function () {
  'use strict';

  var csrf = (document.querySelector('meta[name="csrf"]') || {}).content || '';
  var $ = function (s, r) { return (r || document).querySelector(s); };
  var $$ = function (s, r) { return Array.prototype.slice.call((r || document).querySelectorAll(s)); };

  /* ---------- toasts ---------- */
  function toast(message, type, action) {
    var box = $('#toasts');
    if (!box) return;
    var el = document.createElement('div');
    el.className = 'toast toast-' + (type || 'success');
    el.setAttribute('role', 'status');
    var text = document.createElement('span');
    text.className = 'toast-text';
    text.textContent = message;
    if (action) {
      var a = document.createElement('a');
      a.href = action.href; a.textContent = action.label;
      text.appendChild(a);
    }
    var close = document.createElement('button');
    close.type = 'button'; close.className = 'toast-close'; close.setAttribute('aria-label', 'Dismiss'); close.textContent = '×';
    el.appendChild(text); el.appendChild(close);
    box.appendChild(el);
    watchToast(el);
  }
  function watchToast(el) {
    var gone = false;
    function dismiss() {
      if (gone) return; gone = true;
      el.classList.add('leaving');
      setTimeout(function () { el.remove(); }, 260);
    }
    var btn = $('.toast-close', el);
    if (btn) btn.addEventListener('click', dismiss);
    setTimeout(dismiss, el.classList.contains('toast-error') ? 8000 : 5500);
  }
  $$('#toasts .toast').forEach(watchToast);

  /* ---------- fetch helper ---------- */
  function post(url, data) {
    var body = new URLSearchParams();
    Object.keys(data || {}).forEach(function (k) { if (data[k] !== undefined && data[k] !== null) body.append(k, data[k]); });
    return fetch(url, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8',
        'X-Requested-With': 'XMLHttpRequest',
        'RequestVerificationToken': csrf
      },
      body: body,
      credentials: 'same-origin'
    }).then(function (r) {
      if (r.redirected && r.url.indexOf('/Account/Login') !== -1) { window.location.href = r.url; return Promise.reject(new Error('login')); }
      return r.json();
    });
  }

  /* ---------- cart badge ---------- */
  function setBadge(count) {
    $$('.cart-badge').forEach(function (b) {
      b.textContent = count;
      b.setAttribute('data-cart-count', count);
      b.classList.toggle('is-empty', !count);
      b.classList.remove('bump'); void b.offsetWidth; b.classList.add('bump');
    });
  }

  /* ---------- add to cart (product cards + product page) ---------- */
  document.addEventListener('submit', function (e) {
    var form = e.target;
    if (!form.classList || !form.classList.contains('js-add-to-cart')) return;
    var submitter = e.submitter;
    if (submitter && !submitter.hasAttribute('data-cart-add')) return;   // e.g. "Place order" submits normally
    e.preventDefault();
    var btn = submitter || $('[data-cart-add]', form);
    var original = btn ? btn.textContent : '';
    if (btn) { btn.disabled = true; btn.textContent = 'Adding…'; }
    var data = {};
    $$('input[name]', form).forEach(function (i) { data[i.name] = i.value; });
      var url = (submitter && submitter.getAttribute('formaction')) || form.action;
    post(url, data).then(function (res) {
      if (res.requiresLogin) { toast(res.message, 'info'); setTimeout(function () { window.location.href = res.loginUrl; }, 900); return; }
      if (res.success) {
        setBadge(res.cartCount);
        toast(res.message, 'success', { href: '/Cart', label: 'View cart' });
      } else {
        toast(res.message, 'error');
      }
    }).catch(function (err) { if (err.message !== 'login') toast('Could not reach the shop. Check your connection and try again.', 'error'); })
      .then(function () { if (btn) { btn.disabled = false; btn.textContent = original; } });
  });

  /* ---------- quantity steppers ---------- */
  function clampQty(input, max) {
    var v = parseInt(input.value, 10);
    if (isNaN(v) || v < 1) v = 1;
    if (max && v > max) v = max;
    input.value = v; return v;
  }
  document.addEventListener('click', function (e) {
    var step = e.target.closest('[data-step]');
    if (!step) return;
    var box = step.closest('.stepper');
    if (!box) return;
    var input = $('input', box);
    var max = parseInt(box.getAttribute('data-max'), 10) || 0;
    var current = parseInt(input.value, 10) || 1;
    var next = current + parseInt(step.getAttribute('data-step'), 10);
    if (max && next > max) { toast('Only ' + max + ' in stock.', 'info'); next = max; }
    input.value = Math.max(1, next);
    input.dispatchEvent(new Event('change', { bubbles: true }));
  });
  $$('[data-stepper] input').forEach(function (i) {
    i.addEventListener('change', function () { clampQty(i, parseInt(i.closest('.stepper').getAttribute('data-max'), 10)); });
  });

  /* ---------- cart page ---------- */
  function applyTotals(d) {
    var map = { subtotal: d.subtotal, shipping: d.shipping, total: d.total };
    Object.keys(map).forEach(function (k) { $$('[data-sum="' + k + '"]').forEach(function (el) { el.textContent = map[k]; }); });
    $$('[data-sum="discount"]').forEach(function (el) { el.textContent = '−' + d.discount; });
    $$('[data-discount-row]').forEach(function (row) { row.classList.toggle('hidden', !d.hasDiscount); });
    $$('[data-coupon-tag]').forEach(function (t) { t.textContent = d.coupon || ''; });
  }
  function showEmptyCart() {
    var c = $('#cart-content'), e = $('#cart-empty');
    if (c) c.classList.add('hidden');
    if (e) e.classList.remove('hidden');
  }
  var timers = {};
  $$('[data-cart-stepper] input').forEach(function (input) {
    var box = input.closest('[data-cart-stepper]');
    var id = box.getAttribute('data-item');
    var max = parseInt(box.getAttribute('data-max'), 10);
    input.addEventListener('change', function () {
      var qty = clampQty(input, max);
      clearTimeout(timers[id]);
      timers[id] = setTimeout(function () {
        post('/Cart/Update', { itemId: id, quantity: qty }).then(function (d) {
          if (!d.success) toast(d.message, 'error');
          if (d.quantity) input.value = d.quantity;
          if (d.itemSubtotal) { var line = $('[data-line="' + id + '"]'); if (line) line.textContent = d.itemSubtotal; }
          applyTotals(d); setBadge(d.cartCount);
        }).catch(function () { toast('Could not update the cart.', 'error'); });
      }, 250);
    });
  });
  document.addEventListener('click', function (e) {
    var btn = e.target.closest('[data-remove]');
    if (!btn) return;
    var id = btn.getAttribute('data-remove');
    var row = btn.closest('.cart-item');
    btn.disabled = true;
    post('/Cart/Remove', { itemId: id }).then(function (d) {
      if (!d.success) { toast(d.message, 'error'); btn.disabled = false; return; }
      row.classList.add('removing');
      setTimeout(function () { row.remove(); if (d.empty) showEmptyCart(); }, 220);
      applyTotals(d); setBadge(d.cartCount);
      toast(d.message, 'success');
    }).catch(function () { toast('Could not remove the item.', 'error'); btn.disabled = false; });
  });

  function couponMessage(el, ok, text) { if (!el) return; el.textContent = text; el.className = 'coupon-msg ' + (ok ? 'ok' : 'bad'); }
  var couponForm = $('#coupon-form');
  if (couponForm) couponForm.addEventListener('submit', function (e) {
    e.preventDefault();
    post('/Cart/ApplyCoupon', { code: $('#coupon-code').value }).then(function (d) {
      couponMessage($('#coupon-msg'), d.success, d.message);
      applyTotals(d);
    }).catch(function () { couponMessage($('#coupon-msg'), false, 'Could not check the coupon.'); });
  });

  /* ---------- checkout ---------- */
  var promoBtn = $('#promo-apply');
  if (promoBtn) promoBtn.addEventListener('click', function () {
    post('/Orders/ApplyPromo', { code: $('#promo-input').value }).then(function (d) {
      couponMessage($('#promo-msg'), d.success, d.message);
      applyTotals(d);
    }).catch(function () { couponMessage($('#promo-msg'), false, 'Could not check the promo code.'); });
  });
  var promoInput = $('#promo-input');
  if (promoInput) promoInput.addEventListener('keydown', function (e) { if (e.key === 'Enter') { e.preventDefault(); promoBtn.click(); } });

  $$('[data-pay-method]').forEach(function (r) {
    r.addEventListener('change', function () {
      var card = $('#card-fields');
      if (card) card.classList.toggle('hidden', !(r.checked && r.value.indexOf('card') !== -1));
    });
  });
  var cardNo = $('[data-card-number]');
  if (cardNo) cardNo.addEventListener('input', function () {
    var digits = cardNo.value.replace(/\D/g, '').slice(0, 19);
    cardNo.value = digits.replace(/(.{4})/g, '$1 ').trim();
  });
  var checkout = $('#checkout-form');
  if (checkout) checkout.addEventListener('submit', function () {
    var b = $('button[type="submit"][data-busy-text]', checkout);
    if (b) { setTimeout(function () { b.disabled = true; b.textContent = b.getAttribute('data-busy-text'); }, 0); }
  });

  /* ---------- password hint ---------- */
  var pw = $('[data-password]');
  if (pw) pw.addEventListener('input', function () {
    var h = $('[data-password-hint]');
    var ok = pw.value.length >= 8 && /[A-Za-z]/.test(pw.value) && /\d/.test(pw.value);
    h.className = 'hint ' + (pw.value ? (ok ? 'good' : 'bad') : '');
  });

  /* ---------- confirm dialog ---------- */
  var dlg = $('#confirm-dialog');
  document.addEventListener('submit', function (e) {
    var form = e.target;
    if (!form.hasAttribute || !form.hasAttribute('data-confirm') || form.__confirmed || !dlg || !dlg.showModal) return;
    e.preventDefault();
    $('#confirm-title').textContent = form.getAttribute('data-confirm-title') || 'Are you sure?';
    $('#confirm-text').textContent = form.getAttribute('data-confirm');
    $('#confirm-ok').textContent = form.getAttribute('data-confirm-ok') || 'Yes, continue';
    dlg.returnValue = '';
    dlg.addEventListener('close', function once() {
      dlg.removeEventListener('close', once);
      if (dlg.returnValue === 'ok') { form.__confirmed = true; form.submit(); }
    });
    dlg.showModal();
  });

  /* ---------- lightbox ---------- */
  var box = $('#lightbox');
  document.addEventListener('click', function (e) {
    var t = e.target.closest('[data-lightbox]');
    if (t && box && box.showModal) { $('#lightbox-img').src = t.getAttribute('data-lightbox'); box.showModal(); return; }
    if (e.target === box) box.close();
    if (e.target === dlg) dlg.close('cancel');
  });

  /* ---------- nav toggle + copy promo code ---------- */
  var navBtn = $('[data-nav-toggle]');
  if (navBtn) navBtn.addEventListener('click', function () {
    var open = $('#main-nav').classList.toggle('open');
    navBtn.setAttribute('aria-expanded', open ? 'true' : 'false');
  });
  $$('[data-copy]').forEach(function (el) {
    el.addEventListener('click', function () {
      var code = el.getAttribute('data-copy');
      if (navigator.clipboard) navigator.clipboard.writeText(code).then(function () { toast('Code ' + code + ' copied. Paste it at checkout.', 'success'); });
    });
  });
})();
