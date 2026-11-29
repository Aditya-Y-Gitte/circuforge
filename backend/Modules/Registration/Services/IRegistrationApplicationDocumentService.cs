using backend.DTOs.Industry;
using backend.Modules.Registration.Contracts;

namespace backend.Modules.Registration.Services;

public interface IRegistrationApplicationDocumentService
{
    Task<IReadOnlyList<RegistrationApplicationDocumentDto>> GetForApplicantAsync(
        RegistrationTrackingRequestDto credentials,
        CancellationToken cancellationToken = default);
    Task<RegistrationApplicationDocumentDto> UploadAsync(
        UploadRegistrationApplicationDocumentDto request,
        CancellationToken cancellationToken = default);
    Task<RegistrationApplicationDocumentDto> ReplaceAsync(
        Guid documentId,
        UploadRegistrationApplicationDocumentDto request,
        CancellationToken cancellationToken = default);
    Task<StoredRegistrationApplicationDocumentDownload> OpenForApplicantAsync(
        Guid documentId,
        RegistrationTrackingRequestDto credentials,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RegistrationApplicationDocumentDto>> GetForReviewAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default);
    Task<StoredRegistrationApplicationDocumentDownload> OpenForReviewAsync(
        Guid applicationId,
        Guid documentId,
        CancellationToken cancellationToken = default);
    Task<RegistrationApplicationDocumentDto> ReviewAsync(
        Guid applicationId,
        Guid documentId,
        ReviewRegistrationApplicationDocumentDto request,
        CancellationToken cancellationToken = default);
}

public sealed class StoredRegistrationApplicationDocumentDownload : IDisposable
{
    public Stream Content { get; init; } = Stream.Null;
    public string ContentType { get; init; } = "application/octet-stream";
    public string DownloadFileName { get; init; } = "document";
    public void Dispose() => Content.Dispose();
}
