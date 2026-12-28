/* Collectbl — the page scripts: the page's colour, the pieces you turn, swipe and open, the digits that roll, the
   price strip and "not mine", the shelf's spines, Check's cards, the photo of a shelf, the shop's slider, the live
   search and the barcode scanner. The pages also work without it, a little less smoothly. */
'use strict';

(function () {
    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const token = document.querySelector('meta[name="request-verification-token"]')?.content || '';
    const $ = (selector, root) => (root || document).querySelector(selector);
    const $$ = (selector, root) => Array.from((root || document).querySelectorAll(selector));
    const esc = value => String(value ?? '').replace(/[&<>"']/g, ch => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch]));
    const euro = value => {
        if (value === null || value === undefined || isNaN(value)) return '—';
        const abs = Math.abs(value);
        const text = abs >= 100 || abs === Math.floor(abs)
            ? Math.round(abs).toLocaleString('en-IE')
            : abs.toLocaleString('en-IE', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        return (value < 0 ? '−' : '') + '€' + text;
    };

    /* ---------- A link to the page you're on does nothing (no reload): it only scrolls back to the top ---------- */
    document.addEventListener('click', e => {
        if (e.defaultPrevented || e.button !== 0 || e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
        const a = e.target.closest && e.target.closest('a[href]');
        if (!a || a.target === '_blank' || a.hasAttribute('download')) return;
        let to;
        try { to = new URL(a.href, location.href); } catch { return; }
        if (to.origin !== location.origin || to.hash) return;
        const here = location.pathname.replace(/\/+$/, '') || '/';
        const there = to.pathname.replace(/\/+$/, '') || '/';
        if (here !== there || to.search !== location.search) return;
        e.preventDefault();
        if (window.scrollY > 0) window.scrollTo({ top: 0, behavior: reduceMotion ? 'auto' : 'smooth' });
    });

    /* ---------- Blur-up: the cover fades in sharp once it has loaded; a missing one leaves the name on its colour ---------- */
    const SHARP = 'img.cover-img';
    const loaded = img => {
        // A box's front whose picture has another shape (a tall cover on a wide box) shows the whole
        // picture, over a darker one that fills the sides.
        const front = img.closest('.pc-lid-out');
        if (front && img.naturalWidth) {
            const css = getComputedStyle(front), size = name => parseFloat(css.getPropertyValue(name)) || 1;
            const k = (img.naturalWidth / img.naturalHeight) / (size('--W') / (size('--H') - size('--band')));
const whole = k < .72 || k > 1.38;
            img.classList.toggle('whole', whole);
            if (whole) img.parentElement.style.background = `linear-gradient(rgba(8, 8, 18, .5), rgba(8, 8, 18, .5)), url("${img.currentSrc || img.src}") center / cover`;
        }
        img.classList.add('is-loaded');
    };
    const failed = img => img.remove();
    $$(SHARP).forEach(img => { if (img.complete) { img.naturalWidth > 0 ? loaded(img) : failed(img); } });
    document.addEventListener('load', e => { if (e.target.matches && e.target.matches(SHARP)) loaded(e.target); }, true);
    document.addEventListener('error', e => { if (e.target.matches && e.target.matches(SHARP)) failed(e.target); }, true);

    /* ---------- Toast ---------- */
    let toastTimer;
    function toast(text, isError) {
        const el = $('.toast');
        if (!el) return;
        el.textContent = text;
        el.classList.toggle('err', !!isError);
        el.hidden = false;
        requestAnimationFrame(() => el.classList.add('show'));
        clearTimeout(toastTimer);
        toastTimer = setTimeout(() => { el.classList.remove('show'); setTimeout(() => { el.hidden = true; }, 300); }, 2800);
    }

    /* ---------- Calls to the Website's JSON actions ---------- */
    async function call(url, body) {
        try {
            const response = await fetch(url, body === undefined
                ? { credentials: 'same-origin', headers: { Accept: 'application/json' } }
                : {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                    body: JSON.stringify(body || {}),
                    credentials: 'same-origin',
                });
            if (response.status === 401) { location.href = '/sign-in?returnUrl=' + encodeURIComponent(location.pathname + location.search); return null; }
            const result = await response.json();
            if (!result.isValid) {
                toast((result.validationErrors || []).map(e => e.message).join(' ') || 'That didn’t work.', true);
                return null;
            }
            return result.data ?? true;
        } catch {
            toast('Can’t reach Collectbl right now.', true);
            return null;
        }
    }
    const post = (url, body) => call(url, body || {});
    const get = url => call(url);

    /* ---------- The page's colour: the platform's at once, then the cover's ---------- */
    const root = document.documentElement;
    let colourTicket = 0;
    async function paint(colour, cover) {
        const ticket = ++colourTicket;
        const known = cover && window.cbColour.get(cover);
        root.style.setProperty('--c', known || colour);
        if (cover && !known) {
            const read = await window.cbColour.read(cover);
            if (read && ticket === colourTicket) root.style.setProperty('--c', read);
        }
    }
    if (root.dataset.pageCover) paint(getComputedStyle(root).getPropertyValue('--c'), root.dataset.pageCover);
    // The spines and the pieces take their cover's colour too, a few at a time.
    (async () => {
        const wanted = $$('[data-spine][data-cover], [data-ring-item][data-cover], [data-ask][data-cover], .closeup .pc').filter(el => el.dataset.cover || el.matches('.pc'));
        for (const el of wanted) {
            const colour = await window.cbColour.read(el.dataset.cover || root.dataset.pageCover);
            if (colour) (el.matches('[data-spine], .pc') ? el : $('.pc', el))?.style.setProperty('--pc', colour);
        }
    })();

    /* ---------- Digits that roll ---------- */
    function roll(el, text) {
        if (!el) return;
        text = String(text);
        const before = el.dataset.text ?? '';
        el.dataset.text = text;
        if (reduceMotion) { el.textContent = text; return; }
        el.setAttribute('aria-label', text);
        const chars = [...text];
        if (before.length !== text.length || !$('.reel', el)) {
            const from = [...before.padStart(text.length, '0')];
            el.innerHTML = chars.map((ch, i) => /\d/.test(ch)
                ? `<span class="reel" aria-hidden="true"><i style="transform:translateY(${/\d/.test(from[i]) ? -from[i] : 0}em)">0\n1\n2\n3\n4\n5\n6\n7\n8\n9</i></span>`
                : `<span class="reel" aria-hidden="true"><i>${esc(ch)}</i></span>`).join('');
            el.getBoundingClientRect();
        }
        $$('.reel > i', el).forEach((i, k) => {
            if (/\d/.test(chars[k])) { if (i.textContent.length < 10) i.textContent = '0\n1\n2\n3\n4\n5\n6\n7\n8\n9'; i.style.transform = `translateY(${-chars[k]}em)`; }
            else { i.textContent = chars[k]; i.style.transform = ''; }
        });
    }
    $$('[data-roll]').forEach(el => roll(el, el.textContent.trim()));

    /* ---------- The horizon: a value over time, as one soft line ---------- */
    const day = text => new Date(text + 'T00:00:00Z').getTime();
    function horizon(box, points) {
        const line = $('.horizon-line', box), area = $('.horizon-area', box);
        if (!line) return;
        let series = points.length === 1 ? [{ t: points[0].t - 864e5, v: points[0].v }, points[0]] : points;
        if (series.length < 2) { line.setAttribute('d', ''); area.setAttribute('d', ''); return; }
        // Always the same number of points, so the line can move from one range to the next.
        const N = 13, t0 = series[0].t, t1 = series[series.length - 1].t, ys = [];
        for (let k = 0, i = 0; k < N; k++) {
            const t = t0 + (t1 - t0) * k / (N - 1);
            while (i < series.length - 2 && series[i + 1].t < t) i++;
            const a = series[i], b = series[i + 1], f = b.t > a.t ? Math.min(1, Math.max(0, (t - a.t) / (b.t - a.t))) : 1;
            ys.push(a.v + (b.v - a.v) * f);
        }
        const min = Math.min(...ys), max = Math.max(...ys), flat = max - min < Math.max(1, max * .01);
        const y = v => (flat ? 140 : 215 - (v - min) / (max - min) * 180).toFixed(1), x = k => (k * 1000 / (N - 1)).toFixed(1);
        let d = `M0,${y(ys[0])}`;
        for (let k = 1; k < N; k++) { const m = ((k - .5) * 1000 / (N - 1)).toFixed(1); d += ` C${m},${y(ys[k - 1])} ${m},${y(ys[k])} ${x(k)},${y(ys[k])}`; }
        line.setAttribute('d', d);
        area.setAttribute('d', `${d} L1000,400 L0,400 Z`);
    }
    const readPoints = box => JSON.parse($('[data-points]', box)?.textContent || '[]').map(p => ({ t: day(p.d), v: p.v }));

    /* ---------- A finger on something: how far it moved, and how it ended ---------- */
    function drag(el, { move, end }) {
        let x0 = null, dx = 0;
        el.addEventListener('pointerdown', e => {
            if (e.button || e.target.closest('a, button')) return;
            x0 = e.clientX; dx = 0;
            try { el.setPointerCapture(e.pointerId); } catch { /* already gone */ }
        });
        el.addEventListener('pointermove', e => {
            if (x0 === null) return;
            dx = e.clientX - x0;
            if (Math.abs(dx) > 5) { el.classList.add('live'); move(dx); }
        });
        const stop = cancelled => e => {
            if (x0 === null) return;
            x0 = null;
            el.classList.remove('live');
            end(cancelled ? 0 : dx, e, cancelled);
        };
        el.addEventListener('pointerup', stop(false));
        el.addEventListener('pointercancel', stop(true));
        el.addEventListener('dragstart', e => e.preventDefault());
    }

    /* ---------- A piece on its stage: turn it, tap to open its box ---------- */
    function stage(el) {
        const pc = $('.pc', el);
        if (!pc) return;
        let spin = 0;
        const lid = $('[data-lid]');
        const inCloseup = !!el.closest('.closeup');
        const canOpen = () => 'box' in pc.dataset && !('sealed' in pc.dataset);
        const set = (extra = 0) => pc.style.setProperty('--ry', `${('open' in pc.dataset ? 14 : -26) + spin + extra}deg`);
        const open = on => {
            if (on) pc.dataset.open = ''; else delete pc.dataset.open;
            if (lid) lid.textContent = on ? 'Close the box' : 'Open the box';
            set();
        };
        const sync = () => { if (!canOpen()) open(false); if (lid && inCloseup) lid.hidden = !canOpen(); };
        drag(el, {
            move: dx => set(dx * .7),
            end: (dx, e, cancelled) => {
                if (Math.abs(dx) > 5) { spin += dx * .7; set(); return; }
                if (cancelled) return;
                if (canOpen()) open(!('open' in pc.dataset)); else { spin += 360; set(); }
            },
        });
        if (window.matchMedia('(hover: hover)').matches && !reduceMotion) {
            el.addEventListener('pointermove', e => {
                if (el.classList.contains('live')) return;
                const r = el.getBoundingClientRect();
                set(((e.clientX - r.left) / r.width - .5) * 16);
                pc.style.setProperty('--rx', `${-7 - ((e.clientY - r.top) / r.height - .5) * 10}deg`);
            });
            el.addEventListener('pointerleave', () => { set(); pc.style.removeProperty('--rx'); });
        }
        if (lid && inCloseup) lid.addEventListener('click', () => open(!('open' in pc.dataset)));
        el.addEventListener('piece', sync);
        sync();
    }
    $$('[data-stage]').forEach(stage);

    /* ---------- The price panel: tap a listing, say it isn't yours, and the price moves ---------- */
    async function panel(id, home) {
        try {
            const response = await fetch(`/items/${id}/panel${home ? '?home=true' : ''}`, { credentials: 'same-origin' });
            return response.ok ? await response.text() : null;
        } catch { return null; }
    }
    // Puts the new panel in, with the dots and the digits moving from where they were.
    function swap(slot, html) {
        const at = new Map($$('[data-dot]', slot).map(d => [d.dataset.dot, d.style.left]));
        const bits = ['.strip-band', '.strip-mid'].map(q => [q, $(q, slot)?.getAttribute('style')]);
        const was = $('.price-big', slot)?.dataset.text;
        slot.innerHTML = html;
        const big = $('.price-big', slot);
        if (big) { const now = big.textContent.trim(); if (was) { big.dataset.text = was; } roll(big, now); }
        if (!at.size || reduceMotion) return;
        const moved = $$('[data-dot]', slot).filter(d => at.has(d.dataset.dot)).map(d => { const to = d.style.left; d.style.left = at.get(d.dataset.dot); return () => { d.style.left = to; }; });
        bits.forEach(([q, style]) => { const el = $(q, slot); if (el && style) { const to = el.getAttribute('style'); el.setAttribute('style', style); moved.push(() => el.setAttribute('style', to)); } });
        slot.getBoundingClientRect();
        moved.forEach(go => go());
    }
    async function verdict(price, listing, what) {
        const slot = price.parentElement;
        const id = price.dataset.item;
        price.style.pointerEvents = 'none';
        const item = await post(`/items/${id}/listing`, { id: listing, verdict: what });
        price.style.pointerEvents = '';
        if (!item) return;
        const html = await panel(id, slot.matches('[data-side]'));
        if (html) swap(slot, html);
        document.dispatchEvent(new CustomEvent('valued', { detail: item }));
        try { sessionStorage.removeItem('cb-check'); } catch { /* no storage */ }
    }
    document.addEventListener('click', e => {
        const dot = e.target.closest('[data-dot]');
        if (dot) {
            const price = dot.closest('[data-price]'), box = $('[data-picked]', price);
            $$('[data-dot]', price).forEach(d => d.setAttribute('aria-pressed', d === dot ? 'true' : 'false'));
            const title = $('[data-picked-title]', box);
            title.textContent = dot.dataset.title;
            if (dot.dataset.url) title.href = dot.dataset.url; else title.removeAttribute('href');
            $('[data-picked-price]', box).textContent = dot.dataset.amount;
            $('[data-picked-about]', box).textContent = dot.dataset.about;
            const act = $('[data-picked-act]', box), counts = dot.dataset.counts === 'true';
            act.textContent = counts ? 'Not mine' : 'Count it';
            act.hidden = !dot.dataset.dot;
            act.onclick = () => verdict(price, dot.dataset.dot, counts ? 'NotMine' : 'Mine');
            box.hidden = false;
            return;
        }
        const button = e.target.closest('[data-verdict]');
        if (button) verdict(button.closest('[data-price]'), button.dataset.listing, button.dataset.verdict);
    });

    /* ---------- Home: the pieces in a ring, each with its own place, so a swipe carries on from the finger ---------- */
    const studio = $('[data-studio]');
    if (studio) {
        // The days before the first price say nothing about the value: the line starts with it.
        let all = readPoints(studio);
        all = all.slice(Math.max(0, all.findIndex(p => p.v > 0)));
        const ring = $('[data-ring]', studio);
        const items = $$('[data-ring-item]', ring);
        const side = $('[data-side]', studio);
        const spines = $$('[data-spine]', document.querySelector('.st-spines'));
        const wide = window.matchMedia('(min-width: 861px)');
        const n = items.length;
        const mod = k => ((k % n) + n) % n;
        let at = 0;
        try { at = Math.max(0, items.findIndex(el => el.dataset.ringItem === sessionStorage.getItem('cb-piece'))); } catch { /* no storage */ }
        const step = () => wide.matches ? Math.min(ring.clientWidth * .5, 300) : ring.clientWidth * .56;
        function place(dx = 0) {
            const scale = parseFloat(getComputedStyle(ring).getPropertyValue('--s')) || 1;
            items.forEach((el, k) => {
                let o = mod(k - at);
                if (o > n / 2) o -= n;
                const f = o + dx / step(), a = Math.abs(f);
                const shown = Math.abs(o) <= 2;
                el.style.display = shown ? 'block' : 'none';
                if (!shown) return;
                el.style.setProperty('--s', 1);
                el.style.transform = `translateX(${(f * step()).toFixed(1)}px) scale(${(scale * (1 - Math.min(a, 2) * .34)).toFixed(3)})`;
                el.style.opacity = a > 1.7 ? 0 : (1 - a * .35).toFixed(2);
                el.style.filter = a < .05 ? '' : `blur(${(a * 3).toFixed(1)}px)`;
                el.style.zIndex = 5 - Math.round(a);
                $('.pc', el).style.setProperty('--ry', `${(-24 - f * 26).toFixed(1)}deg`);
            });
        }
        const panels = new Map();
        let loading;
        async function show(id) {
            clearTimeout(loading);
            if (!wide.matches) return;
            if (panels.has(id)) { swap(side, panels.get(id)); return; }
            loading = setTimeout(async () => {
                const html = await panel(id, true);
                if (html && items[at].dataset.ringItem === id) { panels.set(id, html); swap(side, html); }
            }, side.childElementCount ? 260 : 0);
        }
        function now(first) {
            const el = items[at], d = el.dataset;
            place();
            paint(d.colour, d.cover);
            $('[data-now-sub]').textContent = d.sub;
            $('[data-now-name]').textContent = d.name;
            $('[data-now-value]').textContent = d.value;
            $('[data-now-link]').href = `/items/${d.ringItem}`;
            spines.forEach(s => {
                const on = s.dataset.spine === d.ringItem;
                s.classList.toggle('on', on);
                if (on) { const b = s.parentElement; b.scrollTo({ left: s.offsetLeft - b.clientWidth / 2 + s.offsetWidth / 2, behavior: first ? 'auto' : 'smooth' }); }
            });
            show(d.ringItem);
            try { sessionStorage.setItem('cb-piece', d.ringItem); } catch { /* no storage */ }
        }
        const go = by => { at = mod(at + by); now(); };
        drag(ring, {
            move: dx => place(dx),
            end: (dx, e, cancelled) => {
                if (Math.abs(dx) > 5) { go(Math.abs(dx) < 44 ? 0 : Math.round(-dx / step()) || (dx < 0 ? 1 : -1)); return; }
                if (cancelled) return;
                const r = ring.getBoundingClientRect(), x = (e.clientX - r.left) / r.width;
                if (x < .22) go(-1); else if (x > .78) go(1); else location.href = `/items/${items[at].dataset.ringItem}`;
            },
        });
        ring.addEventListener('keydown', e => {
            if (e.key === 'ArrowRight') go(1); else if (e.key === 'ArrowLeft') go(-1);
            else if (e.key === 'Enter') location.href = `/items/${items[at].dataset.ringItem}`; else return;
            e.preventDefault();
        });
        spines.forEach(s => s.addEventListener('click', e => {
            if (e.metaKey || e.ctrlKey || s.classList.contains('on')) return;
            const k = items.findIndex(el => el.dataset.ringItem === s.dataset.spine);
            if (k >= 0) { e.preventDefault(); at = k; now(); }
        }));
        window.addEventListener('resize', () => { place(); if (!side.childElementCount) show(items[at].dataset.ringItem); });
        document.addEventListener('valued', e => {
            const el = items.find(x => x.dataset.ringItem === String(e.detail.id));
            if (!el) return;
            const amount = t => parseFloat(String(t).replace(/[^\d.]/g, '')) || 0;
            const total = $('[data-roll=total]');
            const change = (e.detail.value || 0) - amount(el.dataset.value);
            el.dataset.value = euro(e.detail.value);
            panels.delete(el.dataset.ringItem);
            roll(total, euro(Math.round(amount(total.dataset.text) + change)));
            $('[data-now-value]').textContent = el.dataset.value;
        });
        now(true);

        const ago = { 31: 'than a month ago', 92: 'than three months ago', 366: 'than a year ago', 1827: 'than five years ago', 0: 'than when you started' };
        function range(days) {
            $$('[data-range]', studio).forEach(b => b.setAttribute('aria-pressed', Number(b.dataset.range) === days ? 'true' : 'false'));
            const today = all.length ? all[all.length - 1].t : Date.now(), from = today - days * 864e5;
            let points = days ? all.filter(p => p.t >= from) : all;
            const before = days ? all.filter(p => p.t < from).pop() : null;
            if (before) points = [{ t: from, v: before.v }, ...points];
            horizon(studio, points);
            if (all.length < 3) return;
            const change = Math.round(points[points.length - 1].v - points[0].v);
            const since = before || !days ? ago[days] : `since ${new Date(points[0].t).toLocaleDateString('en-IE', { day: 'numeric', month: 'long', timeZone: 'UTC' })}`;
            const than = before || !days ? ago[days] : since.replace('since', 'than on');
            $('[data-moved]').textContent = change === 0 ? `The same as ${than.replace('than ', '')}` : `${euro(Math.abs(change))} ${change > 0 ? 'more' : 'less'} ${than}`;
        }
        $$('[data-range]', studio).forEach(b => b.addEventListener('click', () => range(Number(b.dataset.range))));
        range(92);
    }

    /* ---------- The shelf: the first tap pulls a spine out, the second opens it; typing dims the rest ---------- */
    const pulled = $('[data-pulled]');
    if (pulled) {
        const spines = $$('[data-spine]');
        const pull = s => {
            spines.forEach(x => x.classList.toggle('on', x === s));
            $('[data-pulled-name]').textContent = s.dataset.name;
            $('[data-pulled-sub]').textContent = s.dataset.sub;
            $('[data-pulled-value]').textContent = s.dataset.value;
            $('[data-pulled-link]').href = s.href;
            paint(getComputedStyle(s).getPropertyValue('--pc').trim(), s.dataset.cover);
        };
        spines.forEach(s => s.addEventListener('click', e => {
            if (e.metaKey || e.ctrlKey || s.classList.contains('on')) return;
            e.preventDefault();
            pull(s);
            if (pulled.getBoundingClientRect().bottom < 0) toast(`${s.dataset.name}, ${s.dataset.value}. Tap again to open it.`);
        }));
        pull(spines[0]);
    }
    const plain = t => t.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
    $('[data-live-filter]')?.addEventListener('input', e => {
        const words = plain(e.target.value).split(/\s+/).filter(Boolean);
        const fits = t => words.every(w => plain(t).includes(w));
        $$('[data-spine]').forEach(s => s.classList.toggle('dim', !fits(`${s.dataset.name} ${s.dataset.sub}`)));
        $$('.board-box').forEach(b => { b.hidden = !$('[data-spine]:not(.dim)', b); });
        $$('.shelf .card-item, .table tbody tr').forEach(c => { c.hidden = !fits(c.textContent); });
    });

    /* ---------- Close up: its price over the year, and what the copy has ---------- */
    const closeup = $('.closeup');
    const itemId = closeup?.dataset.item;
    if (closeup) {
        horizon(closeup, readPoints(closeup));
        const slot = $('[data-price-slot]');
        const pc = $('.pc', closeup);
        const labels = { Loose: 'Loose', Boxed: 'Boxed, no manual', Complete: 'Complete in box', Sealed: 'New, sealed', PartsOnly: 'Box or manual only', Unknown: 'Nothing ticked yet' };
        const parts = $('[data-parts]');
        const attr = { hasItem: 'item', hasBox: 'box', hasManual: 'manual', isSealed: 'sealed' };
        const draw = state => {
            $$('[data-part]', parts).forEach(b => b.setAttribute('aria-pressed', state[b.dataset.part] ? 'true' : 'false'));
            Object.entries(attr).forEach(([k, a]) => { if (state[k]) pc.dataset[a] = 'true'; else delete pc.dataset[a]; });
            pc.closest('[data-stage]').dispatchEvent(new Event('piece'));
        };
        let busy = false;
        parts.addEventListener('click', async e => {
            const button = e.target.closest('[data-part]');
            if (!button || busy) return;
            const before = Object.fromEntries($$('[data-part]', parts).map(b => [b.dataset.part, b.getAttribute('aria-pressed') === 'true']));
            const state = { ...before, [button.dataset.part]: !before[button.dataset.part] };
            if (button.dataset.part === 'isSealed' && state.isSealed) state.hasItem = state.hasBox = state.hasManual = true;
            if (button.dataset.part !== 'isSealed' && !state[button.dataset.part]) state.isSealed = false;
            draw(state);
            busy = true;
            const item = await post(`/items/${itemId}/parts`, state);
            if (!item) { draw(before); busy = false; return; }
            const sub = $('[data-sub]');
            sub.textContent = sub.textContent.replace(/·[^·]*$/, `· ${labels[item.completeness] || ''}`);
            const html = await panel(itemId);
            if (html) swap(slot, html);
            busy = false;
        });
        // "Checking them again now…": the new price comes in by itself.
        if ($('[data-checking]')) setTimeout(async () => {
            const html = await panel(itemId);
            if (html) swap(slot, html);
            const note = $('[data-checking]');
            if (note) note.textContent = 'Checked just now.';
        }, 9000);
        $('[data-back]')?.addEventListener('click', e => {
            if (document.referrer.startsWith(location.origin) && history.length > 1 && !/\/add|\/items\//.test(new URL(document.referrer).pathname)) { e.preventDefault(); history.back(); }
        });
    }

    /* ---------- Check: a card a listing, swiped left (not mine) or right (mine) ---------- */
    const asks = $('[data-asks]');
    if (asks) {
        const cards = $$('[data-ask]', asks);
        const said = [];
        let k = 0;
        const facing = () => {
            const c = cards[k];
            asks.classList.toggle('last', k === cards.length - 1);
            if (!c) return;
            c.hidden = false;
            paint(c.dataset.colour, c.dataset.cover);
            $('[data-ask-name]').textContent = c.dataset.name;
            $('[data-ask-effect]').textContent = `${c.dataset.now} now, ${c.dataset.then} if it counts`;
            $('[data-ask-left]').textContent = `${k + 1} of ${cards.length}`;
        };
        async function answer(what) {
            const c = cards[k];
            if (!c) return;
            k++;
            c.style.transform = `translateX(${what === 'Mine' ? 120 : -120}%) rotate(${what === 'Mine' ? 14 : -14}deg)`;
            c.style.opacity = 0;
            setTimeout(() => { c.hidden = true; }, 400);
            const line = { name: c.dataset.name, from: c.dataset.now, to: c.dataset.now };
            said.push(line);
            facing();
            const done = post(`/items/${c.dataset.ask}/listing`, { id: c.dataset.listing, verdict: what }).then(item => { if (item) line.to = euro(item.value); });
            try { sessionStorage.removeItem('cb-check'); } catch { /* no storage */ }
            if (k < cards.length) return;
            await done;
            asks.hidden = true;
            $('[data-ask-title]').textContent = 'All sorted';
            $('[data-ask-lead]').textContent = 'Thanks. Collectbl remembers, also when the same thing is listed again.';
            const list = $('[data-answers]');
            list.hidden = false;
            list.innerHTML = said.map((l, i) => `<div style="animation-delay:${Math.min(i, 8) * 60}ms"><span>${esc(l.name)}</span><b>${esc(l.from === l.to ? l.to : `${l.from} → ${l.to}`)}</b></div>`).join('');
            $$('[data-check-count]').forEach(el => { el.hidden = true; });
        }
        cards.forEach(c => drag(c, {
            move: dx => { c.style.transform = `translateX(${dx}px) rotate(${dx * .05}deg)`; $('.pc', c).style.setProperty('--ry', `${-26 + dx * .4}deg`); },
            end: dx => { if (Math.abs(dx) > 90) answer(dx > 0 ? 'Mine' : 'NotMine'); else c.style.transform = ''; },
        }));
        $$('[data-answer]', asks).forEach(b => b.addEventListener('click', () => answer(b.dataset.answer)));
        document.addEventListener('keydown', e => {
            if (e.target.matches('input, textarea, select') || k >= cards.length) return;
            if (e.key === 'ArrowLeft') answer('NotMine'); else if (e.key === 'ArrowRight') answer('Mine');
        });
        facing();
    }
    // The number on Check's tab, asked for at most every ten minutes.
    const counts = $$('[data-check-count]');
    if (counts.length && !asks) {
        const showCount = n => counts.forEach(el => { el.textContent = n; el.hidden = !n; });
        let kept = null;
        try { kept = JSON.parse(sessionStorage.getItem('cb-check') || 'null'); } catch { /* no storage */ }
        if (kept && Date.now() - kept.at < 6e5) showCount(kept.n);
        else setTimeout(async () => {
            try {
                const result = await (await fetch('/collection/check/count', { credentials: 'same-origin', headers: { Accept: 'application/json' } })).json();
                if (!result.isValid) return;
                showCount(result.data || 0);
                sessionStorage.setItem('cb-check', JSON.stringify({ n: result.data || 0, at: Date.now() }));
            } catch { /* the number just isn't there */ }
        }, 600);
    }
    if ($('[data-checking-sets]')) setTimeout(() => { if (!document.hidden) location.reload(); }, 20000);

    /* ---------- Add: a photo of a shelf ---------- */
    const snap = $('[data-snap]');
    if (snap && $('[data-snap-file]', snap)) {
        const box = $('[data-snap-box]', snap), note = $('[data-snap-note]', snap), again = $('[data-snap-again]', snap);
        let photo = null;
        async function send() {
            box.classList.add('busy');
            again.hidden = true;
            note.textContent = 'Reading the names…';
            const data = await post('/add/photo', { image: photo, mimeType: 'image/jpeg' });
            box.classList.remove('busy');
            if (data && data.count) {
                note.textContent = `Found ${data.count}. Looking them up…`;
                const form = $('[data-snap-form]', snap);
                form.elements.text.value = data.text;
                form.requestSubmit();
                return;
            }
            note.textContent = data ? data.problem || 'No names could be read. Get closer, with the light on the spines.' : 'That didn’t go through.';
            again.hidden = false;
        }
        $('[data-snap-file]', snap).addEventListener('change', async e => {
            const file = e.target.files[0];
            if (!file) return;
            try {
                const picture = await createImageBitmap(file, { imageOrientation: 'from-image' });
                const k = Math.min(1, 1800 / Math.max(picture.width, picture.height));
                const canvas = document.createElement('canvas');
                canvas.width = Math.round(picture.width * k); canvas.height = Math.round(picture.height * k);
                canvas.getContext('2d').drawImage(picture, 0, 0, canvas.width, canvas.height);
                const url = canvas.toDataURL('image/jpeg', .85);
                photo = url.slice(url.indexOf(',') + 1);
                const img = $('[data-snap-img]', snap);
                img.src = url; img.hidden = false;
                $('[data-snap-label]', snap).hidden = true;
                box.classList.add('done');
                send();
            } catch { toast('That file isn’t a photo Collectbl can open.', true); }
            e.target.value = '';
        });
        again.addEventListener('click', send);
    }

    /* ---------- Add: "I'm in a shop" ---------- */
    const dealSlot = $('[data-deal-slot]');
    async function deal(href) {
        dealSlot.innerHTML = '<p class="soft">Asking eBay what it goes for…</p>';
        dealSlot.scrollIntoView({ behavior: reduceMotion ? 'auto' : 'smooth', block: 'start' });
        let response = null, text = '';
        try { response = await fetch(href.replace('/add/new', '/add/deal'), { credentials: 'same-origin' }); text = await response.text(); } catch { /* below */ }
        if (!response?.ok || !(response.headers.get('content-type') || '').includes('html')) {
            dealSlot.innerHTML = `<p class="price-note">${esc(response?.ok ? text : 'Can’t reach Collectbl right now.')}</p>`;
            return;
        }
        dealSlot.innerHTML = text;
        const box = $('[data-deal]', dealSlot);
        paint(box.dataset.colour, box.dataset.cover);
        if (box.dataset.cover) window.cbColour.read(box.dataset.cover).then(c => { if (c) $('.pc', box).style.setProperty('--pc', c); });
        $$('[data-stage]', box).forEach(stage);
        const range = $('[data-deal-range]', box);
        if (!range) return;
        const tiers = $$('[data-deal-tier]', box), say = $('[data-deal-verdict]', box), asked = $('[data-deal-asked]', box), buy = $('[data-deal-buy]', box), pc = $('.pc', box);
        const judge = () => {
            const t = tiers.find(b => b.getAttribute('aria-pressed') === 'true').dataset;
            const a = Number(range.value), usual = Number(t.price), gap = Math.round(Math.abs(usual - a)), f = a / usual;
            const [mood, title] = f <= .7 ? ['good', 'Take it'] : f <= .92 ? ['good', 'Good deal'] : f <= 1.1 ? ['', 'Fair price'] : f <= 1.35 ? ['', 'A bit dear'] : ['bad', 'Leave it'];
            say.className = `deal-verdict ${mood}`;
            $('b', say).textContent = title;
            $('p', say).textContent = `${gap < 1 ? 'Exactly what it goes for' : `${euro(gap)} ${a < usual ? 'under' : 'over'} the usual ${euro(usual)}`}. Most go for ${euro(Number(t.low))} to ${euro(Number(t.high))}${t.trust === 'Thin' ? `, but that's from only ${t.count} listings: be careful` : ''}.`;
            roll(asked, euro(a));
            buy.href = `${box.dataset.link}&paid=${a}`;
        };
        const reach = b => { range.max = Math.max(10, Math.ceil(Number(b.dataset.high) * 1.8 / 10) * 10); };
        reach(tiers.find(b => b.getAttribute('aria-pressed') === 'true'));
        tiers.forEach(b => b.addEventListener('click', () => {
            reach(b);
            tiers.forEach(x => x.setAttribute('aria-pressed', x === b ? 'true' : 'false'));
            if (b.dataset.dealTier === 'Loose') delete pc.dataset.box; else pc.dataset.box = 'true';
            if (b.dataset.dealTier === 'Sealed') pc.dataset.sealed = 'true'; else delete pc.dataset.sealed;
            $('[data-stage]', box).dispatchEvent(new Event('piece'));
            judge();
        }));
        range.addEventListener('input', judge);
        judge();
    }
    if (dealSlot) document.addEventListener('click', e => {
        const a = e.target.closest('[data-add-results] a.chip, a[data-pick]');
        if (!a || e.metaKey || e.ctrlKey) return;
        e.preventDefault();
        deal(a.getAttribute('href'));
    });

    /* ---------- Forms that ask first ---------- */
    document.addEventListener('submit', e => {
        const form = e.target.closest('form[data-confirm]');
        if (form && !confirm(form.dataset.confirm)) e.preventDefault();
    });

    /* ---------- Dialogs ---------- */
    document.addEventListener('click', e => {
        const opener = e.target.closest('[data-open]');
        if (opener) { $('#' + opener.dataset.open)?.showModal(); return; }
        const closer = e.target.closest('[data-close]');
        if (closer) { closer.closest('dialog')?.close(); return; }
        if (e.target.tagName === 'DIALOG') {
            const r = e.target.getBoundingClientRect();
            if (e.clientX < r.left || e.clientX > r.right || e.clientY < r.top || e.clientY > r.bottom) e.target.close();
        }
    });
    $$('dialog[data-open-at-start="true"]').forEach(d => d.showModal());

    /* ---------- An item: check eBay now, or with other words ---------- */
    async function checkPrice(button, body) {
        button.classList.add('busy');
        const text = button.innerHTML;
        button.textContent = 'Checking eBay…';
        const result = await post(`/items/${itemId}/price`, body);
        button.classList.remove('busy');
        button.innerHTML = text;
        if (result) location.reload();
    }
    $('[data-price-check]')?.addEventListener('click', e => checkPrice(e.currentTarget, { setQuery: false }));
    $('[data-price-query]')?.addEventListener('submit', e => {
        e.preventDefault();
        checkPrice($('button[type=submit]', e.target), { setQuery: true, query: e.target.elements.query.value });
    });
    $('[data-price-reset]')?.addEventListener('click', e => checkPrice(e.currentTarget, { setQuery: true, query: '' }));

    /* ---------- The item form: shelf or wishlist, the platform's word for the game, sealed means everything ---------- */
    $$('[data-item-form]').forEach(form => {
        const media = JSON.parse(form.dataset.media || '{}');
        const kind = form.elements.Kind?.value;
        const sync = () => {
            const wish = form.querySelector('[data-status]:checked')?.value === 'Wishlist';
            $$('[data-own-only]', form).forEach(el => { el.hidden = wish; });
            $$('[data-wish-only]', form).forEach(el => { el.hidden = !wish; });
        };
        const word = () => {
            const label = $('[data-item-part]', form);
            if (!label || kind !== 'Game') return;
            label.textContent = { disc: 'Disc', card: 'Game card' }[media[form.elements.PlatformKey.value]] || 'Cartridge';
        };
        $$('[data-status]', form).forEach(r => r.addEventListener('change', sync));
        form.elements.PlatformKey?.addEventListener('change', word);
        const sealed = form.querySelector('input[type=checkbox][name=IsSealed]');
        sealed?.addEventListener('change', () => {
            if (sealed.checked) ['HasItem', 'HasBox', 'HasManual'].forEach(n => { form.querySelector(`input[type=checkbox][name=${n}]`).checked = true; });
        });
        sync();
        word();
    });

    /* ---------- The collection's filters apply as soon as they change ---------- */
    $$('form[data-autosubmit]').forEach(form => form.addEventListener('change', e => { if (!e.target.matches('[data-live-filter]')) form.requestSubmit(); }));

    /* ---------- Add: the live search ---------- */
    const add = $('[data-add]');
    if (add) {
        const q = $('[data-add-q]', add);
        const platform = $('[data-add-platform]', add);
        const results = $('[data-add-results]', add);
        const wishlist = add.dataset.wishlist === 'true';
        let timer;
        let latest = 0;
        const cover = id => `https://images.igdb.com/igdb/image/upload/t_cover_small/${encodeURIComponent(id)}.jpg`;
        const platforms = JSON.parse(document.getElementById('platforms-json')?.textContent || '{}');
        async function search() {
            const text = q.value.trim();
            if (text.length < 2) { results.innerHTML = '<p class="faint">Type a name: the catalog has every game, with its cover.</p>'; return; }
            const ticket = ++latest;
            results.innerHTML = '<div class="skeleton"></div><div class="skeleton"></div><div class="skeleton"></div>';
            const data = await get(`/add/search?q=${encodeURIComponent(text)}&platform=${encodeURIComponent(platform.value)}`);
            if (ticket !== latest) return;
            if (!data) { results.innerHTML = ''; return; }
            if (data.problem) { results.innerHTML = `<p class="note err">${esc(data.problem)}</p>`; return; }
            if (!data.games.length) {
                results.innerHTML = `<p class="soft">Nothing called “${esc(text)}”. Try fewer words, or <a class="link" href="/add/new?kind=Game&name=${encodeURIComponent(text)}${wishlist ? '&wishlist=true' : ''}">add it by hand</a>.</p>`;
                return;
            }
            results.innerHTML = data.games.map(g => {
                const keys = platform.value ? g.platforms.filter(p => p === platform.value) : g.platforms;
                const chips = keys.map(key => {
                    const p = platforms[key] || { name: key, colour: '#8E8B84' };
                    const href = `/add/new?kind=Game&igdb=${g.id}&platform=${encodeURIComponent(key)}&name=${encodeURIComponent(g.name)}`
                        + (g.coverImageId ? `&cover=${encodeURIComponent(g.coverImageId)}` : '') + (g.year ? `&year=${g.year}` : '') + (wishlist ? '&wishlist=true' : '');
                    return `<a class="chip" href="${href}"><i style="background:${esc(p.colour)}"></i>${esc(p.name)}</a>`;
                }).join('');
                return `<div class="result">
                    <span class="result-cover">${g.coverImageId ? `<img src="${cover(g.coverImageId)}" alt="" loading="lazy" />` : ''}</span>
                    <span class="result-text"><span class="result-name">${esc(g.name)}${g.year ? `<small>${g.year}</small>` : ''}</span><span class="chips">${chips}</span></span>
                </div>`;
            }).join('');
        }
        q?.addEventListener('input', () => { clearTimeout(timer); timer = setTimeout(search, 260); });
        platform?.addEventListener('change', search);
        $('[data-add-search]', add)?.addEventListener('submit', e => { e.preventDefault(); search(); });
        if (q && q.value.trim().length >= 2) search();

        /* ---------- Add: the barcode ---------- */
        const dialog = $('[data-scan-dialog]');
        const view = $('[data-scan-view]', dialog);
        const video = $('[data-scan-video]', dialog);
        let stream = null;
        const stop = () => { stream?.getTracks().forEach(t => t.stop()); stream = null; };
        dialog?.addEventListener('close', stop);
        async function lookup(code) {
            const digits = String(code).replace(/\D/g, '');
            stop();
            dialog.close();
            toast('Looking it up…');
            const found = await get(`/add/barcode?code=${encodeURIComponent(digits)}`);
            if (!found) return;
            if (!found.found) { toast('No listing has that barcode. Search by name instead.', true); q.focus(); return; }
            q.value = found.query || found.title || '';
            if (found.platformKey && platform.querySelector(`option[value="${found.platformKey}"]`)) platform.value = found.platformKey;
            search();
        }
        $('[data-scan]', add)?.addEventListener('click', async () => {
            dialog.showModal();
            if (!('BarcodeDetector' in window) || !navigator.mediaDevices?.getUserMedia) return;
            try {
                const detector = new window.BarcodeDetector({ formats: ['ean_13', 'ean_8', 'upc_a', 'upc_e'] });
                stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } });
                video.srcObject = stream;
                view.hidden = false;
                await video.play();
                const tick = async () => {
                    if (!stream) return;
                    try {
                        const codes = await detector.detect(video);
                        if (codes.length) { lookup(codes[0].rawValue); return; }
                    } catch { /* a frame that couldn't be read */ }
                    requestAnimationFrame(tick);
                };
                tick();
            } catch {
                view.hidden = true;
            }
        });
        $('[data-scan-form]')?.addEventListener('submit', e => { e.preventDefault(); lookup(e.target.elements.code.value); });
    }

    /* ---------- Settings: the colour ---------- */
    const accents = $('[data-accents]');
    if (accents) {
        const pick = key => $$('[data-accent-pick]', accents).forEach(b => b.setAttribute('aria-checked', b.dataset.accentPick === key ? 'true' : 'false'));
        accents.addEventListener('click', async e => {
            const button = e.target.closest('[data-accent-pick]');
            if (!button) return;
            const before = root.dataset.accent;
            const key = button.dataset.accentPick;
            if (key === before) return;
            root.dataset.accent = key;
            pick(key);
            const result = await post('/settings/accent', { accent: key });
            if (!result) { root.dataset.accent = before; pick(before); return; }
            toast(`${$('span:last-child', button)?.textContent || 'New colour'} it is`);
        });
    }

    /* ---------- Import a list and Find covers: each line's catalog game, its cover, and other words to search ---------- */
    function pickChanged(select) {
        const row = select.closest('[data-import-row]');
        if (!row) return;
        const option = select.options[select.selectedIndex];
        const thumb = $('[data-import-thumb]', row);
        const src = option?.dataset.cover;
        let img = $('img', thumb);
        if (src) {
            if (!img) { img = document.createElement('img'); img.alt = ''; thumb.textContent = ''; thumb.appendChild(img); }
            img.src = src;
        } else if (img) {
            img.remove();
            thumb.innerHTML = `<i>${esc(thumb.dataset.short || '')}</i>`;
        }
        const name = $('.import-name b', row);
        const parts = (option?.value || '').split('~');
        if (name && !row.hasAttribute('data-keep-name') && parts.length === 4) name.textContent = parts[3];
        const tick = $('.import-tick input', row);
        if (tick && row.hasAttribute('data-needs-pick')) tick.checked = option?.value !== '';
        row.classList.remove('unsure', 'bad', 'ok');
        row.classList.add(option?.value || !row.hasAttribute('data-needs-pick') ? 'ok' : 'bad');
    }
    document.addEventListener('change', e => { if (e.target.matches && e.target.matches('[data-import-pick]')) pickChanged(e.target); });

    async function pickerSearch(picker) {
        const q = $('[data-picker-q]', picker);
        const note = $('[data-picker-note]', picker);
        const button = $('[data-picker-go]', picker);
        const words = q.value.trim();
        if (words.length < 2) { q.focus(); return; }
        button.classList.add('busy');
        note.textContent = '';
        const data = await get(`/add/search?q=${encodeURIComponent(words)}&platform=${encodeURIComponent(picker.dataset.platform || '')}`);
        button.classList.remove('busy');
        if (!data) { note.textContent = 'The catalog didn\'t answer: try again.'; return; }
        const needCover = picker.dataset.needCover === 'true';
        const games = (data.games || []).filter(g => !needCover || g.coverImageId).slice(0, 8);
        if (!games.length) { note.textContent = data.problem || `Nothing for “${words}” on this platform.`; return; }
        const select = $('select', picker);
        const leave = $('option[data-leave]', select);
        $$('option:not([data-leave])', select).forEach(o => o.remove());
        games.forEach(g => {
            const o = document.createElement('option');
            o.value = `${g.id}~${g.year ?? ''}~${g.coverImageId ?? ''}~${g.name}`;
            o.dataset.cover = g.coverImageId ? `https://images.igdb.com/igdb/image/upload/t_cover_small/${g.coverImageId}.jpg` : '';
            o.textContent = g.name + (g.year ? ` (${g.year})` : '');
            select.insertBefore(o, leave);
        });
        select.selectedIndex = 0;
        $('[data-picker-select]', picker).hidden = false;
        const row = picker.closest('[data-import-row]');
        $('[data-picker-empty]', row)?.remove();
        note.textContent = `${games.length} found: pick the right one.`;
        pickChanged(select);
        select.focus();
    }
    document.addEventListener('click', e => {
        const go = e.target.closest && e.target.closest('[data-picker-go]');
        if (go) { e.preventDefault(); pickerSearch(go.closest('[data-catalog-picker]')); }
    });
    document.addEventListener('keydown', e => {
        if (e.key === 'Enter' && e.target.matches && e.target.matches('[data-picker-q]')) {
            e.preventDefault();
            pickerSearch(e.target.closest('[data-catalog-picker]'));
        }
    });
    document.addEventListener('submit', e => {
        if (!e.target.matches('[data-import-form]')) return;
        const b = e.submitter || $('button[type=submit]', e.target);
        if (b) b.classList.add('busy');
    });

    if ('serviceWorker' in navigator && location.protocol === 'https:') {
        navigator.serviceWorker.register('/sw.js').catch(() => { });
    }
})();
