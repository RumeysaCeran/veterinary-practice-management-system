using Microsoft.EntityFrameworkCore;
using VeterinaryPracticeManagementSystem.Data;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>Raporlar. Gruplama ve toplama LINQ ile veritabanında yapılır.</summary>
public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ServiceResult<ServiceRevenueReport>> GetServiceRevenueReportAsync(DateOnly from, DateOnly to, int? clinicId = null)
    {
        if (to < from)
        {
            return ServiceResult<ServiceRevenueReport>.Fail("Bitiş tarihi başlangıç tarihinden önce olamaz.");
        }

        if (to.DayNumber - from.DayNumber + 1 > IReportService.MaxRangeDays)
        {
            return ServiceResult<ServiceRevenueReport>.Fail($"Rapor aralığı en fazla {IReportService.MaxRangeDays} gün olabilir.");
        }

        if (clinicId.HasValue && !await _context.Clinics.AnyAsync(c => c.Id == clinicId.Value))
        {
            return ServiceResult<ServiceRevenueReport>.NotFound("Seçilen klinik bulunamadı.");
        }

        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue); // bitiş günü dahil

        var query = _context.Appointments
            .AsNoTracking()
            .Where(a => a.StartTime >= start && a.StartTime < end);

        if (clinicId.HasValue)
        {
            query = query.Where(a => a.ServiceType!.ClinicId == clinicId.Value);
        }

        // GROUP BY hizmet: her grup için sayılar ve koşullu toplamlar.
        // EF Core bunu tek bir SQL sorgusuna (GROUP BY + COUNT/SUM CASE WHEN) çevirir.
        var rows = await query
            .GroupBy(a => new
            {
                a.ServiceTypeId,
                ServiceName = a.ServiceType!.Name,
                ClinicName = a.ServiceType.Clinic!.Name
            })
            .Select(g => new ServiceRevenueRow(
                g.Key.ServiceTypeId,
                g.Key.ServiceName,
                g.Key.ClinicName,
                g.Count(),
                g.Count(a => a.Status == AppointmentStatus.Completed),
                g.Count(a => a.Status == AppointmentStatus.Approved),
                g.Count(a => a.Status == AppointmentStatus.Pending),
                g.Count(a => a.Status == AppointmentStatus.Cancelled || a.Status == AppointmentStatus.Rejected),
                // Ciro: tamamlanan randevuların, alındığı andaki ücreti (Appointment.Price).
                g.Sum(a => a.Status == AppointmentStatus.Completed ? a.Price : 0m),
                // Beklenen ciro: onaylanmış ama henüz tamamlanmamış randevular.
                g.Sum(a => a.Status == AppointmentStatus.Approved ? a.Price : 0m)))
            .ToListAsync();

        // Sıralama bellekte yapılır: en çok ciro getiren hizmet üstte, eşitse en çok randevu alan.
        var ordered = rows
            .OrderByDescending(r => r.Revenue)
            .ThenByDescending(r => r.TotalCount)
            .ThenBy(r => r.ServiceName)
            .ToList();

        return ServiceResult<ServiceRevenueReport>.Ok(new ServiceRevenueReport(from, to, clinicId, ordered));
    }
}
