(function () {
    const validModes = new Set(["system", "light", "dark"]);

    function normalize(mode) {
        return validModes.has(mode) ? mode : "system";
    }

    function apply(mode) {
        const root = document.documentElement;
        const normalized = normalize(mode);

        if (normalized === "system") {
            root.removeAttribute("data-theme");
            root.style.colorScheme = "light dark";
            return normalized;
        }

        root.setAttribute("data-theme", normalized);
        root.style.colorScheme = normalized;
        return normalized;
    }

    function getStored(storageKey, fallback) {
        try {
            const value = window.localStorage.getItem(storageKey);
            return value ?? fallback;
        } catch {
            return fallback;
        }
    }

    function setStored(storageKey, value) {
        try {
            window.localStorage.setItem(storageKey, value);
        } catch {
            // Keep functioning without storage access.
        }
    }

    window.themeManager = {
        init(defaultMode, storageKey) {
            const mode = apply(getStored(storageKey, defaultMode));
            setStored(storageKey, mode);
            return mode;
        },
        setTheme(mode, storageKey) {
            const applied = apply(mode);
            setStored(storageKey, applied);
            return applied;
        },
        getTheme(storageKey) {
            return normalize(getStored(storageKey, "system"));
        }
    };

    const startupMode = getStored("llmproxies.theme", "system");
    apply(startupMode);
})();
