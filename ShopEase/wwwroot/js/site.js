/* ShopEase: theme behaviours (AOS, swiper, mobile nav, gallery zoom) + shop interactions. */
(function () {
  'use strict';

  var csrf = (document.querySelector('meta[name="csrf"]') || {}).content || '';
  var $ = function (s, r) { return (r || document).querySelector(s); };
  var $$ = function (s, r) { return Array.prototype.slice.call((r || document).querySelectorAll(s)); };

  /* ================= theme behaviours ================= */

  // preloader
  window.addEventListener('load', function () { var p = $('#preloader'); if (p) p.remove(); });

  // mobile nav
  var navToggle = $('.mobile-nav-toggle');
  function toggleMobileNav() {
    document.body.classList.toggle('mobile-nav-active');
    navToggle.classList.toggle('bi-list');
    navToggle.classList.toggle('bi-x');
  }
  if (navToggle) navToggle.addEventListener('click', toggleMobileNav);
  $$('#navmenu a').forEach(function (a) {
    a.addEventListener('click', function () { if (document.body.classList.contains('mobile-nav-active')) toggleMobileNav(); });
  });

  // scroll-to-top button
  var scrollTop = $('#scroll-top');
  function toggleScrollTop() { if (scrollTop) scrollTop.classList.toggle('active', window.scrollY > 100); }
  if (scrollTop) scrollTop.addEventListener('click', function (e) { e.preventDefault(); window.scrollTo({ top: 0, behavior: 'smooth' }); });
  window.addEventListener('load', toggleScrollTop);
  document.addEventListener('scroll', toggleScrollTop);

  // AOS animations
  if (window.AOS) AOS.init({ duration: 600, easing: 'ease-in-out', once: true, mirror: false });

  // swiper sliders (config is in a <script class="swiper-config"> inside each .init-swiper)
  window.addEventListener('load', function () {
    if (!window.Swiper) return;
    $$('.init-swiper').forEach(function (el) {
      var cfgEl = $('.swiper-config', el);
      if (!cfgEl) return;
      try { new Swiper(el, JSON.parse(cfgEl.innerHTML.trim())); } catch (e) { /* ignore a bad config */ }
    });
  });

  // product gallery: thumbnails + hover zoom
  (function productGallery() {
    var main = document.getElementById('main-product-image');
    if (!main) return;
    function initZoom() {
      if (typeof Drift === 'undefined') return;
      new Drift(main, {
        paneContainer: $('.image-zoom-container'),
        inlinePane: window.innerWidth < 768,
        inlineOffsetY: -85, containInline: true, hoverBoundingBox: false, zoomFactor: 3, handleTouch: false
      });
    }
    var thumbs = $$('.thumbnail-item');
    thumbs.forEach(function (t) {
      t.addEventListener('click', function () {
        var src = t.getAttribute('data-image');
        main.src = src; main.setAttribute('data-zoom', src);
        thumbs.forEach(function (x) { x.classList.remove('active'); });
        t.classList.add('active');
        initZoom();
      });
    });
    initZoom();
  })();

  // touch screens: first tap on a product shows the "worn" picture, second tap opens it
  if (window.matchMedia && window.matchMedia('(hover: none)').matches) {
    $$('.best-sellers .product-card').forEach(function (card) {
      var hover = $('.hover-image', card), link = $('.product-image a', card);
      if (!hover || !link) return;
      link.addEventListener('click', function (e) {
        if (!card.classList.contains('show-variant')) {
          e.preventDefault();
          $$('.best-sellers .product-card.show-variant').forEach(function (c) { c.classList.remove('show-variant'); });
          card.classList.add('show-variant');
        }
      });
    });
  }

  // a missing picture never shows as a broken icon: fall back to the placeholder
  document.addEventListener('error', function (e) {
    var t = e.target;
    if (t && t.tagName === 'IMG' && !t.dataset.fallback) { t.dataset.fallback = '1'; t.src = '/img/placeholder.svg'; }
  }, true);

  /* ================= toasts ================= */
  function toast(message, type, action) {
    var box = $('#toasts');
    if (!box) return;
    var el = document.createElement('div');
    el.className = 'se-toast se-toast-' + (type || 'success');
    el.setAttribute('role', 'status');
    var text = document.createElement('span');
    text.className = 'se-toast-text';
    text.textContent = message;
    if (action) { var a = document.createElement('a'); a.href = action.href; a.textContent = action.label; text.appendChild(a); }
    var close = document.createElement('button');
    close.type = 'button'; close.className = 'se-toast-close'; close.setAttribute('aria-label', 'Dismiss'); close.textContent = '×';
    el.appendChild(text); el.appendChild(close);
    box.appendChild(el);
    watchToast(el);
  }
  function watchToast(el) {
    var gone = false;
    function dismiss() { if (gone) return; gone = true; el.classList.add('leaving'); setTimeout(function () { el.remove(); }, 260); }
    var btn = $('.se-toast-close', el);
    if (btn) btn.addEventListener('click', dismiss);
    setTimeout(dismiss, el.classList.contains('se-toast-error') ? 8000 : 5500);
  }
  $$('#toasts .se-toast').forEach(watchToast);

  /* ================= fetch helper ================= */
  function post(url, data) {
    var body = new URLSearchParams();
    Object.keys(data || {}).forEach(function (k) { if (data[k] !== undefined && data[k] !== null) body.append(k, data[k]); });
    return fetch(url, {
      method: 'POST',
      headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8', 'X-Requested-With': 'XMLHttpRequest', 'RequestVerificationToken': csrf },
      body: body, credentials: 'same-origin'
    }).then(function (r) {
      if (r.redirected && r.url.indexOf('/Account/Login') !== -1) { window.location.href = r.url; return Promise.reject(new Error('login')); }
      return r.json();
    });
  }

  function setBadge(count) {
    $$('.header-action-btn .badge[data-cart-count]').forEach(function (b) {
      b.textContent = count; b.setAttribute('data-cart-count', count);
      b.classList.toggle('d-none', !count);
      b.classList.remove('bump'); void b.offsetWidth; b.classList.add('bump');
    });
  }

  /* ================= add to cart ================= */
  document.addEventListener('submit', function (e) {
    var form = e.target;
    if (!form.classList || !form.classList.contains('js-add-to-cart')) return;
    var submitter = e.submitter;
    if (submitter && !submitter.hasAttribute('data-cart-add')) return;   // "Place Order" submits normally
    e.preventDefault();
    var btn = submitter || $('[data-cart-add]', form);
    var original = btn ? btn.innerHTML : '';
    if (btn) { btn.disabled = true; btn.textContent = 'Adding…'; }
    var data = {};
    $$('input[name]', form).forEach(function (i) { data[i.name] = i.value; });
    post(form.action, data).then(function (res) {
      if (res.requiresLogin) { toast(res.message, 'info'); setTimeout(function () { window.location.href = res.loginUrl; }, 900); return; }
      if (res.success) { setBadge(res.cartCount); toast(res.message, 'success', { href: '/Cart', label: 'View cart' }); }
      else toast(res.message, 'error');
    }).catch(function (err) { if (err.message !== 'login') toast('Could not reach the shop. Check your connection and try again.', 'error'); })
      .then(function () { if (btn) { btn.disabled = false; btn.innerHTML = original; } });
  });

  /* ================= quantity selectors (product page + cart) ================= */
  function clampQty(input, max) {
    var v = parseInt(input.value, 10);
    if (isNaN(v) || v < 1) v = 1;
    if (max && v > max) v = max;
    input.value = v; return v;
  }
  document.addEventListener('click', function (e) {
    var btn = e.target.closest('.quantity-btn');
    if (!btn) return;
    var box = btn.closest('.quantity-selector');
    var input = $('.quantity-input', box);
    var max = parseInt(box.getAttribute('data-max'), 10) || 0;
    var next = (parseInt(input.value, 10) || 1) + (btn.classList.contains('increase') ? 1 : -1);
    if (max && next > max) { toast('Only ' + max + ' in stock.', 'info'); next = max; }
    input.value = Math.max(1, next);
    input.dispatchEvent(new Event('change', { bubbles: true }));
  });

  /* ================= cart page ================= */
  function applyTotals(d) {
    var map = { subtotal: d.subtotal, shipping: d.shipping, total: d.total };
    Object.keys(map).forEach(function (k) { $$('[data-sum="' + k + '"]').forEach(function (el) { el.textContent = map[k]; }); });
    $$('[data-sum="discount"]').forEach(function (el) { el.textContent = '−' + d.discount; });
    $$('[data-discount-row]').forEach(function (row) { row.classList.toggle('d-none', !d.hasDiscount); });
    $$('[data-coupon-tag]').forEach(function (t) { t.textContent = d.coupon || ''; });
  }
  function msg(el, ok, text) { if (!el) return; el.textContent = text; el.className = 'se-form-msg ' + (ok ? 'ok' : 'bad'); }

  var timers = {};
  $$('.cart-item .quantity-selector').forEach(function (box) {
    var input = $('.quantity-input', box);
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
  $$('.product-quantity .quantity-input').forEach(function (i) {
    i.addEventListener('change', function () { clampQty(i, parseInt(i.closest('.quantity-selector').getAttribute('data-max'), 10)); });
  });

  document.addEventListener('click', function (e) {
    var btn = e.target.closest('[data-remove]');
    if (!btn) return;
    var id = btn.getAttribute('data-remove');
    var row = btn.closest('.cart-item');
    btn.disabled = true;
    post('/Cart/Remove', { itemId: id }).then(function (d) {
      if (!d.success) { toast(d.message, 'error'); btn.disabled = false; return; }
      row.style.transition = 'opacity .2s, transform .2s'; row.style.opacity = '0'; row.style.transform = 'translateX(16px)';
      setTimeout(function () {
        row.remove();
        if (d.empty) { var c = $('#cart-content'), em = $('#cart-empty'); if (c) c.classList.add('d-none'); if (em) em.classList.remove('d-none'); }
      }, 220);
      applyTotals(d); setBadge(d.cartCount); toast(d.message, 'success');
    }).catch(function () { toast('Could not remove the item.', 'error'); btn.disabled = false; });
  });

  var couponForm = $('#coupon-form');
  if (couponForm) couponForm.addEventListener('submit', function (e) {
    e.preventDefault();
    post('/Cart/ApplyCoupon', { code: $('#coupon-code').value }).then(function (d) {
      msg($('#coupon-msg'), d.success, d.message); applyTotals(d);
    }).catch(function () { msg($('#coupon-msg'), false, 'Could not check the coupon.'); });
  });

  /* ================= checkout ================= */
  var promoBtn = $('#promo-apply'), promoInput = $('#promo-input');
  if (promoBtn) promoBtn.addEventListener('click', function () {
    post('/Orders/ApplyPromo', { code: promoInput.value }).then(function (d) {
      msg($('#promo-msg'), d.success, d.message); applyTotals(d);
    }).catch(function () { msg($('#promo-msg'), false, 'Could not check the promo code.'); });
  });
  if (promoInput) promoInput.addEventListener('keydown', function (e) { if (e.key === 'Enter') { e.preventDefault(); promoBtn.click(); } });

  $$('[data-pay-method]').forEach(function (r) {
    r.addEventListener('change', function () {
      var isCard = r.value.toLowerCase().indexOf('card') !== -1;
      $$('.payment-option').forEach(function (o) { o.classList.toggle('active', !!$('input:checked', o)); });
      var card = $('#card-fields'), cod = $('#cod-note');
      if (card) card.classList.toggle('d-none', !isCard);
      if (cod) cod.classList.toggle('d-none', isCard);
    });
  });
  var cardNo = $('[data-card-number]');
  if (cardNo) cardNo.addEventListener('input', function () {
    cardNo.value = cardNo.value.replace(/\D/g, '').slice(0, 19).replace(/(.{4})/g, '$1 ').trim();
  });
  var checkout = $('#checkout-form');
  if (checkout) checkout.addEventListener('submit', function () {
    var b = $('button[type="submit"][data-busy-text]', checkout);
    if (b) setTimeout(function () { b.disabled = true; b.querySelector('.btn-text').textContent = b.getAttribute('data-busy-text'); }, 0);
  });

  /* ================= password hint ================= */
  var pw = $('[data-password]');
  if (pw) pw.addEventListener('input', function () {
    var h = $('[data-password-hint]');
    var ok = pw.value.length >= 8 && /[A-Za-z]/.test(pw.value) && /\d/.test(pw.value);
    h.className = 'form-text ' + (pw.value ? (ok ? 'text-success' : 'text-danger') : '');
  });

  /* ================= confirm dialog (Bootstrap modal) ================= */
  var modalEl = $('#confirm-modal'), pendingForm = null;
  if (modalEl && window.bootstrap) {
    var modal = new bootstrap.Modal(modalEl);
    document.addEventListener('submit', function (e) {
      var form = e.target;
      if (!form.hasAttribute || !form.hasAttribute('data-confirm') || form.__confirmed) return;
      e.preventDefault();
      pendingForm = form;
      $('#confirm-title').textContent = form.getAttribute('data-confirm-title') || 'Are you sure?';
      $('#confirm-text').textContent = form.getAttribute('data-confirm');
      $('#confirm-ok').textContent = form.getAttribute('data-confirm-ok') || 'Yes, continue';
      modal.show();
    });
    $('#confirm-ok').addEventListener('click', function () {
      if (pendingForm) { pendingForm.__confirmed = true; var f = pendingForm; pendingForm = null; modal.hide(); f.submit(); }
    });
  }

  /* ================= copy promo code ================= */
  $$('[data-copy]').forEach(function (el) {
    el.addEventListener('click', function () {
      var code = el.getAttribute('data-copy');
      if (navigator.clipboard) navigator.clipboard.writeText(code).then(function () { toast('Code ' + code + ' copied. Paste it at checkout.', 'success'); });
    });
  });
})();
