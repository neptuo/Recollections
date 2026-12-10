window.Pwa = {
    Install: function () {
        if (window.PwaInstallPrompt) {
            window.PwaInstallPrompt.prompt();
            window.PwaInstallPrompt.userChoice.then(function () {
                window.PwaInstallPrompt = null;
            });
        }
    },
    Update: async function () {
        var registration = await navigator.serviceWorker.ready;
        if (registration.waiting != null) {
            registration.waiting.postMessage({ action: 'skipWaiting' });
        }
    },
    CheckForUpdate: async function () {
        if (!("serviceWorker" in navigator)) {
            return false;
        }

        var registration = await navigator.serviceWorker.ready;
        await registration.update();
        if (registration.waiting != null) {
            await Pwa.updateable();
            return true;
        }

        // update() can resolve while the new worker is still caching assets.
        if (registration.installing != null) {
            await waitForServiceWorkerInstallation(registration.installing);
        }

        return registration.waiting != null;
    },
    Version: async function () {
        try {
            const response = await fetch('service-worker-assets.js', { cache: 'no-store' });
            if (!response.ok) {
                return 'development';
            }

            const content = await response.text();
            const match = content.match(/"version":"([^"]+)"/);
            return match && match[1] ? match[1] : 'development';
        } catch {
            return 'development';
        }
    },
    installable: async () => {
        await Recollections.WaitForDotNet();
        DotNet.invokeMethodAsync('Recollections.Blazor.UI', 'Pwa.Installable');
    },
    updateable: async () => {
        await Recollections.WaitForDotNet();
        await DotNet.invokeMethodAsync('Recollections.Blazor.UI', 'Pwa.Updateable');
    }
};

function waitForServiceWorkerInstallation(worker) {
    return new Promise(function (resolve, reject) {
        function onStateChange() {
            if (worker.state === 'installed' || worker.state === 'redundant') {
                worker.removeEventListener('statechange', onStateChange);
                if (worker.state === 'installed') {
                    resolve();
                } else {
                    reject(new Error('Service worker update installation failed.'));
                }
            }
        }

        worker.addEventListener('statechange', onStateChange);
        onStateChange();
    });
}

function trackInstallingServiceWorker(registration) {
    if (registration.installing != null) {
        waitForServiceWorkerInstallation(registration.installing).then(function () {
            if (navigator.serviceWorker.controller) {
                return Pwa.updateable();
            }
        }).catch(function (error) {
            console.error('Service worker: Failed to prepare update.', error);
        });
    }
}

window.addEventListener('beforeinstallprompt', function (e) {
    window.PwaInstallPrompt = e;
    Pwa.installable();
});

if ("serviceWorker" in navigator) {
    navigator.serviceWorker.register('service-worker.js', { updateViaCache: 'none' }).then(function (registration) {
        registration.addEventListener('updatefound', function () {
            trackInstallingServiceWorker(registration);
        });

        if (registration.waiting != null) {
            if (navigator.serviceWorker.controller) {
                Pwa.updateable();
            }
        } else {
            trackInstallingServiceWorker(registration);
        }
    }).catch(function (error) {
        console.error('Service worker: Failed to register.', error);
    });

    var wasControlled = !!navigator.serviceWorker.controller;
    var isRefreshing = false;
    navigator.serviceWorker.addEventListener('controllerchange', function () {
        if (!wasControlled) {
            wasControlled = !!navigator.serviceWorker.controller;
            return;
        }

        if (isRefreshing) {
            return;
        }

        isRefreshing = true;
        window.location.reload();
    });
}
