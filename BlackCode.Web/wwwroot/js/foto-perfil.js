(() => {
    const form = document.getElementById('foto-form');
    if (!form) return;
    const input = document.getElementById('foto-perfil');
    const preview = document.getElementById('foto-preview');
    const placeholder = document.getElementById('foto-placeholder');
    const error = document.getElementById('foto-error');
    const save = document.getElementById('foto-guardar');
    const original = preview.getAttribute('src');
    let url;
    function release() { if (url) { URL.revokeObjectURL(url); url = null; } }
    function resetPreview() { release(); preview.hidden = !original; placeholder.hidden = !!original; if (original) preview.src = original; else preview.removeAttribute('src'); }
    input.addEventListener('change', () => {
        resetPreview(); error.textContent = ''; save.disabled = false; input.setCustomValidity('');
        const file = input.files[0];
        if (!file) return;
        if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type) || file.size > 5 * 1024 * 1024) {
            error.textContent = 'Selecciona una imagen JPG, PNG o WebP de hasta 5 MB.';
            input.setCustomValidity(error.textContent); save.disabled = true; return;
        }
        url = URL.createObjectURL(file); preview.src = url; preview.hidden = false; placeholder.hidden = true;
    });
    preview.addEventListener('error', () => {
        if (!url) return;
        resetPreview(); error.textContent = 'No se puede abrir esta imagen. Elige otro archivo.';
        input.setCustomValidity(error.textContent); save.disabled = true;
    });
    form.addEventListener('submit', () => { if (form.checkValidity()) { save.disabled = true; save.textContent = 'Guardando…'; } });
    window.addEventListener('pageshow', () => { save.disabled = false; save.textContent = 'Guardar foto'; });
    window.addEventListener('pagehide', release);
})();
