(() => {
  // Bloquea envíos repetidos sin modificar el contrato de los formularios existentes.
  document.addEventListener('submit', e => {
    const form = e.target;
    if (form.method.toLowerCase() !== 'post' || e.defaultPrevented) return;
    if (form.dataset.sending === 'true') { e.preventDefault(); return; }
    if (form.dataset.confirm && !window.confirm(form.dataset.confirm)) { e.preventDefault(); return; }
    if (!form.checkValidity()) { e.preventDefault(); form.reportValidity(); return; }
    form.dataset.sending = 'true';
    form.querySelectorAll('button[type="submit"],button:not([type])').forEach(b => { b.disabled = true; b.dataset.submitDisabled = 'true'; });
  });
  window.addEventListener('pageshow', () => {
    document.querySelectorAll('[data-sending]').forEach(f => delete f.dataset.sending);
    document.querySelectorAll('[data-submit-disabled]').forEach(b => { b.disabled = false; delete b.dataset.submitDisabled; });
  });
  const modal = document.getElementById('catalogo-modal');
  if (modal) {
    const set = (name, value) => { const input = modal.querySelector(`[name="Formulario.${name}"]`); if (input) input.type === 'checkbox' ? input.checked = value : input.value = value ?? ''; };
    document.querySelectorAll('[data-catalog-edit],[data-catalog-new]').forEach(b => b.addEventListener('click', () => {
      const isNew = b.hasAttribute('data-catalog-new');
      modal.querySelector('.validation-summary-errors')?.replaceChildren();
      document.getElementById('catalogo-titulo').textContent = isNew ? 'Nuevo registro' : 'Editar registro';
      set('Id', isNew ? 0 : b.dataset.id); set('Nombre', b.dataset.nombre);
      set('Detalle', b.dataset.detalle || (modal.querySelector('[type="color"]') ? '#000000' : ''));
      set('Slug', b.dataset.slug); set('Activo', isNew || b.dataset.activo === 'true');
    }));
    if (modal.dataset.autoOpen === 'true') bootstrap.Modal.getOrCreateInstance(modal).show();
    modal.addEventListener('shown.bs.modal', () => modal.querySelector('[name="Formulario.Nombre"]')?.focus());
  }
  const files = document.querySelector('[data-gallery-files]');
  if (files) {
    const existing = document.querySelector('[data-gallery-existing]');
    const preview = document.querySelector('[data-gallery-preview]');
    const error = document.querySelector('[data-gallery-error]');
    let urls = [];
    const validate = () => {
      const selected = [...files.files];
      let message = '';
      const count = selected.length + existing.querySelectorAll('[data-gallery-item]').length;
      if (count < 1 || count > 6) message = 'Selecciona entre 1 y 6 fotos en total.';
      if (selected.some(f => f.size > 5 * 1024 * 1024 || !/\.(jpe?g|png|webp)$/i.test(f.name))) message = 'Usa JPG, PNG o WebP de hasta 5 MB cada una.';
      files.setCustomValidity(message); error.textContent = message;
    };
    existing.addEventListener('click', e => {
      const item = e.target.closest('[data-gallery-item]'); if (!item) return;
      if (e.target.closest('[data-gallery-remove]')) item.remove();
      if (e.target.closest('[data-gallery-first]')) existing.prepend(item);
      validate();
    });
    files.addEventListener('change', () => {
      urls.forEach(URL.revokeObjectURL); urls = []; preview.replaceChildren();
      for (const file of [...files.files].slice(0, 6)) {
        if (!/\.(jpe?g|png|webp)$/i.test(file.name) || file.size > 5 * 1024 * 1024) continue;
        const figure = document.createElement('figure'), img = document.createElement('img'), caption = document.createElement('figcaption');
        const url = URL.createObjectURL(file); urls.push(url); img.src = url; img.alt = `Vista previa de ${file.name}`;
        caption.textContent = file.name; figure.append(img, caption); preview.append(figure);
      }
      validate();
    });
    validate();
  }
  document.querySelector('[data-variant-add]')?.addEventListener('click', () => {
    const list = document.querySelector('[data-variants]'), i = list.querySelectorAll('.variant-row').length;
    if (i >= 30) return;
    const row = document.createElement('div'); row.className = 'variant-row';
    row.innerHTML = `<input type="hidden" name="Variantes[${i}].Id" value="0"><div><label for="talla-${i}">Talla</label><input class="form-control" id="talla-${i}" name="Variantes[${i}].Talla" required maxlength="20"></div><div><label for="stock-${i}">Stock</label><input class="form-control" id="stock-${i}" name="Variantes[${i}].Stock" type="number" min="0" max="100000" value="0" required></div><label class="form-check"><input class="form-check-input" type="checkbox" name="Variantes[${i}].Activo" value="true" checked> Activa<input type="hidden" name="Variantes[${i}].Activo" value="false"></label>`;
    list.append(row); row.querySelector('input:not([type="hidden"])').focus();
  });
})();
