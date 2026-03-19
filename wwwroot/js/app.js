// Dark mode - aplicar inmediatamente antes del render
window.setDarkMode = function (enabled) {
    document.documentElement.setAttribute('data-bs-theme', enabled ? 'dark' : 'light');
    localStorage.setItem('darkMode', enabled ? 'true' : 'false');
};

window.getDarkModePreference = function () {
    return localStorage.getItem('darkMode') === 'true';
};

// CSV download
window.downloadFile = function (filename, content) {
    const blob = new Blob(["\uFEFF" + content], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
};

// Sortable - múltiples instancias por ID
const sortableInstances = {};

window.initSortable = function (elementId, dotnetRef, methodName) {
    if (sortableInstances[elementId]) {
        sortableInstances[elementId].destroy();
        delete sortableInstances[elementId];
    }
    const el = document.getElementById(elementId);
    if (!el || typeof Sortable === 'undefined') return;

    sortableInstances[elementId] = Sortable.create(el, {
        handle: '.drag-handle',
        animation: 150,
        onEnd: function () {
            const ids = Array.from(el.querySelectorAll(':scope > [data-id]'))
                .map(child => parseInt(child.getAttribute('data-id')));
            dotnetRef.invokeMethodAsync(methodName, ids);
        }
    });
};

window.destroySortable = function (elementId) {
    if (sortableInstances[elementId]) {
        sortableInstances[elementId].destroy();
        delete sortableInstances[elementId];
    }
};
