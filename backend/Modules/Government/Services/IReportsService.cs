using backend.DTOs.Government.Reports;

namespace backend.Services.Government;

/// <summary>
/// Provides Government reporting and report-history operations.
/// </summary>
public interface IReportsService
{
    /// <summary>
    /// Retrieves information for the Government Reports Center.
    /// </summary>
    Task<ReportsCenterResponseDto> GetReportsAsync();

    /// <summary>
    /// Generates a standard Government report.
    /// </summary>
    Task<byte[]> GenerateReportAsync(
        GenerateReportRequestDto request);

    /// <summary>
    /// Generates a custom Government report.
    /// </summary>
    Task<byte[]> GenerateCustomReportAsync(
        CustomReportRequestDto request);
}
