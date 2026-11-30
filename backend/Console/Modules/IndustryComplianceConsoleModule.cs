using System.Text.Json;
using backend.ConsoleApp.Authentication;
using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.DTOs.Compliance;
using backend.DTOs.Reports;
using backend.Security;
using backend.Services.Compliance;
using backend.Services.Reports;
using Microsoft.Extensions.DependencyInjection;

namespace backend.ConsoleApp.Modules;

public sealed class IndustryComplianceConsoleModule
{
    private readonly IServiceProvider _services;

    public IndustryComplianceConsoleModule(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await ConsoleAuthorization.RequirePolicyAsync(
            _services,
            AuthorizationPolicies.OrganizationAdmin);
        while (true)
        {
            var selection = ConsolePrompt.Menu(
                "COMPLIANCE AND INDUSTRY REPORTS",
                "Back",
                "Compliance submissions",
                "Compliance certificates",
                "Corrective actions",
                "Generate Industry report");
            switch (selection)
            {
                case 0:
                    return;
                case 1:
                    await RunSubmissionsAsync();
                    break;
                case 2:
                    await RunCertificatesAsync();
                    break;
                case 3:
                    await RunCorrectiveActionsAsync();
                    break;
                case 4:
                    await GenerateReportAsync();
                    break;
            }
        }
    }

    private async Task RunSubmissionsAsync()
    {
        while (true)
        {
            var selection = ConsolePrompt.Menu(
                "COMPLIANCE SUBMISSIONS",
                "Back",
                "Browse submissions",
                "Create submission");
            if (selection == 0) return;
            if (selection == 2)
            {
                await CreateSubmissionAsync();
                continue;
            }

            await ConsolePageBrowser.BrowseAsync<ComplianceSubmissionDto>(
                "COMPLIANCE SUBMISSIONS",
                async page => await UseAsync<IComplianceSubmissionService, ComplianceSubmissionListResponseDto>(
                    service => service.GetCurrentIndustrySubmissionsAsync(
                        new ComplianceSubmissionSearchDto
                        {
                            PageNumber = page.PageNumber,
                            PageSize = page.PageSize,
                            SearchTerm = page.SearchTerm
                        }),
                    "Loading compliance submissions"),
                RenderSubmission,
                async item => await ShowSubmissionAsync(item),
                tableHeaders: ["#", "Submission", "Title", "Status", "Period Start", "Period End"],
                tableRow: (item, index) => [
                    index.ToString(),
                    item.SubmissionNumber,
                    item.SubmissionTitle,
                    item.Status,
                    item.ReportingPeriodStart.ToString("yyyy-MM-dd"),
                    item.ReportingPeriodEnd.ToString("yyyy-MM-dd")]);
        }
    }

    private async Task CreateSubmissionAsync()
    {
        ConsoleRenderer.Header("CREATE COMPLIANCE SUBMISSION");
        var dto = PromptSubmission();
        dto.SubmitImmediately = ConsolePrompt.Confirm("Submit immediately", false);
        var created = await UseAsync<IComplianceSubmissionService, ComplianceSubmissionDto>(
            service => service.CreateAsync(dto),
            "Creating compliance submission");
        ConsoleRenderer.Success($"Submission {created.SubmissionNumber} created ({created.Status}).");
        ConsoleRenderer.Pause();
    }

