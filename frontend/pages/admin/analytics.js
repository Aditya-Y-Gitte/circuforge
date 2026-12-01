(function () {
    "use strict";

    const api = window.Circuforge.api;
    const el = id => document.getElementById(id);
    const escapeHtml = value => String(value ?? "")
        .replaceAll("&", "&amp;")
        .replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;")
        .replaceAll('"', "&quot;")
        .replaceAll("'", "&#039;");

    const metricDefinitions = [
        { key: "registeredIndustries", label: "Registered industries", format: value => formatNumber(value) },
        { key: "registeredPlants", label: "Registered plants", format: value => formatNumber(value) },
        { key: "completedTransactions", label: "Completed transactions", format: value => formatNumber(value) },
        { key: "pendingComplianceIssues", label: "Open compliance issues", format: value => formatNumber(value) },
        { key: "compliancePercentage", label: "Overall compliance", format: value => `${formatNumber(value)}%` },
        { key: "circularityScore", label: "Circularity score", format: value => `${formatNumber(value)}%` },
        { key: "wasteExchangeVolume", label: "Waste exchange volume", format: value => formatNumber(value) },
        { key: "carbonReduction", label: "CO₂ reduction", format: value => formatNumber(value) }
    ];
    let hasSnapshot = false;

    function formatNumber(value) {
        if (typeof value !== "number" || !Number.isFinite(value)) {
            throw new Error("The dashboard returned an invalid metric value.");
        }
        return new Intl.NumberFormat(undefined, { maximumFractionDigits: 2 }).format(value);
    }

    function emptyMessage(message) {
        return `<p class="py-4 text-sm text-slate-500">${escapeHtml(message)}</p>`;
    }

    function renderMetrics(metrics) {
        el("analyticsMetrics").innerHTML = metricDefinitions.map(metric => `
            <article class="dashboard-card rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
                <p class="kpi-label text-sm text-slate-600">${escapeHtml(metric.label)}</p>
                <p class="kpi-value mt-3 text-2xl font-semibold tracking-tight text-slate-900">${escapeHtml(metric.format(metrics[metric.key]))}</p>
            </article>
        `).join("");
    }

    function renderStates(states) {
        const container = el("stateCircularity");
        if (!states.length) {
            container.innerHTML = emptyMessage("No state circularity data is available.");
            return;
        }

        container.innerHTML = states.map(state => {
            const score = state.circularityScore;
            if (typeof score !== "number" || !Number.isFinite(score)) {
                throw new Error("The dashboard returned an invalid state circularity score.");
            }
            const width = Math.max(0, Math.min(100, score));
            const label = state.stateName || state.stateCode || "Unnamed state";
            return `
                <div>
                    <div class="mb-1.5 flex items-center justify-between gap-3 text-sm">
                        <span class="font-medium text-slate-700">${escapeHtml(label)}</span>
                        <span class="tabular-nums text-slate-600">${escapeHtml(formatNumber(score))}%</span>
                    </div>
                    <div class="h-2 overflow-hidden rounded-full bg-slate-100" role="progressbar"
                         aria-label="${escapeHtml(label)} circularity score"
                         aria-valuemin="0" aria-valuemax="100" aria-valuenow="${escapeHtml(score)}">
                        <div class="h-full rounded-full bg-emerald-600" style="width:${width}%"></div>
                    </div>
                </div>
            `;
        }).join("");
    }

    function renderAlerts(alerts) {
        const container = el("complianceAlerts");
        if (!alerts.length) {
            container.innerHTML = emptyMessage("No compliance alerts are available.");
            return;
        }

        const priorityClasses = {
            high: "bg-rose-100 text-rose-800",
            medium: "bg-amber-100 text-amber-800",
            low: "bg-slate-100 text-slate-700"
        };
        container.innerHTML = alerts.map(item => {
            const priority = String(item.priority || "unknown");
            const priorityClass = priorityClasses[priority.toLowerCase()] || "bg-slate-100 text-slate-700";
            return `
                <article class="rounded-lg border border-slate-200 p-3">
                    <div class="flex items-start justify-between gap-3">
                        <div class="min-w-0">
                            <h3 class="text-sm font-medium text-slate-800">${escapeHtml(item.title)}</h3>
                            <p class="mt-1 text-xs text-slate-500">${escapeHtml(item.industryName)} · ${escapeHtml(item.state)}</p>
                            <p class="mt-1 text-xs text-slate-600">${escapeHtml(item.detail)}</p>
                        </div>
                        <span class="shrink-0 rounded-full px-2 py-1 text-[10px] font-semibold ${priorityClass}">${escapeHtml(priority)}</span>
                    </div>
                </article>
            `;
        }).join("");
    }

    function renderFlows(flows) {
        const container = el("materialFlows");
        if (!flows.length) {
            container.innerHTML = `<tr><td colspan="4" class="px-5 py-5 text-center text-sm text-slate-500">No recent material flows are available.</td></tr>`;
            return;
        }

        container.innerHTML = flows.map(flow => `
            <tr>
                <td class="px-5 py-3 font-medium text-slate-800">${escapeHtml(flow.materialName)}</td>
                <td class="px-5 py-3 text-slate-600">${escapeHtml(flow.sourceState)}</td>
                <td class="px-5 py-3 text-slate-600">${escapeHtml(flow.destinationState)}</td>
                <td class="px-5 py-3 text-right tabular-nums text-slate-700">${escapeHtml(formatNumber(flow.quantity))}</td>
            </tr>
        `).join("");
    }

    function renderActivities(activities) {
        const container = el("recentActivities");
        if (!activities.length) {
            container.innerHTML = emptyMessage("No recent activity is available.");
            return;
        }

        container.innerHTML = activities.map(item => {
            const timestamp = new Date(item.activityDate);
            const dateLabel = Number.isNaN(timestamp.getTime())
                ? "Timestamp unavailable"
                : timestamp.toLocaleString();
            return `
                <article class="flex flex-col gap-1 py-3 first:pt-0 last:pb-0 sm:flex-row sm:items-start sm:justify-between sm:gap-4">
                    <div>
                        <h3 class="text-sm font-medium text-slate-800">${escapeHtml(item.title)}</h3>
                        <p class="mt-1 text-xs text-slate-600">${escapeHtml(item.description)}</p>
                    </div>
                    <time class="shrink-0 text-xs text-slate-500">${escapeHtml(dateLabel)}</time>
                </article>
            `;
        }).join("");
    }

    function renderDashboard(data) {
        if (!data || !data.metrics || !Array.isArray(data.stateCircularity) ||
            !Array.isArray(data.materialFlows) || !Array.isArray(data.complianceAlerts) ||
            !Array.isArray(data.recentActivities)) {
            throw new Error("The dashboard response is incomplete or has an unexpected format.");
        }

        renderMetrics(data.metrics);
        renderStates(data.stateCircularity);
        renderAlerts(data.complianceAlerts);
        renderFlows(data.materialFlows);
        renderActivities(data.recentActivities);
    }

    async function loadDashboard() {
        const status = el("analyticsStatus");
        const refreshButton = el("refreshAnalytics");
        el("analyticsMetrics").setAttribute("aria-busy", "true");
        window.Circuforge.setBusy(refreshButton, true);
        status.className = "mb-5 text-sm text-slate-500";
        status.setAttribute("role", "status");
        status.setAttribute("aria-live", "polite");
        status.textContent = "Loading the latest platform snapshot...";

        try {
            const data = await api.get("/government/dashboard");
            renderDashboard(data);
            hasSnapshot = true;
            status.textContent = `Snapshot updated ${new Date().toLocaleTimeString()}.`;
        } catch (error) {
            status.className = "mb-5 text-sm text-rose-700";
            status.setAttribute("role", "alert");
            status.setAttribute("aria-live", "assertive");
            status.textContent = `Analytics could not be loaded. ${error instanceof Error ? error.message : "The server returned an unexpected error."}`;
            if (!hasSnapshot) {
                el("analyticsMetrics").innerHTML = emptyMessage("Platform metrics are unavailable until the dashboard can be loaded.");
                el("stateCircularity").innerHTML = emptyMessage("State data is unavailable.");
                el("complianceAlerts").innerHTML = emptyMessage("Compliance alerts are unavailable.");
                el("materialFlows").innerHTML = `<tr><td colspan="4" class="px-5 py-5 text-center text-sm text-slate-500">Material flows are unavailable.</td></tr>`;
                el("recentActivities").innerHTML = emptyMessage("Recent activity is unavailable.");
            }
        } finally {
            el("analyticsMetrics").setAttribute("aria-busy", "false");
            window.Circuforge.setBusy(refreshButton, false);
        }
    }

    el("refreshAnalytics").addEventListener("click", loadDashboard);
    loadDashboard();
})();
