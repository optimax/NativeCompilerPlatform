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

// Add a show/hide password toggle button to password fields on account pages.
const passwordPaths = new Set(['/account/sign-in', '/account/sign-up', '/account/profile', '/account/reset']);
if (passwordPaths.has(window.location.pathname.replace(/\/+$/, ''))) {
    const eyeSolid = '<svg viewBox="0 0 24 24" width="18" height="18" fill="currentColor" aria-hidden="true">'
        + '<path d="M12 5C6.5 5 2.1 8.4 1 12c1.1 3.6 5.5 7 11 7s9.9-3.4 11-7c-1.1-3.6-5.5-7-11-7Z'
        + 'm0 11a4 4 0 1 1 0-8 4 4 0 0 1 0 8Zm0-6.2a2.2 2.2 0 1 0 0 4.4 2.2 2.2 0 0 0 0-4.4Z"/></svg>';
    const eyeOffSolid = '<svg viewBox="0 0 24 24" width="18" height="18" fill="currentColor" aria-hidden="true">'
        + '<path d="M3.28 2.22a.75.75 0 1 0-1.06 1.06l2.58 2.58A12.5 12.5 0 0 0 1 12c1.1 3.6 5.5 7 11 7'
        + ' 2.15 0 4.14-.52 5.83-1.42l2.89 2.9a.75.75 0 1 0 1.06-1.06L3.28 2.22ZM12 16a4 4 0 0 1-3.93-4.74'
        + 'l5.67 5.67c-.54.05-1.14.07-1.74.07Zm8.42-1.7A12.3 12.3 0 0 0 23 12c-1.1-3.6-5.5-7-11-7'
        + '-1.46 0-2.85.24-4.12.68l2.06 2.06A4 4 0 0 1 16 12c0 .62-.14 1.21-.39 1.74l4.81 4.56Z"/></svg>';

    for (const input of document.querySelectorAll('input[type="password"]')) {
        if (input.closest('.ncp-pw-wrap')) continue;
        const wrap = document.createElement('span');
        wrap.className = 'ncp-pw-wrap';
        input.parentNode.insertBefore(wrap, input);
        wrap.appendChild(input);

        const btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'ncp-pw-toggle';
        btn.setAttribute('aria-label', 'Show password');
        btn.setAttribute('aria-pressed', 'false');
        btn.title = 'Show password';
        btn.innerHTML = eyeSolid;
        btn.addEventListener('click', () => {
            const show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            btn.setAttribute('aria-pressed', show ? 'true' : 'false');
            btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
            btn.title = show ? 'Hide password' : 'Show password';
            btn.innerHTML = show ? eyeOffSolid : eyeSolid;
        });
        wrap.appendChild(btn);
    }
}
