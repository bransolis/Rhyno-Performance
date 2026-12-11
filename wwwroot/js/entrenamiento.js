// Rhino Performance — modo entrenamiento del cliente.
// Un ejercicio a la vez: contador de repeticiones (o cronómetro si es por tiempo),
// series, descanso con cuenta regresiva y, al final, cómo se sintió.
(function () {
    'use strict';
    const raiz = document.querySelector('[data-player]');
    const datosEl = document.getElementById('ejercicios-data');
    if (!raiz || !datosEl) return;

    const ejercicios = JSON.parse(datosEl.textContent || '[]');
    const $ = sel => raiz.querySelector(sel);
    const fmt = seg => String(Math.floor(seg / 60)).padStart(2, '0') + ':' + String(seg % 60).padStart(2, '0');

    // "45 s" → 45, "10 min" → 600, "8-10" → null (es por repeticiones)
    function segundosDe(reps) {
        const m = /(\d+)\s*(s|seg|min)\b/i.exec(reps || '');
        if (!m) return null;
        return /min/i.test(m[2]) ? +m[1] * 60 : +m[1];
    }
    // "8-10" → 10, "12" → 12
    function metaDe(reps) {
        const nums = (reps || '').match(/\d+/g);
        return nums ? +nums[nums.length - 1] : 10;
    }

    const estado = {
        ej: 0, serie: 0, reps: 0, total: 0, inicio: Date.now(),
        hechos: new Set(), descanso: 0, descansoTotal: 0, timer: null,
        tiempo: 0, tiempoCorre: false
    };

    // ---------- Reloj general ----------
    const reloj = $('[data-reloj]');
    setInterval(() => { reloj.textContent = fmt(Math.floor((Date.now() - estado.inicio) / 1000)); }, 1000);

    // ---------- Pantallas ----------
    const pantallas = {
        ejercicio: $('[data-pantalla-ejercicio]'),
        descanso: $('[data-pantalla-descanso]'),
        final: $('[data-pantalla-final]')
    };
    function mostrar(nombre) {
        Object.entries(pantallas).forEach(([k, el]) => { el.hidden = k !== nombre; });
        const el = pantallas[nombre];
        el.classList.remove('enter'); void el.offsetWidth; el.classList.add('enter');
    }

    // ---------- Lista lateral ----------
    const lista = $('[data-lista]');
    function pintarLista() {
        lista.textContent = '';
        ejercicios.forEach((e, i) => {
            const li = document.createElement('li');
            li.className = estado.hechos.has(e.id) ? 'hecho' : i === estado.ej ? 'actual' : '';
            li.innerHTML = '<span class="li-check"></span><span><b></b><small></small></span>';
            li.querySelector('b').textContent = e.nombre;
            li.querySelector('small').textContent = e.series + ' × ' + e.reps;
            lista.appendChild(li);
        });
    }

    // ---------- Ejercicio actual ----------
    function cargarEjercicio() {
        const e = ejercicios[estado.ej];
        estado.serie = 0;
        estado.reps = 0;
        detenerTiempo();
        $('[data-ex-pos]').textContent = 'Ejercicio ' + (estado.ej + 1) + ' de ' + ejercicios.length;
        $('[data-ex-nombre]').textContent = e.nombre;
        $('[data-ex-meta]').textContent = e.series + ' series × ' + e.reps + (e.peso ? ' · ' + e.peso : '') + ' · descanso ' + e.descanso + ' s';
        $('[data-ex-nota]').textContent = e.nota;

        // Video: YouTube o archivo se abre en la ventana; si solo hay GIF se muestra aquí
        const box = $('[data-video-box]'), boton = $('[data-video-play]'), label = $('[data-video-label]');
        box.style.backgroundImage = e.gif ? 'url("' + e.gif.replace(/"/g, '') + '")' : '';
        boton.disabled = !e.videoTipo;
        label.textContent = e.videoTipo ? 'Ver video: ' + e.nombre : (e.gif ? '' : 'Video próximamente');
        boton.classList.toggle('sin-video', !e.videoTipo);

        const seg = segundosDe(e.reps);
        $('[data-modo-reps]').hidden = seg !== null;
        $('[data-modo-tiempo]').hidden = seg === null;
        estado.tiempo = seg || 0;
        $('[data-tiempo]').textContent = fmt(estado.tiempo);
        $('[data-tiempo-btn]').textContent = '▶ Iniciar';
        pintarSerie();
        pintarLista();
        mostrar('ejercicio');
    }

    function pintarSerie() {
        const e = ejercicios[estado.ej];
        const cont = $('[data-sets]');
        cont.textContent = '';
        for (let i = 0; i < e.series; i++) {
            const c = document.createElement('span');
            c.className = 'set-chip' + (i < estado.serie ? ' done' : i === estado.serie ? ' now' : '');
            c.textContent = 'Serie ' + (i + 1);
            cont.appendChild(c);
        }
        $('[data-reps]').textContent = estado.reps;
        $('[data-meta-reps]').textContent = 'Repeticiones · meta ' + metaDe(e.reps);
        $('[data-reps]').classList.toggle('meta', estado.reps >= metaDe(e.reps));
        const ultima = estado.serie >= e.series - 1, fin = ultima && estado.ej >= ejercicios.length - 1;
        $('[data-serie-lista]').textContent = fin ? 'Terminar entrenamiento' : ultima ? 'Terminar ejercicio' : 'Serie lista';
    }

    // ---------- Contador de repeticiones ----------
    function golpe(el) { el.classList.remove('bump'); void el.offsetWidth; el.classList.add('bump'); }
    $('[data-mas]').addEventListener('click', () => {
        estado.reps++;
        pintarSerie();
        golpe($('[data-reps]'));
        if (navigator.vibrate) navigator.vibrate(15);
    });
    $('[data-menos]').addEventListener('click', () => { estado.reps = Math.max(0, estado.reps - 1); pintarSerie(); });

    // ---------- Ejercicios por tiempo ----------
    let tiempoTimer = null;
    function detenerTiempo() { clearInterval(tiempoTimer); tiempoTimer = null; estado.tiempoCorre = false; }
    $('[data-tiempo-btn]').addEventListener('click', () => {
        const btn = $('[data-tiempo-btn]');
        if (estado.tiempoCorre) { detenerTiempo(); btn.textContent = '▶ Seguir'; return; }
        estado.tiempoCorre = true;
        btn.textContent = '❚❚ Pausa';
        tiempoTimer = setInterval(() => {
            estado.tiempo = Math.max(0, estado.tiempo - 1);
            $('[data-tiempo]').textContent = fmt(estado.tiempo);
            if (estado.tiempo === 0) { detenerTiempo(); btn.textContent = '✓ Listo'; if (navigator.vibrate) navigator.vibrate([200, 100, 200]); }
        }, 1000);
    });

    // ---------- Serie lista → descanso ----------
    $('[data-serie-lista]').addEventListener('click', () => {
        const e = ejercicios[estado.ej];
        estado.total += estado.reps;
        detenerTiempo();
        estado.serie++;
        estado.reps = 0;
        if (estado.serie >= e.series) {
            estado.hechos.add(e.id);
            if (estado.ej >= ejercicios.length - 1) return terminar();
            estado.ej++;
            descansar(e.descanso, 'Sigue: ' + ejercicios[estado.ej].nombre, true);
        } else {
            descansar(e.descanso, 'Sigue: ' + e.nombre + ' · serie ' + (estado.serie + 1), false);
        }
    });

    $('[data-saltar]').addEventListener('click', () => {
        detenerTiempo();
        if (estado.ej >= ejercicios.length - 1) return terminar();
        estado.ej++;
        cargarEjercicio();
    });

    // ---------- Descanso ----------
    const anillo = $('[data-anillo]'), CIRC = 2 * Math.PI * 70;
    anillo.style.strokeDasharray = CIRC;
    let siguienteEsNuevo = false;

    function descansar(seg, texto, nuevoEjercicio) {
        siguienteEsNuevo = nuevoEjercicio;
        estado.descanso = estado.descansoTotal = Math.max(5, seg);
        $('[data-sigue]').textContent = texto;
        pintarDescanso();
        mostrar('descanso');
        clearInterval(estado.timer);
        estado.timer = setInterval(() => {
            estado.descanso--;
            pintarDescanso();
            if (estado.descanso <= 0) {
                if (navigator.vibrate) navigator.vibrate([200, 100, 200]);
                seguir();
            }
        }, 1000);
    }

    function pintarDescanso() {
        $('[data-descanso]').textContent = fmt(Math.max(0, estado.descanso));
        anillo.style.strokeDashoffset = CIRC * (1 - Math.max(0, estado.descanso) / estado.descansoTotal);
    }

    function seguir() {
        clearInterval(estado.timer);
        if (siguienteEsNuevo) cargarEjercicio();
        else { pintarSerie(); mostrar('ejercicio'); }
    }

    $('[data-mas15]').addEventListener('click', () => { estado.descanso += 15; estado.descansoTotal += 15; pintarDescanso(); });
    $('[data-saltar-descanso]').addEventListener('click', seguir);

    // ---------- Final ----------
    function terminar() {
        clearInterval(estado.timer);
        detenerTiempo();
        const seg = Math.floor((Date.now() - estado.inicio) / 1000);
        const cont = $('[data-hechos]');
        cont.textContent = '';
        estado.hechos.forEach(id => {
            const i = document.createElement('input');
            i.type = 'hidden'; i.name = 'hechos'; i.value = id;
            cont.appendChild(i);
        });
        $('[data-in-duracion]').value = seg;
        $('[data-in-reps]').value = estado.total;
        $('[data-resumen]').textContent = fmt(seg) + ' entrenando · ' + estado.total + ' repeticiones · ' +
            estado.hechos.size + ' de ' + ejercicios.length + ' ejercicios';
        pintarLista();
        mostrar('final');
    }

    // Si no completó ningún ejercicio, el formulario no se envía
    $('[data-form-final]').addEventListener('submit', ev => {
        if (estado.hechos.size === 0) {
            ev.preventDefault();
            alertaSuave('Complete al menos un ejercicio antes de guardar.');
        }
    });
    function alertaSuave(texto) {
        const p = document.createElement('div');
        p.className = 'alert alert-error';
        p.textContent = texto;
        $('[data-form-final]').prepend(p);
        setTimeout(() => p.remove(), 4000);
    }

    // ---------- Video ----------
    $('[data-video-play]').addEventListener('click', ev => {
        const e = ejercicios[estado.ej];
        if (window.rhinoVideo) window.rhinoVideo(e.videoTipo, e.videoSrc, e.nombre, ev.currentTarget);
    });

    cargarEjercicio();
})();
