namespace backend.Modules.Registration;

/// <summary>
/// Defines the industry sectors accepted by the Phase 1 public-registration
/// endpoint. The aliases accommodate the two existing display conventions
/// without permitting unrelated sectors.
/// </summary>
internal static class PhaseOneRegistrationSectors
{
    private static readonly HashSet<string> SupportedNames = new(
        StringComparer.OrdinalIgnoreCase)
        {
            "Paper",
            "Paper Industry",
            "Sugar",
            "Sugar Industry"
        };

    public static bool IsSupported(string sectorName) =>
        !string.IsNullOrWhiteSpace(sectorName) &&
        SupportedNames.Contains(sectorName.Trim());
}
