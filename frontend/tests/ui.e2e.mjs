import { chromium } from 'playwright';
import assert from 'node:assert/strict';
import { createHmac } from 'node:crypto';
import { readFile, mkdir, writeFile } from 'node:fs/promises';
import { fileURLToPath } from 'node:url';
import path from 'node:path';

const frontend = fileURLToPath(new URL('../', import.meta.url));
const session = JSON.parse(
    await readFile(
        path.resolve(frontend, '../.local/lab3-ui-session.json'),
        'utf8',
    ),
);
assert.match(session.schema, /^lab1_test_[a-f0-9]{32}$/);
const readiness = await fetch(session.apiUrl + '/health/ready');
assert.equal(readiness.status, 200);
assert.equal(
    readiness.headers.get('X-Lab3-Test-Schema'),
    session.schema,
    'Only the disposable UI fixture may be mutated',
);
const output =
    process.env.LAB3_EVIDENCE_DIR ||
    path.resolve(frontend, '../../../Outputs/laikina-letena/lab3-2026-12-18');
await mkdir(output, { recursive: true });
const base = process.env.LAB3_CLIENT_URL || 'http://127.0.0.1:5173';
const browser = await chromium.launch({ channel: 'chrome', headless: true });
const context = await browser.newContext({
    viewport: { width: 1440, height: 1000 },
});
const page = await context.newPage();
page.setDefaultTimeout(15000);
const checks = [],
    screenshots = [],
    pageErrors = [],
    alerts = [];
const statuses = {};
const redact = [session.password];
page.on('pageerror', (error) => pageErrors.push(error.message));
page.on('dialog', async (dialog) => {
    alerts.push(dialog.type());
    await dialog.dismiss();
});
page.on('response', (response) => {
    if (response.url().startsWith(session.apiUrl))
        statuses[response.status()] = (statuses[response.status()] || 0) + 1;
});
async function check(name, run) {
    await run();
    checks.push(name);
    console.log(`PASS ${name}`);
}
async function shot(name) {
    await page.screenshot({
        path: path.join(output, name),
        fullPage: true,
        animations: 'disabled',
    });
    screenshots.push(name);
}
async function goto(route, target = page) {
    if (!target.url().startsWith(base)) {
        await target.goto(base + route);
        return;
    }
    // Internal SPA navigation preserves the explicitly memory-only session. Reload is tested separately.
    await target.evaluate((route) => {
        history.pushState(null, '', route);
        dispatchEvent(new PopStateEvent('popstate'));
    }, route);
}
async function ready() {
    await page.locator('.animal-card').first().waitFor();
}
async function login(email, target = page) {
    await target.goto(base + '/login');
    await target.getByLabel('El. paštas', { exact: true }).fill(email);
    await target
        .getByLabel('Slaptažodis', { exact: true })
        .fill(session.password);
    await target
        .getByRole('button', { name: 'Prisijungti', exact: true })
        .click();
    await target.waitForURL('**/animals');
    await target
        .getByRole('link', { name: 'Paskyra', exact: true })
        .first()
        .waitFor();
}
async function logout() {
    await goto('/account');
    await page.getByRole('button', { name: 'Atsijungti', exact: true }).click();
    await page.waitForURL('**/animals');
}
async function save(method, apiPath, action = 'Išsaugoti') {
    const result = page.waitForResponse(
        (response) =>
            new URL(response.url()).pathname === apiPath &&
            response.request().method() === method,
    );
    await page
        .getByRole('dialog')
        .getByRole('button', { name: action, exact: true })
        .click();
    const response = await result;
    assert.ok(response.ok(), `${method} ${apiPath}: ${response.status()}`);
    const value = response.status() === 204 ? undefined : await response.json();
    await page.getByRole('dialog').waitFor({ state: 'hidden' });
    return value;
}
async function noOverflow(target = page) {
    for (const image of await target.locator('img:visible').all()) {
        await image.scrollIntoViewIfNeeded();
        await image.evaluate((element) => element.decode());
    }
    await target.evaluate(() => window.scrollTo(0, 0));
    assert.equal(
        await target.evaluate(
            () => document.documentElement.scrollWidth <= window.innerWidth,
        ),
        true,
        'horizontal overflow',
    );
    assert.equal(
        await target
            .locator('img')
            .evaluateAll((images) =>
                images.every(
                    (image) =>
                        image.complete &&
                        image.naturalWidth > 0 &&
                        image.getBoundingClientRect().width <=
                            image.parentElement.getBoundingClientRect().width +
                                1,
                ),
            ),
        true,
        'image loading / fit',
    );
}
function totp(secret, offset = 0) {
    let buffer = 0,
        bits = 0;
    const bytes = [];
    for (const char of secret) {
        buffer =
            (buffer << 5) | 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567'.indexOf(char);
        bits += 5;
        if (bits >= 8) {
            bytes.push((buffer >> (bits - 8)) & 255);
            bits -= 8;
        }
    }
    const counter = Buffer.alloc(8);
    counter.writeBigUInt64BE(BigInt(Math.floor(Date.now() / 30000) + offset));
    const hash = createHmac('sha1', Buffer.from(bytes))
        .update(counter)
        .digest();
    const index = hash[19] & 15;
    return String((hash.readUInt32BE(index) & 0x7fffffff) % 1000000).padStart(
        6,
        '0',
    );
}

