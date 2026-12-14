namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Rapor tarih aralığının varsayılanı: boş bırakılırsa içinde bulunulan ayın başından ay sonuna.</summary>
public static class ReportPeriod
{
    public static (DateOnly From, DateOnly To) Resolve(DateOnly? from, DateOnly? to, TimeProvider timeProvider)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        return (from ?? monthStart, to ?? monthStart.AddMonths(1).AddDays(-1));
    }
}
