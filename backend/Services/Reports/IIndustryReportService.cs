using backend.DTOs.Reports;
namespace backend.Services.Reports;
public interface IIndustryReportService
{
    Task<IndustryReportDto> GenerateAsync(GenerateIndustryReportDto request);
}
