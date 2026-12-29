const { test, beforeEach } = require('node:test');
const assert = require('node:assert');
const fs = require('node:fs');
const path = require('node:path');
const { JSDOM } = require('jsdom');

const script = fs.readFileSync(
    path.join(__dirname, '..', '..', 'Dnn.CommunityForums', 'scripts', 'dcf-popup-menu.js'), 'utf8');

let window;
let document;

beforeEach(() => {
    const dom = new JSDOM(`
        <div id="outside">outside</div>
        <ul>
            <li class="dcf-popup-menu" id="m1">
                <ul class="dcf-popup-menu-content"><li id="item1">Item</li></ul>
                <button type="button" class="dcf-popup-menu-toggle" id="t1" aria-expanded="false">...</button>
            </li>
            <li class="dcf-popup-menu" id="m2">
                <ul class="dcf-popup-menu-content"><li>Item</li></ul>
                <button type="button" class="dcf-popup-menu-toggle" id="t2" aria-expanded="false">...</button>
            </li>
        </ul>`, { runScripts: 'outside-only' });
    window = dom.window;
    document = window.document;
    window.eval(script);
});

const isOpen = (id) => document.getElementById(id).classList.contains('dcf-open');

test('click on toggle opens the menu and sets aria-expanded', () => {
    document.getElementById('t1').click();
    assert.strictEqual(isOpen('m1'), true);
    assert.strictEqual(document.getElementById('t1').getAttribute('aria-expanded'), 'true');
});

test('second click on toggle closes the menu', () => {
    document.getElementById('t1').click();
    document.getElementById('t1').click();
    assert.strictEqual(isOpen('m1'), false);
    assert.strictEqual(document.getElementById('t1').getAttribute('aria-expanded'), 'false');
});

test('click outside closes an open menu', () => {
    document.getElementById('t1').click();
    document.getElementById('outside').click();
    assert.strictEqual(isOpen('m1'), false);
});

test('opening one menu closes another', () => {
    document.getElementById('t1').click();
    document.getElementById('t2').click();
    assert.strictEqual(isOpen('m1'), false);
    assert.strictEqual(document.getElementById('t1').getAttribute('aria-expanded'), 'false');
    assert.strictEqual(isOpen('m2'), true);
});

test('Escape closes an open menu', () => {
    document.getElementById('t1').click();
    document.dispatchEvent(new window.KeyboardEvent('keydown', { key: 'Escape' }));
    assert.strictEqual(isOpen('m1'), false);
});

test('clicking a menu item closes the menu', () => {
    document.getElementById('t1').click();
    document.getElementById('item1').click();
    assert.strictEqual(isOpen('m1'), false);
});

test('initially hides menus with whitespace or only hidden items', () => {
    const dom = new JSDOM(`
        <style>.hidden-item { display: none; }</style>
        <div class="dcf-popup-menu"><ul class="dcf-popup-menu-content"> \n </ul><button class="dcf-popup-menu-toggle" id="empty"></button></div>
        <div class="dcf-popup-menu"><ul class="dcf-popup-menu-content"><li class="hidden-item">Hidden</li><li hidden>Hidden</li></ul><button class="dcf-popup-menu-toggle" id="hidden"></button></div>
        <div class="dcf-popup-menu"><ul class="dcf-popup-menu-content"><li style="visibility: hidden">Hidden</li><li>Visible</li></ul><button class="dcf-popup-menu-toggle" id="visible"></button></div>`, { runScripts: 'outside-only' });
    dom.window.eval(script);
    assert.strictEqual(dom.window.document.getElementById('empty').hidden, true);
    assert.strictEqual(dom.window.document.getElementById('hidden').hidden, true);
    assert.strictEqual(dom.window.document.getElementById('visible').hidden, false);
    dom.window.close();
});

test('hides and closes an open menu when its last item is removed, then restores it', async () => {
    const toggle = document.getElementById('t1');
    const item = document.getElementById('item1');
    const content = item.parentElement;
    toggle.click();
    item.remove();
    await Promise.resolve();
    assert.strictEqual(toggle.hidden, true);
    assert.strictEqual(isOpen('m1'), false);
    assert.strictEqual(toggle.getAttribute('aria-expanded'), 'false');
    assert.strictEqual(document.getElementById('t2').hidden, false);

    content.appendChild(item);
    await Promise.resolve();
    assert.strictEqual(toggle.hidden, false);
    toggle.click();
    assert.strictEqual(isOpen('m1'), true);
});

test('tracks changes to item visibility', async () => {
    const toggle = document.getElementById('t1');
    const item = document.getElementById('item1');
    item.style.display = 'none';
    await Promise.resolve();
    assert.strictEqual(toggle.hidden, true);
    item.style.display = '';
    item.hidden = true;
    await Promise.resolve();
    assert.strictEqual(toggle.hidden, true);
    item.hidden = false;
    await Promise.resolve();
    assert.strictEqual(toggle.hidden, false);

    const style = document.createElement('style');
    style.textContent = '.hidden-item { visibility: hidden; }';
    document.head.appendChild(style);
    item.classList.add('hidden-item');
    await Promise.resolve();
    assert.strictEqual(toggle.hidden, true);
    item.classList.remove('hidden-item');
    await Promise.resolve();
    assert.strictEqual(toggle.hidden, false);
});

test('initializes menus added after the script runs', async () => {
    const container = document.createElement('div');
    container.innerHTML = '<div class="dcf-popup-menu"><ul class="dcf-popup-menu-content">  </ul><button class="dcf-popup-menu-toggle"></button></div>';
    document.body.appendChild(container);
    await Promise.resolve();
    assert.strictEqual(container.querySelector('button').hidden, true);
});
