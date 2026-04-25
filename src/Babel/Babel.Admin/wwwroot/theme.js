// Theme management — single attribute: data-bs-theme
// Bootstrap 5.3 + our CSS custom properties both listen to this attribute
(function () {
    const KEY = 'babel-theme';
    const DARK = 'dark';
    const LIGHT = 'light';

    function getPreferred() {
        try {
            var s = localStorage.getItem(KEY);
            if (s === DARK || s === LIGHT) return s;
        } catch(e) {}
        return window.matchMedia('(prefers-color-scheme: dark)').matches ? DARK : LIGHT;
    }

    function apply(theme) {
        document.documentElement.setAttribute('data-bs-theme', theme);
    }

    apply(getPreferred());

    window.babelTheme = {
        toggle: function () {
            var current = document.documentElement.getAttribute('data-bs-theme') || LIGHT;
            var next = current === DARK ? LIGHT : DARK;
            try { localStorage.setItem(KEY, next); } catch(e) {}
            apply(next);
            return next;
        },
        getCurrent: function () {
            return document.documentElement.getAttribute('data-bs-theme') || getPreferred();
        }
    };

    window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', function (e) {
        try {
            if (!localStorage.getItem(KEY)) apply(e.matches ? DARK : LIGHT);
        } catch(e2) {}
    });
})();
