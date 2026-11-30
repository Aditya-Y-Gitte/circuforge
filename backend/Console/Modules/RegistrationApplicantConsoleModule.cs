using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.DTOs.Industry;
using backend.Modules.Registration.Contracts;
using backend.Modules.Registration.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace backend.ConsoleApp.Modules;

public sealed class RegistrationApplicantConsoleModule
{
    private readonly IServiceProvider _services;

    public RegistrationApplicantConsoleModule(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header("TRACK REGISTRATION");
        System.Console.WriteLine(
            "Use the application reference and one-time tracking secret provided " +
            "when the application was submitted. Do not share the secret.");

        var credentials = new RegistrationTrackingRequestDto
        {
            ApplicationReference = ConsolePrompt.Required("Application reference"),
            TrackingSecret = ConsolePrompt.Required("Tracking secret")
        };

        while (true)
        {
            var tracking = await UseServiceAsync(
                service => service.TrackAsync(credentials),
                "Loading application status");
            RenderTracking(tracking);

            var actions = new List<string>
            {
                "Back",
                "Refresh status"
            };
            var isApproved = string.Equals(
                tracking.Status,
                "Approved",
                StringComparison.OrdinalIgnoreCase);
            var canActivate = isApproved && !tracking.AccountReady;
            var isFinal = isApproved ||
                string.Equals(tracking.Status, "Rejected", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(tracking.Status, "Withdrawn", StringComparison.OrdinalIgnoreCase);
            if (canActivate)
            {
                actions.Add("Activate approved account");
            }
            else if (!isFinal)
            {
                actions.Add("Manage documents");
                if (tracking.InformationRequests.Any(item =>
                    string.Equals(item.Status, "OPEN", StringComparison.OrdinalIgnoreCase)))
                {
                    actions.Add("Respond and resubmit");
                }
            }

            var selection = ConsolePrompt.Menu(
                "APPLICANT ACTIONS",
                actions.ToArray());
            if (selection == 0)
            {
                return;
            }

            switch (actions[selection])
            {
                case "Refresh status":
                    continue;
                case "Manage documents":
                    await ManageDocumentsAsync(credentials, cancellationToken);
                    break;
                case "Respond and resubmit":
                    await ResubmitAsync(credentials, tracking, cancellationToken);
                    break;
                case "Activate approved account":
                    await ActivateAsync(credentials, cancellationToken);
                    return;
            }
        }
    }

    private async Task ManageDocumentsAsync(
        RegistrationTrackingRequestDto credentials,
        CancellationToken cancellationToken)
    {
        var documents = await UseDocumentServiceAsync(
            service => service.GetForApplicantAsync(credentials, cancellationToken),
            "Loading registration documents");

        ConsoleRenderer.Header("REGISTRATION DOCUMENTS");
        if (documents.Count == 0)
        {
            System.Console.WriteLine("No documents have been uploaded.");
        }
        else
        {
            foreach (var document in documents)
            {
                System.Console.WriteLine(
                    $"- {document.Id} | {document.DocumentName} | {document.DocumentType} | " +
                    $"{document.Status} | {document.FileSize:N0} bytes");
                if (!string.IsNullOrWhiteSpace(document.ApplicantVisibleRemarks))
                {
                    System.Console.WriteLine(
                        $"  Reviewer note: {document.ApplicantVisibleRemarks}");
                }
            }
        }

        var options = new List<string>
        {
            "Back",
            "Upload document"
        };
        if (documents.Count > 0)
        {
            options.Add("Download document");
            options.Add("Replace document");
        }

        var selection = ConsolePrompt.Menu("DOCUMENT ACTIONS", options.ToArray());
        if (selection == 0)
        {
            return;
        }

        if (selection == 1)
        {
            await UploadDocumentAsync(credentials, null, cancellationToken);
            return;
        }

        var selectedDocument = SelectDocument(documents);
        if (selectedDocument is null)
        {
            return;
        }

        if (selection == 2)
        {
            await DownloadDocumentAsync(
                credentials,
                selectedDocument.Id,
                cancellationToken);
        }
        else
        {
            await UploadDocumentAsync(
                credentials,
                selectedDocument.Id,
                cancellationToken);
        }
    }

    private async Task UploadDocumentAsync(
        RegistrationTrackingRequestDto credentials,
        Guid? replacementDocumentId,
        CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header(
            replacementDocumentId.HasValue
                ? "REPLACE REGISTRATION DOCUMENT"
                : "UPLOAD REGISTRATION DOCUMENT");

        var path = ConsolePrompt.Required("File path").Trim('"');
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("The selected document does not exist.", path);
        }

        var fileInfo = new FileInfo(path);
        if (fileInfo.Length == 0)
        {
            throw new InvalidOperationException("The selected document is empty.");
        }

        var documentName = ConsolePrompt.Required("Document name");
        var documentType = ConsolePrompt.Required("Document type");
        if (!ConsolePrompt.Confirm("Submit this document"))
        {
            return;
        }

        await using var stream = File.OpenRead(path);
        var file = new FormFile(
            stream,
            0,
            stream.Length,
            "File",
            Path.GetFileName(path))
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/octet-stream"
        };
        var request = new UploadRegistrationApplicationDocumentDto
        {
            ApplicationReference = credentials.ApplicationReference,
            TrackingSecret = credentials.TrackingSecret,
            DocumentName = documentName,
            DocumentType = documentType,
            File = file
        };

