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
            authLoader.textContent = "Verifying your session...";
            authLoader.style.cssText =
                "position:fixed;inset:0;z-index:9999;display:flex;align-items:center;justify-content:center;background:#fff;color:#334155;font:14px Arial,sans-serif";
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
