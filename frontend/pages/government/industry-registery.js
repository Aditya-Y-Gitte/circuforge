(function () {
    "use strict";

    const api = window.Circuforge.api;
    const el = id => document.getElementById(id);
    const esc = value => String(value ?? "").replaceAll("&", "&amp;").replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;").replaceAll('"', "&quot;").replaceAll("'", "&#039;");
    let responseData = null;
    let industries = [];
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

    function setOptions(select, values, label) {
        const current = select.value;
        select.innerHTML = `<option value="all">All ${label}</option>` + values.map(value =>
            `<option value="${esc(value)}">${esc(value)}</option>`).join("");
        select.value = values.includes(current) ? current : "all";
    }

    function formatNumber(value) {
        return Number(value || 0).toLocaleString();
    }

    function render(data) {
        responseData = data;
        industries = data.industries || [];
        const metrics = data.metrics || {};
        const cards = [
            ["Registered Industries", metrics.registeredIndustries],
            ["Registered Plants", metrics.registeredPlants],
            ["Active Industries", metrics.activeIndustries],
            ["Under Review", metrics.industriesUnderReview]
        ];
        el("kpiGrid").innerHTML = cards.map((item, index) =>
            `<article class="card card-hover kpi-card"><div class="kpi-icon ${["bg-brand-100 text-brand-700", "bg-violet-100 text-violet-700", "bg-eco-100 text-eco-700", "bg-amber-100 text-amber-700"][index]}">${["▥", "▦", "✓", "◷"][index]}</div><p class="kpi-label">${esc(item[0])}</p><p class="kpi-value">${esc(item[1])}</p></article>`).join("");
        setOptions(el("sectorFilter"), (data.sectorAnalytics || []).map(item => item.sectorName).filter(Boolean).sort(), "Sectors");
        setOptions(el("stateFilter"), (data.stateAnalytics || []).map(item => item.stateName).filter(Boolean).sort(), "States");
        renderIndustries();

        const states = data.stateAnalytics || [];
        const maxState = Math.max(0, ...states.map(item => Number(item.industryCount) || 0));
        el("stateBars").innerHTML = states.length ? states.map(item =>
            `<div class="bar-row"><span>${esc(item.stateName)}</span><div class="bar-track"><div class="bar-fill bg-brand-600" style="width:${maxState ? Number(item.industryCount) / maxState * 100 : 0}%"></div></div><strong>${esc(item.industryCount)}</strong></div>`).join("") :
            `<p class="text-sm text-slate-500">No state registry data is available.</p>`;
        const sectors = data.sectorAnalytics || [];
        el("sectorCards").innerHTML = sectors.length ? sectors.map(item =>
            `<div class="rounded-xl bg-brand-50 p-3 text-center text-brand-800"><p class="text-lg font-extrabold">${esc(item.industryCount)}</p><p class="mt-1 text-[10px]">${esc(item.sectorName)}</p></div>`).join("") :
            `<p class="text-sm text-slate-500">No sector registry data is available.</p>`;
    }

    function renderIndustries() {
        const q = el("industrySearch").value.trim().toLowerCase();
        const rows = industries;
        el("industryTableBody").innerHTML = rows.length ? rows.map(item => {
            const score = Number(item.compliancePercentage) || 0;
            const bar = score >= 80 ? "bg-eco-600" : score >= 50 ? "bg-amber-500" : "bg-red-500";
            const initials = item.companyName.split(/\s+/).slice(0, 2).map(part => part[0] || "").join("").toUpperCase();
            return `<tr><td><div class="flex items-center gap-2"><div class="flex h-8 w-8 items-center justify-center rounded-lg bg-brand-100 text-[9px] font-bold text-brand-700">${esc(initials)}</div><div><p class="font-semibold text-slate-900">${esc(item.companyName)}</p><p class="text-[9px] text-slate-400">${esc(item.gstin)}</p></div></div></td><td>${esc(item.registrationId)}</td><td>${esc(item.sectorName)}</td><td>${esc(item.state)}</td><td>${esc(item.plantCount)}</td><td>${esc(item.wasteListingCount)}</td><td><div class="flex items-center gap-2"><div class="h-1.5 w-16 rounded-full bg-slate-100"><div class="h-full rounded-full ${bar}" style="width:${Math.max(0, Math.min(100, score))}%"></div></div><span class="text-[10px] font-bold">${esc(score)}%</span></div></td><td>${esc(item.status)}</td><td class="text-right"><button class="view-button rounded-lg border border-brand-200 px-3 py-1.5 text-[10px] font-bold text-brand-700" data-id="${esc(item.industryId)}">View Details</button></td></tr>`;
        }).join("") : "";
        const count = rows.length;
        el("recordCount").textContent = `${count} industr${count === 1 ? "y" : "ies"}`;
        el("paginationText").textContent = count ? `Showing ${count} of ${count} industries` : "Showing 0 industries";
        el("tableContainer").classList.toggle("hidden", !count);
        el("emptyState").classList.toggle("hidden", !!count);
        document.querySelectorAll(".view-button").forEach(button => button.addEventListener("click", () => openDetails(button.dataset.id)));
        if (q) {
            document.querySelectorAll("#industryTableBody tr").forEach(row =>
                row.classList.toggle("hidden", !row.textContent.toLowerCase().includes(q)));
            const visible = [...el("industryTableBody").rows].filter(row => !row.classList.contains("hidden")).length;
            el("recordCount").textContent = `${visible} matching industr${visible === 1 ? "y" : "ies"}`;
            el("emptyState").classList.toggle("hidden", !!visible);
            el("tableContainer").classList.toggle("hidden", !visible);
            el("paginationText").textContent = visible ? `Showing ${visible} of ${count} matching results` : "Showing 0 industries";
        }
    }

    function queryString() {
        const params = new URLSearchParams();
        const searchText = el("industrySearch").value.trim();
        const values = {
            SearchText: searchText,
            Sector: el("sectorFilter").value,
            State: el("stateFilter").value,
            Status: el("statusFilter").value,
            ComplianceBand: el("complianceFilter").value
        };
        Object.entries(values).forEach(([key, value]) => {
            if (value && value !== "all") params.set(key, value);
        });
        const query = params.toString();
        return query ? `?${query}` : "";
    }

    async function load() {
        status("Loading industry registry from Circuforge…");
        try {
            const result = await api.get(`/government/industry-registry${queryString()}`);
            render(result);
            status("");
        } catch (error) {
            status(`Industry registry could not be loaded. ${error.message}`, "alert");
        }
    }

    async function openDetails(id) {
        status("Loading industry details…");
        try {
            const item = await api.get(`/government/industry-registry/${encodeURIComponent(id)}`);
            const values = {
                IndustryName: item.companyName,
                RegistrationId: item.registrationId,
                Sector: item.sectorName,
                State: item.state,
                Plants: item.plantCount,
                Status: item.status,
                Gstin: item.gstin,
                Contact: item.contactPerson || "Not provided",
                Email: item.email || "Not provided",
                Date: item.registeredOn ? new Date(item.registeredOn).toLocaleDateString() : "Not provided",
                Listings: item.wasteListings,
                Compliance: `${item.compliancePercentage}%`,
                Exchanges: item.completedExchanges,
                Recovered: item.wasteRecovered
            };
            Object.entries(values).forEach(([key, value]) => { el(`detail${key}`).textContent = value; });
            el("detailsModal").classList.add("open");
            document.body.style.overflow = "hidden";
            status("");
        } catch (error) {
            status(`Industry details could not be loaded. ${error.message}`, "alert");
        }
    }

    function closeDetails() {
        el("detailsModal").classList.remove("open");
        document.body.style.overflow = "";
    }

    function scheduleLoad() {
        clearTimeout(searchTimer);
        searchTimer = setTimeout(load, 250);
    }

    function exportCsv() {
        if (!responseData) {
            status("Industry registry data is not available to export.", "alert");
            return;
        }
        const header = ["Industry", "Registration ID", "GSTIN", "Sector", "State", "Plants", "Waste listings", "Compliance", "Status"];
        const rows = (responseData?.industries || []).map(item =>
            [item.companyName, item.registrationId, item.gstin, item.sectorName, item.state, item.plantCount, item.wasteListingCount, item.compliancePercentage, item.status]);
        const content = [header, ...rows].map(row => row.map(value => `"${String(value ?? "").replaceAll('"', '""')}"`).join(",")).join("\r\n");
        const link = document.createElement("a");
        const url = URL.createObjectURL(new Blob([content], { type: "text/csv;charset=utf-8" }));
        link.href = url;
        link.download = "government-industry-registry.csv";
        link.click();
        URL.revokeObjectURL(url);
        toast("Circuforge industry registry data exported.");
    }

    ["industrySearch", "sectorFilter", "stateFilter", "statusFilter", "complianceFilter"].forEach(id =>
        el(id).addEventListener(id === "industrySearch" ? "input" : "change", scheduleLoad));
    el("headerSearch")?.addEventListener("input", event => {
        el("industrySearch").value = event.target.value;
        scheduleLoad();
    });
    el("resetFiltersButton").addEventListener("click", () => {
        el("industrySearch").value = "";
        el("headerSearch").value = "";
        ["sectorFilter", "stateFilter", "statusFilter", "complianceFilter"].forEach(id => { el(id).value = "all"; });
        load();
    });
    el("closeDetailsButton").addEventListener("click", closeDetails);
    el("modalCloseButton").addEventListener("click", closeDetails);
    el("detailsModal").addEventListener("click", event => { if (event.target === el("detailsModal")) closeDetails(); });
    el("exportButton").addEventListener("click", exportCsv);
    document.addEventListener("keydown", event => { if (event.key === "Escape") closeDetails(); });
    el("paginationText").parentElement.querySelector("div")?.remove();
    const jurisdiction = el("jurisdictionSelector");
    if (jurisdiction) {
        jurisdiction.disabled = true;
        jurisdiction.innerHTML = "<option>Jurisdiction filter unavailable</option>";
        jurisdiction.title = "Use the registry's state filter instead.";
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

    const statusFilter = el("statusFilter");
    statusFilter.innerHTML = '<option value="all">All Statuses</option><option value="Active">Active</option><option value="PendingApproval">Pending approval</option><option value="Suspended">Suspended</option>';
    el("complianceFilter").innerHTML = '<option value="all">All Compliance</option><option value="high">80% and above</option><option value="medium">50% to 79%</option><option value="low">Below 50%</option>';
    refreshNotificationPanel();
    loadProfile();
    load();
})();
