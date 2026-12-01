(function () {
    "use strict";

    const api = window.Circuforge.api;
    const el = id => document.getElementById(id);
    const esc = value => String(value ?? "").replaceAll("&", "&amp;").replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;").replaceAll('"', "&quot;").replaceAll("'", "&#039;");
    let data = null;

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

    function number(value, suffix) {
        return `${Number(value || 0).toLocaleString()}${suffix || ""}`;
    }

    function downloadCsv(rows, filename) {
        const content = rows.map(row => row.map(value => `"${String(value ?? "").replaceAll('"', '""')}"`).join(",")).join("\r\n");
        const link = document.createElement("a");
        const url = URL.createObjectURL(new Blob([content], { type: "text/csv;charset=utf-8" }));
        link.href = url;
        link.download = filename;
        link.click();
        URL.revokeObjectURL(url);
    }

    function render(data) {
        const metrics = data.metrics || {};
        const primary = [
            ["Registered Industries", metrics.registeredIndustries, "industry-registery.html"],
            ["Registered Plants", metrics.registeredPlants, "industry-registery.html"],
            ["Waste Exchange Volume", metrics.wasteExchangeVolume, "monitoring.html"],
            ["Overall Compliance", `${metrics.compliancePercentage ?? 0}%`, "analytics.html"]
        ];
        el("primaryKpiGrid").innerHTML = primary.map((item, index) =>
            `<article class="dashboard-card primary-kpi-card" data-searchable="${esc(item[0].toLowerCase())}"><p class="kpi-label">${esc(item[0])}</p><div class="kpi-footer"><p class="kpi-value">${esc(index === 2 ? number(item[1]) : item[1])}</p><a href="${item[2]}" class="kpi-link">View details →</a></div></article>`).join("");
        const secondary = [
            ["Circularity Score", `${metrics.circularityScore ?? 0}%`],
            ["Waste Recovered", number(metrics.wasteRecovered)],
            ["CO₂ Reduction", number(metrics.carbonReduction)],
            ["Completed Transactions", metrics.completedTransactions]
        ];
        el("secondaryKpiGrid").innerHTML = secondary.map(item =>
            `<article class="dashboard-card secondary-kpi-card"><p class="secondary-kpi-label">${esc(item[0])}</p><p class="secondary-kpi-value">${esc(item[1])}</p></article>`).join("");

        const states = data.stateCircularity || [];
        el("stateChart").innerHTML = states.length ? states.map((state, index) =>
            `<div class="group relative flex h-full flex-1 items-end" title="${esc(state.stateName)}: ${esc(state.circularityScore)}%"><div class="w-full rounded-t-md ${["bg-brand-700", "bg-brand-600", "bg-brand-500", "bg-brand-400"][index % 4]}" style="height:${Math.max(0, Math.min(100, Number(state.circularityScore) || 0))}%"></div></div>`).join("") :
            `<p class="self-center p-4 text-sm text-slate-500">No state circularity data is available.</p>`;
        el("stateChartLabels").style.gridTemplateColumns = `repeat(${Math.max(states.length, 1)},minmax(0,1fr))`;
        el("stateChartLabels").innerHTML = states.map(state => `<span title="${esc(state.stateName)}">${esc(state.stateCode)}</span>`).join("");

        const flows = data.materialFlows || [];
        el("materialFlowsContainer").innerHTML = flows.length ? flows.map(flow =>
            `<div class="rounded-xl border border-slate-200 bg-slate-50/50 p-3"><div class="flex justify-between gap-3"><div><p class="text-[12px] font-semibold text-slate-900">${esc(flow.materialName)}</p><p class="mt-0.5 text-[10px] text-slate-500">${esc(flow.sourceState)} → ${esc(flow.destinationState)}</p></div><span class="text-[11px] font-bold text-brand-700">${esc(number(flow.quantity))}</span></div><div class="mt-2 h-1.5 rounded-full bg-slate-100"><div class="h-full rounded-full bg-brand-600" style="width:${Math.max(0, Math.min(100, Number(flow.progressPercentage) || 0))}%"></div></div></div>`).join("") :
            `<p class="p-4 text-sm text-slate-500">No material flows are available.</p>`;
        el("registryTableBody").innerHTML = `<tr><td colspan="4" class="p-4 text-center text-slate-500">Industry records are unavailable from the dashboard API. Use the full registry for live records.</td></tr>`;
        const alerts = data.complianceAlerts || [];
        el("complianceAlertsContainer").innerHTML = alerts.length ? alerts.map(item =>
            `<div class="activity-row"><div class="activity-icon bg-amber-100 text-amber-700">!</div><div class="min-w-0 flex-1"><p class="text-[12px] font-semibold">${esc(item.title)}</p><p class="text-[10px] text-slate-500">${esc(item.industryName)} · ${esc(item.state)}</p><p class="text-[9px] text-slate-400">${esc(item.detail)}</p></div><span class="rounded-full bg-amber-100 px-2 py-0.5 text-[8px] font-bold">${esc(item.priority)}</span></div>`).join("") :
            `<p class="p-4 text-sm text-slate-500">No compliance alerts are available.</p>`;
        const activities = data.recentActivities || [];
        el("recentActivityContainer").innerHTML = activities.length ? activities.map(item =>
            `<div class="activity-row"><div class="activity-icon bg-brand-100 text-brand-700">•</div><div><p class="text-[12px] font-semibold">${esc(item.title)}</p><p class="text-[10px] text-slate-500">${esc(item.description)}</p><p class="text-[9px] text-slate-400">${esc(new Date(item.activityDate).toLocaleString())}</p></div></div>`).join("") :
            `<p class="p-4 text-sm text-slate-500">No recent government activity is available.</p>`;
    }

    async function load() {
        status("Loading government dashboard from Circuforge…");
        try {
            data = await api.get("/government/dashboard");
            render(data);
            status("");
        } catch (error) {
            status(`Government dashboard could not be loaded. ${error.message}`, "alert");
        }
    }

    async function generateReport(reportType, button) {
        window.Circuforge.setBusy(button, true, "Generating…");
        status(`Generating ${reportType} from Circuforge…`);
        try {
            const csv = await api.post("/government/reports/generate", {
                reportType,
                reportingPeriod: "",
                state: "",
                sector: "",
                exportFormat: "CSV"
            });
            const link = document.createElement("a");
            const url = URL.createObjectURL(new Blob([csv], { type: "text/csv;charset=utf-8" }));
            link.href = url;
            link.download = `${reportType.toLowerCase().replace(/[^a-z0-9]+/g, "-")}.csv`;
            link.click();
            URL.revokeObjectURL(url);
            status(`${reportType} downloaded successfully.`);
            toast(`${reportType} downloaded successfully.`);
        } catch (error) {
            status(`Could not generate ${reportType}. ${error.message}`, "alert");
        } finally {
            window.Circuforge.setBusy(button, false);
        }
    }

    async function loadStandardReports() {
        const container = el("quickReportsContainer");
        try {
            const result = await api.get("/government/reports");
            const reports = result.availableReports || [];
            container.innerHTML = reports.length ? reports.map((report, index) =>
                `<button class="report-button rounded-xl border border-slate-200 p-3 text-left hover:border-brand-300 hover:bg-brand-50" data-report="${esc(report.reportName)}"><span class="text-lg text-brand-700">${["▤", "▥", "✓"][index % 3]}</span><p class="mt-2 text-[12px] font-semibold text-slate-900">${esc(report.reportName)}</p><p class="mt-1 text-[10px] text-slate-500">${esc(report.description)}</p></button>`).join("") :
                `<p class="text-sm text-slate-500">No standard report definitions are available.</p>`;
            container.querySelectorAll(".report-button").forEach(button =>
                button.addEventListener("click", () => generateReport(button.dataset.report, button)));
        } catch (error) {
            container.setAttribute("role", "alert");
            container.setAttribute("aria-live", "assertive");
            container.textContent = `Standard reports are unavailable. ${error.message}`;
        }
    }

    function setupLayout() {
        const sidebar = el("sidebar"), overlay = el("mobileOverlay"), notification = el("notificationPanel"), profile = el("profileMenu");
        const open = () => { sidebar.classList.add("open"); overlay.classList.add("open"); };
        const close = () => { sidebar.classList.remove("open"); overlay.classList.remove("open"); };
        el("openSidebarButton")?.addEventListener("click", open);
        el("closeSidebarButton")?.addEventListener("click", close);
        overlay?.addEventListener("click", close);
        el("notificationButton")?.addEventListener("click", event => { event.stopPropagation(); notification.classList.toggle("open"); profile.classList.remove("open"); });
        el("profileButton")?.addEventListener("click", event => { event.stopPropagation(); profile.classList.toggle("open"); notification.classList.remove("open"); });
        notification?.addEventListener("click", event => event.stopPropagation());
        profile?.addEventListener("click", event => event.stopPropagation());
        document.addEventListener("click", () => { notification?.classList.remove("open"); profile?.classList.remove("open"); });
        el("dashboardSearch")?.addEventListener("input", event => {
            const query = event.target.value.trim().toLowerCase();
            document.querySelectorAll("[data-searchable]").forEach(node => node.classList.toggle("hidden", query.length > 0 && !node.dataset.searchable.includes(query)));
        });
    }

    el("exportButton")?.addEventListener("click", () => {
        if (!data) return;
        const metrics = data.metrics || {};
        downloadCsv([["Metric", "Value"], ...Object.entries(metrics)], "government-dashboard-summary.csv");
        toast("Dashboard values from Circuforge were exported.");
    });
    setupLayout();
    refreshNotificationPanel();
    loadProfile();
    loadStandardReports();
    const jurisdiction = el("jurisdictionSelector");
    if (jurisdiction) {
        jurisdiction.disabled = true;
        jurisdiction.innerHTML = "<option>Jurisdiction filter unavailable</option>";
        jurisdiction.title = "The dashboard API does not expose a jurisdiction filter.";
    }
    const periodFilter = el("periodFilter");
    if (periodFilter) {
        periodFilter.disabled = true;
        periodFilter.innerHTML = "<option>Time period filtering unavailable</option>";
        periodFilter.title = "The dashboard API returns a current snapshot without period filters.";
    }
    const trendHeading = [...document.querySelectorAll("h2")].find(node => node.textContent.includes("Waste Exchange Volume Trend"));
    const mapHeading = [...document.querySelectorAll("h2")].find(node => node.textContent.includes("Waste Flow Monitoring"));
    const trendPeriod = trendHeading?.closest(".panel-header")?.querySelector("select");
    if (trendPeriod) {
        trendPeriod.disabled = true;
        trendPeriod.innerHTML = "<option>Historical trend unavailable</option>";
    }
    const trendDescription = trendHeading?.parentElement.querySelector(".panel-description");
    if (trendDescription) trendDescription.textContent = "The dashboard API does not provide historical trend data.";
    const mapDescription = mapHeading?.parentElement.querySelector(".panel-description");
    if (mapDescription) mapDescription.textContent = "The dashboard API provides route summaries but no geographic coordinates.";

    trendHeading?.closest("article")?.querySelector(".panel-body")?.replaceChildren(Object.assign(document.createElement("p"), {
        className: "p-5 text-sm text-slate-500",
        textContent: "Historical trend data is unavailable from the government dashboard API."
    }));
    const mapSection = mapHeading?.closest("section");
    const map = mapSection?.querySelector("svg")?.parentElement;
    if (map) {
        map.replaceChildren(Object.assign(document.createElement("p"), {
            className: "p-6 text-sm text-slate-600",
            textContent: "Geographic map coordinates are not provided by the dashboard API."
        }));
    }
    const registryHeading = [...document.querySelectorAll("h2")].find(node => node.textContent.includes("Industry Registry Summary"));
    if (registryHeading) {
        registryHeading.textContent = "Industry Registry";
        const description = registryHeading.parentElement.querySelector(".panel-description");
        if (description) description.textContent = "The dashboard API does not include live registry rows.";
    }
    load();
})();
