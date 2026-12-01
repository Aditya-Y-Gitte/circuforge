using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.DTOs.Common;
using backend.DTOs.Government.Compliance;
using backend.DTOs.Government.Dashboard;
using backend.DTOs.Government.IndustryRegistry;
using backend.DTOs.Government.Notifications;
using backend.DTOs.Government.Reports;
using backend.DTOs.Government.WasteMonitoring;
using backend.Enums;
using backend.Models.Registration;
using backend.Modules.Registration.Contracts;
using backend.Modules.Registration.Services;
using backend.Services.Government;
using Microsoft.Extensions.DependencyInjection;
using GovernmentNotificationService = backend.Services.Government.INotificationService;

namespace backend.ConsoleApp.Modules;

public sealed class GovernmentConsoleModule
{
    private readonly IServiceProvider _services;

    public GovernmentConsoleModule(IServiceProvider services)
    {
        _services = services
            ?? throw new ArgumentNullException(nameof(services));
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            ConsoleRenderer.Header("GOVERNMENT SERVICES");
            var selection = ConsolePrompt.Menu(
                "GOVERNMENT MODULES",
                "Back",
                "Dashboard",
                "Industry registry",
                "Registration applications",
                "Waste monitoring",
                "Compliance",
                "Notifications",
                "Reports",
                "Facility verification");

            switch (selection)
            {
                case 0:
                    return;
                case 1:
                    await ShowDashboardAsync();
                    break;
                case 2:
                    await RunIndustryRegistryAsync();
                    break;
                case 3:
                    await RunRegistrationApplicationsAsync(cancellationToken);
                    break;
                case 4:
                    await RunWasteMonitoringAsync();
                    break;
                case 5:
                    await RunComplianceAsync();
                    break;
                case 6:
                    await RunNotificationsAsync();
                    break;
                case 7:
                    await RunReportsAsync(cancellationToken);
                    break;
                case 8:
                    await RunFacilityVerificationAsync(cancellationToken);
                    break;
            }
        }
    }

    private async Task ShowDashboardAsync()
    {
        var dashboard = await ConsoleRenderer.WithLoadingAsync(
            "Loading government dashboard",
            () => UseServiceAsync<IGovernmentDashboardService, GovernmentDashboardResponseDto>(
                service => service.GetDashboardAsync()));

        ConsoleRenderer.Header("GOVERNMENT DASHBOARD");
        var metrics = dashboard.Metrics;
        System.Console.WriteLine($"Registered industries       : {metrics.RegisteredIndustries}");
        System.Console.WriteLine($"Registered plants            : {metrics.RegisteredPlants}");
        System.Console.WriteLine($"Waste exchange volume        : {metrics.WasteExchangeVolume}");
        System.Console.WriteLine($"Compliance                   : {metrics.CompliancePercentage}%");
        System.Console.WriteLine($"Circularity score            : {metrics.CircularityScore}%");
        System.Console.WriteLine($"Waste recovered              : {metrics.WasteRecovered}");
        System.Console.WriteLine($"Carbon reduction             : {metrics.CarbonReduction}");
        System.Console.WriteLine($"Completed transactions       : {metrics.CompletedTransactions}");
        System.Console.WriteLine($"Pending compliance issues    : {metrics.PendingComplianceIssues}");

        if (dashboard.ComplianceAlerts.Count > 0)
        {
            System.Console.WriteLine("\nRecent compliance alerts");
            foreach (var alert in dashboard.ComplianceAlerts)
            {
                System.Console.WriteLine(
                    $"- [{alert.Priority}] {alert.Title} — {alert.IndustryName}: {alert.Detail}");
            }
        }

        if (dashboard.MaterialFlows.Count > 0)
        {
            System.Console.WriteLine("\nRecent material flows");
            foreach (var flow in dashboard.MaterialFlows)
            {
                System.Console.WriteLine(
                    $"- {flow.MaterialName}: {flow.SourceState} → {flow.DestinationState}, " +
                    $"{flow.Quantity} ({flow.ProgressPercentage}%)");
            }
        }

        if (dashboard.StateCircularity.Count > 0)
        {
            System.Console.WriteLine("\nState circularity");
            foreach (var state in dashboard.StateCircularity)
            {
                System.Console.WriteLine(
                    $"- {state.StateName} ({state.StateCode}): {state.CircularityScore}%");
            }
        }

        if (dashboard.RecentActivities.Count > 0)
        {
            System.Console.WriteLine("\nRecent activities");
            foreach (var activity in dashboard.RecentActivities)
            {
                System.Console.WriteLine(
                    $"- {activity.ActivityDate.ToLocalTime():g} [{activity.ActivityType}] " +
                    $"{activity.Title}: {activity.Description}");
            }
        }

        ConsoleRenderer.Pause();
    }

    private async Task RunIndustryRegistryAsync()
    {
        ConsoleRenderer.Header("INDUSTRY REGISTRY FILTERS");
        var complianceBands = new[] { "Any", "High", "Medium", "Low" };
        var bandSelection = ConsolePrompt.Menu(
            "COMPLIANCE BAND",
            complianceBands);
        var filter = new IndustryRegistryFilterDto
        {
            SearchText = EmptyToNull(ConsolePrompt.Optional("Company, registration ID, or GSTIN")),
            Sector = EmptyToNull(ConsolePrompt.Optional("Sector")),
            State = EmptyToNull(ConsolePrompt.Optional("State")),
            Status = EmptyToNull(ConsolePrompt.Optional("Status")),
            ComplianceBand = bandSelection == 0 ? null : complianceBands[bandSelection]
        };

        var result = await ConsoleRenderer.WithLoadingAsync(
            "Loading industry registry",
            () => UseServiceAsync<IIndustryRegistryService, IndustryRegistryResponseDto>(
                service => service.GetIndustriesAsync(filter)));

        ConsoleRenderer.Header("INDUSTRY REGISTRY");
        System.Console.WriteLine(
            $"Industries: {result.Metrics.RegisteredIndustries} | " +
            $"Plants: {result.Metrics.RegisteredPlants} | " +
            $"Active: {result.Metrics.ActiveIndustries} | " +
            $"Under review: {result.Metrics.IndustriesUnderReview}");
        System.Console.WriteLine("\nSector counts");
        foreach (var sector in result.SectorAnalytics)
        {
            System.Console.WriteLine($"- {sector.SectorName}: {sector.IndustryCount}");
        }
        System.Console.WriteLine("\nState counts");
        foreach (var state in result.StateAnalytics)
        {
            System.Console.WriteLine($"- {state.StateName}: {state.IndustryCount}");
        }

        await ConsoleListBrowser.BrowseAsync(
            "INDUSTRIES",
            result.Industries,
            industry => string.Join(
                " ",
                industry.CompanyName,
                industry.RegistrationId,
                industry.GSTIN,
                industry.SectorName,
                industry.State,
                industry.Status),
            (industry, index) => System.Console.WriteLine(
                $"{index}. {industry.CompanyName} | {industry.RegistrationId} | " +
                $"{industry.SectorName} | {industry.State} | {industry.Status} | " +
                $"Compliance {industry.CompliancePercentage}% | ID {industry.IndustryId}"),
            industry => ShowIndustryDetailsAsync(industry.IndustryId));
    }

    private async Task ShowIndustryDetailsAsync(Guid industryId)
    {
        var detail = await ConsoleRenderer.WithLoadingAsync(
            "Loading industry details",
            () => UseServiceAsync<IIndustryRegistryService, IndustryRegistryDetailsDto?>(
                service => service.GetIndustryDetailsAsync(industryId)));
        if (detail is null)
        {
            throw new KeyNotFoundException("Industry was not found.");
        }

        ConsoleRenderer.Header("INDUSTRY DETAILS");
        System.Console.WriteLine($"Company           : {detail.CompanyName}");
        System.Console.WriteLine($"Registration ID   : {detail.RegistrationId}");
        System.Console.WriteLine($"GSTIN             : {detail.GSTIN}");
        System.Console.WriteLine($"Sector            : {detail.SectorName}");
        System.Console.WriteLine($"State             : {detail.State}");
        System.Console.WriteLine($"Contact person    : {detail.ContactPerson}");
        System.Console.WriteLine($"Email             : {detail.Email}");
        System.Console.WriteLine($"Plants            : {detail.PlantCount}");
        System.Console.WriteLine($"Waste listings    : {detail.WasteListings}");
        System.Console.WriteLine($"Completed exchanges: {detail.CompletedExchanges}");
        System.Console.WriteLine($"Compliance        : {detail.CompliancePercentage}%");
        System.Console.WriteLine($"Waste recovered   : {detail.WasteRecovered}");
        System.Console.WriteLine($"Status            : {detail.Status}");
        System.Console.WriteLine($"Registered        : {detail.RegisteredOn.ToLocalTime():g}");
        System.Console.WriteLine($"Industry ID       : {detail.IndustryId}");
        ConsoleRenderer.Pause();
    }

    private async Task RunWasteMonitoringAsync()
    {
        ConsoleRenderer.Header("WASTE MONITORING FILTERS");
        var statusNames = new[] { "Any" }.Concat(Enum.GetNames<ShipmentStatus>()).ToArray();
        var statusSelection = ConsolePrompt.Menu(
            "SHIPMENT STATUS",
            statusNames);
        var filter = new WasteMonitoringFilterDto
        {
            SearchText = EmptyToNull(ConsolePrompt.Optional("Search transaction, material, or industry")),
            WasteType = EmptyToNull(ConsolePrompt.Optional("Waste type")),
            Sector = EmptyToNull(ConsolePrompt.Optional("Sector")),
            SourceState = EmptyToNull(ConsolePrompt.Optional("Source state")),
            Status = statusSelection == 0 ? null : statusNames[statusSelection]
        };

        var result = await ConsoleRenderer.WithLoadingAsync(
            "Loading waste monitoring",
            () => UseServiceAsync<IWasteMonitoringService, WasteMonitoringResponseDto>(
                service => service.GetWasteMonitoringAsync(filter)));

        ConsoleRenderer.Header("WASTE MONITORING");
        System.Console.WriteLine($"Total generated : {result.Metrics.TotalWasteGenerated}");
        System.Console.WriteLine($"Total exchanged : {result.Metrics.TotalWasteExchanged}");
        System.Console.WriteLine($"Total recovered : {result.Metrics.TotalWasteRecovered}");
        System.Console.WriteLine($"Active movements: {result.Metrics.ActiveMovements}");
        System.Console.WriteLine("\nTop routes");
        foreach (var route in result.TopRoutes)
        {
            System.Console.WriteLine(
                $"- {route.MaterialName}: {route.SourceState} → {route.DestinationState}, " +
                $"{route.Quantity} ({route.ProgressPercentage}%)");
        }
        System.Console.WriteLine("\nWaste by sector");
        foreach (var sector in result.SectorAnalytics)
        {
            System.Console.WriteLine($"- {sector.SectorName}: {sector.QuantityGenerated}");
        }
        System.Console.WriteLine("\nWaste distribution");
        foreach (var distribution in result.WasteDistribution)
        {
            System.Console.WriteLine(
                $"- {distribution.WasteType}: {distribution.Percentage}%");
        }

        await ConsoleListBrowser.BrowseAsync(
            "WASTE MOVEMENTS",
            result.WasteMovements,
            movement => string.Join(
                " ",
                movement.TransactionNumber,
                movement.MaterialName,
                movement.SourceIndustry,
                movement.DestinationIndustry,
                movement.Status,
                movement.SourceState,
                movement.DestinationState),
            (movement, index) => System.Console.WriteLine(
                $"{index}. {movement.TransactionNumber} | {movement.MaterialName} | " +
                $"{movement.SourceIndustry} → {movement.DestinationIndustry} | " +
                $"{movement.Quantity} | {movement.Status} | ID {movement.Id}"),
            movement => ShowMovementDetailsAsync(movement.Id));
    }

    private async Task ShowMovementDetailsAsync(Guid movementId)
    {
        var detail = await ConsoleRenderer.WithLoadingAsync(
            "Loading movement details",
            () => UseServiceAsync<IWasteMonitoringService, WasteMovementDetailsDto?>(
                service => service.GetMovementDetailsAsync(movementId)));
        if (detail is null)
        {
            throw new KeyNotFoundException("Waste movement was not found.");
        }

        ConsoleRenderer.Header("WASTE MOVEMENT DETAILS");
        System.Console.WriteLine($"Transaction      : {detail.TransactionNumber}");
        System.Console.WriteLine($"Material         : {detail.MaterialName}");
        System.Console.WriteLine($"Source           : {detail.SourceIndustry} ({detail.SourceState})");
        System.Console.WriteLine($"Destination      : {detail.DestinationIndustry} ({detail.DestinationState})");
        System.Console.WriteLine($"Quantity         : {detail.Quantity}");
        System.Console.WriteLine($"Distance          : {detail.DistanceKm} km");
        System.Console.WriteLine($"Movement date    : {detail.MovementDate.ToLocalTime():g}");
        System.Console.WriteLine($"Status           : {detail.Status}");
        System.Console.WriteLine($"Transporter      : {detail.TransporterName}");
        System.Console.WriteLine($"Vehicle          : {detail.VehicleNumber}");
        System.Console.WriteLine($"Movement ID      : {detail.Id}");
        ConsoleRenderer.Pause();
    }

    private async Task RunComplianceAsync()
    {
        while (true)
        {
            var dashboard = await ConsoleRenderer.WithLoadingAsync(
                "Loading compliance dashboard",
                () => UseServiceAsync<IComplianceService, ComplianceAnalyticsResponseDto>(
                    service => service.GetComplianceDashboardAsync()));

            ConsoleRenderer.Header("GOVERNMENT COMPLIANCE");
            System.Console.WriteLine(
                $"Overall compliance: {dashboard.Metrics.OverallCompliancePercentage}%");
            System.Console.WriteLine(
                $"Compliant industries: {dashboard.Metrics.CompliantIndustries}");
            System.Console.WriteLine(
                $"Open violations: {dashboard.Metrics.OpenViolations}");
            System.Console.WriteLine(
                $"Pending audits: {dashboard.Metrics.PendingAudits}");
            System.Console.WriteLine("\nRecent violations");
            foreach (var violation in dashboard.RecentViolations)
            {
                System.Console.WriteLine(
                    $"- [{violation.RiskLevel}] {violation.IndustryName}: " +
                    $"{violation.ViolationTitle} — {violation.Status}");
            }

            var selection = ConsolePrompt.Menu(
                "COMPLIANCE ACTIONS",
                "Back",
                "Browse industry compliance",
                "Review a compliance submission",
                "Send a compliance notice");
            switch (selection)
            {
                case 0:
                    return;
                case 1:
                    await ConsoleListBrowser.BrowseAsync(
                        "INDUSTRY COMPLIANCE",
                        dashboard.IndustryComplianceRecords,
                        item => string.Join(
                            " ",
                            item.IndustryName,
                            item.RegistrationId,
                            item.SectorName,
                            item.State,
                            item.ComplianceStatus,
                            item.RiskLevel),
                        (item, index) => System.Console.WriteLine(
                            $"{index}. {item.IndustryName} | {item.ComplianceStatus} | " +
                            $"{item.ComplianceScore}% | {item.OpenIssues} open issue(s) | " +
                            $"{item.RiskLevel} risk | ID {item.IndustryId}"),
                        item => ShowComplianceIndustryAsync(item));
                    break;
                case 2:
                    await ReviewComplianceSubmissionAsync();
                    break;
                case 3:
                    await SendComplianceNoticeAsync(null);
                    break;
            }
        }
    }

    private async Task ShowComplianceIndustryAsync(IndustryComplianceDto industry)
    {
        ConsoleRenderer.Header("INDUSTRY COMPLIANCE");
        System.Console.WriteLine($"Industry         : {industry.IndustryName}");
        System.Console.WriteLine($"Registration ID  : {industry.RegistrationId}");
        System.Console.WriteLine($"Sector / state   : {industry.SectorName} / {industry.State}");
        System.Console.WriteLine($"Score            : {industry.ComplianceScore}%");
        System.Console.WriteLine($"Open issues      : {industry.OpenIssues}");
        System.Console.WriteLine($"Last filing      : {industry.LastFilingDate.ToLocalTime():g}");
        System.Console.WriteLine($"Status / risk    : {industry.ComplianceStatus} / {industry.RiskLevel}");
        System.Console.WriteLine($"Corrective action: {industry.CorrectiveAction}");
        System.Console.WriteLine($"Industry ID      : {industry.IndustryId}");

        var selection = ConsolePrompt.Menu(
            "COMPLIANCE ACTIONS",
            "Back",
            "Send notice to this industry");
        if (selection == 1)
        {
            await SendComplianceNoticeAsync(industry.IndustryId);
        }
    }

    private async Task ReviewComplianceSubmissionAsync()
    {
        ConsoleRenderer.Header("REVIEW COMPLIANCE SUBMISSION");
        var statuses = new[]
        {
            "Approved",
            "Rejected",
            "ClarificationRequired",
            "CorrectiveActionRequired"
        };
        var risks = new[] { "Low", "Medium", "High", "Critical" };
        var status = statuses[ConsolePrompt.Menu("REVIEW OUTCOME", statuses)];
        var risk = risks[ConsolePrompt.Menu("RISK LEVEL", risks)];
        var request = new ComplianceReviewRequestDto
        {
            ComplianceSubmissionId =
                ConsolePrompt.GuidValue("Compliance submission ID"),
            ReviewStatus = status,
            RiskLevel = risk,
            AuthorityRemarks = ConsolePrompt.Required("Authority remarks")
        };

        if (!ConsolePrompt.Confirm("Submit this compliance review", false)) return;
        await ConsoleRenderer.WithLoadingAsync(
            "Saving compliance review",
            () => UseServiceAsync<IComplianceService>(
                service => service.SaveReviewAsync(request)));
        ConsoleRenderer.Success("Compliance review saved.");
        ConsoleRenderer.Pause();
    }

    private async Task SendComplianceNoticeAsync(Guid? industryId)
    {
        ConsoleRenderer.Header("SEND COMPLIANCE NOTICE");
        var request = new SendComplianceNoticeRequestDto
        {
            IndustryId = industryId ?? ConsolePrompt.GuidValue("Industry ID"),
            NoticeMessage = ConsolePrompt.Required("Notice message")
        };

        if (!ConsolePrompt.Confirm("Send this compliance notice", false)) return;
        await ConsoleRenderer.WithLoadingAsync(
            "Sending compliance notice",
            () => UseServiceAsync<IComplianceService>(
                service => service.SendNoticeAsync(request)));
        ConsoleRenderer.Success("Compliance notice sent.");
        ConsoleRenderer.Pause();
    }

    private async Task RunNotificationsAsync()
    {
        while (true)
        {
            var center = await ConsoleRenderer.WithLoadingAsync(
                "Loading government notifications",
                () => UseServiceAsync<GovernmentNotificationService, NotificationCenterResponseDto>(
                    service => service.GetNotificationsAsync()));

            ConsoleRenderer.Header("GOVERNMENT NOTIFICATIONS");
            System.Console.WriteLine(
                $"Total: {center.Metrics.TotalNotifications} | " +
                $"Unread: {center.Metrics.UnreadNotifications} | " +
                $"Compliance: {center.Metrics.ComplianceAlerts} | " +
                $"Transactions: {center.Metrics.TransactionNotifications}");
            System.Console.WriteLine(
                $"Preferences: in-app {YesNo(center.Preferences.InAppNotifications)}, " +
                $"email {YesNo(center.Preferences.EmailNotifications)}, " +
                $"SMS {YesNo(center.Preferences.SmsNotifications)}, " +
                $"critical alerts {YesNo(center.Preferences.CriticalAlerts)}");

            var selection = ConsolePrompt.Menu(
                "NOTIFICATION ACTIONS",
                "Back",
                "Browse notifications",
                "Mark all as read");
            switch (selection)
            {
                case 0:
                    return;
                case 1:
                    await ConsoleListBrowser.BrowseAsync(
                        "NOTIFICATIONS",
                        center.Notifications,
                        notification => string.Join(
                            " ",
                            notification.Category,
                            notification.Title,
                            notification.Message,
                            notification.OrganizationName,
                            notification.ReferenceNumber,
                            notification.Priority),
                        (notification, index) => System.Console.WriteLine(
                            $"{index}. {(notification.IsRead ? "[Read]" : "[Unread]")} " +
                            $"[{notification.Priority}] {notification.Title} — " +
                            $"{notification.Category} | {notification.CreatedAt.ToLocalTime():g} | " +
                            $"ID {notification.Id}"),
                        OpenNotificationAsync);
                    break;
                case 2:
                    if (ConsolePrompt.Confirm("Mark all notifications as read", false))
                    {
                        await ConsoleRenderer.WithLoadingAsync(
                            "Marking notifications as read",
                            () => UseServiceAsync<GovernmentNotificationService>(
                                service => service.MarkAllAsReadAsync()));
                        ConsoleRenderer.Success("All notifications marked as read.");
                        ConsoleRenderer.Pause();
                    }

                    break;
            }
        }
    }

    private async Task OpenNotificationAsync(GovernmentNotificationDto notification)
    {
        ConsoleRenderer.Header("NOTIFICATION DETAILS");
        System.Console.WriteLine($"Title      : {notification.Title}");
        System.Console.WriteLine($"Category   : {notification.Category}");
        System.Console.WriteLine($"Priority   : {notification.Priority}");
        System.Console.WriteLine($"Organization: {notification.OrganizationName}");
        System.Console.WriteLine($"Reference  : {notification.ReferenceNumber}");
        System.Console.WriteLine($"Message    : {notification.Message}");
        System.Console.WriteLine($"Created    : {notification.CreatedAt.ToLocalTime():g}");
        System.Console.WriteLine($"Action URL : {notification.RedirectUrl}");
        System.Console.WriteLine($"Notification ID: {notification.Id}");

        var options = new List<string> { "Back" };
        if (!notification.IsRead) options.Add("Mark as read");
        options.Add("Delete notification");
        var selection = ConsolePrompt.Menu("NOTIFICATION ACTIONS", options.ToArray());
        var selectedLabel = options[selection];
        if (selectedLabel == "Mark as read")
        {
            await ConsoleRenderer.WithLoadingAsync(
                "Marking notification as read",
                () => UseServiceAsync<GovernmentNotificationService>(
                    service => service.MarkAsReadAsync(notification.Id)));
            ConsoleRenderer.Success("Notification marked as read.");
            ConsoleRenderer.Pause();
        }
        else if (selectedLabel == "Delete notification" &&
                 ConsolePrompt.Confirm("Delete this notification", false))
        {
            await ConsoleRenderer.WithLoadingAsync(
                "Deleting notification",
                () => UseServiceAsync<GovernmentNotificationService>(
                    service => service.DeleteNotificationAsync(notification.Id)));
            ConsoleRenderer.Success("Notification deleted.");
            ConsoleRenderer.Pause();
        }
    }

    private async Task RunReportsAsync(CancellationToken cancellationToken)
    {
        var center = await ConsoleRenderer.WithLoadingAsync(
            "Loading reports center",
            () => UseServiceAsync<IReportsService, ReportsCenterResponseDto>(
                service => service.GetReportsAsync()));
        ConsoleRenderer.Header("GOVERNMENT REPORTS");
        System.Console.WriteLine($"Available reports : {center.Metrics.AvailableReports}");
        System.Console.WriteLine($"Generated this month: {center.Metrics.GeneratedThisMonth}");
        System.Console.WriteLine($"Scheduled reports : {center.Metrics.ScheduledReports}");
        System.Console.WriteLine($"Report downloads  : {center.Metrics.ReportDownloads}");

        System.Console.WriteLine("\nAvailable reports");
        foreach (var report in center.AvailableReports)
        {
            System.Console.WriteLine(
                $"- {report.ReportName} ({report.Category}): {report.Description}");
        }
        System.Console.WriteLine("\nRecent reports");
        foreach (var report in center.RecentReports)
        {
            System.Console.WriteLine(
                $"- {report.ReportName} | {report.ReportingPeriod} | " +
                $"{report.Jurisdiction} | {report.Format} | {report.GeneratedOn.ToLocalTime():g}");
        }
        if (center.PreviewMetrics.Count > 0)
        {
            System.Console.WriteLine("\nPreview metrics");
            foreach (var metric in center.PreviewMetrics)
            {
                System.Console.WriteLine($"- {metric.MetricName}: {metric.MetricValue}");
            }
        }
        if (center.PreviewData.Count > 0)
        {
            System.Console.WriteLine("\nPreview data");
            foreach (var row in center.PreviewData)
            {
                System.Console.WriteLine(
                    $"- {row.Metric}: {row.CurrentValue} " +
                    $"(previous {row.PreviousValue}, {row.Change})");
            }
        }

        var selection = ConsolePrompt.Menu(
            "REPORT ACTIONS",
            "Back",
            "Generate standard CSV",
            "Generate custom CSV");
        if (selection == 1)
        {
            await GenerateStandardReportAsync(center, cancellationToken);
        }
        else if (selection == 2)
        {
            await GenerateCustomReportAsync(center, cancellationToken);
        }
    }

    private async Task GenerateStandardReportAsync(
        ReportsCenterResponseDto center,
        CancellationToken cancellationToken)
    {
        var report = SelectReportDefinition(center.AvailableReports);
        if (report is null) return;

        ConsoleRenderer.Header("GENERATE STANDARD REPORT");
        var request = new GenerateReportRequestDto
        {
            ReportType = report.ReportName,
            ReportingPeriod = ConsolePrompt.Required("Reporting period (for example 2026-Q1)"),
            State = ConsolePrompt.Optional("State (optional)"),
            Sector = ConsolePrompt.Optional("Sector (optional)"),
            ExportFormat = "CSV"
        };
        if (!ConsolePrompt.Confirm($"Generate '{report.ReportName}' as CSV", false)) return;

        var content = await ConsoleRenderer.WithLoadingAsync(
            "Generating report",
            () => UseServiceAsync<IReportsService, byte[]>(
                service => service.GenerateReportAsync(request)));
        await SaveReportAsync(
            content,
            $"GovernmentReport_{DateTime.UtcNow:yyyyMMddHHmmssfff}.csv",
            cancellationToken);
    }

    private async Task GenerateCustomReportAsync(
        ReportsCenterResponseDto center,
        CancellationToken cancellationToken)
    {
        var report = SelectReportDefinition(center.AvailableReports);
        if (report is null) return;

        ConsoleRenderer.Header("GENERATE CUSTOM REPORT");
        var startDate = ConsolePrompt.DateValue("Start date");
        var endDate = ConsolePrompt.DateValue("End date", min: startDate);
        var request = new CustomReportRequestDto
        {
            ReportName = ConsolePrompt.Required("Report name"),
            ReportType = report.ReportName,
            StartDate = startDate,
            EndDate = endDate,
            State = ConsolePrompt.Optional("State (optional)"),
            Sector = ConsolePrompt.Optional("Sector (optional)"),
            ExportFormat = "CSV"
        };
        if (!ConsolePrompt.Confirm("Generate this custom CSV report", false)) return;

        var content = await ConsoleRenderer.WithLoadingAsync(
            "Generating custom report",
            () => UseServiceAsync<IReportsService, byte[]>(
                service => service.GenerateCustomReportAsync(request)));
        await SaveReportAsync(
            content,
            $"CustomReport_{DateTime.UtcNow:yyyyMMddHHmmssfff}.csv",
            cancellationToken);
    }

    private static ReportDefinitionDto? SelectReportDefinition(
        IReadOnlyList<ReportDefinitionDto> reports)
    {
        if (reports.Count == 0)
        {
            ConsoleRenderer.Success("No report types are available.");
            ConsoleRenderer.Pause();
            return null;
        }

        var options = new List<string> { "Cancel" };
        options.AddRange(reports.Select(report =>
            $"{report.ReportName} ({report.Category})"));
        var selection = ConsolePrompt.Menu("SELECT REPORT TYPE", options.ToArray());
        return selection == 0 ? null : reports[selection - 1];
    }

    private static async Task SaveReportAsync(
        byte[] content,
        string fileName,
        CancellationToken cancellationToken)
    {
        var defaultDirectory = Path.Combine(
            Environment.CurrentDirectory,
            "government-console-reports");
        var directory = Path.GetFullPath(
            ConsolePrompt.Optional("Output directory", defaultDirectory));
        var path = GetUniqueOutputPath(fileName, directory);
        await ConsoleRenderer.WithLoadingAsync(
            "Saving report",
            () => File.WriteAllBytesAsync(path, content, cancellationToken));
        ConsoleRenderer.Success($"Report saved to {path}");
        ConsoleRenderer.Pause();
    }

    private async Task RunRegistrationApplicationsAsync(
        CancellationToken cancellationToken)
    {
        await ConsolePageBrowser.BrowseCursorAsync(
            "REGISTRATION APPLICATION QUEUE",
            request => UseServiceAsync<
                IRegistrationApplicationReviewService,
                IReadOnlyList<RegistrationApplicationQueueItemDto>>(
                service => service.GetQueueAsync(request)),
            (application, index) => System.Console.WriteLine(
                $"{index}. {application.ApplicationReference} | " +
                $"{application.CompanyName} | {application.SectorName} | " +
                $"{application.Status} | {application.SubmittedAt.ToLocalTime():g} | " +
                $"ID {application.Id}"),
            application => OpenRegistrationApplicationAsync(
                application.Id,
                cancellationToken));
    }

    private async Task OpenRegistrationApplicationAsync(
        Guid applicationId,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            var detail = await ConsoleRenderer.WithLoadingAsync(
                "Loading registration application",
                () => UseServiceAsync<
                    IRegistrationApplicationReviewService,
                    RegistrationApplicationDetailDto>(
                    service => service.GetDetailAsync(applicationId)));
            ConsoleRenderer.Header("REGISTRATION APPLICATION");
            RenderApplication(detail);

            var options = new List<(string Label, Func<Task> Action)>
            {
                ("Back", () => Task.CompletedTask)
            };
            if (RegistrationApplicationStatusTransitions.CanTransition(
                    detail.Status,
                    RegistrationApplicationStatuses.UnderReview))
            {
                options.Add(("Start or resume review", async () =>
                {
                    await ConsoleRenderer.WithLoadingAsync(
                        "Starting registration review",
                        () => UseServiceAsync<
                            IRegistrationApplicationReviewService,
                            RegistrationApplicationDetailDto>(
                            service => service.StartReviewAsync(applicationId)));
                    ConsoleRenderer.Success("Registration review started.");
                    ConsoleRenderer.Pause();
                }));
            }

            if (RegistrationApplicationStatusTransitions.CanTransition(
                    detail.Status,
                    RegistrationApplicationStatuses.MoreInformationRequired))
            {
                options.Add(("Request more information", () =>
                    RequestRegistrationInformationAsync(applicationId)));
            }

            if (RegistrationApplicationStatusTransitions.CanTransition(
                    detail.Status,
                    RegistrationApplicationStatuses.Approved))
            {
                options.Add(("Approve and provision industry", () =>
                    ApproveRegistrationApplicationAsync(
                        applicationId,
                        cancellationToken)));
            }

            if (RegistrationApplicationStatusTransitions.CanTransition(
                    detail.Status,
                    RegistrationApplicationStatuses.Rejected))
            {
                options.Add(("Reject application", () =>
                    RejectRegistrationApplicationAsync(applicationId)));
            }

            if (detail.Status is not (
                    RegistrationApplicationStatuses.Approved or
                    RegistrationApplicationStatuses.Rejected or
                    RegistrationApplicationStatuses.Withdrawn))
            {
                options.Add(("Review documents", () =>
                    RunApplicationDocumentsAsync(applicationId, cancellationToken)));
            }

            options.Add(("View status history", () =>
                ShowApplicationHistoryAsync(applicationId)));

            var selection = ConsolePrompt.Menu(
                "APPLICATION ACTIONS",
                options.Select(option => option.Label).ToArray());
            if (selection == 0) return;
            await options[selection].Action();
        }
    }

    private static void RenderApplication(RegistrationApplicationDetailDto application)
    {
        System.Console.WriteLine($"Reference / status : {application.ApplicationReference} / {application.Status}");
        System.Console.WriteLine($"Company            : {application.CompanyName}");
        System.Console.WriteLine($"GSTIN / CIN        : {application.GSTIN} / {application.CIN}");
        System.Console.WriteLine($"Email / phone      : {application.Email} / {application.Phone}");
        System.Console.WriteLine($"Website            : {application.Website ?? "-"}");
        System.Console.WriteLine($"Address            : {application.RegisteredAddress}");
        System.Console.WriteLine($"Founded / employees: {application.FoundedYear} / {application.EmployeeCount}");
        System.Console.WriteLine($"Sector             : {application.SectorName}");
        System.Console.WriteLine(
            $"Plant              : {application.PrimaryPlantName} ({application.PrimaryPlantCode})");
        System.Console.WriteLine(
            $"Plant type/address : {application.PrimaryPlantType} / {application.PrimaryPlantAddress}");
        System.Console.WriteLine(
            $"Plant capacity     : {application.PrimaryPlantAnnualCapacity}; " +
            $"employees {application.PrimaryPlantEmployeeCount}");
        System.Console.WriteLine(
            $"Plant coordinates  : {application.PrimaryPlantLatitude?.ToString() ?? "-"}, " +
            $"{application.PrimaryPlantLongitude?.ToString() ?? "-"}");
        System.Console.WriteLine(
            $"Primary contact    : {application.PrimaryContactName}, " +
            $"{application.PrimaryContactDesignation}");
        System.Console.WriteLine(
            $"Contact email/phone: {application.PrimaryContactEmail} / " +
            $"{application.PrimaryContactPhone}");
        System.Console.WriteLine($"Submitted          : {application.SubmittedAt.ToLocalTime():g}");
        System.Console.WriteLine($"Application ID     : {application.Id}");

        if (application.InformationRequests.Count > 0)
        {
            System.Console.WriteLine("\nApplicant-visible information requests");
            foreach (var request in application.InformationRequests)
            {
                System.Console.WriteLine(
                    $"- {request.RequestDetails} ({request.Status}, {request.RequestedAt.ToLocalTime():g})");
            }
        }
    }

    private async Task RequestRegistrationInformationAsync(Guid applicationId)
    {
        ConsoleRenderer.Header("REQUEST MORE INFORMATION");
        var request = new RequestRegistrationInformationDto
        {
            ApplicantVisibleMessage =
                ConsolePrompt.Required("Message visible to the applicant"),
            InternalRemarks = EmptyToNull(
                ConsolePrompt.Optional("Confidential internal officer notes"))
        };
        if (!ConsolePrompt.Confirm("Send this information request", false)) return;

        await ConsoleRenderer.WithLoadingAsync(
            "Sending information request",
            () => UseServiceAsync<
                IRegistrationApplicationReviewService,
                RegistrationApplicationDetailDto>(
                service => service.RequestInformationAsync(applicationId, request)));
        ConsoleRenderer.Success("Information request sent.");
        ConsoleRenderer.Pause();
    }

    private async Task ApproveRegistrationApplicationAsync(
        Guid applicationId,
        CancellationToken cancellationToken)
    {
        if (!ConsolePrompt.Confirm(
                "Approve this application and provision its industry, plant, and contact",
                false))
        {
            return;
        }

        var result = await ConsoleRenderer.WithLoadingAsync(
            "Approving registration application",
            () => UseServiceAsync<
                IRegistrationApplicationReviewService,
                RegistrationApplicationApprovalDto>(
                service => service.ApproveAsync(applicationId)));
        ConsoleRenderer.Success(
            $"Approved. Industry registration ID: {result.IndustryRegistrationId}");
        System.Console.WriteLine($"Industry ID : {result.IndustryId}");
        System.Console.WriteLine($"Primary plant ID: {result.PlantId}");
        System.Console.WriteLine($"Contact ID  : {result.ContactPersonId}");

        if (ConsolePrompt.Confirm(
                "Verify the newly-created primary facility now",
                false))
        {
            await VerifyOrRejectFacilityAsync(
                result.PlantId,
                verify: true,
                cancellationToken);
        }

        ConsoleRenderer.Pause();
    }

    private async Task RejectRegistrationApplicationAsync(Guid applicationId)
    {
        ConsoleRenderer.Header("REJECT REGISTRATION APPLICATION");
        var request = new RejectRegistrationApplicationDto
        {
            ApplicantVisibleReason =
                ConsolePrompt.Required("Rejection reason visible to the applicant"),
            InternalRemarks = EmptyToNull(
                ConsolePrompt.Optional("Confidential internal officer notes"))
        };
        if (!ConsolePrompt.Confirm("Reject this application", false)) return;

        await ConsoleRenderer.WithLoadingAsync(
            "Rejecting registration application",
            () => UseServiceAsync<
                IRegistrationApplicationReviewService,
                RegistrationApplicationDetailDto>(
                service => service.RejectAsync(applicationId, request)));
        ConsoleRenderer.Success("Registration application rejected.");
        ConsoleRenderer.Pause();
    }

    private async Task ShowApplicationHistoryAsync(Guid applicationId)
    {
        var history = await ConsoleRenderer.WithLoadingAsync(
            "Loading application history",
            () => UseServiceAsync<
                IRegistrationApplicationReviewService,
                IReadOnlyList<RegistrationApplicationHistoryItemDto>>(
                service => service.GetHistoryAsync(applicationId)));
        await ConsoleListBrowser.BrowseAsync(
            "APPLICATION STATUS HISTORY",
            history,
            item => string.Join(
                " ",
                item.PreviousStatus,
                item.NewStatus,
                item.ApplicantVisibleRemarks,
                item.ChangedAt),
            (item, index) => System.Console.WriteLine(
                $"{index}. {item.PreviousStatus ?? "(new)"} → {item.NewStatus} | " +
                $"{item.ApplicantVisibleRemarks ?? "-"} | {item.ChangedAt.ToLocalTime():g}"));
    }

    private async Task RunApplicationDocumentsAsync(
        Guid applicationId,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            var documents = await ConsoleRenderer.WithLoadingAsync(
                "Loading application documents",
                () => UseServiceAsync<
                    IRegistrationApplicationDocumentService,
                    IReadOnlyList<RegistrationApplicationDocumentDto>>(
                    service => service.GetForReviewAsync(applicationId, cancellationToken)));

            var options = new List<string> { "Back" };
            options.AddRange(documents.Select(document =>
                $"{document.DocumentName} | {document.Status} | {document.OriginalFileName}"));
            ConsoleRenderer.Header("APPLICATION DOCUMENTS");
            if (documents.Count == 0) System.Console.WriteLine("No documents have been submitted.");
            for (var index = 0; index < documents.Count; index++)
            {
                var document = documents[index];
                System.Console.WriteLine(
                    $"{index + 1}. {document.DocumentName} ({document.DocumentType}) | " +
                    $"{document.Status} | {document.FileSize:N0} bytes | ID {document.Id}");
            }

            var selection = ConsolePrompt.Menu(
                "DOCUMENTS",
                options.ToArray());
            if (selection == 0) return;
            await OpenApplicationDocumentAsync(
                applicationId,
                documents[selection - 1],
                cancellationToken);
        }
    }

    private async Task OpenApplicationDocumentAsync(
        Guid applicationId,
        RegistrationApplicationDocumentDto document,
        CancellationToken cancellationToken)
    {
        var options = new List<string> { "Back", "Download document" };
        if (document.Status == RegistrationApplicationDocumentStatuses.PendingReview)
        {
            options.Add("Review document");
        }

        var selection = ConsolePrompt.Menu(
            $"{document.DocumentName} — {document.Status}",
            options.ToArray());
        if (selection == 1)
        {
            await DownloadApplicationDocumentAsync(
                applicationId,
                document,
                cancellationToken);
        }
        else if (selection == 2)
        {
            await ReviewApplicationDocumentAsync(
                applicationId,
                document,
                cancellationToken);
        }
    }

    private async Task DownloadApplicationDocumentAsync(
        Guid applicationId,
        RegistrationApplicationDocumentDto document,
        CancellationToken cancellationToken)
    {
        using var download = await ConsoleRenderer.WithLoadingAsync(
            "Opening application document",
            () => UseServiceAsync<
                IRegistrationApplicationDocumentService,
                StoredRegistrationApplicationDocumentDownload>(
                service => service.OpenForReviewAsync(
                    applicationId,
                    document.Id,
                    cancellationToken)));
        await using var memory = new MemoryStream();
        await download.Content.CopyToAsync(memory, cancellationToken);
        var fileName = Path.GetFileName(download.DownloadFileName);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            fileName = $"registration-document-{document.Id:N}";
        }

        var outputPath = GetUniqueOutputPath(fileName);
        await ConsoleRenderer.WithLoadingAsync(
            "Saving document",
            () => File.WriteAllBytesAsync(
                outputPath,
                memory.ToArray(),
                cancellationToken));
        ConsoleRenderer.Success($"Document saved to {outputPath}");
        ConsoleRenderer.Pause();
    }

    private async Task ReviewApplicationDocumentAsync(
        Guid applicationId,
        RegistrationApplicationDocumentDto document,
        CancellationToken cancellationToken)
    {
        var outcomes = new[]
        {
            RegistrationApplicationDocumentStatuses.Accepted,
            RegistrationApplicationDocumentStatuses.Rejected
        };
        var outcome = outcomes[ConsolePrompt.Menu("DOCUMENT REVIEW OUTCOME", outcomes)];
        var request = new ReviewRegistrationApplicationDocumentDto
        {
            Status = outcome,
            ApplicantVisibleRemarks =
                EmptyToNull(ConsolePrompt.Optional("Remarks visible to the applicant"))
        };
        if (!ConsolePrompt.Confirm($"Mark document {outcome}", false)) return;

        await ConsoleRenderer.WithLoadingAsync(
            "Saving document review",
            () => UseServiceAsync<
                IRegistrationApplicationDocumentService,
                RegistrationApplicationDocumentDto>(
                service => service.ReviewAsync(
                    applicationId,
                    document.Id,
                    request,
                    cancellationToken)));
        ConsoleRenderer.Success($"Document marked {outcome}.");
        ConsoleRenderer.Pause();
    }

    private async Task RunFacilityVerificationAsync(
        CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header("FACILITY VERIFICATION");
        var plantId = ConsolePrompt.GuidValue("Plant ID");
        var selection = ConsolePrompt.Menu(
            "FACILITY DECISION",
            "Back",
            "Verify facility",
            "Reject facility");
        if (selection == 0) return;

        await VerifyOrRejectFacilityAsync(
            plantId,
            verify: selection == 1,
            cancellationToken);
    }

    private async Task VerifyOrRejectFacilityAsync(
        Guid plantId,
        bool verify,
        CancellationToken cancellationToken)
    {
        var decision = verify ? "verify" : "reject";
        var notes = EmptyToNull(ConsolePrompt.Optional(
            verify ? "Verification notes" : "Rejection reason"));
        if (!verify && string.IsNullOrWhiteSpace(notes))
        {
            throw new ArgumentException("A rejection reason is required.");
        }

        if (!ConsolePrompt.Confirm(
                $"{char.ToUpperInvariant(decision[0]) + decision[1..]} this facility",
                false))
        {
            return;
        }

        var plant = await ConsoleRenderer.WithLoadingAsync(
            verify ? "Verifying facility" : "Rejecting facility",
            () => UseServiceAsync<IFacilityVerificationService, backend.DTOs.Plants.PlantDto>(
                service => verify
                    ? service.VerifyAsync(plantId, notes, cancellationToken)
                    : service.RejectAsync(plantId, notes, cancellationToken)));
        ConsoleRenderer.Success(
            $"Facility {plant.Name} is now {(plant.IsVerified ? "verified" : "not verified")}.");
        System.Console.WriteLine($"Plant ID: {plant.Id}");
        System.Console.WriteLine($"Status  : {plant.Status}");
        ConsoleRenderer.Pause();
    }

    private async Task<TResponse> UseServiceAsync<TService, TResponse>(
        Func<TService, Task<TResponse>> operation)
        where TService : notnull
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<TService>();
        return await operation(service);
    }

    private async Task UseServiceAsync<TService>(
        Func<TService, Task> operation)
        where TService : notnull
    {
        using var scope = _services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<TService>();
        await operation(service);
    }

    private static string GetUniqueOutputPath(
        string fileName,
        string? outputDirectory = null)
    {
        var directory = Path.GetFullPath(outputDirectory ?? Path.Combine(
            Environment.CurrentDirectory,
            "government-console-downloads"));
        Directory.CreateDirectory(directory);
        var safeName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            safeName = "registration-document";
        }

        var name = Path.GetFileNameWithoutExtension(safeName);
        var extension = Path.GetExtension(safeName);
        var path = Path.Combine(directory, safeName);
        return File.Exists(path)
            ? Path.Combine(
                directory,
                $"{name}_{DateTime.UtcNow:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}{extension}")
            : path;
    }

    private static string? EmptyToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string YesNo(bool value) =>
        value ? "on" : "off";
}
