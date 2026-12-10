import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';
import vm from 'node:vm';

const wwwroot = new URL('../src/Recollections.Blazor.UI/wwwroot/', import.meta.url);
const registrationScript = await readFile(new URL('service-worker.register.js', wwwroot), 'utf8');
const publishedScript = await readFile(new URL('service-worker.published.js', wwwroot), 'utf8');
const flush = () => new Promise(resolve => setImmediate(resolve));

function createWorker() {
    const worker = new EventTarget();
    worker.state = 'installing';
    worker.messages = [];
    worker.postMessage = message => worker.messages.push(message);
    worker.changeState = state => {
        worker.state = state;
        worker.dispatchEvent(new Event('statechange'));
    };
    return worker;
}

async function setup({ waiting = null, installing = null, controlled = true, supported = true } = {}) {
    const registration = new EventTarget();
    Object.assign(registration, { waiting, installing, update: async () => {} });
    const serviceWorker = new EventTarget();
    const registrations = [];
    Object.assign(serviceWorker, {
        controller: controlled ? {} : null,
        ready: Promise.resolve(registration),
        register: async (...args) => {
            registrations.push(args);
            return registration;
        }
    });
    const notifications = [];
    const errors = [];
    let reloads = 0;
    const context = vm.createContext({
        navigator: supported ? { serviceWorker } : {},
        console: { error: (...args) => errors.push(args) },
        location: { reload: () => reloads++ },
        addEventListener: () => {},
        Recollections: { WaitForDotNet: async () => {} },
        DotNet: { invokeMethodAsync: async (...args) => notifications.push(args) }
    });
    context.window = context;
    vm.runInContext(registrationScript, context);
    await flush();
    return {
        pwa: context.Pwa, registration, serviceWorker, registrations, notifications, errors,
        reloads: () => reloads,
        finishInstall(worker) {
            registration.installing = null;
            registration.waiting = worker;
            worker.changeState('installed');
        }
    };
}

test('manual checks wait for asset installation and leave activation to the user', async () => {
    const app = await setup();
    assert.equal(app.registrations[0][1].updateViaCache, 'none');
    const worker = createWorker();
    app.registration.update = async () => {
        app.registration.installing = worker;
        app.registration.dispatchEvent(new Event('updatefound'));
    };
    let settled = false;
    const check = app.pwa.CheckForUpdate().then(result => {
        settled = true;
        return result;
    });
    await flush();
    assert.equal(settled, false);
    app.finishInstall(worker);
    assert.equal(await check, true);
    await flush();
    assert.equal(app.notifications.length, 1);
    assert.equal(worker.messages.length, 0);

    await app.pwa.Update();
    assert.equal(worker.messages[0].action, 'skipWaiting');
    app.serviceWorker.dispatchEvent(new Event('controllerchange'));
    assert.equal(app.reloads(), 1);
});

test('all controlled tabs reload when an update is activated in one tab', async () => {
    const worker = createWorker();
    worker.state = 'installed';
    const app = await setup({ waiting: worker });
    const otherWorker = createWorker();
    otherWorker.state = 'installed';
    const otherTab = await setup({ waiting: otherWorker });
    assert.equal(app.notifications.length, 1);
    assert.equal(await app.pwa.CheckForUpdate(), true);
    assert.equal(app.notifications.length, 2);
    assert.equal(worker.messages.length, 0);

    await app.pwa.Update();
    assert.equal(worker.messages[0].action, 'skipWaiting');
    app.serviceWorker.dispatchEvent(new Event('controllerchange'));
    otherTab.serviceWorker.dispatchEvent(new Event('controllerchange'));
    assert.equal(app.reloads(), 1);
    assert.equal(otherTab.reloads(), 1);
});

test('workers already installing at registration are tracked', async () => {
    const worker = createWorker();
    const app = await setup({ installing: worker });
    app.finishInstall(worker);
    await flush();
    assert.equal(app.notifications.length, 1);
    assert.equal(worker.messages.length, 0);
});

test('unchanged and unsupported clients report no update', async () => {
    const app = await setup();
    assert.equal(await app.pwa.CheckForUpdate(), false);
    const unsupported = await setup({ supported: false });
    assert.equal(await unsupported.pwa.CheckForUpdate(), false);
});

test('failed network checks reject instead of reporting the latest version', async () => {
    const app = await setup();
    app.registration.update = async () => { throw new Error('offline'); };
    await assert.rejects(app.pwa.CheckForUpdate(), /offline/);
});

test('failed installations reject and are logged by the background tracker', async () => {
    const app = await setup();
    const worker = createWorker();
    app.registration.update = async () => {
        app.registration.installing = worker;
        app.registration.dispatchEvent(new Event('updatefound'));
    };
    const check = assert.rejects(app.pwa.CheckForUpdate(), /installation failed/);
    await flush();
    worker.changeState('redundant');
    await check;
    await flush();
    assert.equal(app.errors.length, 1);
    assert.equal(app.notifications.length, 0);
});

test('first installation neither announces an update nor reloads on clients.claim()', async () => {
    const worker = createWorker();
    const app = await setup({ controlled: false, installing: worker });
    app.finishInstall(worker);
    await flush();
    app.serviceWorker.controller = {};
    app.serviceWorker.dispatchEvent(new Event('controllerchange'));
    assert.equal(app.notifications.length, 0);
    assert.equal(app.reloads(), 0);
    app.serviceWorker.dispatchEvent(new Event('controllerchange'));
    assert.equal(app.reloads(), 1);
});

test('the published worker finishes caching without skipping the waiting phase', async () => {
    const self = new EventTarget();
    let activations = 0;
    let cached = false;
    Object.assign(self, {
        assetsManifest: { version: 'test', assets: [] },
        importScripts: () => {},
        skipWaiting: async () => activations++
    });
    const context = vm.createContext({
        self, Request, console: { info: () => {} },
        caches: { open: async () => ({ addAll: async () => { cached = true; } }) }
    });
    vm.runInContext(publishedScript, context);
    let installation;
    const event = new Event('install');
    event.waitUntil = promise => { installation = promise; };
    self.dispatchEvent(event);
    await installation;
    assert.equal(cached, true);
    assert.equal(activations, 0);

    const message = new Event('message');
    message.data = { action: 'skipWaiting' };
    self.dispatchEvent(message);
    assert.equal(activations, 1);
});
