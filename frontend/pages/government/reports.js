(function () {
    "use strict";

    const api = window.Circuforge.api;
    const el = id => document.getElementById(id);
    const esc = value => String(value ?? "").replaceAll("&", "&amp;").replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;").replaceAll('"', "&quot;").replaceAll("'", "&#039;");
    let responseData = null;
    let activeReport = null;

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

    function replaceWithTextInput(id, placeholder) {
        const current = el(id);
        const input = document.createElement("input");
        input.id = id;
        input.type = "text";
        input.className = current.className;
        input.placeholder = placeholder;
        input.setAttribute("aria-label", current.closest("div").querySelector("label")?.textContent.trim() || placeholder);
        current.replaceWith(input);
    }

    function downloadCsv(text, filename) {
        const link = document.createElement("a");
        const url = URL.createObjectURL(new Blob([text], { type: "text/csv;charset=utf-8" }));
        link.href = url;
        link.download = filename;
        link.click();
        URL.revokeObjectURL(url);
    }

    function render(data) {
        responseData = data;
        const metrics = data.metrics || {};
        const values = [
            ["Available Reports", metrics.availableReports],
            ["Generated This Month", metrics.generatedThisMonth],
            ["Scheduled Reports", metrics.scheduledReports],
            ["Report Downloads", metrics.reportDownloads]
        ];
        el("kpiGrid").innerHTML = values.map((item, index) =>
            `<article class="card kpi-card"><div class="kpi-icon ${["bg-brand-100 text-brand-700", "bg-eco-100 text-eco-700", "bg-violet-100 text-violet-700", "bg-amber-100 text-amber-700"][index]}">${["▤", "✓", "◷", "↓"][index]}</div><p class="kpi-label">${esc(item[0])}</p><p class="kpi-value">${esc(item[1])}</p></article>`).join("");

        const reports = data.availableReports || [];
        el("reportCardContainer").innerHTML = reports.length ? reports.map(report =>
            `<article class="card report-card p-4" data-title="${esc(report.reportName.toLowerCase())}"><div class="flex justify-between"><div class="flex h-10 w-10 items-center justify-center rounded-xl bg-brand-100 text-lg text-brand-700">▤</div><span class="rounded-full bg-brand-50 px-3 py-1 text-[9px] font-bold text-brand-700">${esc(report.category)}</span></div><h3 class="mt-4 text-[14px] font-bold text-slate-950">${esc(report.reportName)}</h3><p class="mt-2 min-h-[48px] text-[11px] leading-5 text-slate-500">${esc(report.description)}</p><div class="mt-4 flex gap-2"><button class="preview-report compact-button flex-1 border border-brand-200 text-brand-700" data-id="${esc(report.id)}">Preview</button><button class="download-report compact-button flex-1 bg-brand-700 text-white" data-id="${esc(report.id)}">Generate CSV</button></div></article>`).join("") :
            `<p class="card p-4 text-sm text-slate-500">No standard report definitions are available.</p>`;
        const recent = data.recentReports || [];
        el("recentCount").textContent = `${recent.length} recent reports`;
        el("recentTableBody").innerHTML = recent.length ? recent.map(report =>
            `<tr><td><p class="font-semibold">${esc(report.reportName)}</p><p class="text-[9px] text-slate-400">${esc(report.reportNumber)}</p></td><td>${esc(report.reportingPeriod)}</td><td>${esc(report.jurisdiction)}</td><td>${esc(report.generatedBy)}</td><td>${report.generatedOn ? esc(new Date(report.generatedOn).toLocaleDateString()) : "Unavailable"}</td><td>${esc(report.format)}</td><td class="text-right"><button class="recent-download compact-button border border-slate-200 text-slate-500" type="button" disabled aria-describedby="recentDownloadUnavailable">Download unavailable</button></td></tr>`).join("") :
            `<tr><td colspan="7" class="p-4 text-center text-slate-500">No reports have been generated yet.</td></tr>`;
        el("reportEmptyState").classList.add("hidden");
        document.querySelectorAll(".preview-report").forEach(button => button.addEventListener("click", () => {
            const report = reports.find(item => item.id === button.dataset.id);
            if (report) openPreview(report);
        }));
        document.querySelectorAll(".download-report").forEach(button => button.addEventListener("click", () => {
            const report = reports.find(item => item.id === button.dataset.id);
            if (report) generate(report.reportName, report.reportName, button);
        }));

        const customType = el("customReportType");
        const previousType = customType.value;
        customType.innerHTML = '<option value="">Select report type</option>' + reports.map(report =>
            `<option value="${esc(report.reportName)}">${esc(report.reportName)}</option>`).join("");
        if (reports.some(report => report.reportName === previousType)) customType.value = previousType;
        el("openCustomReportButton").disabled = !reports.length;

        const previewMetrics = data.previewMetrics || [];
        const previewData = data.previewData || [];
        el("previewKpis").innerHTML = previewMetrics.length ? previewMetrics.map(item =>
            `<div class="rounded-xl bg-slate-50 p-3"><p class="text-[9px] text-slate-500">${esc(item.metricName)}</p><p class="text-[16px] font-bold">${esc(item.metricValue)}</p></div>`).join("") :
            `<p class="col-span-full text-sm text-slate-600">Preview metrics are unavailable from the reports API.</p>`;
        el("previewTableBody").innerHTML = previewData.length ? previewData.map(item =>
            `<tr><td>${esc(item.metric)}</td><td>${esc(item.currentValue)}</td><td>${esc(item.previousValue)}</td><td>${esc(item.change)}</td></tr>`).join("") :
            `<tr><td colspan="4" class="p-4 text-center text-slate-500">Preview data is unavailable from the reports API.</td></tr>`;
        el("previewPrintButton").disabled = true;
        el("previewPrintButton").title = "Print and PDF exports are not supported by the government reports API.";
        el("printPageButton").disabled = true;
        el("printPageButton").title = "Print and PDF exports are not supported by the government reports API.";
    }

    function reportParams() {
        return {
            reportingPeriod: el("reportPeriod").value.trim(),
            state: el("reportState").value === "All States" ? "" : el("reportState").value,
            sector: el("reportSector").value === "All Sectors" ? "" : el("reportSector").value,
            exportFormat: "CSV"
        };
    }

    async function generate(reportType, reportName, button) {
        const params = reportParams();
        window.Circuforge.setBusy(button, true, "Generating…");
        status(`Generating ${reportName} from Circuforge…`);
        try {
            const csv = await api.post("/government/reports/generate", { reportType, ...params });
            downloadCsv(csv, `${reportName.toLowerCase().replace(/[^a-z0-9]+/g, "-")}.csv`);
            toast(`${reportName} generated and downloaded.`);
            status(`${reportName} generated and downloaded.`);
            await load(false);
        } catch (error) {
            status(`Could not generate ${reportName}. ${error.message}`, "alert");
        } finally {
            window.Circuforge.setBusy(button, false);
        }
    }

    async function generateCustom(event) {
        event.preventDefault();
        const form = event.currentTarget;
        const errorNode = el("customReportError");
        errorNode.classList.add("hidden");
        if (!form.checkValidity()) {
            form.reportValidity();
            return;
        }
        const startDate = el("customStartDate").value;
        const endDate = el("customEndDate").value;
        if (new Date(startDate) > new Date(endDate)) {
            errorNode.textContent = "Start date must not be later than end date.";
            errorNode.classList.remove("hidden");
            errorNode.setAttribute("role", "alert");
            return;
        }
        const submit = form.querySelector('[type="submit"]');
        const request = {
            reportName: el("customReportName").value.trim(),
            reportType: el("customReportType").value,
            startDate,
            endDate,
            state: el("customState").value === "All States" ? "" : el("customState").value,
            sector: el("customSector").value === "All Sectors" ? "" : el("customSector").value,
            exportFormat: "CSV"
        };
        window.Circuforge.setBusy(submit, true, "Generating…");
        status(`Generating ${request.reportName} from Circuforge…`);
        try {
            const csv = await api.post("/government/reports/generate-custom", request);
            downloadCsv(csv, `${request.reportName.toLowerCase().replace(/[^a-z0-9]+/g, "-")}.csv`);
            closeCustom();
            form.reset();
            toast(`${request.reportName} generated and downloaded.`);
            status(`${request.reportName} generated and downloaded.`);
            await load(false);
        } catch (error) {
            errorNode.textContent = `Could not generate report. ${error.message}`;
            errorNode.classList.remove("hidden");
            errorNode.setAttribute("role", "alert");
            status(`Could not generate report. ${error.message}`, "alert");
        } finally {
            window.Circuforge.setBusy(submit, false);
        }
    }

    function openPreview(report) {
        activeReport = report;
        el("previewReportTitle").textContent = report.reportName;
        el("previewModal").classList.add("open");
        document.body.style.overflow = "hidden";
    }

    function closePreview() {
        el("previewModal").classList.remove("open");
        document.body.style.overflow = "";
    }

    function openCustom() {
        el("customReportModal").classList.add("open");
        document.body.style.overflow = "hidden";
    }

    function closeCustom() {
        el("customReportModal").classList.remove("open");
        document.body.style.overflow = "";
    }

    async function load(showLoading) {
        if (showLoading !== false) status("Loading reports from Circuforge…");
        try {
            render(await api.get("/government/reports"));
            if (showLoading !== false) status("");
        } catch (error) {
            status(`Reports could not be loaded. ${error.message}`, "alert");
        }
    }

    el("customReportForm").addEventListener("submit", generateCustom);
    el("openCustomReportButton").addEventListener("click", openCustom);
    el("closeCustomReportButton").addEventListener("click", closeCustom);
    el("cancelCustomReportButton").addEventListener("click", closeCustom);
    el("closePreviewButton").addEventListener("click", closePreview);
    el("previewDownloadButton").addEventListener("click", () => {
        if (activeReport) generate(activeReport.reportName, activeReport.reportName, el("previewDownloadButton"));
    });
    el("previewPrintButton").addEventListener("click", () => status("Print and PDF exports are unavailable.", "alert"));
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
    el("printPageButton").addEventListener("click", () => status("Print and PDF exports are unavailable.", "alert"));
    el("resetReportFiltersButton").addEventListener("click", () => {
        el("reportPeriod").value = "";
        el("reportState").value = "";
        el("reportSector").value = "";
        toast("Report parameters were reset.");
    });
    el("headerSearch").addEventListener("input", event => {
        const query = event.target.value.trim().toLowerCase();
        const cards = [...document.querySelectorAll(".report-card")];
        let visible = 0;
        cards.forEach(card => {
            const show = card.dataset.title.includes(query);
            card.classList.toggle("hidden", !show);
            if (show) visible++;
        });
        el("reportEmptyState").classList.toggle("hidden", visible !== 0);
        el("reportEmptyState").querySelector("h3").textContent = visible ? "No reports found" : "No reports match your search";
    });
    ["reportFormat", "customReportFormat"].forEach(id => {
        const select = el(id);
        select.innerHTML = '<option value="CSV">CSV</option>';
        select.disabled = true;
        select.setAttribute("aria-label", "Export format: CSV only");
    });
    ["reportPeriod", "reportState", "reportSector", "customState", "customSector"].forEach(id => {
        replaceWithTextInput(id, "Optional; leave blank for all");
    });
    el("previewPrintButton").disabled = true;
    el("previewPrintButton").textContent = "Print unavailable";
    el("printPageButton").textContent = "Print unavailable";
    el("previewDownloadButton").setAttribute("aria-label", "Generate and download this report as CSV");
    document.querySelector("#recentTableBody")?.closest("table")?.parentElement?.insertAdjacentHTML("afterend", '<p id="recentDownloadUnavailable" class="p-2 text-xs text-slate-600">Previously generated files cannot be downloaded by the available reports API.</p>');
    const jurisdiction = el("jurisdictionSelector");
    if (jurisdiction) {
        jurisdiction.disabled = true;
        jurisdiction.innerHTML = "<option>Jurisdiction filter unavailable</option>";
        jurisdiction.title = "Use the report state field to set a report jurisdiction.";
    }
    document.addEventListener("keydown", event => {
        if (event.key === "Escape") {
            closeCustom();
            closePreview();
        }
    });
    refreshNotificationPanel();
    loadProfile();
    load();
})();
