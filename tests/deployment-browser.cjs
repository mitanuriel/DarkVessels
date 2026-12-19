// Run against the disposable localhost profile only. No external browser requests.
'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const {join} = require('node:path');
const tls = require('node:tls');
const {createHash} = require('node:crypto');
const {chromium} = require(process.env.DV_PLAYWRIGHT);
const origin = 'https://localhost:18443';
const directory = process.env.DV_PROBE_DIR;
const file = name => join(directory, name);
const mode = process.argv[2];
assert(['create','verify'].includes(mode));
assert(/^dv-test-[a-z0-9-]+$/.test(process.env.DV_PROJECT || ''), 'Require a disposable project');
assert.equal(fs.statSync(directory).mode & 0o077, 0, 'Use a private working directory');
const read = name => fs.readFileSync(file(name), 'utf8').trim();
if (mode === 'create') {
    assert(!fs.existsSync(file('order.json')) && !fs.existsSync(file('session.json')), 'Use verify for an existing order');
}
const save = (name, data) => fs.writeFileSync(file(name), JSON.stringify(data), {flag:'wx', mode:0o600});

async function certificatePin() {
    // Authenticate with the disposable Caddy CA before pinning this certificate in Chromium.
    return new Promise((resolve, reject) => {
        const socket = tls.connect({host:'127.0.0.1', port:18443, servername:'localhost',
            ca:fs.readFileSync(process.env.DV_CA), rejectUnauthorized:true}, () => {
            const key = socket.getPeerX509Certificate().publicKey.export({format:'der',type:'spki'});
            resolve(createHash('sha256').update(key).digest('base64'));
            socket.end();
        });
        socket.on('error', reject);
    });
}

async function login(page, id, wrong = false) {
    await page.goto('/account/login');
    await page.fill('#Input_UserId', id);
    await page.fill('#Input_Password', read(id+'.secret') + (wrong ? 'x' : ''));
    await page.check('#Input_RememberMe');
    await page.click('button[type=submit]');
    await page.goto('/selections/new');
    if (wrong) {
        assert.equal(new URL(page.url()).pathname, '/account/login');
        return;
    }
    await page.waitForSelector('#selection-map');
    const auth = (await page.context().cookies()).find(c => c.name.includes('Identity.Application'));
    assert(auth?.secure && auth.httpOnly && auth.expires > Date.now()/1000);
}

async function createOrder(page) {
    await page.click('#selection-load-demo-request');
    await page.click('#selection-request-review-draft');
    await page.click('#selection-map-confirm-draft');
    await page.waitForSelector('#fixture-offers a, #confirm-purchase');
    if (await page.locator('#fixture-offers a').count()) await page.locator('#fixture-offers a').first().click();
    await page.waitForSelector('#purchase-fixture-notice');
    await page.click('#confirm-purchase');
    await page.waitForSelector('#order-no-payment');
    const path = new URL(page.url()).pathname;
    assert.match(path, /^\/orders\/[a-f0-9-]{36}$/);
    return path;
}

async function result(page, order) {
    await page.waitForSelector('#order-progress a[href^="/results/"]', {timeout:60000});
    assert.equal((await page.textContent('#order-fulfilment-status')).trim(), 'Succeeded');
    await page.click('#order-progress a[href^="/results/"]');
    await page.waitForSelector('#result-simulation-notice');
    assert.equal(new URL(page.url()).pathname, order.replace('/orders/', '/results/'));
    assert.equal((await page.textContent('#result-source-mode')).trim().toLowerCase(), 'fixture');
    await page.waitForFunction(() => document.querySelector('#result-preview')?.naturalWidth > 0);
    await page.waitForSelector('#result-map .leaflet-marker-icon', {state:'attached'});
    const values = await page.locator('#result-source-identifier, #result-collection, #result-processing-summary, #result-start-date, #result-end-date').allTextContents();
    assert.equal(values.length, 5);
    return createHash('sha256').update(JSON.stringify(values)).digest('hex');
}

