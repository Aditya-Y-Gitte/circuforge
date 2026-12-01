(function () {
    "use strict";

    const ROLE_ROUTES = {
        SUPER_ADMIN: "/pages/admin/dashboard.html",
        GOVERNMENT_USER: "/pages/government/dashboard.html",
        INDUSTRY_ADMIN: "/pages/industry/dashboard.html"
    };
    const ACCESS_TOKEN_KEY = "circuforge.accessToken";
    const REFRESH_TOKEN_KEY = "circuforge.refreshToken";
    const EXPIRES_AT_KEY = "circuforge.accessTokenExpiresAt";
    const THEME_STORAGE_KEY = "circuforge.theme";
    if (/\/pages\/government\//i.test(window.location.pathname)) {
        document.documentElement.dataset.portal = "government";
    }
    const defaultApiBase = window.location.origin === "http://localhost:3000"
        ? "http://localhost:5000/api/v1"
        : "/api/v1";
    const apiBaseSetting = window.CIRCUFORGE_API_BASE ||
        document.querySelector('meta[name="circuforge-api-base"]')?.content ||
        defaultApiBase;
    const apiBase = new URL(apiBaseSetting, window.location.origin).href.replace(/\/+$/, "");
    let refreshPromise = null;
    let userPromise = null;
    let authLoader = null;
    let activeRequests = 0;
    let requestProgress = null;
    let requestProgressTimer = null;

    function createUiIcon(paths, className) {
        const icon = document.createElementNS("http://www.w3.org/2000/svg", "svg");
        icon.setAttribute("viewBox", "0 0 24 24");
        icon.setAttribute("width", "18");
        icon.setAttribute("height", "18");
        icon.setAttribute("aria-hidden", "true");
        icon.setAttribute("focusable", "false");
        if (className) {
            icon.setAttribute("class", className);
        }
        icon.innerHTML = paths;
        return icon;
    }

    function installGovernmentIcons() {
        if (document.documentElement.dataset.portal !== "government") {
            return;
        }

        const pathsByPage = {
            "dashboard.html": '<rect x="3" y="3" width="8" height="8" rx="1.5"/><rect x="13" y="3" width="8" height="5" rx="1.5"/><rect x="13" y="10" width="8" height="11" rx="1.5"/><rect x="3" y="13" width="8" height="8" rx="1.5"/>',
            "industry-registery.html": '<path d="M3 21h18M5 21V7l7-4 7 4v14M9 10h1m4 0h1m-6 4h1m4 0h1m-5 7v-4h4v4"/>',
            "monitoring.html": '<path d="m9 4-2 3 3 1"/><path d="M7 7h7a4 4 0 0 1 3.5 2"/><path d="m18 8 2 3-3 1"/><path d="m18 11-3.5 6H11"/><path d="m11 18-3 2-2-3"/><path d="m8 19-3-5 1-2"/>',
            "analytics.html": '<path d="M4 19V5m0 14h17"/><path d="m7 15 4-4 3 2 6-7"/><path d="M17 6h3v3"/>',
            "reports.html": '<path d="M6 3h9l4 4v14H6z"/><path d="M14 3v5h5M9 13h7m-7 4h7"/>',
            "notifications.html": '<path d="M18 9a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9"/><path d="M10 21h4"/>'
        };
        const placeholderGlyphs = new Set(["▦", "▥", "♻", "✓", "▤", "●"]);

        document.querySelectorAll("#sidebar nav a[href]").forEach(link => {
            const page = link.getAttribute("href").split("/").pop();
            const paths = pathsByPage[page];
            const iconContainer = Array.from(link.querySelectorAll("span")).find(span =>
                span.childElementCount === 0 && placeholderGlyphs.has(span.textContent.trim()));
            if (paths && iconContainer) {
                iconContainer.classList.add("cf-nav-icon");
                iconContainer.replaceChildren(createUiIcon(paths));
            }
        });

        const header = document.querySelector(".app-shell > header");
        const searchGlyph = header && header.querySelector("label > span");
        if (searchGlyph && searchGlyph.textContent.trim() === "⌕") {
            searchGlyph.replaceChildren(createUiIcon('<circle cx="11" cy="11" r="6.5"/><path d="m16 16 4 4"/>', "cf-shell-icon"));
        }

        const notificationButton = document.getElementById("notificationButton");
        if (notificationButton) {
            const oldIcon = Array.from(notificationButton.childNodes).find(node =>
                node.nodeType === Node.TEXT_NODE && node.textContent.trim() === "●");
            if (oldIcon) {
                oldIcon.remove();
            }
            notificationButton.prepend(createUiIcon(
                '<path d="M18 9a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9"/><path d="M10 21h4"/>',
                "cf-shell-icon"
            ));
        }

        const profileButton = document.getElementById("profileButton");
        const chevron = profileButton && Array.from(profileButton.querySelectorAll("span"))
            .find(span => span.childElementCount === 0 && span.textContent.trim() === "⌄");
        if (chevron) {
            chevron.replaceChildren(createUiIcon('<path d="m6 9 6 6 6-6"/>', "cf-shell-icon cf-chevron-icon"));
        }

        const menuButton = document.getElementById("openSidebarButton");
        if (menuButton && menuButton.textContent.trim() === "☰") {
            menuButton.setAttribute("aria-label", "Open navigation");
            menuButton.replaceChildren(createUiIcon('<path d="M4 6h16M4 12h16M4 18h16"/>', "cf-shell-icon"));
        }

        const closeButton = document.getElementById("closeSidebarButton");
        if (closeButton && closeButton.textContent.trim() === "✕") {
            closeButton.setAttribute("aria-label", "Close navigation");
            closeButton.replaceChildren(createUiIcon('<path d="m6 6 12 12M18 6 6 18"/>', "cf-shell-icon"));
        }

        const metricIconPaths = {
            "▥": '<path d="M3 21h18M5 21V7l7-4 7 4v14M9 10h1m4 0h1m-6 4h1m4 0h1m-5 7v-4h4v4"/>',
            "▦": '<rect x="3" y="3" width="8" height="8" rx="1.5"/><rect x="13" y="3" width="8" height="8" rx="1.5"/><rect x="3" y="13" width="8" height="8" rx="1.5"/><rect x="13" y="13" width="8" height="8" rx="1.5"/>',
            "✓": '<path d="m5 12 4 4L19 6"/>',
            "◷": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
            "♻": '<path d="m9 4-2 3 3 1"/><path d="M7 7h7a4 4 0 0 1 3.5 2"/><path d="m18 8 2 3-3 1"/><path d="m18 11-3.5 6H11"/><path d="m11 18-3 2-2-3"/><path d="m8 19-3-5 1-2"/>',
            "⇄": '<path d="M4 8h14l-3-3m5 11H6l3 3"/>',
            "◎": '<circle cx="12" cy="12" r="9"/><circle cx="12" cy="12" r="4"/><path d="M12 12 19 5"/>',
            "!": '<circle cx="12" cy="12" r="9"/><path d="M12 7v5m0 4h.01"/>',
            "⌕": '<circle cx="11" cy="11" r="6.5"/><path d="m16 16 4 4"/>',
            "▤": '<path d="M6 3h9l4 4v14H6z"/><path d="M14 3v5h5M9 13h7m-7 4h7"/>',
            "↓": '<path d="M12 3v12m-5-5 5 5 5-5M5 21h14"/>',
            "•": '<circle cx="12" cy="12" r="8"/>'
        };
        const replaceMetricIcons = root => {
            const icons = [];
            if (root.matches && root.matches(".kpi-icon")) icons.push(root);
            if (root.querySelectorAll) icons.push(...root.querySelectorAll(".kpi-icon"));
            icons.forEach(icon => {
                const paths = metricIconPaths[icon.textContent.trim()];
                if (!paths) return;
                icon.classList.add("cf-kpi-icon");
                icon.replaceChildren(createUiIcon(paths, "cf-kpi-icon-svg"));
            });
        };
        replaceMetricIcons(document.body);
        const metricIconObserver = new MutationObserver(records => {
            records.forEach(record => record.addedNodes.forEach(node => {
                if (node.nodeType === Node.ELEMENT_NODE) replaceMetricIcons(node);
            }));
        });
        metricIconObserver.observe(document.body, { childList: true, subtree: true });
    }

    function applyTheme(theme) {
        document.documentElement.dataset.theme = theme;
        document.documentElement.style.colorScheme = theme;
    }

    function initialTheme() {
        const savedTheme = window.localStorage.getItem(THEME_STORAGE_KEY);
        if (savedTheme === "light" || savedTheme === "dark") {
            return savedTheme;
        }
        return window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light";
    }

    function installThemeToggle() {
        if (!document.body || document.querySelector("[data-cf-theme-toggle]")) {
            return;
        }

        const button = document.createElement("button");
        button.type = "button";
        button.dataset.cfThemeToggle = "true";
        button.className = "cf-theme-toggle";
        button.setAttribute("aria-label", "Switch to dark mode");
        button.title = "Switch to dark mode";

        function syncButton() {
            const isDark = document.documentElement.dataset.theme === "dark";
            const nextMode = isDark ? "light" : "dark";
            button.setAttribute("aria-label", `Switch to ${nextMode} mode`);
            button.setAttribute("aria-pressed", String(isDark));
            button.title = `Switch to ${nextMode} mode`;
            button.innerHTML = isDark
                ? '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="4"></circle><path d="M12 2v2m0 16v2M4.93 4.93l1.42 1.42m11.3 11.3 1.42 1.42M2 12h2m16 0h2M4.93 19.07l1.42-1.42m11.3-11.3 1.42-1.42"></path></svg>'
                : '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M20.9 13A9 9 0 0 1 11 3.1 9 9 0 1 0 20.9 13Z"></path></svg>';
        }

        button.addEventListener("click", function () {
            const theme = document.documentElement.dataset.theme === "dark" ? "light" : "dark";
            window.localStorage.setItem(THEME_STORAGE_KEY, theme);
            applyTheme(theme);
            syncButton();
        });

        window.addEventListener("storage", function (event) {
            if (event.key === THEME_STORAGE_KEY && (event.newValue === "light" || event.newValue === "dark")) {
                applyTheme(event.newValue);
                syncButton();
            }
        });

        const header = document.querySelector(".app-shell > header") ||
            document.querySelector(".government-shell > header") ||
            document.querySelector("body > header");
        const actionGroup = header && header.querySelector(":scope > .ml-auto.flex.items-center");
        const headerLayout = actionGroup || (header && (header.classList.contains("flex")
            ? header
            : header.querySelector(":scope > .flex")));
        if (headerLayout) {
            button.classList.add("cf-theme-toggle-in-header");
            if (actionGroup) {
                button.classList.add("cf-theme-toggle-in-actions");
            }
            const logoutControl = headerLayout.querySelector(":scope > [data-logout]");
            if (headerLayout === header && logoutControl) {
                headerLayout.insertBefore(button, logoutControl);
            } else {
                headerLayout.appendChild(button);
            }
        } else {
            document.body.appendChild(button);
        }
        syncButton();
    }

    function installUiStylesheet() {
        if (document.querySelector('link[data-circuforge-ui]')) {
            return;
        }
        const stylesheet = document.createElement("link");
        stylesheet.rel = "stylesheet";
        stylesheet.href = "/css/circuforge-ui.css";
        stylesheet.dataset.circuforgeUi = "true";
        document.head.appendChild(stylesheet);
    }

    applyTheme(initialTheme());

    function syncLoadingIndicator(element) {
        if (!element || !element.matches("[role='status'], [aria-live], p")) {
            return;
        }
        const text = element.textContent.trim();
        const loading = /^(loading|verifying|checking|signing in|saving|deleting|uploading|submitting|refreshing|updating|issuing)\b/i.test(text) ||
            /\bloading(?:…|\.{3})$/i.test(text);
        if (loading) {
            element.dataset.cfLoading = "true";
        } else {
            delete element.dataset.cfLoading;
        }
    }

    function syncLoadingIndicators(root) {
        if (root.nodeType !== Node.ELEMENT_NODE) {
            return;
        }
        syncLoadingIndicator(root);
        root.querySelectorAll("[role='status'], [aria-live], p").forEach(syncLoadingIndicator);
    }

    function installLoadingIndicators() {
        syncLoadingIndicators(document.documentElement);
        const observer = new MutationObserver(records => {
            records.forEach(record => {
                const element = record.target.nodeType === Node.ELEMENT_NODE
                    ? record.target
                    : record.target.parentElement;
                if (element) {
                    syncLoadingIndicator(element.closest("[role='status'], [aria-live], p") || element);
                }
                record.addedNodes.forEach(node => {
                    if (node.nodeType === Node.ELEMENT_NODE) {
                        syncLoadingIndicators(node);
                    }
                });
            });
        });
        observer.observe(document.documentElement, { childList: true, characterData: true, subtree: true });
    }

    function beginRequest() {
        activeRequests += 1;
        if (requestProgressTimer) {
            window.clearTimeout(requestProgressTimer);
            requestProgressTimer = null;
        }
        if (!document.body) {
            return;
        }
        if (!requestProgress) {
            requestProgress = document.createElement("div");
            requestProgress.className = "cf-api-progress";
            requestProgress.setAttribute("role", "progressbar");
            requestProgress.setAttribute("aria-label", "Loading Circuforge data");
            requestProgress.setAttribute("aria-valuetext", "Loading");
            requestProgress.innerHTML = "<span></span>";
            document.body.appendChild(requestProgress);
        }
        requestProgress.classList.remove("is-done");
    }

    function endRequest() {
        activeRequests = Math.max(0, activeRequests - 1);
        if (activeRequests !== 0 || !requestProgress) {
            return;
        }
        requestProgress.classList.add("is-done");
        requestProgressTimer = window.setTimeout(function () {
            if (activeRequests === 0 && requestProgress) {
                requestProgress.remove();
                requestProgress = null;
                requestProgressTimer = null;
            }
        }, 220);
    }

    installUiStylesheet();
    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", function () {
            installLoadingIndicators();
            installThemeToggle();
            installGovernmentIcons();
        }, { once: true });
    } else {
        installLoadingIndicators();
        installThemeToggle();
        installGovernmentIcons();
    }

    class ApiError extends Error {
        constructor(status, problem) {
            const detail = problem?.detail || problem?.title || `Request failed (${status}).`;
            super(detail);
            this.name = "ApiError";
            this.status = status;
            this.title = problem?.title || "Request failed";
            this.traceId = problem?.traceId || problem?.extensions?.traceId || null;
            this.errors = problem?.errors || null;
        }
    }

    function getToken(key) {
        return sessionStorage.getItem(key);
    }

    function saveSession(session) {
        if (!session?.accessToken || !session?.refreshToken || !session?.expiresIn) {
            throw new Error("The server returned an incomplete authentication session.");
        }
        sessionStorage.setItem(ACCESS_TOKEN_KEY, session.accessToken);
        sessionStorage.setItem(REFRESH_TOKEN_KEY, session.refreshToken);
        sessionStorage.setItem(EXPIRES_AT_KEY, String(Date.now() + session.expiresIn * 1000));
        userPromise = Promise.resolve({
            userId: session.userId,
            email: session.email,
            fullName: session.fullName,
            role: session.role,
            organizationId: session.organizationId
        });
    }

    function clearSession() {
        sessionStorage.removeItem(ACCESS_TOKEN_KEY);
        sessionStorage.removeItem(REFRESH_TOKEN_KEY);
        sessionStorage.removeItem(EXPIRES_AT_KEY);
        userPromise = null;
    }

    function notifyError(error) {
        window.dispatchEvent(new CustomEvent("circuforge:error", { detail: error }));
    }

    async function readResponse(response) {
        if (response.status === 204) {
            return null;
        }
        const contentType = response.headers.get("content-type") || "";
        if (contentType.includes("application/json") || contentType.includes("application/problem+json")) {
            return response.json();
        }
        if (contentType.startsWith("text/")) {
            return response.text();
        }
        return response.blob();
    }

    async function refreshSession() {
        if (refreshPromise) {
            return refreshPromise;
        }
        const refreshToken = getToken(REFRESH_TOKEN_KEY);
        if (!refreshToken) {
            clearSession();
            return false;
        }
        refreshPromise = (async function () {
            try {
                const response = await fetch(`${apiBase}/auth/refresh`, {
                    method: "POST",
                    headers: { "Content-Type": "application/json", "Accept": "application/json" },
                    body: JSON.stringify({ refreshToken })
                });
                const payload = await readResponse(response);
                if (!response.ok) {
                    clearSession();
                    return false;
                }
                saveSession(payload);
                return true;
            } catch (error) {
                clearSession();
                return false;
            } finally {
                refreshPromise = null;
            }
        })();
        return refreshPromise;
    }

    async function request(path, options) {
        const settings = Object.assign({}, options || {});
        const shouldNotify = settings.notify !== false;
        delete settings.notify;
        const retryAfterRefresh = settings.retryAfterRefresh !== false;
        delete settings.retryAfterRefresh;
        const headers = new Headers(settings.headers || {});
        if (settings.body !== undefined && !(settings.body instanceof FormData) && !headers.has("Content-Type")) {
            headers.set("Content-Type", "application/json");
        }
        headers.set("Accept", headers.get("Accept") || "application/json");
        const accessToken = getToken(ACCESS_TOKEN_KEY);
        if (accessToken) {
            headers.set("Authorization", `Bearer ${accessToken}`);
        }

        beginRequest();
        try {
            let response = await fetch(`${apiBase}${path}`, Object.assign({}, settings, {
                headers,
                credentials: "omit"
            }));
            if (response.status === 401 &&
                retryAfterRefresh &&
                path !== "/auth/login" &&
                path !== "/auth/refresh" &&
                await refreshSession()) {
                headers.set("Authorization", `Bearer ${getToken(ACCESS_TOKEN_KEY)}`);
                response = await fetch(`${apiBase}${path}`, Object.assign({}, settings, {
                    headers,
                    credentials: "omit"
                }));
            }

            const payload = await readResponse(response);
            if (!response.ok) {
                throw new ApiError(response.status, payload);
            }
            return payload;
        } catch (error) {
            const surfacedError = error instanceof ApiError
                ? error
                : new ApiError(0, {
                    title: "Connection error",
                    detail: "Could not connect to the Circuforge API. Check the API address and try again."
                });
            if (surfacedError !== error) {
                surfacedError.cause = error;
            }
            if (shouldNotify) {
                notifyError(surfacedError);
            }
            throw surfacedError;
        } finally {
            endRequest();
        }
    }

    async function getCurrentUser(forceReload) {
        if (!forceReload && userPromise) {
            return userPromise;
        }
        userPromise = request("/auth/me", { notify: false })
            .catch(function (error) {
                userPromise = null;
                throw error;
            });
        return userPromise;
    }

    async function login(credentials) {
        const session = await request("/auth/login", {
            method: "POST",
            body: JSON.stringify(credentials),
            notify: false,
            retryAfterRefresh: false
        });
        if (!session?.success) {
            throw new ApiError(401, { detail: "The server could not authenticate this account." });
        }
        saveSession(session);
        return session;
    }

    async function logout() {
        const refreshToken = getToken(REFRESH_TOKEN_KEY);
        try {
            if (refreshToken) {
                await request("/auth/logout", {
                    method: "POST",
                    body: JSON.stringify({ refreshToken }),
                    notify: false,
                    retryAfterRefresh: false
                });
            }
        } finally {
            clearSession();
        }
    }

    function dashboardFor(role) {
        return ROLE_ROUTES[role] || "/pages/login.html";
    }

    async function requireRole(allowedRoles) {
        const roles = Array.isArray(allowedRoles) ? allowedRoles : [allowedRoles];
        if (!getToken(ACCESS_TOKEN_KEY) && !getToken(REFRESH_TOKEN_KEY)) {
            window.location.replace("/pages/login.html");
            return null;
        }
        let authorized = false;
        try {
            const user = await getCurrentUser();
            if (!roles.includes(user.role)) {
                window.location.replace(dashboardFor(user.role));
                return null;
            }
            authorized = true;
            return user;
        } catch (error) {
            clearSession();
            window.location.replace("/pages/login.html?session=invalid");
            return null;
        } finally {
            if (authorized && authLoader) {
                authLoader.remove();
                authLoader = null;
            }
        }
    }

    function setBusy(element, busy, loadingText) {
        if (!element) {
            return;
        }
        element.setAttribute("aria-busy", String(busy));
        if (busy) {
            element.dataset.cfLoading = "true";
        } else {
            delete element.dataset.cfLoading;
        }
        element.disabled = busy;
        if (loadingText) {
            if (!element.dataset.idleText) {
                element.dataset.idleText = element.textContent.trim();
            }
            element.textContent = busy ? loadingText : element.dataset.idleText;
        }
    }

    function showError(message, traceId) {
        let container = document.getElementById("circuforgeGlobalError");
        if (!container) {
            container = document.createElement("div");
            container.id = "circuforgeGlobalError";
            container.setAttribute("role", "alert");
            container.setAttribute("aria-live", "assertive");
            container.className = "fixed bottom-4 right-4 z-[200] max-w-md rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-800 shadow-lg";
            document.body.appendChild(container);
        }
        container.textContent = traceId ? `${message} Reference: ${traceId}` : message;
        container.classList.remove("hidden");
    }

    window.Circuforge = {
        api: { request, get: (path, options) => request(path, options), post: (path, body, options) =>
            request(path, Object.assign({}, options, { method: "POST", body: JSON.stringify(body) })),
        put: (path, body, options) =>
            request(path, Object.assign({}, options, { method: "PUT", body: JSON.stringify(body) })),
        patch: (path, body, options) =>
            request(path, Object.assign({}, options, { method: "PATCH", body: JSON.stringify(body) })),
        delete: (path, options) => request(path, Object.assign({}, options, { method: "DELETE" })) },
        auth: { login, logout, getCurrentUser, requireRole, dashboardFor, clearSession },
        setBusy,
        showError,
        ApiError
    };

    window.addEventListener("circuforge:error", function (event) {
        const error = event.detail;
        if (error instanceof ApiError) {
            showError(error.message, error.traceId);
        } else {
            showError("The service could not be reached. Please try again.");
        }
    });

    const script = document.currentScript;
    const requiredRole = script?.dataset.requiredRole;
    if (requiredRole) {
        document.documentElement.style.visibility = "hidden";
        document.addEventListener("DOMContentLoaded", function () {
            authLoader = document.createElement("div");
            authLoader.setAttribute("role", "status");
            authLoader.setAttribute("aria-live", "polite");
            authLoader.className = "cf-auth-loader";
            authLoader.innerHTML = '<span class="cf-spinner" aria-hidden="true"></span><span>Verifying your session…</span>';
            document.body.appendChild(authLoader);
            document.documentElement.style.visibility = "";
            requireRole(requiredRole.split(",").map(role => role.trim()));
        }, { once: true });
    }

    document.addEventListener("click", function (event) {
        const control = event.target.closest("[data-logout], a, button");
        if (!control || (!control.hasAttribute("data-logout") &&
            control.textContent.trim().toLowerCase() !== "logout")) {
            return;
        }
        event.preventDefault();
        setBusy(control, true, "Signing out...");
        logout().then(function () {
            window.location.assign("/pages/login.html?logout=success");
        }).catch(function () {
            window.location.assign("/pages/login.html?logout=failed");
        });
    });
})();
