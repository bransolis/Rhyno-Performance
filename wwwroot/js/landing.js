// Rhino Performance — interacciones de la página de inicio.
//   1. Carrusel curvo de fotos (se mueve solo y se puede arrastrar)
//   2. Barra superior: marca la sección en la que está el usuario
//   3. Entradas al hacer scroll y contadores
//   4. Galería por categorías con foto ampliada
//   5. Horario por día
//   6. Planes: el elegido se agranda
(function () {
    'use strict';
    const reducido = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    // ---------- 1. Carrusel curvo ----------
    // Cada tarjeta toma su forma según qué tan lejos está del centro,
    // como si estuviera pegada por dentro de un cilindro.
    function carrusel(stage) {
        const cards = Array.from(stage.querySelectorAll('[data-card]'));
        if (!cards.length) return;
        let scroll = 0, vel = 0, drag = null, last = 0;

        function layout() {
            const W = stage.clientWidth, F = W < 820 ? 640 : 1440, u = W / F, C = F / 2, R = C - 14;
            const pitch = 196, span = cards.length * pitch, r = 15;
            const alto = q => 280 + 92 * Math.pow(Math.min(q, 1.2), 2.6);
            stage.style.height = (480 * u) + 'px';
            cards.forEach((el, i) => {
                const b = ((i * pitch - scroll) % span + span) % span;
                const t = b - span / 2 + pitch / 2;
                const x = C + t * (1 + 0.083 * Math.pow(t / R, 2));
                const d = Math.abs(x - C) / R, w = 170 + 48 * d * d;
                const x0 = x - w / 2, x1 = x + w / 2;
                const hl = alto(Math.abs(x0 - C) / R), hr = alto(Math.abs(x1 - C) / R), hm = Math.max(hl, hr);
                const cy = 236 - 12 * d * d;
                const tl = (hm - hl) / 2, tr = (hm - hr) / 2, bl = (hm + hl) / 2, br = (hm + hr) / 2;
                const st = (tr - tl) / w, sb = (br - bl) / w;
                const P = (a, c) => (a * u).toFixed(1) + ' ' + (c * u).toFixed(1);
                const path = 'M' + P(0, tl + r) + 'Q' + P(0, tl) + ' ' + P(r, tl + st * r) + 'L' + P(w - r, tr - st * r) +
                    'Q' + P(w, tr) + ' ' + P(w, tr + r) + 'L' + P(w, br - r) + 'Q' + P(w, br) + ' ' + P(w - r, br - sb * r) +
                    'L' + P(r, bl + sb * r) + 'Q' + P(0, bl) + ' ' + P(0, bl - r) + 'Z';
                el.style.width = (w * u) + 'px';
                el.style.height = (hm * u) + 'px';
                el.style.transform = 'translate(' + (x0 * u) + 'px,' + ((cy - hm / 2) * u) + 'px)';
                el.style.clipPath = "path('" + path + "')";
            });
        }

        function frame(ts) {
            const dt = Math.min(0.05, (ts - (last || ts)) / 1000);
            last = ts;
            if (!drag) {
                if (!reducido) scroll += 50 * dt;          // avanza solo, de derecha a izquierda
                scroll += vel * dt;
                vel *= Math.pow(0.05, dt);                  // la inercia se frena ~95 % por segundo
            }
            layout();
            requestAnimationFrame(frame);
        }

        const unidad = () => stage.clientWidth / (stage.clientWidth < 820 ? 640 : 1440);
        stage.addEventListener('pointerdown', e => {
            drag = { x: e.clientX, t: performance.now() };
            vel = 0;
            stage.classList.add('is-drag');
        });
        window.addEventListener('pointermove', e => {
            if (!drag) return;
            const now = performance.now(), dx = (e.clientX - drag.x) / unidad(), dt = Math.max(1, now - drag.t) / 1000;
            scroll -= dx;
            vel = -dx / dt;
            drag = { x: e.clientX, t: now };
        });
        window.addEventListener('pointerup', () => { drag = null; stage.classList.remove('is-drag'); });
        requestAnimationFrame(frame);
    }

    // ---------- 2. Barra superior ----------
    function barra() {
        const header = document.querySelector('.site-header');
        const links = Array.from(document.querySelectorAll('.main-nav a[data-spy]'));
        const secciones = links.map(a => document.getElementById(a.dataset.spy)).filter(Boolean);
        function alMover() {
            header && header.classList.toggle('is-scrolled', window.scrollY > 20);
            let actual = secciones.length ? secciones[0].id : null;
            secciones.forEach(s => { if (s.getBoundingClientRect().top < 140) actual = s.id; });
            links.forEach(a => {
                const on = a.dataset.spy === actual;
                a.classList.toggle('active', on);
                on ? a.setAttribute('aria-current', 'true') : a.removeAttribute('aria-current');
            });
        }
        window.addEventListener('scroll', alMover, { passive: true });
        alMover();
    }

    // ---------- 3. Entradas al hacer scroll y contadores ----------
    function entradas() {
        const els = document.querySelectorAll('.reveal-on-scroll');
        const contadores = document.querySelectorAll('[data-count]');
        if (!('IntersectionObserver' in window) || reducido) {
            els.forEach(el => el.classList.add('is-in'));
            contadores.forEach(el => el.textContent = el.dataset.count + (el.dataset.suffix || ''));
            return;
        }
        const io = new IntersectionObserver(items => items.forEach(it => {
            if (!it.isIntersecting) return;
            it.target.classList.add('is-in');
            io.unobserve(it.target);
        }), { threshold: 0.15 });
        els.forEach((el, i) => { el.style.transitionDelay = (i % 4) * 0.08 + 's'; io.observe(el); });

        const ioC = new IntersectionObserver(items => items.forEach(it => {
            if (!it.isIntersecting) return;
            ioC.unobserve(it.target);
            const el = it.target, meta = +el.dataset.count, suf = el.dataset.suffix || '', t0 = performance.now();
            (function paso(now) {
                const p = Math.min(1, (now - t0) / 1400), v = Math.round(meta * (1 - Math.pow(1 - p, 3)));
                el.textContent = v + suf;
                if (p < 1) requestAnimationFrame(paso);
            })(t0);
        }), { threshold: 0.5 });
        contadores.forEach(el => ioC.observe(el));

        // Contador de repeticiones del celular de muestra
        const demo = document.querySelector('[data-demo-reps]');
        if (demo) { let n = 1; setInterval(() => { n = n % 12 + 1; demo.textContent = n; }, 900); }
    }

    // ---------- 4. Galería ----------
    function galeria() {
        const modal = document.querySelector('[data-gal-modal]');
        const datosEl = document.getElementById('galeria-data');
        if (!modal || !datosEl) return;
        const datos = JSON.parse(datosEl.textContent || '[]');
        const titulo = modal.querySelector('[data-gal-title]'), grid = modal.querySelector('[data-gal-grid]');
        const zoom = modal.querySelector('[data-gal-zoom]'), zImg = modal.querySelector('[data-gal-zoom-img]'),
            zCap = modal.querySelector('[data-gal-zoom-cap]');
        let seccion = null, actual = -1, origen = null;

        function ampliar(i) {
            actual = (i + seccion.fotos.length) % seccion.fotos.length;
            const f = seccion.fotos[actual];
            zImg.src = f.src;
            zImg.alt = f.titulo || seccion.nombre;
            zCap.textContent = (f.titulo || seccion.nombre) + ' · ' + (actual + 1) + ' de ' + seccion.fotos.length;
            zoom.hidden = false;
            zoom.style.animation = 'none'; void zoom.offsetWidth; zoom.style.animation = '';
            grid.querySelectorAll('.gal-thumb').forEach((b, j) => b.classList.toggle('on', j === actual));
        }

        function abrir(id, boton) {
            seccion = datos.find(s => s.id === id);
            if (!seccion) return;
            origen = boton;
            titulo.textContent = seccion.nombre;
            grid.textContent = '';
            seccion.fotos.forEach((f, i) => {
                const b = document.createElement('button');
                b.type = 'button';
                b.className = 'gal-thumb';
                b.style.animationDelay = (i * 0.04) + 's';
                b.setAttribute('aria-label', 'Ampliar ' + (f.titulo || 'foto ' + (i + 1)));
                const img = document.createElement('img');
                img.src = f.src; img.alt = ''; img.loading = 'lazy';
                b.appendChild(img);
                b.addEventListener('click', () => ampliar(i));
                grid.appendChild(b);
            });
            zoom.hidden = true;
            modal.hidden = false;
            document.body.style.overflow = 'hidden';
            modal.querySelector('[data-gal-close]').focus();
        }

        function cerrar() {
            modal.hidden = true;
            document.body.style.overflow = '';
            origen && origen.focus();
        }

        document.querySelectorAll('[data-galeria]').forEach(b =>
            b.addEventListener('click', () => abrir(+b.dataset.galeria, b)));
        modal.querySelector('[data-gal-close]').addEventListener('click', cerrar);
        modal.querySelector('[data-gal-prev]').addEventListener('click', () => ampliar(actual - 1));
        modal.querySelector('[data-gal-next]').addEventListener('click', () => ampliar(actual + 1));
        modal.addEventListener('click', e => { if (e.target === modal) cerrar(); });
        modal.addEventListener('keydown', e => {
            if (e.key === 'Escape') cerrar();
            if (!zoom.hidden && e.key === 'ArrowRight') ampliar(actual + 1);
            if (!zoom.hidden && e.key === 'ArrowLeft') ampliar(actual - 1);
        });
    }

    // ---------- 5. Horario ----------
    function horario() {
        const pills = Array.from(document.querySelectorAll('.day-pill'));
        pills.forEach(p => p.addEventListener('click', () => {
            pills.forEach(o => {
                const on = o === p;
                o.classList.toggle('on', on);
                o.setAttribute('aria-selected', on ? 'true' : 'false');
                const panel = document.getElementById(o.getAttribute('aria-controls'));
                if (panel) panel.hidden = !on;
            });
        }));
    }

    // ---------- Entrenadores: al pasar el cursor o tocar, la tarjeta crece ----------
    function entrenadores() {
        const fila = document.querySelector('[data-coaches]');
        if (!fila) return;
        const cards = Array.from(fila.querySelectorAll('[data-coach]'));
        function elegir(card) {
            cards.forEach(c => {
                c.classList.toggle('is-on', c === card);
                c.setAttribute('aria-expanded', c === card ? 'true' : 'false');
            });
            if (fila.scrollWidth > fila.clientWidth)
                setTimeout(() => fila.scrollTo({ left: card.offsetLeft - (fila.clientWidth - card.offsetWidth) / 2, behavior: reducido ? 'auto' : 'smooth' }), 120);
        }
        cards.forEach(c => {
            c.addEventListener('mouseenter', () => { if (window.matchMedia('(hover: hover)').matches) elegir(c); });
            c.addEventListener('focus', () => elegir(c));
            c.addEventListener('click', e => { if (!e.target.closest('a')) elegir(c); });
        });
    }

    // ---------- 6. Planes ----------
    function planes() {
        const track = document.querySelector('[data-plans]');
        if (!track) return;
        const cards = Array.from(track.querySelectorAll('[data-plan]'));
        let actual = Math.max(0, cards.findIndex(c => c.classList.contains('is-on')));

        function elegir(i, mover = true) {
            actual = Math.max(0, Math.min(cards.length - 1, i));
            cards.forEach((c, j) => {
                c.classList.toggle('is-on', j === actual);
                c.setAttribute('aria-pressed', j === actual ? 'true' : 'false');
            });
            if (mover) {
                const c = cards[actual];
                track.scrollTo({ left: c.offsetLeft - (track.clientWidth - c.offsetWidth) / 2, behavior: reducido ? 'auto' : 'smooth' });
            }
        }

        cards.forEach((c, i) => {
            c.addEventListener('click', e => { if (!e.target.closest('a')) elegir(i); });
            c.addEventListener('keydown', e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); elegir(i); } });
        });
        document.querySelector('[data-plan-prev]')?.addEventListener('click', () => elegir(actual - 1));
        document.querySelector('[data-plan-next]')?.addEventListener('click', () => elegir(actual + 1));
        setTimeout(() => elegir(actual), 300);
    }

    document.addEventListener('DOMContentLoaded', () => {
        document.querySelectorAll('[data-arc]').forEach(carrusel);
        barra();
        entradas();
        galeria();
        horario();
        entrenadores();
        planes();
    });
})();
