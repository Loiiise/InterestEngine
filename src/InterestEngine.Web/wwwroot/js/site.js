// The few things the site asks of the browser directly. Called in-process from C#, so they stay small and synchronous.
window.interestEngine = {
    storage: {
        get: key => { try { return localStorage.getItem(key); } catch { return null; } },
        set: (key, value) => { try { localStorage.setItem(key, value); } catch { /* refused: nothing is remembered */ } },
        remove: key => { try { localStorage.removeItem(key); } catch { /* nothing to forget */ } },
    },

    // The theme lives on <html>, where index.html set it before anything was drawn.
    theme: {
        get: () => document.documentElement.getAttribute('data-theme') || 'light',
        set: theme => {
            document.documentElement.setAttribute('data-theme', theme);
            try { localStorage.setItem('interestengine.theme', theme); } catch { /* refused */ }
        },
    },

    reload: () => location.reload(),

    // How often the page has gone out of sight, such as behind another tab, or -1 while it is. A hidden page is slowed
    // down, so a calculation only measures how fast this device is when the page stayed in sight.
    timesHidden: (() => {
        let times = 0;
        document.addEventListener('visibilitychange', () => { if (document.hidden) times++; });
        return () => document.hidden ? -1 : times;
    })(),

    // Copies text, such as a settings link, to the clipboard: false when the browser doesn't allow it.
    copy: async text => {
        try { await navigator.clipboard.writeText(text); return true; } catch { return false; }
    },

    // Takes what a settings link carried out of the address, keeping the router's state, without loading anything.
    forgetHash: () => history.replaceState(history.state, '', location.pathname + location.search),

    // A file made in the page, such as a table as CSV: handed over from memory, never uploaded.
    saveFile: (fileName, contents, contentType) => {
        const url = URL.createObjectURL(new Blob([contents], { type: contentType }));
        const link = document.createElement('a');
        link.href = url;
        link.download = fileName;
        document.body.appendChild(link);
        link.click();
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    },
};
