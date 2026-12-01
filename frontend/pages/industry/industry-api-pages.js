(function () {
    "use strict";

    const api = window.Circuforge.api;
    const auth = window.Circuforge.auth;
    const main = document.querySelector("main");
    const pageName = (location.pathname.split("/").filter(Boolean).pop() || "")
        .replace(/\.html$/i, "");
    const state = { user: null, profile: null };
    const currency = value => new Intl.NumberFormat("en-IN", {
        style: "currency", currency: "INR", maximumFractionDigits: 2
    }).format(Number(value) || 0);
    const number = value => new Intl.NumberFormat("en-IN", {
        maximumFractionDigits: 2
    }).format(Number(value) || 0);
    const dateOnly = value => value ? String(value).slice(0, 10) : "";
    const esc = value => String(value == null ? "" : value).replace(/[&<>"']/g, character => ({
        "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
    })[character]);
    const byId = id => document.getElementById(id);
    const updateCount = (id, value) => {
        const element = byId(id);
        if (!element) return;
        element.textContent = String(value);
        element.hidden = Number(value) === 0;
    };
    const itemsOf = response => response && Array.isArray(response.items) ? response.items : [];
    const statusClass = status => /approved|accepted|completed|active|published|valid/i.test(status || "")
        ? "bg-emerald-100 text-emerald-800"
        : /reject|cancel|expired|overdue/i.test(status || "")
            ? "bg-red-100 text-red-800"
            : "bg-amber-100 text-amber-800";

    function setStatus(message, kind) {
        let banner = byId("industryApiStatus");
        if (!banner) {
            banner = document.createElement("div");
            banner.id = "industryApiStatus";
            main.prepend(banner);
        }
        banner.className = "mb-4 rounded-lg border px-4 py-3 text-sm " +
            (kind === "error" ? "border-red-300 bg-red-50 text-red-800" :
                kind === "success" ? "border-emerald-300 bg-emerald-50 text-emerald-800" :
                    "border-sky-200 bg-sky-50 text-sky-800");
        banner.setAttribute("role", kind === "error" ? "alert" : "status");
        banner.setAttribute("aria-live", kind === "error" ? "assertive" : "polite");
        banner.textContent = message;
        banner.hidden = !message;
        main.setAttribute("aria-busy", String(kind === "loading"));
    }

    function setPage(title, subtitle, body) {
        main.className = "page mx-auto max-w-[1450px] p-4 sm:p-6";
        main.innerHTML = `<div class="mb-5">
          <p class="text-[10px] text-slate-500">Industry Portal / ${esc(title)}</p>
          <h1 class="text-2xl font-extrabold">${esc(title)}</h1>
          <p class="mt-1 text-sm text-slate-600">${esc(subtitle)}</p>
        </div><div id="industryContent">${body || ""}</div>`;
        setStatus("Loading information from Circuforge…", "loading");
    }

    function card(title, value, note) {
        return `<article class="rounded-xl border bg-white p-4 shadow-sm">
          <p class="text-xs text-slate-500">${esc(title)}</p>
          <p class="mt-1 text-2xl font-extrabold">${esc(value)}</p>
          ${note ? `<p class="mt-1 text-xs text-slate-500">${esc(note)}</p>` : ""}
        </article>`;
    }

    function table(headers, rows, empty) {
        return `<div class="overflow-x-auto rounded-xl border bg-white">
          <table class="w-full min-w-[700px] text-left text-sm">
            <thead class="bg-slate-50 text-xs uppercase text-slate-500"><tr>${headers.map(x => `<th class="p-3">${esc(x)}</th>`).join("")}</tr></thead>
            <tbody class="divide-y">${rows || ""}</tbody>
          </table>
          ${rows ? "" : `<p class="p-10 text-center text-sm text-slate-500">${esc(empty)}</p>`}
        </div>`;
    }

    function badge(value) {
        return `<span class="rounded-full px-2 py-1 text-xs font-semibold ${statusClass(value)}">${esc(value || "—")}</span>`;
    }

    function esgProfileMarkup(profile) {
        if (!profile) {
            return `<div class="rounded-xl border border-dashed bg-slate-50 p-5 text-sm text-slate-600">No ESG profile was returned by the backend.</div>`;
        }

        const metrics = [
            ["Waste recovery", profile.wasteRecoveryActual, profile.wasteRecoveryTarget],
            ["Carbon reduction", profile.carbonReductionActual, profile.carbonReductionTarget],
            ["Renewable energy", profile.renewableEnergyActual, profile.renewableEnergyTarget],
            ["Water recycling", profile.waterRecyclingActual, profile.waterRecyclingTarget]
        ];
        const metricCards = metrics.map(([label, actual, target]) => {
            const actualNumber = actual === null || actual === undefined || actual === "" ? null : Number(actual);
            const targetNumber = target === null || target === undefined || target === "" ? null : Number(target);
            const hasActual = Number.isFinite(actualNumber);
            const hasTarget = Number.isFinite(targetNumber);
            const progress = hasActual && hasTarget && targetNumber > 0
                ? Math.max(0, Math.min(100, actualNumber / targetNumber * 100))
                : 0;
            return `<article class="rounded-xl border bg-white p-4">
              <h3 class="text-sm font-semibold text-slate-700">${esc(label)}</h3>
              <div class="mt-3 flex items-baseline justify-between gap-3">
                <p class="text-2xl font-bold tracking-tight text-slate-900">${hasActual ? `${number(actualNumber)}%` : "Not reported"}</p>
                <p class="text-xs text-slate-500">Target ${hasTarget ? `${number(targetNumber)}%` : "not set"}</p>
              </div>
              ${hasActual && hasTarget && targetNumber > 0
                ? `<div class="mt-3 h-2 overflow-hidden rounded-full bg-slate-100" role="progressbar" aria-label="${esc(label)} progress toward target" aria-valuemin="0" aria-valuemax="100" aria-valuenow="${progress}">
                    <div class="h-full rounded-full bg-emerald-600 transition-all" style="width:${progress}%"></div>
                  </div>
                  <p class="mt-2 text-xs text-slate-500">${number(progress)}% of target reached</p>`
                : `<p class="mt-3 text-xs text-slate-500">Progress will appear when actual and target values are available.</p>`}
            </article>`;
        }).join("");
        const yearDetails = [
            ["Reporting year", profile.reportingYear],
            ["Net-zero target year", profile.netZeroTargetYear]
        ].filter(([, value]) => value !== null && value !== undefined && value !== "");
        return `<div class="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">${metricCards}</div>
          ${yearDetails.length ? `<dl class="mt-4 grid gap-3 sm:grid-cols-2">${yearDetails.map(([label, value]) => `
            <div class="rounded-xl border bg-slate-50 p-4"><dt class="text-xs font-medium uppercase tracking-wide text-slate-500">${esc(label)}</dt><dd class="mt-1 text-lg font-semibold text-slate-800">${esc(value)}</dd></div>`).join("")}</dl>` : ""}
          ${profile.remarks ? `<p class="mt-4 rounded-lg bg-slate-50 p-4 text-sm text-slate-600"><span class="font-semibold text-slate-700">Notes:</span> ${esc(profile.remarks)}</p>` : ""}`;
    }

    function errorText(error) {
        return error && error.message ? error.message : "The service could not be reached. Please try again.";
    }

    async function guarded(action) {
        try {
            return await action();
        } catch (error) {
            setStatus(errorText(error), "error");
            return null;
        }
    }

    async function loadIdentity() {
        try {
            state.user = await auth.getCurrentUser();
            const name = state.user.fullName || state.user.email || "Industry Administrator";
            const userName = Array.from(document.querySelectorAll("aside *")).find(element =>
                element.childElementCount === 0 && element.textContent.trim() === "Industry Administrator");
            if (userName) userName.textContent = name;
            const initials = name.split(/\s+/).filter(Boolean).slice(0, 2).map(part => part[0]).join("").toUpperCase();
            document.querySelectorAll("*").forEach(element => {
                if (element.childElementCount !== 0) return;
                if (element.textContent.trim() === "CF") element.textContent = initials;
                if (element.closest("header") && element.textContent.trim() === "Industry Admin") element.textContent = name;
            });
            try {
                const profile = await api.get("/industry/profile", { notify: false });
                state.profile = profile;
                document.querySelectorAll("aside *").forEach(element => {
                    if (element.childElementCount === 0 && element.textContent.trim() === "Industry organization") {
                        element.textContent = profile.companyName || "Organization name unavailable";
                    }
                });
            } catch (_) {
                document.querySelectorAll("aside *").forEach(element => {
                    if (element.childElementCount === 0 && element.textContent.trim() === "Industry organization") {
                        element.textContent = "Organization name unavailable";
                    }
                });
            }
        } catch (_) {
            state.user = null;
        }
        updateCount("exchangeCount", 0);
        updateCount("transactionCount", 0);
        try {
            const unread = await api.get("/notifications/unread-count", { notify: false });
            const count = unread.unreadCount ?? unread.count ?? 0;
            updateCount("sidebarUnreadCount", count);
            updateCount("headerUnreadCount", count);
        } catch (_) {
            document.querySelectorAll("#sidebarUnreadCount, #headerUnreadCount").forEach(element => {
                element.textContent = "";
                element.hidden = true;
            });
        }
    }

    function createIcon(paths, className) {
        const icon = document.createElementNS("http://www.w3.org/2000/svg", "svg");
        icon.setAttribute("viewBox", "0 0 24 24");
        icon.setAttribute("width", "18");
        icon.setAttribute("height", "18");
        icon.setAttribute("aria-hidden", "true");
        icon.setAttribute("focusable", "false");
        icon.setAttribute("class", className);
        icon.innerHTML = paths;
        return icon;
    }

    function configureIndustryIcons() {
        const sidebarIcons = {
            "dashboard.html": '<rect x="3" y="3" width="8" height="8" rx="1.5"/><rect x="13" y="3" width="8" height="5" rx="1.5"/><rect x="13" y="10" width="8" height="11" rx="1.5"/><rect x="3" y="13" width="8" height="8" rx="1.5"/>',
            "profile.html": '<rect x="4" y="3" width="16" height="18" rx="2"/><path d="M9 21v-4h6v4M8 7h2m4 0h2M8 11h2m4 0h2"/>',
            "waste-management.html": '<path d="m9 4-2 3 3 1"/><path d="M7 7h7a4 4 0 0 1 3.5 2"/><path d="m18 8 2 3-3 1"/><path d="m18 11-3.5 6H11"/><path d="m11 18-3 2-2-3"/><path d="m8 19-3-5 1-2"/>',
            "marketplace.html": '<path d="m3 9 2-5h14l2 5"/><path d="M4 9v11h16V9M9 20v-6h6v6"/><path d="M3 9h18"/>',
            "exchange.html": '<path d="M7 7h14m0 0-4-4m4 4-4 4M17 17H3m0 0 4-4m-4 4 4 4"/>',
            "transactions.html": '<path d="M5 3h14v18l-3-2-4 2-4-2-3 2z"/><path d="M9 8h6m-6 4h6m-6 4h3"/>',
            "compliance.html": '<path d="M12 3 19 6v5c0 5-3 8-7 10-4-2-7-5-7-10V6l7-3z"/><path d="m9 12 2 2 4-4"/>',
            "notifications.html": '<path d="M18 9a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9"/><path d="M10 21h4"/>'
        };
        document.querySelectorAll("#sidebar nav .sidebar-link[data-page]").forEach(link => {
            const paths = sidebarIcons[link.dataset.page];
            const iconContainer = link.querySelector('span[aria-hidden="true"]');
            if (paths && iconContainer) {
                iconContainer.classList.add("cf-nav-icon");
                iconContainer.replaceChildren(createIcon(paths, ""));
            }
        });

        const notificationButton = byId("notificationButton");
        if (notificationButton) {
            const unreadCount = byId("headerUnreadCount");
            notificationButton.replaceChildren(
                createIcon('<path d="M18 9a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9"/><path d="M10 21h4"/>', "cf-shell-icon"),
                ...(unreadCount ? [unreadCount] : [])
            );
        }

        const profileButton = byId("profileButton");
        const chevron = profileButton && Array.from(profileButton.children)
            .find(element => element.childElementCount === 0 && element.textContent.trim() === "⌄");
        if (chevron) {
            chevron.replaceChildren(createIcon('<path d="m6 9 6 6 6-6"/>', "cf-shell-icon cf-chevron-icon"));
        }
    }

    function configureShell() {
        const search = byId("dashboardSearch") || byId("headerSearch");
        if (search) {
            const searchContainer = search.closest("label")?.parentElement;
            (searchContainer || search).remove();
        }
        configureIndustryIcons();
        const profileMenu = byId("profileMenu");
        if (profileMenu) {
            profileMenu.innerHTML = `<a href="profile.html" class="block px-4 py-2 text-sm">Company profile</a><a href="../login.html" data-logout class="block px-4 py-2 text-sm font-semibold text-red-700">Logout</a>`;
            profileMenu.classList.add("hidden");
        }
        const notifications = byId("notificationPanel");
        const notificationButton = byId("notificationButton");
        if (notifications) notifications.classList.add("hidden");
        if (notificationButton && notifications) {
            notificationButton.setAttribute("aria-expanded", "false");
            notificationButton.setAttribute("aria-controls", notifications.id);
            notificationButton.addEventListener("click", event => {
                event.stopPropagation();
                const open = notifications.classList.toggle("hidden") === false;
                notificationButton.setAttribute("aria-expanded", String(open));
                if (profileMenu) profileMenu.classList.add("hidden");
            });
        }
        const profileButton = byId("profileButton");
        if (profileButton && profileMenu) {
            profileButton.setAttribute("aria-expanded", "false");
            profileButton.setAttribute("aria-controls", profileMenu.id);
            profileButton.addEventListener("click", event => {
                event.stopPropagation();
                const open = profileMenu.classList.toggle("hidden") === false;
                profileButton.setAttribute("aria-expanded", String(open));
                if (notifications) notifications.classList.add("hidden");
            });
        }
        document.addEventListener("click", event => {
            if (notifications && !notifications.contains(event.target) &&
                (!notificationButton || !notificationButton.contains(event.target))) {
                notifications.classList.add("hidden");
                if (notificationButton) notificationButton.setAttribute("aria-expanded", "false");
            }
            if (profileMenu && !profileMenu.contains(event.target) &&
                (!profileButton || !profileButton.contains(event.target))) {
                profileMenu.classList.add("hidden");
                if (profileButton) profileButton.setAttribute("aria-expanded", "false");
            }
        });
        const sidebar = byId("sidebar");
        const overlay = byId("mobileOverlay") || byId("overlay");
        const openButton = byId("openSidebarButton") || byId("openSide");
        const closeButton = byId("closeSidebarButton") || byId("closeSide");
        const closeSidebar = () => {
            if (sidebar) sidebar.classList.remove("open");
            if (overlay) {
                overlay.classList.remove("open");
                overlay.classList.add("hidden");
            }
            if (openButton) openButton.setAttribute("aria-expanded", "false");
            document.body.style.overflow = "";
        };
        if (overlay) {
            overlay.classList.add("hidden");
            overlay.addEventListener("click", closeSidebar);
        }
        if (openButton) {
            openButton.setAttribute("aria-expanded", "false");
            openButton.setAttribute("aria-controls", sidebar ? sidebar.id : "sidebar");
            openButton.addEventListener("click", () => {
                if (sidebar) sidebar.classList.add("open");
                if (overlay) {
                    overlay.classList.remove("hidden");
                    overlay.classList.add("open");
                }
                openButton.setAttribute("aria-expanded", "true");
                document.body.style.overflow = "hidden";
            });
        }
        if (closeButton) closeButton.addEventListener("click", closeSidebar);
        document.addEventListener("keydown", event => {
            if (event.key === "Escape") {
                closeSidebar();
                if (notifications) notifications.classList.add("hidden");
                if (profileMenu) profileMenu.classList.add("hidden");
                const dialog = main.querySelector('[role="dialog"]');
                if (dialog) dialog.remove();
            }
        });
    }

    function dateRange() {
        const end = new Date();
        const start = new Date(end);
        start.setDate(start.getDate() - 30);
        const toDate = date => `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}-${String(date.getDate()).padStart(2, "0")}`;
        return `PeriodStart=${toDate(start)}&PeriodEnd=${toDate(end)}&GroupBy=Day`;
    }

    async function recommendationsForOwnedListings() {
        const profile = state.profile || await api.get("/industry/profile");
        const response = await api.get("/marketplace/listings?PageNumber=1&PageSize=100");
        const ownListings = itemsOf(response).filter(item => item.sellerIndustryId === profile.organizationId);
        const responses = await Promise.all(ownListings.map(listing =>
            api.get(`/exchange/recommendations?ListingId=${encodeURIComponent(listing.id)}&Limit=100`)));
        return responses.flatMap(result => Array.isArray(result) ? result : []);
    }

    async function dashboard() {
        setPage("Industry Dashboard", "Your organization’s current operating, transaction and sustainability data.",
            `<div id="dashboardCards" class="grid gap-3 sm:grid-cols-2 xl:grid-cols-4"></div>
             <div class="mt-5 grid gap-4 xl:grid-cols-2">
               <section class="rounded-xl border bg-white p-4"><h2 class="font-bold">Waste inventory</h2><div id="dashInventory" class="mt-3"></div></section>
               <section class="rounded-xl border bg-white p-4"><h2 class="font-bold">Recommended exchange matches</h2><div id="dashMatches" class="mt-3"></div></section>
               <section class="rounded-xl border bg-white p-4"><h2 class="font-bold">Transactions by status</h2><div id="dashTransactions" class="mt-3"></div></section>
               <section class="rounded-xl border bg-white p-4"><h2 class="font-bold">Sustainability</h2><div id="dashSustainability" class="mt-3"></div></section>
               <section class="rounded-xl border bg-white p-4 xl:col-span-2"><h2 class="font-bold">Recent notifications</h2><div id="dashNotifications" class="mt-3"></div></section>
             </div>`);
        const query = dateRange();
        const paths = [
            `/industry/analytics/dashboard?${query}`,
            `/industry/analytics/waste?${query}`,
            `/industry/analytics/transactions?${query}`,
            `/industry/analytics/sustainability?${query}`,
            "/waste/inventory?PageNumber=1&PageSize=100",
            "/notifications?PageNumber=1&PageSize=5"
        ];
        const results = await Promise.all([...paths, null].map(path =>
            (path ? api.get(path) : recommendationsForOwnedListings()).then(data => ({ data })).catch(error => ({ error }))));
        const [summary, waste, transactions, sustainability, inventory, notifications, matches] =
            results.map(result => result.data);
        const failures = results.filter(result => result.error).length;
        const dashboardData = summary || {};
        byId("dashboardCards").innerHTML = [
            card("Active plants", dashboardData.activePlants, "Reported by your organization"),
            card("Available waste", `${number(dashboardData.availableWasteQuantity)} tonnes`, `${number(dashboardData.activeInventoryItems)} inventory items`),
            card("Active transactions", dashboardData.activeTransactions, `${number(dashboardData.completedTransactions)} completed`),
            card("Completed transaction value", currency(dashboardData.completedTransactionValue), `${number(dashboardData.unreadNotifications)} unread notifications`)
        ].join("");
        updateCount("transactionCount", dashboardData.activeTransactions || 0);
        updateCount("exchangeCount", Array.isArray(matches) ? matches.length : 0);
        const inventoryItems = itemsOf(inventory);
        byId("dashInventory").innerHTML = `${waste ? `<p class="mb-3 text-xs text-slate-600">Available: ${number(waste.availableQuantity)} · Reserved: ${number(waste.reservedQuantity)} · Total: ${number(waste.totalQuantity)}</p>` : ""}
            ${inventoryItems.length
                ? table(["Waste type", "Plant", "Available", "Status"], inventoryItems.map(item =>
                    `<tr><td class="p-3">${esc(item.wasteTypeName)}</td><td>${esc(item.plantName)}</td><td>${number(item.availableQuantity)} ${esc(item.unitSymbol || item.unitName)}</td><td>${badge(item.status)}</td></tr>`).join(""), "")
                : `<p class="text-sm text-slate-500">${inventory ? "No inventory items are available." : "Inventory data could not be loaded."}</p>`}`;
        byId("dashMatches").innerHTML = Array.isArray(matches) && matches.length
            ? table(["Listing", "Industry", "Distance", "Compatibility"], matches.map(match =>
                `<tr><td class="p-3">${esc(match.listingTitle || match.listingCode)}</td><td>${esc(match.targetIndustryName)}</td><td>${number(match.distanceKm)} km</td><td>${number(match.compatibilityScore)}%</td></tr>`).join(""), "")
            : `<p class="text-sm text-slate-500">${matches ? "No exchange recommendations are available for your published listings." : "Recommendations could not be loaded."}</p>`;
        byId("dashTransactions").innerHTML = transactions && Array.isArray(transactions.countByStatus) && transactions.countByStatus.length
            ? `<ul class="space-y-2">${transactions.countByStatus.map(item => `<li class="flex justify-between border-b pb-2"><span>${esc(item.name)}</span><b>${number(item.value)}</b></li>`).join("")}</ul>`
            : `<p class="text-sm text-slate-500">${transactions ? "No transaction status data is available." : "Transaction analytics could not be loaded."}</p>`;
        byId("dashSustainability").innerHTML = sustainability
            ? `<dl class="grid gap-2 sm:grid-cols-2">${[
                ["Waste recovery", sustainability.wasteRecoveryActual, sustainability.wasteRecoveryTarget],
                ["Carbon reduction", sustainability.carbonReductionActual, sustainability.carbonReductionTarget],
                ["Renewable energy", sustainability.renewableEnergyActual, sustainability.renewableEnergyTarget],
                ["Water recycling", sustainability.waterRecyclingActual, sustainability.waterRecyclingTarget]
            ].map(([label, actual, target]) => `<div class="rounded bg-slate-50 p-3"><dt class="text-xs text-slate-500">${label} (actual / target)</dt><dd class="font-semibold">${number(actual)} / ${number(target)}</dd></div>`).join("")}</dl>`
            : `<p class="text-sm text-slate-500">Sustainability analytics could not be loaded.</p>`;
        const noticeItems = itemsOf(notifications);
        byId("dashNotifications").innerHTML = noticeItems.length
            ? `<ul class="divide-y">${noticeItems.map(item => `<li class="py-2"><b>${esc(item.title)}</b><p class="text-sm text-slate-600">${esc(item.message)}</p></li>`).join("")}</ul>`
            : `<p class="text-sm text-slate-500">${notifications ? "No recent notifications." : "Notifications could not be loaded."}</p>`;
        setStatus(failures ? "Some dashboard information could not be loaded. Unavailable sections are identified below." : "", failures ? "error" : "success");
        document.querySelectorAll("#openWasteModalButton, #quickAddWasteButton").forEach(button => button.remove());
    }

    async function transactionsPage() {
        setPage("Material Exchange Transactions", "Review transactions available to your organization. Creating a transaction requires an accepted exchange agreement.",
            `<div class="mb-4 flex flex-wrap gap-2"><input id="txSearch" class="rounded-lg border px-3 py-2 text-sm" placeholder="Search number or company" aria-label="Search transactions">
              <select id="txStatus" class="rounded-lg border px-3 py-2 text-sm" aria-label="Filter by transaction status"><option value="">All statuses</option></select>
              <button id="txExport" class="rounded-lg border bg-white px-3 py-2 text-sm">Export visible transactions</button></div>
             <div id="txTable"></div><div id="txDetail" class="mt-4"></div>`);
        let transactions = [];
        async function refresh() {
            const response = await api.get("/transactions?PageNumber=1&PageSize=100");
            transactions = itemsOf(response);
            updateCount("transactionCount", response.totalCount ?? transactions.length);
            const statuses = [...new Set(transactions.map(item => item.status).filter(Boolean))];
            byId("txStatus").innerHTML = `<option value="">All statuses</option>` + statuses.map(value => `<option>${esc(value)}</option>`).join("");
            render();
            setStatus(transactions.length ? "" : "No transactions are available.", "success");
        }
        function render() {
            const search = byId("txSearch").value.trim().toLowerCase();
            const status = byId("txStatus").value;
            const visible = transactions.filter(item => (!status || item.status === status) &&
                `${item.transactionNumber} ${item.agreementNumber} ${item.sellerIndustryName} ${item.buyerIndustryName}`.toLowerCase().includes(search));
            byId("txTable").innerHTML = table(["Transaction", "Counterparty", "Quantity", "Total", "Delivery", "Status", "Details"],
                visible.map(item => `<tr><td class="p-3 font-mono">${esc(item.transactionNumber)}</td>
                <td>${esc(item.sellerIndustryName)} / ${esc(item.buyerIndustryName)}</td><td>${number(item.quantity)}</td>
                <td>${currency(item.totalAmount)}</td><td>${esc(dateOnly(item.deliveryDate))}</td><td>${badge(item.status)}</td>
                <td><button class="tx-detail rounded border px-2 py-1" data-id="${esc(item.id)}">View details</button></td></tr>`).join(""),
                visible.length ? "No transactions match these filters." : "No transactions are available.");
            document.querySelectorAll(".tx-detail").forEach(button => button.addEventListener("click", async () => {
                setStatus("Loading transaction details…", "loading");
                const detail = await guarded(() => api.get(`/transactions/${encodeURIComponent(button.dataset.id)}`));
                if (!detail) return;
                byId("txDetail").innerHTML = `<section class="rounded-xl border bg-white p-4" aria-label="Transaction details">
                  <h2 class="font-bold">${esc(detail.transactionNumber)}</h2>
                  <dl class="mt-3 grid gap-2 sm:grid-cols-2">${[
                    ["Status", detail.status], ["Payment terms", detail.paymentTerms], ["Transport responsibility", detail.transportResponsibility],
                    ["Paid", currency(detail.paidAmount)], ["Outstanding", currency(detail.outstandingAmount)], ["Remarks", detail.remarks || "—"]
                  ].map(([label, value]) => `<div><dt class="text-xs text-slate-500">${label}</dt><dd>${esc(value)}</dd></div>`).join("")}</dl>
                  <h3 class="mt-4 font-semibold">Payments</h3>${detail.payments && detail.payments.length ? `<ul>${detail.payments.map(payment => `<li>${esc(payment.paymentReference)} · ${currency(payment.amount)} · ${esc(payment.status)}</li>`).join("")}</ul>` : `<p class="text-sm text-slate-500">No payments returned.</p>`}
                  <h3 class="mt-4 font-semibold">Shipments</h3>${detail.shipments && detail.shipments.length ? `<ul>${detail.shipments.map(shipment => `<li>${esc(shipment.shipmentNumber)} · ${esc(shipment.status)} · ${esc(shipment.vehicleNumber)}</li>`).join("")}</ul>` : `<p class="text-sm text-slate-500">No shipments returned.</p>`}</section>`;
                setStatus("", "success");
            }));
        }
        byId("txSearch").addEventListener("input", render);
        byId("txStatus").addEventListener("change", render);
        byId("txExport").addEventListener("click", () => {
            const search = byId("txSearch").value.trim().toLowerCase();
            const status = byId("txStatus").value;
            const visible = transactions.filter(item => (!status || item.status === status) &&
                `${item.transactionNumber} ${item.agreementNumber} ${item.sellerIndustryName} ${item.buyerIndustryName}`.toLowerCase().includes(search));
            const csv = [["Transaction", "Seller", "Buyer", "Quantity", "Unit price", "Total", "Delivery date", "Status"],
                ...visible.map(item => [item.transactionNumber, item.sellerIndustryName, item.buyerIndustryName, item.quantity, item.pricePerUnit, item.totalAmount, dateOnly(item.deliveryDate), item.status])]
                .map(row => row.map(value => `"${String(value ?? "").replace(/"/g, '""')}"`).join(",")).join("\r\n");
            const link = document.createElement("a");
            link.href = URL.createObjectURL(new Blob(["\uFEFF" + csv], { type: "text/csv;charset=utf-8" }));
            link.download = "circuforge-transactions.csv";
            link.click();
            URL.revokeObjectURL(link.href);
            setStatus("Visible transactions exported.", "success");
        });
        await guarded(refresh);
    }

    async function wastePage() {
        setPage("Waste Management", "Review your waste inventory and create marketplace listings from existing inventory.",
            `<div class="mb-4 flex flex-wrap gap-2"><input id="wasteSearch" class="rounded-lg border px-3 py-2 text-sm" placeholder="Search waste type or plant" aria-label="Search waste inventory">
              <button id="wasteRefresh" class="rounded-lg border bg-white px-3 py-2 text-sm">Refresh</button></div>
             <div id="wasteSummary" class="mb-4 grid gap-3 sm:grid-cols-3"></div><div id="wasteTable"></div>
             <p class="mt-4 text-sm text-slate-600">Adding inventory, editing inventory quantities, deleting listings, changing listing status, and browsing uploaded certificate records are not available through the current industry endpoints.</p>
             <div id="wasteDialogs"></div>`);
        let inventory = [];
        async function refresh() {
            setStatus("Loading waste inventory…", "loading");
            const response = await api.get("/waste/inventory?PageNumber=1&PageSize=100");
            inventory = itemsOf(response);
            byId("wasteSummary").innerHTML = [
                card("Inventory items", inventory.length),
                card("Total quantity", `${number(inventory.reduce((sum, item) => sum + Number(item.quantity || 0), 0))} units`),
                card("Available quantity", `${number(inventory.reduce((sum, item) => sum + Number(item.availableQuantity || 0), 0))} units`)
            ].join("");
            render();
            setStatus(inventory.length ? "" : "No waste inventory is available.", "success");
        }
        function render() {
            const query = byId("wasteSearch").value.trim().toLowerCase();
            const visible = inventory.filter(item => `${item.wasteTypeName} ${item.plantName} ${item.inventoryCode}`.toLowerCase().includes(query));
            byId("wasteTable").innerHTML = table(["Inventory", "Plant", "Quantity", "Reserved", "Available", "Unit price", "Status", "Supported actions"],
                visible.map(item => `<tr><td class="p-3"><b>${esc(item.wasteTypeName)}</b><small class="block text-slate-500">${esc(item.inventoryCode)}</small></td>
                <td>${esc(item.plantName)}</td><td>${number(item.quantity)}</td><td>${number(item.reservedQuantity)}</td>
                <td>${number(item.availableQuantity)}</td><td>${currency(item.pricePerUnit)}</td><td>${badge(item.status)}</td>
                <td><button class="listing-create rounded border px-2 py-1" data-id="${esc(item.id)}">Create listing</button>
                <button class="cert-upload ml-1 rounded border px-2 py-1" data-id="${esc(item.id)}">Upload certificate</button></td></tr>`).join(""),
                visible.length ? "No items match this search." : "No inventory items are available.");
            document.querySelectorAll(".listing-create").forEach(button => button.addEventListener("click", () => listingForm(inventory.find(item => item.id === button.dataset.id))));
            document.querySelectorAll(".cert-upload").forEach(button => button.addEventListener("click", () => certificateForm(inventory.find(item => item.id === button.dataset.id))));
        }
        function dialog(title, formContents, onSubmit) {
            byId("wasteDialogs").innerHTML = `<div class="fixed inset-0 z-[100] flex items-center justify-center bg-black/50 p-4">
              <form id="wasteActionForm" class="max-h-[90vh] w-full max-w-xl overflow-auto rounded-xl bg-white p-5" role="dialog" aria-modal="true" aria-labelledby="wasteDialogTitle">
                <div class="mb-4 flex justify-between"><h2 id="wasteDialogTitle" class="font-bold">${esc(title)}</h2><button type="button" id="wasteDialogClose" aria-label="Close dialog">✕</button></div>
                ${formContents}<div class="mt-4 flex justify-end gap-2"><button type="button" id="wasteDialogCancel" class="rounded border px-3 py-2">Cancel</button><button type="submit" class="rounded bg-emerald-700 px-3 py-2 text-white">Submit</button></div>
              </form></div>`;
            const close = () => { byId("wasteDialogs").innerHTML = ""; };
            byId("wasteDialogClose").onclick = byId("wasteDialogCancel").onclick = close;
            byId("wasteActionForm").onsubmit = async event => {
                event.preventDefault();
                if (!event.currentTarget.reportValidity()) return;
                await onSubmit(new FormData(event.currentTarget), close);
            };
        }
        function listingForm(item) {
            const today = new Date();
            const expiry = new Date(today);
            expiry.setDate(expiry.getDate() + 30);
            const asDate = value => `${value.getFullYear()}-${String(value.getMonth() + 1).padStart(2, "0")}-${String(value.getDate()).padStart(2, "0")}`;
            dialog("Create marketplace listing", `<p class="mb-3 text-sm text-slate-600">${esc(item.wasteTypeName)} · ${esc(item.inventoryCode)} · available ${number(item.availableQuantity)} ${esc(item.unitSymbol || item.unitName)}</p>
              <input type="hidden" name="wasteInventoryId" value="${esc(item.id)}">
              <label class="mb-3 block text-sm">Title<input name="title" required maxlength="200" class="mt-1 w-full rounded border p-2" value="${esc(item.wasteTypeName)}"></label>
              <label class="mb-3 block text-sm">Description<textarea name="description" required class="mt-1 w-full rounded border p-2">${esc(item.description || "")}</textarea></label>
              <label class="mb-3 block text-sm">Available quantity<input name="availableQuantity" type="number" min="0.01" max="${Number(item.availableQuantity) || 0}" step="any" required class="mt-1 w-full rounded border p-2" value="${Number(item.availableQuantity) || ""}"></label>
              <label class="mb-3 block text-sm">Price per unit<input name="pricePerUnit" type="number" min="0" step="any" required class="mt-1 w-full rounded border p-2" value="${Number(item.pricePerUnit) || 0}"></label>
              <label class="mb-3 block text-sm">Minimum order quantity<input name="minimumOrderQuantity" type="number" min="0.01" step="any" required class="mt-1 w-full rounded border p-2" value="1"></label>
              <label class="mb-3 block text-sm">Publish date<input name="publishDate" type="date" required class="mt-1 w-full rounded border p-2" value="${asDate(today)}"></label>
              <label class="mb-3 block text-sm">Expiry date<input name="expiryDate" type="date" required class="mt-1 w-full rounded border p-2" value="${asDate(expiry)}"></label>
              <label class="flex items-center gap-2 text-sm"><input name="publishImmediately" type="checkbox" checked> Publish immediately</label>`,
            async (form, close) => {
                const body = Object.fromEntries(form.entries());
                body.availableQuantity = Number(body.availableQuantity);
                body.pricePerUnit = Number(body.pricePerUnit);
                body.minimumOrderQuantity = Number(body.minimumOrderQuantity);
                body.publishImmediately = form.get("publishImmediately") === "on";
                const result = await guarded(() => api.post("/waste/listings", body));
                if (!result) return;
                close();
                setStatus("Marketplace listing created.", "success");
            });
        }
        function certificateForm(item) {
            dialog("Upload waste certificate", `<p class="mb-3 text-sm text-slate-600">${esc(item.wasteTypeName)} · ${esc(item.inventoryCode)}</p>
              <label class="mb-3 block text-sm">Certificate name<input name="certificateName" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mb-3 block text-sm">Certificate number<input name="certificateNumber" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mb-3 block text-sm">Certificate type<input name="certificateType" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mb-3 block text-sm">Laboratory name<input name="laboratoryName" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mb-3 block text-sm">Issue date<input name="issueDate" type="date" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mb-3 block text-sm">Expiry date (optional)<input name="expiryDate" type="date" class="mt-1 w-full rounded border p-2"></label>
              <label class="mb-3 block text-sm">File<input name="file" type="file" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mb-3 block text-sm">Remarks<textarea name="remarks" class="mt-1 w-full rounded border p-2"></textarea></label>
              <label class="flex items-center gap-2 text-sm"><input name="isBuyerVisible" type="checkbox" value="true" checked> Visible to buyers</label>`,
            async (form, close) => {
                if (!form.has("isBuyerVisible")) form.append("isBuyerVisible", "false");
                const response = await guarded(() => api.request(`/waste/inventories/${encodeURIComponent(item.id)}/certificates`, { method: "POST", body: form }));
                if (!response) return;
                close();
                setStatus("Waste certificate uploaded.", "success");
            });
        }
        byId("wasteSearch").addEventListener("input", render);
        byId("wasteRefresh").addEventListener("click", () => guarded(refresh));
        await guarded(refresh);
    }

    async function marketplacePage() {
        setPage("Raw Material Marketplace", "Browse server listings, save favorites, and send inquiries to listing owners.",
            `<div class="mb-4 flex flex-wrap gap-2"><input id="marketSearch" class="min-w-[220px] flex-1 rounded-lg border px-3 py-2 text-sm" placeholder="Search materials or sellers" aria-label="Search marketplace">
              <select id="marketCategory" class="rounded-lg border px-3 py-2 text-sm" aria-label="Filter by category"><option value="">All categories</option></select>
              <button id="marketRefresh" class="rounded-lg border bg-white px-3 py-2 text-sm">Refresh</button></div>
             <p id="marketCount" class="mb-3 text-sm text-slate-600" aria-live="polite"></p><div id="marketGrid" class="grid gap-4 sm:grid-cols-2 xl:grid-cols-3"></div>
             <div id="marketDialogs"></div>`);
        let listings = [];
        let favoriteIds = new Set();
        let favoritesLoaded = true;
        let currentListing = null;
        async function refresh() {
            setStatus("Loading marketplace listings…", "loading");
            const [browse, favorites] = await Promise.all([
                api.get("/marketplace/listings?PageNumber=1&PageSize=100").then(data => ({ data })).catch(error => ({ error })),
                api.get("/marketplace/favorites").then(data => ({ data })).catch(error => ({ error }))
            ]);
            if (browse.error) throw browse.error;
            listings = itemsOf(browse.data);
            favoritesLoaded = !favorites.error;
            favoriteIds = new Set(itemsOf(favorites.data).map(item => item.listing?.id || item.marketplaceListingId || item.listingId));
            categories();
            render();
            setStatus(listings.length ? "" : "No marketplace listings are available.", "success");
            if (favorites.error) setStatus("Marketplace listings loaded, but favorites could not be loaded.", "error");
        }
        function categories() {
            const values = [...new Set(listings.map(item => item.wasteCategoryName).filter(Boolean))];
            byId("marketCategory").innerHTML = `<option value="">All categories</option>${values.map(value => `<option>${esc(value)}</option>`).join("")}`;
        }
        function render() {
            const q = byId("marketSearch").value.trim().toLowerCase();
            const category = byId("marketCategory").value;
            const visible = listings.filter(item => (!category || item.wasteCategoryName === category) &&
                `${item.title} ${item.wasteTypeName} ${item.sellerIndustryName} ${item.plantName}`.toLowerCase().includes(q));
            byId("marketCount").textContent = `${visible.length} listing${visible.length === 1 ? "" : "s"} shown`;
            byId("marketGrid").innerHTML = visible.length ? visible.map(item => {
                const isOwner = state.profile && item.sellerIndustryId === state.profile.organizationId;
                const actionControls = !state.profile
                    ? `<span class="text-sm text-slate-500">Actions unavailable: organization ownership could not be verified.</span>`
                    : isOwner
                        ? `<span class="text-sm text-slate-500">Your listing</span>`
                        : `<button class="market-inquire flex-1 rounded bg-emerald-700 px-3 py-2 text-sm font-semibold text-white" data-id="${esc(item.id)}">Send inquiry</button>
                           <button class="market-favorite rounded border px-3 py-2 text-sm" data-id="${esc(item.id)}" ${favoriteIds.has(item.id) || !favoritesLoaded ? "disabled" : ""} aria-pressed="${favoriteIds.has(item.id)}">${favoriteIds.has(item.id) ? "Saved" : favoritesLoaded ? "Save favorite" : "Favorites unavailable"}</button>`;
                return `<article class="rounded-xl border bg-white p-4 shadow-sm">
              <div class="flex items-start justify-between gap-2"><div><p class="font-mono text-xs text-slate-500">${esc(item.listingCode)}</p><h2 class="mt-1 font-bold">${esc(item.title)}</h2></div>${badge(item.status)}</div>
              <p class="mt-2 text-sm text-slate-600">${esc(item.wasteTypeName)} · ${esc(item.wasteCategoryName)}</p>
              <dl class="mt-3 grid grid-cols-2 gap-2 text-sm"><div><dt class="text-slate-500">Seller</dt><dd>${esc(item.sellerIndustryName)}</dd></div>
                <div><dt class="text-slate-500">Available</dt><dd>${number(item.availableQuantity)} ${esc(item.unitSymbol || item.unitName)}</dd></div>
                <div><dt class="text-slate-500">Price per unit</dt><dd>${currency(item.pricePerUnit)}</dd></div>
                <div><dt class="text-slate-500">Minimum order</dt><dd>${number(item.minimumOrderQuantity)} ${esc(item.unitSymbol || item.unitName)}</dd></div></dl>
              <div class="mt-4 flex gap-2">${actionControls}</div>
            </article>`;
            }).join("") : `<p class="rounded-xl border bg-white p-8 text-center text-sm text-slate-500 sm:col-span-2 xl:col-span-3">No listings match the selected search.</p>`;
            document.querySelectorAll(".market-inquire").forEach(button => button.onclick = () => inquiryForm(listings.find(item => item.id === button.dataset.id)));
            document.querySelectorAll(".market-favorite").forEach(button => button.onclick = async () => {
                button.disabled = true;
                const result = await guarded(() => api.request(`/marketplace/favorites/${encodeURIComponent(button.dataset.id)}`, { method: "POST" }));
                if (!result) { button.disabled = false; return; }
                favoriteIds.add(button.dataset.id);
                setStatus("Listing saved to favorites.", "success");
                render();
            });
        }
        function inquiryForm(item) {
            currentListing = item;
            byId("marketDialogs").innerHTML = `<div class="fixed inset-0 z-[100] flex items-center justify-center bg-black/50 p-4">
              <form id="inquiryForm" class="w-full max-w-lg rounded-xl bg-white p-5" role="dialog" aria-modal="true" aria-labelledby="inquiryTitle">
                <h2 id="inquiryTitle" class="text-lg font-bold">Inquire about ${esc(item.title)}</h2>
                <label class="mt-4 block text-sm">Requested quantity<input name="requestedQuantity" type="number" min="0.01" max="${Number(item.availableQuantity) || 0}" step="any" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">Offered price per unit (optional)<input name="offeredPricePerUnit" type="number" min="0" step="any" class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">Message<textarea name="message" required class="mt-1 w-full rounded border p-2"></textarea></label>
                <div class="mt-4 flex justify-end gap-2"><button type="button" id="inquiryCancel" class="rounded border px-3 py-2">Cancel</button><button class="rounded bg-emerald-700 px-3 py-2 text-white">Send inquiry</button></div>
              </form></div>`;
            byId("inquiryCancel").onclick = () => { byId("marketDialogs").innerHTML = ""; };
            byId("inquiryForm").onsubmit = async event => {
                event.preventDefault();
                if (!event.currentTarget.reportValidity()) return;
                const form = new FormData(event.currentTarget);
                const body = { message: form.get("message"), requestedQuantity: Number(form.get("requestedQuantity")),
                    offeredPricePerUnit: form.get("offeredPricePerUnit") ? Number(form.get("offeredPricePerUnit")) : null };
                const result = await guarded(() => api.post(`/waste/listings/${encodeURIComponent(currentListing.id)}/inquiries`, body));
                if (!result) return;
                byId("marketDialogs").innerHTML = "";
                setStatus("Inquiry sent to the listing owner.", "success");
            };
        }
        byId("marketSearch").addEventListener("input", render);
        byId("marketCategory").addEventListener("change", render);
        byId("marketRefresh").addEventListener("click", () => guarded(refresh));
        await guarded(refresh);
    }

    async function exchangePage() {
        setPage("Circular Exchange", "Review server recommendations, manage proposals, and create transactions from accepted agreements.",
            `<div class="mb-4 flex gap-2"><button id="exchangeRecommended" class="rounded bg-emerald-700 px-3 py-2 text-sm text-white">Recommendations</button>
              <button id="exchangeProposals" class="rounded border bg-white px-3 py-2 text-sm">Proposals</button>
              <button id="exchangeRefresh" class="ml-auto rounded border bg-white px-3 py-2 text-sm">Refresh</button></div>
             <div id="exchangeContent"></div><div id="exchangeDialogs"></div>`);
        let matches = [];
        let proposals = [];
        let selectedMatch = null;
        let mode = "matches";
        async function refresh() {
            setStatus("Loading exchange data…", "loading");
            const results = await Promise.all([
                recommendationsForOwnedListings().then(data => ({ data })).catch(error => ({ error })),
                api.get("/exchange/proposals").then(data => ({ data })).catch(error => ({ error }))
            ]);
            if (results[0].error) throw results[0].error;
            matches = Array.isArray(results[0].data) ? results[0].data : [];
            proposals = Array.isArray(results[1].data) ? results[1].data : [];
            updateCount("exchangeCount", proposals.length);
            render();
            setStatus(results.slice(1).some(result => result.error) ? "Recommendations loaded; proposal data could not be loaded." : "", results.slice(1).some(result => result.error) ? "error" : "success");
        }
        function render() {
            byId("exchangeRecommended").className = mode === "matches" ? "rounded bg-emerald-700 px-3 py-2 text-sm text-white" : "rounded border bg-white px-3 py-2 text-sm";
            byId("exchangeProposals").className = mode === "proposals" ? "rounded bg-emerald-700 px-3 py-2 text-sm text-white" : "rounded border bg-white px-3 py-2 text-sm";
            if (mode === "matches") {
                byId("exchangeContent").innerHTML = matches.length ? `<div class="grid gap-4 md:grid-cols-2">${matches.map(match => `<article class="rounded-xl border bg-white p-4">
                  <p class="font-mono text-xs text-slate-500">${esc(match.listingCode)}</p><h2 class="mt-1 font-bold">${esc(match.listingTitle)}</h2>
                  <p class="text-sm">${esc(match.targetIndustryName)}</p><p class="mt-2 text-sm text-slate-600">${esc(match.recommendationReason)}</p>
                  <dl class="mt-3 grid grid-cols-2 gap-2 text-sm"><div><dt class="text-slate-500">Compatibility</dt><dd>${number(match.compatibilityScore)}%</dd></div>
                  <div><dt class="text-slate-500">Distance</dt><dd>${number(match.distanceKm)} km</dd></div><div><dt class="text-slate-500">Transport estimate</dt><dd>${currency(match.estimatedTransportCost)}</dd></div>
                  <div><dt class="text-slate-500">Carbon reduction</dt><dd>${match.estimatedCarbonReduction == null ? "—" : `${number(match.estimatedCarbonReduction)} t`}</dd></div></dl>
                  <div class="mt-4"><button class="exchange-propose w-full rounded bg-emerald-700 px-3 py-2 text-sm text-white" data-id="${esc(match.matchId)}">Send proposal</button></div>
                </article>`).join("")}</div>` : `<p class="rounded-xl border bg-white p-8 text-center text-sm text-slate-500">No recommendations are available.</p>`;
                document.querySelectorAll(".exchange-propose").forEach(button => button.onclick = () => proposalForm(matches.find(item => item.matchId === button.dataset.id)));
            } else {
                byId("exchangeContent").innerHTML = proposals.length ? table(["Proposal", "Seller", "Buyer", "Quantity", "Total", "Delivery", "Status", "Actions"],
                    proposals.map(proposal => `<tr><td class="p-3 font-mono">${esc(proposal.id)}</td><td>${esc(proposal.sellerIndustryName)}</td><td>${esc(proposal.buyerIndustryName)}</td>
                    <td>${number(proposal.proposedQuantity)}</td><td>${currency(proposal.proposedTotalAmount)}</td><td>${esc(dateOnly(proposal.proposedDeliveryDate))}</td><td>${badge(proposal.status)}</td>
                    <td class="space-x-1">${/^pending$/i.test(proposal.status) ? `<button class="proposal-respond rounded border px-2 py-1" data-id="${esc(proposal.id)}" data-action="Accept">Accept</button><button class="proposal-respond rounded border px-2 py-1" data-id="${esc(proposal.id)}" data-action="Reject">Reject</button>` : ""}
                    ${/accepted/i.test(proposal.status) ? `<button class="proposal-agreement rounded border px-2 py-1" data-id="${esc(proposal.id)}" data-agreement="${esc(proposal.agreementId || "")}">${proposal.agreementId ? "Create transaction" : "Create agreement"}</button>` : ""}</td></tr>`).join(""), "No proposals are available.") : `<p class="rounded-xl border bg-white p-8 text-center text-sm text-slate-500">No proposals are available.</p>`;
                document.querySelectorAll(".proposal-respond").forEach(button => button.onclick = async () => {
                    const result = await guarded(() => api.post(`/exchange/proposals/${encodeURIComponent(button.dataset.id)}/respond`, { action: button.dataset.action }));
                    if (!result) return;
                    await guarded(refresh);
                    setStatus(`Proposal ${button.dataset.action === "Accept" ? "accepted" : "rejected"} successfully.`, "success");
                });
                document.querySelectorAll(".proposal-agreement").forEach(button => button.onclick = async () => {
                    let agreementId = button.dataset.agreement;
                    if (!agreementId) {
                        const agreement = await guarded(() => api.request(`/exchange/proposals/${encodeURIComponent(button.dataset.id)}/agreement`, { method: "POST" }));
                        if (!agreement) return;
                        agreementId = agreement.id;
                    }
                    transactionForm(agreementId);
                });
            }
        }
        function proposalForm(match) {
            if (!match) return;
            selectedMatch = match;
            const delivery = new Date(); delivery.setDate(delivery.getDate() + 7);
            const expiry = new Date(delivery); expiry.setDate(expiry.getDate() + 7);
            const date = value => `${value.getFullYear()}-${String(value.getMonth() + 1).padStart(2, "0")}-${String(value.getDate()).padStart(2, "0")}`;
            byId("exchangeDialogs").innerHTML = `<div class="fixed inset-0 z-[100] flex items-center justify-center bg-black/50 p-4"><form id="proposalForm" class="max-h-[90vh] w-full max-w-xl overflow-auto rounded-xl bg-white p-5" role="dialog" aria-modal="true" aria-labelledby="proposalTitle">
              <h2 id="proposalTitle" class="text-lg font-bold">Send proposal to ${esc(match.targetIndustryName)}</h2>
              <label class="mt-3 block text-sm">Proposed quantity<input name="proposedQuantity" type="number" min="0.01" step="any" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mt-3 block text-sm">Price per unit<input name="proposedPricePerUnit" type="number" min="0.01" step="any" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mt-3 block text-sm">Delivery date<input name="proposedDeliveryDate" type="date" required value="${date(delivery)}" class="mt-1 w-full rounded border p-2"></label>
              <label class="mt-3 block text-sm">Payment terms<input name="paymentTerms" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mt-3 block text-sm">Transport responsibility<input name="transportResponsibility" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mt-3 block text-sm">Expiry date<input name="expiryDate" type="date" required value="${date(expiry)}" class="mt-1 w-full rounded border p-2"></label>
              <label class="mt-3 block text-sm">Notes<textarea name="notes" class="mt-1 w-full rounded border p-2"></textarea></label>
              <div class="mt-4 flex justify-end gap-2"><button type="button" id="proposalCancel" class="rounded border px-3 py-2">Cancel</button><button class="rounded bg-emerald-700 px-3 py-2 text-white">Send proposal</button></div>
            </form></div>`;
            byId("proposalCancel").onclick = () => { byId("exchangeDialogs").innerHTML = ""; };
            byId("proposalForm").onsubmit = async event => {
                event.preventDefault();
                if (!event.currentTarget.reportValidity()) return;
                const values = Object.fromEntries(new FormData(event.currentTarget).entries());
                values.proposedQuantity = Number(values.proposedQuantity);
                values.proposedPricePerUnit = Number(values.proposedPricePerUnit);
                const result = await guarded(() => api.post(`/exchange/matches/${encodeURIComponent(selectedMatch.matchId)}/proposals`, values));
                if (!result) return;
                byId("exchangeDialogs").innerHTML = "";
                mode = "proposals";
                await guarded(refresh);
                setStatus("Exchange proposal sent.", "success");
            };
        }
        function transactionForm(agreementId) {
            byId("exchangeDialogs").innerHTML = `<div class="fixed inset-0 z-[100] flex items-center justify-center bg-black/50 p-4"><form id="agreementTransactionForm" class="w-full max-w-lg rounded-xl bg-white p-5" role="dialog" aria-modal="true" aria-labelledby="agreementTransactionTitle">
              <h2 id="agreementTransactionTitle" class="text-lg font-bold">Create transaction from agreement</h2>
              <label class="mt-3 block text-sm">Quantity<input name="quantity" type="number" min="0.01" step="any" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mt-3 block text-sm">Delivery date<input name="deliveryDate" type="date" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mt-3 block text-sm">Remarks<textarea name="remarks" class="mt-1 w-full rounded border p-2"></textarea></label>
              <div class="mt-4 flex justify-end gap-2"><button type="button" id="agreementCancel" class="rounded border px-3 py-2">Cancel</button><button class="rounded bg-emerald-700 px-3 py-2 text-white">Create transaction</button></div></form></div>`;
            byId("agreementCancel").onclick = () => { byId("exchangeDialogs").innerHTML = ""; };
            byId("agreementTransactionForm").onsubmit = async event => {
                event.preventDefault();
                if (!event.currentTarget.reportValidity()) return;
                const values = Object.fromEntries(new FormData(event.currentTarget).entries());
                values.quantity = Number(values.quantity);
                const result = await guarded(() => api.post(`/transactions/from-agreement/${encodeURIComponent(agreementId)}`, values));
                if (!result) return;
                byId("exchangeDialogs").innerHTML = "";
                setStatus(`Transaction ${result.transactionNumber || ""} created from the accepted agreement.`, "success");
            };
        }
        byId("exchangeRecommended").onclick = () => { mode = "matches"; render(); };
        byId("exchangeProposals").onclick = () => { mode = "proposals"; render(); };
        byId("exchangeRefresh").onclick = () => guarded(refresh);
        await guarded(refresh);
    }

    async function profilePage() {
        setPage("Company & Plant Profile", "Update editable organization details and manage plants supported by the industry API.",
            `<div id="profileContent"></div>`);
        const [profileResult, plantsResult, documentsResult] = await Promise.all([
            api.get("/industry/profile").then(data => ({ data })).catch(error => ({ error })),
            api.get("/industry/plants").then(data => ({ data })).catch(error => ({ error })),
            api.get("/industry/documents").then(data => ({ data })).catch(error => ({ error }))
        ]);
        if (profileResult.error) {
            setStatus(errorText(profileResult.error), "error");
            byId("profileContent").innerHTML = `<p class="rounded-xl border bg-white p-5">Company profile could not be loaded.</p>`;
            return;
        }
        const profile = profileResult.data;
        const plants = itemsOf(plantsResult.data);
        const documents = Array.isArray(documentsResult.data) ? documentsResult.data : [];
        byId("profileContent").innerHTML = `<section class="mb-5 grid gap-4 lg:grid-cols-2">
          <article class="rounded-xl border bg-white p-5"><h2 class="text-lg font-bold">${esc(profile.companyName)}</h2>
            <p class="text-sm text-slate-600">${esc(profile.sectorName)} · ${esc(profile.status)}</p>
            <dl class="mt-4 grid gap-2 text-sm sm:grid-cols-2">${[
                ["Registration ID", profile.registrationId], ["GSTIN", profile.gstin], ["CIN", profile.cin],
                ["Founded", profile.foundedYear], ["Email", profile.email], ["Phone", profile.phone]
            ].map(([label, value]) => `<div><dt class="text-xs text-slate-500">${label}</dt><dd>${esc(value || "—")}</dd></div>`).join("")}</dl>
          </article>
          <article class="rounded-xl border bg-white p-5"><h2 class="font-bold">Editable company profile</h2>
            <form id="profileForm" class="mt-3 grid gap-3 sm:grid-cols-2">
              <label class="text-sm">Company name<input name="companyName" required value="${esc(profile.companyName)}" class="mt-1 w-full rounded border p-2"></label>
              <label class="text-sm">Email<input name="email" type="email" required value="${esc(profile.email)}" class="mt-1 w-full rounded border p-2"></label>
              <label class="text-sm">Phone<input name="phone" required value="${esc(profile.phone)}" class="mt-1 w-full rounded border p-2"></label>
              <label class="text-sm">Website<input name="website" type="url" value="${esc(profile.website)}" class="mt-1 w-full rounded border p-2"></label>
              <label class="text-sm sm:col-span-2">Registered address<textarea name="registeredAddress" required class="mt-1 w-full rounded border p-2">${esc(profile.registeredAddress)}</textarea></label>
              <label class="text-sm">Employee count<input name="employeeCount" type="number" min="0" required value="${Number(profile.employeeCount) || 0}" class="mt-1 w-full rounded border p-2"></label>
              <label class="text-sm">Logo URL<input name="logoUrl" type="url" value="${esc(profile.logoUrl)}" class="mt-1 w-full rounded border p-2"></label>
              <button class="rounded bg-emerald-700 px-3 py-2 text-sm font-semibold text-white sm:col-span-2">Save company profile</button>
            </form>
          </article>
        </section>
        <section class="rounded-xl border bg-white p-5"><div class="flex flex-wrap items-center justify-between gap-3"><div><h2 class="font-bold">Plants and facilities</h2><p class="text-sm text-slate-600">${plants.length} plant records returned</p></div><button id="addPlant" class="rounded bg-emerald-700 px-3 py-2 text-sm text-white">Add plant</button></div>
          <div id="plantsList" class="mt-4 grid gap-3 md:grid-cols-2">${plants.map(plant => `<article class="rounded-lg border p-4"><h3 class="font-semibold">${esc(plant.name)}</h3><p class="text-sm text-slate-600">${esc(plant.plantType)} · ${esc(plant.status)}</p><p class="mt-2 text-sm">${esc(plant.address)}</p><p class="mt-2 text-xs text-slate-500">${esc(plant.plantCode)} · annual capacity ${number(plant.annualCapacity)}</p></article>`).join("") || `<p class="text-sm text-slate-500">No plants are registered.</p>`}</div>
        </section><section class="mt-4 rounded-xl border bg-white p-5"><div class="mb-4"><h2 class="text-lg font-bold text-slate-900">ESG performance</h2><p class="mt-1 text-sm text-slate-600">Actual sustainability metrics compared with your organization’s targets.</p></div>${esgProfileMarkup(profile.esgProfile)}</section>
        <section class="mt-4 rounded-xl border bg-white p-5"><div class="flex flex-wrap items-center justify-between gap-3"><div><h2 class="font-bold">Company documents and certificates</h2><p class="text-sm text-slate-600">Documents uploaded for this industry.</p></div><button id="uploadIndustryDocument" class="rounded bg-emerald-700 px-3 py-2 text-sm text-white">Upload document</button></div>
          <div class="mt-4">${table(["Document", "Type", "Expiry", "Status", "Actions"], documents.map(document => `<tr><td class="p-3"><b>${esc(document.documentName)}</b><small class="block text-slate-500">${esc(document.fileType)} · ${number(document.fileSize)} bytes</small></td>
            <td>${esc(document.documentType)}</td><td>${esc(dateOnly(document.expiryDate) || "—")}</td><td>${badge(document.status)}</td><td class="space-x-1"><button class="document-download rounded border px-2 py-1" data-id="${esc(document.id)}" data-name="${esc(document.documentName)}">Download</button><button class="document-delete rounded border px-2 py-1 text-red-700" data-id="${esc(document.id)}">Delete</button></td></tr>`).join(""), "No company documents are available.")}</div>
        </section><p class="mt-4 text-sm text-slate-600">Contact management is not available through a matching industry contact endpoint.</p>
        <button id="downloadProfile" class="mt-4 rounded border bg-white px-3 py-2 text-sm">Download current profile data</button>
        <div id="profileDialog"></div>`;
        byId("profileForm").onsubmit = async event => {
            event.preventDefault();
            if (!event.currentTarget.reportValidity()) return;
            const values = Object.fromEntries(new FormData(event.currentTarget).entries());
            values.employeeCount = Number(values.employeeCount);
            values.website = values.website || null;
            values.logoUrl = values.logoUrl || null;
            const updated = await guarded(() => api.put("/industry/profile", values));
            if (!updated) return;
            await profilePage();
            setStatus("Company profile updated.", "success");
        };
        byId("downloadProfile").onclick = () => {
            const link = document.createElement("a");
            link.href = URL.createObjectURL(new Blob([JSON.stringify({ profile, plants }, null, 2)], { type: "application/json" }));
            link.download = "circuforge-industry-profile.json";
            link.click();
            URL.revokeObjectURL(link.href);
            setStatus("Current profile data downloaded.", "success");
        };
        byId("uploadIndustryDocument").onclick = () => {
            byId("profileDialog").innerHTML = `<div class="fixed inset-0 z-[100] flex items-center justify-center bg-black/50 p-4"><form id="industryDocumentForm" class="w-full max-w-lg rounded-xl bg-white p-5" role="dialog" aria-modal="true" aria-labelledby="industryDocumentTitle">
              <h2 id="industryDocumentTitle" class="text-lg font-bold">Upload company document</h2>
              <label class="mt-3 block text-sm">Document name<input name="documentName" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mt-3 block text-sm">Document type<input name="documentType" required class="mt-1 w-full rounded border p-2"></label>
              <label class="mt-3 block text-sm">Expiry date (optional)<input name="expiryDate" type="date" class="mt-1 w-full rounded border p-2"></label>
              <label class="mt-3 block text-sm">File<input name="file" type="file" required class="mt-1 w-full rounded border p-2"></label>
              <div class="mt-4 flex justify-end gap-2"><button type="button" id="documentCancel" class="rounded border px-3 py-2">Cancel</button><button class="rounded bg-emerald-700 px-3 py-2 text-white">Upload</button></div></form></div>`;
            byId("documentCancel").onclick = () => { byId("profileDialog").innerHTML = ""; };
            byId("industryDocumentForm").onsubmit = async event => {
                event.preventDefault();
                if (!event.currentTarget.reportValidity()) return;
                const form = new FormData(event.currentTarget);
                if (!form.get("expiryDate")) form.delete("expiryDate");
                const uploaded = await guarded(() => api.request("/industry/documents", { method: "POST", body: form }));
                if (!uploaded) return;
                await profilePage();
                setStatus("Company document uploaded.", "success");
            };
        };
        document.querySelectorAll(".document-download").forEach(button => button.onclick = async () => {
            const file = await guarded(() => api.get(`/industry/documents/${encodeURIComponent(button.dataset.id)}/download`));
            if (!file) return;
            const link = document.createElement("a");
            link.href = URL.createObjectURL(file);
            link.download = button.dataset.name || "industry-document";
            link.click();
            URL.revokeObjectURL(link.href);
            setStatus("Company document downloaded.", "success");
        });
        document.querySelectorAll(".document-delete").forEach(button => button.onclick = async () => {
            if (!window.confirm("Delete this company document?")) return;
            try {
                await api.delete(`/industry/documents/${encodeURIComponent(button.dataset.id)}`);
                await profilePage();
                setStatus("Company document deleted.", "success");
            } catch (error) {
                setStatus(errorText(error), "error");
            }
        });
        byId("addPlant").onclick = () => {
            byId("profileDialog").innerHTML = `<div class="fixed inset-0 z-[100] flex items-center justify-center bg-black/50 p-4"><form id="plantForm" class="max-h-[90vh] w-full max-w-lg overflow-auto rounded-xl bg-white p-5" role="dialog" aria-modal="true" aria-labelledby="plantTitle">
              <h2 id="plantTitle" class="text-lg font-bold">Add plant</h2>${[
                ["name", "Plant name", "text"], ["plantCode", "Plant code", "text"], ["plantType", "Plant type", "text"],
                ["address", "Address", "text"], ["annualCapacity", "Annual capacity", "number"], ["employeeCount", "Employee count", "number"]
            ].map(([name, label, type]) => `<label class="mt-3 block text-sm">${label}<input name="${name}" type="${type}" ${name === "annualCapacity" ? 'min="0.01" step="any"' : name === "employeeCount" ? 'min="0" step="1"' : ""} required class="mt-1 w-full rounded border p-2"></label>`).join("")}
              <label class="mt-3 flex items-center gap-2 text-sm"><input name="isPrimary" type="checkbox"> Primary plant</label>
              <div class="mt-4 flex justify-end gap-2"><button type="button" id="plantCancel" class="rounded border px-3 py-2">Cancel</button><button class="rounded bg-emerald-700 px-3 py-2 text-white">Create plant</button></div></form></div>`;
            byId("plantCancel").onclick = () => { byId("profileDialog").innerHTML = ""; };
            byId("plantForm").onsubmit = async event => {
                event.preventDefault();
                if (!event.currentTarget.reportValidity()) return;
                const values = Object.fromEntries(new FormData(event.currentTarget).entries());
                values.annualCapacity = Number(values.annualCapacity);
                values.employeeCount = Number(values.employeeCount);
                values.isPrimary = new FormData(event.currentTarget).get("isPrimary") === "on";
                const result = await guarded(() => api.post("/industry/plants", values));
                if (!result) return;
                byId("profileDialog").innerHTML = "";
                await profilePage();
                setStatus("Plant created.", "success");
            };
        };
        const secondaryErrors = [plantsResult, documentsResult].filter(result => result.error).map(result => errorText(result.error));
        setStatus(secondaryErrors.length ? `Company profile loaded, but some related data could not be loaded: ${secondaryErrors.join(" ")}` : "", secondaryErrors.length ? "error" : "success");
    }

    async function notificationsPage() {
        setPage("Notifications", "Read and manage notification preferences supported by the current account.",
            `<div class="mb-4 flex flex-wrap gap-2"><input id="noticeSearch" class="min-w-[220px] flex-1 rounded-lg border px-3 py-2 text-sm" placeholder="Search notifications" aria-label="Search notifications">
              <select id="noticeFilter" class="rounded-lg border px-3 py-2 text-sm" aria-label="Filter notifications"><option value="all">All notifications</option><option value="unread">Unread</option><option value="read">Read</option></select>
              <button id="markAllNotices" class="rounded bg-emerald-700 px-3 py-2 text-sm text-white">Mark all read</button>
              <button id="noticePreferences" class="rounded border bg-white px-3 py-2 text-sm">Preferences</button></div>
             <p id="noticeCounts" class="mb-3 text-sm text-slate-600"></p><div id="noticeList" class="divide-y rounded-xl border bg-white"></div><div id="noticeDialogs"></div>`);
        let notifications = [];
        let preferences = [];
        let unreadCount = 0;
        async function refresh() {
            setStatus("Loading notifications…", "loading");
            const [listResult, preferencesResult] = await Promise.all([
                api.get("/notifications?PageNumber=1&PageSize=100").then(data => ({ data })).catch(error => ({ error })),
                api.get("/notifications/preferences").then(data => ({ data })).catch(error => ({ error }))
            ]);
            if (listResult.error) throw listResult.error;
            notifications = itemsOf(listResult.data);
            unreadCount = Number(listResult.data.unreadCount) || 0;
            preferences = Array.isArray(preferencesResult.data) ? preferencesResult.data : [];
            render();
            setStatus(preferencesResult.error ? "Notifications loaded; preferences could not be loaded." : "", preferencesResult.error ? "error" : "success");
        }
        function render() {
            const query = byId("noticeSearch").value.trim().toLowerCase();
            const filter = byId("noticeFilter").value;
            const visible = notifications.filter(item => (!query || `${item.title} ${item.message} ${item.category} ${item.notificationNumber}`.toLowerCase().includes(query)) &&
                (filter === "all" || filter === "unread" && !item.isRead || filter === "read" && item.isRead));
            byId("noticeCounts").textContent = `${notifications.length} notifications loaded · ${unreadCount} unread`;
            byId("noticeList").innerHTML = visible.length ? visible.map(item => `<article class="flex flex-wrap items-start justify-between gap-3 p-4 ${item.isRead ? "" : "bg-emerald-50"}">
              <div class="min-w-0 flex-1"><div class="flex flex-wrap gap-2"><h2 class="font-semibold">${esc(item.title)}</h2>${badge(item.priority)}<span class="rounded-full bg-slate-100 px-2 py-1 text-xs">${esc(item.category)}</span></div>
              <p class="mt-1 text-sm text-slate-700">${esc(item.message)}</p><p class="mt-2 text-xs text-slate-500">${esc(item.notificationNumber)} · ${esc(new Date(item.createdAt).toLocaleString())}</p></div>
              ${item.isRead ? "" : `<button class="notice-read rounded border px-3 py-2 text-sm" data-id="${esc(item.id)}">Mark read</button>`}</article>`).join("") : `<p class="p-10 text-center text-sm text-slate-500">${notifications.length ? "No notifications match this filter." : "No notifications were returned."}</p>`;
            document.querySelectorAll(".notice-read").forEach(button => button.onclick = async () => {
                const result = await guarded(() => api.request(`/notifications/${encodeURIComponent(button.dataset.id)}/read`, { method: "PATCH" }));
                if (!result) return;
                await guarded(refresh);
                setStatus("Notification marked as read.", "success");
            });
        }
        byId("noticeSearch").addEventListener("input", render);
        byId("noticeFilter").addEventListener("change", render);
        byId("markAllNotices").onclick = async () => {
            const result = await guarded(() => api.request("/notifications/read-all", { method: "PATCH" }));
            if (!result) return;
            await guarded(refresh);
            setStatus("All notifications marked as read.", "success");
        };
        byId("noticePreferences").onclick = () => {
            byId("noticeDialogs").innerHTML = `<div class="fixed inset-0 z-[100] flex items-center justify-center bg-black/50 p-4"><form id="preferencesForm" class="max-h-[90vh] w-full max-w-2xl overflow-auto rounded-xl bg-white p-5" role="dialog" aria-modal="true" aria-labelledby="preferencesTitle">
              <h2 id="preferencesTitle" class="text-lg font-bold">Notification preferences</h2><div class="mt-4 space-y-3">${preferences.length ? preferences.map((preference, index) => `<fieldset class="rounded border p-3"><legend class="px-1 font-semibold">${esc(preference.notificationType)}</legend>
              <input type="hidden" name="type-${index}" value="${esc(preference.notificationType)}">
              <div class="mt-2 grid gap-2 sm:grid-cols-3">${[
                ["inAppEnabled", "In app"], ["emailEnabled", "Email"], ["smsEnabled", "SMS"], ["pushEnabled", "Push"], ["teamsEnabled", "Teams"], ["isEnabled", "Enabled"]
            ].map(([key, label]) => `<label class="flex items-center gap-2 text-sm"><input type="checkbox" name="${key}-${index}" ${preference[key] ? "checked" : ""}>${label}</label>`).join("")}</div>
              <label class="mt-2 block text-sm">Minimum priority<select name="priority-${index}" class="mt-1 rounded border p-2"><option ${preference.minimumPriority === "Low" ? "selected" : ""}>Low</option><option ${preference.minimumPriority === "Normal" ? "selected" : ""}>Normal</option><option ${preference.minimumPriority === "High" ? "selected" : ""}>High</option><option ${preference.minimumPriority === "Critical" ? "selected" : ""}>Critical</option></select></label></fieldset>`).join("") : `<p class="text-sm text-slate-600">The backend returned no preference records.</p>`}</div>
              <div class="mt-4 flex justify-end gap-2"><button type="button" id="preferencesCancel" class="rounded border px-3 py-2">Close</button>${preferences.length ? `<button class="rounded bg-emerald-700 px-3 py-2 text-white">Save preferences</button>` : ""}</div></form></div>`;
            byId("preferencesCancel").onclick = () => { byId("noticeDialogs").innerHTML = ""; };
            const form = byId("preferencesForm");
            if (!form) return;
            form.onsubmit = async event => {
                event.preventDefault();
                const data = new FormData(event.currentTarget);
                const body = { preferences: preferences.map((preference, index) => ({
                    notificationType: data.get(`type-${index}`),
                    inAppEnabled: data.has(`inAppEnabled-${index}`),
                    emailEnabled: data.has(`emailEnabled-${index}`),
                    smsEnabled: data.has(`smsEnabled-${index}`),
                    pushEnabled: data.has(`pushEnabled-${index}`),
                    teamsEnabled: data.has(`teamsEnabled-${index}`),
                    minimumPriority: data.get(`priority-${index}`),
                    isEnabled: data.has(`isEnabled-${index}`)
                })) };
                const updated = await guarded(() => api.put("/notifications/preferences", body));
                if (!updated) return;
                byId("noticeDialogs").innerHTML = "";
                await guarded(refresh);
                setStatus("Notification preferences updated.", "success");
            };
        };
        await guarded(refresh);
    }

    async function compliancePage() {
        setPage("Compliance & Sustainability", "Review compliance submissions, certificates, corrective actions, and sustainability metrics from the backend.",
            `<div class="mb-4 flex flex-wrap gap-2"><button class="compliance-tab rounded bg-emerald-700 px-3 py-2 text-sm text-white" data-tab="submissions">Submissions</button>
              <button class="compliance-tab rounded border bg-white px-3 py-2 text-sm" data-tab="certificates">Certificates</button>
              <button class="compliance-tab rounded border bg-white px-3 py-2 text-sm" data-tab="actions">Corrective actions</button>
              <button class="compliance-tab rounded border bg-white px-3 py-2 text-sm" data-tab="sustainability">Sustainability</button>
              <button id="complianceRefresh" class="ml-auto rounded border bg-white px-3 py-2 text-sm">Refresh</button>
              <button id="createSubmission" class="rounded bg-emerald-700 px-3 py-2 text-sm text-white">New submission</button>
              <button id="createCertificate" class="rounded border bg-white px-3 py-2 text-sm">Add certificate</button></div>
             <div id="complianceContent"></div><div id="complianceDialogs"></div>`);
        let submissions = [], certificates = [], actions = [], sustainability = null, selectedTab = "submissions";
        async function refresh() {
            setStatus("Loading compliance data…", "loading");
            const [submissionResult, certificateResult, actionResult, sustainabilityResult] = await Promise.all([
                api.get("/compliance/submissions?PageNumber=1&PageSize=100").then(data => ({ data })).catch(error => ({ error })),
                api.get("/compliance/certificates?PageNumber=1&PageSize=100").then(data => ({ data })).catch(error => ({ error })),
                api.get("/compliance/corrective-actions?PageNumber=1&PageSize=100").then(data => ({ data })).catch(error => ({ error })),
                api.get(`/industry/analytics/sustainability?${dateRange()}`).then(data => ({ data })).catch(error => ({ error }))
            ]);
            submissions = itemsOf(submissionResult.data);
            certificates = itemsOf(certificateResult.data);
            actions = itemsOf(actionResult.data);
            sustainability = sustainabilityResult.data || null;
            render();
            const failures = [submissionResult, certificateResult, actionResult, sustainabilityResult].filter(result => result.error);
            setStatus(failures.length ? `Some compliance information could not be loaded: ${failures.map(result => errorText(result.error)).join(" ")}` : "", failures.length ? "error" : "success");
        }
        function render() {
            document.querySelectorAll(".compliance-tab").forEach(button => {
                const active = button.dataset.tab === selectedTab;
                button.className = `compliance-tab rounded px-3 py-2 text-sm ${active ? "bg-emerald-700 text-white" : "border bg-white"}`;
            });
            if (selectedTab === "submissions") {
                byId("complianceContent").innerHTML = table(["Submission", "Type", "Reporting period", "Submitted", "Status", "Actions"],
                    submissions.map(item => `<tr><td class="p-3"><b>${esc(item.submissionTitle)}</b><small class="block text-slate-500">${esc(item.submissionNumber)}</small></td>
                    <td>${esc(item.submissionType)}</td><td>${esc(dateOnly(item.reportingPeriodStart))} – ${esc(dateOnly(item.reportingPeriodEnd))}</td><td>${esc(new Date(item.submittedAt).toLocaleDateString())}</td>
                    <td>${badge(item.status)}</td><td><button class="submission-detail rounded border px-2 py-1" data-id="${esc(item.id)}">Details</button></td></tr>`).join(""), "No compliance submissions are available.");
                document.querySelectorAll(".submission-detail").forEach(button => button.onclick = async () => {
                    const detail = await guarded(() => api.get(`/compliance/submissions/${encodeURIComponent(button.dataset.id)}`));
                    if (!detail) return;
                    byId("complianceDialogs").innerHTML = `<div class="fixed inset-0 z-[100] flex items-center justify-center bg-black/50 p-4"><section class="max-h-[90vh] w-full max-w-xl overflow-auto rounded-xl bg-white p-5" role="dialog" aria-modal="true" aria-labelledby="submissionDetailTitle">
                      <h2 id="submissionDetailTitle" class="text-lg font-bold">${esc(detail.submissionTitle)}</h2><p class="mt-2 text-sm">${esc(detail.submissionType)} · ${badge(detail.status)}</p><p class="mt-2 text-sm">${esc(detail.remarks)}</p>
                      <p class="mt-2 text-sm">File URL: ${esc(detail.fileUrl)}</p><button id="detailClose" class="mt-4 rounded border px-3 py-2">Close</button></section></div>`;
                    byId("detailClose").onclick = () => { byId("complianceDialogs").innerHTML = ""; };
                });
            } else if (selectedTab === "certificates") {
                byId("complianceContent").innerHTML = table(["Certificate", "Number", "Authority", "Type", "Issue", "Expiry", "Status"],
                    certificates.map(item => `<tr><td class="p-3">${esc(item.certificateName)}</td><td>${esc(item.certificateNumber)}</td><td>${esc(item.issuingAuthority)}</td><td>${esc(item.certificateType)}</td><td>${esc(dateOnly(item.issueDate))}</td><td>${esc(dateOnly(item.expiryDate))}</td><td>${badge(item.status)}</td></tr>`).join(""), "No compliance certificates are available.");
            } else if (selectedTab === "actions") {
                byId("complianceContent").innerHTML = table(["Action", "Due date", "Severity", "Status", "Resolution"],
                    actions.map(item => `<tr><td class="p-3"><b>${esc(item.title)}</b><small class="block text-slate-500">${esc(item.actionNumber)}</small></td><td>${esc(dateOnly(item.dueDate))}</td><td>${esc(item.severity)}</td><td>${badge(item.status)}</td>
                    <td>${/closed|resolved|completed/i.test(item.status) ? esc(item.resolutionNotes || "—") : `<button class="resolve-action rounded border px-2 py-1" data-id="${esc(item.id)}">Submit resolution</button>`}</td></tr>`).join(""), "No corrective actions are available.");
                document.querySelectorAll(".resolve-action").forEach(button => button.onclick = () => resolutionForm(button.dataset.id));
            } else {
                byId("complianceContent").innerHTML = sustainability ? `<div class="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">${[
                    ["Waste recovery", sustainability.wasteRecoveryActual, sustainability.wasteRecoveryTarget],
                    ["Carbon reduction", sustainability.carbonReductionActual, sustainability.carbonReductionTarget],
                    ["Renewable energy", sustainability.renewableEnergyActual, sustainability.renewableEnergyTarget],
                    ["Water recycling", sustainability.waterRecyclingActual, sustainability.waterRecyclingTarget]
                ].map(([label, actual, target]) => card(label, number(actual), `Target: ${number(target)}`)).join("")}</div>` : `<p class="rounded-xl border bg-white p-6 text-sm text-slate-600">Sustainability analytics are unavailable.</p>`;
            }
        }
        function openForm(kind) {
            const certificate = kind === "certificate";
            byId("complianceDialogs").innerHTML = `<div class="fixed inset-0 z-[100] flex items-center justify-center bg-black/50 p-4"><form id="complianceForm" class="max-h-[90vh] w-full max-w-xl overflow-auto rounded-xl bg-white p-5" role="dialog" aria-modal="true" aria-labelledby="complianceFormTitle">
              <h2 id="complianceFormTitle" class="text-lg font-bold">${certificate ? "Add compliance certificate" : "Create compliance submission"}</h2>
              ${certificate ? `<label class="mt-3 block text-sm">Certificate number<input name="certificateNumber" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">Certificate name<input name="certificateName" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">Issuing authority<input name="issuingAuthority" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">Certificate type<input name="certificateType" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">Issue date<input name="issueDate" type="date" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">Expiry date<input name="expiryDate" type="date" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">File URL<input name="fileUrl" type="url" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">File type<input name="fileType" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">Renewal reminder days<input name="renewalReminderDays" type="number" min="0" value="30" class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">Remarks<textarea name="remarks" class="mt-1 w-full rounded border p-2"></textarea></label>`
                : `<label class="mt-3 block text-sm">Submission title<input name="submissionTitle" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">Submission type<input name="submissionType" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">Reporting period start<input name="reportingPeriodStart" type="date" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">Reporting period end<input name="reportingPeriodEnd" type="date" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">File URL<input name="fileUrl" type="url" required class="mt-1 w-full rounded border p-2"></label>
                <label class="mt-3 block text-sm">Remarks<textarea name="remarks" class="mt-1 w-full rounded border p-2"></textarea></label>
                <label class="mt-3 flex items-center gap-2 text-sm"><input name="submitImmediately" type="checkbox"> Submit immediately</label>`}
              <div class="mt-4 flex justify-end gap-2"><button type="button" id="complianceCancel" class="rounded border px-3 py-2">Cancel</button><button class="rounded bg-emerald-700 px-3 py-2 text-white">Save</button></div>
            </form></div>`;
            byId("complianceCancel").onclick = () => { byId("complianceDialogs").innerHTML = ""; };
            byId("complianceForm").onsubmit = async event => {
                event.preventDefault();
                if (!event.currentTarget.reportValidity()) return;
                const form = new FormData(event.currentTarget);
                const body = Object.fromEntries(form.entries());
                if (certificate) body.renewalReminderDays = Number(body.renewalReminderDays);
                else body.submitImmediately = form.get("submitImmediately") === "on";
                const result = await guarded(() => api.post(certificate ? "/compliance/certificates" : "/compliance/submissions", body));
                if (!result) return;
                byId("complianceDialogs").innerHTML = "";
                await guarded(refresh);
                setStatus(certificate ? "Compliance certificate created." : "Compliance submission created.", "success");
            };
        }
        function resolutionForm(actionId) {
            byId("complianceDialogs").innerHTML = `<div class="fixed inset-0 z-[100] flex items-center justify-center bg-black/50 p-4"><form id="resolutionForm" class="w-full max-w-lg rounded-xl bg-white p-5" role="dialog" aria-modal="true" aria-labelledby="resolutionTitle">
              <h2 id="resolutionTitle" class="text-lg font-bold">Submit corrective-action resolution</h2>
              <label class="mt-3 block text-sm">Resolution notes<textarea name="resolutionNotes" required class="mt-1 w-full rounded border p-2"></textarea></label>
              <label class="mt-3 block text-sm">Evidence file URL (optional)<input name="evidenceFileUrl" type="url" class="mt-1 w-full rounded border p-2"></label>
              <div class="mt-4 flex justify-end gap-2"><button type="button" id="resolutionCancel" class="rounded border px-3 py-2">Cancel</button><button class="rounded bg-emerald-700 px-3 py-2 text-white">Submit resolution</button></div></form></div>`;
            byId("resolutionCancel").onclick = () => { byId("complianceDialogs").innerHTML = ""; };
            byId("resolutionForm").onsubmit = async event => {
                event.preventDefault();
                if (!event.currentTarget.reportValidity()) return;
                const values = Object.fromEntries(new FormData(event.currentTarget).entries());
                values.evidenceFileUrl = values.evidenceFileUrl || null;
                const result = await guarded(() => api.post(`/compliance/corrective-actions/${encodeURIComponent(actionId)}/submit-resolution`, values));
                if (!result) return;
                byId("complianceDialogs").innerHTML = "";
                await guarded(refresh);
                setStatus("Corrective-action resolution submitted.", "success");
            };
        }
        document.querySelectorAll(".compliance-tab").forEach(button => button.onclick = () => { selectedTab = button.dataset.tab; render(); });
        byId("createSubmission").onclick = () => openForm("submission");
        byId("createCertificate").onclick = () => openForm("certificate");
        byId("complianceRefresh").onclick = () => guarded(refresh);
        await guarded(refresh);
    }

    async function boot() {
        if (!main || !api || !auth) return;
        const authorizedUser = await auth.requireRole("INDUSTRY_ADMIN");
        if (!authorizedUser) return;
        await loadIdentity();
        configureShell();
        document.querySelectorAll('[id$="Modal"], [id="toast"]').forEach(element => element.remove());
        const notificationPanel = byId("notificationPanel");
        if (notificationPanel) {
            notificationPanel.innerHTML = `<div class="border-b p-3"><p class="font-bold">Notifications</p><p class="text-xs text-slate-500">Unread count is provided by the notification service.</p></div><a href="notifications.html" class="block p-3 text-center text-sm font-semibold text-emerald-700">Open Notification Center</a>`;
        }
        const pages = {
            dashboard: dashboard,
            transactions: transactionsPage,
            "waste-management": wastePage,
            marketplace: marketplacePage,
            exchange: exchangePage,
            profile: profilePage,
            notifications: notificationsPage,
            compliance: compliancePage
        };
        const renderPage = pages[pageName];
        if (!renderPage) {
            setStatus(`No industry page renderer is registered for "${pageName}".`, "error");
            return;
        }
        await renderPage();
    }

    if (main) {
        main.innerHTML = `<p role="status" aria-live="polite" class="p-6 text-sm text-slate-600">Loading your industry workspace…</p>`;
        main.setAttribute("aria-busy", "true");
    }

    boot().catch(error => setStatus(errorText(error), "error"));
})();
