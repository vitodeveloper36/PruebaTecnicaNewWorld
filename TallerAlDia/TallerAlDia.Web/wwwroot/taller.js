const clave = document.querySelector('#clave');
const mostrar = document.querySelector('#mostrar');
mostrar?.addEventListener('click', () => {
    const visible = clave.type === 'text';
    clave.type = visible ? 'password' : 'text';
    mostrar.setAttribute('aria-label', visible ? 'Mostrar contraseña' : 'Ocultar contraseña');
});

document.querySelector('#orden')?.addEventListener('change', evento => evento.target.form.requestSubmit());
for (const campo of document.querySelectorAll('.input-validation-error')) {
    campo.setAttribute('aria-invalid', 'true');
    const error = document.querySelector('[data-valmsg-for="' + campo.name + '"]');
    if (error) {
        error.id = 'error-' + campo.name;
        campo.setAttribute('aria-describedby', error.id);
    }
}
document.querySelector('.input-validation-error')?.focus();


const partidas = document.querySelector('#partidas');
if (partidas) {
    const buscar = document.querySelector('#buscarTrabajo');
    const aviso = document.querySelector('#seleccion');
    const clp = new Intl.NumberFormat('es-CL', {style:'currency', currency:'CLP'});
    const normalizar = texto => texto.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');
    const filas = () => [...partidas.children];
    const modelo = partidas.firstElementChild?.cloneNode(true);

    const tarifas = new Map([...document.querySelectorAll('.opcion')].map(opcion =>
        [opcion.querySelector('span').textContent.trim().toLowerCase(), opcion.dataset.precio]));

    function aplicarTarifa(fila) {
        const nombre = fila.querySelector('input').value.trim().toLowerCase();
        const precio = fila.querySelector('input[type=number]');
        const tarifa = tarifas.get(nombre);
        if (tarifa) precio.value = tarifa;
        else if (precio.readOnly) precio.value = '';
        precio.readOnly = !!tarifa;
        precio.title = tarifa ? 'Tarifa fija del catálogo' : 'Precio del trabajo manual';
    }

    function recalcular() {
        const total = filas().reduce((s, fila) => s + (+fila.querySelector('input[type=number]').value || 0), 0);
        document.querySelector('#suma').textContent = clp.format(total);
    }

    function numerar() {
        filas().forEach((fila, indice) => {
            for (const input of fila.querySelectorAll('input')) {
                input.name = input.name.replace(/\[\d+\]/, '[' + indice + ']');
                input.id = input.name.replace(/\[|\]\./g, '_');
                const error = input.nextElementSibling;
                error.dataset.valmsgFor = input.name;
                error.id = 'error-' + input.name;
                input.setAttribute('aria-describedby', error.id);
            }
        });
        recalcular();
    }

    function agregar(nombre = '') {
        let fila = filas().find(f => !f.querySelector('input').value && !f.querySelector('input[type=number]').value);
        if (!fila || !nombre) {
            if (filas().length >= 30) {
                aviso.textContent = 'Máximo de 30 trabajos por presupuesto.';
                return;
            }
            fila = modelo.cloneNode(true);
            partidas.append(fila);
            numerar();
        }
        fila.querySelectorAll('input').forEach(c => {
            c.value = '';
            c.classList.remove('input-validation-error');
            c.removeAttribute('aria-invalid');
            c.nextElementSibling.textContent = '';
        });
        fila.querySelector('input').value = nombre;
        aplicarTarifa(fila);
        recalcular();
        if (nombre) {
            aviso.textContent = nombre + ' · Total ' + document.querySelector('#suma').textContent;
        } else {
            aviso.textContent = '';
            fila.querySelector('input').focus();
        }
    }

    document.querySelector('#agregar').onclick = () => agregar();
    partidas.addEventListener('input', e => {
        if (e.target.type !== 'number') aplicarTarifa(e.target.closest('.partida'));
        aviso.textContent = '';
        recalcular();
    });
    partidas.addEventListener('click', e => {
        if (!e.target.matches('.quitar')) return;
        const fila = e.target.closest('.partida');
        aviso.textContent = '';
        if (filas().length === 1) {
            fila.querySelectorAll('input').forEach(c => c.value = '');
            aplicarTarifa(fila);
            fila.querySelector('input').focus();
        } else fila.remove();
        numerar();
    });
    for (const opcion of document.querySelectorAll('.opcion')) {
        opcion.onclick = () => agregar(opcion.querySelector('span').textContent.trim());
    }
    buscar.oninput = () => {
        const texto = normalizar(buscar.value.trim());
        let visibles = 0;
        for (const grupo of document.querySelectorAll('#grupos details')) {
            const titulo = grupo.querySelector('summary').firstChild.textContent;
            let cantidad = 0;
            for (const opcion of grupo.querySelectorAll('.opcion')) {
                opcion.hidden = !normalizar(titulo + ' ' + opcion.textContent).includes(texto);
                if (!opcion.hidden) cantidad++;
            }
            grupo.querySelector('small').textContent = cantidad;
            grupo.hidden = !cantidad;
            grupo.open = texto ? cantidad > 0 : titulo.trim() === 'Frenos';
            visibles += cantidad;
        }
        document.querySelector('#sinResultados').hidden = visibles > 0;
    };
    filas().forEach(aplicarTarifa);
    numerar();
}
const copiar = document.querySelector('#copiar');
copiar?.addEventListener('click', async () => {
    try {
        await navigator.clipboard.writeText(document.querySelector('#codigo').textContent);
        copiar.textContent = 'Código copiado';
    } catch {
        copiar.textContent = 'Selecciona el código y cópialo';
    }
});