    private async Task ShowSubmissionAsync(ComplianceSubmissionDto item)
    {
        var details = await UseAsync<IComplianceSubmissionService, ComplianceSubmissionDetailsDto>(
            service => service.GetDetailsAsync(item.Id),
            "Loading submission details");
        ConsoleRenderer.Header($"SUBMISSION {details.SubmissionNumber}");
        System.Console.WriteLine(
            $"{details.SubmissionTitle} | {details.SubmissionType} | {details.Status}");
        System.Console.WriteLine(
            $"{details.ReportingPeriodStart:yyyy-MM-dd} - {details.ReportingPeriodEnd:yyyy-MM-dd}");
        System.Console.WriteLine($"File: {details.FileUrl}");
        foreach (var review in details.Reviews)
        {
            System.Console.WriteLine(
                $"\nReview: {review.ReviewStatus} | risk {review.RiskLevel} | " +
                $"{review.ReviewDate.ToLocalTime():g}");
            System.Console.WriteLine(review.Comments);
        }

        var canEdit = details.Status is "Draft" or "ReturnedForCorrection";
        var actions = new List<string> { "Back" };
        if (canEdit) actions.Add("Edit submission");
        if (canEdit) actions.Add("Submit for review");
        var choice = ConsolePrompt.Menu("SUBMISSION ACTIONS", actions.ToArray());
        if (choice == 0) return;
        if (actions[choice] == "Edit submission")
        {
            var input = PromptSubmission(details);
            var dto = new UpdateComplianceSubmissionDto
            {
                SubmissionTitle = input.SubmissionTitle,
                SubmissionType = input.SubmissionType,
                ReportingPeriodStart = input.ReportingPeriodStart,
                ReportingPeriodEnd = input.ReportingPeriodEnd,
                FileUrl = input.FileUrl,
                Remarks = input.Remarks,
                SubmitImmediately = false
            };
            await UseAsync<IComplianceSubmissionService, ComplianceSubmissionDto>(
                service => service.UpdateAsync(details.Id, dto),
                "Updating compliance submission");
            ConsoleRenderer.Success("Submission updated.");
        }
        else
        {
            var remarks = ConsolePrompt.Optional("Submission remarks");
            var result = await UseAsync<IComplianceSubmissionService, ComplianceSubmissionDto>(
                service => service.SubmitAsync(
                    details.Id,
                    new SubmitComplianceSubmissionDto { Remarks = remarks }),
                "Submitting compliance report");
            ConsoleRenderer.Success($"Submission status: {result.Status}");
        }
        ConsoleRenderer.Pause();
    }

    private async Task RunCertificatesAsync()
    {
        while (true)
        {
            var selection = ConsolePrompt.Menu(
                "COMPLIANCE CERTIFICATES",
                "Back",
                "Browse certificates",
                "Create certificate");
            if (selection == 0) return;
            if (selection == 2)
            {
                await CreateCertificateAsync();
                continue;
            }

            await ConsolePageBrowser.BrowseAsync<ComplianceCertificateDto>(
                "COMPLIANCE CERTIFICATES",
                async page => await UseAsync<IComplianceCertificateService, ComplianceCertificateListResponseDto>(
                    service => service.GetCurrentIndustryCertificatesAsync(
                        new ComplianceCertificateSearchDto
                        {
                            PageNumber = page.PageNumber,
                            PageSize = page.PageSize,
                            SearchTerm = page.SearchTerm
                        }),
                    "Loading compliance certificates"),
                RenderCertificate,
                async certificate => await UpdateCertificateAsync(certificate),
                tableHeaders: ["#", "Certificate", "Name", "Status", "Expiry", "Days Left"],
                tableRow: (item, index) => [
                    index.ToString(),
                    item.CertificateNumber,
                    item.CertificateName,
                    item.Status,
                    item.ExpiryDate.ToString("yyyy-MM-dd"),
                    item.DaysUntilExpiry.ToString()]);
        }
    }

    private async Task CreateCertificateAsync()
    {
        var dto = PromptCertificate();
        var created = await UseAsync<IComplianceCertificateService, ComplianceCertificateDto>(
            service => service.CreateAsync(dto),
            "Creating compliance certificate");
        ConsoleRenderer.Success($"Certificate {created.CertificateNumber} created.");
        ConsoleRenderer.Pause();
    }

    private async Task UpdateCertificateAsync(ComplianceCertificateDto certificate)
    {
        ConsoleRenderer.Header("UPDATE COMPLIANCE CERTIFICATE");
        var input = PromptCertificate(certificate);
        var dto = new UpdateComplianceCertificateDto
        {
            CertificateNumber = input.CertificateNumber,
            CertificateName = input.CertificateName,
            IssuingAuthority = input.IssuingAuthority,
            CertificateType = input.CertificateType,
            IssueDate = input.IssueDate,
            ExpiryDate = input.ExpiryDate,
            FileUrl = input.FileUrl,
            FileType = input.FileType,
            RenewalReminderDays = input.RenewalReminderDays,
            Remarks = input.Remarks
        };
        await UseAsync<IComplianceCertificateService, ComplianceCertificateDto>(
            service => service.UpdateAsync(certificate.Id, dto),
            "Updating compliance certificate");
        ConsoleRenderer.Success("Certificate updated.");
        ConsoleRenderer.Pause();
    }

