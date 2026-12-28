// Cầu nối bản web: localStorage (không bao giờ ném lỗi) và Poki SDK (thiếu SDK thì game vẫn chạy).
mergeInto(LibraryManager.library, {
  $SW: { mem: {}, obj: '', done: 'commercialBreakCompleted' },

  ShipperWeb_Init__deps: ['$SW'],
  ShipperWeb_Init: function (obj) {
    SW.obj = UTF8ToString(obj);
    // trang không được cuộn khi chơi
    window.addEventListener('wheel', function (e) { e.preventDefault(); }, { passive: false });
    window.addEventListener('keydown', function (e) { if ([32, 33, 34, 35, 36, 37, 38, 39, 40, 9].indexOf(e.keyCode) >= 0) e.preventDefault(); });
    document.addEventListener('contextmenu', function (e) { e.preventDefault(); });
    try { if (window.initPokiBridge) window.initPokiBridge(SW.obj); } catch (e) { console.warn(e); }
    try { if (window.PokiSDK && PokiSDK.movePill) PokiSDK.movePill(40, 0); } catch (e) {}
  },

  ShipperWeb_Call: function (fn) {
    try { var P = window.PokiSDK, f = UTF8ToString(fn); if (P && P[f]) P[f](); } catch (e) { console.warn(e); }
  },

  ShipperWeb_Break__deps: ['$SW'],
  ShipperWeb_Break: function () {
    try { if (window.PokiSDK && window.commercialBreak) { window.commercialBreak(); return 1; } } catch (e) { console.warn(e); }
    return 0;
  },

  ShipperWeb_Touch: function () {
    try { return window.matchMedia('(pointer: coarse)').matches || (navigator.maxTouchPoints > 1 && /Mac|iP|Android/.test(navigator.userAgent)) ? 1 : 0; } catch (e) { return 0; }
  },

  ShipperWeb_Has__deps: ['$SW'],
  ShipperWeb_Has: function (k) {
    k = UTF8ToString(k);
    if (k in SW.mem) return SW.mem[k] === null ? 0 : 1;
    try { return localStorage.getItem('dm-' + k) === null ? 0 : 1; } catch (e) { return 0; }
  },
  ShipperWeb_Get__deps: ['$SW'],
  ShipperWeb_Get: function (k) {
    k = UTF8ToString(k);
    var v = null;
    if (k in SW.mem) v = SW.mem[k]; else try { v = localStorage.getItem('dm-' + k); } catch (e) {}
    v = v || '';
    var n = lengthBytesUTF8(v) + 1, b = _malloc(n);
    stringToUTF8(v, b, n);
    return b;
  },
  ShipperWeb_Set__deps: ['$SW'],
  ShipperWeb_Set: function (k, v) {
    k = UTF8ToString(k); v = UTF8ToString(v);
    try { localStorage.setItem('dm-' + k, v); delete SW.mem[k]; } catch (e) { SW.mem[k] = v; }
  },
  ShipperWeb_Del__deps: ['$SW'],
  ShipperWeb_Del: function (k) {
    k = UTF8ToString(k);
    try { localStorage.removeItem('dm-' + k); delete SW.mem[k]; } catch (e) { SW.mem[k] = null; }
  }
});
