namespace backend.DTOs.Exchange;
/// <summary>Requests compatibility evidence for a waste type and target sector.</summary>
public class CompatibilityRequestDto
{
    public Guid SourceWasteTypeId { get; set; }
    public Guid TargetIndustrySectorId { get; set; }
}