        var uploaded = await UseDocumentServiceAsync(
            service => replacementDocumentId.HasValue
                ? service.ReplaceAsync(
                    replacementDocumentId.Value,
                    request,
                    cancellationToken)
                : service.UploadAsync(request, cancellationToken),
            replacementDocumentId.HasValue
                ? "Replacing registration document"
                : "Uploading registration document");

        ConsoleRenderer.Success(
            $"Document submitted. Current status: {uploaded.Status}.");
        ConsoleRenderer.Pause();
    }

    private async Task DownloadDocumentAsync(
        RegistrationTrackingRequestDto credentials,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var download = await UseDocumentServiceAsync(
            service => service.OpenForApplicantAsync(
                documentId,
                credentials,
                cancellationToken),
            "Downloading registration document");

        using (download)
        {
            var outputDirectory = Path.Combine(
                Environment.CurrentDirectory,
                "console-output",
                "registration-documents");
            Directory.CreateDirectory(outputDirectory);

            var fileName = Path.GetFileName(download.DownloadFileName);
            var destination = Path.Combine(
                outputDirectory,
                $"{Guid.NewGuid():N}_{fileName}");

            await using var output = File.Create(destination);
            await download.Content.CopyToAsync(output, cancellationToken);
            ConsoleRenderer.Success($"Document saved to {destination}");
        }

        ConsoleRenderer.Pause();
    }

    private async Task ResubmitAsync(
        RegistrationTrackingRequestDto credentials,
        RegistrationTrackingResponseDto tracking,
        CancellationToken cancellationToken)
    {
        var requests = tracking.InformationRequests
            .Where(item => !string.Equals(
                item.Status,
                "Responded",
                StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (requests.Count == 0)
        {
            System.Console.WriteLine(
                "There are no outstanding information requests to respond to.");
            ConsoleRenderer.Pause();
            return;
        }

        ConsoleRenderer.Header("RESPOND TO INFORMATION REQUESTS");
        var responses = new List<RegistrationInformationRequestResponseDto>();
        foreach (var request in requests)
        {
            System.Console.WriteLine($"\n{request.RequestDetails}");
            responses.Add(new RegistrationInformationRequestResponseDto
            {
                InformationRequestId = request.Id,
                ApplicantResponse = ConsolePrompt.Required("Your response")
            });
        }

        if (!ConsolePrompt.Confirm("Submit responses and return the application for review"))
        {
            return;
        }

        var result = await UseResubmissionServiceAsync(
            service => service.ResubmitAsync(
                new ResubmitRegistrationApplicationDto
                {
                    ApplicationReference = credentials.ApplicationReference,
                    TrackingSecret = credentials.TrackingSecret,
                    Responses = responses
                },
                cancellationToken),
            "Submitting registration responses");
        ConsoleRenderer.Success($"Application status: {result.Status}");
        ConsoleRenderer.Pause();
    }

    private async Task ActivateAsync(
        RegistrationTrackingRequestDto credentials,
        CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header("ACTIVATE APPROVED ACCOUNT");
        var password = ConsolePrompt.Password("New password");
        var confirmation = ConsolePrompt.Password("Confirm new password");
        if (!string.Equals(password, confirmation, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The passwords do not match. No activation was submitted.");
        }

        if (!ConsolePrompt.Confirm("Activate the approved applicant account"))
        {
            return;
        }

        await UseActivationServiceAsync(
            service => service.ActivateAsync(
                new ActivateRegistrationApplicationDto
                {
                    ApplicationReference = credentials.ApplicationReference,
                    TrackingSecret = credentials.TrackingSecret,
                    Password = password,
                    ConfirmPassword = confirmation
                },
                cancellationToken),
            "Activating applicant account");
        ConsoleRenderer.Success("Account activated. You can now sign in.");
        ConsoleRenderer.Pause();
    }

    private static RegistrationApplicationDocumentDto? SelectDocument(
        IReadOnlyList<RegistrationApplicationDocumentDto> documents)
    {
        var options = new List<string> { "Back" };
        options.AddRange(documents.Select(document =>
            $"{document.DocumentName} ({document.Status})"));
        var selection = ConsolePrompt.Menu("SELECT DOCUMENT", options.ToArray());
        return selection == 0 ? null : documents[selection - 1];
    }

    private static void RenderTracking(RegistrationTrackingResponseDto tracking)
    {
        ConsoleRenderer.Header("REGISTRATION STATUS");
        System.Console.WriteLine($"Reference: {tracking.ApplicationReference}");
        System.Console.WriteLine($"Status: {tracking.Status}");
        System.Console.WriteLine($"Submitted: {tracking.SubmittedAt.ToLocalTime():g}");
        if (string.Equals(
            tracking.Status,
            "Approved",
            StringComparison.OrdinalIgnoreCase))
        {
            System.Console.ForegroundColor = ConsoleColor.Green;
            System.Console.WriteLine(tracking.AccountReady
                ? "\nYour application is approved. Sign in with the primary contact email " +
                  "and password you set during registration, using the OrganizationAdmin role."
                : "\nYour application is approved. Activate the account to finish setup before signing in.");
            System.Console.ResetColor();
        }
        else if (string.Equals(
            tracking.Status,
            "Rejected",
            StringComparison.OrdinalIgnoreCase))
        {
            System.Console.ForegroundColor = ConsoleColor.Red;
            System.Console.WriteLine("\nYour application was rejected.");
            System.Console.ResetColor();
            var reason = tracking.StatusHistory.LastOrDefault(item =>
                string.Equals(
                    item.NewStatus,
                    "Rejected",
                    StringComparison.OrdinalIgnoreCase))?
                .ApplicantVisibleRemarks;
            System.Console.WriteLine(
                $"Applicant-visible reason: {reason ?? "No reason was provided. Contact registration support."}");
        }
        else if (string.Equals(
            tracking.Status,
            "Withdrawn",
            StringComparison.OrdinalIgnoreCase))
        {
            System.Console.WriteLine(
                "\nThis application is closed and cannot be activated or updated.");
        }
        else
        {
            System.Console.WriteLine(
                "\nYour application is not approved yet. Refresh this page to check for updates.");
        }

        System.Console.WriteLine("\nInformation requests");
        if (tracking.InformationRequests.Count == 0)
        {
            System.Console.WriteLine("- None");
        }
        else
        {
            foreach (var request in tracking.InformationRequests)
            {
                System.Console.WriteLine(
                    $"- {request.Status}: {request.RequestDetails}");
                if (!string.IsNullOrWhiteSpace(request.ApplicantResponse))
                {
                    System.Console.WriteLine($"  Your response: {request.ApplicantResponse}");
                }
            }
        }

        System.Console.WriteLine("\nStatus history");
        if (tracking.StatusHistory.Count == 0)
        {
            System.Console.WriteLine("- No status history available");
        }
        else
        {
            foreach (var item in tracking.StatusHistory)
            {
                System.Console.WriteLine(
                    $"- {item.ChangedAt.ToLocalTime():g}: {item.PreviousStatus ?? "New"} " +
                    $"→ {item.NewStatus}");
                if (!string.IsNullOrWhiteSpace(item.ApplicantVisibleRemarks))
                {
                    System.Console.WriteLine($"  Note: {item.ApplicantVisibleRemarks}");
                }
            }
        }
    }

    private async Task<T> UseServiceAsync<T>(
        Func<IIndustryRegistrationService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider
                .GetRequiredService<IIndustryRegistrationService>()));
    }

    private async Task<T> UseDocumentServiceAsync<T>(
        Func<IRegistrationApplicationDocumentService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider
                .GetRequiredService<IRegistrationApplicationDocumentService>()));
    }

    private async Task<T> UseResubmissionServiceAsync<T>(
        Func<IRegistrationApplicationResubmissionService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider
                .GetRequiredService<IRegistrationApplicationResubmissionService>()));
    }

    private async Task<T> UseActivationServiceAsync<T>(
        Func<IRegistrationApplicationActivationService, Task<T>> action,
        string operation)
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider
                .GetRequiredService<IRegistrationApplicationActivationService>()));
    }
}