    private async Task RunCorrectiveActionsAsync()
    {
        var overdueOnly = ConsolePrompt.Confirm("Show only overdue actions", false);
        await ConsolePageBrowser.BrowseAsync<CorrectiveActionDto>(
            "CORRECTIVE ACTIONS",
            async page => await UseAsync<ICorrectiveActionService, CorrectiveActionListResponseDto>(
                service => service.GetCurrentIndustryActionsAsync(
                    new CorrectiveActionSearchDto
                    {
                        PageNumber = page.PageNumber,
                        PageSize = page.PageSize,
                        OverdueOnly = overdueOnly
                    }),
                "Loading corrective actions"),
            RenderAction,
            async action =>
            {
                var options = new List<string> { "Back" };
                var canStart = action.Status is "Open" or "Overdue";
                var canSubmit = action.Status is "InProgress" or "Overdue";
                if (canStart) options.Add("Start or resume action");
                if (canSubmit) options.Add("Submit resolution");
                var selection = ConsolePrompt.Menu(
                    $"CORRECTIVE ACTION {action.ActionNumber}",
                    options.ToArray());
                if (selection == 0) return;
                if (options[selection] == "Start or resume action")
                {
                    var update = new UpdateCorrectiveActionDto
                    {
                        Status = "InProgress",
                        ResolutionNotes = ConsolePrompt.Optional(
                            "Resolution notes",
                            action.ResolutionNotes),
                        EvidenceFileUrl = ConsolePrompt.OptionalUrl(
                            "Evidence URL",
                            action.EvidenceFileUrl)
                    };
                    await UseAsync<ICorrectiveActionService, CorrectiveActionDto>(
                        service => service.UpdateAsync(action.Id, update),
                        "Updating corrective action");
                    ConsoleRenderer.Success("Corrective action updated.");
                }
                else
                {
                    var notes = ConsolePrompt.Required("Resolution notes");
                    var result = await UseAsync<ICorrectiveActionService, CorrectiveActionDto>(
                        service => service.SubmitResolutionAsync(
                            action.Id,
                            new SubmitCorrectiveActionResolutionDto
                            {
                                ResolutionNotes = notes,
                                EvidenceFileUrl = ConsolePrompt.OptionalUrl("Evidence URL")
                            }),
                        "Submitting corrective-action resolution");
                    ConsoleRenderer.Success($"Action status: {result.Status}");
                }
                ConsoleRenderer.Pause();
            },
            tableHeaders: ["#", "Action", "Title", "Severity", "Status", "Due"],
            tableRow: (item, index) => [
                index.ToString(),
                item.ActionNumber,
                item.Title,
                item.Severity,
                item.Status,
                item.DueDate.ToString("yyyy-MM-dd")]);
    }

    private async Task GenerateReportAsync()
    {
        var reportTypes = new[]
        {
            "Combined",
            "Dashboard",
            "Waste",
            "Transactions",
            "Sustainability"
        };
        var reportType = reportTypes[ConsolePrompt.Menu("REPORT TYPE", reportTypes)];
        var end = DateOnly.FromDateTime(DateTime.UtcNow);
        var request = new GenerateIndustryReportDto
        {
            ReportType = reportType,
            PeriodStart = DateOnly.FromDateTime(
                ConsolePrompt.DateValue(
                    "Period start",
                    max: end.ToDateTime(TimeOnly.MinValue))),
            PeriodEnd = end,
            GroupBy = "Month",
            Format = "Json"
        };
        request.PeriodEnd = DateOnly.FromDateTime(
            ConsolePrompt.DateValue(
                "Period end",
                request.PeriodStart.ToDateTime(TimeOnly.MinValue),
                end.ToDateTime(TimeOnly.MinValue)));
        var report = await UseAsync<IIndustryReportService, IndustryReportDto>(
            service => service.GenerateAsync(request),
            "Generating Industry report");
        var json = JsonSerializer.Serialize(
            report,
            new JsonSerializerOptions { WriteIndented = true });
        var directory = Path.Combine(
            Environment.CurrentDirectory,
            "console-output",
            "industry-reports");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(
            directory,
            $"{report.ReportType}_{DateTime.UtcNow:yyyyMMddHHmmssfff}.json");
        await File.WriteAllTextAsync(path, json);
        ConsoleRenderer.Success($"Report generated and saved to {path}");
        System.Console.WriteLine(json);
        ConsoleRenderer.Pause();
    }