let shelter, animal, application;
try {
    await check(
        'public catalog, SVG assets, custom font and desktop/tablet/mobile layouts',
        async () => {
            await goto('/animals');
            await ready();
            await page.evaluate(() => document.fonts.ready);
            assert.equal(
                await page.evaluate(() => document.fonts.check('16px Manrope')),
                true,
            );
            assert.notEqual(
                await page
                    .locator('.animal-card')
                    .first()
                    .evaluate(
                        (element) =>
                            getComputedStyle(element).transitionDuration,
                    ),
                '0s, 0s',
            );
            await page.emulateMedia({ reducedMotion: 'reduce' });
            assert.equal(
                await page
                    .locator('.animal-card')
                    .first()
                    .evaluate(
                        (element) =>
                            getComputedStyle(element).transitionDuration,
                    ),
                '0s',
            );
            await page.emulateMedia({ reducedMotion: 'no-preference' });
            for (const [width, columns, name] of [
                [1440, 3, '01-animals-desktop.png'],
                [768, 2, '06-animals-tablet.png'],
                [390, 1, '07-animals-mobile.png'],
                [320, 1, '08-animals-320.png'],
            ]) {
                await page.setViewportSize({ width, height: 1000 });
                await noOverflow();
                assert.equal(
                    await page
                        .locator('.card-grid')
                        .evaluate(
                            (grid) =>
                                getComputedStyle(
                                    grid,
                                ).gridTemplateColumns.split(' ').length,
                        ),
                    columns,
                );
                await shot(name);
            }
            await page.setViewportSize({ width: 390, height: 844 });
            await page.getByRole('button', { name: 'Atverti meniu' }).click();
            assert.equal(
                await page
                    .getByRole('navigation', { name: 'Pagrindinis meniu' })
                    .isVisible(),
                true,
            );
            await page.keyboard.press('Tab');
            await page.keyboard.press('Escape');
            assert.equal(
                await page
                    .getByRole('navigation', { name: 'Pagrindinis meniu' })
                    .isVisible(),
                false,
            );
            assert.equal(
                await page
                    .getByRole('button', { name: 'Atverti meniu' })
                    .evaluate((button) => button === document.activeElement),
                true,
            );
            await page.setViewportSize({ width: 1440, height: 1000 });
        },
    );
    await check('real list filters, empty state and pagination', async () => {
        await page.getByLabel('Paieška', { exact: true }).fill('zzzz-no-match');
        await page
            .getByRole('button', { name: 'Filtruoti', exact: true })
            .click();
        await page.getByRole('heading', { name: 'Įrašų nerasta' }).waitFor();
        await shot('09-empty.png');
        await page.getByRole('button', { name: 'Išvalyti' }).click();
        await ready();
        await page.getByLabel('Įrašų puslapyje').selectOption('3');
        await page
            .getByRole('button', { name: 'Filtruoti', exact: true })
            .click();
        await ready();
        await page.waitForFunction(
            () => document.querySelectorAll('.animal-card').length === 3,
        );
        assert.equal(await page.locator('.animal-card').count(), 3);
        await page.getByRole('button', { name: 'Kitas →' }).click();
        await page.waitForURL('**page=2**');
        await ready();
        assert.ok(new URL(page.url()).searchParams.get('page') === '2');
    });
    await check(
        'loading, network error and successful retry without browser alerts',
        async () => {
            let release;
            const gate = new Promise((resolve) => {
                release = resolve;
            });
            await page.route('**/api/animals?*', async (route) => {
                await gate;
                await route.continue();
            });
            await goto('/animals');
            await page.getByRole('status').waitFor();
            await shot('10-loading.png');
            release();
            await ready();
            await page.unroute('**/api/animals?*');
            let fail = true;
            await page.route('**/api/animals?*', (route) =>
                fail ? route.abort() : route.continue(),
            );
            await goto('/animals?search=');
            await page
                .getByRole('button', { name: 'Bandyti dar kartą' })
                .waitFor();
            await shot('11-network-error.png');
            fail = false;
            await page
                .getByRole('button', { name: 'Bandyti dar kartą' })
                .click();
            await ready();
            await page.unroute('**/api/animals?*');
        },
    );
    await check(
        'administrator creates a shelter through the modal and keyboard focus returns',
        async () => {
            await login('admin@example.test');
            await goto('/shelters');
            const trigger = page.getByRole('button', {
                name: '+ Pridėti prieglaudą',
                exact: true,
            });
            await trigger.click();
            await page.getByRole('dialog').waitFor();
            for (let index = 0; index < 12; index++) {
                await page.keyboard.press('Tab');
                assert.equal(
                    await page
                        .getByRole('dialog')
                        .evaluate((element) =>
                            element.contains(document.activeElement),
                        ),
                    true,
                );
            }
            await page.keyboard.press('Escape');
            assert.equal(
                await trigger.evaluate(
                    (button) => button === document.activeElement,
                ),
                true,
            );
            await trigger.click();
            for (const [label, value] of [
                ['Pavadinimas', 'L3 patikros prieglauda'],
                ['Aprašymas', 'Sintetinė prieglauda naršyklės patikrai.'],
                ['Miestas', 'Kaunas'],
                ['Adresas', 'Patikros g. 3'],
                ['El. paštas', 'l3-shelter@example.test'],
                ['Telefono numeris', '+37060000003'],
            ])
                await page
                    .getByRole('dialog')
                    .getByLabel(label, { exact: true })
                    .fill(value);
            await page.setViewportSize({ width: 390, height: 844 });
            await noOverflow();
            const dialog = page.getByRole('dialog');
            assert.equal(
                await dialog.evaluate(
                    (element) => element.scrollWidth <= element.clientWidth,
                ),
                true,
            );
            await shot('12-create-shelter-mobile.png');
            await page.setViewportSize({ width: 1440, height: 1000 });
            shelter = await save('POST', '/api/shelters');
        },
    );
    await check(
        'shelter edit and hierarchical animal create, read and edit',
        async () => {
            await goto(`/shelters/${shelter.id}`);
            await page
                .getByRole('button', { name: 'Redaguoti', exact: true })
                .click();
            await page
                .getByRole('dialog')
                .getByLabel('Aprašymas', { exact: true })
                .fill('Atnaujinta sintetinė prieglauda naršyklės patikrai.');
            await save('PATCH', `/api/shelters/${shelter.id}`);
            await page
                .getByRole('button', { name: '+ Pridėti gyvūną', exact: true })
                .click();
            const dialog = page.getByRole('dialog');
            await dialog.getByLabel('Vardas', { exact: true }).fill('L3 Mila');
            await dialog
                .getByLabel('Rūšis', { exact: true })
                .selectOption('dog');
            await dialog
                .getByLabel('Lytis', { exact: true })
                .selectOption('female');
            await dialog
                .getByLabel('Gimimo data (neprivaloma)')
                .fill('2023-02-01');
            await dialog
                .getByLabel('Aprašymas', { exact: true })
                .fill('Rami sintetinė kalytė vietinei patikrai.');
            animal = await save('POST', '/api/animals');
            await page
                .getByRole('heading', { name: 'L3 Mila', exact: true })
                .waitFor();
            await shot('02-shelter-desktop.png');
            await goto(`/animals/${animal.id}`);
            await page
                .getByRole('button', { name: 'Redaguoti', exact: true })
                .click();
            await page
                .getByRole('dialog')
                .getByLabel('Aprašymas', { exact: true })
                .fill('Atnaujintas gyvūno aprašymas.');
            await save('PATCH', `/api/animals/${animal.id}`);
            await page
                .getByText('Atnaujintas gyvūno aprašymas.', { exact: true })
                .waitFor();
            await page.getByRole('link', { name: 'Gyvūno paraiškos' }).click();
            await page
                .getByRole('heading', { name: 'Įrašų nerasta' })
                .waitFor();
        },
    );
    await check(
        'caregiver creates, reads, edits and deletes an own pending application',
        async () => {
            await logout();
            await login('caregiver1@example.test');
            await goto(`/animals/${animal.id}`);
            assert.equal(
                await page
                    .getByRole('button', { name: 'Redaguoti', exact: true })
                    .count(),
                0,
            );
            await page
                .getByRole('button', { name: 'Pateikti globos paraišką' })
                .click();
            for (const [label, value] of [
                ['Globos pradžia', '2027-01-05'],
                ['Globos pabaiga', '2027-02-05'],
                ['Telefono numeris', '+37060000004'],
                ['Globos sąlygos', 'Ramus butas ir kasdienė gyvūno priežiūra.'],
            ])
                await page
                    .getByRole('dialog')
                    .getByLabel(label, { exact: true })
                    .fill(value);
            await shot('03-animal-application-desktop.png');
            const first = await save(
                'POST',
                '/api/foster-applications',
                'Pateikti paraišką',
            );
            await page.waitForURL('**/applications');
            await goto(`/applications/${first.id}`);
            await page
                .getByRole('button', { name: 'Redaguoti', exact: true })
                .click();
            await page
                .getByRole('dialog')
                .getByLabel('Telefono numeris', { exact: true })
                .fill('+37060000005');
            await save('PATCH', `/api/foster-applications/${first.id}`);
            await page
                .getByRole('button', { name: 'Pašalinti', exact: true })
                .click();
            await save(
                'DELETE',
                `/api/foster-applications/${first.id}`,
                'Pašalinti',
            );
            await goto(`/animals/${animal.id}`);
            await page
                .getByRole('button', { name: 'Pateikti globos paraišką' })
                .click();
            for (const [label, value] of [
                ['Globos pradžia', '2027-01-06'],
                ['Globos pabaiga', '2027-02-06'],
                ['Telefono numeris', '+37060000004'],
                ['Globos sąlygos', 'Ramus butas ir kasdienė priežiūra.'],
            ])
                await page
                    .getByRole('dialog')
                    .getByLabel(label, { exact: true })
                    .fill(value);
            application = await save(
                'POST',
                '/api/foster-applications',
                'Pateikti paraišką',
            );
        },
    );
    await check(
        'foreign caregiver detail denied; role assignment revokes the existing target session',
        async () => {
            const foreignContext = await browser.newContext();
            const foreign = await foreignContext.newPage();
            await login('caregiver2@example.test', foreign);
            await goto(`/applications/${application.id}`, foreign);
            await foreign.getByRole('alert').waitFor();
            assert.equal(
                await foreign
                    .getByRole('button', { name: 'Redaguoti', exact: true })
                    .count(),
                0,
            );
            await logout();
            await login('admin@example.test');
            await goto('/users?pageSize=24');
            await page
                .locator('.user-row')
                .filter({ hasText: 'caregiver2@example.test' })
                .getByRole('button', { name: 'Keisti rolę' })
                .click();
            await page
                .getByRole('dialog')
                .getByLabel('Rolė', { exact: true })
                .selectOption('shelterStaff');
            await page
                .getByRole('dialog')
                .getByLabel('Prieglauda', { exact: true })
                .selectOption(String(shelter.id));
            await save('PATCH', '/api/users/5/role').catch(async (error) => {
                throw error;
            });
            await shot('13-admin-roles.png');
            await page.setViewportSize({ width: 768, height: 1024 });
            await noOverflow();
            await shot('17-admin-tablet.png');
            await page.setViewportSize({ width: 1440, height: 1000 });
            await goto('/account', foreign);
            await foreign
                .getByRole('button', { name: 'Atnaujinti sesiją' })
                .click();
            await foreign
                .getByRole('heading', {
                    name: 'Prisijunkite, kad galėtumėte tęsti',
                })
                .waitFor();
            await foreignContext.close();
        },
    );
    await check(
        'staff ownership, application decisions, full hierarchy and deletion conflict',
        async () => {
            await logout();
            await login('caregiver2@example.test');
            await goto(`/animals/${animal.id}`);
            await page
                .getByRole('button', { name: 'Redaguoti', exact: true })
                .click();
            await page
                .getByRole('dialog')
                .getByLabel('Aprašymas', { exact: true })
                .fill('Prieglaudos darbuotojo atnaujintas gyvūno aprašymas.');
            await save('PATCH', `/api/animals/${animal.id}`);
            await goto(`/shelters/${shelter.id}`);
            await page
                .getByRole('button', { name: 'Redaguoti', exact: true })
                .click();
            await page
                .getByRole('dialog')
                .getByLabel('Aprašymas', { exact: true })
                .fill('Prieglaudos darbuotojo atnaujinta informacija.');
            await save('PATCH', `/api/shelters/${shelter.id}`);
            await goto(
                `/shelters/${shelter.id}/animals/${animal.id}/applications/${application.id}`,
            );
            assert.equal(
                await page
                    .getByRole('button', { name: 'Redaguoti', exact: true })
                    .count(),
                0,
            );
            await page
                .getByRole('button', { name: 'Priimti sprendimą' })
                .click();
            await page
                .getByRole('dialog')
                .getByLabel('Nauja būsena')
                .selectOption('approved');
            await save(
                'PATCH',
                `/api/foster-applications/${application.id}/status`,
            );
            await page.getByText('Patvirtinta', { exact: true }).waitFor();
            await page
                .getByRole('button', { name: 'Priimti sprendimą' })
                .click();
            await page
                .getByRole('dialog')
                .getByLabel('Nauja būsena')
                .selectOption('completed');
            await save(
                'PATCH',
                `/api/foster-applications/${application.id}/status`,
            );
            await page.getByText('Užbaigta', { exact: true }).waitFor();
            await goto(
                `/shelters/${shelter.id}/animals/${animal.id}/applications`,
            );
            await page
                .getByRole('link', {
                    name: `Paraiška #${application.id}`,
                    exact: true,
                })
                .waitFor();
            await shot('04-applications-desktop.png');
            await page.setViewportSize({ width: 768, height: 1024 });
            await noOverflow();
            await shot('14-staff-tablet.png');
            await page.setViewportSize({ width: 1440, height: 1000 });
            await goto(`/animals/${animal.id}`);
            await page
                .getByRole('button', { name: 'Pašalinti', exact: true })
                .click();
            const conflict = page.waitForResponse(
                (response) =>
                    response.request().method() === 'DELETE' &&
                    response.url().endsWith(`/api/animals/${animal.id}`),
            );
            await page
                .getByRole('dialog')
                .getByRole('button', { name: 'Pašalinti', exact: true })
                .click();
            assert.equal((await conflict).status(), 409);
            await page.getByRole('dialog').getByRole('alert').waitFor();
            await shot('15-delete-conflict.png');
            await page
                .getByRole('dialog')
                .getByRole('button', { name: 'Atšaukti', exact: true })
                .click();
            await goto('/shelters/1');
            assert.equal(
                await page
                    .getByRole('button', { name: 'Redaguoti', exact: true })
                    .count(),
                0,
            );
            await goto(
                `/shelters/1/animals/${animal.id}/applications/${application.id}`,
            );
            await page.getByRole('alert').waitFor();
        },
    );
    await check(
        'administrator deletes completed application, animal and now-empty shelter',
        async () => {
            await logout();
            await login('admin@example.test');
            for (const [route, apiPath] of [
                [
                    `/applications/${application.id}`,
                    `/api/foster-applications/${application.id}`,
                ],
                [`/animals/${animal.id}`, `/api/animals/${animal.id}`],
            ]) {
                await goto(route);
                await page
                    .getByRole('button', { name: 'Pašalinti', exact: true })
                    .click();
                await save('DELETE', apiPath, 'Pašalinti');
            }
            // Staff assignment still prevents shelter deletion; first return that synthetic test user to caregiver.
            await goto('/users?pageSize=24');
            await page
                .locator('.user-row')
                .filter({ hasText: 'caregiver2@example.test' })
                .getByRole('button', { name: 'Keisti rolę' })
                .click();
            await page
                .getByRole('dialog')
                .getByLabel('Rolė', { exact: true })
                .selectOption('caregiver');
            await save('PATCH', '/api/users/5/role');
            await goto(`/shelters/${shelter.id}`);
            await page
                .getByRole('button', { name: 'Pašalinti', exact: true })
                .click();
            await save('DELETE', `/api/shelters/${shelter.id}`, 'Pašalinti');
        },
    );
    const email = `l3-browser-${Date.now()}@example.test`;
    await check(
        'registration, real refresh, memory-only reload and server logout',
        async () => {
            await logout();
            await goto('/register');
            await page
                .getByLabel('Vardas', { exact: true })
                .fill('L3 naršyklės globėjas');
            await page.getByLabel('El. paštas', { exact: true }).fill(email);
            await page
                .getByLabel('Slaptažodis', { exact: true })
                .fill(session.password);
            await page
                .getByRole('button', { name: 'Sukurti paskyrą', exact: true })
                .click();
            await page.waitForURL('**/login');
            await login(email);
            await goto('/account');
            const renewal = page.waitForResponse((response) =>
                response.url().endsWith('/api/auth/refresh'),
            );
            await page
                .getByRole('button', { name: 'Atnaujinti sesiją' })
                .click();
            assert.equal((await renewal).status(), 200);
            assert.equal(
                await page.evaluate(
                    () =>
                        localStorage.length === 0 &&
                        sessionStorage.length === 0,
                ),
                true,
            );
            await page.reload();
            await page
                .getByRole('heading', {
                    name: 'Prisijunkite, kad galėtumėte tęsti',
                })
                .waitFor();
            await login(email);
        },
    );
    await check(
        'TOTP setup, enable, recovery login, replay rejection, TOTP login and disable',
        async () => {
            await goto('/account');
            await page.getByRole('button', { name: 'Paruošti 2FA' }).click();
            const secret = await page
                .getByLabel('Programėlės paslaptis')
                .inputValue();
            redact.push(secret);
            await page
                .getByRole('dialog')
                .getByLabel('Programėlės kodas', { exact: true })
                .fill(totp(secret));
            await page
                .getByRole('dialog')
                .getByRole('button', { name: 'Įjungti', exact: true })
                .click();
            const recovery = (
                await page
                    .getByLabel('Atsarginiai kodai', { exact: true })
                    .inputValue()
            ).split('\n');
            redact.push(...recovery);
            assert.equal(recovery.length, 10);
            await page
                .getByRole('button', { name: 'Išsaugojau, uždaryti' })
                .click();
            await page.getByText('Įjungtas', { exact: true }).waitFor();
            await shot('16-account-2fa-enabled.png');
            await logout();
            async function challenge() {
                await goto('/login');
                await page
                    .getByLabel('El. paštas', { exact: true })
                    .fill(email);
                await page
                    .getByLabel('Slaptažodis', { exact: true })
                    .fill(session.password);
                await page
                    .getByRole('button', { name: 'Prisijungti', exact: true })
                    .click();
                await page
                    .getByLabel('Programėlės kodas', { exact: true })
                    .waitFor();
            }
            await challenge();
            await page
                .getByRole('button', { name: 'Naudoti atsarginį kodą' })
                .click();
            await page
                .getByLabel('Atsarginis kodas', { exact: true })
                .fill(recovery[0]);
            await page
                .getByRole('button', { name: 'Prisijungti', exact: true })
                .click();
            await page.waitForURL('**/animals');
            await logout();
            await challenge();
            await page
                .getByRole('button', { name: 'Naudoti atsarginį kodą' })
                .click();
            await page
                .getByLabel('Atsarginis kodas', { exact: true })
                .fill(recovery[0]);
            const replay = page.waitForResponse((response) =>
                response.url().endsWith('/api/auth/login'),
            );
            await page
                .getByRole('button', { name: 'Prisijungti', exact: true })
                .click();
            assert.equal((await replay).status(), 401);
            await page
                .getByRole('button', { name: 'Naudoti programėlės kodą' })
                .click();
            await page
                .getByLabel('Programėlės kodas', { exact: true })
                .fill(totp(secret, 1));
            await page
                .getByRole('button', { name: 'Prisijungti', exact: true })
                .click();
            await page.waitForURL('**/animals');
            await goto('/account');
            await page
                .getByRole('button', { name: 'Išjungti 2FA', exact: true })
                .click();
            await page
                .getByRole('dialog')
                .getByLabel('Slaptažodis', { exact: true })
                .fill(session.password);
            await page
                .getByLabel('Patvirtinimo būdas')
                .selectOption('recoveryCode');
            await page
                .getByRole('dialog')
                .getByLabel('Atsarginis kodas', { exact: true })
                .fill(recovery[1]);
            await save('POST', '/api/auth/two-factor/disable', 'Išjungti');
            await page.getByText('Neįjungtas', { exact: true }).waitFor();
            await logout();
            await page.setViewportSize({ width: 390, height: 844 });
            await goto('/login');
            await noOverflow();
            await shot('05-mobile-login.png');
        },
    );
    await check(
        'no runtime exceptions, no browser alerts and no unexpected server errors',
        async () => {
            assert.deepEqual(pageErrors, []);
            assert.deepEqual(alerts, []);
            assert.equal(
                Object.keys(statuses).some((status) => Number(status) >= 500),
                false,
            );
        },
    );
    await writeFile(
        path.join(output, 'ui-results.json'),
        JSON.stringify(
            {
                passed: true,
                checks,
                screenshots,
                statuses,
                pageErrors,
                alerts,
                backend: 'disposable local PostgreSQL schema',
                client: base,
            },
            null,
            2,
        ),
    );
} catch (error) {
    let message = error instanceof Error ? error.message : String(error);
    for (const value of redact)
        message = message.replaceAll(value, '[redacted]');
    await writeFile(
        path.join(output, 'ui-results.json'),
        JSON.stringify(
            { passed: false, checks, screenshots, statuses, failure: message },
            null,
            2,
        ),
    );
    console.error(message);
    process.exitCode = 1;
} finally {
    await browser.close();
}
