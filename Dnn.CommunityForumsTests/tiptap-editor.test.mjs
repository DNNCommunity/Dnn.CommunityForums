// Copyright (c) by DNN Community
//
// DNN Community licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

import assert from 'node:assert/strict'
import { createRequire } from 'node:module'
import { test } from 'node:test'
import { editorLinkOptions } from '../Dnn.CommunityForums/Resources/tiptap-editor3/tiptap-editor.js'
import { editorLinkOptions as bundledLinkOptions } from '../Dnn.CommunityForums/scripts/tiptap-editor.bundle.js'

const require = createRequire(new URL('../Dnn.CommunityForums/package.json', import.meta.url))
const { Editor } = require('@tiptap/core')
const { Link } = require('@tiptap/extension-link')
const { StarterKit } = require('@tiptap/starter-kit')

function createEditor() {
    return new Editor({
        element: null,
        content: { type: 'doc', content: [{ type: 'paragraph' }] },
        extensions: [StarterKit.configure({ link: editorLinkOptions })],
    })
}

test('typing emails leaves plain text while web addresses are linked', () => {
    const editor = createEditor()
    try {
        let state = editor.state.reconfigure({ plugins: editor.extensionManager.plugins })
        for (const text of ['email@example.com ', 'https://example.com ', 'user+tag@example.com ', 'example.org ']) {
            state = state.applyTransaction(state.tr.insertText(text)).state
        }
        const nodes = state.doc.toJSON().content[0].content
        assert.deepEqual(nodes.map(node => ({ text: node.text, href: node.marks?.[0]?.attrs.href })), [
            { text: 'email@example.com ', href: undefined },
            { text: 'https://example.com', href: 'https://example.com' },
            { text: ' user+tag@example.com ', href: undefined },
            { text: 'example.org', href: 'http://example.org' },
            { text: ' ', href: undefined },
        ])
    } finally {
        editor.destroy()
    }
})

test('paste and automatic-link decisions reject emails but preserve URL defaults', () => {
    for (const value of ['email@example.com', 'user+tag@example.com', 'mailto:email@example.com', 'MAILTO:email@example.com']) {
        assert.equal(editorLinkOptions.shouldAutoLink(value), false, value)
    }
    for (const value of ['https://example.com', 'example.com', 'https://user@example.com/path']) {
        assert.equal(editorLinkOptions.shouldAutoLink(value), Link.options.shouldAutoLink(value), value)
        assert.equal(editorLinkOptions.shouldAutoLink(value), true, value)
    }
    assert.equal(editorLinkOptions.shouldAutoLink('127.0.0.1'), Link.options.shouldAutoLink('127.0.0.1'))
})

test('shipped bundle uses the same link policy', () => {
    const context = { defaultValidate: url => Link.options.isAllowedUri(url, { protocols: [] }) }
    for (const value of ['email@example.com', 'mailto:email@example.com', 'https://example.com', 'javascript:alert(1)']) {
        assert.equal(bundledLinkOptions.shouldAutoLink(value), editorLinkOptions.shouldAutoLink(value), value)
        assert.equal(bundledLinkOptions.isAllowedUri(value, context), editorLinkOptions.isAllowedUri(value, context), value)
    }
})

test('URI validation rejects mailto and retains Tiptap unsafe scheme validation', () => {
    const editor = createEditor()
    try {
        const options = editor.extensionManager.extensions.find(extension => extension.name === 'link').options
        const context = { defaultValidate: url => Link.options.isAllowedUri(url, { protocols: [] }), protocols: [], defaultProtocol: 'http' }
        for (const value of ['mailto:email@example.com', 'MAILTO:email@example.com', 'mail\nto:email@example.com', 'javascript:alert(1)']) {
            assert.equal(options.isAllowedUri(value, context), false, value)
        }
        for (const value of ['https://example.com', '/relative', 'https://user@example.com']) {
            assert.equal(options.isAllowedUri(value, context), true, value)
        }
    } finally {
        editor.destroy()
    }
})