    private static CreateComplianceSubmissionDto PromptSubmission(
        ComplianceSubmissionDto? current = null) =>
        PromptSubmissionValues(current);

    private static CreateComplianceSubmissionDto PromptSubmissionValues(
        ComplianceSubmissionDto? current)
    {
        var start = DateOnly.FromDateTime(ConsolePrompt.DateValue(
            "Reporting period start",
            current?.ReportingPeriodStart.ToDateTime(TimeOnly.MinValue),
            DateTime.UtcNow.Date));
        var end = DateOnly.FromDateTime(ConsolePrompt.DateValue(
            "Reporting period end",
            start.ToDateTime(TimeOnly.MinValue),
            DateTime.UtcNow.Date));
        return new CreateComplianceSubmissionDto
        {
            SubmissionTitle = current is null
                ? ConsolePrompt.Required("Submission title")
                : ConsolePrompt.Optional("Submission title", current.SubmissionTitle),
            SubmissionType = current is null
                ? ConsolePrompt.Required("Submission type")
                : ConsolePrompt.Optional("Submission type", current.SubmissionType),
            ReportingPeriodStart = start,
            ReportingPeriodEnd = end,
            FileUrl = current is null
                ? ConsolePrompt.Required("Report file URL")
                : ConsolePrompt.Optional("Report file URL", current.FileUrl),
            Remarks = ConsolePrompt.Optional("Remarks", current?.Remarks)
        };
    }

    private static CreateComplianceCertificateDto PromptCertificate(
        ComplianceCertificateDto? current = null)
    {
        var issueDate = DateOnly.FromDateTime(ConsolePrompt.DateValue(
            "Issue date",
            current?.IssueDate.ToDateTime(TimeOnly.MinValue),
            DateTime.UtcNow.Date));
        var expiryDate = DateOnly.FromDateTime(
            ConsolePrompt.DateValue(
                "Expiry date",
                issueDate.ToDateTime(TimeOnly.MinValue)));
        return new CreateComplianceCertificateDto
        {
            CertificateNumber = current is null
                ? ConsolePrompt.Required("Certificate number")
                : ConsolePrompt.Optional("Certificate number", current.CertificateNumber),
            CertificateName = current is null
                ? ConsolePrompt.Required("Certificate name")
                : ConsolePrompt.Optional("Certificate name", current.CertificateName),
            IssuingAuthority = current is null
                ? ConsolePrompt.Required("Issuing authority")
                : ConsolePrompt.Optional("Issuing authority", current.IssuingAuthority),
            CertificateType = current is null
                ? ConsolePrompt.Required("Certificate type")
                : ConsolePrompt.Optional("Certificate type", current.CertificateType),
            IssueDate = issueDate,
            ExpiryDate = expiryDate,
            FileUrl = current is null
                ? ConsolePrompt.Required("File URL")
                : ConsolePrompt.Optional("File URL", current.FileUrl),
            FileType = current is null
                ? ConsolePrompt.Required("File type")
                : ConsolePrompt.Optional("File type", current.FileType),
            RenewalReminderDays = ConsolePrompt.IntValue(
                "Renewal reminder days",
                current?.RenewalReminderDays ?? 30,
                0,
                365),
            Remarks = ConsolePrompt.Optional("Remarks", current?.Remarks)
        };
    }

    private static void RenderSubmission(ComplianceSubmissionDto item, int index) =>
        System.Console.WriteLine(
            $"{index}. {item.SubmissionNumber} | {item.SubmissionTitle} | " +
            $"{item.Status} | {item.ReportingPeriodStart:yyyy-MM-dd}–{item.ReportingPeriodEnd:yyyy-MM-dd}");

    private static void RenderCertificate(ComplianceCertificateDto item, int index) =>
        System.Console.WriteLine(
            $"{index}. {item.CertificateNumber} | {item.CertificateName} | " +
            $"{item.Status} | expires {item.ExpiryDate:yyyy-MM-dd} " +
            $"({item.DaysUntilExpiry} days)");

    private static void RenderAction(CorrectiveActionDto item, int index) =>
        System.Console.WriteLine(
            $"{index}. {item.ActionNumber} | {item.Title} | {item.Severity} | " +
            $"{item.Status} | due {item.DueDate:yyyy-MM-dd}");

    private async Task<T> UseAsync<TService, T>(
        Func<TService, Task<T>> action,
        string operation)
        where TService : notnull
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider.GetRequiredService<TService>()));
    }
}
