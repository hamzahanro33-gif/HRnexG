(() => {
    if (!('serviceWorker' in navigator)) return;

    window.addEventListener('load', () => {
        navigator.serviceWorker.register('/service-worker.js').catch(() => {});
    });

    let installPrompt;
    const button = document.getElementById('installAppButton');
    window.addEventListener('beforeinstallprompt', event => {
        event.preventDefault();
        installPrompt = event;
        if (button) button.classList.remove('d-none');
    });
    button?.addEventListener('click', async () => {
        if (!installPrompt) return;
        installPrompt.prompt();
        await installPrompt.userChoice;
        installPrompt = null;
        button.classList.add('d-none');
    });
    window.addEventListener('appinstalled', () => button?.classList.add('d-none'));
})();
