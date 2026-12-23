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
