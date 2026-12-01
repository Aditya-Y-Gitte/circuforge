(function () {
    "use strict";

    const api = window.Circuforge.api;
    const el = id => document.getElementById(id);
    const tabsContainer = document.querySelector(".notification-tab")?.parentElement;
    const esc = value => String(value ?? "").replaceAll("&", "&amp;").replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;").replaceAll('"', "&quot;").replaceAll("'", "&#039;");
    let responseData = null;
    let notifications = [];
    let activeCategory = "All";
    let currentId = null;
    let pendingDeleteIds = [];

    function status(message, role) {
        let node = el("governmentPageStatus");
        if (!node) {
            node = document.createElement("p");
            node.id = "governmentPageStatus";
            node.className = "mx-auto max-w-7xl px-5 py-3 text-sm text-slate-700";
            document.querySelector("main")?.before(node);
        }
        node.setAttribute("role", role || "status");
        node.setAttribute("aria-live", role === "alert" ? "assertive" : "polite");
        node.textContent = message;
        node.classList.toggle("hidden", !message);
    }

    function toast(message) {
        el("toastMessage").textContent = message;
        el("toast").setAttribute("role", "status");
        el("toast").setAttribute("aria-live", "polite");
        el("toast").classList.remove("hidden");
        clearTimeout(window.governmentToastTimer);
        window.governmentToastTimer = setTimeout(() => el("toast").classList.add("hidden"), 3500);
    }

    async function loadProfile() {
        const profileNames = [...document.querySelectorAll("p")].filter(node => ["Government User", "Loading account…"].includes(node.textContent.trim()) && node.parentElement.querySelectorAll("p")[0] === node);
        profileNames.forEach(node => {
            node.textContent = "Loading account…";
            const next = node.parentElement.querySelectorAll("p")[1];
            if (next) next.textContent = "";
        });
        try {
            const user = await window.Circuforge.auth.getCurrentUser();
            const name = user.fullName || [user.firstName, user.lastName].filter(Boolean).join(" ") || user.email || "Government user";
            document.querySelectorAll("p").forEach(node => {
                if (!["Government User", "Loading account…"].includes(node.textContent.trim())) return;
                node.textContent = name;
                const next = node.parentElement.querySelectorAll("p")[1];
                if (next) next.textContent = user.email || user.role || "";
            });
            const initials = name.split(/\s+/).slice(0, 2).map(part => part[0] || "").join("").toUpperCase();
            document.querySelectorAll("div").forEach(node => {
                if (node.childElementCount === 0 && ["GU", "…"].includes(node.textContent.trim()) && node.className.includes("rounded-full")) node.textContent = initials;
            });
        } catch {
            profileNames.forEach(node => { node.textContent = "Account details unavailable"; });
        }
    }

    function priorityClass(priority) {
        return priority === "High" || priority === "Urgent" ? "bg-red-100 text-red-700" :
            priority === "Medium" ? "bg-amber-100 text-amber-800" : "bg-slate-100 text-slate-600";
    }

    function categoryClass(category) {
        return category === "Compliance" ? "bg-red-100 text-red-700" :
            category === "Transaction" ? "bg-violet-100 text-violet-700" :
                category === "Registry" ? "bg-amber-100 text-amber-700" : "bg-brand-100 text-brand-700";
    }

    function categoryIcon(category) {
        return { Compliance: "!", Transaction: "⇄", Registry: "▥", System: "i" }[category] || "●";
    }

    function ageGroup(createdAt) {
        const time = new Date(createdAt).getTime();
        if (!Number.isFinite(time)) return "month";
        const age = Math.max(0, Date.now() - time);
        if (age < 24 * 60 * 60 * 1000) return "today";
        if (age < 7 * 24 * 60 * 60 * 1000) return "week";
        if (age < 30 * 24 * 60 * 60 * 1000) return "month";
        return "older";
    }

    function visibleNotifications() {
        const query = el("notificationSearch").value.trim().toLowerCase();
        const priority = el("priorityFilter").value;
        const date = el("dateFilter").value;
        return notifications.filter(item => {
            const matchesQuery = `${item.title} ${item.message} ${item.organizationName} ${item.referenceNumber}`.toLowerCase().includes(query);
            const matchesCategory = activeCategory === "All" ||
                (activeCategory === "Unread" ? !item.isRead : item.category === activeCategory);
            const matchesPriority = priority === "all" || item.priority === priority;
            const group = ageGroup(item.createdAt);
            const matchesDate = date === "all" || group === "today" ||
                (date === "week" && group === "week") || (date === "month" && group === "month");
            return matchesQuery && matchesCategory && matchesPriority && matchesDate;
        });
    }

    function setCounts() {
        const metrics = responseData?.metrics || {};
        const categoryCount = category => notifications.filter(item => item.category === category).length;
        const cards = [
            ["Total Notifications", metrics.totalNotifications ?? notifications.length, "●", "bg-slate-100 text-slate-700"],
            ["Unread", metrics.unreadNotifications ?? notifications.filter(item => !item.isRead).length, "◉", "bg-brand-100 text-brand-700"],
            ["Compliance Alerts", metrics.complianceAlerts ?? categoryCount("Compliance"), "!", "bg-red-100 text-red-700"],
            ["Transactions", metrics.transactionNotifications ?? categoryCount("Transaction"), "⇄", "bg-violet-100 text-violet-700"]
        ];
        el("kpiGrid").innerHTML = cards.map(item =>
            `<article class="card kpi-card"><div class="kpi-icon ${item[3]}">${item[2]}</div><p class="kpi-label">${esc(item[0])}</p><p class="kpi-value">${esc(item[1])}</p></article>`).join("");
        const unread = metrics.unreadNotifications ?? notifications.filter(item => !item.isRead).length;
        el("allTabCount").textContent = metrics.totalNotifications ?? notifications.length;
        el("unreadTabCount").textContent = unread;
        ["headerUnreadCount", "sidebarUnreadCount"].forEach(id => {
            el(id).textContent = unread;
            el(id).classList.toggle("hidden", unread === 0);
        });
        const headerBadge = el("headerUnreadCount");
        if (headerBadge) headerBadge.classList.toggle("hidden", unread === 0);
        const sidebarBadge = el("sidebarUnreadCount");
        if (sidebarBadge) sidebarBadge.classList.toggle("hidden", unread === 0);
    }

    function renderFilters() {
        const categories = [...new Set((responseData?.categorySummary || []).map(item => item.categoryName).filter(Boolean))];
        if (activeCategory !== "All" && activeCategory !== "Unread" && !categories.includes(activeCategory)) activeCategory = "All";
        tabsContainer.innerHTML = `<button class="notification-tab ${activeCategory === "All" ? "active" : ""} px-4 py-3 text-[11px] font-bold" data-category="All">All <span id="allTabCount" class="ml-1 rounded-full bg-slate-100 px-2 py-0.5 text-[9px]"></span></button>` +
            `<button class="notification-tab ${activeCategory === "Unread" ? "active" : ""} px-4 py-3 text-[11px] font-bold" data-category="Unread">Unread <span id="unreadTabCount" class="ml-1 rounded-full bg-brand-100 px-2 py-0.5 text-[9px]"></span></button>` +
            categories.map(category => `<button class="notification-tab ${activeCategory === category ? "active" : ""} px-4 py-3 text-[11px] font-bold" data-category="${esc(category)}">${esc(category)}</button>`).join("");
        document.querySelectorAll(".notification-tab").forEach(button => button.addEventListener("click", () => {
            activeCategory = button.dataset.category;
            document.querySelectorAll(".notification-tab").forEach(tab => tab.classList.toggle("active", tab === button));
            renderList();
        }));
        const priority = el("priorityFilter").value;
        const priorities = [...new Set(notifications.map(item => item.priority).filter(Boolean))];
        el("priorityFilter").innerHTML = '<option value="all">All Priorities</option>' + priorities.map(value =>
            `<option value="${esc(value)}">${esc(value)}</option>`).join("");
        el("priorityFilter").value = priorities.includes(priority) ? priority : "all";
        el("priorityFilter").disabled = false;
    }

    function renderSummary() {
        const summary = responseData?.categorySummary || [];
        const colors = ["bg-red-500", "bg-violet-600", "bg-amber-500", "bg-brand-600"];
        el("summaryBars").innerHTML = summary.length ? summary.map((item, index) =>
            `<div><div class="mb-1 flex justify-between text-[10px]"><span>${esc(item.categoryName)}</span><strong>${esc(item.notificationCount)}</strong></div><div class="bar-track"><div class="bar-fill ${colors[index % colors.length]}" style="width:${Math.max(0, Math.min(100, Number(item.percentage) || 0))}%"></div></div></div>`).join("") :
            `<p class="text-sm text-slate-500">No notification category summary is available.</p>`;
        const preferences = responseData?.preferences || {};
        const channels = [
            ["In-App Notifications", preferences.inAppNotifications],
            ["Email Notifications", preferences.emailNotifications],
            ["SMS Alerts", preferences.smsNotifications],
            ["Critical Alerts", preferences.criticalAlerts]
        ];
        el("channelList").innerHTML = channels.map(([label, enabled]) =>
            `<div class="flex justify-between text-[11px]"><span>${label}</span><span class="rounded-full px-2 py-0.5 text-[9px] font-bold ${enabled ? "bg-eco-100 text-eco-700" : "bg-slate-100 text-slate-600"}">${enabled ? "Enabled" : "Disabled"}</span></div>`).join("");
        el("preferenceFields").innerHTML = channels.map(([label, enabled]) =>
            `<label class="flex justify-between rounded-xl border p-3"><span><span class="block text-[12px] font-semibold">${label}</span><span class="text-[10px] text-slate-500">${enabled ? "Enabled" : "Disabled"} by the current server preference.</span></span><input type="checkbox" ${enabled ? "checked" : ""} disabled aria-label="${label}"></label>`).join("");
        const attention = responseData?.attentionRequired || [];
        const attentionCount = attention.reduce((sum, item) => sum + (Number(item.count) || 0), 0);
        el("attentionRequiredCount").textContent = attentionCount;
        el("attentionRequiredList").innerHTML = attention.length ? attention.map(item => {
            const href = safeRedirect(item.redirectUrl);
            const content = `<p class="text-[12px] font-semibold">${esc(item.title)}${Number(item.count) > 1 ? ` (${esc(item.count)})` : ""}</p><p class="text-[10px] text-slate-500">${esc(item.description)}</p>`;
            return href ? `<a href="${esc(href)}" class="block p-4 hover:bg-slate-50">${content}</a>` :
                `<div class="p-4">${content}</div>`;
        }).join("") : `<p class="p-4 text-sm text-slate-500">No attention items are currently reported.</p>`;
    }

    function renderList() {
        const items = visibleNotifications();
        el("notificationList").innerHTML = items.map(item => {
            const organization = item.organizationName ? `<span>${esc(item.organizationName)}</span>` : "";
            const created = item.createdAt ? new Date(item.createdAt).toLocaleString() : "Date unavailable";
            return `<div class="notification-item p-4 ${item.isRead ? "" : "bg-brand-50/60"}"><div class="flex items-start gap-3"><input type="checkbox" class="notification-checkbox mt-2 accent-brand-700" data-id="${esc(item.id)}" aria-label="Select notification: ${esc(item.title)}"><span class="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl ${categoryClass(item.category)}" aria-hidden="true">${categoryIcon(item.category)}</span><button class="open-button min-w-0 flex-1 text-left" data-id="${esc(item.id)}"><div class="flex justify-between gap-2"><div class="flex items-center gap-2"><p class="text-[12px] ${item.isRead ? "font-semibold" : "font-bold"} text-slate-950">${esc(item.title)}</p>${item.isRead ? "" : '<span class="h-2 w-2 rounded-full bg-brand-600" aria-label="Unread"></span>'}<span class="rounded-full px-2 py-0.5 text-[8px] font-bold ${priorityClass(item.priority)}">${esc(item.priority)}</span></div><span class="text-[9px] text-slate-400">${esc(created)}</span></div><p class="mt-1 line-clamp-2 text-[10px] leading-5 text-slate-500">${esc(item.message)}</p><div class="mt-2 flex flex-wrap gap-2 text-[9px] text-slate-400"><span class="rounded bg-slate-100 px-2 py-0.5 font-semibold text-slate-600">${esc(item.category)}</span>${organization}<span>${esc(item.referenceNumber)}</span></div></button><div class="flex flex-col gap-1"><button class="read-button rounded border px-2 py-1 text-[9px] font-bold" data-id="${esc(item.id)}" ${item.isRead ? "disabled" : ""}>${item.isRead ? "Read" : "Mark read"}</button><button class="delete-button rounded border border-red-100 px-2 py-1 text-[9px] font-bold text-red-500" data-id="${esc(item.id)}">Delete</button></div></div></div>`;
        }).join("");
        el("emptyState").classList.toggle("hidden", !!items.length);
        el("notificationList").classList.toggle("hidden", !items.length);
        el("paginationText").textContent = items.length ? `Showing ${items.length} notifications` : "No notifications match these filters.";
        el("selectAllNotifications").checked = false;
        document.querySelectorAll(".open-button").forEach(button => button.addEventListener("click", () => openDetails(button.dataset.id)));
        document.querySelectorAll(".read-button:not(:disabled)").forEach(button => button.addEventListener("click", () => markRead(button.dataset.id)));
        document.querySelectorAll(".delete-button").forEach(button => button.addEventListener("click", () => openDelete([button.dataset.id])));
        document.querySelectorAll(".notification-checkbox").forEach(checkbox => checkbox.addEventListener("change", updateBulk));
        updateBulk();
    }

    function render() {
        setCounts();
        renderSummary();
        renderList();
    }

    function safeRedirect(raw) {
        if (!raw) return null;
        try {
            const target = new URL(raw, window.location.origin);
            return target.origin === window.location.origin && (target.protocol === "http:" || target.protocol === "https:") ? target.href : null;
        } catch {
            return null;
        }
    }

    function openDetails(id) {
        const item = notifications.find(value => value.id === id);
        if (!item) return;
        currentId = id;
        el("modalCategory").textContent = item.category;
        el("modalTitle").textContent = item.title;
        el("modalTime").textContent = item.createdAt ? new Date(item.createdAt).toLocaleString() : "Date unavailable";
        el("modalPriority").textContent = item.priority;
        el("modalMessage").textContent = item.message;
        el("modalOrganization").textContent = item.organizationName || "Not provided";
        el("modalReference").textContent = item.referenceNumber;
        const link = safeRedirect(item.redirectUrl);
        el("modalActionLink").href = link || "#";
        el("modalActionLink").classList.toggle("hidden", !link);
        el("modalMarkReadButton").hidden = item.isRead;
        el("notificationDetailsModal").classList.add("open");
        document.body.style.overflow = "hidden";
    }

    function closeDetails() {
        el("notificationDetailsModal").classList.remove("open");
        currentId = null;
        document.body.style.overflow = "";
    }

    function openPreferences() {
        el("preferencesModal").classList.add("open");
        document.body.style.overflow = "hidden";
    }

    function closePreferences() {
        el("preferencesModal").classList.remove("open");
        document.body.style.overflow = "";
    }

    function openDelete(ids) {
        pendingDeleteIds = ids;
        el("deleteModal").classList.add("open");
        document.body.style.overflow = "hidden";
    }

    function closeDelete() {
        el("deleteModal").classList.remove("open");
        pendingDeleteIds = [];
        document.body.style.overflow = "";
    }

    function selected() {
        return [...document.querySelectorAll(".notification-checkbox:checked")].map(node => node.dataset.id);
    }

    function updateBulk() {
        const ids = selected();
        el("bulkActionBar").classList.toggle("hidden", !ids.length);
        el("bulkActionBar").classList.toggle("flex", !!ids.length);
        el("selectedCount").textContent = `${ids.length} selected`;
    }

    async function load() {
        status("Loading notifications from Circuforge…");
        try {
            responseData = await api.get("/government/notifications");
            notifications = responseData.notifications || [];
            renderFilters();
            render();
            status("");
        } catch (error) {
            status(`Notifications could not be loaded. ${error.message}`, "alert");
        }
    }

    async function markRead(id) {
        const item = notifications.find(value => value.id === id);
        if (!item || item.isRead) return;
        try {
            await api.request(`/government/notifications/${encodeURIComponent(id)}/read`, { method: "PUT" });
            await load();
            status("Notification marked as read.");
            toast("Notification marked as read.");
        } catch (error) {
            status(`Could not mark notification as read. ${error.message}`, "alert");
        }
    }

    async function markAllRead() {
        window.Circuforge.setBusy(el("markAllReadButton"), true, "Marking…");
        try {
            await api.request("/government/notifications/read-all", { method: "PUT" });
            await load();
            status("All notifications marked as read.");
            toast("All notifications marked as read.");
        } catch (error) {
            status(`Could not mark all notifications as read. ${error.message}`, "alert");
        } finally {
            window.Circuforge.setBusy(el("markAllReadButton"), false);
        }
    }

    async function markSelectedRead() {
        const ids = selected().filter(id => notifications.some(item => item.id === id && !item.isRead));
        if (!ids.length) return;
        window.Circuforge.setBusy(el("bulkReadButton"), true, "Marking…");
        try {
            await Promise.all(ids.map(id => api.request(`/government/notifications/${encodeURIComponent(id)}/read`, { method: "PUT" })));
            await load();
            status(`${ids.length} selected notifications marked as read.`);
            toast(`${ids.length} selected notifications marked as read.`);
        } catch (error) {
            await load();
            status(`Some selected notifications could not be marked as read. ${error.message}`, "alert");
        } finally {
            window.Circuforge.setBusy(el("bulkReadButton"), false);
        }
    }

    async function confirmDelete() {
        const ids = pendingDeleteIds.slice();
        if (!ids.length) return;
        window.Circuforge.setBusy(el("confirmDeleteButton"), true, "Deleting…");
        try {
            await Promise.all(ids.map(id => api.delete(`/government/notifications/${encodeURIComponent(id)}`)));
            closeDelete();
            closeDetails();
            await load();
            status(`${ids.length} notification${ids.length === 1 ? "" : "s"} deleted.`);
            toast(`${ids.length} notification${ids.length === 1 ? "" : "s"} deleted.`);
        } catch (error) {
            await load();
            closeDelete();
            status(`Some notifications could not be deleted. ${error.message}`, "alert");
        } finally {
            window.Circuforge.setBusy(el("confirmDeleteButton"), false);
        }
    }

    ["notificationSearch", "priorityFilter", "dateFilter"].forEach(id =>
        el(id).addEventListener(id === "notificationSearch" ? "input" : "change", renderList));
    el("headerSearch")?.addEventListener("input", event => { el("notificationSearch").value = event.target.value; renderList(); });
    el("resetFiltersButton").addEventListener("click", () => {
        el("notificationSearch").value = "";
        el("headerSearch").value = "";
        el("priorityFilter").value = "all";
        el("dateFilter").value = "all";
        activeCategory = "All";
        document.querySelectorAll(".notification-tab").forEach(tab => tab.classList.toggle("active", tab.dataset.category === "All"));
        renderList();
    });
    el("markAllReadButton").addEventListener("click", markAllRead);
    el("selectAllNotifications").addEventListener("change", event => {
        document.querySelectorAll(".notification-checkbox").forEach(node => { node.checked = event.target.checked; });
        updateBulk();
    });
    el("bulkReadButton").addEventListener("click", markSelectedRead);
    el("bulkDeleteButton").addEventListener("click", () => { const ids = selected(); if (ids.length) openDelete(ids); });
    el("confirmDeleteButton").addEventListener("click", confirmDelete);
    el("modalMarkReadButton").addEventListener("click", async () => {
        if (currentId) {
            const id = currentId;
            await markRead(id);
            closeDetails();
        }
    });
    el("modalDeleteButton").addEventListener("click", () => { if (currentId) openDelete([currentId]); });
    ["preferencesButton", "profilePreferencesButton", "channelEditButton"].forEach(id => el(id).addEventListener("click", openPreferences));
    const preferencesUnavailable = document.createElement("p");
    preferencesUnavailable.className = "mb-4 text-sm text-slate-600";
    preferencesUnavailable.setAttribute("role", "status");
    preferencesUnavailable.textContent = "Preferences are shown from Circuforge. Updating them is unavailable because this government API exposes no preference update operation.";
    el("preferencesForm").prepend(preferencesUnavailable);
    el("preferencesForm").querySelector('[type="submit"]').disabled = true;
    el("preferencesForm").querySelector('[type="submit"]').textContent = "Updates unavailable";
    el("preferencesForm").addEventListener("submit", event => event.preventDefault());
    el("closeDetailsButton").addEventListener("click", closeDetails);
    el("closePreferencesButton").addEventListener("click", closePreferences);
    el("cancelPreferencesButton").addEventListener("click", closePreferences);
    el("cancelDeleteButton").addEventListener("click", closeDelete);

    const sidebar = el("sidebar"), overlay = el("mobileOverlay"), profile = el("profileMenu");
    const openSidebar = () => { sidebar.classList.add("open"); overlay.classList.add("open"); };
    const closeSidebar = () => { sidebar.classList.remove("open"); overlay.classList.remove("open"); };
    el("openSidebarButton").addEventListener("click", openSidebar);
    el("closeSidebarButton").addEventListener("click", closeSidebar);
    overlay.addEventListener("click", closeSidebar);
    el("profileButton").addEventListener("click", event => { event.stopPropagation(); profile.classList.toggle("open"); });
    profile.addEventListener("click", event => event.stopPropagation());
    document.addEventListener("click", () => profile.classList.remove("open"));
    document.addEventListener("keydown", event => {
        if (event.key === "Escape") {
            closeDetails();
            closePreferences();
            closeDelete();
            profile.classList.remove("open");
        }
    });
    tabsContainer.textContent = "Loading notification categories from Circuforge…";
    el("priorityFilter").innerHTML = '<option value="all">Loading priorities…</option>';
    el("priorityFilter").disabled = true;
    ["headerUnreadCount", "sidebarUnreadCount"].forEach(id => el(id).classList.add("hidden"));
    loadProfile();
    load();
})();
