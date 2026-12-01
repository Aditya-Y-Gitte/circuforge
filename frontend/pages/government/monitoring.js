(function () {
    "use strict";

    const api = window.Circuforge.api;
    const el = id => document.getElementById(id);
    const esc = value => String(value ?? "").replaceAll("&", "&amp;").replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;").replaceAll('"', "&quot;").replaceAll("'", "&#039;");
    let responseData = null;
    let movements = [];
    let searchTimer = null;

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

    async function refreshNotificationPanel() {
        const panel = el("notificationPanel");
        panel.textContent = "Loading notifications from Circuforge…";
        document.querySelectorAll('a[href="notifications.html"] .rounded-full, #notificationButton span').forEach(badge => badge.classList.add("hidden"));
        try {
            const result = await api.get("/government/notifications", { notify: false });
            const items = result.notifications || [];
            const unread = result.metrics?.unreadNotifications ?? items.filter(item => !item.isRead).length;
            const sidebarBadge = document.querySelector('a[href="notifications.html"] .rounded-full');
            const headerBadge = el("notificationButton")?.querySelector("span");
            [sidebarBadge, headerBadge].filter(Boolean).forEach(badge => {
                badge.textContent = unread;
                badge.classList.toggle("hidden", unread === 0);
            });
            panel.innerHTML = `<div class="border-b p-3"><p class="text-[13px] font-bold">Government Notifications</p><p class="text-[10px] text-slate-500">${unread} unread notifications</p></div>` +
                (items.length ? items.slice(0, 3).map(item => `<div class="border-b p-3 text-[11px]"><p class="font-semibold">${esc(item.title)}</p><p class="mt-1 text-slate-500">${esc(item.message)}</p></div>`).join("") :
                    `<p class="p-3 text-[11px] text-slate-500">No notifications are available.</p>`) +
                `<a href="notifications.html" class="block border-t p-3 text-center text-[11px] font-bold text-brand-700">Open Notification Center</a>`;
        } catch {
            panel.innerHTML = `<p class="p-3 text-[11px] text-slate-600">Notification summary unavailable. <a href="notifications.html" class="font-bold text-brand-700">Open Notification Center</a></p>`;
        }
    }

    function number(value) {
        return Number(value || 0).toLocaleString();
    }

    function setOptions(select, values, label) {
        const current = select.value;
        if (current !== "all" && current && !values.includes(current)) values.unshift(current);
        select.innerHTML = `<option value="all">All ${label}</option>` + values.map(value =>
            `<option value="${esc(value)}">${esc(value)}</option>`).join("");
        select.value = current;
    }

    function queryString() {
        const params = new URLSearchParams();
        const values = {
            SearchText: el("movementSearch").value.trim(),
            WasteType: el("wasteTypeFilter").value,
            Sector: el("sectorFilter").value,
            SourceState: el("stateFilter").value,
            Status: el("statusFilter").value
        };
        Object.entries(values).forEach(([key, value]) => {
            if (value && value !== "all") params.set(key, value);
        });
        const query = params.toString();
        return query ? `?${query}` : "";
    }

    function render(data) {
        responseData = data;
        movements = data.wasteMovements || [];
        const metrics = data.metrics || {};
        const cards = [
            ["Waste Generated", metrics.totalWasteGenerated],
            ["Waste Exchanged", metrics.totalWasteExchanged],
            ["Waste Recovered", metrics.totalWasteRecovered],
            ["Active Movements", metrics.activeMovements]
        ];
        el("kpiGrid").innerHTML = cards.map((item, index) =>
            `<article class="card card-hover kpi-card"><div class="kpi-icon ${["bg-slate-100 text-slate-700", "bg-brand-100 text-brand-700", "bg-eco-100 text-eco-700", "bg-amber-100 text-amber-700"][index]}">${["♻", "⇄", "✓", "◷"][index]}</div><p class="kpi-label">${esc(item[0])}</p><p class="kpi-value">${esc(number(item[1]))}</p></article>`).join("");

        const routes = data.topRoutes || [];
        el("routeList").innerHTML = routes.length ? routes.map(item =>
            `<div class="rounded-xl border p-3"><div class="flex justify-between gap-3"><div><p class="text-[12px] font-semibold">${esc(item.materialName)}</p><p class="text-[10px] text-slate-500">${esc(item.sourceState)} → ${esc(item.destinationState)}</p></div><strong class="text-[11px] text-brand-700">${esc(number(item.quantity))}</strong></div><div class="mt-2 h-1.5 rounded-full bg-slate-100"><div class="h-full rounded-full bg-brand-600" style="width:${Math.max(0, Math.min(100, Number(item.progressPercentage) || 0))}%"></div></div></div>`).join("") :
            `<p class="text-sm text-slate-500">No monitored routes are available.</p>`;
        const sectors = data.sectorAnalytics || [];
        const max = Math.max(0, ...sectors.map(item => Number(item.quantityGenerated) || 0));
        el("sectorChart").innerHTML = sectors.length ? sectors.map(item =>
            `<div class="flex h-full flex-1 items-end" title="${esc(item.sectorName)}: ${esc(number(item.quantityGenerated))}"><div class="w-full rounded-t bg-brand-600" style="height:${max ? Number(item.quantityGenerated) / max * 100 : 0}%"></div></div>`).join("") :
            `<p class="self-center p-4 text-sm text-slate-500">No waste-generation data is available.</p>`;
        el("sectorLabels").style.gridTemplateColumns = `repeat(${Math.max(sectors.length, 1)},minmax(0,1fr))`;
        el("sectorLabels").innerHTML = sectors.map(item => `<span>${esc(item.sectorName)}</span>`).join("");
        const distribution = data.wasteDistribution || [];
        el("distributionBars").innerHTML = distribution.length ? distribution.map(item =>
            `<div><div class="mb-2 flex justify-between text-[11px]"><span>${esc(item.wasteType)}</span><strong>${esc(item.percentage)}%</strong></div><div class="bar-track"><div class="bar-fill bg-brand-600" style="width:${Math.max(0, Math.min(100, Number(item.percentage) || 0))}%"></div></div></div>`).join("") :
            `<p class="text-sm text-slate-500">No waste distribution data is available.</p>`;
        setOptions(el("wasteTypeFilter"), [...new Set(distribution.map(item => item.wasteType).filter(Boolean))].sort(), "Waste types");
        setOptions(el("sectorFilter"), [...new Set(sectors.map(item => item.sectorName).filter(Boolean))].sort(), "Sectors");
        setOptions(el("stateFilter"), [...new Set(movements.map(item => item.sourceState).filter(Boolean))].sort(), "Source states");
        renderMovements();
    }

    function renderMovements() {
        el("movementTableBody").innerHTML = movements.length ? movements.map(item => {
            const date = item.movementDate ? new Date(item.movementDate).toLocaleDateString() : "Unavailable";
            return `<tr><td><span class="rounded bg-slate-100 px-2 py-1 font-mono text-[9px] font-bold">${esc(item.transactionNumber)}</span></td><td><p class="font-semibold">${esc(item.materialName)}</p><p class="text-[9px] text-slate-400">${esc(item.sectorName)}</p></td><td><p>${esc(item.sourceIndustry)}</p><p class="text-[9px] text-slate-400">${esc(item.sourceState)}</p></td><td><p>${esc(item.destinationIndustry)}</p><p class="text-[9px] text-slate-400">${esc(item.destinationState)}</p></td><td class="font-bold">${esc(number(item.quantity))}</td><td>${esc(number(item.distanceKm))} km</td><td>${esc(date)}</td><td>${esc(item.status)}</td><td class="text-right"><button class="view-button rounded-lg border border-brand-200 px-3 py-1.5 text-[10px] font-bold text-brand-700" data-id="${esc(item.id)}">View Details</button></td></tr>`;
        }).join("") : "";
        const count = movements.length;
        el("recordCount").textContent = `${count} movement${count === 1 ? "" : "s"}`;
        el("paginationText").textContent = count ? `Showing ${count} movements` : "Showing 0 movements";
        el("tableContainer").classList.toggle("hidden", !count);
        el("emptyState").classList.toggle("hidden", !!count);
        document.querySelectorAll(".view-button").forEach(button => button.addEventListener("click", () => openMovement(button.dataset.id)));
    }

    async function load() {
        status("Loading waste monitoring data from Circuforge…");
        try {
            const result = await api.get(`/government/waste-monitoring${queryString()}`);
            render(result);
            status("");
        } catch (error) {
            status(`Waste monitoring data could not be loaded. ${error.message}`, "alert");
        }
    }

    async function openMovement(id) {
        status("Loading movement details…");
        try {
            const item = await api.get(`/government/waste-monitoring/${encodeURIComponent(id)}`);
            const values = {
                Transaction: item.transactionNumber,
                Material: item.materialName,
                Source: item.sourceIndustry,
                SourceState: item.sourceState,
                Destination: item.destinationIndustry,
                DestinationState: item.destinationState,
                Quantity: number(item.quantity),
                Distance: `${number(item.distanceKm)} km`,
                Date: item.movementDate ? new Date(item.movementDate).toLocaleString() : "Unavailable",
                Status: item.status,
                Transporter: item.transporterName || "Not provided",
                Vehicle: item.vehicleNumber || "Not provided"
            };
            Object.entries(values).forEach(([key, value]) => { el(`modal${key}`).textContent = value; });
            el("movementModal").classList.add("open");
            document.body.style.overflow = "hidden";
            status("");
        } catch (error) {
            status(`Movement details could not be loaded. ${error.message}`, "alert");
        }
    }

    function closeModal() {
        el("movementModal").classList.remove("open");
        document.body.style.overflow = "";
    }

    function scheduleLoad() {
        clearTimeout(searchTimer);
        searchTimer = setTimeout(load, 250);
    }

    function exportCsv() {
        if (!responseData) {
            status("Waste movement data is not available to export.", "alert");
            return;
        }
        const header = ["Transaction", "Material", "Sector", "Source industry", "Source state", "Destination industry", "Destination state", "Quantity", "Distance km", "Movement date", "Status"];
        const rows = movements.map(item => [item.transactionNumber, item.materialName, item.sectorName, item.sourceIndustry, item.sourceState, item.destinationIndustry, item.destinationState, item.quantity, item.distanceKm, item.movementDate, item.status]);
        const content = [header, ...rows].map(row => row.map(value => `"${String(value ?? "").replaceAll('"', '""')}"`).join(",")).join("\r\n");
        const link = document.createElement("a");
        const url = URL.createObjectURL(new Blob([content], { type: "text/csv;charset=utf-8" }));
        link.href = url;
        link.download = "government-waste-monitoring.csv";
        link.click();
        URL.revokeObjectURL(url);
        toast("Circuforge waste movement data exported.");
    }

    ["movementSearch", "wasteTypeFilter", "sectorFilter", "stateFilter", "statusFilter"].forEach(id =>
        el(id).addEventListener(id === "movementSearch" ? "input" : "change", scheduleLoad));
    el("headerSearch")?.addEventListener("input", event => { el("movementSearch").value = event.target.value; scheduleLoad(); });
    el("resetFiltersButton").addEventListener("click", () => {
        el("movementSearch").value = "";
        el("headerSearch").value = "";
        ["wasteTypeFilter", "sectorFilter", "stateFilter", "statusFilter"].forEach(id => { el(id).value = "all"; });
        load();
    });
    el("closeModalButton").addEventListener("click", closeModal);
    el("modalCloseButton").addEventListener("click", closeModal);
    el("movementModal").addEventListener("click", event => { if (event.target === el("movementModal")) closeModal(); });
    el("exportButton").addEventListener("click", exportCsv);
    document.addEventListener("keydown", event => { if (event.key === "Escape") closeModal(); });
    el("paginationText").parentElement.querySelector("div")?.remove();
    const jurisdiction = el("jurisdictionSelector");
    if (jurisdiction) {
        jurisdiction.disabled = true;
        jurisdiction.innerHTML = "<option>Jurisdiction filter unavailable</option>";
        jurisdiction.title = "The waste monitoring API supports source-state filtering only.";
    }
    const periodFilter = document.querySelector("main > section select");
    if (periodFilter) {
        periodFilter.disabled = true;
        periodFilter.innerHTML = "<option>Time period filtering unavailable</option>";
        periodFilter.title = "The waste monitoring API does not expose a date-range filter.";
    }
    const sidebar = el("sidebar"), overlay = el("mobileOverlay"), notification = el("notificationPanel"), profile = el("profileMenu");
    const openSidebar = () => { sidebar.classList.add("open"); overlay.classList.add("open"); };
    const closeSidebar = () => { sidebar.classList.remove("open"); overlay.classList.remove("open"); };
    el("openSidebarButton")?.addEventListener("click", openSidebar);
    el("closeSidebarButton")?.addEventListener("click", closeSidebar);
    overlay?.addEventListener("click", closeSidebar);
    el("notificationButton")?.addEventListener("click", event => { event.stopPropagation(); notification.classList.toggle("open"); profile.classList.remove("open"); });
    el("profileButton")?.addEventListener("click", event => { event.stopPropagation(); profile.classList.toggle("open"); notification.classList.remove("open"); });
    notification?.addEventListener("click", event => event.stopPropagation());
    profile?.addEventListener("click", event => event.stopPropagation());
    document.addEventListener("click", () => { notification?.classList.remove("open"); profile?.classList.remove("open"); });

    el("statusFilter").innerHTML = '<option value="all">All Statuses</option><option value="Planned">Planned</option><option value="Ready">Ready</option><option value="Dispatched">Dispatched</option><option value="InTransit">In Transit</option><option value="Delivered">Delivered</option><option value="Delayed">Delayed</option><option value="Cancelled">Cancelled</option>';
    const map = document.querySelector("main svg")?.parentElement;
    if (map) map.replaceChildren(Object.assign(document.createElement("p"), {
        className: "p-6 text-sm text-slate-600",
        textContent: "Geographic route coordinates are unavailable from the waste monitoring API. Use the route summaries and movement records below."
    }));
    refreshNotificationPanel();
    loadProfile();
    load();
})();
