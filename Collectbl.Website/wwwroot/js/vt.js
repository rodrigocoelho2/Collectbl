/* Collectbl: the page's colour, from the cover of the piece on it. A cover's colour is read once (a small copy from this
   address, drawn on a canvas) and kept, so the next page has it before the first frame. */
window.cbColour = (() => {
    'use strict';
    const KEY = 'cb-colours';
    let known = {};
    try { known = JSON.parse(localStorage.getItem(KEY) || '{}'); } catch { /* no storage: read again each time */ }
    const reading = {};
    const get = id => known[id] || null;
    // The hue that covers the most of the picture, weighted by how much colour it has.
    function pick(data) {
        const bins = Array.from({ length: 18 }, () => ({ w: 0, r: 0, g: 0, b: 0 }));
        let all = 0, r0 = 0, g0 = 0, b0 = 0, n = 0;
        for (let i = 0; i < data.length; i += 4) {
            const r = data[i], g = data[i + 1], b = data[i + 2];
            const max = Math.max(r, g, b), min = Math.min(r, g, b), d = max - min, l = (max + min) / 510;
            r0 += r; g0 += g; b0 += b; n++;
            if (d < 24) continue;
            const h = max === r ? ((g - b) / d + 6) % 6 : max === g ? (b - r) / d + 2 : (r - g) / d + 4;
            const w = d / 255 * (1 - Math.abs(l - .5) * 1.3);
            if (w <= 0) continue;
            const bin = bins[Math.floor(h * 3) % 18];
            bin.w += w; bin.r += r * w; bin.g += g * w; bin.b += b * w; all += w;
        }
        const best = bins.reduce((a, b) => b.w > a.w ? b : a);
        const [r, g, b] = all / n > .03 ? [best.r / best.w, best.g / best.w, best.b / best.w] : [r0 / n, g0 / n, b0 / n];
        return '#' + [r, g, b].map(x => Math.round(x).toString(16).padStart(2, '0')).join('');
    }
    function read(id) {
        if (!id) return Promise.resolve(null);
        if (known[id]) return Promise.resolve(known[id]);
        return reading[id] ||= new Promise(done => {
            const img = new Image();
            img.onload = () => {
                try {
                    const c = document.createElement('canvas'); c.width = 30; c.height = 40;
                    const x = c.getContext('2d', { willReadFrequently: true });
                    x.drawImage(img, 0, 0, 30, 40);
                    known[id] = pick(x.getImageData(0, 0, 30, 40).data);
                    try { localStorage.setItem(KEY, JSON.stringify(known)); } catch { /* full or blocked */ }
                    done(known[id]);
                } catch { done(null); }
            };
            img.onerror = () => done(null);
            img.src = `/cover/${encodeURIComponent(id)}.jpg`;
        });
    }
    const root = document.documentElement;
    const cover = root.dataset.pageCover;
    if (cover && get(cover)) root.style.setProperty('--c', get(cover));
    return { get, read };
})();

/* Collectbl: page-to-page view transitions. Loaded in <head> so its pagereveal listener is there before the first frame.
   Only the cover of the game you open (or leave) gets a view-transition name and flies across; every other cover
   just cross-fades with the page. Naming every cover made each click snapshot hundreds of them. */
(() => {
    'use strict';
    const gameOf = href => {
        try { const m = new URL(href, location.href).pathname.match(/^\/items\/(\d+)/); return m ? m[1] : null; } catch { return null; }
    };
    const nameCover = id => {
        if (!id) return null;
        const cover = Array.from(document.querySelectorAll(`[data-vt="cover-${id}"]`)).find(c => {
            const r = c.getBoundingClientRect();
            return r.width > 0 && r.bottom > 0 && r.top < window.innerHeight;
        });
        if (cover) cover.style.viewTransitionName = `cover-${id}`;
        return cover || null;
    };
    window.addEventListener('pageswap', e => {
        if (e.viewTransition && e.activation) nameCover(gameOf(e.activation.entry.url) || gameOf(location.href));
    });
    window.addEventListener('pageshow', e => {
        if (e.persisted) document.querySelectorAll('[data-vt]').forEach(c => { c.style.viewTransitionName = ''; });
    });
    window.addEventListener('pagereveal', e => {
        if (!e.viewTransition) return;
        const from = window.navigation && window.navigation.activation && window.navigation.activation.from;
        const cover = nameCover(gameOf(location.href) || (from ? gameOf(from.url) : null));
        if (cover) e.viewTransition.finished.finally(() => { cover.style.viewTransitionName = ''; });
    });
})();
