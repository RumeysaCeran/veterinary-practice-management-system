namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Bir hizmet türünün seçilen tarih aralığındaki randevu sayıları ve cirosu.</summary>
public record ServiceRevenueRow(
    int ServiceTypeId,
    string ServiceName,
    string ClinicName,
    int TotalCount,
    int CompletedCount,
    int ApprovedCount,
    int PendingCount,
    int CancelledOrRejectedCount,
    decimal Revenue,
    decimal ExpectedRevenue);

/// <summary>Hizmet türüne göre randevu sayısı ve ciro raporu.</summary>
public record ServiceRevenueReport(
    DateOnly From,
    DateOnly To,
    int? ClinicId,
    List<ServiceRevenueRow> Rows)
{
    public int TotalCount => Rows.Sum(r => r.TotalCount);
    public int CompletedCount => Rows.Sum(r => r.CompletedCount);
    public decimal TotalRevenue => Rows.Sum(r => r.Revenue);
    public decimal TotalExpectedRevenue => Rows.Sum(r => r.ExpectedRevenue);
}

public interface IReportService
{
    /// <summary>En uzun rapor aralığı (gün).</summary>
    const int MaxRangeDays = 366;

    /// <summary>
    /// Randevuları hizmet türüne göre gruplayıp sayar ve ciroyu hesaplar.
    /// Ciro yalnızca tamamlanan randevuların, randevu anındaki ücretiyle hesaplanır.
    /// </summary>
    Task<ServiceResult<ServiceRevenueReport>> GetServiceRevenueReportAsync(DateOnly from, DateOnly to, int? clinicId = null);
}