async function reopen(page, saved) {
    await page.goto('/orders');
    const orders = page.locator('#orders-list a[href^="/orders/"]');
    await orders.first().waitFor();
    assert.equal(await orders.count(), 1);
    assert.equal(await orders.first().getAttribute('href'), saved.order);
    await orders.first().click();
    assert.equal(await result(page, saved.order), saved.hash);
}

async function main() {
    const pin = await certificatePin();
    const browser = await chromium.launch({args:['--disable-background-networking',
        '--host-resolver-rules=MAP * ~NOTFOUND, EXCLUDE localhost',
        '--ignore-certificate-errors-spki-list='+pin]});
    let blocked = 0;
    const errors = [];
    async function open(state, map = true) {
        const context = await browser.newContext({baseURL:origin, storageState:state,
            viewport:{width:1440,height:960}, serviceWorkers:'block'});
        await context.route('**/*', route => {
            if (new URL(route.request().url()).origin === origin) return route.continue();
            for (const ext of ['css','js']) {
                const resource = 'leaflet.'+ext;
                if (map && route.request().url() === 'https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/'+resource) {
                    // Chromium still verifies both files using the page's subresource integrity hashes.
                    return route.fulfill({path:file(resource),headers:{'access-control-allow-origin':'*'}});
                }
            }
            blocked++;
            return route.abort();
        });
        const page = await context.newPage();
        page.on('pageerror', e => errors.push(e.name));
        page.on('response', r => {
            if (r.status() >= 500) errors.push('HTTP '+r.status());
        });
        page.setDefaultTimeout(15000);
        return page;
    }
    try {
        const page = await open();
        assert.equal((await page.goto('/account/register')).status(), 404);
        await login(page, 'dvprobe', true);
        await login(page, 'dvprobe');
        console.log('PASS closed registration, wrong password, valid login and protected cookie');
        let saved;
        if (mode === 'create') {
            const order = await createOrder(page);
            saved = {order,hash:await result(page, order)};
            save('order.json', saved);
            save('session.json', await page.context().storageState());
            console.log('PASS fixture selection, simulated purchase, worker success and rendered preview');
        } else {
            saved = JSON.parse(read('order.json'));
            const previous = await open(file('session.json'));
            await reopen(previous, saved);
            console.log('PASS original protected session and saved result');
        }
        await reopen(page, saved);
        console.log('PASS fresh sign-in and matching order, provenance and summary');
        const other = await open(undefined, false);
        const resultPath = saved.order.replace('/orders/', '/results/');
        const protectedPaths = [saved.order, resultPath, resultPath+'/preview'];
        for (const path of protectedPaths) {
            await other.goto(path);
            assert.equal(new URL(other.url()).pathname, '/account/login');
        }
        await login(other, 'dvother');
        for (const path of protectedPaths) {
            const response = await other.goto(path);
            assert([403,404].includes(response.status()), 'Unexpected cross-organization response '+response.status());
        }
        await other.goto('/selections/new');
        assert(await other.isHidden('#selection-load-demo-request'));
        await other.click('#selection-map-alternative summary');
        await other.fill('#Input_AoiGeoJson', JSON.stringify({type:'Polygon',coordinates:[
            [[10,56],[10.01,56],[10.01,56.01],[10,56.01],[10,56]]
        ]}));
        await other.fill('#Input_StartDate', '2024-09-09');
        await other.fill('#Input_EndDate', '2024-10-09');
        await other.check('input[value="sentinel-1"]');
        await other.click('#selection-map-alternative-confirm-draft');
        await other.waitForSelector('#fixture-offers a, #confirm-purchase');
        console.log('PASS alternative area input without external assets');
        await other.goto('/orders');
        await other.waitForSelector('#orders-empty-state');
        assert.deepEqual(errors, []);
        console.log('PASS anonymous and cross-organization denial. External requests blocked:', blocked);
    } finally { await browser.close(); }
}

main().catch(error => {
    // Never print Playwright call logs, field values, cookies or request parameters.
    console.error('Browser check failed', error.name);
    console.error(error.stack.split('\n').filter(line => line.includes('deployment-browser.cjs:')).slice(-3).join('\n'));
    process.exitCode = 1;
});
