namespace backend.DTOs.Analytics;

/// <summary>Represents the authenticated Industry dashboard KPIs.</summary>
public class IndustryDashboardAnalyticsDto
{
    public AnalyticsPeriodDto Period { get; set; } = new();
    public int ActivePlants { get; set; }
    public int ActiveInventoryItems { get; set; }
    public decimal TotalWasteQuantity { get; set; }
    public decimal AvailableWasteQuantity { get; set; }
    public int PublishedListings { get; set; }
    public int ActiveTransactions { get; set; }
    public int CompletedTransactions { get; set; }
    public decimal CompletedTransactionValue { get; set; }
    public decimal PaidAmount { get; set; }
    public int UnreadNotifications { get; set; }
    public int ExpiringCertificates { get; set; }
    public int OpenCorrectiveActions { get; set; }
}
