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
