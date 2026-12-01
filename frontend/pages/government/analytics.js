(function () {
    "use strict";

    const api = window.Circuforge.api;
    const el = id => document.getElementById(id);
    const esc = value => String(value ?? "").replaceAll("&", "&amp;").replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;").replaceAll('"', "&quot;").replaceAll("'", "&#039;");
    let data = null;
    let selectedIndustry = null;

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

    function putOptions(select, values, label) {
        const current = select.value;
        select.innerHTML = `<option value="all">All ${label}</option>` + values.map(value =>
            `<option value="${esc(value)}">${esc(value)}</option>`).join("");
        select.value = values.includes(current) ? current : "all";
    }

    function render(data) {
        const metrics = data.metrics || {};
        const cards = [
            ["Overall Compliance", `${metrics.overallCompliancePercentage ?? 0}%`],
            ["Compliant Industries", metrics.compliantIndustries],
            ["Open Violations", metrics.openViolations],
            ["Pending Audits", metrics.pendingAudits]
        ];
        el("kpiGrid").innerHTML = cards.map((item, index) =>
            `<article class="card card-hover kpi-card"><div class="kpi-icon ${["bg-brand-100 text-brand-700", "bg-eco-100 text-eco-700", "bg-red-100 text-red-700", "bg-amber-100 text-amber-700"][index]}">${["◎", "✓", "!", "⌕"][index]}</div><p class="kpi-label">${esc(item[0])}</p><p class="kpi-value">${esc(item[1])}</p></article>`).join("");

        const sectors = data.sectorCompliance || [];
        el("sectorBars").innerHTML = sectors.length ? sectors.map(item =>
            `<div><div class="mb-2 flex justify-between text-[11px]"><span>${esc(item.sectorName)}</span><strong>${esc(item.compliancePercentage)}%</strong></div><div class="bar-track"><div class="bar-fill bg-eco-600" style="width:${Math.max(0, Math.min(100, Number(item.compliancePercentage) || 0))}%"></div></div></div>`).join("") :
            `<p class="text-sm text-slate-500">No sector compliance data is available.</p>`;
        const states = data.stateCompliance || [];
        el("stateChart").innerHTML = states.length ? states.map(item =>
            `<div class="flex h-full flex-1 items-end" title="${esc(item.stateName)}: ${esc(item.compliancePercentage)}%"><div class="w-full rounded-t bg-brand-600" style="height:${Math.max(0, Math.min(100, Number(item.compliancePercentage) || 0))}%"></div></div>`).join("") :
            `<p class="self-center p-4 text-sm text-slate-500">State compliance data is unavailable.</p>`;
        el("stateLabels").style.gridTemplateColumns = `repeat(${Math.max(states.length, 1)},minmax(0,1fr))`;
        el("stateLabels").innerHTML = states.map(item => `<span title="${esc(item.stateName)}">${esc(item.stateCode)}</span>`).join("");

        const categories = data.violationCategories || [];
        el("violationBars").innerHTML = categories.length ? categories.map(item =>
            `<div><div class="mb-2 flex justify-between text-[11px]"><span>${esc(item.categoryName)}</span><strong>${esc(item.percentage)}%</strong></div><div class="bar-track"><div class="bar-fill bg-red-500" style="width:${Math.max(0, Math.min(100, Number(item.percentage) || 0))}%"></div></div></div>`).join("") :
            `<p class="text-sm text-slate-500">No violation categories are available.</p>`;

        const records = data.industryComplianceRecords || [];
        putOptions(el("sectorFilter"), [...new Set(records.map(item => item.sectorName).filter(Boolean))].sort(), "Sectors");
        putOptions(el("stateFilter"), [...new Set(records.map(item => item.state).filter(Boolean))].sort(), "States");
        putOptions(el("statusFilter"), [...new Set(records.map(item => item.complianceStatus).filter(Boolean))].sort(), "Statuses");
        putOptions(el("riskFilter"), [...new Set(records.map(item => item.riskLevel).filter(Boolean))].sort(), "Risk levels");
        renderRecords();

        const violations = data.recentViolations || [];
        el("violationList").innerHTML = violations.length ? violations.map(item =>
            `<div class="flex gap-3 p-4"><div class="flex h-8 w-8 items-center justify-center rounded-full bg-amber-100 text-amber-800">!</div><div class="flex-1"><div class="flex justify-between"><p class="text-[12px] font-semibold">${esc(item.industryName)}</p><span class="rounded-full bg-amber-100 px-2 py-0.5 text-[8px] font-bold">${esc(item.riskLevel)}</span></div><p class="text-[10px] text-slate-700">${esc(item.violationTitle)}</p><p class="text-[9px] text-slate-400">${esc(item.description)} · ${esc(item.status)} · ${esc(new Date(item.reportedOn).toLocaleDateString())}</p></div></div>`).join("") :
            `<p class="p-4 text-sm text-slate-500">No recent violations are available.</p>`;
        const audits = data.upcomingAudits || [];
        el("auditList").innerHTML = audits.length ? audits.map(item =>
            `<div class="flex justify-between p-4"><div><p class="text-[12px] font-semibold">${esc(item.industryName)}</p><p class="text-[10px] text-slate-500">${esc(item.auditType)}</p></div><div class="text-right"><p class="text-[11px] font-bold text-brand-700">${esc(new Date(item.auditDate).toLocaleDateString())}</p><p class="text-[9px] text-slate-400">${esc(item.state)}</p></div></div>`).join("") :
            `<p class="p-4 text-sm text-slate-500">Upcoming audit data is unavailable.</p>`;
    }

    function displayDate(value) {
        if (!value) return "Unavailable";
        const date = new Date(value);
        return !Number.isFinite(date.getTime()) || date.getUTCFullYear() <= 1 ? "Unavailable" : date.toLocaleDateString();
    }

    function renderRecords() {
        const records = data?.industryComplianceRecords || [];
        const query = el("industrySearch").value.trim().toLowerCase();
        const filters = {
            sector: el("sectorFilter").value,
            state: el("stateFilter").value,
            status: el("statusFilter").value,
            risk: el("riskFilter").value
        };
        const filtered = records.filter(item =>
            `${item.industryName} ${item.registrationId}`.toLowerCase().includes(query) &&
            (filters.sector === "all" || item.sectorName === filters.sector) &&
            (filters.state === "all" || item.state === filters.state) &&
            (filters.status === "all" || item.complianceStatus === filters.status) &&
            (filters.risk === "all" || item.riskLevel === filters.risk));
        el("complianceTableBody").innerHTML = filtered.length ? filtered.map(item => {
            const score = Number(item.complianceScore) || 0;
            const scoreClass = score >= 80 ? "bg-eco-600" : score >= 50 ? "bg-amber-500" : "bg-red-500";
            return `<tr><td><p class="font-semibold">${esc(item.industryName)}</p><p class="text-[9px] text-slate-400">${esc(item.registrationId)}</p></td><td>${esc(item.sectorName)}</td><td>${esc(item.state)}</td><td><div class="flex items-center gap-2"><div class="h-1.5 w-16 rounded bg-slate-100"><div class="h-full rounded ${scoreClass}" style="width:${Math.max(0, Math.min(100, score))}%"></div></div><strong>${esc(score)}%</strong></div></td><td>${esc(item.openIssues)}</td><td>${esc(displayDate(item.lastFilingDate))}</td><td>${esc(item.complianceStatus)}</td><td>${esc(item.riskLevel)}</td><td class="text-right"><button class="review-button rounded-lg border border-brand-200 px-3 py-1.5 text-[10px] font-bold text-brand-700" data-id="${esc(item.industryId)}">View / Notify</button></td></tr>`;
        }).join("") : "";
        el("recordCount").textContent = `${filtered.length} records`;
        el("paginationText").textContent = filtered.length ? `Showing ${filtered.length} of ${records.length} records` : "Showing 0 records";
        el("tableContainer").classList.toggle("hidden", !filtered.length);
        el("emptyState").classList.toggle("hidden", !!filtered.length);
        document.querySelectorAll(".review-button").forEach(button => button.addEventListener("click", () => openModal(button.dataset.id)));
    }

    function openModal(id) {
        selectedIndustry = (data?.industryComplianceRecords || []).find(item => item.industryId === id);
        if (!selectedIndustry) return;
        const item = selectedIndustry;
        const values = {
            Industry: item.industryName,
            Registration: item.registrationId,
            Score: `${item.complianceScore}%`,
            Compliance: item.complianceStatus,
            Risk: item.riskLevel,
            Issues: item.openIssues,
            Sector: item.sectorName,
            State: item.state,
            Filing: displayDate(item.lastFilingDate),
            Audit: displayDate(item.nextAuditDate),
            Action: item.correctiveAction || "No corrective-action information is available."
        };
        Object.entries(values).forEach(([key, value]) => { el(`modal${key}`).textContent = value; });
        el("authorityRemarks").value = "";
        el("detailsModal").classList.add("open");
        document.body.style.overflow = "hidden";
    }

    function closeModal() {
        el("detailsModal").classList.remove("open");
        document.body.style.overflow = "";
        selectedIndustry = null;
    }

    async function sendNotice() {
        if (!selectedIndustry) return;
        const noticeMessage = el("authorityRemarks").value.trim();
        if (!noticeMessage) {
            status("Enter a notice message before sending.", "alert");
            el("authorityRemarks").focus();
            return;
        }
        const button = el("sendNoticeButton");
        window.Circuforge.setBusy(button, true, "Sending…");
        try {
            await api.post("/government/compliance/notice", { industryId: selectedIndustry.industryId, noticeMessage });
            closeModal();
            status("Compliance notice sent successfully.");
            toast("Compliance notice sent successfully.");
        } catch (error) {
            status(`Could not send compliance notice. ${error.message}`, "alert");
        } finally {
            window.Circuforge.setBusy(button, false);
        }
    }

    async function load() {
        status("Loading compliance analytics from Circuforge…");
        try {
            data = await api.get("/government/compliance");
            render(data);
            status("");
        } catch (error) {
            status(`Compliance analytics could not be loaded. ${error.message}`, "alert");
        }
    }

    function downloadCsv() {
        if (!data) {
            status("Compliance data is not available to export.", "alert");
            return;
        }
        const records = data?.industryComplianceRecords || [];
        const rows = [["Industry", "Registration ID", "Sector", "State", "Compliance score", "Open issues", "Status", "Risk level"],
            ...records.map(item => [item.industryName, item.registrationId, item.sectorName, item.state, item.complianceScore, item.openIssues, item.complianceStatus, item.riskLevel])];
        const link = document.createElement("a");
        const url = URL.createObjectURL(new Blob([rows.map(row => row.map(value => `"${String(value ?? "").replaceAll('"', '""')}"`).join(",")).join("\r\n")], { type: "text/csv;charset=utf-8" }));
        link.href = url;
        link.download = "government-compliance-analytics.csv";
        link.click();
        URL.revokeObjectURL(url);
        toast("Circuforge compliance records exported.");
    }

    el("industrySearch").addEventListener("input", renderRecords);
    ["sectorFilter", "stateFilter", "statusFilter", "riskFilter"].forEach(id => el(id).addEventListener("change", renderRecords));
    el("headerSearch")?.addEventListener("input", event => { el("industrySearch").value = event.target.value; renderRecords(); });
    el("resetFiltersButton").addEventListener("click", () => {
        el("industrySearch").value = "";
        el("headerSearch").value = "";
        ["sectorFilter", "stateFilter", "statusFilter", "riskFilter"].forEach(id => { el(id).value = "all"; });
        renderRecords();
    });
    el("closeDetailsButton").addEventListener("click", closeModal);
    el("modalCloseButton").addEventListener("click", closeModal);
    el("detailsModal").addEventListener("click", event => { if (event.target === el("detailsModal")) closeModal(); });
    el("saveReviewButton").hidden = true;
    const reviewUnavailable = document.createElement("p");
    reviewUnavailable.className = "mr-auto text-xs text-slate-600";
    reviewUnavailable.setAttribute("role", "status");
    reviewUnavailable.textContent = "Review submission is unavailable here: the compliance API requires a submission ID, which this industry list does not provide.";
    el("saveReviewButton").parentElement.prepend(reviewUnavailable);
    el("sendNoticeButton").addEventListener("click", sendNotice);
    el("authorityRemarks").placeholder = "Enter the compliance notice message…";
    el("authorityRemarks").setAttribute("aria-label", "Compliance notice message");
    el("exportButton").addEventListener("click", downloadCsv);
    el("paginationText").parentElement.querySelector("div")?.remove();
    const jurisdiction = el("jurisdictionSelector");
    if (jurisdiction) {
        jurisdiction.disabled = true;
        jurisdiction.innerHTML = "<option>Jurisdiction filter unavailable</option>";
        jurisdiction.title = "The compliance analytics API does not expose a jurisdiction filter.";
    }
    const periodFilter = document.querySelector("main > section select");
    if (periodFilter) {
        periodFilter.disabled = true;
        periodFilter.innerHTML = "<option>Time period filtering unavailable</option>";
        periodFilter.title = "The compliance analytics API returns a current snapshot without period filters.";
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
    document.addEventListener("keydown", event => { if (event.key === "Escape") closeModal(); });
    refreshNotificationPanel();
    loadProfile();
    load();
})();
