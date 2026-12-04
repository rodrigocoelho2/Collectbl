/* Collectbl — the page scripts: covers that sharpen as they load, numbers that count up, the value chart's ranges,
   the item page's parts and price guide, the live search and the barcode scanner of Add, and the colour swatches.
   Everything also works without it, a little less smoothly. */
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
    const loaded = img => img.classList.add('is-loaded');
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

    /* ---------- Numbers count up ---------- */
    (function countUp() {
        const items = $$('[data-count]');
        if (!items.length || reduceMotion) return;
        const start = performance.now();
        const finals = items.map(el => ({ el, to: parseFloat(el.dataset.count), money: el.classList.contains('value-big') }));
        function frame(now) {
            const p = Math.min(1, (now - start) / 1000);
            const eased = 1 - Math.pow(1 - p, 3);
            finals.forEach(({ el, to, money }) => {
                const value = p < 1 ? to * eased : to;
                el.textContent = money ? euro(p < 1 ? Math.round(value) : value) : Math.round(value).toLocaleString('en-IE');
            });
            if (p < 1) requestAnimationFrame(frame);
        }
        requestAnimationFrame(frame);
    })();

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

    /* ---------- Charts: a path over time (the same drawing as Helpers/Charts.cs) ---------- */
    function paths(points, width, height) {
        if (!points.length) return { line: '', area: '' };
        const series = points.length === 1 ? [{ t: points[0].t - 864e5, v: points[0].v }, points[0]] : points;
        const first = series[0].t;
        const span = Math.max(864e5, series[series.length - 1].t - first);
        let min = Math.min(...series.map(p => p.v));
        let max = Math.max(...series.map(p => p.v));
        if (max === min) { min -= Math.max(1, Math.abs(min) * .1); max += Math.max(1, Math.abs(max) * .1); }
        const pad = (max - min) * .12;
        min -= pad; max += pad;
        const line = series.map((p, i) => `${i ? ' L' : 'M'}${((p.t - first) / span * width).toFixed(1)} ${(height - (p.v - min) / (max - min) * height).toFixed(1)}`).join('');
        return { line, area: `${line} L${width} ${height} L0 ${height} Z` };
    }
    const day = text => new Date(text + 'T00:00:00Z').getTime();
    const shortDate = t => new Date(t).toLocaleDateString('en-IE', { day: 'numeric', month: 'short', timeZone: 'UTC' });

    /* ---------- Home: the value chart's ranges ---------- */
    const chart = $('[data-chart]');
    if (chart) {
        const all = JSON.parse($('[data-points]', chart)?.textContent || '[]').map(p => ({ t: day(p.d), v: p.v }));
        const words = { 31: 'in the last month', 92: 'in the last 3 months', 366: 'in the last year', 1827: 'in the last 5 years', 0: 'since you started' };
        $$('[data-range]', chart).forEach(button => button.addEventListener('click', () => {
            $$('[data-range]', chart).forEach(b => b.setAttribute('aria-selected', b === button ? 'true' : 'false'));
            const days = parseInt(button.dataset.range, 10);
            const today = all.length ? all[all.length - 1].t : Date.now();
            let points = all;
            if (days > 0 && all.length) {
                const from = today - days * 864e5;
                points = all.filter(p => p.t >= from);
                const before = all.filter(p => p.t < from).pop();
                if (before) points = [{ t: from, v: before.v }, ...points];
            }
            const drawn = paths(points, 800, 180);
            $('[data-line]', chart).setAttribute('d', drawn.line);
            $('[data-area]', chart).setAttribute('d', drawn.area);
            const axis = $('[data-axis]', chart);
            if (axis && points.length) axis.innerHTML = `<span>${esc(shortDate(points[0].t))}</span><span>Today</span>`;
            const change = points.length > 1 ? points[points.length - 1].v - points[0].v : 0;
            const pct = points.length > 1 && points[0].v > 0 ? Math.abs(change / points[0].v * 100) : 0;
            const pill = $('[data-change]', chart);
            pill.className = 'pill ' + (change > 0 ? 'up' : change < 0 ? 'down' : 'flat');
            pill.textContent = `${change >= 0 ? '▲' : '▼'} ${euro(Math.abs(change))} · ${pct.toLocaleString('en-IE', { maximumFractionDigits: 1 })}%`;
            $('[data-range-words]', chart).textContent = words[days] || '';
        }));
    }

    /* ---------- An item: the price guide's conditions ---------- */
    const guide = $('[data-guide]');
    if (guide) {
        const history = JSON.parse($('[data-history]', guide)?.textContent || '[]');
        const key = { Loose: 'l', Complete: 'c', Sealed: 's' };
        $$('[data-tier-pick]', guide).forEach(button => button.addEventListener('click', () => {
            $$('[data-tier-pick]', guide).forEach(b => b.setAttribute('aria-selected', b === button ? 'true' : 'false'));
            const line = $('[data-line]', guide);
            if (!line) return;
            const k = key[button.dataset.tierPick];
            const points = history.filter(d => d[k] !== null && d[k] !== undefined).map(d => ({ t: day(d.d), v: d[k] }));
            line.setAttribute('d', paths(points, 800, 150).line);
        }));
    }

    /* ---------- An item: what the copy has (the value follows) ---------- */
    const parts = $('[data-parts]');
    const itemId = $('[data-item]')?.dataset.item;
    if (parts && itemId) {
        const labels = { Loose: 'Loose', Boxed: 'Boxed, no manual', Complete: 'Complete in box', Sealed: 'New, sealed', PartsOnly: 'Box or manual only', Unknown: 'Nothing ticked yet' };
        const sources = { Manual: 'Your own value', Guide: 'From eBay listings', None: 'No price yet' };
        let busy = false;
        parts.addEventListener('click', async e => {
            const button = e.target.closest('[data-part]');
            if (!button || busy) return;
            const state = Object.fromEntries($$('[data-part]', parts).map(b => [b.dataset.part, b.getAttribute('aria-pressed') === 'true']));
            state[button.dataset.part] = !state[button.dataset.part];
            if (button.dataset.part === 'isSealed' && state.isSealed) { state.hasItem = state.hasBox = state.hasManual = true; }
            if (button.dataset.part !== 'isSealed' && !state[button.dataset.part]) state.isSealed = false;
            const before = new Map($$('[data-part]', parts).map(b => [b, b.getAttribute('aria-pressed')]));
            $$('[data-part]', parts).forEach(b => b.setAttribute('aria-pressed', state[b.dataset.part] ? 'true' : 'false'));
            busy = true;
            const item = await post(`/items/${itemId}/parts`, state);
            busy = false;
            if (!item) { before.forEach((value, b) => b.setAttribute('aria-pressed', value)); return; }
            const completeness = labels[item.completeness] || '';
            $('[data-completeness]').textContent = completeness;
            $('[data-value]').textContent = euro(item.value);
            const note = $('[data-value-note]');
            if (note) note.textContent = `${completeness} · ${sources[item.valueSource] || ''}`;
            const gain = $('[data-gain]');
            if (gain && item.value !== null && item.paidPrice !== null) {
                const g = item.value - item.paidPrice;
                gain.textContent = (g >= 0 ? '+' : '') + euro(g);
                const card = $('[data-gain-card]');
                card.classList.toggle('gain', g >= 0);
                card.classList.toggle('loss', g < 0);
                const pct = $('[data-gain-pct]');
                if (pct && item.paidPrice > 0) pct.textContent = `${g >= 0 ? '+' : '−'}${Math.abs(Math.round(g / item.paidPrice * 100))}% on what you paid`;
            }
            const tierFor = { Loose: 'Loose', Boxed: 'Complete', Complete: 'Complete', Sealed: 'Sealed' }[item.completeness];
            if (tierFor) $(`[data-tier-pick="${tierFor}"]`)?.click();
        });
    }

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
    // The page said "checking eBay…": look again in a few seconds.
    if ($('[data-checking]')) setTimeout(() => location.reload(), 9000);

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
    $$('form[data-autosubmit]').forEach(form => form.addEventListener('change', () => form.requestSubmit()));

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
            const root = document.documentElement;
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
