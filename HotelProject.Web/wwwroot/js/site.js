(() => {
    // 1. Sayfa yüklendiğinde sunucudan gelen (TempData) toast'ları otomatik aç
    document.querySelectorAll('.app-toast').forEach(el => {
        const toast = new bootstrap.Toast(el, { delay: 4200 });
        toast.show();
    });

    // 2. İstemci tarafından (örn. Linki Kopyala) çağrılabilen global Toast fonksiyonu
    const showToast = (message, type = 'success') => {
        const container = document.getElementById('toastContainer');
        if (!container) return;

        const isError = type === 'danger' || type === 'error';
        const bgClass = isError ? 'text-bg-danger' : 'text-bg-success';
        const iconClass = isError ? 'bi-exclamation-triangle-fill' : 'bi-check-circle-fill';

        const toastEl = document.createElement('div');
        toastEl.className = `toast app-toast align-items-center ${bgClass} border-0`;
        toastEl.setAttribute('role', 'alert');
        toastEl.setAttribute('aria-live', 'assertive');
        toastEl.setAttribute('aria-atomic', 'true');

        const wrapper = document.createElement('div');
        wrapper.className = 'd-flex align-items-center px-1';

        const body = document.createElement('div');
        body.className = 'toast-body d-flex align-items-center gap-2';

        const icon = document.createElement('i');
        icon.className = `bi ${iconClass} fs-5`;

        const text = document.createElement('span');
        text.textContent = message;

        body.appendChild(icon);
        body.appendChild(text);

        const closeBtn = document.createElement('button');
        closeBtn.type = 'button';
        closeBtn.className = 'btn-close btn-close-white me-2 m-auto';
        closeBtn.setAttribute('data-bs-dismiss', 'toast');
        closeBtn.setAttribute('aria-label', 'Kapat');

        wrapper.appendChild(body);
        wrapper.appendChild(closeBtn);
        toastEl.appendChild(wrapper);
        container.appendChild(toastEl);

        const toast = new bootstrap.Toast(toastEl, { delay: 3500 });
        toastEl.addEventListener('hidden.bs.toast', () => toastEl.remove());
        toast.show();
    };

    // 3. data-confirm attribute'lu formları tarayıcı confirm() yerine Bootstrap Modal ile onayla
    const modalEl = document.getElementById('confirmActionModal');
    if (modalEl) {
        const confirmModal = new bootstrap.Modal(modalEl);
        const titleEl = document.getElementById('confirmModalTitle');
        const messageEl = document.getElementById('confirmModalMessage');
        const confirmBtn = document.getElementById('confirmModalBtn');
        let pendingForm = null;

        document.addEventListener('submit', e => {
            const form = e.target;
            if (!(form instanceof HTMLFormElement)) return;

            const message = form.getAttribute('data-confirm');
            if (!message || form.dataset.confirmed === 'true') return;

            e.preventDefault();
            pendingForm = form;
            titleEl.textContent = form.getAttribute('data-confirm-title') || 'İşlemi Onayla';
            messageEl.textContent = message;
            confirmBtn.textContent = form.getAttribute('data-confirm-btn') || 'Evet, Devam Et';
            confirmModal.show();
        });

        confirmBtn.addEventListener('click', () => {
            if (!pendingForm) return;
            const formToSubmit = pendingForm;
            pendingForm = null;
            formToSubmit.dataset.confirmed = 'true';
            confirmModal.hide();
            formToSubmit.submit();
        });

        modalEl.addEventListener('hidden.bs.modal', () => {
            pendingForm = null;
        });
    }
    // 4. Linki Kopyala butonları (Rooms/Index)
    document.querySelectorAll('.copy-link-btn').forEach(btn => {
        btn.addEventListener('click', async () => {
            const url = btn.getAttribute('data-url') ?? '';
            if (!url) return;
            await navigator.clipboard.writeText(url);
            showToast('Misafir talep linki panoya kopyalandı!', 'success');
            const original = btn.textContent;
            btn.textContent = 'Kopyalandı!';
            btn.classList.replace('btn-outline-secondary', 'btn-success');
            setTimeout(() => {
                btn.textContent = original;
                btn.classList.replace('btn-success', 'btn-outline-secondary');
            }, 1500);
        });
    });
})();