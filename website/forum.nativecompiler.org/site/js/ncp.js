// Sync WebLingo Forum's <markdown-editor> theme attribute with the browser's light/dark preference.

const dark = window.matchMedia('(prefers-color-scheme: dark)');

function theme(editor) {
    editor.setAttribute('theme', dark.matches ? 'dark' : 'light');
}

function themeAll() {
    for (const editor of document.querySelectorAll('markdown-editor')) {
        theme(editor);
    }
}

new MutationObserver(records => {
    for (const record of records) {
        for (const node of record.addedNodes) {
            if (node.nodeType === Node.ELEMENT_NODE) {
                if (node.localName === 'markdown-editor') {
                    theme(node);
                }
                for (const editor of node.querySelectorAll('markdown-editor')) {
                    theme(editor);
                }
            }
        }
    }
}).observe(document.body, { childList: true, subtree: true });

dark.addEventListener('change', themeAll);
themeAll();
